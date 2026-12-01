using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Tmtys.Core;
using Tmtys.Core.Audio;
using Tmtys.App.Views;

namespace Tmtys.App.Services;

/// <summary>
/// The mute key for the whole PC (default Ctrl+Alt+M): one press mutes the mic, the next press unmutes it.
/// It works while the window is hidden in the tray. It mutes the mic that Windows uses, and the chat mic when
/// that is a different one. A short soft sound and a small sign show the new state (both can be turned off).
/// This is a direct switch the user presses, so it is not in the Undo list: the next press puts it back.
/// </summary>
public static class MuteKey
{
    private const int WmHotkey = 0x0312;
    private const int Id = 0x7A01;
    private const uint NoRepeat = 0x4000;
    private static HwndSource? _source;
    private static bool _registered;

    /// <summary>Raised after the mic mute state changes (from the key or from the tray).</summary>
    public static event Action<bool>? Changed;

    public static Hotkey? Current { get; private set; }

    /// <summary>Registers the key from the settings. Returns false when another program already uses it.</summary>
    public static bool Start(Window window)
    {
        _source ??= HwndSource.FromHwnd(new WindowInteropHelper(window).EnsureHandle());
        _source.RemoveHook(Hook);
        _source.AddHook(Hook);
        return Apply(App.Settings.MuteHotkey);
    }

    /// <summary>Uses a new key (or none). The old key is freed first.</summary>
    public static bool Apply(string? text)
    {
        if (_source == null) return false;
        if (_registered) { UnregisterHotKey(_source.Handle, Id); _registered = false; }
        Current = Hotkey.Parse(text);
        if (Current == null) { Log.Info("Mute key: off"); return true; }
        _registered = RegisterHotKey(_source.Handle, Id, Current.Modifiers | NoRepeat, Current.Key);
        Log.Info(_registered ? $"Mute key: {Current.Text}" : $"Mute key {Current.Text} is used by another program");
        return _registered;
    }

    public static void Stop()
    {
        if (_source != null && _registered) UnregisterHotKey(_source.Handle, Id);
        _registered = false;
    }

    private static IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == Id) { handled = true; Toggle(); }
        return IntPtr.Zero;
    }

    /// <summary>True when the mic that Windows uses is muted now (null: no mic).</summary>
    public static bool? IsMuted() => Shell.Audio == null ? null : Shell.Read(fresh: true).DefaultInput?.Muted;

    /// <summary>Mutes or unmutes the mic. Shows the sign and plays the sound.</summary>
    public static void Toggle()
    {
        if (Shell.Audio == null) return;
        var snap = Shell.Read(fresh: true);
        var mic = snap.DefaultInput;
        if (mic == null) { MuteSign.Show("NO MIC", "Windows finds no mic.", "PopYellowBrush"); return; }
        var mute = mic.Muted != true;
        try
        {
            foreach (var d in snap.Inputs.Where(d => d.IsReady && (d.IsDefault || d.IsDefaultForChat)))
                Shell.Audio.SetMuted(d.Id, mute);
        }
        catch (Exception ex) when (AudioErrors.Is(ex) || ex is COMException or UnauthorizedAccessException)
        {
            Log.Warn("Mute key: " + ex.Message);
            MuteSign.Show("NOT CHANGED", "Windows did not allow it.", "PopYellowBrush");
            return;
        }
        Log.Info(mute ? "Mute key: mic muted" : "Mute key: mic on");
        Shell.RaiseChanged();
        if (App.Settings.MuteSign) MuteSign.Show(mute ? "MIC MUTED" : "MIC ON", mic.Name, mute ? "PopRedBrush" : "PopGreenBrush");
        if (App.Settings.MuteSound) _ = PlayAsync(mute);
        Changed?.Invoke(mute);
    }

    /// <summary>Low blip for mute, high blip for unmute.</summary>
    private static async Task PlayAsync(bool mute)
    {
        if (Shell.Audio?.DefaultDevice(Flow.Output) is not { } speaker) return;
        try { await SoundPlayer.MonoAsync(speaker, Signal.Blip(48000, mute ? 392 : 784), 48000); }
        catch (Exception ex) when (AudioErrors.Is(ex)) { Log.Warn("Mute sound: " + ex.Message); }
        finally { speaker.Dispose(); }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
