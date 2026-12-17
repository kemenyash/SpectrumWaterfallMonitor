using System;
using System.Diagnostics.CodeAnalysis;

namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>
    /// Collects frames from a single ordered stream for a display that updates at its own cadence.
    /// </summary>
    public sealed class SpectrumFrameBuffer
    {
        private readonly object gate = new();
        private SpectrumFrame? latest;
        private double[]? peaks;
        private int frameCount;

        /// <summary>
        /// Adds the next frame. Treat its values as read-only after submitting it.
        /// A change to the frequency range or bin count starts a new group.
        /// </summary>
        public void Add(SpectrumFrame frame)
        {
            ArgumentNullException.ThrowIfNull(frame);
            var values = frame.PowerDbmValues;
            lock (gate)
            {
                if (latest is null ||
                    latest.PowerDbmValues.Length != values.Length ||
                    !latest.FrequencyStartMhz.Equals(frame.FrequencyStartMhz) ||
                    !latest.FrequencyEndMhz.Equals(frame.FrequencyEndMhz))
                {
                    peaks = null;
                    frameCount = 0;
                }
                else
                {
                    peaks ??= (double[])latest.PowerDbmValues.Clone();
                    for (var i = 0; i < values.Length; i++)
                    {
                        var value = values[i];
                        if (value > peaks[i] || double.IsNaN(peaks[i]))
                        {
                            peaks[i] = value;
                        }
                    }
                }

                latest = frame;
                frameCount++;
            }
        }

        /// <summary>
        /// Takes the newest frame for the spectrum and the per-bin maxima for one waterfall row.
        /// Groups are returned in submission order, with one group per successful call.
        /// </summary>
        public bool TryTake(
            [NotNullWhen(true)] out SpectrumFrame? spectrum,
            [NotNullWhen(true)] out SpectrumFrame? waterfall,
            out int count)
        {
            double[]? peakValues;
            lock (gate)
            {
                spectrum = latest;
                peakValues = peaks;
                count = frameCount;
                latest = null;
                peaks = null;
                frameCount = 0;
            }

            waterfall = spectrum;
            if (spectrum is not null && peakValues is not null)
            {
                waterfall = new SpectrumFrame(
                    spectrum.FrequencyStartMhz,
                    spectrum.FrequencyEndMhz,
                    spectrum.MinimumPowerDbm,
                    spectrum.MaximumPowerDbm,
                    peakValues);
            }

            return spectrum is not null;
        }
    }
}
