using System.Windows;

namespace Tmtys.App;

/// <summary>The themed pop-up: OK only (Show), or two answers (Ask). Not animated.</summary>
public partial class MessageDialog : Window
{
    private bool _yes;

    private MessageDialog() => InitializeComponent();

    public static void Show(Window owner, string title, string body)
    {
        var d = new MessageDialog { Owner = owner };
        d.TitleText.Text = title;
        d.BodyText.Text = body;
        d.ShowDialog();
    }

    /// <summary>
    /// An OK pop-up that does not lock the program window (family rule: no start-up pop-up locks the window).
    /// Used for "What's New" at the start. Returns the pop-up.
    /// </summary>
    public static Window ShowLater(Window owner, string title, string body)
    {
        var d = new MessageDialog { Owner = owner };
        d.TitleText.Text = title;
        d.BodyText.Text = body;
        d.Show();
        return d;
    }

    /// <summary>Asks a question. Returns true only when the user clicks the yes button.</summary>
    public static bool Ask(Window owner, string title, string body, string yes, string no = "No")
    {
        var d = new MessageDialog { Owner = owner };
        d.TitleText.Text = title;
        d.BodyText.Text = body;
        d.OkButton.Content = yes;
        d.OkButton.IsCancel = false;
        d.NoButton.Content = no;
        d.NoButton.Visibility = Visibility.Visible;
        d.ShowDialog();
        return d._yes;
    }

    private void OnOk(object sender, RoutedEventArgs e) { _yes = true; Close(); }

    /// <summary>A pop-up never locks the place: drag it anywhere to move it.</summary>
    private void OnDrag(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void OnNo(object sender, RoutedEventArgs e) => Close();
}
