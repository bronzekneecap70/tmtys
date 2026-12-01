using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Tmtys.Core.Audio;
using Tmtys.App.Views;
using Forms = System.Windows.Forms;

namespace Tmtys.App.Services;

/// <summary>
/// The tray icon. Left click opens the window. Right click opens a themed menu: mute the mic, pick the mic,
/// pick the speaker or headset, open, quit. The icon gets a red dot while the mic is muted.
/// </summary>
public sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon = new();
    private readonly Window _window;
    private readonly Action _quit;
    private readonly Icon _normal;
    private readonly Icon _muted;
    private ContextMenu? _menu;

    public Tray(Window window, Action quit)
    {
        _window = window;
        _quit = quit;
        _normal = LoadIcon();
        _muted = WithRedDot(_normal);
        _icon.Icon = _normal;
        _icon.Text = "Take Me To Your Speaker";
        _icon.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) Open();
            else if (e.Button == Forms.MouseButtons.Right) ShowMenu();
        };
        _icon.Visible = true;
        MuteKey.Changed += SetMuted;
        Shell.AudioChanged += Refresh;
        Refresh();
    }

    /// <summary>The one-time note when the window first goes to the tray.</summary>
    public void Note(string title, string text) => _icon.ShowBalloonTip(5000, title, text, Forms.ToolTipIcon.None);

    public void Open()
    {
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void Refresh() => SetMuted(MuteKey.IsMuted() == true);

    private void SetMuted(bool muted)
    {
        _icon.Icon = muted ? _muted : _normal;
        // The tooltip has a 63 character limit. No device names: they can be long.
        _icon.Text = muted ? "Take Me To Your Speaker: mic muted" : "Take Me To Your Speaker";
    }

    private void ShowMenu()
    {
        if (_menu != null) _menu.IsOpen = false;
        var muted = MuteKey.IsMuted();
        var menu = new ContextMenu { Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        var mute = Item(muted == true ? "Unmute the mic" : "Mute the mic", MuteKey.Toggle);
        mute.InputGestureText = MuteKey.Current?.Text ?? "";
        mute.IsEnabled = muted != null;
        menu.Items.Add(mute);
        menu.Items.Add(new Separator());
        if (Shell.Audio != null)
        {
            var snap = Shell.Read(fresh: true);
            menu.Items.Add(Devices("Mic", snap.Inputs, Flow.Input));
            menu.Items.Add(Devices("Speaker or headset", snap.Outputs, Flow.Output));
            menu.Items.Add(SetupMenu(snap));
            menu.Items.Add(new Separator());
        }
        menu.Items.Add(Item("Open Take Me To Your Speaker", Open));
        menu.Items.Add(Item("Quit", _quit));
        _menu = menu;
        // The menu closes when the user clicks somewhere else only if it has the focus (the window can be hidden).
        menu.Opened += (_, _) =>
        {
            if (PresentationSource.FromVisual(menu) is HwndSource popup) SetForegroundWindow(popup.Handle);
            menu.Focus();
        };
        menu.IsOpen = true;
    }

    private static MenuItem Devices(string header, IEnumerable<AudioDevice> devices, Flow flow)
    {
        var item = new MenuItem { Header = header };
        var ready = devices.Where(d => d.IsReady).OrderBy(d => d.Name).ToList();
        if (ready.Count == 0) item.Items.Add(new MenuItem { Header = "None found", IsEnabled = false });
        foreach (var d in ready)
        {
            var device = d;
            var choice = Item(d.Name, () => Shell.ApplyFix(new Fix.UseDevice(device.Id, flow, device.Name), quiet: true));
            choice.IsChecked = d.IsDefault;
            choice.IsEnabled = !d.IsDefault;
            item.Items.Add(choice);
        }
        return item;
    }

    private static MenuItem SetupMenu(AudioSnapshot snap)
    {
        var item = new MenuItem { Header = "Setups" };
        foreach (var setup in App.Settings.Setups)
        {
            var s = setup;
            var choice = Item(setup.Name, () => SetupsView.Use(s, quiet: true));
            choice.Icon = null;
            choice.IsChecked = Setups.IsActive(setup, snap);
            choice.IsEnabled = setup.IsSaved && Setups.Missing(setup, snap) == null && !choice.IsChecked;
            if (!setup.IsSaved) choice.Header = setup.Name + " (not saved)";
            item.Items.Add(choice);
        }
        return item;
    }

    private static MenuItem Item(string header, Action click)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => click();
        return item;
    }

    private static Icon LoadIcon()
    {
        var info = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
        using var stream = info.Stream;
        return new Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    /// <summary>The same icon with a red dot in the bottom-right corner (and a light edge so it shows on dark and light task bars).</summary>
    private static Icon WithRedDot(Icon icon)
    {
        using var bitmap = icon.ToBitmap();
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var d = bitmap.Width / 2f;
            var r = new RectangleF(bitmap.Width - d - 0.5f, bitmap.Height - d - 0.5f, d, d);
            using var fill = new SolidBrush(System.Drawing.Color.FromArgb(0xE8, 0x46, 0x3A));
            using var edge = new System.Drawing.Pen(System.Drawing.Color.FromArgb(0xF2, 0xE6, 0xCC), 1.5f);
            g.FillEllipse(fill, r);
            g.DrawEllipse(edge, r);
        }
        var handle = bitmap.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }

    public void Dispose()
    {
        MuteKey.Changed -= SetMuted;
        Shell.AudioChanged -= Refresh;
        _icon.Visible = false;
        _icon.Dispose();
        _normal.Dispose();
        _muted.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
