# SpectrumWaterfallMonitor for WPF

`SpectrumWaterfallMonitor` is a WPF package for rendering:
- live spectrum
- waterfall history
- zoom/pan interaction for the waterfall view

## Public API

- `SpectrumWaterfallMonitor.Controls.Spectrum.SpectrumControl`
- `SpectrumWaterfallMonitor.Controls.Waterfall.WaterfallControl`
- `SpectrumWaterfallMonitor.Core.Models.SpectrumFrame`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumGenerator`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumGeneratorOptions`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumPeakOptions`

## Basic Usage

```xml
<Window
    xmlns:spectrum="clr-namespace:SpectrumWaterfallMonitor.Controls.Spectrum;assembly=SpectrumWaterfallMonitor.Controls"
    xmlns:waterfall="clr-namespace:SpectrumWaterfallMonitor.Controls.Waterfall;assembly=SpectrumWaterfallMonitor.Controls">

    <spectrum:SpectrumControl
        BackgroundBrush="Black"
        GridBrush="#282828"
        LineBrush="#DCDC50"
        FallSmoothing="0.12"
        RiseSmoothing="0.55"
        SpectrumFrame="{Binding CurrentFrame}" />

    <waterfall:WaterfallControl
        DitherDb="0.25"
        DisplayMaximumPowerDbm="-20"
        DisplayMinimumPowerDbm="-120"
        Gamma="1.0"
        HistoryLineCount="{Binding HistoryLineCount}"
        SpectrumFrame="{Binding CurrentFrame}" />
</Window>
```

The controls expect the host application to keep updating `SpectrumFrame` with new spectrum data.
