using System.Windows;
using System.Windows.Controls;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>Fix my problem: Earl checks the usual causes of one problem and shows plain answers with fix buttons.</summary>
public sealed class FixView : StackPanel
{
    private readonly Problem _problem;

    public FixView(Problem problem)
    {
        _problem = problem;
        Loaded += (_, _) => { Shell.AudioChanged += Build; Build(); };
        Unloaded += (_, _) => Shell.AudioChanged -= Build;
    }

    private void Build()
    {
        Children.Clear();
        if (Shell.Audio is not { } audio) { Children.Add(Shell.NoAudioCard()); return; }
        var findings = Diagnose.Run(_problem, audio.Read());
        var problems = findings.Count(f => f.Level == FindingLevel.Problem);
        Children.Add(Ui.Text(problems switch
        {
            0 => "Earl found no problem in Windows. Look at the \"Check yourself\" lines: Earl cannot see those.",
            1 => "Earl found 1 problem. Click the button to fix it.",
            _ => $"Earl found {problems} problems. Fix them from the top.",
        }, 14, margin: new Thickness(0, 0, 0, 12)));

        foreach (var f in findings)
        {
            var (tag, pop, tip) = f.Level switch
            {
                FindingLevel.Problem => ("PROBLEM", "PopRedBrush", "Earl found a cause of your problem."),
                FindingLevel.CheckYourself => ("CHECK YOURSELF", "PopYellowBrush", "Earl cannot see this from Windows. Please look yourself."),
                _ => ("OK", "PopGreenBrush", "This is fine."),
            };
            var card = Ui.Card(Ui.Row(Ui.Tag(tag, pop, tip), Ui.Text(f.Title, 15, bold: true)), Ui.Text(f.Text, 13, muted: true));
            if (f.Fix is { } fix)
            {
                var label = fix is Fix.OpenPage p ? p.Label : fix.Button;
                ((StackPanel)card.Child).Children.Add(Ui.Row(Ui.Button(label, (_, _) => Shell.ApplyFix(fix), main: fix is not Fix.OpenPage,
                    tooltip: fix is Fix.OpenPage ? "Opens a Windows page. Earl changes nothing there." : "One click. You can undo it.")));
            }
            Children.Add(card);
        }
        Children.Add(Ui.Row(Ui.Button("Check again", (_, _) => Build(), tooltip: "Run the checks again.")));
    }
}
