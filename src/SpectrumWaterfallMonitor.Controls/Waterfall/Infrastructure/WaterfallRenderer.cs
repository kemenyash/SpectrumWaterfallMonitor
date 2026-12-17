using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SpectrumWaterfallMonitor.Controls.Waterfall.Infrastructure
{
    internal sealed class WaterfallRenderer
    {
        private RectangleGeometry? viewportClip;

        public void Render(
            DrawingContext drawingContext,
            WriteableBitmap bitmap,
            int newestRow,
            double actualWidth,
            double actualHeight,
            double zoom,
            double pan)
        {
            var viewport = new Rect(0, 0, actualWidth, actualHeight);
            if (viewportClip is null || viewportClip.Rect != viewport)
            {
                viewportClip = new RectangleGeometry(viewport);
                viewportClip.Freeze();
            }

            drawingContext.PushClip(viewportClip);

            var pushedTransform = false;

            if (zoom != 1.0 || pan != 0.0)
            {
                var maxShift = (zoom - 1.0) * actualWidth / 2.0;

                var matrix = Matrix.Identity;
                matrix.ScaleAt(zoom, 1.0, actualWidth / 2.0, 0.0);
                matrix.Translate(-pan * maxShift, 0.0);

                drawingContext.PushTransform(new MatrixTransform(matrix));
                pushedTransform = true;
            }

            DrawBitmapWithWrap(drawingContext, bitmap, newestRow, actualWidth, actualHeight);

            if (pushedTransform)
            {
                drawingContext.Pop();
            }

            drawingContext.Pop();
        }

        private static void DrawBitmapWithWrap(DrawingContext drawingContext, WriteableBitmap bitmap, int newestRow,
            double width, double height)
        {
            var pixelHeight = bitmap.PixelHeight;
            if (newestRow <= 0)
            {
                drawingContext.DrawImage(bitmap, new Rect(0, 0, width, height));
                return;
            }

            var offset = height * newestRow / pixelHeight;
            // The viewport clip exposes the tail of the first copy and the head of the second.
            drawingContext.DrawImage(bitmap, new Rect(0, -offset, width, height));
            drawingContext.DrawImage(bitmap, new Rect(0, height - offset, width, height));
        }
    }
}
