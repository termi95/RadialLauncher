using Avalonia;
using Avalonia.ReactiveUI;
using RadialLauncher.Services;
using System;

namespace RadialLauncher;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        SettingsService.LoadConfig();
        var (ok, errors) = SettingsService.ValidatedConfig();
        if (!ok)
        {
            foreach ((string field, string error) in errors)
            {
                LoggerService.Fatal(new Exception($"{field}:{error}"));                
            }
            LoggerService.ShutDown();
        }
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .UseReactiveUI()
            .WithInterFont()
            .LogToTrace();
}
