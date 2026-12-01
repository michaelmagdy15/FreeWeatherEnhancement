using System.Windows;
using System.Windows.Controls;
using SkyWeave.App.ViewModels;

namespace SkyWeave.App.Views.Pages;

public partial class FlightDeckView : UserControl
{
    public FlightDeckView()
    {
        InitializeComponent();
    }

    private void OnCopyMetarClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && !string.IsNullOrWhiteSpace(vm.WeatherDisplay.RawMetar))
        {
            try
            {
                Clipboard.SetText(vm.WeatherDisplay.RawMetar);
                vm.AppendLog("Copied decoded station METAR to clipboard.");
            }
            catch { }
        }
    }

    private void OnClearLogClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SessionLog.Clear();
            vm.LogMessages = string.Empty;
        }
    }
}
