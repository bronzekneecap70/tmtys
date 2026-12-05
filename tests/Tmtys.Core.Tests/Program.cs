using System.Reflection;
using System.Text.RegularExpressions;
using Tmtys.Core;
using Tmtys.Core.Audio;

var tests = typeof(Tests).GetMethods(BindingFlags.Public | BindingFlags.Static);
var failed = 0;
foreach (var t in tests)
{
    try { t.Invoke(null, null); Console.WriteLine($"PASS {t.Name}"); }
    catch (TargetInvocationException e) { failed++; Console.WriteLine($"FAIL {t.Name}: {e.InnerException?.Message}"); }
}
Console.WriteLine($"{tests.Length - failed}/{tests.Length} passed");
return failed == 0 ? 0 : 1;

static class Tests
{
    static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }

    static readonly string[] Tabs = { "Quick Check", "My Devices", "Mic Test", "Headphone Test", "Fix My Problem", "App Volumes", "Setups", "Settings" };

    public static void EarlHasAllThreeCatchphrases()
    {
        Check(EarlQuotes.Catchphrases.Count == 3, "three catchphrases");
        foreach (var c in EarlQuotes.Catchphrases)
            Check(EarlQuotes.Idle.Contains(c), $"idle list has \"{c}\"");
    }

    public static void EarlHasAtLeastTwentySayings() => Check(EarlQuotes.Idle.Count >= 20, "at least 20 idle sayings");

    public static void EarlNeverSpeaksInTheThirdPerson()
    {
        foreach (var s in EarlQuotes.Idle.Concat(Tabs.Select(EarlQuotes.ForTab)).Concat(Enum.GetValues<Holiday>().SelectMany(Holidays.Quotes)).Concat(EarlQuotes.QuickReady).Concat(EarlQuotes.QuickNotReady))
            Check(!Regex.IsMatch(s, @"\b(Earl|EARL)\b"), $"\"{s}\" must not name Earl (he says \"I\")");
    }

    public static void EveryTabHasItsOwnLine()
    {
        foreach (var tab in Tabs)
            Check(!EarlQuotes.Catchphrases.Contains(EarlQuotes.ForTab(tab)), $"tab {tab} has its own line");
    }

    public static void NextIdleNeverRepeats()
    {
        var r = new Random(7);
        string? last = null;
        for (var i = 0; i < 500; i++)
        {
            var next = EarlQuotes.NextIdle(r, last);
            Check(next != last, "same saying two times in a row");
            last = next;
        }
    }

    public static void LightAndDarkHaveTheSameColors()
    {
        Check(Palette.Light.Keys.OrderBy(k => k).SequenceEqual(Palette.Dark.Keys.OrderBy(k => k)), "same keys in light and dark");
        Check(!Palette.Light.Keys.Intersect(Palette.Pops.Keys).Any(), "pops are separate");
    }

    public static void TextIsEasyToRead()
    {
        foreach (var dark in new[] { false, true })
        {
            var p = Palette.For(dark);
            var mode = dark ? "dark" : "light";
            foreach (var bg in new[] { "BgBrush", "SidebarBrush", "CardBrush", "InputBrush" })
            {
                Check(Palette.Contrast(p["TextBrush"], p[bg]) >= 7, $"{mode}: text on {bg}");
                Check(Palette.Contrast(p["MutedBrush"], p[bg]) >= 4.5, $"{mode}: soft text on {bg}");
            }
            Check(Palette.Contrast(p["OnAccentBrush"], p["AccentBrush"]) >= 4.5, $"{mode}: button text");
            Check(Palette.Contrast(p["OnAccentBrush"], p["AccentHoverBrush"]) >= 4.5, $"{mode}: button text on hover");
            Check(Palette.Contrast(p["OutlineBrush"], p["BubbleBrush"]) >= 7, $"{mode}: speech bubble text");
        }
    }

    static double Energy(float[] d, int ch, int channels, bool highOnly)
    {
        double e = 0;
        for (var i = 1; i < d.Length / channels; i++)
        {
            var v = highOnly ? d[i * channels + ch] - d[(i - 1) * channels + ch] : d[i * channels + ch]; // difference = more weight on highs
            e += v * v;
        }
        return e;
    }

    public static void HeadphoneTestSoundsComeFromTheirPlace()
    {
        const int rate = 48000;
        foreach (var d in Enum.GetValues<Direction>())
        {
            var s = Directions.Make(d, rate, 2);
            Check(s.Length > rate && s.All(v => Math.Abs(v) <= 0.201f), $"{d}: length and soft level");
            Check(Directions.Names.ContainsKey(d), $"{d}: has a name");
        }
        var left = Directions.Make(Direction.Left, rate, 2);
        Check(Energy(left, 0, 2, false) > 4 * Energy(left, 1, 2, false), "left is louder in the left ear");
        var right = Directions.Make(Direction.Right, rate, 2);
        Check(Energy(right, 1, 2, false) > 4 * Energy(right, 0, 2, false), "right is louder in the right ear");
        double Bright(Direction d) { var x = Directions.Make(d, rate, 2); return Energy(x, 0, 2, true) / Energy(x, 0, 2, false); }
        Check(Bright(Direction.Back) < Bright(Direction.Front), "behind is darker than in front");
        Check(Bright(Direction.Down) < Bright(Direction.Up), "below is darker than above");
        Check(!Directions.IsEstimate(Direction.Left) && Directions.IsEstimate(Direction.Up), "only up/down/front/back are estimates");
        Check(AppSettings.TestAmplitude(50) == 0.2f && AppSettings.TestAmplitude(100) == 0.4f && AppSettings.TestAmplitude(0) > 0, "test volume: 50% is normal, never silent");
        Check(new AppSettings().TestVolume == 50, "test volume starts at 50%");
        var chime = Directions.Chime(rate);
        Check(chime.Max(Math.Abs) <= 1.0001 && Math.Abs(chime[0]) < 0.01 && Math.Abs(chime[^1]) < 0.01, "the chime starts and ends softly (no clicks)");
    }

    public static void HolidayCostumesFollowThePcClock()
    {
        Check(Holidays.Active(new DateOnly(2026, 12, 18)) == Holiday.Christmas, "7 days before Christmas");
        Check(Holidays.Active(new DateOnly(2026, 12, 17)) == Holiday.None, "8 days before Christmas: no costume");
        Check(Holidays.Active(new DateOnly(2026, 12, 28)) == Holiday.NewYear, "between Christmas and New Year: the nearer one");
        Check(Holidays.Active(new DateOnly(2027, 1, 2)) == Holiday.NewYear && Holidays.Active(new DateOnly(2027, 1, 3)) == Holiday.None, "1 day after, then normal");
        Check(Holidays.EasterSunday(2027) == new DateOnly(2027, 3, 28), "Easter 2027");
        Check(Holidays.FourthThursdayOfNovember(2026) == new DateOnly(2026, 11, 26), "Thanksgiving 2026");
        foreach (var h in Enum.GetValues<Holiday>().Where(h => h != Holiday.None))
            Check(Holidays.Quotes(h).Count >= 3, $"{h}: has sayings");
        Check(new AppSettings().HolidayCostumes, "holiday costumes start on");
    }

    public static void MascotIsAQuarterOfTheWindowHeight()
    {
        // Earl is 60 art pixels tall. Rule 16: about 1/4 of the inner height, 180 to 300 px, whole scales only.
        foreach (var h in new[] { 560.0, 788, 1028, 1300, 1868, 2400 })
        {
            var px = MascotSize.Scale(h, 60) * 60;
            Check(px >= 180 && px <= 300, $"Earl is {px} px at {h} px height (180 to 300)");
            Check(px <= Math.Max(180, h / 4), $"Earl is not taller than 1/4 of {h} px");
        }
        Check(MascotSize.Scale(788, 60) == 3 && MascotSize.Scale(1868, 60) == 5, "small window 180 px, tall window 300 px");
    }

    public static void TabNamesAreWrittenLikeTitles()
    {
        // Sidebar tabs, sub-tabs (MainWindow.ShowPage) and the problem tabs.
        var subTabs = new[] { "Mics", "Speakers and Headsets", "Level and Recording", "Mic Level Helper", "Who Is Listening", "6 Places", "Sound Check",
            "Look", "Mute Key and Tray", "New Device Notifications", "Earl", "Logs and Reports", "About" };
        foreach (var t in Tabs.Concat(subTabs).Concat(Diagnose.Names.Values))
            Check(Titles.IsTitleCase(t), $"\"{t}\" is written like a title");
        Check(!Titles.IsTitleCase("Fix my problem") && Titles.IsTitleCase("Speakers and Headsets"), "the check itself works");
    }

    public static void TitleBarColorIsBlueGreenRed()
    {
        Check(Palette.ColorRef(0x123456) == 0x563412, "0xRRGGBB becomes 0x00BBGGRR");
        Check(Palette.ColorRef(Palette.Light["BgBrush"]) == 0xCCE6F2, "light title bar is the cream background");
    }

    public static void SettingsRoundTrip()
    {
        var path = Path.Combine(Path.GetTempPath(), "tmtys-test-" + Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            Check(AppSettings.Load(path).EffectiveTheme == ThemeMode.System, "default is Same as Windows");
            Check(AppSettings.Load(path).ShowEarl, "Earl shows by default");
            Check(new AppSettings { Theme = ThemeMode.Light, ShowEarl = false }.Save(path), "save works");
            var back = AppSettings.Load(path);
            Check(back.EffectiveTheme == ThemeMode.Light && !back.ShowEarl, "values come back");
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    public static void BrokenSettingsFileGivesDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), "tmtys-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, "{ this is not json");
            var s = AppSettings.Load(path);
            Check(!s.DarkMode && s.ShowEarl, "defaults");
        }
        finally { File.Delete(path); }
    }

    // ---------- Audio checks (fake Windows sound) ----------

    static AudioDevice Mic(string id = "mic", bool def = true, bool muted = false, float vol = 0.7f, string name = "USB Mic", DeviceState st = DeviceState.Ready, bool chat = true) =>
        new(id, name, Flow.Input, st, FormFactor.Microphone, def, chat, vol, muted);
    static AudioDevice Spk(string id = "spk", bool def = true, bool muted = false, float vol = 0.6f, string name = "Speakers", FormFactor ff = FormFactor.Speakers, bool chat = true) =>
        new(id, name, Flow.Output, DeviceState.Ready, ff, def, chat, vol, muted);
    static AudioSnapshot Snap(params AudioDevice[] d) => new(d, Array.Empty<AppSound>(), MicPrivacy.Allowed);

    static bool Has(IReadOnlyList<Finding> f, FindingLevel level, string titlePart) =>
        f.Any(x => x.Level == level && x.Title.Contains(titlePart, StringComparison.OrdinalIgnoreCase));

    public static void QuickCheckFindsProblemsAndSaysReady()
    {
        var good = new LevelStats(0.3, 0.05, 0);
        var ok = Diagnose.Quick(Snap(Mic(), Spk()), good);
        Check(Diagnose.IsReady(ok) && Has(ok, FindingLevel.Ok, "hears you"), "all good: ready");
        Check(ok.All(x => x.Level != FindingLevel.CheckYourself), "no check-yourself lines (short)");
        var muted = Diagnose.Quick(Snap(Mic(muted: true), Spk(vol: 0f)), good);
        Check(!Diagnose.IsReady(muted) && muted[0].Level == FindingLevel.Problem, "problems first, not ready");
        Check(Has(muted, FindingLevel.Problem, "muted") && Has(muted, FindingLevel.Problem, "volume is at zero"), "mic muted and sound at 0 both found");
        Check(!muted.Any(x => x.Title.Contains("hears")), "no voice line for a muted mic");
        Check(Has(Diagnose.Quick(Snap(Mic(), Spk()), new LevelStats(0.002, 0.0005, 0)), FindingLevel.Problem, "hears nothing"), "silence");
        var loud = Diagnose.Quick(Snap(Mic(vol: 0.9f), Spk()), new LevelStats(1.0, 0.4, 0.02));
        Check(loud.First(x => x.Title.Contains("too loud")).Fix is Fix.SetVolume { Volume: < 0.9f }, "too loud: fix turns the mic down");
        Check(Diagnose.IsReady(Diagnose.Quick(Snap(Mic(), Spk()), null)), "no mic level (could not listen): still works");
        var fixes = muted.Where(x => x.Fix is { } fx && fx is not Fix.OpenPage).Select(x => x.Fix!).ToList();
        Check(fixes.Count == 2 && fixes.Distinct().Count() == 2, "Fix all: two different one-click fixes (unmute mic, sound up)");
        var problems = muted.Where(x => x.Level == FindingLevel.Problem).Select(x => x.Title).ToList();
        Check(!Diagnose.IsReady(muted, problems.Take(1).ToList()), "one problem ignored, one left: not ready");
        Check(Diagnose.IsReady(muted, problems), "all problems ignored: ready");
    }

    public static void MuteKeyIsReadSafely()
    {
        Check(Hotkey.Parse("Ctrl+Alt+M") is { Modifiers: Hotkey.Ctrl | Hotkey.Alt, Key: 0x4D, Text: "Ctrl+Alt+M" }, "Ctrl+Alt+M");
        Check(Hotkey.Parse(" alt + ctrl + m ")?.Text == "Ctrl+Alt+M", "any order, any case");
        Check(Hotkey.Parse("F13") is { Modifiers: 0, Key: 0x7C } && Hotkey.Parse("Pause") is { Key: 0x13 }, "F13 and Pause alone are OK");
        Check(Hotkey.Parse("M") == null && Hotkey.Parse("Shift+M") == null, "a typing key alone is refused");
        Check(Hotkey.Parse("Ctrl+M+K") == null && Hotkey.Parse("Ctrl+Alt") == null && Hotkey.Parse("") == null, "bad shortcuts are refused");
        Check(new AppSettings().MuteHotkey == Hotkey.Default && new AppSettings().StayInTray, "defaults: Ctrl+Alt+M, stay in tray");
        var blip = Signal.Blip(48000, 440);
        Check(blip.Max(Math.Abs) <= 0.121f && Math.Abs(blip[0]) < 0.001 && Math.Abs(blip[^1]) < 0.01, "mute sound is soft, no clicks");
    }

    public static void NewDeviceIsAskedOnlyTheFirstTime()
    {
        var seen = new List<string> { "mic", "spk" };
        var head = Spk(id: "hs", def: false, name: "Headset Earphone", ff: FormFactor.Headset, chat: false);
        var headMic = Mic(id: "hsmic", def: false, name: "Headset Microphone", chat: false);
        var now = Snap(Mic(), Spk(), head, headMic);
        var ask = NewDevices.Find(now, seen);
        Check(ask.Count == 2 && ask[0].Id == "hs" && NewDevices.Title(ask) == "New headset", "plugged-in headset: one card, speaker part first");
        seen.AddRange(NewDevices.Unseen(now, seen).Select(d => d.Id));
        Check(NewDevices.Find(now, seen).Count == 0, "plugged in again: not asked again");
        Check(NewDevices.Find(Snap(Mic(), Spk(def: false), Spk(id: "new", def: true)), new[] { "mic", "spk" }).Count == 0, "Windows already uses the new one: no card");
        Check(NewDevices.Find(Snap(Mic(), Spk(), Mic(id: "off", def: false, st: DeviceState.TurnedOff)), new[] { "mic", "spk" }).Count == 0, "a turned-off device: no card");
        Check(NewDevices.Title(new[] { Mic(id: "m2", def: false) }) == "New mic", "title for one mic");
        var before = NewDevices.ReadyIds(Snap(Mic(), Spk()));
        Check(NewDevices.FindPluggedIn(before, now).Count == 2 && NewDevices.FindPluggedIn(NewDevices.ReadyIds(now), now).Count == 0, "every-time mode: plugged in again is asked, no change is not");
        var unplugged = Snap(Mic(), Spk(def: true), Spk(id: "hs2", def: false, ff: FormFactor.Headset) with { State = DeviceState.Unplugged });
        Check(NewDevices.MovedAfterUnplug("hs2", unplugged, Flow.Output)?.Id == "spk", "headset unplugged: note says Windows uses the speakers now");
        Check(NewDevices.MovedAfterUnplug("hs2", Snap(Mic(), Spk(def: true), Spk(id: "hs2", def: false)), Flow.Output) == null, "user picked another device (old one still there): no note");
    }

    public static void SoundChangedByAnotherAppIsFound()
    {
        var before = NewDevices.ReadyIds(Snap(Mic(), Spk(), Spk(id: "hs", def: false)));
        var moved = Snap(Mic(), Spk(def: false), Spk(id: "hs", def: true));
        var change = NewDevices.ChangedByOther("spk", before, moved, Flow.Output);
        Check(change is { } c && c.Old.Id == "spk" && c.New.Id == "hs", "Windows or a game moved the sound: old and new device");
        Check(NewDevices.ChangedByOther("spk", before, Snap(Mic(), Spk()), Flow.Output) == null, "no change: no card");
        Check(NewDevices.ChangedByOther("spk", NewDevices.ReadyIds(Snap(Mic(), Spk())), moved, Flow.Output) == null, "a new plug-in: the new device card handles it");
        var unplugged = Snap(Mic(), Spk(def: false) with { State = DeviceState.Unplugged }, Spk(id: "hs", def: true));
        Check(NewDevices.ChangedByOther("spk", before, unplugged, Flow.Output) == null, "an unplug: the unplug note handles it");
        Check(NewDevices.ChangedByOther("spk", before, moved, Flow.Input) == null, "the mic did not change");
        Check(new AppSettings().SoundChangedCard, "on by default");
    }

    public static void MutedMicIsFoundAndFixable()
    {
        var f = Diagnose.Run(Problem.NobodyHearsMe, Snap(Mic(muted: true), Spk()));
        Check(f[0].Level == FindingLevel.Problem && f[0].Fix is Fix.Unmute, "muted mic first, with Unmute");
    }

    public static void BlockedPrivacyOpensThePrivacyPage()
    {
        var s = Snap(Mic(), Spk()) with { MicPrivacy = MicPrivacy.Blocked };
        var f = Diagnose.Run(Problem.NobodyHearsMe, s);
        Check(f.Any(x => x.Level == FindingLevel.Problem && x.Fix is Fix.OpenPage { Target: Diagnose.PrivacyPage }), "privacy page");
    }

    public static void NoMicSaysTurnedOffOrUnplugged()
    {
        Check(Has(Diagnose.Run(Problem.NobodyHearsMe, Snap(Mic(def: false, st: DeviceState.TurnedOff), Spk())), FindingLevel.Problem, "turned off"), "turned off");
        Check(Has(Diagnose.Run(Problem.NobodyHearsMe, Snap(Mic(def: false, st: DeviceState.Unplugged), Spk())), FindingLevel.Problem, "unplugged"), "unplugged");
        Check(Has(Diagnose.Run(Problem.NobodyHearsMe, Snap(Spk())), FindingLevel.Problem, "finds no mic"), "no mic");
    }

    public static void StereoMixAsMicIsAProblemWithARealMicFix()
    {
        var f = Diagnose.Run(Problem.FriendsHearMyGame, Snap(Mic(name: "Stereo Mix"), Mic(id: "real", def: false, chat: false, name: "Headset Mic"), Spk(ff: FormFactor.Headset, name: "Headset")));
        var loop = f.First(x => x.Title.Contains("Stereo Mix"));
        Check(loop.Level == FindingLevel.Problem && loop.Fix is Fix.UseDevice { DeviceId: "real" }, "use the real mic");
        Check(Has(f, FindingLevel.Ok, "headphones"), "headset is OK for echo");
    }

    public static void SpeakersNearMicGiveEcho()
    {
        Check(Has(Diagnose.Run(Problem.Echo, Snap(Mic(), Spk())), FindingLevel.Problem, "can hear your speakers"), "speakers echo");
        Check(!Has(Diagnose.Run(Problem.Echo, Snap(Mic(), Spk(name: "Headphones (USB)", ff: FormFactor.Unknown))), FindingLevel.Problem, "can hear"), "headphones by name");
    }

    public static void MutedAppIsFoundInIHearNothing()
    {
        var s = Snap(Mic(), Spk()) with { Apps = new[] { new AppSound(42, "Game", 1f, true, false), new AppSound(7, "System sounds", 0f, true, true) } };
        var f = Diagnose.Run(Problem.IHearNothing, s);
        Check(f.Count(x => x.Fix is Fix.UnmuteApp) == 1, "one app fix (system sounds are skipped)");
    }

    public static void ChatDeviceDifferentIsFound()
    {
        var f = Diagnose.Run(Problem.NobodyHearsMe, Snap(Mic(chat: false), Mic(id: "web", def: false, name: "Webcam Mic"), Spk()));
        Check(f.Any(x => x.Fix is Fix.UseDevice { ChatOnly: true, DeviceId: "mic" }), "use for chat too");
    }

    public static void AllGoodHasNoProblems()
    {
        var s = Snap(Mic(), Spk(ff: FormFactor.Headset, name: "Headset"));
        foreach (var p in Enum.GetValues<Problem>())
            Check(!Diagnose.Run(p, s).Any(x => x.Level == FindingLevel.Problem), $"{p}: no problem on a good setup");
    }

    public static void ProblemsComeFirst()
    {
        var f = Diagnose.Run(Problem.IHearNothing, Snap(Mic(), Spk(vol: 0f)));
        Check(f[0].Level == FindingLevel.Problem && f[0].Fix is Fix.SetVolume, "zero volume first");
        var levels = f.Select(x => (int)x.Level switch { 1 => 0, 2 => 1, _ => 2 }).ToList();
        Check(levels.SequenceEqual(levels.OrderBy(x => x)), "sorted");
    }

    public static void EveryProblemHasAName() => Check(Enum.GetValues<Problem>().All(Diagnose.Names.ContainsKey), "names");

    sealed class FakeAudio : IAudioSystem
    {
        public List<AudioDevice> Devices = new();
        public List<AppSound> Apps = new();
        public Dictionary<(Flow, DeviceRole), string?> Defaults = new();
        public AudioSnapshot Read() => new(Devices.ToList(), Apps.ToList(), MicPrivacy.Allowed);
        public void SetDefault(string id, IReadOnlyCollection<DeviceRole> roles)
        {
            var flow = Devices.First(d => d.Id == id).Flow;
            foreach (var r in roles) Defaults[(flow, r)] = id;
        }
        public void SetVolume(string id, float v) => Devices = Devices.Select(d => d.Id == id ? d with { Volume = v } : d).ToList();
        public void SetMuted(string id, bool m) => Devices = Devices.Select(d => d.Id == id ? d with { Muted = m } : d).ToList();
        public void SetEnabled(string id, bool on) => Devices = Devices.Select(d => d.Id == id ? d with { State = on ? DeviceState.Ready : DeviceState.TurnedOff } : d).ToList();
        public void SetAppVolume(int pid, float v) => Apps = Apps.Select(a => a.ProcessId == pid ? a with { Volume = v } : a).ToList();
        public void SetAppMuted(int pid, bool m) => Apps = Apps.Select(a => a.ProcessId == pid ? a with { Muted = m } : a).ToList();
        public string? GetDefaultId(Flow f, DeviceRole r) => Defaults.TryGetValue((f, r), out var id) ? id : null;
    }

    public static void UseThisOneCanBeUndone()
    {
        var a = new FakeAudio { Devices = { Mic("a"), Mic("b", def: false) } };
        foreach (var r in Enum.GetValues<DeviceRole>()) a.Defaults[(Flow.Input, r)] = "a";
        var run = new FixRunner(a);
        var done = run.Apply(new Fix.UseDevice("b", Flow.Input, "B"));
        Check(done != null && Enum.GetValues<DeviceRole>().All(r => a.Defaults[(Flow.Input, r)] == "b"), "all three jobs use b");
        run.UndoLast();
        Check(Enum.GetValues<DeviceRole>().All(r => a.Defaults[(Flow.Input, r)] == "a"), "undo puts a back");
        Check(run.UndoCount == 0 && run.UndoLast() == null, "nothing left");
    }

    public static void SetupPutsEverythingBackWithOneUndo()
    {
        var a = new FakeAudio { Devices = { Mic("m1", vol: 0.5f), Mic("m2", def: false, vol: 0.3f), Spk("s1", vol: 0.4f), Spk("hs", def: false, vol: 0.9f, ff: FormFactor.Headset) } };
        foreach (var r in Enum.GetValues<DeviceRole>()) { a.Defaults[(Flow.Input, r)] = "m1"; a.Defaults[(Flow.Output, r)] = "s1"; }
        var gaming = new Setup { Name = "Gaming", MicId = "m2", MicName = "M2", MicVolume = 0.8f, SpeakerId = "hs", SpeakerName = "HS", SpeakerVolume = 0.25f };
        var run = new FixRunner(a);
        run.Apply(new Fix.UseSetup(gaming));
        Check(a.Defaults[(Flow.Input, DeviceRole.Communications)] == "m2" && a.Defaults[(Flow.Output, DeviceRole.Console)] == "hs", "setup devices on all jobs");
        Check(a.Devices.First(d => d.Id == "m2").Volume == 0.8f && a.Devices.First(d => d.Id == "hs").Volume == 0.25f, "setup volumes");
        Check(run.UndoCount == 1, "one Undo entry for the whole setup");
        run.UndoLast();
        Check(a.Defaults[(Flow.Input, DeviceRole.Console)] == "m1" && a.Defaults[(Flow.Output, DeviceRole.Communications)] == "s1"
              && a.Devices.First(d => d.Id == "hs").Volume == 0.9f, "one Undo puts devices and volumes back");
        var snap = new AudioSnapshot(new[] { Mic("m1"), Spk("s1", vol: 0.6f) }, Array.Empty<AppSound>(), MicPrivacy.Allowed);
        var saved = new Setup { Name = "Music" };
        Setups.SaveNow(saved, snap);
        Check(saved.IsSaved && Setups.IsActive(saved, snap) && Setups.Missing(saved, snap) == null, "save now: active, nothing missing");
        Check(Setups.Missing(gaming, snap) is { } m && m.Contains("M2") && m.Contains("HS"), "missing devices are named");
        Check(Setups.Defaults().Select(x => x.Name).SequenceEqual(new[] { "Gaming", "Meeting", "Music" }) && Setups.Icons.Length == 8, "3 setups, 8 icons");
    }

    public static void SoundCheckGivesPlainLines()
    {
        var left = SoundCheck.Tone(48000, 2, 1000, 0.5, 0.2f, pan: -1);
        Check(left.Where((_, i) => i % 2 == 1).All(v => Math.Abs(v) < 1e-6) && left.Max() <= 0.2f + 1e-6, "left tone: right channel silent, level not above the amplitude");
        var center = SoundCheck.Tone(48000, 2, 60, 0.5, 0.2f);
        Check(Math.Abs(center.Where((_, i) => i % 2 == 0).Max() - center.Where((_, i) => i % 2 == 1).Max()) < 1e-4, "center: both sides the same");
        Check(Math.Abs(center[0]) < 1e-6 && Math.Abs(center[^1]) < 0.01, "soft start and end (no click)");
        var all = SoundCheck.Judge(new Dictionary<Band, Heard> { [Band.Low] = Heard.Well, [Band.Middle] = Heard.Well, [Band.High] = Heard.Well },
            new[] { (Side.Left, Side.Left), (Side.Center, Side.Center), (Side.Right, Side.Right) });
        Check(all.Count == 3 && all.All(l => l.Ok && l.Tip == null), "all good: 3 OK lines (bass, highs, balance)");
        var bad = SoundCheck.Judge(new Dictionary<Band, Heard> { [Band.Low] = Heard.Nothing, [Band.Middle] = Heard.Nothing },
            new[] { (Side.Left, Side.Right), (Side.Center, Side.Center), (Side.Right, Side.Left) });
        Check(bad[0].Area == "Sound" && !bad[0].Ok, "no middle tone: first line");
        Check(bad.Any(l => l.Area == "Balance" && l.Text.Contains("swapped")), "left and right swapped");
        var patterns = new HashSet<string>();
        var random = new Random(1);
        for (var i = 0; i < 50; i++)
        {
            var rounds = SoundCheck.BalanceRounds(random);
            Check(rounds.Length == SoundCheck.BalanceCount, "five rounds");
            Check(rounds.Distinct().Count() == 3, "every side comes");
            Check(rounds.Zip(rounds.Skip(1)).All(p => p.First != p.Second), "no side twice in a row");
            patterns.Add(string.Join(",", rounds));
        }
        Check(patterns.Count > 10, "the order changes from test to test");
    }

    public static void QuickCheckSoundTestGivesOkOrProblem()
    {
        var output = new AudioDevice("o1", "Headset", Flow.Output, DeviceState.Ready, FormFactor.Headset, true, true, 0.5f, false);
        var heard = Diagnose.Hearing(output, true);
        var missed = Diagnose.Hearing(output, false);
        Check(heard.Level == FindingLevel.Ok, "heard is OK");
        Check(missed.Level == FindingLevel.Problem && missed.Fix is Fix.OpenPage, "not heard is a problem with a Windows page");
        Check(!Diagnose.IsReady(new[] { missed }), "not heard stops ready");
        Check(Diagnose.IsReady(new[] { missed }, new[] { missed.Title }), "ignored stops nothing");
    }

    public static void WhoIsListeningAddsAppsThatRecordNow()
    {
        var before = new[] { new MicUser("Discord", false, new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc), "Discord"), new MicUser("Zoom", false, null, "Zoom") };
        var merged = MicUsers.WithActive(before, new[]
        {
            new Recording("Discord", "Webcam Mic", false), new Recording("Discord", "USB Mic", true),
            new Recording("obs64", "USB Mic", true), new Recording("OBS64", "USB Mic", true),
        });
        Check(merged.Count == 3, "OBS added once");
        Check(merged[0].InUse && merged[1].InUse, "apps that record now come first");
        Check(merged.Single(u => u.Name == "Discord").InUse, "Discord in a call is in use");
        Check(merged.Single(u => u.Name == "OBS Studio").InUse, "known name for obs64");
        Check(!merged.Single(u => u.Name == "Zoom").InUse, "Zoom stays as before");
        Check(merged.Single(u => u.Name == "Discord") is { Mic: "Webcam Mic", OtherMic: true }, "Discord on two mics: the other mic is shown");
        Check(merged.Single(u => u.Name == "OBS Studio") is { Mic: "USB Mic", OtherMic: false }, "OBS on the Windows mic");
        Check(merged.Single(u => u.Name == "Zoom").Mic == null, "an app that does not record now has no mic");
    }

    public static void WhoIsListeningShowsAppNamesOnly()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Local);
        var old = now.AddMinutes(-5).ToUniversalTime().ToFileTimeUtc();
        var users = MicUsers.From(new (string, long, long)[]
        {
            ("C:#Users#someone#AppData#Local#Discord#app-1.0.9#Discord.exe", old, 0),
            ("C:#Program Files (x86)#Steam#steamwebhelper.exe", old - 1000, old),
            ("Microsoft.WindowsSoundRecorder_8wekyb3d8bbwe", 0, 0),
            ("C:#Tools#MyRecorder.exe", old - 5000, old - 100),
        });
        Check(users.Count == 3 && users[0].Name == "Discord" && users[0].InUse && users[0].HelpKey == "Discord", "in use first, friendly name, help");
        Check(users.All(u => !u.Name.Contains("someone") && !u.Name.Contains('#')), "no path or user name in the list");
        Check(users[1].Name == "Steam" && MicUsers.When(users[1], now) == "5 min ago", "last used time");
        Check(MicUsers.NameOf("Microsoft.WindowsCamera_8wekyb3d8bbwe").Name == "Windows Camera" && MicUsers.NameOf("C:#Tools#MyRecorder.exe").Name == "MyRecorder", "names");
        Check(MicUsers.Help.Keys.Order().SequenceEqual(new[] { "Discord", "Steam", "Teams", "Zoom" }), "help for Discord, Teams, Zoom, Steam");
    }

    public static void UpdateNotesArePlainText() =>
        Check(Release.Highlights("- **Who Is Listening** shows the `mic`\n* Plain").SequenceEqual(new[] { "Who Is Listening shows the mic", "Plain" }), "no ** or ` in the pop-up");

    public static void WhatsNewShowsOnlyAfterAnUpdate()
    {
        var current = WhatsNew.Notes[0].Version;
        Check(WhatsNew.LinesFor(current, null, firstStart: true).Count == 0, "no pop-up at the first start on a PC");
        Check(WhatsNew.LinesFor(current, current, firstStart: false).Count == 0, "no pop-up when it was seen");
        Check(WhatsNew.LinesFor(current, null, firstStart: false).SequenceEqual(WhatsNew.Notes[0].Lines), "from an old version: this version's lines");
        Check(WhatsNew.LinesFor(current, "1.0.0", firstStart: false).Count >= WhatsNew.Notes[0].Lines.Length, "lines of every newer version");
        Check(WhatsNew.LinesFor("0.9.0", "0.8.0", firstStart: false).Count == 0, "no lines of versions after the current one");
        Check(WhatsNew.Text(new[] { "A" }).StartsWith("• A"), "one bullet per line");
    }

    /// <summary>Each release must have its own "What's New" lines (family rule 24).</summary>
    public static void WhatsNewHasTheProgramVersion()
    {
        var dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "src", "Tmtys.App", "Tmtys.App.csproj"))) dir = Path.GetDirectoryName(dir);
        Check(dir != null, "the project file is found");
        var version = Regex.Match(File.ReadAllText(Path.Combine(dir!, "src", "Tmtys.App", "Tmtys.App.csproj")), "<Version>([^<]+)</Version>").Groups[1].Value;
        Check(WhatsNew.Notes[0].Version == version, $"\"What's New\" has lines for {version}");
    }

    public static void UpdateReadsTheReleaseSafely()
    {
        var sha = new string('a', 64);
        var json = "{\"tag_name\":\"v1.0.1\",\"html_url\":\"https://github.com/x/y/releases/tag/v1.0.1\",\"body\":\"- Fixed the mute key\\n- Faster\",\"assets\":[" +
                   "{\"name\":\"notes.txt\",\"browser_download_url\":\"https://github.com/x/y/notes.txt\"}," +
                   "{\"name\":\"TakeMeToYourSpeaker.exe\",\"size\":123,\"digest\":\"sha256:" + sha + "\",\"browser_download_url\":\"https://github.com/x/y/releases/download/v1.0.1/TakeMeToYourSpeaker.exe\"}]}";
        var r = Release.FromGitHubJson(json);
        Check(r.Version == "1.0.1" && r.Sha256 == sha && r.Size == 123 && r.ExeUrl.EndsWith("/TakeMeToYourSpeaker.exe"), "version, exe and checksum read");
        Check(Release.Highlights(r.Notes).SequenceEqual(new[] { "Fixed the mute key", "Faster" }), "short notes");
        var noDigest = Release.FromGitHubJson(json.Replace("\"digest\":\"sha256:" + sha + "\",", "").Replace("- Faster", "SHA-256: " + new string('B', 64)));
        Check(noDigest.Sha256 == new string('b', 64), "checksum from the notes when there is no digest");
        var bad = false;
        try { Release.FromGitHubJson(json.Replace("https://github.com/x/y/releases/download", "https://evil.example/x")); } catch (InvalidDataException) { bad = true; }
        Check(bad, "a download from another host is refused");
        bad = false;
        try { Release.FromGitHubJson("{oops"); } catch (InvalidDataException) { bad = true; }
        Check(bad, "damaged answer");
        Check(Release.IsNewer("1.0.1", "1.0.0") && Release.IsNewer("1.0.10", "1.0.9") && Release.IsNewer("1.0.0", "1.0.0-rc.1")
              && !Release.IsNewer("1.0.0", "1.0.0") && !Release.IsNewer("0.10.1", "1.0.0"), "version order");
    }

    public static void ChatOnlyChangesOnlyChat()
    {
        var a = new FakeAudio { Devices = { Mic("a"), Mic("b", def: false) } };
        foreach (var r in Enum.GetValues<DeviceRole>()) a.Defaults[(Flow.Input, r)] = "a";
        new FixRunner(a).Apply(new Fix.UseDevice("b", Flow.Input, "B", ChatOnly: true));
        Check(a.Defaults[(Flow.Input, DeviceRole.Communications)] == "b" && a.Defaults[(Flow.Input, DeviceRole.Console)] == "a", "chat only");
    }

    public static void TurnOffCanBeUndoneAndKeepsItsJobs()
    {
        var a = new FakeAudio { Devices = { Mic("a"), Mic("b", def: false) } };
        foreach (var r in Enum.GetValues<DeviceRole>()) a.Defaults[(Flow.Input, r)] = "a";
        var run = new FixRunner(a);
        run.Apply(new Fix.TurnOff("a", Flow.Input, "A"));
        Check(a.Devices.First(d => d.Id == "a").State == DeviceState.TurnedOff, "turned off");
        foreach (var r in Enum.GetValues<DeviceRole>()) a.Defaults[(Flow.Input, r)] = "b"; // Windows picks another mic
        run.UndoLast();
        Check(a.Devices.First(d => d.Id == "a").State == DeviceState.Ready, "on again");
        Check(Enum.GetValues<DeviceRole>().All(r => a.Defaults[(Flow.Input, r)] == "a"), "gets its old jobs back");
        run.Apply(new Fix.TurnOn("b", "B"));
        run.UndoLast();
        Check(a.Devices.First(d => d.Id == "b").State == DeviceState.TurnedOff, "turn on undo turns it off");
    }

    public static void VolumeAndMuteFixesUndo()
    {
        var a = new FakeAudio { Devices = { Spk(vol: 0.02f, muted: true) }, Apps = { new AppSound(5, "Game", 0.01f, true, false) } };
        var run = new FixRunner(a);
        run.Apply(new Fix.Unmute("spk", "Speakers"));
        run.Apply(new Fix.SetVolume("spk", "Speakers", 0.5f));
        run.Apply(new Fix.UnmuteApp(5, "Game"));
        run.Apply(new Fix.SetAppVolume(5, "Game", 1f));
        Check(a.Devices[0].Muted == false && a.Devices[0].Volume == 0.5f && !a.Apps[0].Muted && a.Apps[0].Volume == 1f, "applied");
        while (run.UndoLast() != null) { }
        Check(a.Devices[0].Muted == true && a.Devices[0].Volume == 0.02f && a.Apps[0].Muted && a.Apps[0].Volume == 0.01f, "all undone");
    }

    public static void OpenPageChangesNothing()
    {
        var run = new FixRunner(new FakeAudio());
        Check(run.Apply(new Fix.OpenPage("x", "y")) == null && run.UndoCount == 0, "no undo entry");
    }

    // ---------- Signal and mic level ----------

    public static void LevelBar()
    {
        Check(Signal.Segments(0, 18) == 0, "silence");
        Check(Signal.Segments(1, 18) == 18, "full");
        Check(Signal.Segments(0.001, 18) == 0, "-60 dB");
        var mid = Signal.Segments(0.0316, 18); // -30 dB
        Check(mid == 9, $"-30 dB is half, got {mid}");
    }

    public static void ToneGoesToOneSide()
    {
        var left = Signal.Tone(48000, 2, 0, 0.1);
        Check(left.Length == 9600, "length");
        Check(left.Where((_, i) => i % 2 == 1).All(v => v == 0), "right is silent");
        Check(left.Where((_, i) => i % 2 == 0).Max() > 0.25f, "left plays");
        Check(left[0] == 0 && Math.Abs(left[^2]) < 0.05, "fades in and out");
    }

    static LevelStats Noise(double rms) => new(rms * 1.5, rms, 0);

    public static void MicLevelVerdicts()
    {
        var quietRoom = Noise(0.0005);
        Check(MicLevel.Judge(quietRoom, new LevelStats(0.4, 0.08, 0)) == MicVerdict.Good, "good");
        Check(MicLevel.Judge(quietRoom, new LevelStats(0.02, 0.004, 0)) == MicVerdict.TooQuiet, "too quiet");
        Check(MicLevel.Judge(quietRoom, new LevelStats(1.0, 0.3, 0.02)) == MicVerdict.TooLoud, "too loud");
        Check(MicLevel.Judge(Noise(0.03), new LevelStats(0.3, 0.06, 0)) == MicVerdict.TooNoisy, "noisy");
        Check(MicLevel.SuggestedVolume(MicVerdict.TooQuiet, 0.5f) is > 0.5f, "louder");
        Check(MicLevel.SuggestedVolume(MicVerdict.TooLoud, 0.9f) is < 0.9f, "softer");
        Check(MicLevel.SuggestedVolume(MicVerdict.Good, 0.5f) == null, "no change");
    }

    public static void LevelStatsFromSamples()
    {
        var s = LevelStats.From(new float[] { 0.5f, -0.5f, 1f, 0f });
        Check(Math.Abs(s.Peak - 1) < 1e-9 && Math.Abs(s.ClippedFraction - 0.25) < 1e-9, "peak and clipping");
    }

    public static void LoopbackAndEarsByName()
    {
        Check(Mic(name: "Stereo Mix (Realtek Audio)").IsLoopback, "stereo mix");
        Check(!Mic(name: "Microphone (USB)").IsLoopback, "real mic");
        Check(Spk(name: "Speakers", ff: FormFactor.Headphones).IsOnEars, "form factor");
    }

    // ---------- Reports ----------

    static string Json(object o) => System.Text.Json.JsonSerializer.Serialize(o);

    public static void ReportsCarryTheAppNameAndOnlyTheText()
    {
        var (path, body) = Reports.Bug("No beep", "The left side is silent.", "0.2.0");
        var json = Json(body);
        Check(path == "/report" && json.Contains("TMTYS") && json.Contains("Take Me To Your Speaker 0.2.0") && json.Contains("left side"), "bug body");
        var (ipath, ibody) = Reports.Feature("Bass boost", "Please add a bass boost.", "0.2.0");
        var ijson = Json(ibody);
        Check(ipath == "/idea" && ijson.Contains("TMTYS: Bass boost") && ijson.Contains("tmtys 0.2.0"), "idea body");
        Check(!json.Contains(Environment.UserName) || Environment.UserName.Length < 3, "no user name");
        Check(!json.Contains(Environment.MachineName), "no PC name");
    }

    public static void ReportsNeedEnoughText()
    {
        Check(Reports.Problem("ab", "long enough text") != null, "short title");
        Check(Reports.Problem("Title", "short") != null, "short text");
        Check(Reports.Problem("Title", "long enough text") == null, "ok");
        Check(Reports.Clean("a\u0001b", 10) == "ab", "control characters removed");
        Check(Reports.Clean(new string('x', 200), 80).Length == 80, "cut to max");
    }

    // ---------- Theme ----------

    public static void ThemeChoices()
    {
        var s = new AppSettings();
        Check(s.IsDark(true) && !s.IsDark(false), "Same as Windows follows Windows");
        s.Theme = ThemeMode.Light; Check(!s.IsDark(true), "light stays light");
        s.Theme = ThemeMode.Dark; Check(s.IsDark(false), "dark stays dark");
        Check(AppSettings.Next(ThemeMode.System) == ThemeMode.Light && AppSettings.Next(ThemeMode.Light) == ThemeMode.Dark && AppSettings.Next(ThemeMode.Dark) == ThemeMode.System, "cycle");
    }

    public static void OldDarkModeFileKeepsDark()
    {
        var path = Path.Combine(Path.GetTempPath(), "tmtys-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, "{ \"DarkMode\": true, \"ShowEarl\": true }");
            Check(AppSettings.Load(path).EffectiveTheme == ThemeMode.Dark, "old dark choice kept");
            File.WriteAllText(path, "{ \"Theme\": \"Light\" }");
            Check(AppSettings.Load(path).EffectiveTheme == ThemeMode.Light, "theme as a word");
        }
        finally { File.Delete(path); }
    }

    public static void AlienHintsAreAlwaysCorrected()
    {
        var hint = new Regex(@"planet|spaceship|alien|UFO|where I come from|launch|pre-flight|Houston", RegexOptions.IgnoreCase);
        var fix = new Regex(@"I mean|Ohio|food truck|freckle|Plan!|normal", RegexOptions.IgnoreCase);
        foreach (var s in EarlQuotes.Idle.Concat(Tabs.Select(EarlQuotes.ForTab)))
            if (hint.IsMatch(s)) Check(fix.IsMatch(s), $"\"{s}\" lets it slip but does not correct it");
    }
}
