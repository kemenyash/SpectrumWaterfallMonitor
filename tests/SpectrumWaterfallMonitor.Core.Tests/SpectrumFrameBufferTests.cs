using SpectrumWaterfallMonitor.Core.Models;
using Xunit;

namespace SpectrumWaterfallMonitor.Core.Tests;

public class SpectrumFrameBufferTests
{
    [Fact]
    public async Task TryTake_ReturnsConsecutiveGroupsWhileTheProducerIsRunning()
    {
        const int totalFrames = 1000;
        var buffer = new SpectrumFrameBuffer();
        var producer = Task.Run(() =>
        {
            for (var sequence = 1; sequence <= totalFrames; sequence++)
            {
                buffer.Add(new SpectrumFrame(90, 110, -1000, 1000, [sequence, -sequence]));
            }
        });

        var consumed = 0;
        while (consumed < totalFrames)
        {
            if (!buffer.TryTake(out var latest, out var waterfall, out var count))
            {
                Assert.False(producer.IsFaulted);
                await Task.Yield();
                continue;
            }

            var first = consumed + 1;
            consumed += count;
            Assert.Equal(new double[] { consumed, -consumed }, latest.PowerDbmValues);
            Assert.Equal(new double[] { consumed, -first }, waterfall.PowerDbmValues);
        }

        await producer;
        Assert.False(buffer.TryTake(out _, out _, out _));
    }

    [Fact]
    public void TryTake_KeepsEarlierPeaksAndUsesLatestFrameForSpectrum()
    {
        var buffer = new SpectrumFrameBuffer();
        var first = new SpectrumFrame(90, 110, -120, -20, [-21, -110]);
        var latest = new SpectrumFrame(90, 110, -120, -20, [-95, -41]);
        buffer.Add(first);
        buffer.Add(latest);

        Assert.True(buffer.TryTake(out var spectrum, out var waterfall, out var count));
        Assert.Same(latest, spectrum);
        Assert.Equal(new double[] { -21, -41 }, waterfall!.PowerDbmValues);
        Assert.Equal(2, count);
        Assert.False(buffer.TryTake(out _, out _, out _));

        buffer.Add(latest);
        Assert.True(buffer.TryTake(out _, out waterfall, out count));
        Assert.Same(latest, waterfall);
        Assert.Equal(1, count);
    }

    [Fact]
    public void Add_StartsFreshWhenTheFrequencyRangeOrBinCountChanges()
    {
        var buffer = new SpectrumFrameBuffer();
        buffer.Add(new SpectrumFrame(90, 110, -120, -20, [-21, -22]));
        buffer.Add(new SpectrumFrame(100, 120, -120, -20, [-92, -93]));
        Assert.True(buffer.TryTake(out _, out var waterfall, out var count));
        Assert.Equal(new double[] { -92, -93 }, waterfall!.PowerDbmValues);
        Assert.Equal(1, count);

        buffer.Add(new SpectrumFrame(100, 120, -120, -20, [-22, -23]));
        buffer.Add(new SpectrumFrame(100, 120, -120, -20, [-95]));
        Assert.True(buffer.TryTake(out _, out waterfall, out count));
        Assert.Equal(new double[] { -95 }, waterfall!.PowerDbmValues);
        Assert.Equal(1, count);
    }
}
