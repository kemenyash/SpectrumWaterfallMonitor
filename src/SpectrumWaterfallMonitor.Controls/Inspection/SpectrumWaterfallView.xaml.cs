using SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure;
using SpectrumWaterfallMonitor.Core.Models;
using System;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure.IqInspectionSession;

namespace SpectrumWaterfallMonitor.Controls.Inspection
{
    public partial class SpectrumWaterfallView : UserControl
    {
        private static readonly IqStreamFormat DefaultFormat = new(256_000, 100);
        private IqStreamFormat LiveFormat => Source?.Format ?? DefaultFormat;
        private IqStreamFormat InspectionFormat => importedCapture?.Format ?? LiveFormat;
        private double centerMhz = DefaultFormat.CenterMhz;
        private double spanMhz = 0.004;
        private double? dragStart;
        private InspectionRequest inspection = new(8, DefaultFormat.CenterMhz);
        private InspectionRequest? displayedInspection;
        private long? selectedRow;
        private IqCapture? importedCapture;
        private ReadOnlyMemory<Complex> selectedSamples;
        private bool fileOperationInProgress;
        private FrequencyRange visibleRange = new(DefaultFormat.CenterMhz - 0.002, DefaultFormat.CenterMhz + 0.002);
        private IqInspectionSession? session;

        /// <summary>Initializes the integrated I/Q inspection view.</summary>
        public SpectrumWaterfallView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private int generation;
        private bool publishingSelection;
        private IqInspectionSession? stoppedSession;

        private void OnLoaded(object sender, RoutedEventArgs args) => Restart();

        private async void Restart()
        {
            var currentGeneration = ++generation;
            StopSession();
            var previous = stoppedSession;
            if (previous is not null)
            {
                try { await previous.Completion; }
                catch (Exception) { /* The owning run reports its error. */ }
            }

            if (!IsLoaded || currentGeneration != generation)
            {
                return;
            }

            var format = LiveFormat;
            LiveWaterfall.VisibleFrequencyRange = new FrequencyRange(format.OverviewStartMhz,
                format.OverviewStartMhz + format.OverviewWidthMhz);
            LiveWaterfall.WaterfallBatch = null;
            OverviewSpectrum.SpectrumFrame = null;
            SetValue(LatestSpectrumFramePropertyKey, null);
            SetValue(LatestWaterfallBatchPropertyKey, null);
            SetValue(ComparisonSpectrumFramePropertyKey, null);
            SetValue(ZoomSpectrumFramePropertyKey, null);
            selectedRow = null;
            importedCapture = null;
            selectedSamples = default;
            displayedInspection = null;
            NormalSpectrum.SpectrumFrame = null;
            ZoomSpectrum.SpectrumFrame = null;
            FileStatus.Text = string.Empty;
            ReturnToLiveButton.IsEnabled = false;
            InspectionStatus.Text = Source is null ? "Open an I/Q capture or connect a source" : "Live inspection";
            LiveStatus.Text = Source is null ? "No live source connected" : "Waiting for live I/Q";
            SetValue(IsFileCapturePropertyKey, false);
            ApplyBoundRange(VisibleFrequencyRange);
            var source = new IqInspectionSession(Source, format, HistoryLineCount, inspection);
            session = source;
            stoppedSession = null;
            CompositionTarget.Rendering += OnRendering;
            try
            {
                await source.Completion;
            }
            catch (Exception error)
            {
                if (ReferenceEquals(session, source))
                {
                    LiveStatus.Text = error.Message;
                    StopSession();
                }
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs args)
        {
            generation++;
            StopSession();
        }

        private void StopSession()
        {
            CompositionTarget.Rendering -= OnRendering;
            if (session is { } current)
            {
                current.Dispose();
                stoppedSession = current;
                session = null;
            }
        }
        private void OnRendering(object? sender, EventArgs args)
        {
            if (session is not { } source)
            {
                return;
            }

            source.Drain(out var spectrum, out var waterfall);
            if (spectrum is not null)
            {
                OverviewSpectrum.SpectrumFrame = spectrum;
                SetValue(LatestSpectrumFramePropertyKey, spectrum);
            }
            if (waterfall is not null)
            {
                LiveWaterfall.WaterfallBatch = waterfall;
                SetValue(LatestWaterfallBatchPropertyKey, waterfall);
                LiveStatus.Text = $"Live waterfall · 50 ms per row · {waterfall.LastIndex + 1:N0} elapsed rows";
            }

            UpdatePinnedMarker();
            if (source.TakeComparison() is { } pair && pair.Selection == inspection)
            {
                displayedInspection = pair.Selection;
                SetValue(ComparisonSpectrumFramePropertyKey, pair.Wide);
                SetValue(ZoomSpectrumFramePropertyKey, pair.Narrow);
                selectedSamples = pair.Snapshot;
                UpdateFileButtons();
                if (pair.Wide is null || pair.Narrow is null)
                {
                    NormalSpectrum.SpectrumFrame = null;
                    ZoomSpectrum.SpectrumFrame = null;
                    InspectionStatus.Text = "I/Q samples are no longer available";
                    return;
                }

                NormalSpectrum.VisibleFrequencyRange = visibleRange;
                ZoomSpectrum.VisibleFrequencyRange = visibleRange;
                NormalSpectrum.SpectrumFrame = pair.Wide;
                ZoomSpectrum.SpectrumFrame = pair.Narrow;
                BandLabel.Text = $"View {visibleRange.StartMhz:F6}–{visibleRange.EndMhz:F6} MHz";
                InspectionStatus.Text = importedCapture is not null
                    ? $"File capture · row {pair.RowIndex + 1:N0}"
                    : selectedRow is null
                        ? $"Live inspection · row {pair.RowIndex + 1:N0}"
                        : $"Captured row {pair.RowIndex + 1:N0} · {pair.RowIndex * RowDuration.TotalSeconds:F2} s";
                NormalLabel.Text = $"Display zoom · {pair.Format.SampleRateHz / (double)FftSize:N0} Hz/bin · {DescribePeaks(pair.Wide, visibleRange)}";
                ZoomLabel.Text = $"Zoom FFT ×{pair.Selection.Decimation} · {pair.Format.SampleRateHz / (double)(FftSize * pair.Selection.Decimation):N1} Hz/bin · {DescribePeaks(pair.Narrow, visibleRange)}";
            }
        }

        private void UpdateComparison(bool retune = false, IqCapture? restore = null)
        {
            var format = InspectionFormat;
            spanMhz = Math.Clamp(spanMhz, format.MinimumSpanMhz, format.MaximumSpanMhz);
            centerMhz = Math.Clamp(centerMhz, format.CenterMhz - format.InspectionLimitMhz + spanMhz / 2,
                format.CenterMhz + format.InspectionLimitMhz - spanMhz / 2);
            var range = new FrequencyRange(centerMhz - spanMhz / 2, centerMhz + spanMhz / 2);
            var exponent = Math.Log2(format.SampleRateHz / (8_000_000 * spanMhz));
            // A small dead band prevents repeated switches near a boundary during a pinch.
            var currentExponent = Math.Log2(inspection.Decimation);
            var nextDecimation = restore?.Decimation ?? (Math.Abs(exponent - currentExponent) <= 0.6
                ? inspection.Decimation
                : 1 << (int)Math.Clamp(Math.Round(exponent), 1, 6));
            var usableHalfBand = format.SampleRateHz * 0.35 / (nextDecimation * 1_000_000);
            var bandMargin = format.CenterMarginMhz(nextDecimation);
            var nextCenter = restore?.AnalysisCenterMhz ??
                Math.Clamp(centerMhz, format.CenterMhz - bandMargin, format.CenterMhz + bandMargin);
            var rowChanged = selectedRow != inspection.RowIndex || !ReferenceEquals(importedCapture, inspection.Imported);
            var outsideCachedBand = range.StartMhz < inspection.CenterMhz - usableHalfBand ||
                range.EndMhz > inspection.CenterMhz + usableHalfBand;
            if (rowChanged || nextDecimation != inspection.Decimation ||
                ((retune || outsideCachedBand) && nextCenter != inspection.CenterMhz))
            {
                inspection = new InspectionRequest(nextDecimation, nextCenter, selectedRow, importedCapture);
                session?.SetInspection(inspection);
                UpdateFileButtons();
            }

            visibleRange = range;
            PublishSelection();
            if (displayedInspection == inspection)
            {
                NormalSpectrum.VisibleFrequencyRange = range;
                ZoomSpectrum.VisibleFrequencyRange = range;
            }
            BandLabel.Text = $"View {range.StartMhz:F6}–{range.EndMhz:F6} MHz";
            UpdateSelection(range.StartMhz, range.EndMhz);
        }

        private void OnReturnToLive(object sender, RoutedEventArgs e)
            => ReturnToLive();

        /// <summary>Returns the comparison panel to the current live source.</summary>
        public void ReturnToLive()
        {
            Dispatcher.VerifyAccess();
            selectedRow = null;
            importedCapture = null;
            ReturnToLiveButton.IsEnabled = false;
            InspectionStatus.Text = "Live inspection";
            UpdateComparison();
        }

        private void UpdatePinnedMarker()
        {
            if (importedCapture is not null || selectedRow is not long row ||
                !LiveWaterfall.TryGetTimedRowIndex(0, out var newest) ||
                row > newest || newest - row >= HistoryLineCount)
            {
                PinnedMarker.Visibility = Visibility.Collapsed;
                return;
            }

            var rowHeight = LiveWaterfall.ActualHeight / HistoryLineCount;
            PinnedMarker.Width = LiveWaterfall.ActualWidth;
            PinnedMarker.Height = Math.Max(1, rowHeight);
            Canvas.SetTop(PinnedMarker, (newest - row) * rowHeight);
            PinnedMarker.Visibility = Visibility.Visible;
        }

        private static string DescribePeaks(SpectrumFrame frame, FrequencyRange range)
        {
            var bins = frame.PowerDbmValues;
            var step = (frame.FrequencyEndMhz - frame.FrequencyStartMhz) / (bins.Length - 1);
            var peaks = 0;
            for (var i = 1; i < bins.Length - 1; i++)
            {
                var frequency = frame.FrequencyStartMhz + i * step;
                if (frequency >= range.StartMhz && frequency <= range.EndMhz &&
                    bins[i] > -20 && bins[i] > bins[i - 1] && bins[i] >= bins[i + 1])
                {
                    peaks++;
                }
            }

            return $"{peaks} {(peaks == 1 ? "peak" : "peaks")} above −20 dBFS";
        }
    }
}
