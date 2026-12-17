using SpectrumWaterfallMonitor.Controls.Inspection;
using SpectrumWaterfallMonitor.Core.Generation;
using SpectrumWaterfallMonitor.Core.Models;
using SpectrumWaterfallMonitor.Wpf.Demo.DemoData;
using SpectrumWaterfallMonitor.Wpf.Demo.Infrastructure;
using SpectrumWaterfallMonitor.Wpf.Demo.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;

namespace SpectrumWaterfallMonitor.Wpf.Demo.ViewModels
{
    public sealed class MainViewModel : ViewModelBase
    {
        private static readonly TimeSpan WaterfallRowDuration = TimeSpan.FromMilliseconds(50);
        private SpectrumGeneratorOptions generationOptions;
        private PeriodicTimer? producerTimer;
        private TimedSpectrumFrameBuffer frameBuffer = new(WaterfallRowDuration, maximumWaterfallBins: 2048);

        private bool isRunning;
        private SpectrumFrame currentFrame;
        private TimedWaterfallBatch? waterfallBatch;
        private string loadSummary = string.Empty;
        private long measurementStart;
        private long previousUpdate;
        private int receivedFrames;
        private int displayedFrames;
        private double longestUpdateGap;
        private PresetItem selectedPreset;
        private int historyLineCount = 200;
        private bool inspectBand;
        private double centerMhz = 100;
        private double spanMhz = 2;

        public MainViewModel()
        {
            StartCommand = new RelayCommand(Start, CanStart);
            StopCommand = new RelayCommand(Stop, CanStop);

            Presets = PresetCatalog.Create();
            selectedPreset = Presets[0];
            generationOptions = selectedPreset.Factory();
            currentFrame = CreateInitialFrame(generationOptions);
        }

        public bool IsRunning
        {
            get => isRunning;
            private set
            {
                if (SetProperty(ref isRunning, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public SpectrumFrame CurrentFrame
        {
            get => currentFrame;
            private set => SetProperty(ref currentFrame, value);
        }

        public TimedWaterfallBatch? WaterfallBatch
        {
            get => waterfallBatch;
            private set => SetProperty(ref waterfallBatch, value);
        }

        public string LoadSummary
        {
            get => loadSummary;
            private set => SetProperty(ref loadSummary, value);
        }

        public IReadOnlyList<PresetItem> Presets { get; }

        public PresetItem SelectedPreset
        {
            get => selectedPreset;
            set
            {
                if (SetProperty(ref selectedPreset, value))
                {
                    ApplyPreset(selectedPreset);
                }
            }
        }

        public int HistoryLineCount
        {
            get => historyLineCount;
            set => SetProperty(ref historyLineCount, value);
        }

        public ICommand StartCommand { get; }
        public ICommand StopCommand { get; }
        public IqSampleSource LiveIqSource { get; } = new SyntheticIqSource();

        public bool InspectBand
        {
            get => inspectBand;
            set
            {
                if (SetProperty(ref inspectBand, value))
                {
                    RaisePropertyChanged(nameof(VisibleFrequencyRange));
                }
            }
        }

        public double CenterMhz
        {
            get => centerMhz;
            set
            {
                if (SetProperty(ref centerMhz, value))
                {
                    RaisePropertyChanged(nameof(VisibleFrequencyRange));
                }
            }
        }

        public double SpanMhz
        {
            get => spanMhz;
            set
            {
                if (SetProperty(ref spanMhz, value))
                {
                    RaisePropertyChanged(nameof(VisibleFrequencyRange));
                }
            }
        }

        public FrequencyRange? VisibleFrequencyRange =>
            inspectBand ? new FrequencyRange(centerMhz - spanMhz / 2, centerMhz + spanMhz / 2) : null;

        private void Start()
        {
            frameBuffer = new TimedSpectrumFrameBuffer(WaterfallRowDuration, maximumWaterfallBins: 2048);
            WaterfallBatch = null;
            var source = new SpectrumGenerator(generationOptions);
            var buffer = frameBuffer;
            var rate = generationOptions.UpdateRateHz;
            var cadence = new PeriodicTimer(TimeSpan.FromMilliseconds(8));
            producerTimer = cadence;
            _ = Task.Run(async () =>
            {
                var origin = Stopwatch.GetTimestamp();
                var previousWake = origin;
                var pendingFrames = 0.0;
                while (await cadence.WaitForNextTickAsync().ConfigureAwait(false))
                {
                    var now = Stopwatch.GetTimestamp();
                    pendingFrames += Math.Min(0.05, Stopwatch.GetElapsedTime(previousWake, now).TotalSeconds) * rate;
                    previousWake = now;
                    var count = (int)pendingFrames;
                    pendingFrames -= count;
                    for (var i = 0; i < count; i++)
                    {
                        var timestamp = Stopwatch.GetElapsedTime(origin, now) -
                            TimeSpan.FromSeconds((count - 1 - i + pendingFrames) / rate);
                        buffer.Add(source.CreateNextFrame(), timestamp);
                    }
                }
            });

            measurementStart = Stopwatch.GetTimestamp();
            previousUpdate = 0;
            receivedFrames = 0;
            displayedFrames = 0;
            longestUpdateGap = 0;
            LoadSummary = string.Empty;
            IsRunning = true;
            CompositionTarget.Rendering += OnRendering;
        }

        internal void Stop()
        {
            IsRunning = false;
            CompositionTarget.Rendering -= OnRendering;
            producerTimer?.Dispose();
            producerTimer = null;
        }

        private bool CanStart() => !IsRunning;

        private bool CanStop() => IsRunning;

        private void OnRendering(object? sender, EventArgs e)
        {
            frameBuffer.Drain(out var spectrum, out var waterfall, out var count);
            if (waterfall is not null)
            {
                WaterfallBatch = waterfall;
            }
            if (spectrum is null)
            {
                return;
            }

            CurrentFrame = spectrum;

            var now = Stopwatch.GetTimestamp();
            if (previousUpdate != 0)
            {
                longestUpdateGap = Math.Max(longestUpdateGap, Stopwatch.GetElapsedTime(previousUpdate, now).TotalMilliseconds);
            }

            previousUpdate = now;
            receivedFrames += count;
            displayedFrames++;
            var elapsed = Stopwatch.GetElapsedTime(measurementStart, now).TotalSeconds;
            if (elapsed >= 1)
            {
                LoadSummary = $"{receivedFrames / elapsed:F0} input/s   {displayedFrames / elapsed:F0} display updates/s   max gap {longestUpdateGap:F0} ms";
                measurementStart = now;
                receivedFrames = 0;
                displayedFrames = 0;
                longestUpdateGap = 0;
            }
        }

        private void ApplyPreset(PresetItem preset)
        {
            var wasRunning = IsRunning;
            if (wasRunning)
            {
                Stop();
            }

            generationOptions = preset.Factory();

            CurrentFrame = CreateInitialFrame(generationOptions);
            WaterfallBatch = null;

            if (wasRunning)
            {
                Start();
            }
        }

        private static SpectrumFrame CreateInitialFrame(SpectrumGeneratorOptions options) => new(
            options.FrequencyStartMhz,
            options.FrequencyEndMhz,
            options.MinimumPowerDbm,
            options.MaximumPowerDbm,
            new double[options.BinCount]);
    }
}
