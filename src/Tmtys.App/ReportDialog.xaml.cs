using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace Tmtys.App;

public enum ReportKind { Bug, Feature }

/// <summary>
/// "Report a bug" and "Request a feature". For now the text goes only to the clipboard: nothing is sent.
/// A bug report can add the program version and the Windows version, and nothing else.
/// </summary>
public partial class ReportDialog : Window
{
    private readonly ReportKind _kind;

    public ReportDialog(Window owner, ReportKind kind)
    {
        InitializeComponent();
        Owner = owner;
        _kind = kind;
        if (kind == ReportKind.Bug)
        {
            TitleText.Text = "Report a bug";
            IntroText.Text = "Tell Earl what went wrong. Short is fine.";
            Label1.Text = "Short title (for example: \"Mic test shows no level bar\")";
            Label2.Text = "What happened, and what did you expect?";
        }
        else
        {
            TitleText.Text = "Request a feature";
            IntroText.Text = "Tell Earl what would make Take Me To Your Speaker better.";
            Label1.Text = "Short title (for example: \"Show the mic level in the corner\")";
            Label2.Text = "What should it do, and why would it help you?";
            StepsPanel.Visibility = Visibility.Collapsed;
        }
        if (kind == ReportKind.Bug && App.LastError is { } error)
            Box3.Text = "Program error (you can delete this):\n" + error;
        Loaded += (_, _) => Box1.Focus();
    }

    /// <summary>The report as plain text (also used by the later Send step).</summary>
    public string BuildText()
    {
        var sb = new StringBuilder();
        sb.AppendLine(_kind == ReportKind.Bug ? "Bug report: " + Box1.Text.Trim() : "Feature request: " + Box1.Text.Trim());
        sb.AppendLine();
        sb.AppendLine(Box2.Text.Trim());
        if (_kind == ReportKind.Bug)
        {
            if (Box3.Text.Trim().Length > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Steps:");
                sb.AppendLine(Box3.Text.Trim());
            }
            if (AddVersion.IsChecked == true)
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version;
                sb.AppendLine();
                sb.AppendLine($"Take Me To Your Speaker {v?.Major}.{v?.Minor}.{v?.Build}, Windows {Environment.OSVersion.Version}");
            }
        }
        return sb.ToString();
    }

    private bool Valid()
    {
        if (Tmtys.Core.Reports.Problem(Box1.Text, Box2.Text) is not { } problem) return true;
        ErrorText.Text = problem;
        ErrorText.Visibility = Visibility.Visible;
        return false;
    }

    /// <summary>The body text without the title line (the relay puts the title in the issue).</summary>
    private string BodyText()
    {
        var all = BuildText();
        var firstBreak = all.IndexOf('\n');
        return firstBreak < 0 ? all : all[(firstBreak + 1)..].Trim();
    }

    private async void OnSend(object sender, RoutedEventArgs e)
    {
        if (!Valid()) return;
        var version = MainWindow.VersionString;
        var (path, body) = _kind == ReportKind.Bug
            ? Tmtys.Core.Reports.Bug(Box1.Text, BodyText(), version)
            : Tmtys.Core.Reports.Feature(Box1.Text, BodyText(), version);
        IsEnabled = false;
        SendButton.Content = "Sending...";
        try
        {
            await Services.Relay.PostAsync(path, body);
            MessageDialog.Show(this, "Sent", _kind == ReportKind.Bug
                ? "Thank you. Your report is in the inbox."
                : "Thank you. Your idea is in the inbox.");
            DialogResult = true;
        }
        catch (Services.RelayException ex)
        {
            IsEnabled = true;
            SendButton.Content = "Send";
            var copied = false;
            try { Clipboard.SetText(BuildText()); copied = true; }
            catch (System.Runtime.InteropServices.ExternalException) { }
            MessageDialog.Show(this, "Not sent", ex.Message + (copied ? "\n\nEarl copied your text. You can paste it (Ctrl+V) in a message instead." : ""));
        }
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        if (!Valid()) return;
        try
        {
            Clipboard.SetText(BuildText());
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            ErrorText.Text = "Windows did not let Earl use the clipboard. Please try again.";
            ErrorText.Visibility = Visibility.Visible;
            return;
        }
        MessageDialog.Show(this, "Copied", "Your report is on the clipboard. Nothing was sent.");
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) DialogResult = false;
    }
}
