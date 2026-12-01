using System.Windows.Input;

namespace FPSMonitor;

/// <summary>A global hotkey: at least one of Ctrl/Alt/Shift/Win plus one other key. Text form: "Ctrl+Shift+O".</summary>
public readonly record struct Shortcut(ModifierKeys Mods, Key Key)
{
    public static readonly Shortcut Default = new(ModifierKeys.Control | ModifierKeys.Shift, Key.O);

    static readonly (ModifierKeys Mod, string Name)[] ModNames =
        [(ModifierKeys.Control, "Ctrl"), (ModifierKeys.Alt, "Alt"), (ModifierKeys.Shift, "Shift"), (ModifierKeys.Windows, "Win")];

    static readonly Key[] ModifierKeysOnly =
        [Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt, Key.LeftShift, Key.RightShift, Key.LWin, Key.RWin, Key.System, Key.None];

    /// <summary>False for a bare key or a modifier on its own: those cannot be a global hotkey.</summary>
    public bool IsValid => (Mods & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift | ModifierKeys.Windows)) != 0
                           && !ModifierKeysOnly.Contains(Key) && Enum.IsDefined(Key);

    // ModifierKeys uses the same bits as RegisterHotKey's MOD_ALT/CONTROL/SHIFT/WIN.
    public uint Win32Mods => (uint)Mods & 0xF;
    public uint Vk => (uint)KeyInterop.VirtualKeyFromKey(Key);

    public override string ToString()
    {
        var mods = Mods; // lambdas in a struct cannot capture this
        return string.Join("+", ModNames.Where(m => mods.HasFlag(m.Mod)).Select(m => m.Name).Append(KeyName(Key)));
    }

    static string KeyName(Key k) => k is >= Key.D0 and <= Key.D9 ? ((char)('0' + (k - Key.D0))).ToString() : k.ToString();

    /// <summary>Reads the text form (case-insensitive); null if it is not a valid hotkey.</summary>
    public static Shortcut? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return null;
        var mods = ModifierKeys.None;
        foreach (var p in parts[..^1])
        {
            var m = ModNames.FirstOrDefault(n => n.Name.Equals(p, StringComparison.OrdinalIgnoreCase));
            if (m.Name == null) return null;
            mods |= m.Mod;
        }
        var last = parts[^1];
        if (last.Length == 1 && char.IsAsciiDigit(last[0])) last = "D" + last;
        if (int.TryParse(last, out _) || !Enum.TryParse<Key>(last, true, out var key)) return null; // "79" is not a key name
        var s = new Shortcut(mods, key);
        return s.IsValid ? s : null;
    }
}
