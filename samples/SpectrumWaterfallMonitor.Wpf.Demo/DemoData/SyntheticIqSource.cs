using SpectrumWaterfallMonitor.Controls.Inspection;
using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace SpectrumWaterfallMonitor.Wpf.Demo.DemoData
{
    public sealed class SyntheticIqSource : IqSampleSource
    {
        private long nextSample;

        public SyntheticIqSource() : base(256_000, 100)
        {
        }

        public override async ValueTask<int> ReadAsync(Memory<Complex> destination, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(destination.Length / (double)SampleRateHz), cancellationToken)
                .ConfigureAwait(false);
            Fill(destination.Span, nextSample);
            nextSample += destination.Length;
            return destination.Length;
        }

        private void Fill(Span<Complex> target, long startSample)
        {
            for (var i = 0; i < target.Length; i++)
            {
                var time = (startSample + i) / (double)SampleRateHz;
                var phase = 2 * Math.PI * 250 * time;
                var drift = 2 * Math.PI * 42_000 * time + 1400 * Math.Sin(2 * Math.PI * 0.7 * time);
                target[i] = Complex.FromPolarCoordinates(0.65, phase) +
                    Complex.FromPolarCoordinates(0.24, -phase) + Complex.FromPolarCoordinates(0.23, drift);
                if (time % 3.5 is >= 0.820 and < 0.832)
                {
                    target[i] += Complex.FromPolarCoordinates(0.65, 2 * Math.PI * -43_000 * time) +
                        Complex.FromPolarCoordinates(0.24, 2 * Math.PI * -42_500 * time);
                }
            }
        }
    }
}
