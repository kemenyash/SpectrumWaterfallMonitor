# SpectrumWaterfallMonitor for WPF

`SpectrumWaterfallMonitor` — це WPF-пакет для відображення:
- live spectrum
- waterfall з історією кадрів
- zoom/pan для waterfall

## Публічний API

- `SpectrumWaterfallMonitor.Controls.Spectrum.SpectrumControl`
- `SpectrumWaterfallMonitor.Controls.Waterfall.WaterfallControl`
- `SpectrumWaterfallMonitor.Core.Models.SpectrumFrame`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumGenerator`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumGeneratorOptions`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumPeakOptions`

## Базове використання

```xml
<Window
    xmlns:waterfall="clr-namespace:SpectrumWaterfallMonitor.Controls.Waterfall;assembly=SpectrumWaterfallMonitor.Controls">

    <waterfall:WaterfallControl
        HistoryLineCount="{Binding HistoryLineCount}"
        SpectrumFrame="{Binding CurrentFrame}" />
</Window>
```

Контрол очікує, що застосунок буде оновлювати `SpectrumFrame` новими спектральними даними.
