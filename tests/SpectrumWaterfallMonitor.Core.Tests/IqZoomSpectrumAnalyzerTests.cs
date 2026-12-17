using SpectrumWaterfallMonitor.Core.Generation;
using System.Numerics;
using Xunit;

namespace SpectrumWaterfallMonitor.Core.Tests;

public class IqZoomSpectrumAnalyzerTests
{
    private const int FftSize = 256;
    private const int SampleRate = 256_000;
    private const double CenterMhz = 100;

    [Fact]
    public void ZoomFft_SeparatesTwoTonesThatShareTheWideSpectrumPeak()
    {
        var zoom = new IqZoomSpectrumAnalyzer(FftSize, 8);
        var input = Enumerable.Range(0, zoom.RequiredSampleCount)
            .Select(i => Tone(250, i, 0.5) + Tone(-250, i, 0.5)).ToArray();

        var wide = new IqSpectrumAnalyzer(FftSize).Analyze(input.AsSpan(0, FftSize),
            SampleRate, CenterMhz, 0, -120, 0);
        var narrow = zoom.Analyze(input, SampleRate, CenterMhz, CenterMhz, 0, -120, 0);

        Assert.Equal(new[] { 128 }, PeaksAbove(wide.PowerDbmValues, -20));
        Assert.Equal(new[] { 126, 130 }, PeaksAbove(narrow.PowerDbmValues, -20));
        Assert.Equal(125, (narrow.FrequencyEndMhz - narrow.FrequencyStartMhz) * 1_000_000 / (FftSize - 1), 6);
    }

    [Fact]
    public void ZoomFft_TranslatesAnOffCenterToneAndRejectsAnAliasingInterferer()
    {
        var zoom = new IqZoomSpectrumAnalyzer(FftSize, 8);
        var input = Enumerable.Range(0, zoom.RequiredSampleCount)
            .Select(i => Tone(48_250, i, 0.5) + Tone(80_000, i, 1)).ToArray();

        var frame = zoom.Analyze(input, SampleRate, CenterMhz, CenterMhz + 0.048, 0, -140, 0);
        var peak = Assert.Single(PeaksAbove(frame.PowerDbmValues, -30));
        Assert.Equal(130, peak);
        Assert.InRange(frame.PowerDbmValues[peak], -6.05, -5.99);
        Assert.True(frame.PowerDbmValues[128] < -60);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            zoom.Analyze(input, SampleRate, CenterMhz, CenterMhz + 0.125, 0, -140, 0));
    }

    private static Complex Tone(double hz, int index, double amplitude) =>
        Complex.FromPolarCoordinates(amplitude, 2 * Math.PI * hz * index / SampleRate);

    private static int[] PeaksAbove(double[] bins, double threshold) =>
        Enumerable.Range(1, bins.Length - 2)
            .Where(i => bins[i] > threshold && bins[i] > bins[i - 1] && bins[i] >= bins[i + 1])
            .ToArray();
}
