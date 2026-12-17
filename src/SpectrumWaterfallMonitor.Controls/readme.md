# SpectrumWaterfallMonitor for WPF

**Responsive spectrum and waterfall displays for live I/Q and high-rate spectrum streams.** Add one bindable WPF control to monitor a band, inspect a short burst on the waterfall, and compare display zoom with narrowband Zoom FFT while the live feed keeps running.

![Full-width Radio Ether spectrum and waterfall with multiple signals](https://raw.githubusercontent.com/kemenyash/SpectrumWaterfallMonitor/master/assets/preset-radio-ether.jpg)

*Radio Ether preset showing narrow carriers and a wide signal across the simulated band.*

## What you can build

- **Live RF dashboards** with a current spectrum, scrolling history, and synchronized frequency zoom.
- **Signal inspection tools** that open raw I/Q from a historical waterfall row, resolve close carriers with Zoom FFT, and save or reopen the capture.
- **Custom WPF integrations** that bind a complete SpectrumWaterfallView workspace or use SpectrumControl and WaterfallControl with an existing DSP pipeline.

## Installation

```bash
dotnet add package SpectrumWaterfallMonitor
```

Targets **.NET 10 for Windows** and uses .NET and WPF without third-party dependencies.

## Quick Start

### Complete I/Q workspace

Add SpectrumWaterfallView to get the live spectrum and waterfall, synchronized zoom and band selection, historical I/Q inspection, Zoom FFT comparison, and capture file dialogs in one WPF control.

```xml
<inspection:SpectrumWaterfallView
    xmlns:inspection="clr-namespace:SpectrumWaterfallMonitor.Controls.Inspection;assembly=SpectrumWaterfallMonitor.Controls"
    Source="{Binding IqSource}"
    HistoryLineCount="200"
    VisibleFrequencyRange="{Binding SelectedBand, Mode=TwoWay}"
    SelectedHistoryRow="{Binding SelectedRow, Mode=TwoWay}" />
```

Implement IqSampleSource.ReadAsync to supply normalized System.Numerics.Complex samples in acquisition order. The view reads in the background and accepts partial reads. Return zero at end of stream and honor cancellation promptly. The source format accepts sample rates from 5,120 to 20,000,000 Hz in multiples of 20 Hz so every 50 ms row contains a whole number of samples. A live I/Q memory limit applies independently of the visible waterfall length, so older rows can remain visible after their raw samples expire.

Bind from LatestSpectrumFrame, LatestWaterfallBatch, ComparisonSpectrumFrame, ZoomSpectrumFrame, IsCaptureAvailable, or IsFileCapture to show state elsewhere in the application. Select a history row from the view model or click the waterfall. Set SelectedHistoryRow to null to return to live comparison. Use the built-in file buttons or call SaveCaptureAsync(path), OpenCaptureAsync(path), and ReturnToLive() on the UI dispatcher. Omit Source to open and inspect local .iqcap files without a live feed.

### Individual controls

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

CurrentFrame should be a SpectrumWaterfallMonitor.Core.Models.SpectrumFrame instance that your application updates over time.

### Frequency inspection

Bind both controls' VisibleFrequencyRange properties to the same FrequencyRange in MHz to inspect a band. For example, set the view model's InspectionRange to `new FrequencyRange(99, 101)` and use `VisibleFrequencyRange="{Binding InspectionRange}"` on both controls. With a range set, navigate by updating the shared value. Set it to null to restore the full spectrum and independent waterfall mouse zoom. Zoom uses the available bins, including the stored resolution of older waterfall rows.

### Optional I/Q input

IqSpectrumAnalyzer uses the .NET Complex type and a radix-2 FFT to build SpectrumFrame from a power-of-two block of I/Q samples. The periodic Hann window is enabled by default. The analyzer is independent of WPF, so it can run on the acquisition thread before the frames go into the buffer.

```csharp
var analyzer = new IqSpectrumAnalyzer(4096);
var frame = analyzer.Analyze(iqSamples, sampleRateHz: 2_000_000,
    centerFrequencyMhz: 100, fullScalePowerDbm: 0,
    minimumPowerDbm: -120, maximumPowerDbm: 0);
```

A zero reference gives relative dBFS for unit-amplitude complex input. For dBm, pass the calibrated power of that unit-amplitude tone. The returned values are tone levels per bin rather than power spectral density.

For narrowband analysis, IqZoomSpectrumAnalyzer translates the selected center to baseband, applies a Blackman-windowed low-pass FIR and decimates before computing the FFT. Pass a block of exactly RequiredSampleCount samples, including the FIR's input margin. Run it on the acquisition thread and use a new timed waterfall buffer when changing the acquisition frequency grid. The output bin spacing is the input sample rate divided by the decimation factor and FFT size. The extra input samples increase the observation time, and the filter attenuates the edges of the decimated band.

```csharp
var zoom = new IqZoomSpectrumAnalyzer(fftSize: 256, decimationFactor: 8);
var narrowFrame = zoom.Analyze(iqSamples, sampleRateHz: 256_000,
    inputCenterMhz: 100, zoomCenterMhz: 100, fullScalePowerDbm: 0,
    minimumPowerDbm: -120, maximumPowerDbm: 0);
```

### High-rate inputs

Acquisition and analysis run in the background in SpectrumWaterfallView. The UI gets the latest spectrum and batches of completed waterfall rows. Each timed row retains the strongest value per bin for its interval. If the UI falls behind, rows can arrive together while retaining their original time slots.

For a high-rate stream with a uniform waterfall timeline, create one TimedSpectrumFrameBuffer per stream with a fixed row duration such as 50 ms. On the producer thread, call Add with frames in acquisition order and timestamps relative to the acquisition epoch. Treat each submitted frame's values as read-only. Use AdvanceTo during an input gap once earlier frames can no longer arrive.

On the WPF dispatcher, call Drain at your display cadence. Assign the latest spectrum to SpectrumControl.SpectrumFrame and each ready batch to WaterfallControl.WaterfallBatch. Leave WaterfallControl.SpectrumFrame unset in this mode. Each waterfall row contains the per-bin maxima for its acquisition interval. An empty interval appears in the floor color. If the pending-row limit is exceeded, the oldest pending peaks are discarded, and their time slots also appear in the floor color. Create a new buffer when changing the frequency grid.

Set the buffer's maximumWaterfallBins to a positive value to reduce completed rows on the producer thread. The latest spectrum still uses the full input resolution.

If WPF is still using the waterfall bitmap, the control defers timed batches until a later render pass. It keeps pending rows that can still fit in the visible history and writes them in order when the bitmap becomes available.

For historical inspection, WaterfallControl.TryGetTimedRowIndex maps a vertical position to the acquisition row currently drawn there. Keep raw I/Q in IqSampleRingBuffer and use the row index, row duration, and acquisition sample clock to locate its samples. Copy the range before analyzing it if it must remain available after the ring wraps.

SpectrumFrameBuffer remains available for displays that use one waterfall row per UI update. In that mode, the duration represented by a row can vary.

## Common Options

**SpectrumControl**
- BackgroundBrush
- GridBrush
- LineBrush
- RiseSmoothing
- FallSmoothing

**WaterfallControl**
- HistoryLineCount
- MaximumBitmapWidth
- DisplayMinimumPowerDbm
- DisplayMaximumPowerDbm
- DitherDb
- Gamma
- ZoomFactor
- PanX

For high-resolution inputs or dashboards with many waterfalls, set `MaximumBitmapWidth="2048"` (or another width that suits your display and zoom). The waterfall stores the strongest bin in each reduced column. A value of zero keeps full bin resolution. Lower limits reduce bitmap memory and per-row color conversion at the cost of horizontal detail when zooming. Changing the limit clears the displayed history.

## Try the demo

Start with **Live I/Q**. Zoom into two tones 500 Hz apart, or reopen a saved burst while the live spectrum and waterfall keep updating. Drag the divider to give the overview or the comparison plots more room. The example compares **1,000 Hz per bin** for display zoom with **125 Hz per bin** for the selected Zoom FFT setting. [Demo source and run instructions](https://github.com/kemenyash/SpectrumWaterfallMonitor/tree/master/samples/SpectrumWaterfallMonitor.Wpf.Demo)

![Live I/Q spectrum and time-aligned waterfall beside the synchronized zoom comparison](https://raw.githubusercontent.com/kemenyash/SpectrumWaterfallMonitor/master/assets/live-iq-workspace.jpg)

![Saved two-tone burst reopened with two resolved Zoom FFT peaks while live rows continue](https://raw.githubusercontent.com/kemenyash/SpectrumWaterfallMonitor/master/assets/zoom-fft-capture.jpg)

### Spectrum presets

The second tab gives the standalone spectrum and waterfall the full window width.

**Drifting Carrier** shows a carrier changing frequency over time.

![Full-width Drifting Carrier spectrum with a curved trace across the waterfall history](https://raw.githubusercontent.com/kemenyash/SpectrumWaterfallMonitor/master/assets/preset-drifting-carrier.jpg)

**Wideband Block** shows the width and changing edges of a broadband signal.

![Full-width spectrum and waterfall of a wideband signal](https://raw.githubusercontent.com/kemenyash/SpectrumWaterfallMonitor/master/assets/preset-wideband-block.jpg)

**High Throughput** uses a synthetic stream configured for **16,384 bins and 240 input frames per second**. The status line reports observed input, UI updates, and the longest gap. These figures depend on the machine and window size.

![High-throughput preset showing the spectrum, waterfall, and observed input and display update rates](https://raw.githubusercontent.com/kemenyash/SpectrumWaterfallMonitor/master/assets/high-throughput-demo.jpg)
