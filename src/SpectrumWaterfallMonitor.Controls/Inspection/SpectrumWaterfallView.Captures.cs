using Microsoft.Win32;
using SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace SpectrumWaterfallMonitor.Controls.Inspection
{
    public partial class SpectrumWaterfallView
    {
        private void UpdateFileButtons()
        {
            OpenCapture.IsEnabled = !fileOperationInProgress;
            var available = selectedRow.HasValue &&
                displayedInspection == inspection && !selectedSamples.IsEmpty;
            SetValue(IsCaptureAvailablePropertyKey, available);
            SaveCapture.IsEnabled = !fileOperationInProgress && available;
        }

        private async void OnSaveCapture(object sender, RoutedEventArgs e)
        {
            if (fileOperationInProgress || selectedRow is not long row || displayedInspection != inspection ||
                selectedSamples.IsEmpty)
            {
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "I/Q captures (*.iqcap)|*.iqcap",
                DefaultExt = ".iqcap",
                FileName = $"iq-row-{row + 1}.iqcap"
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            {
                return;
            }

            var path = dialog.FileName;
            await RunFileOperation("Saving I/Q…", async () =>
            {
                await SaveCaptureAsync(path);
                FileStatus.Text = $"Saved {Path.GetFileName(path)}";
            });
        }

        /// <summary>Saves the selected I/Q fragment in the versioned .iqcap format without blocking the UI.</summary>
        public Task SaveCaptureAsync(string path)
        {
            Dispatcher.VerifyAccess();
            if (!IsCaptureAvailable || selectedRow is not long row)
            {
                throw new InvalidOperationException("Select an available history row before saving.");
            }

            var capture = new IqCapture
            {
                RowIndex = row,
                CenterMhz = centerMhz,
                SpanMhz = spanMhz,
                Decimation = inspection.Decimation,
                AnalysisCenterMhz = inspection.CenterMhz,
                Samples = selectedSamples,
                Format = InspectionFormat
            };
            return Task.Run(() => IqCaptureFile.Save(path, capture));
        }

        private async void OnOpenCapture(object sender, RoutedEventArgs e)
        {
            if (fileOperationInProgress)
            {
                return;
            }

            var dialog = new OpenFileDialog { Filter = "I/Q captures (*.iqcap)|*.iqcap" };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            {
                return;
            }

            var path = dialog.FileName;
            await RunFileOperation("Opening I/Q…", async () =>
            {
                await OpenCaptureAsync(path);
                FileStatus.Text = $"Opened {Path.GetFileName(path)}";
            });
        }

        /// <summary>Opens an .iqcap file in the inspection panel of a loaded view.</summary>
        public async Task OpenCaptureAsync(string path)
        {
            Dispatcher.VerifyAccess();
            var currentSession = session ?? throw new InvalidOperationException("Load the view before opening a capture.");
            var capture = await Task.Run(() => IqCaptureFile.Open(path));
            if (!ReferenceEquals(session, currentSession))
            {
                throw new InvalidOperationException("The inspection view changed before the file finished opening.");
            }

            importedCapture = capture;
            selectedRow = capture.RowIndex;
            centerMhz = capture.CenterMhz;
            spanMhz = capture.SpanMhz;
            ReturnToLiveButton.IsEnabled = true;
            InspectionStatus.Text = "Analyzing saved I/Q…";
            UpdateComparison(restore: capture);
        }

        private async Task RunFileOperation(string status, Func<Task> operation)
        {
            fileOperationInProgress = true;
            UpdateFileButtons();
            FileStatus.Text = status;
            try
            {
                await operation();
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            {
                FileStatus.Text = error.Message;
            }
            finally
            {
                fileOperationInProgress = false;
                UpdateFileButtons();
            }
        }
    }
}
