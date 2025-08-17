using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using RadialLauncher.Models;
using SharpHook;          // TaskPoolGlobalHook
using SharpHook.Data;     // KeyboardHookEventArgs
using SharpHook.Native;   // KeyCode, EventMask

namespace RadialLauncher.Services;

public static class HotkeyService
{
    private static TaskPoolGlobalHook? _hook;

    private static Func<KeyboardHookEventArgs, bool>? _openMatcher;
    private static Func<KeyboardHookEventArgs, bool>? _exitMatcher;

    private static Action? _onOpenRadial;
    private static Action? _onExitApp;

    /// <summary>Start global hook; przekaż akcje, które mają się wykonać po trafieniu skrótu.</summary>
    public static void Start(Action onOpenRadial, Action onExitApp)
    {
        _onOpenRadial = onOpenRadial;
        _onExitApp    = onExitApp;

        if (SettingsService.config is not null)
            UpdateFromConfig(SettingsService.config);

        if (_hook != null)
            return;

        _hook = new TaskPoolGlobalHook();
        _hook.KeyPressed += OnKeyPressed;
        _ = _hook.RunAsync(); // 7.0.0 – bez argumentów
    }

    /// <summary>Zatrzymaj nasłuchiwanie.</summary>
    public static void Stop()
    {
        if (_hook == null) return;

        try
        {
            _hook.KeyPressed -= OnKeyPressed;
            _hook.Dispose();
        }
        catch { /* ignore */ }
        finally { _hook = null; }
    }

    /// <summary>Zaktualizuj skróty po zmianie configu.</summary>
    public static void UpdateFromConfig(AppSettings cfg)
    {
        _openMatcher = BuildMatcher(cfg.OpenRadial);
        _exitMatcher = BuildMatcher(cfg.CloseApp);
    }

    private static void OnKeyPressed(object? sender, KeyboardHookEventArgs e)
    {
        if (_openMatcher?.Invoke(e) == true)
        {
            if (_onOpenRadial is not null)
                Dispatcher.UIThread.Post(_onOpenRadial);
            return;
        }

        if (_exitMatcher?.Invoke(e) == true)
        {
            if (_onExitApp is not null)
                Dispatcher.UIThread.Post(_onExitApp);
        }
    }

    // ------- MATCHER Z LISTY TOKENÓW (np. ["Ctrl","Space"]) -------
    private static Func<KeyboardHookEventArgs, bool>? BuildMatcher(IEnumerable<string>? tokens)
    {
        var parsed = ParseTokens(tokens);
        if (parsed is null) return null;

        var (key, reqCtrl, reqAlt, reqShift, reqWin) = parsed.Value;

        return (KeyboardHookEventArgs e) =>
        {
            // klawisz główny
            if (e.Data.KeyCode != key)
                return false;

            // modyfikatory w 7.0.0 – EventMask (jak w Twoim ShellWindow)
            var m = e.RawEvent.Mask;

            bool hasCtrl  = m.HasFlag(EventMask.Ctrl)  || m.HasFlag(EventMask.LeftCtrl)  || m.HasFlag(EventMask.RightCtrl);
            bool hasAlt   = m.HasFlag(EventMask.Alt)   || m.HasFlag(EventMask.LeftAlt)   || m.HasFlag(EventMask.RightAlt);
            bool hasShift = m.HasFlag(EventMask.Shift) || m.HasFlag(EventMask.LeftShift) || m.HasFlag(EventMask.RightShift);
            bool hasWin   = m.HasFlag(EventMask.Meta)  || m.HasFlag(EventMask.LeftMeta)  || m.HasFlag(EventMask.RightMeta);

            return hasCtrl == reqCtrl && hasAlt == reqAlt && hasShift == reqShift && hasWin == reqWin;
        };
    }

    private static (KeyCode key, bool ctrl, bool alt, bool shift, bool win)? ParseTokens(IEnumerable<string>? tokens)
    {
        if (tokens is null) return null;

        var list = tokens
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .ToList();

        if (list.Count == 0) return null;

        bool ctrl  = list.Any(IsCtrl);
        bool alt   = list.Any(IsAlt);
        bool shift = list.Any(IsShift);
        bool win   = list.Any(IsWin);

        var keyToken = list.LastOrDefault(t => !(IsCtrl(t) || IsAlt(t) || IsShift(t) || IsWin(t)));
        if (keyToken is null) return null;

        if (!TryMapKeyToken(keyToken, out var keyCode))
            return null;

        return (keyCode, ctrl, alt, shift, win);
    }

    // ------- MAPOWANIE STRING -> KeyCode (v7.0.0) -------
    private static bool TryMapKeyToken(string token, out KeyCode key)
    {
        key = 0;
        var t = token.Trim();

        // specjalne
        if (t.Equals("Space",     StringComparison.OrdinalIgnoreCase)) { key = KeyCode.VcSpace;     return true; }
        if (t.Equals("Enter",     StringComparison.OrdinalIgnoreCase)) { key = KeyCode.VcEnter;     return true; }
        if (t.Equals("Escape",    StringComparison.OrdinalIgnoreCase) ||
            t.Equals("Esc",       StringComparison.OrdinalIgnoreCase)) { key = KeyCode.VcEscape;    return true; }
        if (t.Equals("Tab",       StringComparison.OrdinalIgnoreCase)) { key = KeyCode.VcTab;       return true; }
        if (t.Equals("Backspace", StringComparison.OrdinalIgnoreCase) ||
            t.Equals("Back",      StringComparison.OrdinalIgnoreCase)) { key = KeyCode.VcBackspace; return true; }

        // litery A..Z
        if (t.Length == 1 && t[0] is >= 'A' and <= 'Z')
        {
            key = (KeyCode)((int)KeyCode.VcA + (t[0] - 'A')); // <- rzutowanie dla enum
            return true;
        }
        if (t.Length == 1 && t[0] is >= 'a' and <= 'z')
        {
            key = (KeyCode)((int)KeyCode.VcA + (t[0] - 'a'));
            return true;
        }

        // cyfry 0..9
        if (t.Length == 1 && t[0] is >= '0' and <= '9')
        {
            key = (KeyCode)((int)KeyCode.Vc0 + (t[0] - '0'));
            return true;
        }

        // F1..F24
        if (t.StartsWith("F", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(t[1..], out int fNum) && fNum is >= 1 and <= 24)
        {
            key = (KeyCode)((int)KeyCode.VcF1 + (fNum - 1));
            return true;
        }

        // próba bezpośredniej nazwy enuma (z lub bez "Vc")
        var candidate = t.StartsWith("Vc", StringComparison.OrdinalIgnoreCase) ? t : "Vc" + t;
        if (Enum.TryParse<KeyCode>(candidate, true, out var parsed))
        {
            key = parsed;
            return true;
        }

        return false;
    }

    private static bool IsCtrl(string t)  =>
        t.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("Control", StringComparison.OrdinalIgnoreCase);

    private static bool IsAlt(string t)   =>
        t.Equals("Alt", StringComparison.OrdinalIgnoreCase);

    private static bool IsShift(string t) =>
        t.Equals("Shift", StringComparison.OrdinalIgnoreCase);

    private static bool IsWin(string t)   =>
        t.Equals("Win", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("Meta", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("Cmd", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("Command", StringComparison.OrdinalIgnoreCase) ||
        t.Equals("Super", StringComparison.OrdinalIgnoreCase);
}
