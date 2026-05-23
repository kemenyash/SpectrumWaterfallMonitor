using SpectrumWaterfallMonitor.Core.Generation;
using System;

namespace SpectrumWaterfallMonitor.Wpf.Demo.Models
{
    public sealed class PresetItem
    {
        public string Name { get; }
        public Func<SpectrumGeneratorOptions> Factory { get; }

        public PresetItem(string name, Func<SpectrumGeneratorOptions> factory)
        {
            Name = name;
            Factory = factory;
        }

        public override string ToString() => Name;
    }
}
