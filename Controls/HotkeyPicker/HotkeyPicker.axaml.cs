using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace RadialLauncher.Controls;
public partial class HotkeyPicker : UserControl
{
    private TextBlock _label => this.FindControl<TextBlock>("Label")!;

    private bool _recording;

    // publiczna właściwość do bindowania/odczytu
    public static readonly StyledProperty<IList<string>> KeysProperty =
        AvaloniaProperty.Register<HotkeyPicker, IList<string>>(nameof(Keys), []);
    public event EventHandler<IList<string>>? HotkeyChanged;

    public IList<string> Keys
    {
        get => GetValue(KeysProperty);
        set => SetValue(KeysProperty, value ?? []);
    }

    public HotkeyPicker()
    {
        InitializeComponent();

        // odśwież tekst, gdy Keys się zmieni z zewnątrz
        this.GetObservable(KeysProperty).Subscribe(_ => UpdateLabel());
        this.DoubleTapped += (_, __) => StartRecording();
    }
    private void UpdateLabel()
    {
        _label.Text = (Keys is { Count: > 0 })
            ? string.Join(" + ", Keys)
            : "(brak)";
    }
    private void StartRecording()
    {
        if (_recording) return;
        _recording = true;

        _label.Text = "Naciśnij kombinację…";

        // chcemy dostać KeyDown – musimy mieć fokus
        Focusable = true;
        Focus();

        // ❷ Rejestrujemy KeyDown na czas nagrywania (handledEventsToo: true)
        AddHandler(KeyDownEvent, OnKeyDownCapture, handledEventsToo: true);
    }

    private void StopRecording()
    {
        if (!_recording) return;
        _recording = false;

        RemoveHandler(KeyDownEvent, OnKeyDownCapture);
        var top = TopLevel.GetTopLevel(this);
        top?.Focus(); 

        UpdateLabel();
    }
    private void OnKeyDownCapture(object? sender, KeyEventArgs e)
    {
        if (IsModifierKey(e.Key))
        {
            e.Handled = true;
            return;
        }

        // Zbieramy modyfikatory (max 3–4) + 1 klawisz główny -> max 4 tokeny
        var list = new List<string>(4);
        var mods = e.KeyModifiers;

        if (mods.HasFlag(KeyModifiers.Control)) list.Add("Ctrl");
        if (mods.HasFlag(KeyModifiers.Alt))     list.Add("Alt");
        if (mods.HasFlag(KeyModifiers.Shift))   list.Add("Shift");
        if (mods.HasFlag(KeyModifiers.Meta))    list.Add("Win"); // Meta = Win

        var main = KeyToToken(e.Key);
        if (main is null)
        {
            e.Handled = true;
            StopRecording();
            return;
        }

        list.Add(main);

        if (list.Count > 4)
            list = [.. list.Take(4)];
        Keys = list;
        HotkeyChanged?.Invoke(this, Keys);
        
        e.Handled = true;
        StopRecording();
    }

    private static bool IsModifierKey(Key k) =>
        k is Key.LeftCtrl or Key.RightCtrl or
            Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or
            Key.LWin or Key.RWin;

    private static string? KeyToToken(Key k) => k switch
    {
        // litery
        >= Key.A and <= Key.Z          => k.ToString(),                  // "A".."Z"
        // cyfry 0..9 nad klawiaturą
        >= Key.D0 and <= Key.D9        => ((char)('0' + (k - Key.D0))).ToString(),
        // klawisze specjalne
        Key.Space                       => "Space",
        Key.Enter                       => "Enter",
        Key.Escape                      => "Escape",
        Key.Back                        => "Backspace",
        Key.Tab                         => "Tab",
        // funkcyjne
        >= Key.F1 and <= Key.F24       => k.ToString(),                  // "F1".."F24"
        // inne – możesz dodać według potrzeb, lub zwrócić null by odrzucić
        _                               => k.ToString()
    };
}
