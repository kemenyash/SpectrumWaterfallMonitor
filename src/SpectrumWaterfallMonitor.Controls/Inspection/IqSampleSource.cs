using SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure;
using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace SpectrumWaterfallMonitor.Controls.Inspection
{
    /// <summary>Provides ordered, normalized complex I/Q samples for SpectrumWaterfallView.</summary>
    public abstract class IqSampleSource
    {
        /// <summary>Sets the sample rate and RF center for the lifetime of this source.</summary>
        protected IqSampleSource(int sampleRateHz, double centerFrequencyMhz)
        {
            Format = new IqStreamFormat(sampleRateHz, centerFrequencyMhz);
        }

        internal IqStreamFormat Format { get; }

        /// <summary>Gets the input sample rate in complex samples per second.</summary>
        public int SampleRateHz => Format.SampleRateHz;

        /// <summary>Gets the RF center frequency in MHz.</summary>
        public double CenterFrequencyMhz => Format.CenterMhz;

        /// <summary>
        /// Writes up to destination.Length contiguous samples and returns the count, or zero at
        /// end of stream. The view calls this serially off the UI thread. Honor cancellation
        /// promptly and stop using the destination when the operation completes.
        /// </summary>
        public abstract ValueTask<int> ReadAsync(Memory<Complex> destination, CancellationToken cancellationToken);
    }
}
