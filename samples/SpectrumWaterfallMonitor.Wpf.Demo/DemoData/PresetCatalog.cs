using SpectrumWaterfallMonitor.Wpf.Demo.Models;
using System.Collections.Generic;

namespace SpectrumWaterfallMonitor.Wpf.Demo.DemoData
{
    internal static class PresetCatalog
    {
        public static IReadOnlyList<PresetItem> Create() =>
        [
            new() { Name = "Radio Ether (90-110 MHz, 20 Hz)", Factory = SpectrumGeneratorPresets.RadioEther_90To110MHz_20Hz },
            new() { Name = "Noise Only (90-110 MHz, 20 Hz)", Factory = SpectrumGeneratorPresets.NoiseOnly_90To110MHz_20Hz },
            new() { Name = "Single Carrier (90-110 MHz, 20 Hz)", Factory = SpectrumGeneratorPresets.SingleCarrier_90To110MHz_20Hz },
            new() { Name = "Drifting Carrier (90-110 MHz, 20 Hz)", Factory = SpectrumGeneratorPresets.DriftingCarrier_90To110MHz_20Hz },
            new() { Name = "Wideband Block (90-110 MHz, 20 Hz)", Factory = SpectrumGeneratorPresets.WidebandBlock_90To110MHz_20Hz },
            new() { Name = "Stress Test (90-110 MHz, 20 Hz)", Factory = SpectrumGeneratorPresets.StressTest_90To110MHz_20Hz },
            new()
            {
                Name = "High Throughput (16,384 bins, 240 Hz)",
                Factory = () => SpectrumGeneratorPresets.StressTest_90To110MHz_20Hz() with
                {
                    BinCount = 16_384,
                    UpdateRateHz = 240
                }
            }
        ];
    }
}
