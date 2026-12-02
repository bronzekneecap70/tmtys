using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using Tmtys.Core.Audio;
using CoreFlow = Tmtys.Core.Audio.Flow;
using CoreState = Tmtys.Core.Audio.DeviceState;
using NState = NAudio.CoreAudioApi.DeviceState;

namespace Tmtys.App.Services;

/// <summary>
/// Windows sound through the Windows Core Audio API (NAudio). Reads devices, volumes and app sessions,
/// and makes only the small changes in <see cref="IAudioSystem"/>. Needs no admin rights. Sends nothing.
/// </summary>
public sealed class WindowsAudio : IAudioSystem, IMMNotificationClient, IDisposable
{
    private readonly MMDeviceEnumerator _enumerator = new();
    private readonly Dictionary<string, string> _names = new();

    /// <summary>Raised (on a Windows thread) when a device is plugged in, removed, or a default changes.</summary>
    public event Action? Changed;

    public WindowsAudio()
    {
        try { _enumerator.RegisterEndpointNotificationCallback(this); }
        catch (COMException) { }
    }

    public void Dispose()
    {
        try { _enumerator.UnregisterEndpointNotificationCallback(this); }
        catch (COMException) { }
        _enumerator.Dispose();
    }

    // ---------- Read ----------

    public AudioSnapshot Read()
    {
        var devices = new List<AudioDevice>();
        foreach (var flow in new[] { DataFlow.Render, DataFlow.Capture })
        {
            var defaultId = DefaultId(flow, Role.Multimedia);
            var chatId = DefaultId(flow, Role.Communications);
            MMDeviceCollection list;
            try { list = _enumerator.EnumerateAudioEndPoints(flow, NState.Active | NState.Disabled | NState.Unplugged); }
            catch (COMException) { continue; }
            foreach (var d in list)
            {
                try { devices.Add(ToDevice(d, flow, defaultId, chatId)); }
                catch (COMException) { }
                finally { d.Dispose(); }
            }
        }
        return new AudioSnapshot(devices, ReadApps(), ReadMicPrivacy());
    }

    private static AudioDevice ToDevice(MMDevice d, DataFlow flow, string? defaultId, string? chatId)
    {
        float? volume = null;
        bool? muted = null;
        var state = d.State switch
        {
            NState.Active => CoreState.Ready,
            NState.Disabled => CoreState.TurnedOff,
            NState.Unplugged => CoreState.Unplugged,
            _ => CoreState.Missing,
        };
        if (state == CoreState.Ready)
        {
            try
            {
                volume = d.AudioEndpointVolume.MasterVolumeLevelScalar;
                muted = d.AudioEndpointVolume.Mute;
            }
            catch (COMException) { }
        }
        return new AudioDevice(d.ID, SafeName(d), flow == DataFlow.Capture ? CoreFlow.Input : CoreFlow.Output, state,
            ReadFormFactor(d), d.ID == defaultId, d.ID == chatId, volume, muted);
    }

    private static string SafeName(MMDevice d)
    {
        try { return d.FriendlyName; }
        catch (COMException) { return "Sound device"; }
    }

    private static FormFactor ReadFormFactor(MMDevice d)
    {
        try
        {
            var store = d.Properties;
            if (!store.Contains(PropertyKeys.PKEY_AudioEndpoint_FormFactor)) return FormFactor.Unknown;
            var value = Convert.ToInt32(store[PropertyKeys.PKEY_AudioEndpoint_FormFactor].Value);
            // EndpointFormFactor: 0 RemoteNetworkDevice, 1 Speakers, 2 LineLevel, 3 Headphones, 4 Microphone, 5 Headset, 6 Handset, ...
            return value switch { 1 => FormFactor.Speakers, 3 => FormFactor.Headphones, 4 => FormFactor.Microphone, 5 => FormFactor.Headset, _ => FormFactor.Other };
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or FormatException or NotSupportedException)
        {
            return FormFactor.Unknown;
        }
    }

    private string? DefaultId(DataFlow flow, Role role)
    {
        try
        {
            if (!_enumerator.HasDefaultAudioEndpoint(flow, role)) return null;
            using var d = _enumerator.GetDefaultAudioEndpoint(flow, role);
            return d.ID;
        }
        catch (COMException) { return null; }
    }

    public string? GetDefaultId(CoreFlow flow, DeviceRole role) => DefaultId(ToDataFlow(flow), ToRole(role));

    /// <summary>Apps with sound on the default output (the Windows volume mixer).</summary>
    private List<AppSound> ReadApps()
    {
        var apps = new List<AppSound>();
        try
        {
            if (!_enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)) return apps;
            using var d = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var manager = d.AudioSessionManager;
            manager.RefreshSessions();
            var sessions = manager.Sessions;
            var seen = new HashSet<int>();
            for (var i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                try
                {
                    if (s.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateExpired) continue;
                    var pid = (int)s.GetProcessID;
                    if (!seen.Add(pid)) continue;
                    var system = s.IsSystemSoundsSession;
                    apps.Add(new AppSound(pid, system ? "System sounds" : AppName(pid, s.DisplayName), s.SimpleAudioVolume.Volume, s.SimpleAudioVolume.Mute, system));
                }
                catch (COMException) { }
            }
        }
        catch (COMException) { }
        return apps;
    }

    /// <summary>
    /// The apps that record from any mic now: the sound sessions of each ready mic in the Active state, with the
    /// program name (file name only, no folder) and the mic name. Read only. Shown on the page, never logged or sent.
    /// </summary>
    public IReadOnlyList<Recording> RecordingApps()
    {
        var names = new List<Recording>();
        var windowsMic = DefaultId(DataFlow.Capture, Role.Multimedia);
        try
        {
            foreach (var d in _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, NState.Active))
            {
                var micName = SafeName(d);
                var isWindowsMic = d.ID == windowsMic;
                try
                {
                    var manager = d.AudioSessionManager;
                    manager.RefreshSessions();
                    var sessions = manager.Sessions;
                    for (var i = 0; i < sessions.Count; i++)
                    {
                        var s = sessions[i];
                        if (s.State != AudioSessionState.AudioSessionStateActive || s.IsSystemSoundsSession) continue;
                        var pid = (int)s.GetProcessID;
                        if (pid == 0 || pid == Environment.ProcessId) continue;
                        try
                        {
                            using var p = Process.GetProcessById(pid);
                            names.Add(new Recording(p.ProcessName, micName, isWindowsMic));
                        }
                        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { }
                    }
                }
                catch (COMException) { }
                finally { d.Dispose(); }
            }
        }
        catch (COMException) { }
        return names;
    }

    /// <summary>The app's own description (for example "Discord"), else its program name. Read on this PC only.</summary>
    private static string AppName(int pid, string? sessionName)
    {
        if (!string.IsNullOrWhiteSpace(sessionName) && !sessionName.StartsWith('@')) return sessionName;
        try
        {
            using var p = Process.GetProcessById(pid);
            try
            {
                var description = p.MainModule?.FileVersionInfo.FileDescription;
                if (!string.IsNullOrWhiteSpace(description)) return description;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
            return p.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return "App"; }
    }

    /// <summary>
    /// The Windows microphone privacy setting (read only). "Deny" in the main switch or in the desktop-apps switch blocks
    /// this program and most chat apps.
    /// </summary>
    private static MicPrivacy ReadMicPrivacy()
    {
        const string key = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";
        try
        {
            var machine = Registry.LocalMachine.OpenSubKey(key)?.GetValue("Value") as string;
            var user = Registry.CurrentUser.OpenSubKey(key)?.GetValue("Value") as string;
            var desktop = Registry.CurrentUser.OpenSubKey(key + @"\NonPackaged")?.GetValue("Value") as string;
            if (Deny(machine) || Deny(user) || Deny(desktop)) return MicPrivacy.Blocked;
            if (machine == null && user == null && desktop == null) return MicPrivacy.Unknown;
            return MicPrivacy.Allowed;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return MicPrivacy.Unknown; }

        static bool Deny(string? v) => string.Equals(v, "Deny", StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Change (only after the user clicks; FixRunner keeps the undo) ----------

    /// <summary>
    /// Makes the device the Windows default for each role, then reads the defaults back. A role that Windows did not
    /// take is tried one more time; if it still does not take, the change is reported as not done (never a silent half change).
    /// </summary>
    public void SetDefault(string deviceId, IReadOnlyCollection<DeviceRole> roles)
    {
        var flow = FlowOf(deviceId);
        var missing = roles.ToList();
        for (var attempt = 0; attempt < 2 && missing.Count > 0; attempt++)
        {
            var policy = (IPolicyConfig)new PolicyConfigClient();
            try
            {
                foreach (var role in missing)
                    Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(deviceId, ToRole(role)));
            }
            finally { Marshal.ReleaseComObject(policy); }
            if (flow == null) return; // unknown device direction: nothing to read back
            for (var wait = 0; wait < 10; wait++)
            {
                missing = missing.Where(r => DefaultId(ToDataFlow(flow.Value), ToRole(r)) != deviceId).ToList();
                if (missing.Count == 0) break;
                Thread.Sleep(50);
            }
            if (missing.Count > 0) Log.Warn("Default device: Windows did not take " + string.Join(", ", missing) + (attempt == 0 ? ", trying again" : ""));
        }
        if (missing.Count > 0)
            throw new InvalidOperationException("Windows kept the old device for " + string.Join(" and ", missing.Select(RoleText)) + ".");
        Log.Info("Default device set: " + string.Join(", ", roles.Select(RoleText)));

        static string RoleText(DeviceRole r) => r switch { DeviceRole.Console => "system sounds", DeviceRole.Multimedia => "games and music", _ => "chat" };
    }

    private CoreFlow? FlowOf(string deviceId)
    {
        try
        {
            using var d = _enumerator.GetDevice(deviceId);
            return d.DataFlow == DataFlow.Capture ? CoreFlow.Input : CoreFlow.Output;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException) { return null; }
    }

    /// <summary>Enable / Disable, the same call the Windows sound window uses. No admin needed.</summary>
    public void SetEnabled(string deviceId, bool enabled)
    {
        var policy = (IPolicyConfig)new PolicyConfigClient();
        try { Marshal.ThrowExceptionForHR(policy.SetEndpointVisibility(deviceId, enabled)); }
        finally { Marshal.ReleaseComObject(policy); }
    }

    public void SetVolume(string deviceId, float volume)
    {
        using var d = _enumerator.GetDevice(deviceId);
        d.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(volume, 0f, 1f);
    }

    public void SetMuted(string deviceId, bool muted)
    {
        using var d = _enumerator.GetDevice(deviceId);
        d.AudioEndpointVolume.Mute = muted;
    }

    /// <summary>The mute state of one device, read from Windows now (no saved copy). Null when Windows does not tell.</summary>
    public bool? GetMuted(string deviceId)
    {
        try
        {
            using var d = _enumerator.GetDevice(deviceId);
            return d.AudioEndpointVolume.Mute;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException) { return null; }
    }

    public void SetAppVolume(int processId, float volume) => ForApp(processId, s => s.SimpleAudioVolume.Volume = Math.Clamp(volume, 0f, 1f));

    public void SetAppMuted(int processId, bool muted) => ForApp(processId, s => s.SimpleAudioVolume.Mute = muted);

    private void ForApp(int processId, Action<AudioSessionControl> change)
    {
        using var d = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var manager = d.AudioSessionManager;
        manager.RefreshSessions();
        var sessions = manager.Sessions;
        for (var i = 0; i < sessions.Count; i++)
            if ((int)sessions[i].GetProcessID == processId) change(sessions[i]);
    }

    /// <summary>One device by its id when it is ready to play or record, or null.</summary>
    public MMDevice? ReadyDevice(string deviceId)
    {
        try
        {
            var d = _enumerator.GetDevice(deviceId);
            if (d.State == NState.Active) return d;
            d.Dispose();
        }
        catch (COMException) { }
        return null;
    }

    /// <summary>The device Windows uses now for normal sound (for the mic test and speaker test), or null.</summary>
    public MMDevice? DefaultDevice(CoreFlow flow)
    {
        try
        {
            var df = ToDataFlow(flow);
            return _enumerator.HasDefaultAudioEndpoint(df, Role.Multimedia) ? _enumerator.GetDefaultAudioEndpoint(df, Role.Multimedia) : null;
        }
        catch (COMException) { return null; }
    }

    private static DataFlow ToDataFlow(CoreFlow f) => f == CoreFlow.Input ? DataFlow.Capture : DataFlow.Render;

    private static Role ToRole(DeviceRole r) => r switch
    {
        DeviceRole.Console => Role.Console,
        DeviceRole.Multimedia => Role.Multimedia,
        _ => Role.Communications,
    };

    // ---------- Device change notices ----------

    void IMMNotificationClient.OnDeviceStateChanged(string deviceId, NState newState) => Changed?.Invoke();
    void IMMNotificationClient.OnDeviceAdded(string pwstrDeviceId) => Changed?.Invoke();
    void IMMNotificationClient.OnDeviceRemoved(string deviceId) => Changed?.Invoke();
    void IMMNotificationClient.OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) => Changed?.Invoke();
    void IMMNotificationClient.OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

    // ---------- IPolicyConfig: the COM interface the Windows sound panel uses to set the default device ----------

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClient { }

    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat(string id, IntPtr format);
        [PreserveSig] int GetDeviceFormat(string id, bool def, IntPtr format);
        [PreserveSig] int ResetDeviceFormat(string id);
        [PreserveSig] int SetDeviceFormat(string id, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod(string id, bool def, IntPtr defaultPeriod, IntPtr minPeriod);
        [PreserveSig] int SetProcessingPeriod(string id, IntPtr period);
        [PreserveSig] int GetShareMode(string id, IntPtr mode);
        [PreserveSig] int SetShareMode(string id, IntPtr mode);
        [PreserveSig] int GetPropertyValue(string id, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue(string id, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, Role role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.Bool)] bool visible);
    }
}
