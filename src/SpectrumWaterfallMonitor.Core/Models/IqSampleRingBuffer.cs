using System;
using System.Numerics;

namespace SpectrumWaterfallMonitor.Core.Models
{
    /// <summary>Stores a bounded history of complex samples with zero-based absolute sample indices.</summary>
    public sealed class IqSampleRingBuffer
    {
        private readonly object gate = new();
        private readonly Complex[] samples;
        private long end;

        /// <summary>Creates a ring that retains the specified number of most recent samples.</summary>
        public IqSampleRingBuffer(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
            samples = new Complex[capacity];
        }

        /// <summary>Appends a contiguous block of samples in acquisition order.</summary>
        public void Append(ReadOnlySpan<Complex> block)
        {
            lock (gate)
            {
                var next = checked(end + block.Length);
                var retained = block.Length > samples.Length ? block[^samples.Length..] : block;
                var offset = (int)((next - retained.Length) % samples.Length);
                var first = Math.Min(retained.Length, samples.Length - offset);
                retained[..first].CopyTo(samples.AsSpan(offset));
                retained[first..].CopyTo(samples);
                end = next;
            }
        }

        /// <summary>
        /// Copies a range if it is still fully retained. The destination is left untouched if the
        /// range has expired or extends beyond the newest acquired sample.
        /// </summary>
        public bool TryCopy(long startIndex, Span<Complex> destination)
        {
            lock (gate)
            {
                if (startIndex < Math.Max(0, end - samples.Length) || startIndex > end ||
                    end - startIndex < destination.Length)
                {
                    return false;
                }

                var offset = (int)(startIndex % samples.Length);
                var first = Math.Min(destination.Length, samples.Length - offset);
                samples.AsSpan(offset, first).CopyTo(destination);
                samples.AsSpan(0, destination.Length - first).CopyTo(destination[first..]);
                return true;
            }
        }
    }
}
