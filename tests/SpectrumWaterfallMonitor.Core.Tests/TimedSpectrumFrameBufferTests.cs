using SpectrumWaterfallMonitor.Core.Models;
using Xunit;

namespace SpectrumWaterfallMonitor.Core.Tests;

public class TimedSpectrumFrameBufferTests
{
    [Fact]
    public void Drain_PreservesFixedIntervalsAndTheirPeaksAcrossAConsumerPause()
    {
        var buffer = new TimedSpectrumFrameBuffer(TimeSpan.FromMilliseconds(50));
        buffer.Add(Frame(-21, -99), TimeSpan.Zero);
        buffer.Add(Frame(-98, -31), TimeSpan.FromMilliseconds(49));
        buffer.Drain(out var latest, out var batch, out var count);
        Assert.Equal(2, count);
        Assert.Equal(new double[] { -98, -31 }, latest!.PowerDbmValues);
        Assert.Null(batch);

        buffer.Add(Frame(-41, -80), TimeSpan.FromMilliseconds(50));
        buffer.Add(Frame(-45, -59), TimeSpan.FromMilliseconds(99));
        buffer.Add(Frame(-51, -55), TimeSpan.FromMilliseconds(200));
        buffer.Drain(out _, out batch, out count);

        Assert.Equal(3, count);
        Assert.Equal(0, batch!.FirstIndex);
        Assert.Equal(3, batch.LastIndex);
        Assert.Equal(TimeSpan.FromMilliseconds(50), batch.RowDuration);
        Assert.Collection(batch.Rows,
            row =>
            {
                Assert.Equal(0, row.Index);
                Assert.Equal(new double[] { -21, -31 }, row.Peaks.PowerDbmValues);
            },
            row =>
            {
                Assert.Equal(1, row.Index);
                Assert.Equal(new double[] { -41, -59 }, row.Peaks.PowerDbmValues);
            });

        buffer.AdvanceTo(TimeSpan.FromMilliseconds(300));
        buffer.Drain(out latest, out batch, out count);
        Assert.Null(latest);
        Assert.Equal(0, count);
        Assert.Equal(4, batch!.FirstIndex);
        Assert.Equal(5, batch.LastIndex);
        Assert.Equal(4, Assert.Single(batch.Rows).Index);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Add(Frame(-50, -50), TimeSpan.FromMilliseconds(299)));
    }

    [Fact]
    public void Drain_KeepsOnlyTheConfiguredPendingRowsWithoutRenumbering()
    {
        var interval = TimeSpan.FromMilliseconds(50);
        var buffer = new TimedSpectrumFrameBuffer(interval, maximumPendingRows: 2);
        for (var index = 0; index <= 5; index++)
        {
            buffer.Add(Frame(-50, -50), interval * index);
        }

        buffer.Drain(out _, out var batch, out _);
        Assert.Equal(0, batch!.FirstIndex);
        Assert.Equal(4, batch.LastIndex);
        Assert.Equal(new long[] { 3, 4 }, batch.Rows.Select(row => row.Index));
    }

    [Fact]
    public void Drain_CanReduceWaterfallWidthWithoutReducingTheLatestSpectrum()
    {
        var duration = TimeSpan.FromMilliseconds(50);
        var buffer = new TimedSpectrumFrameBuffer(duration, maximumWaterfallBins: 2);
        buffer.Add(new SpectrumFrame(90, 110, -120, -20, [-29, -74, -68, -91, -42]), TimeSpan.Zero);
        buffer.Add(new SpectrumFrame(90, 110, -120, -20, [-70, -39, -36, -78, -73]), TimeSpan.FromMilliseconds(10));
        var latest = new SpectrumFrame(90, 110, -120, -20, [-100, -90, -80, -70, -60]);
        buffer.Add(latest, duration);

        buffer.Drain(out var spectrum, out var batch, out _);

        Assert.Same(latest, spectrum);
        Assert.Equal(2, batch!.BinCount);
        Assert.Equal(new double[] { -29, -36 }, Assert.Single(batch.Rows).Peaks.PowerDbmValues);
    }

    private static SpectrumFrame Frame(double a, double b) => new(90, 110, -120, -20, [a, b]);
}
