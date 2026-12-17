using System;
using System.Collections.Generic;

namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>
    /// Separates the latest spectrum frame from waterfall rows aligned to a fixed acquisition time grid.
    /// </summary>
    public sealed class TimedSpectrumFrameBuffer
    {
        private readonly object gate = new();
        private readonly object stream = new();
        private readonly SpectrumFrameBuffer interval = new();
        private readonly Queue<TimedWaterfallRow> pending = new();
        private readonly int maximumPendingRows;
        private readonly int maximumWaterfallBins;
        private SpectrumFrame? latest;
        private TimeSpan lastTimestamp;
        private long activeIndex = -1;
        private long nextBatchIndex;
        private int received;

        /// <summary>
        /// Creates a buffer. If the pending row limit is exceeded, older peaks are dropped and their
        /// time slots are represented as empty intervals. A positive waterfall bin limit reduces
        /// completed rows on the producer thread while preserving the strongest value in each range.
        /// </summary>
        public TimedSpectrumFrameBuffer(TimeSpan rowDuration, int maximumPendingRows = 128, int maximumWaterfallBins = 0)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(rowDuration, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPendingRows);
            ArgumentOutOfRangeException.ThrowIfNegative(maximumWaterfallBins);
            RowDuration = rowDuration;
            this.maximumPendingRows = maximumPendingRows;
            this.maximumWaterfallBins = maximumWaterfallBins;
        }

        /// <summary>The duration of each waterfall interval.</summary>
        public TimeSpan RowDuration { get; }

        /// <summary>
        /// Adds a frame with a nondecreasing timestamp relative to the acquisition epoch.
        /// Use a new buffer when the frequency grid changes. Treat submitted values as read-only.
        /// A row becomes available when a frame arrives from a later interval or the producer advances the clock.
        /// </summary>
        public void Add(SpectrumFrame frame, TimeSpan timestamp)
        {
            ArgumentNullException.ThrowIfNull(frame);
            lock (gate)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(timestamp, lastTimestamp);
                if (latest is not null &&
                    (frame.PowerDbmValues.Length != latest.PowerDbmValues.Length ||
                     !frame.FrequencyStartMhz.Equals(latest.FrequencyStartMhz) ||
                     !frame.FrequencyEndMhz.Equals(latest.FrequencyEndMhz)))
                {
                    throw new ArgumentException("The frequency grid must be constant within a stream.", nameof(frame));
                }

                AdvanceClock(timestamp);
                interval.Add(frame);
                latest = frame;
                received++;
            }
        }

        /// <summary>
        /// Advances the acquisition clock when no older frames can still arrive. Completed intervals
        /// are made available, including empty intervals. Later submissions must be at or after this timestamp.
        /// </summary>
        public void AdvanceTo(TimeSpan timestamp)
        {
            lock (gate)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(timestamp, lastTimestamp);
                AdvanceClock(timestamp);
            }
        }

        private void AdvanceClock(TimeSpan timestamp)
        {
            var index = timestamp.Ticks / RowDuration.Ticks;
            if (index != activeIndex && interval.TryTake(out _, out var peaks, out _))
            {
                if (pending.Count == maximumPendingRows)
                {
                    pending.Dequeue();
                }

                pending.Enqueue(new TimedWaterfallRow(activeIndex, ReduceRow(peaks)));
            }

            activeIndex = index;
            lastTimestamp = timestamp;
        }

        private int GetWaterfallBinCount(int inputCount) =>
            maximumWaterfallBins == 0 ? inputCount : Math.Min(inputCount, maximumWaterfallBins);

        private SpectrumFrame ReduceRow(SpectrumFrame frame)
        {
            var source = frame.PowerDbmValues;
            var width = GetWaterfallBinCount(source.Length);
            if (width == source.Length)
            {
                return frame;
            }

            var reduced = new double[width];
            var start = 0;
            for (var x = 0; x < width; x++)
            {
                var end = (int)((long)(x + 1) * source.Length / width);
                var peak = double.NaN;
                for (var index = start; index < end; index++)
                {
                    var value = source[index];
                    if (!double.IsNaN(value) && (value > peak || double.IsNaN(peak)))
                    {
                        peak = value;
                    }
                }

                reduced[x] = peak;
                start = end;
            }

            return new SpectrumFrame(frame.FrequencyStartMhz, frame.FrequencyEndMhz,
                frame.MinimumPowerDbm, frame.MaximumPowerDbm, reduced);
        }

        /// <summary>
        /// Takes the newest unread spectrum and all completed waterfall intervals since the last read.
        /// The newest interval continues accumulating until the acquisition clock reaches the next interval.
        /// </summary>
        public void Drain(out SpectrumFrame? spectrum, out TimedWaterfallBatch? waterfall, out int count)
        {
            lock (gate)
            {
                count = received;
                spectrum = count > 0 ? latest : null;
                received = 0;
                waterfall = null;
                if (latest is not null && nextBatchIndex < activeIndex)
                {
                    waterfall = new TimedWaterfallBatch(stream, RowDuration, nextBatchIndex, activeIndex - 1,
                        GetWaterfallBinCount(latest.PowerDbmValues.Length),
                        latest.FrequencyStartMhz, latest.FrequencyEndMhz, pending.ToArray());
                    nextBatchIndex = activeIndex;
                    pending.Clear();
                }
            }
        }
    }
}
