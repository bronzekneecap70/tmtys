namespace Tmtys.Core.Audio;

/// <summary>
/// A small change that the user starts with one click. <see cref="FixRunner"/> saves the old value first,
/// so every change can be undone. OpenPage only opens a Windows settings page (it changes nothing).
/// </summary>
public abstract record Fix(string Button)
{
    public sealed record UseDevice(string DeviceId, Flow Flow, string DeviceName, bool ChatOnly = false)
        : Fix(ChatOnly ? "Use it for chat too" : "Use this one");
    public sealed record Unmute(string DeviceId, string DeviceName) : Fix("Unmute");
    public sealed record TurnOff(string DeviceId, Flow Flow, string DeviceName) : Fix("Turn off");
    public sealed record TurnOn(string DeviceId, string DeviceName) : Fix("Turn on");
    public sealed record SetVolume(string DeviceId, string DeviceName, float Volume) : Fix($"Set volume to {Percent(Volume)}");
    public sealed record UnmuteApp(int ProcessId, string AppName) : Fix("Unmute this app");
    public sealed record SetAppVolume(int ProcessId, string AppName, float Volume) : Fix($"Set app volume to {Percent(Volume)}");
    public sealed record OpenPage(string Target, string Label) : Fix(Label);
    /// <summary>A saved setup: devices (all three jobs) and volumes. One Undo puts all of it back.</summary>
    public sealed record UseSetup(Setup Setup) : Fix("Use");

    public static string Percent(float v) => $"{Math.Round(v * 100)}%";
}

/// <summary>What was done, in plain words, and how to put it back.</summary>
public sealed record UndoEntry(string Done, string UndoText, Action Undo);

/// <summary>Runs fixes and keeps the undo list (newest first).</summary>
public sealed class FixRunner
{
    private static readonly DeviceRole[] AllRoles = { DeviceRole.Console, DeviceRole.Multimedia, DeviceRole.Communications };
    private readonly IAudioSystem _audio;
    private readonly Stack<UndoEntry> _undo = new();

    public FixRunner(IAudioSystem audio) => _audio = audio;

    /// <summary>Saves a change the user made directly (for example an app volume slider), so Undo can put it back.</summary>
    public void Remember(UndoEntry entry) => _undo.Push(entry);

    public UndoEntry? LastChange => _undo.Count > 0 ? _undo.Peek() : null;
    public int UndoCount => _undo.Count;

    /// <summary>Applies the fix and returns what changed, or null for OpenPage (nothing changed).</summary>
    public UndoEntry? Apply(Fix fix)
    {
        UndoEntry? entry = fix switch
        {
            Fix.UseDevice f => UseDevice(f),
            Fix.Unmute f => Mute(f.DeviceId, f.DeviceName),
            Fix.TurnOff f => TurnOff(f),
            Fix.TurnOn f => TurnOn(f),
            Fix.SetVolume f => Volume(f),
            Fix.UnmuteApp f => AppMute(f),
            Fix.SetAppVolume f => AppVolume(f),
            Fix.UseSetup f => UseSetup(f.Setup),
            Fix.OpenPage => null,
            _ => throw new ArgumentOutOfRangeException(nameof(fix)),
        };
        if (entry != null) _undo.Push(entry);
        return entry;
    }

    /// <summary>Puts the newest change back. Returns it, or null when there is nothing to undo.</summary>
    public UndoEntry? UndoLast()
    {
        if (_undo.Count == 0) return null;
        var entry = _undo.Pop();
        entry.Undo();
        return entry;
    }

    private UndoEntry UseDevice(Fix.UseDevice f)
    {
        var roles = f.ChatOnly ? new[] { DeviceRole.Communications } : AllRoles;
        var old = roles.ToDictionary(r => r, r => _audio.GetDefaultId(f.Flow, r));
        try { _audio.SetDefault(f.DeviceId, roles); }
        catch
        {
            // Never leave a half change without Undo: put back the roles that did change, then report the error.
            foreach (var (role, id) in old)
                if (id != null && id != f.DeviceId && _audio.GetDefaultId(f.Flow, role) == f.DeviceId)
                    try { _audio.SetDefault(id, new[] { role }); } catch { /* the error below is the one to show */ }
            throw;
        }
        var kind = f.Flow == Flow.Input ? "mic" : "speaker or headset";
        return new UndoEntry(
            f.ChatOnly ? $"Chat apps now use \"{f.DeviceName}\"." : $"Windows now uses \"{f.DeviceName}\" as your {kind}, for all sound and chat. Apps with their own device setting keep their own choice.",
            $"Windows uses your old {kind} again.",
            () =>
            {
                foreach (var (role, id) in old)
                    if (id != null) _audio.SetDefault(id, new[] { role });
            });
    }

    /// <summary>
    /// Turns a device off: Windows and all apps stop showing it. When it was a default device, Windows picks another one,
    /// so Undo turns it on again and gives it back its old jobs.
    /// </summary>
    private UndoEntry TurnOff(Fix.TurnOff f)
    {
        var jobs = AllRoles.Where(r => _audio.GetDefaultId(f.Flow, r) == f.DeviceId).ToList();
        _audio.SetEnabled(f.DeviceId, false);
        return new UndoEntry($"\"{f.DeviceName}\" is turned off. Windows and your apps do not show it now.",
            $"\"{f.DeviceName}\" is turned on again.",
            () =>
            {
                _audio.SetEnabled(f.DeviceId, true);
                if (jobs.Count > 0) _audio.SetDefault(f.DeviceId, jobs);
            });
    }

    private UndoEntry TurnOn(Fix.TurnOn f)
    {
        _audio.SetEnabled(f.DeviceId, true);
        return new UndoEntry($"\"{f.DeviceName}\" is turned on.", $"\"{f.DeviceName}\" is turned off again.",
            () => _audio.SetEnabled(f.DeviceId, false));
    }

    private UndoEntry Mute(string id, string name)
    {
        var before = _audio.Read().Devices.FirstOrDefault(d => d.Id == id)?.Muted ?? true;
        _audio.SetMuted(id, false);
        return new UndoEntry($"\"{name}\" is not muted now.", $"\"{name}\" is muted again.", () => _audio.SetMuted(id, before));
    }

    private UndoEntry UseSetup(Setup setup)
    {
        var now = _audio.Read();
        var oldDefaults = new[] { Flow.Input, Flow.Output }.SelectMany(f => AllRoles.Select(r => (f, r, id: _audio.GetDefaultId(f, r)))).ToList();
        var oldVolumes = new[] { setup.MicId, setup.SpeakerId }.Where(id => id != null)
            .Select(id => (id: id!, volume: now.Devices.FirstOrDefault(d => d.Id == id)?.Volume)).ToList();
        void Restore()
        {
            foreach (var (id, volume) in oldVolumes) if (volume is { } v) _audio.SetVolume(id, v);
            foreach (var (_, role, id) in oldDefaults) if (id != null) _audio.SetDefault(id, new[] { role });
        }
        try
        {
            if (setup.MicId != null) _audio.SetDefault(setup.MicId, AllRoles);
            if (setup.SpeakerId != null) _audio.SetDefault(setup.SpeakerId, AllRoles);
            if (setup.MicId != null && setup.MicVolume is { } mv) _audio.SetVolume(setup.MicId, mv);
            if (setup.SpeakerId != null && setup.SpeakerVolume is { } sv) _audio.SetVolume(setup.SpeakerId, sv);
        }
        catch
        {
            Restore(); // all or nothing: a half setup is worse than none
            throw;
        }
        return new UndoEntry($"Setup \"{setup.Name}\" is on.", $"Your sound is back as it was before \"{setup.Name}\".", Restore);
    }

    private UndoEntry Volume(Fix.SetVolume f)
    {
        var before = _audio.Read().Devices.FirstOrDefault(d => d.Id == f.DeviceId)?.Volume;
        _audio.SetVolume(f.DeviceId, f.Volume);
        return new UndoEntry($"The volume of \"{f.DeviceName}\" is now {Fix.Percent(f.Volume)}.",
            before is { } b ? $"The volume of \"{f.DeviceName}\" is {Fix.Percent(b)} again." : "Nothing to put back.",
            () => { if (before is { } b) _audio.SetVolume(f.DeviceId, b); });
    }

    private UndoEntry AppMute(Fix.UnmuteApp f)
    {
        var before = _audio.Read().Apps.FirstOrDefault(a => a.ProcessId == f.ProcessId)?.Muted ?? true;
        _audio.SetAppMuted(f.ProcessId, false);
        return new UndoEntry($"\"{f.AppName}\" is not muted now.", $"\"{f.AppName}\" is muted again.", () => _audio.SetAppMuted(f.ProcessId, before));
    }

    private UndoEntry AppVolume(Fix.SetAppVolume f)
    {
        var before = _audio.Read().Apps.FirstOrDefault(a => a.ProcessId == f.ProcessId)?.Volume;
        _audio.SetAppVolume(f.ProcessId, f.Volume);
        return new UndoEntry($"The volume of \"{f.AppName}\" is now {Fix.Percent(f.Volume)}.",
            before is { } b ? $"The volume of \"{f.AppName}\" is {Fix.Percent(b)} again." : "Nothing to put back.",
            () => { if (before is { } b) _audio.SetAppVolume(f.ProcessId, b); });
    }
}
