namespace Tmtys.Core.Audio;

public enum Band { Low, Middle, High }
public enum Heard { Well, Quiet, Nothing }
public enum Side { Left, Center, Right }

/// <summary>One result line of the Sound Check: the area, a plain sentence, and a tip (null when all is fine).</summary>
public sealed record SoundCheckLine(string Area, bool Ok, string Text, string? Tip = null);

/// <summary>
/// Sound Check (Headphone Test): three quiet tones (low 60 Hz, middle 1 kHz, high 10 kHz) and a balance test
/// (a sound at left, center or right, the user clicks where). Pure logic: sounds and the result text.
/// </summary>
public static class SoundCheck
{
    public static readonly IReadOnlyDictionary<Band, double> Hz = new Dictionary<Band, double> { [Band.Low] = 60, [Band.Middle] = 1000, [Band.High] = 10000 };

    /// <summary>
    /// A steady tone with soft 50 ms fades, panned with equal power (-1 = left, 0 = center, 1 = right).
    /// Interleaved for the speaker's channel count (channels 3+ stay silent).
    /// </summary>
    public static float[] Tone(int sampleRate, int channels, double frequency, double seconds, float amplitude, double pan = 0)
    {
        var frames = (int)(sampleRate * seconds);
        var fade = Math.Max(1, (int)(sampleRate * 0.05));
        var angle = (Math.Clamp(pan, -1, 1) + 1) * Math.PI / 4;
        var (left, right) = channels >= 2 ? ((float)Math.Cos(angle), (float)Math.Sin(angle)) : (1f, 1f);
        var data = new float[frames * channels];
        for (var i = 0; i < frames; i++)
        {
            var env = Math.Min(1.0, Math.Min(i, frames - 1 - i) / (double)fade);
            var v = (float)(amplitude * env * Math.Sin(2 * Math.PI * frequency * i / sampleRate));
            data[i * channels] = v * left;
            if (channels >= 2) data[i * channels + 1] = v * right;
        }
        return data;
    }

    public static double Pan(Side side) => side switch { Side.Left => -1, Side.Right => 1, _ => 0 };

    public const int BalanceCount = 5;

    /// <summary>
    /// Five balance rounds in a new random order each time: every side comes at least once, and the same side
    /// never comes twice in a row. So the user cannot guess the next one.
    /// </summary>
    public static Side[] BalanceRounds(Random random)
    {
        var sides = new[] { Side.Left, Side.Center, Side.Right };
        while (true)
        {
            var rounds = new Side[BalanceCount];
            for (var i = 0; i < rounds.Length; i++)
            {
                var options = i == 0 ? sides : sides.Where(s => s != rounds[i - 1]).ToArray();
                rounds[i] = options[random.Next(options.Length)];
            }
            if (rounds.Distinct().Count() == sides.Length) return rounds;
        }
    }

    /// <summary>The result lines. Missing answers (not tested yet) give no line.</summary>
    public static IReadOnlyList<SoundCheckLine> Judge(IReadOnlyDictionary<Band, Heard> tones, IReadOnlyList<(Side Played, Side Answer)> balance)
    {
        var lines = new List<SoundCheckLine>();
        if (tones.TryGetValue(Band.Middle, out var mid) && mid == Heard.Nothing)
            lines.Add(new("Sound", false, "You did not hear the middle tone.", "Check that the right device plays and the volume is up (Fix My Problem > I Hear Nothing)."));
        if (tones.TryGetValue(Band.Low, out var low))
            lines.Add(low switch
            {
                Heard.Well => new("Bass", true, "Good bass."),
                Heard.Quiet => new("Bass", false, "The bass is weak.", "With headphones, push them closer to your ears: a good seal gives bass. Small speakers cannot play much bass."),
                _ => new("Bass", false, "No bass.", "Laptop and small speakers cannot play this low. With headphones, push them closer to your ears, or try another pair."),
            });
        if (tones.TryGetValue(Band.High, out var high))
            lines.Add(high switch
            {
                Heard.Well => new("Highs", true, "Clear highs."),
                Heard.Quiet => new("Highs", false, "The highs are soft.", "That is normal for many adults. If voices sound dull too, check that nothing covers the speaker."),
                _ => new("Highs", false, "You did not hear the high tone.", "Many adults hear this tone less well. That is normal. If music sounds dull, try another device."),
            });
        if (balance.Count > 0)
        {
            var right = balance.Count(b => b.Played == b.Answer);
            var swapped = balance.Any(b => b.Played == Side.Left && b.Answer == Side.Right) && balance.Any(b => b.Played == Side.Right && b.Answer == Side.Left);
            lines.Add(right == balance.Count ? new("Balance", true, "Left, center and right are in the right place.")
                : swapped ? new("Balance", false, "Left and right are swapped.", "Check the L and R marks on your headphones. Speakers: swap the two cables or the two speakers.")
                : new("Balance", false, $"You found {right} of {balance.Count} places.", "Try again a bit louder. If one side is weak, check the Windows balance (Sound settings > your device > Left and Right)."));
        }
        return lines;
    }
}
