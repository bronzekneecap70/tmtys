using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tmtys.Core;
using Tmtys.App.Services;

namespace Tmtys.App;

/// <summary>
/// Layout check for test builds: "TakeMeToYourSpeaker.exe --screenshots &lt;folder&gt;" opens each page at three window
/// sizes (normal window, full screen wide, full screen tall) in dark and light, saves a PNG of each, and closes.
/// Used by the build machine, so nobody has to take control of the owner's PC. It changes nothing and sends nothing.
/// </summary>
public partial class MainWindow
{
    public static string? ScreenshotFolder { get; set; }

    private static readonly (string Name, int Width, int Height)[] ShotSizes =
    {
        ("1-window", 1240, 800),
        ("2-wide", 1920, 1040),
        ("3-tall", 1080, 1880),
    };

    private async Task TakeScreenshotsAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        Log.Info("Layout screenshots: start");
        var savedTheme = App.Settings.Theme;
        // Windows does not let a window grow bigger than the screen of the build machine. So the page moves into
        // a Canvas (no size limit, no clip) and gets the test size itself. Resources stay the window's.
        var root = WindowRoot;
        Content = null;
        var canvas = new Canvas();
        canvas.Children.Add(root);
        Content = canvas;

        var navButtons = Nav.Children.OfType<RadioButton>().ToList();
        var pages = Pages.All.Select((p, i) => (p.Name, (Action)(() => navButtons[i].IsChecked = true)))
            .Append(("Settings", () => OnSettings(this, new RoutedEventArgs())))
            .ToList();

        foreach (var theme in new[] { Tmtys.Core.ThemeMode.Dark, Tmtys.Core.ThemeMode.Light })
        {
            App.PreviewTheme(theme);
            foreach (var (sizeName, w, h) in ShotSizes)
            {
                root.Width = w;
                root.Height = h;
                foreach (var (page, show) in pages)
                {
                    try
                    {
                        show();
                        await Task.Delay(2500); // layout, Earl's walk-in, bubble pop-in and typewriter text
                        var name = page.ToLowerInvariant().Replace(' ', '-');
                        Save(root, Path.Combine(folder, $"{sizeName}-{theme.ToString().ToLowerInvariant()}-{name}.png"));
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        Log.Error($"Layout screenshot {sizeName} {theme} {page}", ex);
                    }
                }
            }
        }
        // Holiday costumes: the normal window, first page, both themes.
        root.Width = ShotSizes[0].Width;
        root.Height = ShotSizes[0].Height;
        pages[0].Item2();
        foreach (var theme in new[] { Tmtys.Core.ThemeMode.Light, Tmtys.Core.ThemeMode.Dark })
        {
            App.PreviewTheme(theme);
            foreach (var holiday in Enum.GetValues<Holiday>().Where(h => h != Holiday.None))
            {
                try
                {
                    HolidayCostume.Preview(holiday);
                    await Task.Delay(2500);
                    Save(root, Path.Combine(folder, $"4-holiday-{theme.ToString().ToLowerInvariant()}-{holiday.ToString().ToLowerInvariant()}.png"));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Log.Error($"Holiday screenshot {theme} {holiday}", ex);
                }
            }
        }
        HolidayCostume.Preview(null);

        // Every Settings tab, and the corner cards (new device card, mute sign), normal window, both themes.
        foreach (var theme in new[] { Tmtys.Core.ThemeMode.Light, Tmtys.Core.ThemeMode.Dark })
        {
            App.PreviewTheme(theme);
            var t = theme.ToString().ToLowerInvariant();
            try
            {
                OnSettings(this, new RoutedEventArgs());
                if (PageBody.Content is TabControl tabs)
                    for (var i = 0; i < tabs.Items.Count; i++)
                    {
                        tabs.SelectedIndex = i;
                        await Task.Delay(800);
                        var tab = ((string)((TabItem)tabs.Items[i]).Header).ToLowerInvariant().Replace(' ', '-');
                        Save(root, Path.Combine(folder, $"5-settings-{t}-{tab}.png"));
                    }
                navButtons[Pages.All.ToList().FindIndex(p => p.Name == "Headphone Test")].IsChecked = true;
                if (PageBody.Content is TabControl headphone && headphone.Items.Count > 1)
                {
                    headphone.SelectedIndex = 1;
                    await Task.Delay(1200);
                    Save(root, Path.Combine(folder, $"7-headphone-{t}-sound-check.png"));
                }
                Views.WhoIsListeningView.Preview = new[]
                {
                    new Tmtys.Core.Audio.MicUser("Discord", true, null, "Discord", "Webcam Microphone", true),
                    new Tmtys.Core.Audio.MicUser("OBS Studio", true, null, null, "Headset Microphone", false),
                    new Tmtys.Core.Audio.MicUser("Microsoft Teams", false, DateTime.UtcNow.AddHours(-3), "Teams"),
                    new Tmtys.Core.Audio.MicUser("Google Chrome", false, DateTime.UtcNow.AddDays(-2), null),
                };
                navButtons[Pages.All.ToList().FindIndex(p => p.Name == "Mic Test")].IsChecked = true;
                if (PageBody.Content is TabControl mic && mic.Items.Count > 2)
                {
                    mic.SelectedIndex = 2;
                    await Task.Delay(1200);
                    Save(root, Path.Combine(folder, $"7-mic-{t}-who-is-listening.png"));
                    foreach (var (sizeName, w, h) in ShotSizes.Skip(1))
                    {
                        root.Width = w;
                        root.Height = h;
                        await Task.Delay(1500);
                        Save(root, Path.Combine(folder, $"7-mic-{t}-who-is-listening-{sizeName}.png"));
                    }
                    root.Width = ShotSizes[0].Width;
                    root.Height = ShotSizes[0].Height;
                }
                var devices = new[]
                {
                    new Tmtys.Core.Audio.AudioDevice("a", "Headset Earphone (USB Headset)", Tmtys.Core.Audio.Flow.Output, Tmtys.Core.Audio.DeviceState.Ready,
                        Tmtys.Core.Audio.FormFactor.Headset, false, false, 0.5f, false),
                    new Tmtys.Core.Audio.AudioDevice("b", "Headset Microphone (USB Headset)", Tmtys.Core.Audio.Flow.Input, Tmtys.Core.Audio.DeviceState.Ready,
                        Tmtys.Core.Audio.FormFactor.Headset, false, false, 0.7f, false),
                };
                SaveLoose(Views.CornerCard.PreviewNewDevice(devices), Path.Combine(folder, $"6-card-{t}-new-device.png"));
                var speakers = new Tmtys.Core.Audio.AudioDevice("c", "Speakers (Realtek(R) Audio)", Tmtys.Core.Audio.Flow.Output, Tmtys.Core.Audio.DeviceState.Ready,
                    Tmtys.Core.Audio.FormFactor.Speakers, true, true, 0.5f, false);
                SaveLoose(Views.CornerCard.PreviewSoundChanged(new[] { (devices[0], speakers) }), Path.Combine(folder, $"6-card-{t}-sound-changed.png"));
                SaveLoose(MuteSign.PreviewContent("MIC MUTED", "USB Mic", "PopRedBrush"), Path.Combine(folder, $"6-card-{t}-mute-sign.png"));
                // The "What's New" pop-up (the user's settings are not changed).
                var news = MessageDialog.ShowLater(this, $"What's New in Version {VersionString}",
                    WhatsNew.Text(WhatsNew.Notes.First(n => n.Version == VersionString).Lines));
                await Task.Delay(800);
                var box = (FrameworkElement)news.Content;
                news.Content = null;
                news.Close();
                SaveLoose(box, Path.Combine(folder, $"6-card-{t}-whats-new.png"));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Log.Error($"Settings screenshot {theme}", ex);
            }
        }

        App.Settings.Theme = savedTheme;
        Log.Info("Layout screenshots: done");
        Application.Current.Shutdown(0);
    }

    private void Save(FrameworkElement element, string path)
    {
        UpdateLayout();
        var size = new Rect(0, 0, element.ActualWidth, element.ActualHeight);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Background, null, size);
            dc.DrawImage(Render(element, size.Width, size.Height), size);
        }
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Render(visual, size.Width, size.Height)));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>A corner card on its own (it is a separate window in the program).</summary>
    private void SaveLoose(FrameworkElement element, string path)
    {
        var host = new Border { Padding = new Thickness(24), Child = element };
        host.SetResourceReference(Border.BackgroundProperty, "BgBrush");
        host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        host.Arrange(new Rect(host.DesiredSize));
        host.UpdateLayout();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Render(host, host.ActualWidth, host.ActualHeight)));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    private static RenderTargetBitmap Render(Visual visual, double width, double height)
    {
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }
}
