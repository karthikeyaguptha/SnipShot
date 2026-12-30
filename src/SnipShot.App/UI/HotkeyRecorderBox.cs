using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SnipShot.Core.Hotkeys;

namespace SnipShot.UI;

/// <summary>Read-only text box: click it, then press the desired key combination.</summary>
public sealed class HotkeyRecorderBox : TextBox
{
    public HotkeyGesture? Gesture { get; private set; }

    public HotkeyRecorderBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        Cursor = Cursors.Hand;
        ToolTip = "Click here, then press the key combination you want";
    }

    public void SetGesture(string? text)
    {
        if (HotkeyGesture.TryParse(text, out var gesture))
        {
            Gesture = gesture;
            Text = gesture.ToString();
        }
        else
        {
            Gesture = null;
            Text = string.Empty;
        }
        ClearValue(ForegroundProperty);
    }

    public bool IsValid(out string? error)
    {
        if (Gesture is not { } g)
        {
            error = "Press a key combination.";
            return false;
        }
        return g.TryValidate(out error);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;

        // Let Tab move focus normally.
        if (key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None) return;

        e.Handled = true;

        if (key is Key.None or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin
            or Key.ImeProcessed or Key.DeadCharProcessed)
            return;

        var modifiers = HotkeyModifiers.None;
        ModifierKeys pressed = Keyboard.Modifiers;
        if ((pressed & ModifierKeys.Control) != 0) modifiers |= HotkeyModifiers.Control;
        if ((pressed & ModifierKeys.Alt) != 0) modifiers |= HotkeyModifiers.Alt;
        if ((pressed & ModifierKeys.Shift) != 0) modifiers |= HotkeyModifiers.Shift;
        if ((pressed & ModifierKeys.Windows) != 0) modifiers |= HotkeyModifiers.Win;

        int vk = KeyInterop.VirtualKeyFromKey(key);
        var gesture = new HotkeyGesture(modifiers, vk);

        Gesture = gesture;
        Text = gesture.ToString();

        if (gesture.TryValidate(out _)) ClearValue(ForegroundProperty);
        else Foreground = Brushes.Firebrick;
    }
}
