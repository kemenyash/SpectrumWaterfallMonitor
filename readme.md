# SpectrumWaterfallMonitor

NuGet package and demo project for rendering spectrum and waterfall visualizations in WPF.

## Structure

```text
SpectrumWaterfallMonitor/
├── src/
│   ├── SpectrumWaterfallMonitor.Controls/
│   └── SpectrumWaterfallMonitor.Core/
├── samples/
│   └── SpectrumWaterfallMonitor.Wpf.Demo/
├── Directory.Build.props
├── SpectrumWaterfallMonitor.slnx
└── readme.md
```

## Projects

- `src/SpectrumWaterfallMonitor.Controls` - the main product and the only published NuGet package, `SpectrumWaterfallMonitor`
- `src/SpectrumWaterfallMonitor.Core` - a technical dependency for shared models and spectrum frame generation
- `samples/SpectrumWaterfallMonitor.Wpf.Demo` - a demo application with ready-made scenarios: noise-only, single carrier, drifting carrier, wideband block, radio ether, and stress test

## Build

```bash
dotnet build SpectrumWaterfallMonitor.slnx -c Release
dotnet pack src/SpectrumWaterfallMonitor.Controls/SpectrumWaterfallMonitor.Controls.csproj -c Release
```

The generated package will be available at:

`src/SpectrumWaterfallMonitor.Controls/bin/Release/SpectrumWaterfallMonitor.0.1.0.nupkg`
