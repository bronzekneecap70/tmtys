namespace Tmtys.Core.Audio;

/// <summary>The six places of the headphone test.</summary>
public enum Direction { Left, Right, Front, Back, Up, Down }

/// <summary>
/// Test sounds for the headphone test on normal stereo ("fake 3D"). Left and right are exact. Front, back, up and
/// down use the small sound color changes that the outer ear makes (no head-tracking, no personal ear data),
/// so many people hear them, but not all. A chime with soft overtones carries these cues and stays gentle.
/// </summary>
public static class Directions
{
    public static readonly IReadOnlyDictionary<Direction, string> Names = new Dictionary<Direction, string>
    {
        [Direction.Left] = "left",
        [Direction.Right] = "right",
        [Direction.Front] = "in front of you",
        [Direction.Back] = "behind you",
        [Direction.Up] = "above you",
        [Direction.Down] = "below you",
    };

    /// <summary>True for the places that plain stereo can only fake (see the class note).</summary>
    public static bool IsEstimate(Direction d) => d is not (Direction.Left or Direction.Right);

    /// <summary>
    /// A soft three-note chime (C, E, G), values -1..1, no direction. Each note is a bell-like tone with quiet
    /// overtones up to about 8 kHz: the overtones carry the front/back/up/down cues, but the sound stays gentle
    /// (no noise, no hard edges). Windows spatial sound places this sound itself.
    /// </summary>
    public static double[] Chime(int sampleRate)
    {
        double[] notes = { 523.25, 659.25, 783.99 };
        const double note = 0.30, gap = 0.06;
        // Overtone number and its level: the high ones are quiet and fade fast, like a soft mallet on a bell.
        (int k, double level)[] partials = { (1, 1.0), (2, 0.45), (3, 0.25), (4, 0.15), (6, 0.08), (8, 0.05), (12, 0.03), (16, 0.02) };
        var frames = (int)(sampleRate * (notes.Length * note + (notes.Length - 1) * gap));
        var mono = new double[frames];
        var on = (int)(sampleRate * note);
        var period = (int)(sampleRate * (note + gap));
        var attack = sampleRate * 0.006;
        var release = sampleRate * 0.03;
        for (var n = 0; n < notes.Length; n++)
        {
            for (var t = 0; t < on; t++)
            {
                var i = n * period + t;
                if (i >= frames) break;
                var sec = t / (double)sampleRate;
                var env = Math.Min(1.0, t / attack) * Math.Min(1.0, (on - 1 - t) / release);
                var v = 0.0;
                foreach (var (k, level) in partials)
                {
                    var f = notes[n] * k;
                    if (f > sampleRate * 0.45) continue;
                    v += level * Math.Exp(-sec * (4 + 2.5 * k)) * Math.Sin(2 * Math.PI * f * sec);
                }
                mono[i] = v * env;
            }
        }
        var peak = mono.Max(Math.Abs);
        for (var i = 0; i < frames; i++) mono[i] /= peak;
        return mono;
    }

    /// <summary>The soft chime from one place, on normal stereo. Interleaved float samples; only channels 0 and 1 are used.</summary>
    public static float[] Make(Direction direction, int sampleRate, int channels, float amplitude = 0.2f)
    {
        var mono = Chime(sampleRate);
        var frames = mono.Length;

        double[] left, right;
        switch (direction)
        {
            case Direction.Left:
            case Direction.Right:
            {
                // Near ear: full sound. Far ear: later (0.65 ms), softer, and without the highs (the head is in the way).
                var near = mono;
                var far = Delay(Biquad.LowPass(sampleRate, 1800, 0.707).Run(mono), (int)(sampleRate * 0.00065));
                for (var i = 0; i < far.Length; i++) far[i] *= 0.35;
                (left, right) = direction == Direction.Left ? (near, far) : (far, near);
                break;
            }
            case Direction.Front:
                left = Biquad.Peak(sampleRate, 3500, 1.0, 6).Run(mono);
                right = left;
                break;
            case Direction.Back:
                left = Biquad.HighShelf(sampleRate, 2000, -10).Run(Biquad.Peak(sampleRate, 1000, 1.0, 3).Run(mono));
                right = left;
                break;
            case Direction.Up:
                left = Biquad.Peak(sampleRate, 8000, 1.5, 9).Run(Biquad.HighShelf(sampleRate, 6000, 3).Run(mono));
                right = left;
                break;
            default: // Down
                left = Biquad.LowPass(sampleRate, 5000, 0.707).Run(Biquad.Peak(sampleRate, 7000, 2.0, -15).Run(mono));
                right = left;
                break;
        }

        var peak = 1e-9;
        for (var i = 0; i < frames; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        var gain = amplitude / peak;
        var data = new float[frames * channels];
        for (var i = 0; i < frames; i++)
        {
            data[i * channels] = (float)(left[i] * gain);
            if (channels > 1) data[i * channels + 1] = (float)(right[i] * gain);
        }
        return data;
    }

    private static double[] Delay(double[] x, int samples)
    {
        var y = new double[x.Length];
        Array.Copy(x, 0, y, samples, x.Length - samples);
        return y;
    }

    /// <summary>A second-order filter (formulas from the "Audio EQ Cookbook" by R. Bristow-Johnson).</summary>
    private sealed class Biquad(double b0, double b1, double b2, double a0, double a1, double a2)
    {
        public double[] Run(double[] x)
        {
            var y = new double[x.Length];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (var i = 0; i < x.Length; i++)
            {
                var v = (b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1; x1 = x[i]; y2 = y1; y1 = v;
                y[i] = v;
            }
            return y;
        }

        public static Biquad LowPass(int rate, double f, double q)
        {
            var w = 2 * Math.PI * f / rate;
            var alpha = Math.Sin(w) / (2 * q);
            var c = Math.Cos(w);
            return new Biquad((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + alpha, -2 * c, 1 - alpha);
        }

        public static Biquad Peak(int rate, double f, double q, double db)
        {
            var a = Math.Pow(10, db / 40);
            var w = 2 * Math.PI * f / rate;
            var alpha = Math.Sin(w) / (2 * q);
            var c = Math.Cos(w);
            return new Biquad(1 + alpha * a, -2 * c, 1 - alpha * a, 1 + alpha / a, -2 * c, 1 - alpha / a);
        }

        public static Biquad HighShelf(int rate, double f, double db)
        {
            var a = Math.Pow(10, db / 40);
            var w = 2 * Math.PI * f / rate;
            var c = Math.Cos(w);
            var alpha = Math.Sin(w) / 2 * Math.Sqrt(2); // shelf slope 1
            var sa = 2 * Math.Sqrt(a) * alpha;
            return new Biquad(
                a * ((a + 1) + (a - 1) * c + sa), -2 * a * ((a - 1) + (a + 1) * c), a * ((a + 1) + (a - 1) * c - sa),
                (a + 1) - (a - 1) * c + sa, 2 * ((a - 1) - (a + 1) * c), (a + 1) - (a - 1) * c - sa);
        }
    }
}
