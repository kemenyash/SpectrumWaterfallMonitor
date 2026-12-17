using SpectrumWaterfallMonitor.Core.Models;
using System;
using System.Numerics;

namespace SpectrumWaterfallMonitor.Core.Generation
{
    /// <summary>
    /// Analyzes a narrow band by translating it to baseband, filtering, and decimating before the FFT.
    /// </summary>
    public sealed class IqZoomSpectrumAnalyzer
    {
        private readonly IqSpectrumAnalyzer analyzer;
        private readonly double[] filter;

        /// <summary>
        /// Creates a block analyzer. The FIR transition band begins before the decimated Nyquist edges.
        /// </summary>
        public IqZoomSpectrumAnalyzer(int fftSize, int decimationFactor, bool applyHannWindow = true)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(decimationFactor, 2);
            analyzer = new IqSpectrumAnalyzer(fftSize, applyHannWindow);
            DecimationFactor = decimationFactor;
            var filterLength = checked(32 * decimationFactor + 1);
            RequiredSampleCount = checked((fftSize - 1) * decimationFactor + filterLength);
            filter = CreateFilter(filterLength, 0.4 / decimationFactor);
        }

        /// <summary>The factor by which the input sample rate is reduced.</summary>
        public int DecimationFactor { get; }

        /// <summary>The input block length, including the samples needed to settle the FIR.</summary>
        public int RequiredSampleCount { get; }

        /// <summary>
        /// Computes the spectrum around zoomCenterMhz. The requested output band must fit within
        /// the input Nyquist band. Levels near the output band edges are attenuated by the FIR.
        /// </summary>
        public SpectrumFrame Analyze(ReadOnlySpan<Complex> samples, double sampleRateHz,
            double inputCenterMhz, double zoomCenterMhz, double fullScalePowerDbm,
            double minimumPowerDbm, double maximumPowerDbm)
        {
            if (samples.Length != RequiredSampleCount)
            {
                throw new ArgumentException("Use exactly RequiredSampleCount complex samples.", nameof(samples));
            }

            if (!double.IsFinite(sampleRateHz) || sampleRateHz <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
            }

            var outputRate = sampleRateHz / DecimationFactor;
            var offsetHz = (zoomCenterMhz - inputCenterMhz) * 1_000_000;
            var maximumOffsetHz = (sampleRateHz - outputRate) / 2;
            if (!double.IsFinite(offsetHz) || Math.Abs(offsetHz) > maximumOffsetHz + sampleRateHz * 1e-10)
            {
                throw new ArgumentOutOfRangeException(nameof(zoomCenterMhz), "The zoom band must fit inside the input band.");
            }

            var mixed = new Complex[samples.Length];
            var phaseStep = -2 * Math.PI * (offsetHz / sampleRateHz);
            for (var i = 0; i < mixed.Length; i++)
            {
                var (sine, cosine) = Math.SinCos(phaseStep * i);
                mixed[i] = samples[i] * new Complex(cosine, sine);
            }

            var decimated = new Complex[analyzer.FftSize];
            for (var i = 0; i < decimated.Length; i++)
            {
                var start = i * DecimationFactor;
                var sum = Complex.Zero;
                for (var tap = 0; tap < filter.Length; tap++)
                {
                    sum += mixed[start + tap] * filter[tap];
                }

                decimated[i] = sum;
            }

            return analyzer.Analyze(decimated, outputRate, zoomCenterMhz, fullScalePowerDbm,
                minimumPowerDbm, maximumPowerDbm);
        }

        private static double[] CreateFilter(int length, double cutoff)
        {
            var coefficients = new double[length];
            var center = length / 2;
            var gain = 0.0;
            for (var i = 0; i < coefficients.Length; i++)
            {
                var distance = i - center;
                var sinc = distance == 0 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * distance) / (Math.PI * distance);
                var phase = 2 * Math.PI * i / (length - 1);
                var blackman = 0.42 - 0.5 * Math.Cos(phase) + 0.08 * Math.Cos(2 * phase);
                coefficients[i] = sinc * blackman;
                gain += coefficients[i];
            }

            for (var i = 0; i < coefficients.Length; i++)
            {
                coefficients[i] /= gain;
            }

            return coefficients;
        }
    }
}
