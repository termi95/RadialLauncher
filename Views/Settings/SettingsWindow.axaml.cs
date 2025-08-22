using Avalonia.Controls;
using Avalonia.Interactivity;
using RadialLauncher.Services;
using RadialLauncher.ViewModels;
using System.Collections.Generic;

namespace RadialLauncher.Views.Settings
{
    public enum HotkeyTarget { OpenRadial, CloseApp }
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            DataContext = new AppLinksViewModel();
            LoadHotkeys();
        }
        private void LoadHotkeys()
        {
            if (SettingsService.config != null)
            {
                OpenRadialPicker.Keys = SettingsService.config.OpenRadial;
                CloseApp.Keys = SettingsService.config.CloseApp;

                OpenRadialPicker.HotkeyChanged += (_, keys) => OnHotkeyChanged(HotkeyTarget.OpenRadial, keys);
                CloseApp.HotkeyChanged += (_, keys) => OnHotkeyChanged(HotkeyTarget.CloseApp, keys);
            }
        }
        private void OnHotkeyChanged(HotkeyTarget target, IList<string> keys)
        {
            if (SettingsService.config == null)
                return;

            switch (target)
            {
                case HotkeyTarget.OpenRadial:
                    SettingsService.config.OpenRadial = [.. keys];
                    break;

                case HotkeyTarget.CloseApp:
                    SettingsService.config.CloseApp = [.. keys];
                    break;
            }

            SettingsService.Save();

            HotkeyService.UpdateFromConfig(SettingsService.config);
        }

        private void OnSaveClick(object? sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
