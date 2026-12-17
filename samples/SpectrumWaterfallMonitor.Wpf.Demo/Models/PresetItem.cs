using SpectrumWaterfallMonitor.Core.Generation;
using System;

namespace SpectrumWaterfallMonitor.Wpf.Demo.Models
{
    public sealed class PresetItem
    {
        public required string Name { get; init; }
        public required Func<SpectrumGeneratorOptions> Factory { get; init; }

        public override string ToString() => Name;
    }
}
