using System;
using System.Collections.Generic;

namespace SpectrumWaterfallMonitor.Core.Generation
{
    /// <summary>
    /// Describes the parameters used by <see cref="SpectrumGenerator"/> to produce synthetic frames.
    /// </summary>
    public record SpectrumGeneratorOptions(
        int BinCount,
        double FrequencyStartMhz,
        double FrequencyEndMhz,
        double MinimumPowerDbm,
        double MaximumPowerDbm,
        double BasePowerDbm,
        double NoiseStdDb,
        double DriftStdDbPerFrame,
        int UpdateRateHz)
    {
        /// <summary>
        /// Gets or sets the peaks that should be mixed into the generated frame.
        /// </summary>
        public IReadOnlyList<SpectrumPeakOptions> Peaks { get; set; } = Array.Empty<SpectrumPeakOptions>();
    }
}
