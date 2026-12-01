using System.Windows;
using System.Windows.Controls;
using SkyWeave.App.ViewModels;

namespace SkyWeave.App.Views.Pages;

public partial class SettingsView : UserControl
{
    private bool _syncingPassword;

    public SettingsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && AirmatePasswordBox.Password != vm.Settings.AirmatePassword)
        {
            _syncingPassword = true;
            AirmatePasswordBox.Password = vm.Settings.AirmatePassword;
            _syncingPassword = false;
        }
    }

    private void OnAirmatePasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingPassword) return;
        if (DataContext is MainViewModel vm)
        {
            vm.Settings.AirmatePassword = AirmatePasswordBox.Password;
        }
    }

    private void OnPluginToggleChanged(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox cb && cb.DataContext is PluginItemViewModel plugin && DataContext is MainViewModel vm)
        {
            vm.Settings.SetPluginEnabled(plugin.PluginId, plugin.IsEnabled);
        }
    }
}
