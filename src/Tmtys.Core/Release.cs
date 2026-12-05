using System.Text.Json;

namespace Tmtys.Core;

/// <summary>The newest public release (from the GitHub Releases answer): version, exe download, SHA-256, notes.</summary>
public sealed record Release(string Version, string ExeUrl, string? Sha256, long? Size, string Notes, string PageUrl)
{
    public const string ExeName = "TakeMeToYourSpeaker.exe";

    /// <summary>
    /// Reads the GitHub "releases/latest" JSON. The SHA-256 comes from the asset's "digest" ("sha256:...")
    /// or, for older releases, from a line "SHA-256: ..." in the notes. Throws InvalidDataException on a damaged answer.
    /// </summary>
    public static Release FromGitHubJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.GetProperty("tag_name").GetString() ?? throw new InvalidDataException("No version.");
            var notes = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
            var page = root.TryGetProperty("html_url", out var h) ? h.GetString() ?? "" : "";
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                if (!string.Equals(asset.GetProperty("name").GetString(), ExeName, StringComparison.OrdinalIgnoreCase)) continue;
                var url = asset.GetProperty("browser_download_url").GetString() ?? throw new InvalidDataException("No download link.");
                string? sha = null;
                if (asset.TryGetProperty("digest", out var d) && d.GetString() is { } digest && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    sha = digest[7..].ToLowerInvariant();
                sha ??= ShaFromNotes(notes);
                long? size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out var n) ? n : null;
                if (!url.StartsWith("https://github.com/", StringComparison.Ordinal)) throw new InvalidDataException("Unknown download host.");
                return new Release(tag.TrimStart('v', 'V'), url, sha, size, notes, page);
            }
            throw new InvalidDataException("The release has no " + ExeName + ".");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException("Damaged release answer.", ex);
        }
    }

    private static string? ShaFromNotes(string notes)
    {
        foreach (var line in notes.Split('\n'))
        {
            var i = line.IndexOf("SHA-256:", StringComparison.OrdinalIgnoreCase);
            if (i < 0) continue;
            var hex = new string(line[(i + 8)..].Where(Uri.IsHexDigit).ToArray());
            if (hex.Length == 64) return hex.ToLowerInvariant();
        }
        return null;
    }

    /// <summary>True when "a" is a newer version than "b" (1.2.10 > 1.2.9; "1.0.0-rc.1" is older than "1.0.0").</summary>
    public static bool IsNewer(string a, string b)
    {
        static (int[] Parts, string Pre) Split(string v)
        {
            v = v.Trim().TrimStart('v', 'V');
            var plus = v.IndexOf('+');
            if (plus >= 0) v = v[..plus];
            var dash = v.IndexOf('-');
            var pre = dash >= 0 ? v[(dash + 1)..] : "";
            var core = dash >= 0 ? v[..dash] : v;
            var parts = core.Split('.').Select(p => int.TryParse(p, out var n) ? n : 0).Concat(new[] { 0, 0, 0 }).Take(3).ToArray();
            return (parts, pre);
        }
        var (pa, xa) = Split(a);
        var (pb, xb) = Split(b);
        for (var i = 0; i < 3; i++)
            if (pa[i] != pb[i]) return pa[i] > pb[i];
        if (xa == xb) return false;
        if (xa == "") return true;  // release beats a test version
        if (xb == "") return false;
        return string.CompareOrdinal(xa, xb) > 0;
    }

    /// <summary>
    /// The notes in short: the first lines that start with "-" or "*", at most 6. The GitHub marks for bold and code
    /// ("**", "`") are removed: the pop-up shows plain text.
    /// </summary>
    public static IReadOnlyList<string> Highlights(string notes) =>
        notes.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("- ") || l.StartsWith("* "))
            .Select(l => l[2..].Replace("**", "").Replace("`", "").Trim()).Where(l => l.Length > 0).Take(6).ToList();
}
