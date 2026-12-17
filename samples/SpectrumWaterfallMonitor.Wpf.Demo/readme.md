# SpectrumWaterfallMonitor.Wpf.Demo

This sample application is used to exercise the controls in realistic-looking scenarios while the package evolves.

## Included Scenarios

- radio band simulation
- noise only
- single carrier
- drifting carrier
- wideband block
- stress test
- high throughput at 16,384 bins and a target of 240 input frames per second

The demo reports the number of input frames consumed per second, the number of updates applied on the WPF dispatcher per second, and the longest gap between those updates in each measurement interval.

The waterfall uses 50 ms acquisition intervals. The producer reduces each completed row to at most 2,048 bins while retaining the peak in each range. The spectrum uses the full input frame.

The **Live I/Q** tab uses the packaged SpectrumWaterfallView control, with its Source property bound to the demo's synthetic I/Q source. The wideband spectrum and 50 ms waterfall keep updating while the two inspection plots compare display zoom and Zoom FFT. Each pair uses windows ending at the same sample in the live capture, with a longer observation window for Zoom FFT. Two tones near the center are 500 Hz apart. A drifting carrier and periodic bursts are visible in the wideband overview.

Drag the divider to resize the live overview and inspection panes. For full-width plots of individual signal shapes, open **Spectrum presets**.

Click or drag the live spectrum to choose the inspection band. On either comparison plot, use the mouse wheel, a touchpad pinch that Windows reports as wheel input, or a WPF touch scale gesture. The two plots share the selected frequency span. FFT decimation changes only when crossing a threshold. The live waterfall's row counter lets you see that acquisition continues during inspection.

Click a waterfall event to pin its 50 ms row and frequency. The short marks to the left of center are 12 ms bursts. The comparison selects the strongest window near the clicked frequency from the retained raw I/Q and keeps analyzing that row while the live display keeps scrolling. **Back to live** reconnects the inspection plots to incoming samples. The in-memory sample ring covers the visible history; a pinned copy stays available after its row scrolls out of view.

After pinning a row, select **Save I/Q…** to write an .iqcap file. **Open I/Q…** loads it into the inspection panel and restores the captured I/Q, frequency range, and Zoom FFT settings. You can zoom the loaded capture or open it after restarting the demo. The live spectrum and waterfall use their own feed throughout file operations.

The demo's versioned .iqcap format stores the acquisition sample rate and center frequency, the 50 ms row index, the selected span and Zoom FFT settings, and the raw complex samples with the preceding filter context. Each I/Q pair uses two little-endian 64-bit floating-point values.

The **Spectrum presets** tab retains the original generated-frame scenarios and the shared **Inspect band** controls.

## Run

```bash
dotnet run --project samples/SpectrumWaterfallMonitor.Wpf.Demo/SpectrumWaterfallMonitor.Wpf.Demo.csproj
```
