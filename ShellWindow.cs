using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using RadialLauncher.Services;
using RadialLauncher.Views.RadialOverlay;
using SharpHook;
using SharpHook.Data;
using System;
using System.Linq;

namespace RadialLauncher;

public class ShellWindow : Window
{
    private readonly RadialOverlay _overlay = new();

    public ShellWindow()
    {
        Width = 0;
        Height = 0;
        Opacity = 0;
        ShowInTaskbar = false;
        SystemDecorations = SystemDecorations.None;
        CanResize = false;
        Topmost = true;
        ExtendClientAreaToDecorationsHint = true;

        Opened += OnOpened;
    }

    private static readonly Func<KeyboardHookEventArgs, bool> IsPressedSpaceBar = ev => ev.Data.KeyCode == KeyCode.VcSpace;
    private static readonly Func<KeyboardHookEventArgs, bool> IsPressedCtrl = ev => ev.RawEvent.Mask.HasFlag(EventMask.LeftCtrl) || ev.RawEvent.Mask.HasFlag(EventMask.RightCtrl) || ev.RawEvent.Mask.HasFlag(EventMask.Ctrl);
    private static readonly Func<KeyboardHookEventArgs, bool> IsPressedAlt = ev =>  ev.RawEvent.Mask.HasFlag(EventMask.LeftAlt) || ev.RawEvent.Mask.HasFlag(EventMask.RightAlt) || ev.RawEvent.Mask.HasFlag(EventMask.Alt);

    private void OnOpened(object? sender, EventArgs e)
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (desktop != null && desktop.Args != null && desktop.Args.Contains("--toggle"))
            {
                _overlay.Closed += (_, __) => Close();
                _overlay.Toggle(this);
                return;
            }
        }

        HotkeyService.Start(
            onOpenRadial: () => _overlay.Toggle(this),
            onExitApp: () => Environment.Exit(0)
        );
    }
}
