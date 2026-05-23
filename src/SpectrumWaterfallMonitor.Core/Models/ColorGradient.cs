using SpectrumWaterfallMonitor.Core.Records;
using System.Collections.Generic;

namespace SpectrumWaterfallMonitor.Core.Models
{
    internal sealed class ColorGradient
    {
        public IReadOnlyList<GradientStopModel> Stops { get; }

        public ColorGradient(IReadOnlyList<GradientStopModel> stops)
        {
            Stops = stops;
        }
    }
}
