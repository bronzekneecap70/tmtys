using System.Runtime.InteropServices;
using Tmtys.Core.Audio;

namespace Tmtys.App.Services;

/// <summary>
/// Windows spatial sound (Windows Sonic for Headphones, Dolby Atmos, DTS) for the headphone test.
/// When the user turned spatial sound on for the headset, Windows itself puts the test sound in front, behind,
/// above or below, so the directions are real. When it is off, <see cref="IsOn"/> is false and the test uses
/// the stereo estimate (<see cref="Directions.Make"/>). Nothing is changed in Windows: this only plays a sound.
/// </summary>
public static class SpatialSound
{
    // AudioObjectType flags (spatialaudioclient.h).
    [Flags]
    private enum ObjectType : uint
    {
        FrontCenter = 0x8,
        SideLeft = 0x20,
        SideRight = 0x40,
        BackLeft = 0x80,
        BackRight = 0x100,
        TopFrontLeft = 0x200,
        TopFrontRight = 0x400,
        TopBackLeft = 0x800,
        TopBackRight = 0x1000,
        BottomFrontLeft = 0x2000,
        BottomFrontRight = 0x4000,
        BottomBackLeft = 0x8000,
        BottomBackRight = 0x10000,
        BackCenter = 0x20000,
    }

    /// <summary>The fixed spatial "speakers" that make each place. Two or four equal ones make the middle between them.</summary>
    private static ObjectType[] Speakers(Direction d, ObjectType native) => d switch
    {
        Direction.Left => new[] { ObjectType.SideLeft },
        Direction.Right => new[] { ObjectType.SideRight },
        Direction.Front => new[] { ObjectType.FrontCenter },
        Direction.Back => (native & ObjectType.BackCenter) != 0 ? new[] { ObjectType.BackCenter } : new[] { ObjectType.BackLeft, ObjectType.BackRight },
        Direction.Up => new[] { ObjectType.TopFrontLeft, ObjectType.TopFrontRight, ObjectType.TopBackLeft, ObjectType.TopBackRight },
        _ => new[] { ObjectType.BottomFrontLeft, ObjectType.BottomFrontRight, ObjectType.BottomBackLeft, ObjectType.BottomBackRight },
    };

    private const int SampleRate = 48000;
    private const uint ClsctxAll = 0x17;
    private const ushort VtBlob = 65;
    private const uint SoundEffects = 5; // AUDIO_STREAM_CATEGORY

    private static readonly Guid RenderStreamId = new("bab5f473-b423-477b-85f5-b5a332a04153");
    private static readonly Guid ClientId = new("bbf8e066-aaaa-49be-9a4d-fd2a858ea27f");

    /// <summary>
    /// True when spatial sound is on for this output device and it can make this place. Runs on its own MTA thread.
    /// The spatial sound client cannot be passed between COM apartments (Windows has no marshaller for it), so every
    /// object it comes from must belong to this thread: see <see cref="Open"/>.
    /// </summary>
    public static bool IsOn(string deviceId, Direction direction)
    {
        var result = false;
        var thread = new Thread(() => result = IsOnHere(deviceId, direction)) { IsBackground = true, Name = "Spatial sound check" };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
        return thread.Join(TimeSpan.FromSeconds(3)) && result;
    }

    private static bool IsOnHere(string deviceId, Direction direction)
    {
        try
        {
            using var session = Open(deviceId);
            if (session == null) return false;
            var need = Speakers(direction, session.Native).Aggregate((ObjectType)0, (a, b) => a | b);
            return (session.Native & need) == need;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) // own thread: an error here must never close the program
        {
            Log.Warn($"Spatial sound check ({_step}): {ex.Message} (0x{ex.HResult:X8})");
            return false;
        }
    }

    /// <summary>Plays the test bursts from one place through Windows spatial sound. Runs on its own thread.</summary>
    public static Task PlayAsync(string deviceId, Direction direction, float amplitude = 0.2f)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { Play(deviceId, direction, amplitude); done.TrySetResult(); }
            catch (Exception ex) { done.TrySetException(ex); }
        }) { IsBackground = true, Name = "Spatial sound" };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
        return done.Task;
    }

    private static void Play(string deviceId, Direction direction, float amplitude)
    {
        using var session = Open(deviceId) ?? throw new InvalidOperationException("Spatial sound is off.");
        var speakers = Speakers(direction, session.Native);
        var mask = speakers.Aggregate((ObjectType)0, (a, b) => a | b);

        // Each speaker gets the same sound; with several speakers the level is split, so the total stays the same.
        var mono = Directions.Chime(SampleRate);
        var gain = amplitude / Math.Sqrt(speakers.Length);
        var samples = mono.Select(v => (float)(v * gain)).ToArray();

        using var wake = new AutoResetEvent(false);
        var format = Marshal.AllocHGlobal(Marshal.SizeOf<WaveFormatEx>());
        var paramsPtr = Marshal.AllocHGlobal(Marshal.SizeOf<ActivationParams>());
        var variant = Marshal.AllocHGlobal(Marshal.SizeOf<PropVariantBlob>());
        ISpatialAudioObjectRenderStream? stream = null;
        var objects = new List<ISpatialAudioObject>();
        try
        {
            Marshal.StructureToPtr(new WaveFormatEx
            {
                FormatTag = 3, Channels = 1, SamplesPerSec = SampleRate, AvgBytesPerSec = SampleRate * 4, BlockAlign = 4, BitsPerSample = 32,
            }, format, false);
            Marshal.StructureToPtr(new ActivationParams
            {
                ObjectFormat = format, StaticObjectTypeMask = (uint)mask, Category = SoundEffects,
                EventHandle = wake.SafeWaitHandle.DangerousGetHandle(),
            }, paramsPtr, false);
            Marshal.StructureToPtr(new PropVariantBlob { Vt = VtBlob, Size = (uint)Marshal.SizeOf<ActivationParams>(), Data = paramsPtr }, variant, false);

            var iid = RenderStreamId;
            Marshal.ThrowExceptionForHR(session.Client.ActivateSpatialAudioStream(variant, ref iid, out var raw));
            stream = (ISpatialAudioObjectRenderStream)raw;
            foreach (var s in speakers)
            {
                Marshal.ThrowExceptionForHR(stream.ActivateSpatialAudioObject((uint)s, out var obj));
                objects.Add(obj);
            }

            Marshal.ThrowExceptionForHR(stream.Start());
            var position = 0;
            var ended = false;
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (!ended && DateTime.UtcNow < deadline)
            {
                if (!wake.WaitOne(200)) continue;
                Marshal.ThrowExceptionForHR(stream.BeginUpdatingAudioObjects(out _, out var frameCount));
                try
                {
                    var count = (int)Math.Min(frameCount, (uint)Math.Max(0, samples.Length - position));
                    foreach (var obj in objects)
                    {
                        Marshal.ThrowExceptionForHR(obj.GetBuffer(out var buffer, out var bytes));
                        var room = (int)(bytes / 4);
                        if (count > 0) Marshal.Copy(samples, position, buffer, Math.Min(count, room));
                        if (count < room) Marshal.Copy(new float[room - count], 0, buffer + count * 4, room - count);
                        if (position + count >= samples.Length) obj.SetEndOfStream((uint)count);
                    }
                    position += count;
                    ended = position >= samples.Length;
                }
                finally { stream.EndUpdatingAudioObjects(); }
            }
            Thread.Sleep(150); // let the last buffer play
            stream.Stop();
        }
        finally
        {
            foreach (var o in objects) Marshal.ReleaseComObject(o);
            if (stream != null) Marshal.ReleaseComObject(stream);
            Marshal.FreeHGlobal(variant);
            Marshal.FreeHGlobal(paramsPtr);
            Marshal.FreeHGlobal(format);
        }
    }

    /// <summary>The step of the newest check, for the log line when it fails.</summary>
    [ThreadStatic] private static string? _step;

    /// <summary>
    /// The spatial sound client of one device, or null when spatial sound is off there.
    /// The device enumerator is made new here with its OWN wrapper (GetUniqueObjectForIUnknown). "new MMDeviceEnumerator"
    /// gave back the wrapper that the sound library had made on the UI thread, so the calls went through the UI
    /// apartment, and the spatial sound client could not come back to this thread ("Specified cast is not valid").
    /// </summary>
    private static Session? Open(string deviceId)
    {
        _step = "device list";
        var enumeratorClass = EnumeratorClassId;
        var enumeratorId = EnumeratorId;
        Marshal.ThrowExceptionForHR(CoCreateInstance(ref enumeratorClass, IntPtr.Zero, ClsctxInprocServer, ref enumeratorId, out var pointer));
        IMMDeviceEnumerator enumerator;
        try { enumerator = (IMMDeviceEnumerator)Marshal.GetUniqueObjectForIUnknown(pointer); }
        finally { Marshal.Release(pointer); }
        IMMDevice? device = null;
        try
        {
            _step = "device";
            Marshal.ThrowExceptionForHR(enumerator.GetDevice(deviceId, out device));
            _step = "activate";
            var iid = ClientId;
            Marshal.ThrowExceptionForHR(device.Activate(ref iid, ClsctxAll, IntPtr.Zero, out var raw));
            _step = "client";
            var client = (ISpatialAudioClient)raw;
            _step = "stream check";
            var streamId = RenderStreamId;
            if (client.IsSpatialAudioStreamAvailable(ref streamId, IntPtr.Zero) != 0)
            {
                Marshal.ReleaseComObject(client);
                return null;
            }
            _step = "places";
            Marshal.ThrowExceptionForHR(client.GetNativeStaticObjectTypeMask(out var native));
            _step = "done";
            return new Session(client, (ObjectType)native);
        }
        finally
        {
            if (device != null) Marshal.ReleaseComObject(device);
            Marshal.ReleaseComObject(enumerator);
        }
    }

    private sealed class Session(ISpatialAudioClient client, ObjectType native) : IDisposable
    {
        public ISpatialAudioClient Client { get; } = client;
        public ObjectType Native { get; } = native;
        public void Dispose() => Marshal.ReleaseComObject(Client);
    }

    // ---------- COM declarations (mmdeviceapi.h, spatialaudioclient.h) ----------

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormatEx
    {
        public ushort FormatTag;
        public ushort Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ActivationParams
    {
        public IntPtr ObjectFormat;
        public uint StaticObjectTypeMask;
        public uint MinDynamicObjectCount;
        public uint MaxDynamicObjectCount;
        public uint Category;
        public IntPtr EventHandle;
        public IntPtr NotifyObject;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PropVariantBlob
    {
        [FieldOffset(0)] public ushort Vt;
        [FieldOffset(8)] public uint Size;
        [FieldOffset(16)] public IntPtr Data;
    }

    private const uint ClsctxInprocServer = 0x1;
    private static readonly Guid EnumeratorClassId = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    private static readonly Guid EnumeratorId = new("A95664D2-9614-4F35-A746-DE8DB63617E6");

    [DllImport("ole32.dll")]
    private static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint context, ref Guid iid, out IntPtr instance);

    /// <summary>The spatial sound check for the "--spatial-check" test mode: one line per place, read only.</summary>
    public static string Report(string deviceId) => string.Join("; ", Enum.GetValues<Direction>().Select(d => $"{d} {(IsOn(deviceId, d) ? "on" : "off")}"));

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }

    [ComImport, Guid("bbf8e066-aaaa-49be-9a4d-fd2a858ea27f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpatialAudioClient
    {
        [PreserveSig] int GetStaticObjectPosition(uint type, out float x, out float y, out float z);
        [PreserveSig] int GetNativeStaticObjectTypeMask(out uint mask);
        [PreserveSig] int GetMaxDynamicObjectCount(out uint value);
        [PreserveSig] int GetSupportedAudioObjectFormatEnumerator(out IntPtr enumerator);
        [PreserveSig] int GetMaxFrameCount(IntPtr objectFormat, out uint frameCountPerBuffer);
        [PreserveSig] int IsAudioObjectFormatSupported(IntPtr objectFormat);
        [PreserveSig] int IsSpatialAudioStreamAvailable(ref Guid streamUuid, IntPtr auxiliaryInfo);
        [PreserveSig] int ActivateSpatialAudioStream(IntPtr activationParams, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object stream);
    }

    [ComImport, Guid("bab5f473-b423-477b-85f5-b5a332a04153"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpatialAudioObjectRenderStream
    {
        // ISpatialAudioObjectRenderStreamBase
        [PreserveSig] int GetAvailableDynamicObjectCount(out uint value);
        [PreserveSig] int GetService(ref Guid riid, out IntPtr service);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int BeginUpdatingAudioObjects(out uint availableDynamicObjectCount, out uint frameCountPerBuffer);
        [PreserveSig] int EndUpdatingAudioObjects();
        // ISpatialAudioObjectRenderStream
        [PreserveSig] int ActivateSpatialAudioObject(uint type, out ISpatialAudioObject audioObject);
    }

    [ComImport, Guid("dde28967-521b-46e5-8f00-bd6f2bc8ab1d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpatialAudioObject
    {
        // ISpatialAudioObjectBase
        [PreserveSig] int GetBuffer(out IntPtr buffer, out uint bufferLength);
        [PreserveSig] int SetEndOfStream(uint frameCount);
        [PreserveSig] int IsActive(out int isActive);
        [PreserveSig] int GetAudioObjectType(out uint type);
        // ISpatialAudioObject
        [PreserveSig] int SetPosition(float x, float y, float z);
        [PreserveSig] int SetVolume(float volume);
    }
}
