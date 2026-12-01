namespace Tmtys.Core.Audio;

/// <summary>Sound math: levels in dB, the level bar, and the built-in test tones (no downloads).</summary>
public static class Signal
{
    /// <summary>0..1 amplitude to dBFS (silence = -100).</summary>
    public static double ToDb(double amplitude) => amplitude <= 0.00001 ? -100 : 20 * Math.Log10(amplitude);

    /// <summary>How many of <paramref name="segments"/> bar segments to light for a peak (dB scale, -60 to 0 dB).</summary>
    public static int Segments(double peak, int segments)
    {
        var db = Math.Clamp(ToDb(peak), -60, 0);
        return (int)Math.Round((db + 60) / 60 * segments);
    }

    /// <summary>A soft beep: sine tone with a short fade in and out, interleaved float samples.</summary>
    /// <param name="channel">-1 = all channels, else only this channel (0 = left, 1 = right).</param>
    /// <summary>A short soft blip (mono) with a smooth start and end: the mute and unmute sound.</summary>
    public static float[] Blip(int sampleRate, double frequency, double seconds = 0.12, float amplitude = 0.12f)
    {
        var n = (int)(sampleRate * seconds);
        var data = new float[n];
        var fade = Math.Max(1, (int)(sampleRate * 0.015));
        for (var i = 0; i < n; i++)
        {
            var env = Math.Min(1.0, Math.Min(i, n - 1 - i) / (double)fade);
            data[i] = (float)(amplitude * env * Math.Sin(2 * Math.PI * frequency * i / sampleRate));
        }
        return data;
    }

    public static float[] Tone(int sampleRate, int channels, int channel, double seconds = 1.0, double frequency = 523.25, float amplitude = 0.3f)
    {
        var frames = (int)(sampleRate * seconds);
        var fade = Math.Max(1, (int)(sampleRate * 0.02));
        var data = new float[frames * channels];
        for (var i = 0; i < frames; i++)
        {
            var env = Math.Min(1.0, Math.Min(i, frames - 1 - i) / (double)fade);
            var v = (float)(amplitude * env * Math.Sin(2 * Math.PI * frequency * i / sampleRate));
            for (var c = 0; c < channels; c++)
                if (channel < 0 || c == channel) data[i * channels + c] = v;
        }
        return data;
    }
}

/// <summary>Numbers measured from one stretch of mic sound.</summary>
public sealed record LevelStats(double Peak, double Rms, double ClippedFraction)
{
    public static LevelStats From(ReadOnlySpan<float> samples)
    {
        if (samples.Length == 0) return new LevelStats(0, 0, 0);
        double peak = 0, sum = 0;
        var clipped = 0;
        foreach (var s in samples)
        {
            var a = Math.Abs(s);
            if (a > peak) peak = a;
            if (a >= 0.98) clipped++;
            sum += s * s;
        }
        return new LevelStats(peak, Math.Sqrt(sum / samples.Length), clipped / (double)samples.Length);
    }
}

public enum MicVerdict { TooQuiet, Good, TooLoud, TooNoisy }

/// <summary>The Mic Level Helper: 3 seconds of quiet, then 5 seconds of normal talking.</summary>
public static class MicLevel
{
    public static MicVerdict Judge(LevelStats quiet, LevelStats talking)
    {
        if (talking.ClippedFraction > 0.005 || talking.Peak >= 0.995) return MicVerdict.TooLoud;
        var speech = Signal.ToDb(talking.Rms);
        var noise = Signal.ToDb(quiet.Rms);
        if (speech < -42) return MicVerdict.TooQuiet;
        if (noise > -50 && speech - noise < 15) return MicVerdict.TooNoisy;
        return MicVerdict.Good;
    }

    public static string Text(MicVerdict v) => v switch
    {
        MicVerdict.TooQuiet => "Your mic is too quiet. Friends may not hear you well. Move the mic closer to your mouth, or turn up the mic volume.",
        MicVerdict.Good => "Your mic sounds good. Not too quiet, not too loud.",
        MicVerdict.TooLoud => "Your mic is too loud. Your voice will sound broken (it clips). Turn the mic volume down a bit, or move the mic away from your mouth.",
        MicVerdict.TooNoisy => "Your mic hears a lot of background noise (fans, music, a TV). Move the mic closer to your mouth and away from the noise.",
        _ => "",
    };

    /// <summary>A suggested mic volume change for the verdict, or null (no change).</summary>
    public static float? SuggestedVolume(MicVerdict v, float current) => v switch
    {
        MicVerdict.TooQuiet when current < 0.95f => Math.Min(1f, current + 0.2f),
        MicVerdict.TooLoud when current > 0.2f => Math.Max(0.1f, current - 0.2f),
        _ => null,
    };
}
