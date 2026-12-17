using System;

namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>A finite, increasing frequency range in MHz.</summary>
    public sealed class FrequencyRange
    {
        /// <summary>Creates a range from its lower and upper frequency in MHz.</summary>
        public FrequencyRange(double startMhz, double endMhz)
        {
            if (!double.IsFinite(startMhz) || !double.IsFinite(endMhz) ||
                !double.IsFinite(endMhz - startMhz) || endMhz <= startMhz)
            {
                throw new ArgumentException("The frequency range must be finite and increasing.");
            }

            StartMhz = startMhz;
            EndMhz = endMhz;
        }

        /// <summary>The lower frequency in MHz.</summary>
        public double StartMhz { get; }

        /// <summary>The upper frequency in MHz.</summary>
        public double EndMhz { get; }
    }
}
