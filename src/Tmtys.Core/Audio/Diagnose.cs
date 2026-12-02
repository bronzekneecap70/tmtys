namespace Tmtys.Core.Audio;

public enum Problem { NobodyHearsMe, IHearNothing, TooQuiet, Echo, FriendsHearMyGame }

/// <summary>OK = this is fine. Problem = Earl found a cause. CheckYourself = Earl cannot see this, the user must look.</summary>
public enum FindingLevel { Ok, Problem, CheckYourself }

/// <summary>One result line: what Earl checked, what he found, and an optional one-click fix.</summary>
public sealed record Finding(FindingLevel Level, string Title, string Text, Fix? Fix = null);

/// <summary>
/// The "Fix My Problem" checks. Pure logic on one <see cref="AudioSnapshot"/>, so it is fully tested.
/// Problems come first, then things to check yourself, then the OK lines.
/// </summary>
public static class Diagnose
{
    public const float LowVolume = 0.05f;
    public const float QuietVolume = 0.4f;
    public const float GoodOutputVolume = 0.5f;
    public const float GoodMicVolume = 0.8f;

    public const string PrivacyPage = "ms-settings:privacy-microphone";
    public const string SoundPage = "ms-settings:sound";
    public const string RecordingTab = "mmsys.cpl,,1";
    public const string PlaybackTab = "mmsys.cpl,,0";

    public static readonly IReadOnlyDictionary<Problem, string> Names = new Dictionary<Problem, string>
    {
        [Problem.NobodyHearsMe] = "Nobody Hears Me",
        [Problem.IHearNothing] = "I Hear Nothing",
        [Problem.TooQuiet] = "Too Quiet",
        [Problem.Echo] = "Echo",
        [Problem.FriendsHearMyGame] = "Friends Hear My Game",
    };

    public static IReadOnlyList<Finding> Run(Problem problem, AudioSnapshot s)
    {
        var list = problem switch
        {
            Problem.NobodyHearsMe => NobodyHearsMe(s),
            Problem.IHearNothing => IHearNothing(s),
            Problem.TooQuiet => TooQuiet(s),
            Problem.Echo => Echo(s),
            Problem.FriendsHearMyGame => FriendsHearMyGame(s),
            _ => throw new ArgumentOutOfRangeException(nameof(problem)),
        };
        return list.OrderBy(f => f.Level switch { FindingLevel.Problem => 0, FindingLevel.CheckYourself => 1, _ => 2 }).ToList();
    }

    // ---------- Quick Check ----------

    /// <summary>
    /// Quick Check: one button before a game or a call. The Windows checks for mic and sound in one list,
    /// plus the 3-second mic level (<paramref name="voice"/>; null when the mic could not listen).
    /// No "check yourself" lines: it stays short. Ready = no problem found.
    /// </summary>
    public static IReadOnlyList<Finding> Quick(AudioSnapshot s, LevelStats? voice)
    {
        var f = new List<Finding>();
        Privacy(s, f);
        f.RemoveAll(x => x.Level == FindingLevel.CheckYourself);
        var mic = MicBasics(s, f);
        if (mic != null)
        {
            if (mic.IsLoopback) f.Add(LoopbackMic(s, mic));
            ChatMic(s, mic, f);
            if (voice != null && !mic.IsLoopback && mic.Muted != true) f.Add(Voice(mic, voice));
        }
        var output = OutputBasics(s, f);
        if (output != null)
        {
            Apps(s, f, quiet: false);
            ChatOutput(s, output, f);
        }
        return f.OrderBy(x => x.Level == FindingLevel.Problem ? 0 : 1).ToList();
    }

    public static bool IsReady(IEnumerable<Finding> findings) => IsReady(findings, Array.Empty<string>());

    /// <summary>Ready when every problem is fixed or the user chose to ignore it (Quick Check "Ignore" button).</summary>
    public static bool IsReady(IEnumerable<Finding> findings, IReadOnlyCollection<string> ignored) =>
        findings.All(x => x.Level != FindingLevel.Problem || ignored.Contains(x.Title));

    public const string HeardTitle = "You hear the test sound";
    public const string NotHeardTitle = "You did not hear the test sound";

    /// <summary>The Quick Check sound test: a short chime plays on the device Windows uses, and the user says if they heard it.</summary>
    public static Finding Hearing(AudioDevice output, bool heard) => heard
        ? new Finding(FindingLevel.Ok, HeardTitle, $"It played on \"{output.Name}\".")
        : new Finding(FindingLevel.Problem, NotHeardTitle,
            $"It played on \"{output.Name}\". If that is not your headset, pick yours in My Devices. Else check the plug and the volume, or go to Fix My Problem > I Hear Nothing.",
            new Fix.OpenPage("ms-settings:sound", "Open Windows sound settings"));

    /// <summary>The 3-second level: the user says something. Silence, too quiet, too loud, or good.</summary>
    public static Finding Voice(AudioDevice mic, LevelStats voice)
    {
        var volume = mic.Volume ?? 1f;
        if (voice.Peak < 0.01)
            return new Finding(FindingLevel.Problem, "Your mic hears nothing",
                $"\"{mic.Name}\" sent silence. Check the mute switch on your headset, and that the mic is plugged in.");
        if (voice.ClippedFraction > 0.005 || voice.Peak >= 0.995)
            return new Finding(FindingLevel.Problem, "Your mic is too loud", "Your voice clips (sounds broken). Turn the mic volume down a bit.",
                volume > 0.2f ? new Fix.SetVolume(mic.Id, mic.Name, Math.Max(0.1f, volume - 0.2f)) : null);
        if (Signal.ToDb(voice.Rms) < -48)
            return new Finding(FindingLevel.Problem, "Your mic is quiet", "Friends may hear you too quietly. Move the mic closer, or turn it up.",
                volume < 0.95f ? new Fix.SetVolume(mic.Id, mic.Name, Math.Min(1f, volume + 0.2f)) : null);
        return new Finding(FindingLevel.Ok, "Your mic hears you", "The level is good.");
    }

    // ---------- Nobody Hears Me ----------

    private static List<Finding> NobodyHearsMe(AudioSnapshot s)
    {
        var f = new List<Finding>();
        Privacy(s, f);
        var mic = MicBasics(s, f);
        if (mic != null)
        {
            if (mic.IsLoopback) f.Add(LoopbackMic(s, mic));
            ChatMic(s, mic, f);
        }
        f.Add(new Finding(FindingLevel.CheckYourself, "The mic in your chat app",
            "Discord, Teams and games can pick their own mic. In the app's voice settings, pick the same mic, or \"Default\"."));
        f.Add(new Finding(FindingLevel.CheckYourself, "A mute button on your headset",
            "Many headsets have a mute button or switch on the cable or the ear cup. Some show a red light when muted."));
        return f;
    }

    // ---------- I Hear Nothing ----------

    private static List<Finding> IHearNothing(AudioSnapshot s)
    {
        var f = new List<Finding>();
        var output = OutputBasics(s, f);
        if (output != null)
        {
            Apps(s, f, quiet: false);
            if (s.Outputs.Count(d => d.IsReady) > 1)
                f.Add(new Finding(FindingLevel.CheckYourself, "Sound goes to one device",
                    $"Windows sends sound to \"{output.Name}\". If you listen on a different device, go to My Devices and click \"Use this one\" on it."));
            ChatOutput(s, output, f);
        }
        f.Add(new Finding(FindingLevel.CheckYourself, "The volume on your speakers or headset",
            "Many speakers and headsets have their own volume wheel or power switch. Turn it up and make sure it is on."));
        return f;
    }

    // ---------- Too Quiet ----------

    private static List<Finding> TooQuiet(AudioSnapshot s)
    {
        var f = new List<Finding>();
        var output = s.DefaultOutput;
        if (output == null) f.Add(NoDevice(s, Flow.Output));
        else if (output.Muted == true) f.Add(MutedDevice(output));
        else if (output.Volume is { } v && v < QuietVolume)
            f.Add(new Finding(FindingLevel.Problem, "Your speaker volume is low",
                $"\"{output.Name}\" is at {Fix.Percent(v)}.", new Fix.SetVolume(output.Id, output.Name, 0.8f)));
        else f.Add(new Finding(FindingLevel.Ok, "Speaker volume", output.Volume is { } ov ? $"\"{output.Name}\" is at {Fix.Percent(ov)}." : $"\"{output.Name}\" is on."));

        if (output != null) Apps(s, f, quiet: true);

        var mic = s.DefaultInput;
        if (mic?.Volume is { } mv && mic.Muted != true)
        {
            if (mv < 0.5f)
                f.Add(new Finding(FindingLevel.Problem, "Your mic volume is low",
                    $"\"{mic.Name}\" is at {Fix.Percent(mv)}. Friends may hear you too quietly.", new Fix.SetVolume(mic.Id, mic.Name, GoodMicVolume)));
            else f.Add(new Finding(FindingLevel.Ok, "Mic volume", $"\"{mic.Name}\" is at {Fix.Percent(mv)}."));
        }
        f.Add(new Finding(FindingLevel.CheckYourself, "Test your mic level",
            "Go to Mic Test and use the Mic Level Helper. It tells you if friends hear you too quietly."));
        return f;
    }

    // ---------- Echo ----------

    private static List<Finding> Echo(AudioSnapshot s)
    {
        var f = new List<Finding>();
        SpeakersNearMic(s, f, "Your friends may hear themselves (an echo), because your mic hears your speakers.");
        f.Add(new Finding(FindingLevel.CheckYourself, "\"Listen to this device\"",
            "If you hear your own voice, this Windows option may be on. Open the Recording tab, double-click your mic, open \"Listen\", and remove the tick.",
            new Fix.OpenPage(RecordingTab, "Open the Recording tab")));
        f.Add(new Finding(FindingLevel.CheckYourself, "Two apps with voice chat",
            "If two apps (for example Discord and a game) both send your voice, friends can hear you two times. Use voice chat in one app only."));
        return f;
    }

    // ---------- Friends Hear My Game ----------

    private static List<Finding> FriendsHearMyGame(AudioSnapshot s)
    {
        var f = new List<Finding>();
        var mic = s.DefaultInput;
        if (mic == null) f.Add(NoDevice(s, Flow.Input));
        else if (mic.IsLoopback) f.Add(LoopbackMic(s, mic));
        else f.Add(new Finding(FindingLevel.Ok, "Your mic is a real mic", $"Windows uses \"{mic.Name}\". It is not a \"Stereo Mix\" device."));
        SpeakersNearMic(s, f, "Your mic can hear your speakers, so friends hear your game.");
        f.Add(new Finding(FindingLevel.CheckYourself, "\"Listen to this device\" and stream apps",
            "Some apps (for example streaming apps) send your PC sound into your mic. Close them, or turn off their \"desktop audio\" option.",
            new Fix.OpenPage(RecordingTab, "Open the Recording tab")));
        return f;
    }

    // ---------- Shared checks ----------

    private static void Privacy(AudioSnapshot s, List<Finding> f)
    {
        if (s.MicPrivacy == MicPrivacy.Blocked)
            f.Add(new Finding(FindingLevel.Problem, "Windows blocks your mic",
                "The Windows privacy setting stops apps from using your mic. Turn on \"Microphone access\" and \"Let desktop apps access your microphone\".",
                new Fix.OpenPage(PrivacyPage, "Open the privacy page")));
        else if (s.MicPrivacy == MicPrivacy.Allowed)
            f.Add(new Finding(FindingLevel.Ok, "Windows lets apps use the mic", "The privacy setting allows the mic."));
        else
            f.Add(new Finding(FindingLevel.CheckYourself, "The Windows mic privacy setting",
                "I could not read it. Make sure \"Microphone access\" is on.", new Fix.OpenPage(PrivacyPage, "Open the privacy page")));
    }

    /// <summary>Default mic exists, is not muted, volume not 0. Returns the mic, or null when there is no usable mic.</summary>
    private static AudioDevice? MicBasics(AudioSnapshot s, List<Finding> f)
    {
        var mic = s.DefaultInput;
        if (mic == null) { f.Add(NoDevice(s, Flow.Input)); return null; }
        f.Add(new Finding(FindingLevel.Ok, "Windows has a mic", $"Windows uses \"{mic.Name}\"."));
        if (mic.Muted == true) f.Add(MutedDevice(mic));
        else if (mic.Volume is { } v && v < LowVolume)
            f.Add(new Finding(FindingLevel.Problem, "Your mic volume is at zero", $"\"{mic.Name}\" is at {Fix.Percent(v)}.",
                new Fix.SetVolume(mic.Id, mic.Name, GoodMicVolume)));
        else f.Add(new Finding(FindingLevel.Ok, "Mic is on", mic.Volume is { } mv ? $"Not muted, volume {Fix.Percent(mv)}." : "Not muted."));
        return mic;
    }

    private static AudioDevice? OutputBasics(AudioSnapshot s, List<Finding> f)
    {
        var output = s.DefaultOutput;
        if (output == null) { f.Add(NoDevice(s, Flow.Output)); return null; }
        f.Add(new Finding(FindingLevel.Ok, "Windows has a speaker or headset", $"Windows uses \"{output.Name}\"."));
        if (output.Muted == true) f.Add(MutedDevice(output));
        else if (output.Volume is { } v && v < LowVolume)
            f.Add(new Finding(FindingLevel.Problem, "Your volume is at zero", $"\"{output.Name}\" is at {Fix.Percent(v)}.",
                new Fix.SetVolume(output.Id, output.Name, GoodOutputVolume)));
        else f.Add(new Finding(FindingLevel.Ok, "Sound is on", output.Volume is { } ov ? $"Not muted, volume {Fix.Percent(ov)}." : "Not muted."));
        return output;
    }

    private static void Apps(AudioSnapshot s, List<Finding> f, bool quiet)
    {
        var any = false;
        foreach (var app in s.Apps.Where(a => !a.IsSystemSounds))
        {
            if (app.Muted)
            {
                f.Add(new Finding(FindingLevel.Problem, $"\"{app.Name}\" is muted", "This app is muted in the Windows volume mixer.",
                    new Fix.UnmuteApp(app.ProcessId, app.Name)));
                any = true;
            }
            else if (app.Volume < (quiet ? QuietVolume : LowVolume))
            {
                f.Add(new Finding(FindingLevel.Problem, $"\"{app.Name}\" is very quiet", $"This app is at {Fix.Percent(app.Volume)} in the Windows volume mixer.",
                    new Fix.SetAppVolume(app.ProcessId, app.Name, 1f)));
                any = true;
            }
        }
        if (!any) f.Add(new Finding(FindingLevel.Ok, "App Volumes", s.Apps.Count == 0
            ? "No app plays sound now. Start the app, then check again."
            : "No app is muted or very quiet."));
    }

    private static void ChatMic(AudioSnapshot s, AudioDevice mic, List<Finding> f)
    {
        var chat = s.Inputs.FirstOrDefault(d => d.IsDefaultForChat && d.IsReady);
        if (chat != null && chat.Id != mic.Id)
            f.Add(new Finding(FindingLevel.Problem, "Chat apps use a different mic",
                $"Windows gives chat apps \"{chat.Name}\", not \"{mic.Name}\".", new Fix.UseDevice(mic.Id, Flow.Input, mic.Name, ChatOnly: true)));
    }

    private static void ChatOutput(AudioSnapshot s, AudioDevice output, List<Finding> f)
    {
        var chat = s.Outputs.FirstOrDefault(d => d.IsDefaultForChat && d.IsReady);
        if (chat != null && chat.Id != output.Id)
            f.Add(new Finding(FindingLevel.Problem, "Chat apps use a different speaker or headset",
                $"Windows sends chat sound to \"{chat.Name}\", not \"{output.Name}\".", new Fix.UseDevice(output.Id, Flow.Output, output.Name, ChatOnly: true)));
    }

    private static Finding LoopbackMic(AudioSnapshot s, AudioDevice mic)
    {
        var real = s.Inputs.FirstOrDefault(d => d.IsReady && !d.IsLoopback);
        return new Finding(FindingLevel.Problem, $"Windows uses \"{mic.Name}\" as your mic",
            "This is not a real mic. It records your PC sound, so friends hear your game and not your voice." +
            (real != null ? $" Use \"{real.Name}\" instead." : " Plug in a mic or headset."),
            real != null ? new Fix.UseDevice(real.Id, Flow.Input, real.Name) : null);
    }

    private static void SpeakersNearMic(AudioSnapshot s, List<Finding> f, string why)
    {
        var output = s.DefaultOutput;
        var mic = s.DefaultInput;
        if (output == null) return;
        if (output.IsOnEars)
            f.Add(new Finding(FindingLevel.Ok, "You use headphones", $"\"{output.Name}\" is on your ears, so your mic cannot hear it."));
        else if (mic != null)
            f.Add(new Finding(FindingLevel.Problem, "Your mic can hear your speakers",
                why + " Use headphones or a headset, or turn your speakers down and move the mic away from them."));
    }

    private static Finding NoDevice(AudioSnapshot s, Flow flow)
    {
        var kind = flow == Flow.Input ? "mic" : "speaker or headset";
        var off = s.Devices.Where(d => d.Flow == flow && !d.IsReady).ToList();
        var page = new Fix.OpenPage(flow == Flow.Input ? RecordingTab : PlaybackTab, "Open Windows sound devices");
        if (off.FirstOrDefault(d => d.State == DeviceState.TurnedOff) is { } disabled)
            return new Finding(FindingLevel.Problem, $"Your {kind} is turned off in Windows",
                $"\"{disabled.Name}\" is turned off. Click Turn on. You can undo it.", new Fix.TurnOn(disabled.Id, disabled.Name));
        if (off.FirstOrDefault(d => d.State == DeviceState.Unplugged) is { } unplugged)
            return new Finding(FindingLevel.Problem, $"Your {kind} is unplugged",
                $"Windows sees \"{unplugged.Name}\", but nothing is plugged in. Plug it in firmly, or try another port.");
        return new Finding(FindingLevel.Problem, $"Windows finds no {kind}",
            $"Plug in your {kind}. If it is plugged in, try another USB port or cable.", page);
    }

    private static Finding MutedDevice(AudioDevice d) =>
        new(FindingLevel.Problem, $"\"{d.Name}\" is muted", d.Flow == Flow.Input ? "Windows mutes your mic." : "Windows mutes your sound.",
            new Fix.Unmute(d.Id, d.Name));
}
