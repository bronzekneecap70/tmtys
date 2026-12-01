using System.Windows;
using System.Windows.Controls;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>Fix My Problem: checks the usual causes of one problem and shows plain answers with fix buttons.</summary>
public sealed class FixView : StackPanel
{
    private readonly Problem _problem;
    private bool _showAll;

    public FixView(Problem problem)
    {
        _problem = problem;
        Loaded += (_, _) => { Shell.AudioChanged += Build; Build(); };
        Unloaded += (_, _) => Shell.AudioChanged -= Build;
    }

    private void Build()
    {
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        var findings = Diagnose.Run(_problem, Shell.Read());
        var problems = findings.Count(f => f.Level == FindingLevel.Problem);
        Children.Add(Ui.Text(problems switch
        {
            0 => "I found no problem in Windows. Look at the \"Check yourself\" lines: I cannot see those.",
            1 => "I found 1 problem. Click the button to fix it.",
            _ => $"I found {problems} problems. Fix them from the top.",
        }, 14, margin: new Thickness(0, 0, 0, 12)));

        var hidden = findings.Count(f => f.Level == FindingLevel.Ok);
        foreach (var f in findings)
        {
            if (f.Level == FindingLevel.Ok && !_showAll) continue;
            var card = FindingCard.Build(f);
            Children.Add(card);
        }
        var buttons = Ui.Row(Ui.Button("Check again", (_, _) => Shell.RaiseChanged(), tooltip: "Run the checks again."));
        var oneClick = findings.Where(f => f.Level == FindingLevel.Problem && f.Fix is { } x && x is not Fix.OpenPage).Select(f => f.Fix!).Distinct().ToList();
        if (oneClick.Count > 1)
            buttons.Children.Insert(0, Ui.Button($"Fix all ({oneClick.Count})", (_, _) => Shell.ApplyAll(oneClick), main: true,
                tooltip: "Does every fix above in one click. Windows pages are not opened. The blue Undo puts the changes back, one at a time."));
        if (hidden > 0)
            buttons.Children.Add(Ui.Button(_showAll ? "Hide the OK checks" : $"Show all checks ({hidden} OK)", (_, _) => { _showAll = !_showAll; Build(); },
                tooltip: "The checks that found nothing wrong. They are hidden to keep the page short."));
        Children.Add(buttons);
    }
}

/// <summary>One result line as a card: the level tag, the title, the text and the fix button (Fix My Problem and Quick Check).</summary>
public static class FindingCard
{
    /// <param name="extra">One more button after the fix button (Quick Check: "Ignore").</param>
    public static Border Build(Finding f, Button? extra = null)
    {
        var (tag, pop, tip) = f.Level switch
        {
            FindingLevel.Problem => ("PROBLEM", "PopRedBrush", "I found a cause of your problem."),
            FindingLevel.CheckYourself => ("CHECK YOURSELF", "PopYellowBrush", "I cannot see this from Windows. Please look yourself."),
            _ => ("OK", "PopGreenBrush", "This is fine."),
        };
        var card = Ui.Card(Ui.Row(Ui.Tag(tag, pop, tip), Ui.Text(f.Title, 15, bold: true)), Ui.Text(f.Text, 13, muted: true));
        var buttons = Ui.Row();
        if (f.Fix is { } fix)
        {
            var label = fix is Fix.OpenPage p ? p.Label : fix.Button;
            buttons.Children.Add(Ui.Button(label, (_, _) => Shell.ApplyFix(fix), main: fix is not Fix.OpenPage,
                tooltip: fix is Fix.OpenPage ? "Opens a Windows page. I change nothing there." : "One click. You can undo it with the blue Undo button."));
        }
        if (extra != null) buttons.Children.Add(extra);
        if (buttons.Children.Count > 0) ((StackPanel)card.Child).Children.Add(buttons);
        return card;
    }
}
