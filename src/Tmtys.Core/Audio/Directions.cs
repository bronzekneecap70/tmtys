namespace Tmtys.Core.Audio;

/// <summary>The six places of the headphone test.</summary>
public enum Direction { Left, Right, Front, Back, Up, Down }

/// <summary>
/// Test sounds for the headphone test on normal stereo ("fake 3D"). Left and right are exact. Front, back, up and
/// down use the small sound color changes that the outer ear makes (no head-tracking, no personal ear data),
/// so many people hear them, but not all. Short noise bursts carry these cues better than a beep.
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

    /// <summary>Three soft noise bursts (no direction), values -1..1. Windows spatial sound places this sound itself.</summary>
    public static double[] Bursts(int sampleRate)
    {
        const double burst = 0.18, gap = 0.12;
        const int bursts = 3;
        var frames = (int)(sampleRate * (bursts * burst + (bursts - 1) * gap));
        var rng = new Random(7); // the same sound every time
        var mono = new double[frames];
        var on = (int)(sampleRate * burst);
        var period = (int)(sampleRate * (burst + gap));
        var fade = Math.Max(1, (int)(sampleRate * 0.01));
        for (var i = 0; i < frames; i++)
        {
            var t = i % period;
            if (t >= on) continue;
            var env = Math.Min(1.0, Math.Min(t, on - 1 - t) / (double)fade);
            mono[i] = (rng.NextDouble() * 2 - 1) * env;
        }
        return mono;
    }

    /// <summary>Three soft noise bursts from one place, on normal stereo. Interleaved float samples; only channels 0 and 1 are used.</summary>
    public static float[] Make(Direction direction, int sampleRate, int channels, float amplitude = 0.3f)
    {
        var mono = Bursts(sampleRate);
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
