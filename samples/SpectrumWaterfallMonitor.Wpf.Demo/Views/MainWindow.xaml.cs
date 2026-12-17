using SpectrumWaterfallMonitor.Wpf.Demo.ViewModels;
using System;
using System.Windows;

namespace SpectrumWaterfallMonitor.Wpf.Demo
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Width = Math.Min(Width, SystemParameters.WorkArea.Width);
            Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        }

        private void OnPresetsUnloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.Stop();
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.Stop();
            }

            base.OnClosed(e);
        }
    }
}
