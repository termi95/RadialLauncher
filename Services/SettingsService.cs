using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using RadialLauncher.Models;

namespace RadialLauncher.Services;

public static class SettingsService
{
    public static AppSettings? config = null;
    private static readonly string[] sourceArray = ["Ctrl", "Alt", "Shift", "Win", "Meta", "Cmd", "Command", "Super"];
    private static readonly string SettingsFilePath = Path.Combine(AppContext.BaseDirectory, "Settings.json");


    public static void LoadConfig()
    {
        if (!File.Exists(SettingsFilePath))
        {
            LoggerService.Fatal(new Exception("Settings.json was not found in application Folder"));
            LoggerService.ShutDown();
        }

        var json = File.ReadAllText(SettingsFilePath);
        var loadedConfig = JsonSerializer.Deserialize<AppSettings>(json);
        if (loadedConfig == null)
        {
            LoggerService.Fatal(new Exception("Couldn't parse Settings.json"));
            LoggerService.ShutDown();
        }
        config = loadedConfig;
    }

    public static (bool, List<(string Field, string Message)>) ValidatedConfig(bool earlyExit = false)
    {
        var errors = new List<(string Field, string Message)>();

        if (config!.OpenRadial.Count == 0)
        {
            errors.Add(("OpenRadial", "Hotkey is missing or empty."));
            if (earlyExit) return (false, errors);
        }

        if (config.CloseApp is null || config.CloseApp.Count == 0)
        {
            errors.Add(("CloseApp", "Hotkey is missing or empty."));
            if (earlyExit) return (false, errors);
        }
        static bool HasMainKey(List<string> keys) =>
               keys.Any(k => !sourceArray.Contains(k, StringComparer.OrdinalIgnoreCase));

        if (config.OpenRadial != null && !HasMainKey(config.OpenRadial))
        {
            errors.Add(("OpenRadial", "Must contain a non-modifier key."));
            if (earlyExit) return (false, errors);
        }
        if (config.CloseApp != null && !HasMainKey(config.CloseApp))
        {
            errors.Add(("CloseApp", "Must contain a non-modifier key."));
            if (earlyExit) return (false, errors);
        }

        return (errors.Count == 0, errors);
    }
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true
    };
    public static void Save()
    {
        var json = JsonSerializer.Serialize(config, Options);
        File.WriteAllText(SettingsFilePath, json);
    }
}
