using System;

namespace SpectrumWaterfallMonitor.Controls.Waterfall.Infrastructure
{
    internal sealed class SpectrumRowAccumulator
    {
        private double[] maximumRow;
        private int[] binRangeEnds = Array.Empty<int>();
        private int mappedBinCount;
        private int accumulationCount;
        private int accumulationTarget;

        public SpectrumRowAccumulator()
        {
            maximumRow = Array.Empty<double>();
            accumulationCount = 0;
            accumulationTarget = 1;
        }

        public void SetTarget(int outputHeight, int historyLineCount)
        {
            if (outputHeight <= 0)
            {
                accumulationTarget = 1;
                return;
            }

            var target = (int)Math.Ceiling((double)historyLineCount / outputHeight);
            accumulationTarget = Math.Max(1, target);
        }

        public bool TryAccumulateMaxRow(double[] values, int outputWidth, double minimum, double maximum, out double[] row)
        {
            row = maximumRow;

            if (values.Length == 0)
            {
                return false;
            }

            if (outputWidth <= 0)
            {
                return false;
            }

            if (maximumRow.Length != outputWidth)
            {
                maximumRow = new double[outputWidth];
                row = maximumRow;
                accumulationCount = 0;
            }

            if (values.Length != mappedBinCount)
            {
                mappedBinCount = values.Length;
                binRangeEnds = Array.Empty<int>();
                accumulationCount = 0;
            }

            if (values.Length > outputWidth && binRangeEnds.Length != outputWidth)
            {
                binRangeEnds = new int[outputWidth];
                for (var x = 0; x < outputWidth; x++)
                {
                    binRangeEnds[x] = (int)((long)(x + 1) * values.Length / outputWidth);
                }
            }

            var fromIndex = 0;
            for (var screenX = 0; screenX < outputWidth; screenX++)
            {
                int toIndex;
                if (values.Length > outputWidth)
                {
                    toIndex = binRangeEnds[screenX];
                }
                else
                {
                    fromIndex = values.Length == outputWidth
                        ? screenX
                        : (int)((long)screenX * values.Length / outputWidth);
                    toIndex = fromIndex + 1;
                }

                var best = minimum;

                for (var index = fromIndex; index < toIndex; index++)
                {
                    var candidate = values[index];
                    if (candidate > best)
                    {
                        best = candidate;
                    }
                }
                fromIndex = toIndex;

                if (best < minimum)
                {
                    best = minimum;
                }

                if (best > maximum)
                {
                    best = maximum;
                }

                if (accumulationCount == 0)
                {
                    maximumRow[screenX] = best;
                }
                else
                {
                    if (best > maximumRow[screenX])
                    {
                        maximumRow[screenX] = best;
                    }
                }
            }

            accumulationCount++;

            if (accumulationCount < accumulationTarget)
            {
                return false;
            }

            accumulationCount = 0;
            return true;
        }

        public void Reset()
        {
            maximumRow = Array.Empty<double>();
            binRangeEnds = Array.Empty<int>();
            mappedBinCount = 0;
            accumulationCount = 0;
            accumulationTarget = 1;
        }
    }
}
