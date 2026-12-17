using SpectrumWaterfallMonitor.Core.Models;
using System;
using System.Numerics;

namespace SpectrumWaterfallMonitor.Core.Generation
{
    /// <summary>Computes a centered spectrum from a block of complex I/Q samples.</summary>
    public sealed class IqSpectrumAnalyzer
    {
        private readonly double[] window;
        private readonly Complex[] twiddles;
        private readonly double amplitudeScale;

        /// <summary>
        /// Creates a radix-2 FFT analyzer. A periodic Hann window is applied by default.
        /// </summary>
        public IqSpectrumAnalyzer(int fftSize, bool applyHannWindow = true)
        {
            if (fftSize < 2 || !BitOperations.IsPow2(fftSize))
            {
                throw new ArgumentOutOfRangeException(nameof(fftSize), "Use a power of two of at least two.");
            }

            window = new double[fftSize];
            twiddles = new Complex[fftSize / 2];
            var sum = 0.0;
            for (var i = 0; i < fftSize; i++)
            {
                var phase = 2 * Math.PI * i / fftSize;
                window[i] = applyHannWindow ? 0.5 - 0.5 * Math.Cos(phase) : 1.0;
                sum += window[i];
                if (i < twiddles.Length)
                {
                    twiddles[i] = new Complex(Math.Cos(phase), -Math.Sin(phase));
                }
            }

            amplitudeScale = 1.0 / sum;
        }

        /// <summary>The number of complex samples used for one spectrum.</summary>
        public int FftSize => window.Length;

        /// <summary>
        /// Returns bin-centered, coherent-gain-corrected levels. Set fullScalePowerDbm to the calibrated
        /// dBm level of a unit-amplitude complex tone. Using zero as the reference gives relative dBFS.
        /// The display floor and ceiling use the same reference as the returned levels.
        /// </summary>
        public SpectrumFrame Analyze(ReadOnlySpan<Complex> samples, double sampleRateHz,
            double centerFrequencyMhz, double fullScalePowerDbm, double minimumPowerDbm, double maximumPowerDbm)
        {
            if (samples.Length != FftSize)
            {
                throw new ArgumentException("The sample count must match the FFT size.", nameof(samples));
            }

            if (!double.IsFinite(sampleRateHz) || sampleRateHz <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
            }

            if (!double.IsFinite(centerFrequencyMhz) || !double.IsFinite(fullScalePowerDbm) ||
                !double.IsFinite(minimumPowerDbm) || !double.IsFinite(maximumPowerDbm) ||
                maximumPowerDbm <= minimumPowerDbm)
            {
                throw new ArgumentException("Use finite frequency and level settings with an increasing display range.");
            }

            var spectrum = new Complex[FftSize];
            for (int i = 0, reversed = 0; i < FftSize; i++)
            {
                spectrum[reversed] = samples[i] * window[i];
                var bit = FftSize >> 1;
                while (bit > 0 && (reversed & bit) != 0)
                {
                    reversed ^= bit;
                    bit >>= 1;
                }
                reversed ^= bit;
            }

            for (var length = 2; ; length *= 2)
            {
                var half = length / 2;
                var step = FftSize / length;
                for (var start = 0; start < FftSize; start += length)
                {
                    for (var j = 0; j < half; j++)
                    {
                        var even = spectrum[start + j];
                        var odd = spectrum[start + j + half] * twiddles[j * step];
                        spectrum[start + j] = even + odd;
                        spectrum[start + j + half] = even - odd;
                    }
                }

                if (length == FftSize)
                {
                    break;
                }
            }

            var powers = new double[FftSize];
            for (var i = 0; i < FftSize; i++)
            {
                var magnitude = spectrum[(i + FftSize / 2) % FftSize].Magnitude * amplitudeScale;
                powers[i] = Math.Max(minimumPowerDbm, fullScalePowerDbm + 20 * Math.Log10(magnitude));
            }

            var sampleRateMhz = sampleRateHz / 1_000_000;
            return new SpectrumFrame(centerFrequencyMhz - sampleRateMhz / 2,
                centerFrequencyMhz + (0.5 - 1.0 / FftSize) * sampleRateMhz,
                minimumPowerDbm, maximumPowerDbm, powers);
        }
    }
}
