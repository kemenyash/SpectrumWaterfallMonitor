using System;

namespace SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure
{
    internal sealed record IqStreamFormat
    {
        public IqStreamFormat(int sampleRateHz, double centerMhz)
        {
            if (sampleRateHz < 5120 || sampleRateHz > 20_000_000 || sampleRateHz % 20 != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRateHz),
                    "Use a multiple of 20 Hz between 5,120 and 20,000,000 Hz.");
            }
            if (!double.IsFinite(centerMhz) || centerMhz + sampleRateHz / 2_000_000.0 <= centerMhz)
            {
                throw new ArgumentOutOfRangeException(nameof(centerMhz));
            }
            SampleRateHz = sampleRateHz;
            CenterMhz = centerMhz;
        }

        public int SampleRateHz { get; }
        public double CenterMhz { get; }
        public int SamplesPerRow => SampleRateHz / 20;
        private double Scale => SampleRateHz / 256_000.0;
        public double MinimumSpanMhz => 0.0005 * Scale;
        public double MaximumSpanMhz => 0.032 * Scale;
        public double InspectionLimitMhz => 0.100 * Scale;
        public double OverviewStartMhz => CenterMhz - SampleRateHz / 2_000_000.0;
        public double OverviewWidthMhz => (1 - 1.0 / IqInspectionSession.FftSize) * SampleRateHz / 1_000_000;
        public double CenterMarginMhz(int decimation) => SampleRateHz * (1 - 1.0 / decimation) / 2_000_000;
    }
}
