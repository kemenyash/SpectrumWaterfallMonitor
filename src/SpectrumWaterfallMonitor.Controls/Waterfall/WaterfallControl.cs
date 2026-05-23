using SpectrumWaterfallMonitor.Controls.Waterfall.Infrastructure;
using SpectrumWaterfallMonitor.Core.Models;
using SpectrumWaterfallMonitor.Core.Rendering;
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SpectrumWaterfallMonitor.Controls.Waterfall
{
    /// <summary>
    /// Displays incoming spectrum frames as a scrolling waterfall.
    /// </summary>
    public class WaterfallControl : FrameworkElement
    {
        private readonly WaterfallViewport viewport;
        private readonly WaterfallDragController dragController;
        private readonly WaterfallBitmapBuffer bitmapBuffer;
        private readonly SpectrumRowAccumulator accumulator;
        private readonly WaterfallRowWriter rowWriter;
        private readonly WaterfallRenderer renderer;
        private readonly Random randomSource;

        private GradientLookup gradientLookup;

        public WaterfallControl()
        {
            Focusable = true;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;

            RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);

            gradientLookup = GradientLookupFactory.CreateDefault(1024);

            randomSource = new Random();
            viewport = new WaterfallViewport();
            dragController = new WaterfallDragController(viewport);
            bitmapBuffer = new WaterfallBitmapBuffer();
            accumulator = new SpectrumRowAccumulator();
            rowWriter = new WaterfallRowWriter(randomSource);
            renderer = new WaterfallRenderer();
        }

        /// <summary>
        /// Gets or sets the current spectrum frame to render.
        /// </summary>
        public SpectrumFrame? SpectrumFrame
        {
            get => (SpectrumFrame?)GetValue(SpectrumFrameProperty);
            set => SetValue(SpectrumFrameProperty, value);
        }

        public static readonly DependencyProperty SpectrumFrameProperty =
            DependencyProperty.Register(
                nameof(SpectrumFrame),
                typeof(SpectrumFrame),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnSpectrumFrameChanged));

        /// <summary>
        /// Gets or sets the number of rows kept in the waterfall history.
        /// </summary>
        public int HistoryLineCount
        {
            get => (int)GetValue(HistoryLineCountProperty);
            set => SetValue(HistoryLineCountProperty, value);
        }

        public static readonly DependencyProperty HistoryLineCountProperty =
            DependencyProperty.Register(
                nameof(HistoryLineCount),
                typeof(int),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(256, FrameworkPropertyMetadataOptions.AffectsRender, OnHistoryLineCountChanged));

        /// <summary>
        /// Gets or sets the current horizontal zoom factor.
        /// </summary>
        public double ZoomFactor
        {
            get => (double)GetValue(ZoomFactorProperty);
            set => SetValue(ZoomFactorProperty, value);
        }

        public static readonly DependencyProperty ZoomFactorProperty =
            DependencyProperty.Register(
                nameof(ZoomFactor),
                typeof(double),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// Gets or sets the current horizontal pan position.
        /// </summary>
        public double PanX
        {
            get => (double)GetValue(PanXProperty);
            set => SetValue(PanXProperty, value);
        }

        public static readonly DependencyProperty PanXProperty =
            DependencyProperty.Register(
                nameof(PanX),
                typeof(double),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// Gets or sets the lower bound used when mapping power values to colors.
        /// </summary>
        public double DisplayMinimumPowerDbm
        {
            get => (double)GetValue(DisplayMinimumPowerDbmProperty);
            set => SetValue(DisplayMinimumPowerDbmProperty, value);
        }

        public static readonly DependencyProperty DisplayMinimumPowerDbmProperty =
            DependencyProperty.Register(
                nameof(DisplayMinimumPowerDbm),
                typeof(double),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(-120.0, FrameworkPropertyMetadataOptions.AffectsRender, OnDisplaySettingsChanged));

        /// <summary>
        /// Gets or sets the upper bound used when mapping power values to colors.
        /// </summary>
        public double DisplayMaximumPowerDbm
        {
            get => (double)GetValue(DisplayMaximumPowerDbmProperty);
            set => SetValue(DisplayMaximumPowerDbmProperty, value);
        }

        public static readonly DependencyProperty DisplayMaximumPowerDbmProperty =
            DependencyProperty.Register(
                nameof(DisplayMaximumPowerDbm),
                typeof(double),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(-20.0, FrameworkPropertyMetadataOptions.AffectsRender, OnDisplaySettingsChanged));

        /// <summary>
        /// Gets or sets the amount of dithering applied before color lookup.
        /// </summary>
        public double DitherDb
        {
            get => (double)GetValue(DitherDbProperty);
            set => SetValue(DitherDbProperty, value);
        }

        public static readonly DependencyProperty DitherDbProperty =
            DependencyProperty.Register(
                nameof(DitherDb),
                typeof(double),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(0.25, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// Gets or sets the gamma correction used for color mapping.
        /// </summary>
        public double Gamma
        {
            get => (double)GetValue(GammaProperty);
            set => SetValue(GammaProperty, value);
        }

        public static readonly DependencyProperty GammaProperty =
            DependencyProperty.Register(
                nameof(Gamma),
                typeof(double),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender, OnDisplaySettingsChanged));

        /// <summary>
        /// Resets zoom and pan to the default view.
        /// </summary>
        public void ResetView()
        {
            viewport.Reset();
            ZoomFactor = viewport.Zoom;
            PanX = viewport.Pan;
        }

        private static void OnHistoryLineCountChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            if (dependencyObject is WaterfallControl control)
            {
                control.ResetBuffer();
            }
        }

        private static void OnSpectrumFrameChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            if (dependencyObject is not WaterfallControl control)
            {
                return;
            }

            if (e.NewValue is SpectrumFrame frame)
            {
                control.HandleFrame(frame);
            }

            control.InvalidateVisual();
        }

        private static void OnDisplaySettingsChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            if (dependencyObject is WaterfallControl control)
            {
                control.ResetBuffer();
            }
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);

            if (ActualWidth <= 0 || ActualHeight <= 0)
            {
                return;
            }

            viewport.Set(ZoomFactor, PanX);

            var speed = Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? 1.35 : 1.15;
            viewport.ZoomAt(e.GetPosition(this).X, ActualWidth, e.Delta, speed);

            ZoomFactor = viewport.Zoom;
            PanX = viewport.Pan;
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();

            if (e.ClickCount >= 2)
            {
                ResetView();
                e.Handled = true;
                return;
            }

            viewport.Set(ZoomFactor, PanX);
            dragController.BeginDrag(this, e);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (!dragController.IsDragging)
            {
                return;
            }

            viewport.Set(ZoomFactor, PanX);

            if (dragController.UpdateDrag(this, e, ActualWidth))
            {
                ZoomFactor = viewport.Zoom;
                PanX = viewport.Pan;
                e.Handled = true;
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            dragController.EndDrag(this);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            dragController.EndDrag(this);
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            dragController.EndDrag(this);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            EnsureBitmap();

            if (bitmapBuffer.Bitmap is not { } bitmap)
            {
                drawingContext.DrawRectangle(Brushes.Black, null, new Rect(0, 0, ActualWidth, ActualHeight));
                return;
            }

            viewport.Set(ZoomFactor, PanX);
            renderer.Render(
                drawingContext,
                bitmap,
                bitmapBuffer.NewestRow,
                ActualWidth,
                ActualHeight,
                viewport.Zoom,
                viewport.Pan);
        }

        private void ResetBuffer()
        {
            bitmapBuffer.Reset();
            accumulator.Reset();
            InvalidateVisual();
        }

        private void EnsureBitmap()
        {
            var binWidth = SpectrumFrame?.PowerDbmValues.Length ?? 0;
            var historyHeight = HistoryLineCount;

            if (binWidth <= 0 || historyHeight <= 0)
            {
                return;
            }

            if (bitmapBuffer.Ensure(binWidth, historyHeight))
            {
                bitmapBuffer.FillWithFloorColor(gradientLookup.ResolvePackedBgra32(0));
                accumulator.Reset();
            }
        }

        private void HandleFrame(SpectrumFrame frame)
        {
            EnsureBitmap();

            if (bitmapBuffer.Bitmap is not { } bitmap)
            {
                return;
            }

            var outputWidth = bitmap.PixelWidth;
            var outputHeight = bitmap.PixelHeight;
            if (outputWidth <= 0 || outputHeight <= 0)
            {
                return;
            }

            accumulator.SetTarget(outputHeight, HistoryLineCount);

            var minimum = DisplayMinimumPowerDbm;
            var maximum = Math.Max(minimum + 1.0, DisplayMaximumPowerDbm);

            var rowReady = accumulator.TryAccumulateMaxRow(
                frame.PowerDbmValues,
                outputWidth,
                minimum,
                maximum,
                out var row);

            if (!rowReady)
            {
                return;
            }

            rowWriter.WriteRowToBitmap(
                bitmapBuffer,
                bitmap,
                row,
                minimum,
                maximum,
                Math.Max(0.0, DitherDb),
                Gamma <= 0 ? 1.0 : Gamma,
                gradientLookup);
        }
    }
}
