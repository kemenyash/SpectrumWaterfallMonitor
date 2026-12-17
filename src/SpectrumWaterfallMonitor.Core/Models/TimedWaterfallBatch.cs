using System;
using System.Collections.Generic;

namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>
    /// An ordered batch of completed waterfall intervals. Unlisted indices are rendered as empty rows.
    /// </summary>
    public sealed class TimedWaterfallBatch
    {
        internal TimedWaterfallBatch(object stream, TimeSpan rowDuration, long firstIndex, long lastIndex,
            int binCount, double frequencyStartMhz, double frequencyEndMhz, TimedWaterfallRow[] rows)
        {
            Stream = stream;
            RowDuration = rowDuration;
            FirstIndex = firstIndex;
            LastIndex = lastIndex;
            BinCount = binCount;
            FrequencyStartMhz = frequencyStartMhz;
            FrequencyEndMhz = frequencyEndMhz;
            Rows = Array.AsReadOnly(rows);
        }

        /// <summary>The identity of the acquisition timeline.</summary>
        public object Stream { get; }
        /// <summary>The time represented by one row.</summary>
        public TimeSpan RowDuration { get; }
        /// <summary>The first interval covered by this batch, inclusive.</summary>
        public long FirstIndex { get; }
        /// <summary>The last interval covered by this batch, inclusive.</summary>
        public long LastIndex { get; }
        /// <summary>The number of bins stored in each waterfall row.</summary>
        public int BinCount { get; }
        /// <summary>The lower frequency of the acquisition grid, in MHz.</summary>
        public double FrequencyStartMhz { get; }
        /// <summary>The upper frequency of the acquisition grid, in MHz.</summary>
        public double FrequencyEndMhz { get; }
        /// <summary>The retained nonempty intervals, in chronological order.</summary>
        public IReadOnlyList<TimedWaterfallRow> Rows { get; }
    }
}
