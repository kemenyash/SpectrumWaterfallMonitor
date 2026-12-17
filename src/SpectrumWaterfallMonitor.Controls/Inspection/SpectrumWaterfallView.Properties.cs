using SpectrumWaterfallMonitor.Core.Models;
using System;
using System.Windows;

namespace SpectrumWaterfallMonitor.Controls.Inspection
{
    /// <summary>A complete WPF I/Q workspace with live history, zoom comparison and capture files.</summary>
    public partial class SpectrumWaterfallView
    {
        /// <summary>Gets or sets the live I/Q source. Null allows local file inspection.</summary>
        public IqSampleSource? Source
        {
            get => (IqSampleSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            nameof(Source), typeof(IqSampleSource), typeof(SpectrumWaterfallView),
            new PropertyMetadata(null, OnAcquisitionSettingsChanged));

        /// <summary>Gets or sets the number of visible 50 ms waterfall rows.</summary>
        public int HistoryLineCount
        {
            get => (int)GetValue(HistoryLineCountProperty);
            set => SetValue(HistoryLineCountProperty, value);
        }

        public static readonly DependencyProperty HistoryLineCountProperty = DependencyProperty.Register(
            nameof(HistoryLineCount), typeof(int), typeof(SpectrumWaterfallView),
            new PropertyMetadata(200, OnAcquisitionSettingsChanged), value => (int)value is >= 1 and <= 1000);

        /// <summary>Gets or sets the shared comparison range in MHz. Supports two-way binding.</summary>
        public FrequencyRange? VisibleFrequencyRange
        {
            get => (FrequencyRange?)GetValue(VisibleFrequencyRangeProperty);
            set => SetValue(VisibleFrequencyRangeProperty, value);
        }

        public static readonly DependencyProperty VisibleFrequencyRangeProperty = DependencyProperty.Register(
            nameof(VisibleFrequencyRange), typeof(FrequencyRange), typeof(SpectrumWaterfallView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (target, args) =>
                {
                    var view = (SpectrumWaterfallView)target;
                    if (!view.publishingSelection && view.IsLoaded)
                    {
                        view.ApplyBoundRange((FrequencyRange?)args.NewValue);
                    }
                }));

        /// <summary>Gets or sets a zero-based row index to inspect. Null follows the live source.</summary>
        public long? SelectedHistoryRow
        {
            get => (long?)GetValue(SelectedHistoryRowProperty);
            set => SetValue(SelectedHistoryRowProperty, value);
        }

        public static readonly DependencyProperty SelectedHistoryRowProperty = DependencyProperty.Register(
            nameof(SelectedHistoryRow), typeof(long?), typeof(SpectrumWaterfallView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (target, args) =>
                {
                    var view = (SpectrumWaterfallView)target;
                    if (!view.publishingSelection && view.IsLoaded)
                    {
                        view.selectedRow = (long?)args.NewValue;
                        view.importedCapture = null;
                        view.ReturnToLiveButton.IsEnabled = view.selectedRow.HasValue;
                        view.UpdateComparison();
                    }
                }), value => value is null || (long)value >= 0);

        /// <summary>Gets the most recent spectrum from the live source.</summary>
        public SpectrumFrame? LatestSpectrumFrame => (SpectrumFrame?)GetValue(LatestSpectrumFrameProperty);
        private static readonly DependencyPropertyKey LatestSpectrumFramePropertyKey =
            RegisterOutput(nameof(LatestSpectrumFrame), typeof(SpectrumFrame));
        public static readonly DependencyProperty LatestSpectrumFrameProperty = LatestSpectrumFramePropertyKey.DependencyProperty;

        /// <summary>Gets the most recently applied batch of live waterfall rows.</summary>
        public TimedWaterfallBatch? LatestWaterfallBatch => (TimedWaterfallBatch?)GetValue(LatestWaterfallBatchProperty);
        private static readonly DependencyPropertyKey LatestWaterfallBatchPropertyKey =
            RegisterOutput(nameof(LatestWaterfallBatch), typeof(TimedWaterfallBatch));
        public static readonly DependencyProperty LatestWaterfallBatchProperty = LatestWaterfallBatchPropertyKey.DependencyProperty;

        /// <summary>Gets the wideband frame in the comparison panel.</summary>
        public SpectrumFrame? ComparisonSpectrumFrame => (SpectrumFrame?)GetValue(ComparisonSpectrumFrameProperty);
        private static readonly DependencyPropertyKey ComparisonSpectrumFramePropertyKey =
            RegisterOutput(nameof(ComparisonSpectrumFrame), typeof(SpectrumFrame));
        public static readonly DependencyProperty ComparisonSpectrumFrameProperty = ComparisonSpectrumFramePropertyKey.DependencyProperty;

        /// <summary>Gets the narrowband Zoom FFT frame in the comparison panel.</summary>
        public SpectrumFrame? ZoomSpectrumFrame => (SpectrumFrame?)GetValue(ZoomSpectrumFrameProperty);
        private static readonly DependencyPropertyKey ZoomSpectrumFramePropertyKey =
            RegisterOutput(nameof(ZoomSpectrumFrame), typeof(SpectrumFrame));
        public static readonly DependencyProperty ZoomSpectrumFrameProperty = ZoomSpectrumFramePropertyKey.DependencyProperty;

        /// <summary>Indicates whether the inspection panel is reading a saved capture.</summary>
        public bool IsFileCapture => (bool)GetValue(IsFileCaptureProperty);
        private static readonly DependencyPropertyKey IsFileCapturePropertyKey =
            RegisterOutput(nameof(IsFileCapture), typeof(bool));
        public static readonly DependencyProperty IsFileCaptureProperty = IsFileCapturePropertyKey.DependencyProperty;

        /// <summary>Indicates whether the selected fragment can be saved.</summary>
        public bool IsCaptureAvailable => (bool)GetValue(IsCaptureAvailableProperty);
        private static readonly DependencyPropertyKey IsCaptureAvailablePropertyKey =
            RegisterOutput(nameof(IsCaptureAvailable), typeof(bool));
        public static readonly DependencyProperty IsCaptureAvailableProperty = IsCaptureAvailablePropertyKey.DependencyProperty;

        private static DependencyPropertyKey RegisterOutput(string name, Type type) =>
            DependencyProperty.RegisterReadOnly(name, type, typeof(SpectrumWaterfallView), new PropertyMetadata());

        private static void OnAcquisitionSettingsChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
        {
            var view = (SpectrumWaterfallView)target;
            if (view.IsLoaded)
            {
                view.Restart();
            }
        }

        private void ApplyBoundRange(FrequencyRange? range)
        {
            var format = InspectionFormat;
            if (range is not null && range.EndMhz > format.CenterMhz - format.InspectionLimitMhz &&
                range.StartMhz < format.CenterMhz + format.InspectionLimitMhz)
            {
                spanMhz = range.EndMhz - range.StartMhz;
                centerMhz = range.StartMhz + spanMhz / 2;
            }
            else
            {
                centerMhz = format.CenterMhz;
                spanMhz = format.MaximumSpanMhz / 8;
            }
            UpdateComparison(retune: true);
        }

        private void PublishSelection()
        {
            publishingSelection = true;
            try
            {
                var range = VisibleFrequencyRange;
                if (range?.StartMhz != visibleRange.StartMhz || range?.EndMhz != visibleRange.EndMhz)
                {
                    SetCurrentValue(VisibleFrequencyRangeProperty, visibleRange);
                }
                if (SelectedHistoryRow != selectedRow)
                {
                    SetCurrentValue(SelectedHistoryRowProperty, selectedRow);
                }
                SetValue(IsFileCapturePropertyKey, importedCapture is not null);
            }
            finally
            {
                publishingSelection = false;
            }
        }
    }
}
