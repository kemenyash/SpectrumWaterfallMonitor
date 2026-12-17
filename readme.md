# SpectrumWaterfallMonitor for WPF

Keep a live spectrum and waterfall responsive while you zoom into a carrier or revisit a short burst. Bind one WPF control to an I/Q source for the full workspace, or use the spectrum and waterfall controls with frames from your own DSP pipeline.

![Live I/Q spectrum and scrolling waterfall with the band comparison panel](assets/live-iq-workspace.jpg)

## Built for live signal tools

- **Keep the UI responsive.** Acquisition and I/Q analysis run in the background. The UI displays the latest spectrum and applies completed waterfall rows in batches.
- **Keep short bursts visible.** Each timed waterfall row preserves per-bin peaks. A delay in the UI postpones the rows without changing the time each row represents.
- **Inspect a signal while capture continues.** Select a band or click a historical row to compare display zoom with narrowband Zoom FFT. Save the raw I/Q fragment and reopen it for another look.
- **Integrate at the level you need.** Use the bindable SpectrumWaterfallView workspace or compose SpectrumControl and WaterfallControl around your own frame source. The package uses .NET and WPF without third-party dependencies.

## Get started

```bash
dotnet add package SpectrumWaterfallMonitor
```

Targets **.NET 10 for Windows**. See the [package README](src/SpectrumWaterfallMonitor.Controls/readme.md) for XAML bindings, I/Q source requirements, and the standalone controls.

## Try the demo

```bash
dotnet run --project samples/SpectrumWaterfallMonitor.Wpf.Demo/SpectrumWaterfallMonitor.Wpf.Demo.csproj
```

Open **Live I/Q** to inspect a signal or reopen a capture as the live waterfall keeps scrolling. In **Spectrum presets**, try **High Throughput** to see the observed input and UI update rates for a high-resolution synthetic stream. [Demo guide](samples/SpectrumWaterfallMonitor.Wpf.Demo/readme.md)

![A saved burst reopened for Zoom FFT analysis while the live waterfall continues](assets/zoom-fft-capture.jpg)
