# SpectrumWaterfallMonitor

NuGet-пакет і demo-проєкт для відображення спектра та waterfall у WPF.

## Структура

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

## Проєкти

- `src/SpectrumWaterfallMonitor.Controls` — основний продукт і єдиний NuGet-пакет `SpectrumWaterfallMonitor`
- `src/SpectrumWaterfallMonitor.Core` — технічна залежність для моделей і генерації спектральних кадрів
- `samples/SpectrumWaterfallMonitor.Wpf.Demo` — demo-застосунок з готовими сценаріями: noise-only, single carrier, drifting carrier, wideband block, radio ether, stress test

## Збірка

```bash
dotnet build SpectrumWaterfallMonitor.slnx -c Release
dotnet pack src/SpectrumWaterfallMonitor.Controls/SpectrumWaterfallMonitor.Controls.csproj -c Release
```

Готовий пакет буде в:

`src/SpectrumWaterfallMonitor.Controls/bin/Release/SpectrumWaterfallMonitor.0.1.0.nupkg`
