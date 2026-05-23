# SpectrumWaterfallMonitor for WPF

`SpectrumWaterfallMonitor` provides two lightweight WPF controls for spectrum-style visualizations:

- `SpectrumControl` renders the current frame as a line graph
- `WaterfallControl` renders frame history as a scrolling waterfall

The package is meant to stay out of the way: your application owns the data source, and the controls only deal with presentation.

## Installation

```bash
dotnet add package SpectrumWaterfallMonitor
```

## Quick Start

```xml
<Window
    xmlns:spectrum="clr-namespace:SpectrumWaterfallMonitor.Controls.Spectrum;assembly=SpectrumWaterfallMonitor.Controls"
    xmlns:waterfall="clr-namespace:SpectrumWaterfallMonitor.Controls.Waterfall;assembly=SpectrumWaterfallMonitor.Controls">

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="2*" />
            <RowDefinition Height="3*" />
        </Grid.RowDefinitions>

        <spectrum:SpectrumControl
            SpectrumFrame="{Binding CurrentFrame}" />

        <waterfall:WaterfallControl
            Grid.Row="1"
            HistoryLineCount="256"
            SpectrumFrame="{Binding CurrentFrame}" />
    </Grid>
</Window>
```

`CurrentFrame` should be a `SpectrumWaterfallMonitor.Core.Models.SpectrumFrame` instance that your application updates over time.

## Common Options

`SpectrumControl`
- `BackgroundBrush`
- `GridBrush`
- `LineBrush`
- `RiseSmoothing`
- `FallSmoothing`

`WaterfallControl`
- `HistoryLineCount`
- `DisplayMinimumPowerDbm`
- `DisplayMaximumPowerDbm`
- `DitherDb`
- `Gamma`
- `ZoomFactor`
- `PanX`

## Included Types

- `SpectrumWaterfallMonitor.Controls.Spectrum.SpectrumControl`
- `SpectrumWaterfallMonitor.Controls.Waterfall.WaterfallControl`
- `SpectrumWaterfallMonitor.Core.Models.SpectrumFrame`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumGenerator`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumGeneratorOptions`
- `SpectrumWaterfallMonitor.Core.Generation.SpectrumPeakOptions`

## Notes

- `SpectrumWaterfallMonitor.Core` ships inside the package as an implementation dependency.
- The demo project in this repository is a good reference if you want to wire the controls to a timer-driven or simulated source first.
