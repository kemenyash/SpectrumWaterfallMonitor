using System.Windows;
using System.Windows.Media;

namespace SpectrumWaterfallMonitor.Controls.Spectrum.Infrastructure
{
    internal sealed class SpectrumGridRenderer
    {
        private StreamGeometry? grid;
        private int gridWidth;
        private int gridHeight;

        public void Draw(DrawingContext drawingContext, Pen gridPen, int width, int height)
        {
            if (grid is null || gridWidth != width || gridHeight != height)
            {
                grid = BuildGrid(width, height);
                gridWidth = width;
                gridHeight = height;
            }

            drawingContext.DrawGeometry(null, gridPen, grid);
        }

        private static StreamGeometry BuildGrid(int width, int height)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                for (var index = 1; index < 10; index++)
                {
                    var x = index * (width / 10.0);
                    context.BeginFigure(new Point(x, 0), false, false);
                    context.LineTo(new Point(x, height), true, false);
                }

                for (var index = 1; index < 10; index++)
                {
                    var y = index * (height / 10.0);
                    context.BeginFigure(new Point(0, y), false, false);
                    context.LineTo(new Point(width, y), true, false);
                }
            }

            geometry.Freeze();
            return geometry;
        }
    }
}
