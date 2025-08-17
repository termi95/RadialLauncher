using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using RadialLauncher.Views.RadialOverlay;
using RadialLauncher.Views.Settings;
using ReactiveUI;
using System;

namespace RadialLauncher;

public static class TrayHelper
{
    public static TrayIcon? Tray;

    public static void InitTray()
    {
        using var iconStream = AssetLoader.Open(new Uri("avares://RadialLauncher/Assets/rate.png"));
        var icon = new WindowIcon(iconStream);

        Tray = new TrayIcon
        {
            Icon = icon,
            ToolTipText = "Radial Launcher",
            Menu =
            [
                new NativeMenuItem(){ Header = "Ustawienia", Command = ReactiveCommand.Create(OpenSettings)},
                new NativeMenuItem(){ Header = "Otwórz", Command = ReactiveCommand.Create(ShowOverlay)},
                new NativeMenuItem(){ Header = "Zamknij", Command = ReactiveCommand.Create(() => Environment.Exit(0))},
            ]
        };

        Tray.Clicked += (_, __) => ShowOverlay();
        Tray.IsVisible = true;
    }

    private static void ShowOverlay()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (desktop.MainWindow is ShellWindow mainWindow)
            {
                var overlay = new RadialOverlay();
                overlay.Toggle(mainWindow);
            }
        }
    }
    private static void OpenSettings()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsWindow = new SettingsWindow();
            settingsWindow.Show();
        }
    }
}
