# SpectrumWaterfallMonitor for WPF

Keep a live spectrum and waterfall responsive while you zoom into a carrier or revisit a short burst. Bind one WPF control to an I/Q source for the full workspace, or use the spectrum and waterfall controls with frames from your own DSP pipeline.

![Full-width Radio Ether spectrum and waterfall with multiple signals](assets/preset-radio-ether.jpg)

*Radio Ether preset showing narrow carriers and a wide signal across the simulated band.*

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

Open **Live I/Q** to inspect a signal or reopen a capture as the live waterfall keeps scrolling. Drag the divider to give the overview or the comparison plots more space. [Demo guide](samples/SpectrumWaterfallMonitor.Wpf.Demo/readme.md)

![Live I/Q spectrum and scrolling waterfall with the band comparison panel](assets/live-iq-workspace.jpg)

### Reopen a captured burst

The comparison panel resolves two tones 500 Hz apart while the live overview keeps updating.

![A saved burst reopened for Zoom FFT analysis while the live waterfall continues](assets/zoom-fft-capture.jpg)

### Explore Spectrum presets

The second tab uses the full window for a spectrum and waterfall. It shows how the same controls handle several signal shapes and input rates.

**Drifting Carrier** shows a carrier changing frequency over time.

![Full-width Drifting Carrier spectrum with a curved trace across the waterfall history](assets/preset-drifting-carrier.jpg)

**Wideband Block** shows the width and changing edges of a broadband signal.

![Full-width spectrum and waterfall of a wideband signal](assets/preset-wideband-block.jpg)

**High Throughput** reports the observed input rate and display update rate for a stream configured for 16,384 bins and 240 input frames per second.

![Full-width High Throughput preset with live update counters](assets/high-throughput-demo.jpg)
