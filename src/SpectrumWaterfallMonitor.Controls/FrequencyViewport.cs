using SpectrumWaterfallMonitor.Core.Models;
using System;

namespace SpectrumWaterfallMonitor.Controls
{
    internal static class FrequencyViewport
    {
        public static bool TryResolve(FrequencyRange? range, double firstMhz, double lastMhz,
            out double start, out double end)
        {
            start = 0;
            end = 1;
            if (range is null)
            {
                return true;
            }

            var width = lastMhz - firstMhz;
            if (!double.IsFinite(width) || width <= 0)
            {
                return false;
            }

            start = Math.Clamp((range.StartMhz - firstMhz) / width, 0, 1);
            end = Math.Clamp((range.EndMhz - firstMhz) / width, 0, 1);
            return end - start >= 1e-12;
        }
    }
}
