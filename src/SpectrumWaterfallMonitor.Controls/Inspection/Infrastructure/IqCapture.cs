using System;
using System.Numerics;

namespace SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure
{
    internal sealed class IqCapture
    {
        public required long RowIndex { get; init; }
        public required double CenterMhz { get; init; }
        public required double SpanMhz { get; init; }
        public required int Decimation { get; init; }
        public required double AnalysisCenterMhz { get; init; }
        public required ReadOnlyMemory<Complex> Samples { get; init; }
        public required IqStreamFormat Format { get; init; }
    }
}
