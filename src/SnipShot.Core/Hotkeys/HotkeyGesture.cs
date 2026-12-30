using System.Globalization;
using System.Text;

namespace SnipShot.Core.Hotkeys;

/// <summary>Values match Win32 MOD_* flags so they can be passed to RegisterHotKey unchanged.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>A global hotkey: modifiers + a Windows virtual-key code. Parses/prints text like "Ctrl+Shift+X".</summary>
public readonly record struct HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKey)
{
    private const int VkPause = 0x13;
    private const int VkPrintScreen = 0x2C;

    private static readonly (string Name, int Vk)[] NamedKeys =
    {
        ("PrintScreen", 0x2C), ("Pause", 0x13), ("Insert", 0x2D), ("Delete", 0x2E),
        ("Home", 0x24), ("End", 0x23), ("PageUp", 0x21), ("PageDown", 0x22),
        ("Space", 0x20), ("Left", 0x25), ("Up", 0x26), ("Right", 0x27), ("Down", 0x28),
    };

    private static readonly (string Alias, int Vk)[] KeyAliases =
    {
        ("PrtSc", 0x2C), ("PrtScn", 0x2C), ("PrintScr", 0x2C), ("Snapshot", 0x2C),
        ("Ins", 0x2D), ("Del", 0x2E), ("PgUp", 0x21), ("PgDn", 0x22),
    };

    public static string? KeyName(int vk)
    {
        if (vk is >= 0x41 and <= 0x5A) return ((char)vk).ToString();   // A-Z
        if (vk is >= 0x30 and <= 0x39) return ((char)vk).ToString();   // 0-9
        if (vk is >= 0x70 and <= 0x87) return "F" + (vk - 0x6F).ToString(CultureInfo.InvariantCulture); // F1-F24
        foreach (var (name, code) in NamedKeys)
            if (code == vk) return name;
        return null;
    }

    private static bool TryParseKey(string text, out int vk)
    {
        vk = 0;
        if (text.Length == 1)
        {
            char c = char.ToUpperInvariant(text[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') { vk = c; return true; }
            return false;
        }

        if ((text[0] == 'F' || text[0] == 'f') &&
            int.TryParse(text.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n is >= 1 and <= 24)
        {
            vk = 0x6F + n;
            return true;
        }

        foreach (var (name, code) in NamedKeys)
            if (string.Equals(name, text, StringComparison.OrdinalIgnoreCase)) { vk = code; return true; }
        foreach (var (alias, code) in KeyAliases)
            if (string.Equals(alias, text, StringComparison.OrdinalIgnoreCase)) { vk = code; return true; }
        return false;
    }

    public static bool TryParse(string? text, out HotkeyGesture gesture)
    {
        gesture = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var mods = HotkeyModifiers.None;
        int vk = 0;
        bool haveKey = false;

        foreach (var token in text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (token.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= HotkeyModifiers.Control; continue;
                case "alt": mods |= HotkeyModifiers.Alt; continue;
                case "shift": mods |= HotkeyModifiers.Shift; continue;
                case "win": case "windows": mods |= HotkeyModifiers.Win; continue;
            }

            if (haveKey) return false;            // two non-modifier keys
            if (!TryParseKey(token, out vk)) return false;
            haveKey = true;
        }

        if (!haveKey) return false;
        gesture = new HotkeyGesture(mods, vk);
        return true;
    }

    /// <summary>Rules: the key must be known; letters/digits/etc. need Ctrl, Alt or Win (Shift alone would break typing).</summary>
    public bool TryValidate(out string? error)
    {
        if (KeyName(VirtualKey) is null)
        {
            error = "That key can't be used for a hotkey.";
            return false;
        }

        bool functionKey = VirtualKey is >= 0x70 and <= 0x87;
        bool standalone = functionKey || VirtualKey == VkPrintScreen || VirtualKey == VkPause;
        bool hasPrimaryModifier = (Modifiers & (HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Win)) != 0;

        if (!standalone && !hasPrimaryModifier)
        {
            error = "Add Ctrl, Alt or Win so the hotkey doesn't interfere with normal typing.";
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>Canonical text, e.g. "Ctrl+Alt+Shift+Win+X".</summary>
    public override string ToString()
    {
        var sb = new StringBuilder();
        if ((Modifiers & HotkeyModifiers.Control) != 0) sb.Append("Ctrl+");
        if ((Modifiers & HotkeyModifiers.Alt) != 0) sb.Append("Alt+");
        if ((Modifiers & HotkeyModifiers.Shift) != 0) sb.Append("Shift+");
        if ((Modifiers & HotkeyModifiers.Win) != 0) sb.Append("Win+");
        sb.Append(KeyName(VirtualKey) ?? $"0x{VirtualKey:X2}");
        return sb.ToString();
    }
}
