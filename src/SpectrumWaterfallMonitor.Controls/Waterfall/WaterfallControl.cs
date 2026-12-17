using SpectrumWaterfallMonitor.Controls.Waterfall.Infrastructure;
using SpectrumWaterfallMonitor.Core.Models;
using SpectrumWaterfallMonitor.Core.Rendering;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
        private object? timedStream;
        private long lastTimedRow = -1;
        private long firstTimedRow = -1;
        private long renderedTimedRow = -1;
        private long lastQueuedTimedRow = -1;
        private readonly Queue<TimedWaterfallBatch> pendingTimedBatches = new();
        private bool retryScheduled;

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
            Loaded += (_, _) => FlushTimedRows();
            Unloaded += (_, _) => CancelTimedRetry();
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

        /// <summary>Gets or sets an optional frequency range shared with another control.
        /// Null enables the built-in mouse zoom and pan.</summary>
        public FrequencyRange? VisibleFrequencyRange
        {
            get => (FrequencyRange?)GetValue(VisibleFrequencyRangeProperty);
            set => SetValue(VisibleFrequencyRangeProperty, value);
        }

        public static readonly DependencyProperty VisibleFrequencyRangeProperty =
            DependencyProperty.Register(nameof(VisibleFrequencyRange), typeof(FrequencyRange),
                typeof(WaterfallControl), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>
        /// Gets or sets the next batch of fixed-duration rows. Use this property instead of SpectrumFrame
        /// for timestamped input. Setting it to null clears the timed history.
        /// </summary>
        public TimedWaterfallBatch? WaterfallBatch
        {
            get => (TimedWaterfallBatch?)GetValue(WaterfallBatchProperty);
            set => SetValue(WaterfallBatchProperty, value);
        }

        public static readonly DependencyProperty WaterfallBatchProperty =
            DependencyProperty.Register(
                nameof(WaterfallBatch), typeof(TimedWaterfallBatch), typeof(WaterfallControl),
                new FrameworkPropertyMetadata(null, OnWaterfallBatchChanged));

        /// <summary>Gets the acquisition interval at a vertical point in the displayed timed waterfall.</summary>
        public bool TryGetTimedRowIndex(double y, out long index)
        {
            index = -1;
            if (!double.IsFinite(y) || y < 0 || y >= ActualHeight || renderedTimedRow < 0 ||
                bitmapBuffer.Bitmap is not { } bitmap)
            {
                return false;
            }

            var offset = Math.Min(bitmap.PixelHeight - 1, (int)(y / ActualHeight * bitmap.PixelHeight));
            var row = renderedTimedRow - offset;
            if (row < firstTimedRow)
            {
                return false;
            }

            index = row;
            return true;
        }

        private static void OnWaterfallBatchChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs e)
        {
            var control = (WaterfallControl)dependencyObject;
            if (e.NewValue is TimedWaterfallBatch batch)
            {
                control.AppendBatch(batch);
            }
            else
            {
                control.ResetBuffer();
            }
        }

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
        /// Gets or sets the maximum width of the history bitmap in pixels. Zero uses one pixel per input bin.
        /// Changing the limit clears the history. Each reduced pixel keeps the strongest bin in its range.
        /// </summary>
        public int MaximumBitmapWidth
        {
            get => (int)GetValue(MaximumBitmapWidthProperty);
            set => SetValue(MaximumBitmapWidthProperty, value);
        }

        public static readonly DependencyProperty MaximumBitmapWidthProperty =
            DependencyProperty.Register(
                nameof(MaximumBitmapWidth),
                typeof(int),
                typeof(WaterfallControl),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender, OnHistoryLineCountChanged),
                value => (int)value >= 0);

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

            if (control.WaterfallBatch is null && e.NewValue is SpectrumFrame frame)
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

            if (VisibleFrequencyRange is not null || ActualWidth <= 0 || ActualHeight <= 0)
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
            if (VisibleFrequencyRange is not null)
            {
                return;
            }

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
            renderedTimedRow = -1;

            if (WaterfallBatch is null)
            {
                EnsureBitmap(SpectrumFrame?.PowerDbmValues.Length ?? 0);
            }

            if (bitmapBuffer.Bitmap is not { } bitmap)
            {
                drawingContext.DrawRectangle(Brushes.Black, null, new Rect(0, 0, ActualWidth, ActualHeight));
                return;
            }

            viewport.Set(ZoomFactor, PanX);
            var zoom = viewport.Zoom;
            var pan = viewport.Pan;
            if (VisibleFrequencyRange is { } visible)
            {
                var first = WaterfallBatch?.FrequencyStartMhz ?? SpectrumFrame?.FrequencyStartMhz ?? 0;
                var last = WaterfallBatch?.FrequencyEndMhz ?? SpectrumFrame?.FrequencyEndMhz ?? 0;
                if (!FrequencyViewport.TryResolve(visible, first, last, out var start, out var end))
                {
                    drawingContext.DrawRectangle(Brushes.Black, null, new Rect(0, 0, ActualWidth, ActualHeight));
                    return;
                }

                var span = end - start;
                zoom = 1 / span;
                pan = span < 1 ? (start + end - 1) / (1 - span) : 0;
            }

            renderer.Render(
                drawingContext,
                bitmap,
                bitmapBuffer.NewestRow,
                ActualWidth,
                ActualHeight,
                zoom,
                pan);
            renderedTimedRow = lastTimedRow;
        }

        private void ResetBuffer()
        {
            bitmapBuffer.Reset();
            accumulator.Reset();
            timedStream = null;
            lastTimedRow = -1;
            firstTimedRow = -1;
            renderedTimedRow = -1;
            lastQueuedTimedRow = -1;
            pendingTimedBatches.Clear();
            CancelTimedRetry();
            InvalidateVisual();
        }

        private void EnsureBitmap(int binWidth)
        {
            var historyHeight = HistoryLineCount;

            if (binWidth <= 0 || historyHeight <= 0)
            {
                return;
            }

            var widthLimit = MaximumBitmapWidth;
            if (widthLimit > 0)
            {
                binWidth = Math.Min(binWidth, widthLimit);
            }

            if (bitmapBuffer.Ensure(binWidth, historyHeight))
            {
                bitmapBuffer.FillWithFloorColor(gradientLookup.ResolvePackedBgra32(0));
                accumulator.Reset();
            }
        }

        private void HandleFrame(SpectrumFrame frame)
        {
            EnsureBitmap(frame.PowerDbmValues.Length);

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

            bitmap.Lock();
            try
            {
                WriteLockedRow(bitmap, row, minimum, maximum);
            }
            finally
            {
                bitmap.Unlock();
            }
        }

        private void AppendBatch(TimedWaterfallBatch batch)
        {
            if (!ReferenceEquals(timedStream, batch.Stream))
            {
                ResetBuffer();
                timedStream = batch.Stream;
                lastTimedRow = batch.FirstIndex - 1;
                lastQueuedTimedRow = lastTimedRow;
            }

            EnsureBitmap(batch.BinCount);
            if (bitmapBuffer.Bitmap is not { } bitmap || batch.LastIndex <= lastQueuedTimedRow)
            {
                return;
            }

            lastQueuedTimedRow = batch.LastIndex;
            pendingTimedBatches.Enqueue(batch);
            var oldestVisibleRow = lastQueuedTimedRow - bitmap.PixelHeight + 1;
            while (pendingTimedBatches.TryPeek(out var oldest) && oldest.LastIndex < oldestVisibleRow)
            {
                pendingTimedBatches.Dequeue();
            }

            FlushTimedRows();
        }

        private void FlushTimedRows()
        {
            if (pendingTimedBatches.Count == 0 || bitmapBuffer.Bitmap is not { } bitmap)
            {
                CancelTimedRetry();
                return;
            }

            if (!bitmap.TryLock(new Duration(TimeSpan.Zero)))
            {
                if (IsLoaded && !retryScheduled)
                {
                    CompositionTarget.Rendering += OnTimedRetry;
                    retryScheduled = true;
                }

                return;
            }

            CancelTimedRetry();
            var minimum = DisplayMinimumPowerDbm;
            var maximum = Math.Max(minimum + 1.0, DisplayMaximumPowerDbm);
            accumulator.SetTarget(1, 1);
            try
            {
                var oldestVisibleRow = lastQueuedTimedRow - bitmap.PixelHeight + 1;
                while (pendingTimedBatches.TryPeek(out var batch))
                {
                    WriteLockedBatch(bitmap, batch, Math.Max(lastTimedRow + 1, oldestVisibleRow), minimum, maximum);
                    pendingTimedBatches.Dequeue();
                }
            }
            finally
            {
                bitmap.Unlock();
            }

            InvalidateVisual();
        }

        private void WriteLockedBatch(WriteableBitmap bitmap, TimedWaterfallBatch batch,
            long firstIndex, double minimum, double maximum)
        {
            var rows = batch.Rows;
            var position = 0;
            while (position < rows.Count && rows[position].Index < firstIndex)
            {
                position++;
            }

            for (var index = firstIndex; index <= batch.LastIndex; index++)
            {
                double[]? row = null;
                if (position < rows.Count && rows[position].Index == index)
                {
                    if (accumulator.TryAccumulateMaxRow(rows[position].Peaks.PowerDbmValues,
                        bitmap.PixelWidth, minimum, maximum, out var values))
                    {
                        row = values;
                    }

                    position++;
                }

                WriteLockedRow(bitmap, row, minimum, maximum);
                if (firstTimedRow < 0)
                {
                    firstTimedRow = index;
                }
                lastTimedRow = index;
            }
        }

        private void OnTimedRetry(object? sender, EventArgs e) => FlushTimedRows();

        private void CancelTimedRetry()
        {
            if (retryScheduled)
            {
                CompositionTarget.Rendering -= OnTimedRetry;
                retryScheduled = false;
            }
        }

        private void WriteLockedRow(WriteableBitmap bitmap, double[]? row,
            double minimum, double maximum)
        {
            rowWriter.WriteLockedRow(bitmapBuffer, bitmap, row, minimum, maximum,
                Math.Max(0.0, DitherDb), Gamma <= 0 ? 1.0 : Gamma, gradientLookup);
        }
    }
}
