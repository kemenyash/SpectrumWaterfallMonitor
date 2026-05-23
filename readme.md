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

## Build

```bash
dotnet restore SpectrumWaterfallMonitor.slnx
dotnet build SpectrumWaterfallMonitor.slnx -c Release
dotnet test tests/SpectrumWaterfallMonitor.Core.Tests/SpectrumWaterfallMonitor.Core.Tests.csproj -c Release
dotnet pack src/SpectrumWaterfallMonitor.Controls/SpectrumWaterfallMonitor.Controls.csproj -c Release
```

The package is produced at:

`src/SpectrumWaterfallMonitor.Controls/bin/Release/SpectrumWaterfallMonitor.0.1.0.nupkg`

## Demo

The sample app lives in `samples/SpectrumWaterfallMonitor.Wpf.Demo` and includes a few built-in scenarios:

- radio band simulation
- noise only
- single carrier
- drifting carrier
- wideband block
- stress test

## Publishing

```bash
dotnet nuget push src/SpectrumWaterfallMonitor.Controls/bin/Release/SpectrumWaterfallMonitor.0.1.0.nupkg --api-key <YOUR_NUGET_API_KEY> --source https://api.nuget.org/v3/index.json
```
