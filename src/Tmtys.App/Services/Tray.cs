using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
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
    private readonly Forms.ContextMenuStrip _menu = new() { ShowImageMargin = false, ShowCheckMargin = true };
    private readonly Window _window;
    private readonly Action _quit;
    private readonly Icon _normal;
    private readonly Icon _muted;

    public Tray(Window window, Action quit)
    {
        _window = window;
        _quit = quit;
        _normal = LoadIcon();
        _muted = WithRedDot(_normal);
        _icon.Icon = _normal;
        _icon.Text = "Take Me To Your Speaker";
        // The standard Windows tray menu: Windows opens it on a right click and closes it on a click outside.
        // The items are made new each time it opens, so they always show the devices of this moment.
        _menu.Items.Add("…"); // an empty menu does not open: Opening replaces this item
        _menu.Opening += (_, _) => Fill();
        _icon.ContextMenuStrip = _menu;
        // Left click only opens the window. The right click is for the menu only.
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Open(); };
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

    private void Fill()
    {
        Theme();
        foreach (var old in _menu.Items.Cast<Forms.ToolStripItem>().ToList()) old.Dispose();
        _menu.Items.Clear();
        var muted = MuteKey.IsMuted();
        var mute = Item(muted == true ? "Unmute the mic" : "Mute the mic", MuteKey.Toggle);
        mute.ShortcutKeyDisplayString = MuteKey.Current?.Text ?? "";
        mute.Enabled = muted != null;
        _menu.Items.Add(mute);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        if (Shell.Audio != null)
        {
            var snap = Shell.Read(fresh: true);
            _menu.Items.Add(Devices("Mic", snap.Inputs, Flow.Input));
            _menu.Items.Add(Devices("Speaker or headset", snap.Outputs, Flow.Output));
            _menu.Items.Add(SetupMenu(snap));
            _menu.Items.Add(new Forms.ToolStripSeparator());
        }
        _menu.Items.Add(Item("Open Take Me To Your Speaker", Open));
        // Quit after the menu has closed: the menu is disposed on the way out.
        _menu.Items.Add(Item("Quit", () => _window.Dispatcher.BeginInvoke(_quit)));
    }

    private Forms.ToolStripMenuItem Devices(string header, IEnumerable<AudioDevice> devices, Flow flow)
    {
        var item = Sub(header);
        var ready = devices.Where(d => d.IsReady).OrderBy(d => d.Name).ToList();
        if (ready.Count == 0) item.DropDownItems.Add(new Forms.ToolStripMenuItem("None found") { Enabled = false });
        foreach (var d in ready)
        {
            var device = d;
            var choice = Item(d.Name, () => Shell.ApplyFix(new Fix.UseDevice(device.Id, flow, device.Name), quiet: true));
            choice.Checked = d.IsDefault;
            choice.Enabled = !d.IsDefault;
            item.DropDownItems.Add(choice);
        }
        return item;
    }

    private Forms.ToolStripMenuItem SetupMenu(AudioSnapshot snap)
    {
        var item = Sub("Setups");
        foreach (var setup in App.Settings.Setups)
        {
            var s = setup;
            var choice = Item(setup.IsSaved ? setup.Name : setup.Name + " (not saved)", () => SetupsView.Use(s, quiet: true));
            choice.Checked = Setups.IsActive(setup, snap);
            choice.Enabled = setup.IsSaved && Setups.Missing(setup, snap) == null && !choice.Checked;
            item.DropDownItems.Add(choice);
        }
        return item;
    }

    private Forms.ToolStripMenuItem Sub(string header)
    {
        var item = new Forms.ToolStripMenuItem(header.Replace("&", "&&"));
        if (item.DropDown is Forms.ToolStripDropDownMenu drop) { drop.ShowImageMargin = false; drop.ShowCheckMargin = true; }
        item.DropDown.Renderer = _menu.Renderer;
        return item;
    }

    private static Forms.ToolStripMenuItem Item(string header, Action click)
    {
        // "&" marks a shortcut letter in a Windows menu: "&&" shows a real "&" (for example in "Bang & Olufsen").
        var item = new Forms.ToolStripMenuItem(header.Replace("&", "&&"));
        item.Click += (_, _) => click();
        return item;
    }

    /// <summary>The menu in the program colors (light or dark).</summary>
    private void Theme()
    {
        var c = Tmtys.Core.Palette.For(App.IsDark);
        var colors = new MenuColors(C(c["CardBrush"]), C(c["HoverBrush"]), C(c["LineBrush"]), C(c["TextBrush"]));
        _menu.Renderer = new MenuRenderer(colors);
        _menu.BackColor = colors.Back;
        _menu.ForeColor = colors.Text;
        _menu.Font = MenuFont;

        static System.Drawing.Color C(int rgb) => System.Drawing.Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
    }

    private static readonly Font MenuFont = new("Segoe UI", 9.5f);

    private sealed record MenuColors(System.Drawing.Color Back, System.Drawing.Color Hover, System.Drawing.Color Line, System.Drawing.Color Text);

    private sealed class MenuTable(MenuColors c) : Forms.ProfessionalColorTable
    {
        public override System.Drawing.Color ToolStripDropDownBackground => c.Back;
        public override System.Drawing.Color MenuBorder => c.Line;
        public override System.Drawing.Color MenuItemBorder => c.Line;
        public override System.Drawing.Color MenuItemSelected => c.Hover;
        public override System.Drawing.Color MenuItemSelectedGradientBegin => c.Hover;
        public override System.Drawing.Color MenuItemSelectedGradientEnd => c.Hover;
        public override System.Drawing.Color ImageMarginGradientBegin => c.Back;
        public override System.Drawing.Color ImageMarginGradientMiddle => c.Back;
        public override System.Drawing.Color ImageMarginGradientEnd => c.Back;
        public override System.Drawing.Color SeparatorDark => c.Line;
        public override System.Drawing.Color SeparatorLight => c.Back;
        public override System.Drawing.Color CheckBackground => c.Hover;
        public override System.Drawing.Color CheckSelectedBackground => c.Hover;
        public override System.Drawing.Color CheckPressedBackground => c.Hover;
    }

    private sealed class MenuRenderer(MenuColors c) : Forms.ToolStripProfessionalRenderer(new MenuTable(c))
    {
        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? c.Text : System.Drawing.Color.FromArgb(140, c.Text);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = c.Text;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
        {
            // A plain check mark in the text color (the default one is a dark image that does not show on dark).
            var r = e.ImageRectangle;
            using var pen = new System.Drawing.Pen(c.Text, 2f);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.DrawLines(pen, new[]
            {
                new PointF(r.Left + r.Width * 0.2f, r.Top + r.Height * 0.55f),
                new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.75f),
                new PointF(r.Left + r.Width * 0.8f, r.Top + r.Height * 0.28f),
            });
        }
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
        _menu.Close();
        MuteKey.Changed -= SetMuted;
        Shell.AudioChanged -= Refresh;
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
        _normal.Dispose();
        _muted.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
