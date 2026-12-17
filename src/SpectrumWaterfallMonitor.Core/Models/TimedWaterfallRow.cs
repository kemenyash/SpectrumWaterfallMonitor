namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>
    /// A completed waterfall interval and its per-bin peaks.
    /// </summary>
    /// <param name="Index">The zero-based interval index measured from the acquisition epoch.</param>
    /// <param name="Peaks">The per-bin maxima for this interval.</param>
    public readonly record struct TimedWaterfallRow(long Index, SpectrumFrame Peaks);
}
