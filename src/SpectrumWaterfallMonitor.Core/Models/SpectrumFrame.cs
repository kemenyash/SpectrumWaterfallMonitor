using System;

namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>
    /// Represents a single spectrum snapshot that can be rendered by the controls.
    /// </summary>
    public sealed class SpectrumFrame
    {
        /// <summary>
        /// Gets the first frequency represented by the frame, in MHz.
        /// </summary>
        public double FrequencyStartMhz { get; }

        /// <summary>
        /// Gets the last frequency represented by the frame, in MHz.
        /// </summary>
        public double FrequencyEndMhz { get; }

        /// <summary>
        /// Gets the minimum expected power value for the frame, in dBm.
        /// </summary>
        public double MinimumPowerDbm { get; }

        /// <summary>
        /// Gets the maximum expected power value for the frame, in dBm.
        /// </summary>
        public double MaximumPowerDbm { get; }

        /// <summary>
        /// Gets the per-bin power values for the frame, in dBm.
        /// </summary>
        public double[] PowerDbmValues { get; }

        /// <summary>
        /// Initializes a new <see cref="SpectrumFrame"/> instance.
        /// </summary>
        public SpectrumFrame(
            double frequencyStartMhz,
            double frequencyEndMhz,
            double minimumPowerDbm,
            double maximumPowerDbm,
            double[] powerDbmValues)
        {
            PowerDbmValues = powerDbmValues ?? throw new ArgumentNullException(nameof(powerDbmValues));
            FrequencyStartMhz = frequencyStartMhz;
            FrequencyEndMhz = frequencyEndMhz;
            MinimumPowerDbm = minimumPowerDbm;
            MaximumPowerDbm = maximumPowerDbm;
        }
    }
}
