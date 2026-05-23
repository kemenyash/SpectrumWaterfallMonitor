# SpectrumWaterfallMonitor

`SpectrumWaterfallMonitor` is a small WPF library for rendering a live spectrum view and a scrolling waterfall view from incoming spectrum frames.

The repository contains the package itself, a small core library with shared models and generation helpers, and a demo application used to exercise the controls during development.

## Packages

- `SpectrumWaterfallMonitor` - the published NuGet package

## Repository Layout

```text
src/
  SpectrumWaterfallMonitor.Controls/
  SpectrumWaterfallMonitor.Core/
samples/
  SpectrumWaterfallMonitor.Wpf.Demo/
tests/
  SpectrumWaterfallMonitor.Core.Tests/
```

## Getting Started

Install the package:

```bash
dotnet add package SpectrumWaterfallMonitor
```

The package exposes two controls:

- `SpectrumControl` for the live line view
- `WaterfallControl` for the scrolling history view

Both controls consume `SpectrumFrame` instances supplied by your application.


## Demo

The sample app lives in `samples/SpectrumWaterfallMonitor.Wpf.Demo` and includes a few built-in scenarios:

- radio band simulation
- noise only
- single carrier
- drifting carrier
- wideband block
- stress test