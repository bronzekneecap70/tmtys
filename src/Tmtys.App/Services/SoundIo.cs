using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Tmtys.Core.Audio;

namespace Tmtys.App.Services;

/// <summary>Errors that Windows sound can give (device gone, access denied, format not allowed).</summary>
public static class AudioErrors
{
    public static bool Is(Exception ex) => ex is COMException or UnauthorizedAccessException or InvalidOperationException
        or ArgumentException or NotSupportedException or FormatException or TimeoutException;
}

/// <summary>
/// Listens to a mic. Shows the live level, and can keep a few seconds of sound IN MEMORY ONLY
/// (never on disk) for the "hear it back" test and the Mic Level Helper.
/// </summary>
public sealed class MicListener : IDisposable
{
    private readonly WasapiCapture _capture;
    private readonly object _lock = new();
    private List<float>? _keep;
    private int _keepMax;
    private TaskCompletionSource<float[]>? _done;

    public int SampleRate { get; }

    /// <summary>Peak level (0 to 1) of the newest sound block. Raised on a Windows audio thread.</summary>
    public event Action<float>? Level;

    /// <summary>Raised when Windows stops the mic (unplugged, or taken by another app in exclusive mode).</summary>
    public event Action<string?>? Stopped;

    public MicListener(MMDevice mic)
    {
        _capture = new WasapiCapture(mic, true, 50);
        SampleRate = _capture.WaveFormat.SampleRate;
        _capture.DataAvailable += OnData;
        _capture.RecordingStopped += (_, e) =>
        {
            lock (_lock) { _done?.TrySetResult(_keep?.ToArray() ?? Array.Empty<float>()); _keep = null; }
            Stopped?.Invoke(e.Exception?.Message);
        };
    }

    public void Start() => _capture.StartRecording();

    /// <summary>Keeps the next <paramref name="seconds"/> of mono sound in memory and returns it.</summary>
    public Task<float[]> KeepAsync(double seconds)
    {
        lock (_lock)
        {
            _done?.TrySetCanceled();
            _keep = new List<float>((int)(SampleRate * seconds));
            _keepMax = (int)(SampleRate * seconds);
            _done = new TaskCompletionSource<float[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            return _done.Task;
        }
    }

    private void OnData(object? sender, WaveInEventArgs e)
    {
        var mono = ToMono(e.Buffer, e.BytesRecorded, _capture.WaveFormat);
        float peak = 0;
        foreach (var s in mono) { var a = Math.Abs(s); if (a > peak) peak = a; }
        Level?.Invoke(peak);

        lock (_lock)
        {
            if (_keep == null) return;
            var room = _keepMax - _keep.Count;
            _keep.AddRange(room >= mono.Length ? mono : mono[..room]);
            if (_keep.Count >= _keepMax)
            {
                _done?.TrySetResult(_keep.ToArray());
                _keep = null;
            }
        }
    }

    /// <summary>Any Windows mic format (float, 16, 24 or 32 bit) to mono float samples.</summary>
    private static float[] ToMono(byte[] buffer, int bytes, WaveFormat f)
    {
        var channels = Math.Max(1, f.Channels);
        var bytesPerSample = f.BitsPerSample / 8;
        var frames = bytes / (bytesPerSample * channels);
        var isFloat = f.Encoding == WaveFormatEncoding.IeeeFloat ||
                      (f is WaveFormatExtensible x && x.SubFormat == NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT);
        var mono = new float[frames];
        for (var i = 0; i < frames; i++)
        {
            float sum = 0;
            for (var c = 0; c < channels; c++)
            {
                var o = (i * channels + c) * bytesPerSample;
                sum += bytesPerSample switch
                {
                    4 when isFloat => BitConverter.ToSingle(buffer, o),
                    4 => BitConverter.ToInt32(buffer, o) / 2147483648f,
                    3 => ((buffer[o] << 8 | buffer[o + 1] << 16 | buffer[o + 2] << 24) >> 8) / 8388608f,
                    2 => BitConverter.ToInt16(buffer, o) / 32768f,
                    _ => 0,
                };
            }
            mono[i] = sum / channels;
        }
        return mono;
    }

    public void Dispose()
    {
        try { _capture.StopRecording(); } catch (Exception ex) when (AudioErrors.Is(ex)) { }
        try { _capture.Dispose(); } catch (Exception ex) when (AudioErrors.Is(ex)) { }
        lock (_lock) { _done?.TrySetCanceled(); _keep = null; }
    }
}

/// <summary>Plays sound made in memory (test tones, the 5-second mic test) on a speaker or headset.</summary>
public static class SoundPlayer
{
    /// <summary>The speaker's own format (sample rate, channels), so no converter is needed.</summary>
    public static (int Rate, int Channels) Format(MMDevice speaker)
    {
        try
        {
            var f = speaker.AudioClient.MixFormat;
            return (f.SampleRate, Math.Max(1, f.Channels));
        }
        catch (COMException) { return (48000, 2); }
    }

    /// <summary>A test tone on one side (0 = left, 1 = right) or both (-1).</summary>
    public static Task ToneAsync(MMDevice speaker, int channel)
    {
        var (rate, channels) = Format(speaker);
        if (channel >= channels) channel = -1;
        return PlayAsync(speaker, Signal.Tone(rate, channels, channel), rate, channels);
    }

    /// <summary>The headphone test sound from one place, as a stereo estimate (normal headphones, no spatial sound).</summary>
    public static Task DirectionAsync(MMDevice speaker, Direction direction, float amplitude)
    {
        var (rate, channels) = Format(speaker);
        return PlayAsync(speaker, Directions.Make(direction, rate, channels, amplitude), rate, channels);
    }

    /// <summary>A sound made for the speaker's own rate and channel count (Sound Check tones).</summary>
    public static Task MadeAsync(MMDevice speaker, Func<int, int, float[]> make)
    {
        var (rate, channels) = Format(speaker);
        return PlayAsync(speaker, make(rate, channels), rate, channels);
    }

    /// <summary>Mono sound (for example the mic test) on all channels of the speaker.</summary>
    public static Task MonoAsync(MMDevice speaker, float[] mono, int monoRate)
    {
        var (rate, channels) = Format(speaker);
        ISampleProvider p = new ArrayProvider(mono, WaveFormat.CreateIeeeFloatWaveFormat(monoRate, 1));
        if (monoRate != rate) p = new WdlResamplingSampleProvider(p, rate);
        var resampled = Drain(p);
        var data = new float[resampled.Length * channels];
        for (var i = 0; i < resampled.Length; i++)
            for (var c = 0; c < channels; c++) data[i * channels + c] = resampled[i];
        return PlayAsync(speaker, data, rate, channels);
    }

    private static float[] Drain(ISampleProvider p)
    {
        var all = new List<float>();
        var buf = new float[8192];
        int n;
        while ((n = p.Read(buf, 0, buf.Length)) > 0) all.AddRange(buf.AsSpan(0, n).ToArray());
        return all.ToArray();
    }

    private static Task PlayAsync(MMDevice speaker, float[] data, int rate, int channels)
    {
        // Use the speaker's own mix format when it is 32-bit float (almost always in shared mode), so Windows
        // needs no converter. Else plain 32-bit float with the same rate and channels.
        WaveFormat format = WaveFormat.CreateIeeeFloatWaveFormat(rate, channels);
        try
        {
            var mix = speaker.AudioClient.MixFormat;
            if (mix.BitsPerSample == 32 && mix.SampleRate == rate && mix.Channels == channels &&
                (mix.Encoding == WaveFormatEncoding.IeeeFloat ||
                 (mix is WaveFormatExtensible x && x.SubFormat == NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT)))
                format = mix;
        }
        catch (COMException) { }

        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var output = new WasapiOut(speaker, AudioClientShareMode.Shared, true, 100);
        output.PlaybackStopped += (_, e) =>
        {
            output.Dispose();
            if (e.Exception != null) done.TrySetException(e.Exception); else done.TrySetResult();
        };
        try
        {
            output.Init(new FloatBytes(data, format));
            output.Play();
        }
        catch
        {
            output.Dispose();
            throw;
        }
        return done.Task;
    }

    /// <summary>Float samples in memory as a byte stream in the given 32-bit float format.</summary>
    private sealed class FloatBytes(float[] data, WaveFormat format) : IWaveProvider
    {
        private int _pos; // in bytes
        public WaveFormat WaveFormat { get; } = format;

        public int Read(byte[] buffer, int offset, int count)
        {
            var n = Math.Min(count, data.Length * 4 - _pos);
            n -= n % 4;
            if (n <= 0) return 0;
            Buffer.BlockCopy(data, _pos, buffer, offset, n);
            _pos += n;
            return n;
        }
    }

    private sealed class ArrayProvider(float[] data, WaveFormat format) : ISampleProvider
    {
        private int _pos;
        public WaveFormat WaveFormat { get; } = format;

        public int Read(float[] buffer, int offset, int count)
        {
            var n = Math.Min(count, data.Length - _pos);
            if (n <= 0) return 0;
            Array.Copy(data, _pos, buffer, offset, n);
            _pos += n;
            return n;
        }
    }
}
