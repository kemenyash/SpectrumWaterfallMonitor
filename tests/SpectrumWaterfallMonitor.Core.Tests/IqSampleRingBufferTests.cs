using SpectrumWaterfallMonitor.Core.Models;
using System.Numerics;
using Xunit;

namespace SpectrumWaterfallMonitor.Core.Tests;

public class IqSampleRingBufferTests
{
    [Fact]
    public void TryCopy_UsesAbsoluteIndicesAcrossPhysicalWrapAndRejectsExpiredSamples()
    {
        var ring = new IqSampleRingBuffer(5);
        ring.Append([0, 1, 2, 3]);
        ring.Append([4, 5, 6]);
        var copy = new Complex[5];

        Assert.True(ring.TryCopy(2, copy));
        Assert.Equal(new Complex[] { 2, 3, 4, 5, 6 }, copy);
        Assert.False(ring.TryCopy(1, copy));
        Assert.False(ring.TryCopy(3, copy));
        Assert.Equal(new Complex[] { 2, 3, 4, 5, 6 }, copy);
    }

    [Fact]
    public void Append_OnlyRetainsTheTailOfABlockLargerThanTheRing()
    {
        var ring = new IqSampleRingBuffer(3);
        ring.Append([0, 1]);
        ring.Append([2, 3, 4, 5, 6]);
        var copy = new Complex[3];

        Assert.True(ring.TryCopy(4, copy));
        Assert.Equal(new Complex[] { 4, 5, 6 }, copy);
        Assert.False(ring.TryCopy(3, copy));
    }
}
