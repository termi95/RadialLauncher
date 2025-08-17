using SharpHook.Data;

namespace RadialLauncher.Models;

public record Hotkey(KeyCode Key, bool Ctrl=false, bool Alt=false, bool Shift=false, bool Win=false)
{
    public override string ToString()
    {
        var parts = new System.Collections.Generic.List<string>();
        if (Ctrl) parts.Add("Ctrl");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Shift");
        if (Win) parts.Add("Win");
        parts.Add(Key.ToString().Replace("Vc", "")); // ładniejsza nazwa
        return string.Join("+", parts);
    }
}
