using SpectrumWaterfallMonitor.Controls.Spectrum.Infrastructure;
using SpectrumWaterfallMonitor.Core.Models;
using System;
using System.Windows;
using System.Windows.Media;

namespace SpectrumWaterfallMonitor.Controls.Spectrum
{
    public class SpectrumControl : FrameworkElement
    {
        private SpectrumSmoother smoother;
        private readonly SpectrumGridRenderer gridRenderer;
        private readonly SpectrumSampler sampler;
        private readonly SpectrumGeometryBuilder geometryBuilder;

        public SpectrumControl()
        {
            gridRenderer = new SpectrumGridRenderer();
            sampler = new SpectrumSampler();
            geometryBuilder = new SpectrumGeometryBuilder();
            smoother = new SpectrumSmoother(escalation: 0.55, release: 0.12);
        }

        public SpectrumFrame? SpectrumFrame
        {
            get => (SpectrumFrame?)GetValue(SpectrumFrameProperty);
            set => SetValue(SpectrumFrameProperty, value);
        }

        public static readonly DependencyProperty SpectrumFrameProperty =
            DependencyProperty.Register(
                nameof(SpectrumFrame),
                typeof(SpectrumFrame),
                typeof(SpectrumControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnSpectrumFrameChanged));

        public Brush BackgroundBrush
        {
            get => (Brush)GetValue(BackgroundBrushProperty);
            set => SetValue(BackgroundBrushProperty, value);
        }

        public static readonly DependencyProperty BackgroundBrushProperty =
            DependencyProperty.Register(
                nameof(BackgroundBrush),
                typeof(Brush),
                typeof(SpectrumControl),
                new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush GridBrush
        {
            get => (Brush)GetValue(GridBrushProperty);
            set => SetValue(GridBrushProperty, value);
        }

        public static readonly DependencyProperty GridBrushProperty =
            DependencyProperty.Register(
                nameof(GridBrush),
                typeof(Brush),
                typeof(SpectrumControl),
                new FrameworkPropertyMetadata(CreateFrozenBrush(40, 40, 40), FrameworkPropertyMetadataOptions.AffectsRender));

        public Brush LineBrush
        {
            get => (Brush)GetValue(LineBrushProperty);
            set => SetValue(LineBrushProperty, value);
        }

        public static readonly DependencyProperty LineBrushProperty =
            DependencyProperty.Register(
                nameof(LineBrush),
                typeof(Brush),
                typeof(SpectrumControl),
                new FrameworkPropertyMetadata(CreateFrozenBrush(220, 220, 80), FrameworkPropertyMetadataOptions.AffectsRender));

        public double RiseSmoothing
        {
            get => (double)GetValue(RiseSmoothingProperty);
            set => SetValue(RiseSmoothingProperty, value);
        }

        public static readonly DependencyProperty RiseSmoothingProperty =
            DependencyProperty.Register(
                nameof(RiseSmoothing),
                typeof(double),
                typeof(SpectrumControl),
                new FrameworkPropertyMetadata(0.55, FrameworkPropertyMetadataOptions.AffectsRender, OnSmoothingChanged));

        public double FallSmoothing
        {
            get => (double)GetValue(FallSmoothingProperty);
            set => SetValue(FallSmoothingProperty, value);
        }

        public static readonly DependencyProperty FallSmoothingProperty =
            DependencyProperty.Register(
                nameof(FallSmoothing),
                typeof(double),
                typeof(SpectrumControl),
                new FrameworkPropertyMetadata(0.12, FrameworkPropertyMetadataOptions.AffectsRender, OnSmoothingChanged));

        private static void OnSpectrumFrameChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            if (dependencyObject is SpectrumControl control)
            {
                control.InvalidateVisual();
            }
        }

        private static void OnSmoothingChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            if (dependencyObject is not SpectrumControl control)
            {
                return;
            }

            control.smoother = new SpectrumSmoother(
                ClampSmoothing(control.RiseSmoothing),
                ClampSmoothing(control.FallSmoothing));

            control.InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            var width = Math.Max(1, (int)Math.Round(ActualWidth));
            var height = Math.Max(1, (int)Math.Round(ActualHeight));

            drawingContext.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, width, height));

            var gridPen = CreatePen(GridBrush);
            if (gridPen is not null)
            {
                gridRenderer.Draw(drawingContext, gridPen, width, height);
            }

            var frame = SpectrumFrame;
            if (frame is null)
            {
                return;
            }

            var values = frame.PowerDbmValues;
            if (values.Length == 0)
            {
                return;
            }

            smoother.EnsureWidth(width);

            var geometry = geometryBuilder.Build(
                values,
                width,
                height,
                frame.MinimumPowerDbm,
                frame.MaximumPowerDbm,
                sampler,
                smoother);

            if (geometry is null)
            {
                return;
            }

            var linePen = CreatePen(LineBrush);
            if (linePen is null)
            {
                return;
            }

            drawingContext.DrawGeometry(null, linePen, geometry);
        }

        private static double ClampSmoothing(double value)
        {
            if (value < 0) return 0;
            if (value > 0.999) return 0.999;
            return value;
        }

        private static Pen? CreatePen(Brush brush)
        {
            if (brush is null)
            {
                return null;
            }

            var pen = new Pen(brush, 1);
            if (pen.CanFreeze)
            {
                pen.Freeze();
            }

            return pen;
        }

        private static SolidColorBrush CreateFrozenBrush(byte red, byte green, byte blue)
        {
            var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
            brush.Freeze();
            return brush;
        }
    }
}
