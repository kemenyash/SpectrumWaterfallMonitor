namespace SpectrumWaterfallMonitor.Controls.Spectrum.Infrastructure
{
    internal sealed class SpectrumSampler
    {
        public double SampleMax(double[] values, int x, int width, double minimum, double start, double end)
        {
            if (values.Length == 0)
            {
                return minimum;
            }

            if (width <= 0)
            {
                return minimum;
            }

            var fullRange = start == 0 && end == 1;
            var span = end - start;
            var fromIndex = fullRange
                ? (int)((long)x * values.Length / width)
                : (int)((start + span * x / width) * values.Length);
            var toIndex = fullRange
                ? (int)((long)(x + 1) * values.Length / width)
                : (int)((start + span * (x + 1) / width) * values.Length);

            if (fromIndex < 0)
            {
                fromIndex = 0;
            }

            if (fromIndex >= values.Length)
            {
                fromIndex = values.Length - 1;
            }

            if (toIndex <= fromIndex)
            {
                toIndex = fromIndex + 1;
            }

            if (toIndex > values.Length)
            {
                toIndex = values.Length;
            }

            var maximumInRange = minimum;

            for (var index = fromIndex; index < toIndex; index++)
            {
                var candidate = values[index];
                if (candidate > maximumInRange)
                {
                    maximumInRange = candidate;
                }
            }

            return maximumInRange;
        }
    }
}
