using SpectrumWaterfallMonitor.Core.Generation;
using Xunit;

namespace SpectrumWaterfallMonitor.Core.Tests;

public class SpectrumGeneratorTests
{
    [Fact]
    public void Constructor_Throws_WhenBinCountIsTooSmall()
    {
        var options = new SpectrumGeneratorOptions(
            BinCount: 1,
            FrequencyStartMhz: 90.0,
            FrequencyEndMhz: 110.0,
            MinimumPowerDbm: -120.0,
            MaximumPowerDbm: -20.0,
            BasePowerDbm: -100.0,
            NoiseStdDb: 0.0,
            DriftStdDbPerFrame: 0.0,
            UpdateRateHz: 20);

        Assert.Throws<ArgumentOutOfRangeException>(() => new SpectrumGenerator(options));
    }

    [Fact]
    public void CreateNextFrame_ReturnsValuesWithinConfiguredRange()
    {
        var options = new SpectrumGeneratorOptions(
            BinCount: 64,
            FrequencyStartMhz: 90.0,
            FrequencyEndMhz: 110.0,
            MinimumPowerDbm: -120.0,
            MaximumPowerDbm: -20.0,
            BasePowerDbm: -100.0,
            NoiseStdDb: 3.0,
            DriftStdDbPerFrame: 0.0,
            UpdateRateHz: 20);

        var generator = new SpectrumGenerator(options, randomSeed: 1234);
        var frame = generator.CreateNextFrame();

        Assert.Equal(options.BinCount, frame.PowerDbmValues.Length);
        Assert.Equal(options.FrequencyStartMhz, frame.FrequencyStartMhz);
        Assert.Equal(options.FrequencyEndMhz, frame.FrequencyEndMhz);

        Assert.All(frame.PowerDbmValues, value =>
        {
            Assert.InRange(value, options.MinimumPowerDbm, options.MaximumPowerDbm);
        });
    }

    [Fact]
    public void CreateNextFrame_IsDeterministic_ForSameSeedAndOptions()
    {
        var options = new SpectrumGeneratorOptions(
            BinCount: 32,
            FrequencyStartMhz: 100.0,
            FrequencyEndMhz: 104.0,
            MinimumPowerDbm: -120.0,
            MaximumPowerDbm: -10.0,
            BasePowerDbm: -95.0,
            NoiseStdDb: 1.5,
            DriftStdDbPerFrame: 0.05,
            UpdateRateHz: 10)
        {
            Peaks =
            [
                new SpectrumPeakOptions(
                    CenterMhz: 101.0,
                    WidthMhz: 0.15,
                    PeakPowerDbm: -30.0,
                    PowerFadingStdDbPerFrame: 0.01)
            ]
        };

        var generatorA = new SpectrumGenerator(options, randomSeed: 777);
        var generatorB = new SpectrumGenerator(options, randomSeed: 777);

        var frameA = generatorA.CreateNextFrame();
        var frameB = generatorB.CreateNextFrame();

        Assert.Equal(frameA.PowerDbmValues, frameB.PowerDbmValues);
    }
}
