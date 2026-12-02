using System.Windows;
using System.Windows.Controls;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>My Devices: one card per mic or speaker, with "Use this one" and "Unmute".</summary>
public sealed class DevicesView : StackPanel
{
    private readonly Flow _flow;

    public DevicesView(Flow flow)
    {
        _flow = flow;
        Loaded += (_, _) => { Shell.AudioChanged += Build; Build(); };
        Unloaded += (_, _) => Shell.AudioChanged -= Build;
    }

    private void Build()
    {
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        var devices = Shell.Read().Devices.Where(d => d.Flow == _flow)
            .OrderByDescending(d => d.IsDefault && d.IsReady).ThenBy(d => d.State).ThenBy(d => d.Name).ToList();
        var kind = _flow == Flow.Input ? "mic" : "speaker or headset";

        if (devices.Count == 0)
        {
            Children.Add(Ui.Card(Ui.Heading($"No {kind} found"), Ui.Text($"Plug in your {kind}. It shows here at once.", muted: true)));
            return;
        }

        // What the two tags mean, in one line (the tags have the same text on hover).
        var legend = new WrapPanel { Margin = new Thickness(2, 0, 0, 10) };
        legend.Children.Add(Ui.Tag("IN USE", "PopGreenBrush", InUseTip(kind)));
        legend.Children.Add(Ui.Text(_flow == Flow.Input ? "= games and apps" : "= games, music and videos", 13, muted: true, margin: new Thickness(4, 2, 16, 0)));
        legend.Children.Add(Ui.Tag("CHAT", "PopBlueBrush", ChatTip(kind)));
        legend.Children.Add(Ui.Text("= Discord, Teams and calls", 13, muted: true, margin: new Thickness(4, 2, 0, 0)));
        Children.Add(legend);

        foreach (var d in devices)
        {
            var tags = new WrapPanel { Margin = new Thickness(0, 2, 0, 4) };
            if (d.IsDefault && d.IsReady) tags.Children.Add(Ui.Tag("IN USE", "PopGreenBrush", InUseTip(kind)));
            if (d.IsDefaultForChat && d.IsReady) tags.Children.Add(Ui.Tag("CHAT", "PopBlueBrush", ChatTip(kind)));
            if (d.State == DeviceState.TurnedOff) tags.Children.Add(Ui.Tag("TURNED OFF", "PopRedBrush", "This device is turned off (disabled) in Windows. Windows and your apps do not show it. Click Turn on to use it again."));
            if (d.State == DeviceState.Unplugged) tags.Children.Add(Ui.Tag("UNPLUGGED", "PopYellowBrush", "Windows knows this device, but nothing is plugged in now."));
            if (d.Muted == true) tags.Children.Add(Ui.Tag("MUTED", "PopRedBrush", "Windows mutes this device. Click Unmute."));
            if (d.IsLoopback) tags.Children.Add(Ui.Tag("NOT A REAL MIC", "PopYellowBrush", "This records your PC sound (for example Stereo Mix). As your mic, friends hear your game, not you."));

            var info = d.Volume is { } v ? $"Volume {Fix.Percent(v)}" : d.IsReady ? "" : "Not ready";
            var buttons = new WrapPanel();
            if (d.IsReady && !d.IsDefault)
                buttons.Children.Add(Ui.Button("Use this one", (_, _) => Shell.ApplyFix(new Fix.UseDevice(d.Id, d.Flow, d.Name)), main: true,
                    tooltip: $"Windows uses this {kind} for all apps and for chat. You can undo it."));
            else if (d.IsReady && !d.IsDefaultForChat)
                buttons.Children.Add(Ui.Button("Use it for chat too", (_, _) => Shell.ApplyFix(new Fix.UseDevice(d.Id, d.Flow, d.Name, ChatOnly: true)),
                    tooltip: "Chat apps get a different device now. This makes them use this one. You can undo it."));
            if (d.Muted == true)
                buttons.Children.Add(Ui.Button("Unmute", (_, _) => Shell.ApplyFix(new Fix.Unmute(d.Id, d.Name)), main: true, tooltip: "Turns the sound of this device on. You can undo it."));
            if (d.State == DeviceState.TurnedOff)
                buttons.Children.Add(Ui.Button("Turn on", (_, _) => Shell.ApplyFix(new Fix.TurnOn(d.Id, d.Name)), main: true,
                    tooltip: "Windows and your apps show this device again. You can undo it."));
            else
                buttons.Children.Add(Ui.Button("Turn off", (_, _) => Shell.ApplyFix(new Fix.TurnOff(d.Id, d.Flow, d.Name)),
                    tooltip: $"Hides this {kind} in Windows and in all apps (the same as Disable in the Windows sound window). You can undo it, or click Turn on later."));

            var card = Ui.Card(Ui.Text(d.Name, 16, bold: true), tags);
            var panel = (StackPanel)card.Child;
            if (info.Length > 0) panel.Children.Add(Ui.Text(info, 13, muted: true));
            if (buttons.Children.Count > 0) panel.Children.Add(buttons);
            Children.Add(card);
        }
        Children.Add(Ui.Row(Ui.Button("Refresh", (_, _) => Shell.RaiseChanged(), tooltip: "Read the devices again.")));
    }

    private static string InUseTip(string kind) =>
        $"Windows uses this {kind} for normal sound: games, music, videos and Windows sounds. \"Use this one\" moves this tag and the CHAT tag.";

    private static string ChatTip(string kind) =>
        $"Chat and call apps (Discord, Teams, Zoom) use this {kind} when their own device setting is \"Default\".";
}
