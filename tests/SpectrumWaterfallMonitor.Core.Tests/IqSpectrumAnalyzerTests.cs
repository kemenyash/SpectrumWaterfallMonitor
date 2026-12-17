using SpectrumWaterfallMonitor.Core.Generation;
using System.Numerics;
using Xunit;

namespace SpectrumWaterfallMonitor.Core.Tests;

public class IqSpectrumAnalyzerTests
{
    [Theory]
    [InlineData(9, true)]
    [InlineData(-9, true)]
    [InlineData(9, false)]
    public void Analyze_FindsSignedToneFrequencyAndCalibratedPower(int toneBin, bool hann)
    {
        const int count = 128;
        var analyzer = new IqSpectrumAnalyzer(count, hann);
        var samples = Enumerable.Range(0, count)
            .Select(i => Complex.FromPolarCoordinates(0.5, 2 * Math.PI * toneBin * i / count))
            .ToArray();

        var frame = analyzer.Analyze(samples, 128_000, 100, -20, -140, 0);
        var peak = Array.IndexOf(frame.PowerDbmValues, frame.PowerDbmValues.Max());
        Assert.Equal(count / 2 + toneBin, peak);
        Assert.Equal(100 + toneBin * 0.001, frame.FrequencyStartMhz + peak * 0.001, 9);
        Assert.Equal(-20 + 20 * Math.Log10(0.5), frame.PowerDbmValues[peak], 9);
        Assert.Equal(100.063, frame.FrequencyEndMhz, 9);
    }

    [Fact]
    public void Analyze_UsesTheFloorForSilenceAndRejectsWrongBlockSize()
    {
        var analyzer = new IqSpectrumAnalyzer(16);
        var frame = analyzer.Analyze(new Complex[16], 16_000, 100, 0, -120, 0);
        Assert.All(frame.PowerDbmValues, value => Assert.Equal(-120, value));
        Assert.Throws<ArgumentException>(() => analyzer.Analyze(new Complex[15], 16_000, 100, 0, -120, 0));
    }
}
