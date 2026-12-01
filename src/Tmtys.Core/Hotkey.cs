namespace Tmtys.Core;

/// <summary>
/// A keyboard shortcut for the whole PC, for example "Ctrl+Alt+M" (Windows RegisterHotKey values).
/// A plain letter or number needs at least one of Ctrl, Alt or Win, so normal typing never mutes the mic.
/// </summary>
public sealed record Hotkey(uint Modifiers, uint Key, string Text)
{
    public const uint Alt = 0x1, Ctrl = 0x2, Shift = 0x4, Win = 0x8;
    public const string Default = "Ctrl+Alt+M";

    /// <summary>Keys that are free to use alone (nobody types them).</summary>
    private static readonly Dictionary<string, uint> Special = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Pause"] = 0x13, ["ScrollLock"] = 0x91, ["Insert"] = 0x2D, ["Home"] = 0x24, ["End"] = 0x23,
        ["PageUp"] = 0x21, ["PageDown"] = 0x22,
    };

    /// <summary>Reads "Ctrl+Alt+M". Null when the text is not a usable shortcut.</summary>
    public static Hotkey? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        uint mods = 0;
        uint? key = null;
        string? keyName = null;
        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= Ctrl; continue;
                case "alt": mods |= Alt; continue;
                case "shift": mods |= Shift; continue;
                case "win": mods |= Win; continue;
            }
            if (key != null) return null; // two normal keys
            if (raw.Length == 1 && char.IsAsciiLetterOrDigit(raw[0])) { key = char.ToUpperInvariant(raw[0]); keyName = raw.ToUpperInvariant(); }
            else if (raw.Length is 2 or 3 && (raw[0] is 'F' or 'f') && int.TryParse(raw[1..], out var f) && f is >= 1 and <= 24) { key = (uint)(0x70 + f - 1); keyName = "F" + f; }
            else if (Special.TryGetValue(raw, out var vk)) { key = vk; keyName = Special.Keys.First(k => k.Equals(raw, StringComparison.OrdinalIgnoreCase)); }
            else return null;
        }
        if (key == null) return null;
        var alone = keyName!.StartsWith('F') && keyName.Length > 1 || Special.ContainsKey(keyName);
        if (!alone && (mods & (Ctrl | Alt | Win)) == 0) return null; // "M" or "Shift+M" would fire while typing
        var parts = new List<string>();
        if ((mods & Ctrl) != 0) parts.Add("Ctrl");
        if ((mods & Alt) != 0) parts.Add("Alt");
        if ((mods & Shift) != 0) parts.Add("Shift");
        if ((mods & Win) != 0) parts.Add("Win");
        parts.Add(keyName);
        return new Hotkey(mods, key.Value, string.Join("+", parts));
    }
}
