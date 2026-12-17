using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SpectrumWaterfallMonitor.Controls.Inspection
{
    public partial class SpectrumWaterfallView
    {
        private void OnWaterfallClick(object sender, MouseButtonEventArgs e)
        {
            var position = e.GetPosition(LiveWaterfall);
            if (!LiveWaterfall.TryGetTimedRowIndex(position.Y, out var row))
            {
                return;
            }

            selectedRow = row;
            importedCapture = null;
            centerMhz = LiveFormat.OverviewStartMhz + Math.Clamp(position.X / LiveWaterfall.ActualWidth, 0, 1) * LiveFormat.OverviewWidthMhz;
            ReturnToLiveButton.IsEnabled = true;
            UpdateComparison(retune: true);
            if (displayedInspection != inspection)
            {
                InspectionStatus.Text = $"Loading row {row + 1:N0}";
            }
            e.Handled = true;
        }

        private double FrequencyAt(double x)
        {
            var fraction = Math.Clamp(x / Math.Max(1, Overview.ActualWidth), 0, 1);
            return LiveFormat.OverviewStartMhz + fraction * LiveFormat.OverviewWidthMhz;
        }

        private void UpdateSelection(double startMhz, double endMhz)
        {
            if (Selection is null)
            {
                return;
            }

            var left = (startMhz - LiveFormat.OverviewStartMhz) / LiveFormat.OverviewWidthMhz * Overview.ActualWidth;
            Selection.Width = (endMhz - startMhz) / LiveFormat.OverviewWidthMhz * Overview.ActualWidth;
            Selection.Height = Overview.ActualHeight;
            Canvas.SetLeft(Selection, left);
        }

        private void OnOverviewDown(object sender, MouseButtonEventArgs e)
        {
            dragStart = e.GetPosition(Overview).X;
            Overview.CaptureMouse();
        }

        private void OnOverviewMove(object sender, MouseEventArgs e)
        {
            if (dragStart is double start)
            {
                var end = e.GetPosition(Overview).X;
                UpdateSelection(FrequencyAt(Math.Min(start, end)), FrequencyAt(Math.Max(start, end)));
            }
        }

        private void OnOverviewUp(object sender, MouseButtonEventArgs e)
        {
            if (dragStart is not double start)
            {
                return;
            }

            var end = e.GetPosition(Overview).X;
            var first = FrequencyAt(start);
            var last = FrequencyAt(end);
            centerMhz = (first + last) / 2;
            if (Math.Abs(end - start) >= 4)
            {
                spanMhz = Math.Clamp(Math.Abs(last - first), InspectionFormat.MinimumSpanMhz, InspectionFormat.MaximumSpanMhz);
            }

            dragStart = null;
            Overview.ReleaseMouseCapture();
            UpdateComparison();
        }

        private void OnOverviewWheel(object sender, MouseWheelEventArgs e)
        {
            centerMhz = FrequencyAt(e.GetPosition(Overview).X);
            spanMhz = Math.Clamp(spanMhz / WheelScale(e.Delta), InspectionFormat.MinimumSpanMhz, InspectionFormat.MaximumSpanMhz);
            UpdateComparison();
            e.Handled = true;
        }

        private void OnComparisonWheel(object sender, MouseWheelEventArgs e)
        {
            var plot = (FrameworkElement)sender;
            ZoomAt(e.GetPosition(plot).X, plot.ActualWidth, WheelScale(e.Delta));
            e.Handled = true;
        }

        private static double WheelScale(int delta) => Math.Pow(1.25, delta / 120.0);

        private void OnComparisonManipulationStarting(object sender, ManipulationStartingEventArgs e)
        {
            e.ManipulationContainer = (FrameworkElement)sender;
            e.Mode = ManipulationModes.Scale;
            e.Handled = true;
        }

        private void OnComparisonManipulationDelta(object sender, ManipulationDeltaEventArgs e)
        {
            var plot = (FrameworkElement)sender;
            ZoomAt(e.ManipulationOrigin.X, plot.ActualWidth, e.DeltaManipulation.Scale.X);
            e.Handled = true;
        }

        private void ZoomAt(double x, double width, double scale)
        {
            if (width <= 0 || !double.IsFinite(scale) || scale <= 0)
            {
                return;
            }

            var fractionFromCenter = Math.Clamp(x / width, 0, 1) - 0.5;
            var previousSpan = spanMhz;
            spanMhz = Math.Clamp(previousSpan / scale, InspectionFormat.MinimumSpanMhz, InspectionFormat.MaximumSpanMhz);
            centerMhz += fractionFromCenter * (previousSpan - spanMhz);
            UpdateComparison();
        }

        private void OnOverviewLostCapture(object sender, MouseEventArgs e)
        {
            dragStart = null;
            OnOverviewSizeChanged(sender, e);
        }

        private void OnOverviewSizeChanged(object sender, RoutedEventArgs e) =>
            UpdateSelection(centerMhz - spanMhz / 2, centerMhz + spanMhz / 2);
    }
}
