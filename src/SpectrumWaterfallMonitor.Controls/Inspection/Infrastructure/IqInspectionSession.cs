using SpectrumWaterfallMonitor.Core.Generation;
using SpectrumWaterfallMonitor.Core.Models;
using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure
{
    internal sealed class IqInspectionSession : IDisposable
    {
        public const int FftSize = 256;
        public const int MaximumDecimation = 64;
        public static readonly TimeSpan RowDuration = TimeSpan.FromMilliseconds(50);
        public static readonly int CapturePreRoll = new IqZoomSpectrumAnalyzer(FftSize, MaximumDecimation).RequiredSampleCount;
        private const double MinimumLevel = -65;
        private const double MaximumLevel = 5;
        private readonly TimedSpectrumFrameBuffer overview;
        private readonly CancellationTokenSource stop = new();
        private readonly IqSampleRingBuffer? ring;
        private readonly IqStreamFormat format;
        private InspectionRequest selection;
        private LiveFrame? latest;
        private Comparison? comparison;

        public IqInspectionSession(IqSampleSource? source, IqStreamFormat fallback, int historyRows, InspectionRequest initialSelection)
        {
            format = source?.Format ?? fallback;
            selection = initialSelection;
            overview = new TimedSpectrumFrameBuffer(RowDuration, historyRows);
            if (source is not null)
            {
                // Keep the full displayed history when it fits within the raw sample budget.
                var capacity = (int)Math.Min(8_388_608L, (historyRows + 4L) * format.SamplesPerRow + CapturePreRoll);
                ring = new IqSampleRingBuffer(capacity);
                ring.Append(new Complex[CapturePreRoll]);
            }
            Completion = Task.Run(() => RunAsync(source, stop.Token));
        }

        public Task Completion { get; }

        public void SetInspection(InspectionRequest value) => Volatile.Write(ref selection, value);

        public void Drain(out SpectrumFrame? spectrum, out TimedWaterfallBatch? waterfall) =>
            overview.Drain(out spectrum, out waterfall, out _);

        public Comparison? TakeComparison() => Interlocked.Exchange(ref comparison, null);

        public void Dispose() => stop.Cancel();

        private async Task RunAsync(IqSampleSource? source, CancellationToken cancellation)
        {
            var acquisition = source is null ? Task.CompletedTask : AcquireAsync(source, cancellation);
            var inspection = InspectAsync(cancellation);
            var first = await Task.WhenAny(acquisition, inspection).ConfigureAwait(false);
            if (first.IsFaulted)
            {
                stop.Cancel();
            }

            try
            {
                await Task.WhenAll(acquisition, inspection).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
            }
        }

        private async Task AcquireAsync(IqSampleSource source, CancellationToken cancellation)
        {
            var analyzer = new IqSpectrumAnalyzer(FftSize);
            var rowSamples = new Complex[format.SamplesPerRow];
            for (long row = 0; !cancellation.IsCancellationRequested; row++)
            {
                var filled = 0;
                while (filled < rowSamples.Length)
                {
                    var count = await source.ReadAsync(rowSamples.AsMemory(filled), cancellation).ConfigureAwait(false);
                    if (count == 0)
                    {
                        return;
                    }
                    if (count < 0 || count > rowSamples.Length - filled)
                    {
                        throw new InvalidOperationException("The I/Q source returned an invalid sample count.");
                    }
                    filled += count;
                }

                ring!.Append(rowSamples);
                var rowTimestamp = RowDuration * row;
                SpectrumFrame? wide = null;
                for (var offset = 0; ; offset = Math.Min(offset + FftSize, rowSamples.Length - FftSize))
                {
                    wide = AnalyzeWide(analyzer, rowSamples.AsSpan(offset, FftSize), format);
                    overview.Add(wide, rowTimestamp + TimeSpan.FromSeconds(offset / (double)format.SampleRateHz));
                    if (offset == rowSamples.Length - FftSize)
                    {
                        break;
                    }
                }

                overview.AdvanceTo(RowDuration * (row + 1));
                Volatile.Write(ref latest, new LiveFrame(row, wide));
                await Task.Yield();
            }
        }

        private async Task InspectAsync(CancellationToken cancellation)
        {
            var wideAnalyzer = new IqSpectrumAnalyzer(FftSize);
            var zoomAnalyzer = new IqZoomSpectrumAnalyzer(FftSize, MaximumDecimation);
            var liveSamples = new Complex[CapturePreRoll + format.SamplesPerRow];
            using var timer = new PeriodicTimer(RowDuration);
            long? pinnedRow = null;
            IqCapture? imported = null;
            ReadOnlyMemory<Complex> pinned = default;
            InspectionRequest? previousRequest = null;
            long previousLiveRow = -1;
            while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
            {
                var request = Volatile.Read(ref selection);
                var live = Volatile.Read(ref latest);
                if (ring is not null && request.Imported is null && request.RowIndex is long wanted &&
                    (live is null || wanted > live.Row))
                {
                    continue;
                }
                if (request == previousRequest &&
                    (request.RowIndex.HasValue || live is null || live.Row == previousLiveRow))
                {
                    continue;
                }
                previousRequest = request;
                var analysisFormat = request.Imported?.Format ?? format;
                if (request.RowIndex != pinnedRow || !ReferenceEquals(request.Imported, imported))
                {
                    pinnedRow = request.RowIndex;
                    imported = request.Imported;
                    pinned = default;
                    if (imported is not null)
                    {
                        pinned = imported.Samples;
                    }
                    else if (pinnedRow is long selected && live is not null && selected <= live.Row)
                    {
                        var snapshot = new Complex[liveSamples.Length];
                        if (ring!.TryCopy(selected * format.SamplesPerRow, snapshot))
                        {
                            pinned = snapshot;
                        }
                    }
                }

                if (zoomAnalyzer.DecimationFactor != request.Decimation)
                {
                    zoomAnalyzer = new IqZoomSpectrumAnalyzer(FftSize, request.Decimation);
                }

                if (pinnedRow is null)
                {
                    if (live is not null && ring!.TryCopy(live.Row * format.SamplesPerRow, liveSamples))
                    {
                        previousLiveRow = live.Row;
                        PublishComparison(live.Row, request, live.Wide, liveSamples, zoomAnalyzer, analysisFormat);
                    }
                }
                else if (!pinned.IsEmpty)
                {
                    var end = FindStrongestWindowEnd(wideAnalyzer, pinned.Span, zoomAnalyzer.RequiredSampleCount,
                        request.CenterMhz, analysisFormat);
                    var frozenWide = AnalyzeWide(wideAnalyzer, pinned.Span.Slice(end - FftSize, FftSize), analysisFormat);
                    PublishComparison(pinnedRow.Value, request, frozenWide, pinned.Span[..end],
                        zoomAnalyzer, analysisFormat, pinned);
                }
                else
                {
                    Interlocked.Exchange(ref comparison, new Comparison
                    {
                        RowIndex = pinnedRow.Value,
                        Selection = request,
                        Format = analysisFormat
                    });
                }
            }
        }

        private static SpectrumFrame AnalyzeWide(IqSpectrumAnalyzer analyzer, ReadOnlySpan<Complex> samples, IqStreamFormat sourceFormat) =>
            analyzer.Analyze(samples, sourceFormat.SampleRateHz, sourceFormat.CenterMhz, 0, MinimumLevel, MaximumLevel);

        private void PublishComparison(long row, InspectionRequest request, SpectrumFrame wide,
            ReadOnlySpan<Complex> samples, IqZoomSpectrumAnalyzer analyzer, IqStreamFormat sourceFormat,
            ReadOnlyMemory<Complex> snapshot = default)
        {
            var narrow = analyzer.Analyze(samples[^analyzer.RequiredSampleCount..],
                sourceFormat.SampleRateHz, sourceFormat.CenterMhz, request.CenterMhz, 0, MinimumLevel, MaximumLevel);
            Interlocked.Exchange(ref comparison, new Comparison
            {
                RowIndex = row,
                Selection = request,
                Format = sourceFormat,
                Wide = wide,
                Narrow = narrow,
                Snapshot = snapshot
            });
        }

        private static int FindStrongestWindowEnd(IqSpectrumAnalyzer analyzer, ReadOnlySpan<Complex> capture,
            int windowLength, double selectedCenterMhz, IqStreamFormat sourceFormat)
        {
            var prefix = new double[sourceFormat.SamplesPerRow / FftSize + 1];
            var binWidthMhz = sourceFormat.SampleRateHz / (FftSize * 1_000_000.0);
            var centerBin = (int)Math.Round((selectedCenterMhz - sourceFormat.CenterMhz) / binWidthMhz) + FftSize / 2;
            for (var frame = 0; frame < prefix.Length - 1; frame++)
            {
                var bins = AnalyzeWide(analyzer, capture.Slice(CapturePreRoll + frame * FftSize, FftSize), sourceFormat).PowerDbmValues;
                var energy = 0.0;
                for (var bin = Math.Max(0, centerBin - 2); bin <= Math.Min(bins.Length - 1, centerBin + 2); bin++)
                {
                    energy += Math.Pow(10, bins[bin] / 10);
                }
                prefix[frame + 1] = prefix[frame] + energy;
            }

            var framesPerWindow = Math.Min(prefix.Length - 1, (windowLength + FftSize - 1) / FftSize);
            var best = double.NegativeInfinity;
            var bestFrame = 1;
            for (var frame = 1; frame < prefix.Length; frame++)
            {
                var energy = prefix[frame] - prefix[Math.Max(0, frame - framesPerWindow)];
                if (energy > best)
                {
                    best = energy;
                    bestFrame = frame;
                }
            }

            return CapturePreRoll + bestFrame * FftSize;
        }

        private sealed record LiveFrame(long Row, SpectrumFrame Wide);
        public sealed record InspectionRequest(int Decimation, double CenterMhz, long? RowIndex = null, IqCapture? Imported = null);
        public sealed class Comparison
        {
            public required long RowIndex { get; init; }
            public required InspectionRequest Selection { get; init; }
            public required IqStreamFormat Format { get; init; }
            public SpectrumFrame? Wide { get; init; }
            public SpectrumFrame? Narrow { get; init; }
            public ReadOnlyMemory<Complex> Snapshot { get; init; }
        }
    }
}

