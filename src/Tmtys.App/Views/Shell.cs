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
    public static Window? Owner { get; set; }

    public static void Start()
    {
        try
        {
            Audio = new WindowsAudio();
            Fixes = new FixRunner(Audio);
            var calm = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            calm.Tick += (_, _) => { calm.Stop(); AudioChanged?.Invoke(); };
            // Windows sends several notices for one plug-in: wait until they stop, then read once.
            Audio.Changed += () => Application.Current?.Dispatcher.BeginInvoke(() => { calm.Stop(); calm.Start(); });
        }
        catch (Exception ex) when (ex is COMException or TypeInitializationException or InvalidCastException)
        {
            AudioError = ex.Message;
        }
    }

    public static void Stop() => Audio?.Dispose();

    public static void RaiseChanged() => AudioChanged?.Invoke();

    public static Border NoAudioCard() => Ui.Card(Ui.Heading("Earl cannot reach Windows sound"),
        Ui.Text("Windows did not let the program read the sound devices. Restart the PC and try again." +
                (AudioError != null ? $"\n\nWindows said: {AudioError}" : ""), muted: true));

    /// <summary>Does one fix after a click. OpenPage only opens a Windows page.</summary>
    public static void ApplyFix(Fix fix)
    {
        if (fix is Fix.OpenPage page) { OpenPage(page.Target); return; }
        if (Fixes == null) return;
        try
        {
            var done = Fixes.Apply(fix);
            AudioChanged?.Invoke();
            UndoChanged?.Invoke();
            if (done != null)
            {
                Say?.Invoke("Done. That was easy. For a normal human like me.");
                if (Owner != null) MessageDialog.Show(Owner, "Done", done.Done + "\n\nClick \"Undo\" at the bottom to put it back.");
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException)
        {
            if (Owner != null) MessageDialog.Show(Owner, "Windows did not allow the change",
                "Nothing was changed. Windows said: " + ex.Message);
        }
    }

    public static void UndoLast()
    {
        if (Fixes == null) return;
        try
        {
            var undone = Fixes.UndoLast();
            AudioChanged?.Invoke();
            UndoChanged?.Invoke();
            if (undone != null && Owner != null) MessageDialog.Show(Owner, "Put back", undone.UndoText);
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException)
        {
            if (Owner != null) MessageDialog.Show(Owner, "Windows did not allow the change", "Earl could not put it back. Windows said: " + ex.Message);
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
