using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Tmtys.App.Services;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// The shared parts every page uses: Windows sound, the fix runner with its undo list, and Earl's voice.
/// Every change goes through <see cref="ApplyFix"/>: it saves the old value, shows an OK pop-up that says what changed,
/// and the footer shows an Undo button.
/// </summary>
public static class Shell
{
    public static WindowsAudio? Audio { get; private set; }
    public static FixRunner? Fixes { get; private set; }
    public static string? AudioError { get; private set; }

    /// <summary>Raised on the UI thread after a device or default changes (in Windows or by a fix).</summary>
    public static event Action? AudioChanged;

    /// <summary>Raised after a fix or an undo (the footer shows the newest change).</summary>
    public static event Action? UndoChanged;

    public static Action<string>? Say { get; set; }

    /// <summary>The time of the newest change this program made (fix, Fix all, undo), so the device watch does not report it as "changed by another app".</summary>
    public static DateTime LastOwnChange { get; private set; } = DateTime.MinValue;
    public static Window? Owner { get; set; }

    public static void Start()
    {
        try
        {
            Audio = new WindowsAudio();
            Fixes = new FixRunner(Audio);
            var calm = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            calm.Tick += (_, _) => { calm.Stop(); _snapshot = null; AudioChanged?.Invoke(); };
            // Windows sends several notices for one plug-in: wait until they stop, then read once.
            Audio.Changed += () => Application.Current?.Dispatcher.BeginInvoke(() => { calm.Stop(); calm.Start(); });
        }
        catch (Exception ex) when (ex is COMException or TypeInitializationException or InvalidCastException)
        {
            AudioError = ex.Message;
        }
    }

    public static void Stop() => Audio?.Dispose();

    /// <summary>The Undo list changed outside a fix (a slider drag): update the Undo bar.</summary>
    public static void NotifyUndo() => UndoChanged?.Invoke();

    public static void RaiseChanged() { _snapshot = null; AudioChanged?.Invoke(); }

    private static AudioSnapshot? _snapshot;

    /// <summary>
    /// The sound state, read once and shared by all pages, so a page switch does not ask Windows again (that was slow).
    /// A Windows device notice, a fix, an undo or Refresh reads it again.
    /// </summary>
    public static AudioSnapshot Read(bool fresh = false)
    {
        if (fresh || _snapshot == null) _snapshot = Audio!.Read();
        return _snapshot;
    }

    /// <summary>The speaker or headset the user picked for the test sounds (Headphone Test, Sound Check). Null: the Windows default.</summary>
    public static string? TestOutputId { get; set; }

    /// <summary>The device the test sounds play on: the user's pick when it is still ready, else the one Windows uses.</summary>
    public static AudioDevice? TestOutput(AudioSnapshot snap) =>
        snap.Outputs.FirstOrDefault(d => d.Id == TestOutputId && d.IsReady) ?? snap.DefaultOutput;

    /// <summary>Opens the test device for playing. The caller disposes it.</summary>
    public static NAudio.CoreAudioApi.MMDevice? OpenTestSpeaker()
    {
        if (Audio == null) return null;
        if (TestOutputId != null && Audio.ReadyDevice(TestOutputId) is { } picked) return picked;
        return Audio.DefaultDevice(Flow.Output);
    }

    /// <summary>
    /// "Play on": one button for each ready speaker or headset; the one in use for the test is marked with a check.
    /// A pick here is for the test sounds only. It does not change the Windows default.
    /// </summary>
    public static FrameworkElement OutputPicker(AudioSnapshot snap, Action picked)
    {
        var current = TestOutput(snap);
        var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 4) };
        var label = Ui.Text("Play on:", 13, muted: true, margin: new Thickness(0, 12, 8, 0));
        row.Children.Add(label);
        foreach (var d in snap.Outputs.Where(d => d.IsReady).OrderByDescending(d => d.IsDefault).ThenBy(d => d.Name))
        {
            var device = d;
            var name = (d.Id == current?.Id ? "✓ " : "") + d.Name + (d.IsDefault ? " (Windows uses it)" : "");
            row.Children.Add(Ui.Button(name, (_, _) =>
            {
                TestOutputId = device.Id;
                Services.Log.Info("Test sounds: other device picked");
                picked();
            }, main: d.Id == current?.Id, tooltip: d.Id == current?.Id
                ? "The test sounds play here now."
                : "Play the test sounds here. This does not change the device Windows uses."));
        }
        return row;
    }

    public static Border NoAudioCard() => Ui.Card(Ui.Heading("I cannot reach Windows sound"),
        Ui.Text("Windows did not let the program read the sound devices. Restart the PC and try again." +
                (AudioError != null ? $"\n\nWindows said: {AudioError}" : ""), muted: true));

    /// <summary>Does one fix after a click. OpenPage only opens a Windows page.</summary>
    /// <param name="quiet">From the tray icon: the window may be hidden, so the small corner sign says what changed instead of a pop-up.</param>
    public static void ApplyFix(Fix fix, bool quiet = false)
    {
        if (fix is Fix.OpenPage page) { OpenPage(page.Target); return; }
        if (Fixes == null) return;
        try
        {
            LastOwnChange = DateTime.UtcNow;
            var done = Fixes.Apply(fix);
            Services.Log.Info("Fix: " + fix.GetType().Name);
            RaiseChanged();
            UndoChanged?.Invoke();
            if (done != null)
            {
                if (quiet) { MuteSign.Show("DONE", done.Done + " Undo is in the window.", "PopGreenBrush", 5); return; }
                Say?.Invoke("Done. That was easy. For a normal human like me.");
                if (Owner != null) MessageDialog.Show(Owner, "Done", done.Done + "\n\nClick the blue \"Undo\" button at the bottom to put it back.");
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (quiet) { MuteSign.Show("NOT CHANGED", "Windows did not allow it.", "PopYellowBrush"); return; }
            if (Owner != null) MessageDialog.Show(Owner, "Windows did not allow the change",
                "Nothing was changed. Windows said: " + ex.Message);
        }
    }

    /// <summary>
    /// "Fix all" (Quick Check): does every one-click fix in order, then shows ONE pop-up that lists what changed.
    /// Windows pages are not opened. Each fix is saved for Undo on its own (the blue button undoes them one by one).
    /// </summary>
    /// <param name="quiet">From a corner card: the small corner sign says what changed instead of a pop-up.</param>
    public static void ApplyAll(IEnumerable<Fix> fixes, bool quiet = false)
    {
        if (Fixes == null) return;
        var done = new List<string>();
        var failed = new List<string>();
        LastOwnChange = DateTime.UtcNow;
        foreach (var fix in fixes.Where(f => f is not Fix.OpenPage).Distinct())
        {
            try
            {
                if (Fixes.Apply(fix) is { } result) done.Add("• " + result.Done);
                Services.Log.Info("Fix all: " + fix.GetType().Name);
            }
            catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException or InvalidOperationException)
            {
                failed.Add($"• {fix.Button}: Windows said: {ex.Message}");
            }
        }
        RaiseChanged();
        UndoChanged?.Invoke();
        if (done.Count + failed.Count == 0) return;
        if (quiet)
        {
            MuteSign.Show(done.Count > 0 ? "DONE" : "NOT CHANGED",
                done.Count > 0 ? string.Join("\n", done.Select(d => d.TrimStart('•', ' '))) + "\nUndo is in the window." : "Windows did not allow it.",
                done.Count > 0 ? "PopGreenBrush" : "PopYellowBrush", 5);
            return;
        }
        if (Owner == null) return;
        Say?.Invoke("All fixed. Like a normal human with normal hands. Two of them.");
        var text = (done.Count > 0 ? "Changed:\n" + string.Join("\n", done) + "\n\nClick the blue \"Undo\" button to put the changes back, one at a time." : "") +
                   (failed.Count > 0 ? (done.Count > 0 ? "\n\n" : "") + "Windows did not allow:\n" + string.Join("\n", failed) : "");
        MessageDialog.Show(Owner, done.Count > 0 ? "Done" : "Windows did not allow the change", text);
    }

    public static void UndoLast()
    {
        if (Fixes == null) return;
        try
        {
            LastOwnChange = DateTime.UtcNow;
            var undone = Fixes.UndoLast();
            Services.Log.Info("Undo");
            RaiseChanged();
            UndoChanged?.Invoke();
            if (undone != null && Owner != null) MessageDialog.Show(Owner, "Put back", undone.UndoText);
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (Owner != null) MessageDialog.Show(Owner, "Windows did not allow the change", "I could not put it back. Windows said: " + ex.Message);
        }
    }

    /// <summary>Opens a Windows settings page ("ms-settings:...") or a tab of the classic sound window ("mmsys.cpl,,1").</summary>
    public static void OpenPage(string target)
    {
        try
        {
            if (target.StartsWith("mmsys.cpl", StringComparison.OrdinalIgnoreCase))
                Process.Start(new ProcessStartInfo("control.exe", target) { UseShellExecute = true });
            else
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            if (Owner != null) MessageDialog.Show(Owner, "Windows did not open the page", ex.Message);
        }
    }
}
