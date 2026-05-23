using SpectrumWaterfallMonitor.Core.Generation;
using SpectrumWaterfallMonitor.Core.Models;
using SpectrumWaterfallMonitor.Wpf.Demo.DemoData;
using SpectrumWaterfallMonitor.Wpf.Demo.Infrastructure;
using SpectrumWaterfallMonitor.Wpf.Demo.Models;
using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Threading;

namespace SpectrumWaterfallMonitor.Wpf.Demo.ViewModels
{
    public sealed class MainViewModel : ViewModelBase
    {
        private SpectrumGeneratorOptions generationOptions = null!;
        private SpectrumGenerator generator = null!;
        private readonly DispatcherTimer timer;

        private bool isRunning;
        private SpectrumFrame currentFrame = null!;
        private ObservableCollection<PresetItem> presets = null!;
        private PresetItem selectedPreset = null!;
        private int historyLineCount;

        public MainViewModel()
        {
            StartCommand = new RelayCommand(Start, CanStart);
            StopCommand = new RelayCommand(Stop, CanStop);

            timer = new DispatcherTimer(DispatcherPriority.Render);
            timer.Tick += OnTimerTick;

            Initialize();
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

        public ObservableCollection<PresetItem> Presets
        {
            get => presets;
            private set => SetProperty(ref presets, value);
        }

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

        private void Initialize()
        {
            IsRunning = false;
            HistoryLineCount = 200;

            Presets =
            [
                new PresetItem("Радіоефір (90–110 МГц, 20 Гц)", SpectrumGeneratorPresets.RadioEther_90To110MHz_20Hz),
                new PresetItem("Тільки шум (90–110 МГц, 20 Гц)", SpectrumGeneratorPresets.NoiseOnly_90To110MHz_20Hz),
                new PresetItem("Один несучий сигнал (90–110 МГц, 20 Гц)", SpectrumGeneratorPresets.SingleCarrier_90To110MHz_20Hz),
                new PresetItem("Дрейфуючий сигнал (90–110 МГц, 20 Гц)", SpectrumGeneratorPresets.DriftingCarrier_90To110MHz_20Hz),
                new PresetItem("Широкосмуговий блок (90–110 МГц, 20 Гц)", SpectrumGeneratorPresets.WidebandBlock_90To110MHz_20Hz),
                new PresetItem("Стрес-тест (90–110 МГц, 20 Гц)", SpectrumGeneratorPresets.StressTest_90To110MHz_20Hz),
            ];

            SelectedPreset = Presets[0];
        }

        private void Start()
        {
            IsRunning = true;
            timer.Start();
        }

        private void Stop()
        {
            IsRunning = false;
            timer.Stop();
        }

        private bool CanStart() => !IsRunning;

        private bool CanStop() => IsRunning;

        private void OnTimerTick(object? sender, EventArgs e)
        {
            if (!IsRunning)
            {
                return;
            }

            CurrentFrame = generator.CreateNextFrame();
        }

        private void ApplyPreset(PresetItem preset)
        {
            var wasRunning = IsRunning;
            if (wasRunning)
            {
                Stop();
            }

            generationOptions = preset.Factory();
            generator = new SpectrumGenerator(generationOptions);
            timer.Interval = TimeSpan.FromSeconds(1.0 / generationOptions.UpdateRateHz);

            CurrentFrame = new SpectrumFrame(
                generationOptions.FrequencyStartMhz,
                generationOptions.FrequencyEndMhz,
                generationOptions.MinimumPowerDbm,
                generationOptions.MaximumPowerDbm,
                new double[generationOptions.BinCount]);

            if (wasRunning)
            {
                Start();
            }
        }
    }
}
