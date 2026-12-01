<div align="center">

<img src="assets/icon_256.png" width="140" alt="Take Me To Your Speaker icon: Earl E. Adopter, a pixel-art hipster with a beanie and thick glasses">

# Take Me To Your Speaker

**Your friendly helper for mics, speakers and headsets on Windows.**
*Greetings, fellow human. Let us fix your sound.*

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No install](https://img.shields.io/badge/install-none%20needed-2ea44f)
![You decide](https://img.shields.io/badge/changes-only%20when%20you%20click-E8463A)
![Free](https://img.shields.io/badge/price-free-F7C531)

</div>

---

## 👽 What is this?

Nobody hears you on Discord? Your game plays in the wrong headset? Your friends hear your game through your mic?
Take Me To Your Speaker finds the cause and tells you the fix, in plain words.

Your guide is **Earl E. Adopter**, a totally normal human with a beanie, thick glasses, a crooked mustache and an oat milk latte.
He is definitely not an alien. That third eye is a fashion choice. The UFO under the tarp is a food truck.

> **Take Me To Your Speaker changes nothing unless you click.** It checks and tells. Small fixes (pick the right device, unmute, set a volume, turn a device off or on) happen only after you click a button, and the blue **Undo** button puts every change back. It never installs drivers, never adds sound effects, and never changes other programs' settings.

<div align="center">
<img src="docs/screenshots/quick-check.png" width="720" alt="The Quick Check page">
</div>

---

## 🛸 What it does

| Page | What you get |
|---|---|
| ✅ **Quick Check** | One click before a game or a call. It listens to your mic level for 3 seconds (nothing is saved), checks mute, volume, mic privacy and the chat devices, and says **READY** or lists the problems. Each problem has a Fix button (or **Fix all**) and an **Ignore** button. |
| 🎧 **My Devices** | Your mics, speakers and headsets. See which one Windows uses, and pick another with **Use this one**. Unmute, or turn a device off so it does not show in Windows. |
| 🎮 **Setups** | Three saved sound setups (Gaming, Meeting, Music). Give each one a name and a pixel icon. **Save what I use now** keeps the mic, the speaker or headset and their volumes. **Use** puts them all back in one click. |
| 🎤 **Mic Test** | A live level bar. Record 5 seconds and hear yourself (the recording stays in memory and is deleted after you hear it). The **Mic Level Helper** says if you are too quiet, too loud or have too much noise. **Who Is Listening** shows the apps that use your mic now, with steps to pick the mic in Discord, Teams, Zoom and Steam. |
| 🔊 **Headphone Test** | A soft chime from 6 places: left, right, front, back, up and down. Real 3D with Windows spatial sound, a stereo estimate without it. **Sound Check** plays quiet bass, middle and high tones and a balance test, and gives one plain line with a tip for each. |
| 🛠️ **Fix My Problem** | Pick your problem: Nobody Hears Me, I Hear Nothing, Too Quiet, Echo, or Friends Hear My Game. Earl checks the usual causes and shows the fix. |
| 🎚️ **App Volumes** | The volume of each app that plays sound now, with a slider and an unmute button. |

### Always there

- **Mute key.** **Ctrl+Alt+M** mutes and unmutes your mic in every app and game. A soft beep and a small **MIC MUTED** / **MIC ON** sign show the new state. The sign never takes the focus from your game. Change the key in **Settings > Mute Key and Tray**.
- **Tray icon.** The X button hides the window in the tray, so the mute key keeps working. Right-click the icon to mute, pick a mic, a speaker or a setup, or quit. A red dot shows a muted mic. The **power button** next to the gear closes the program fully.
- **New device card.** Plug in a new headset, and a small card asks **Use it** or **Not now**. Unplug the device in use, and a short note says what Windows uses now. Change this in **Settings > New Device Notifications**.
- **Undo.** Every change has the blue **Undo** button at the bottom of the window.
- **Holiday costumes.** Earl dresses up for 8 holidays, from the PC clock only. You can turn this off in **Settings > Earl**.
- **Light and dark.** Same as Windows, Light or Dark. The window works in a normal window, full screen and on a tall (vertical) monitor.

<div align="center">
<img src="docs/screenshots/setups.png" width="560" alt="The Setups page in dark mode">
<br>
<img src="docs/screenshots/new-device-card.png" width="300" alt="The new device card">
<img src="docs/screenshots/mute-sign.png" width="200" alt="The MIC MUTED sign">
</div>

---

## 🔒 Privacy

Short version: **your sound stays on your PC.**

- ❌ No account, no ads, no tracking.
- ❌ It never sends your device list, your app list, your user name or your PC name.
- ❌ Your mic sound stays in memory. The test recording is never saved to disk.
- ❌ It never needs admin rights.
- ✅ **Offline by default.** The **Online / Offline** button at the top left shows the state. Online is used only to send a report or to check for updates after you click, and only until the program closes.
- ✅ **Who Is Listening** reads the Windows mic privacy list. It shows only the program names, never folder paths, and it changes nothing.
- ✅ Online, the program connects only for these:

| Feature | What is sent |
|---|---|
| Report a bug | Only the text you see and can change. If you tick **Add the log**, the last log lines (you read them first; device names, user name and PC name are not in the log). |
| Request a feature | Only the text you see and can change. |
| Check for updates (Settings > About) | Nothing about you. It asks the public GitHub release page for the newest version. **Update now** downloads the new `TakeMeToYourSpeaker.exe`, checks its SHA-256, starts it, and the old version closes. |

Nothing is sent until you click **Send**. **Copy text** sends nothing.

The log is on your PC only: `%LOCALAPPDATA%\TakeMeToYourSpeaker\logs`, kept for 7 days. Settings are saved in the same folder.

---

## 🚀 Get started

1. Open the [**Releases**](../../releases/latest) page and download **`TakeMeToYourSpeaker.exe`**.
2. Double-click it. You do not need to install anything.

**Requirements:** Windows 10 or 11 (64-bit).

**Updates:** go to **Settings > About** and click **Check for updates**. The program never checks by itself.

**Start with Windows** is off. To turn it on, go to **Settings > Mute Key and Tray**. It puts a shortcut in your own Startup folder (no admin), and the program starts in the tray.

### First start: Chrome and Windows warnings

Take Me To Your Speaker is a small free program. It does not have a paid certificate, so Chrome and Windows do not know it yet. They show a warning the first time. The warning does not mean that the file is dangerous.

**Chrome says "TakeMeToYourSpeaker.exe isn't commonly downloaded"**

1. Open the downloads list (**Ctrl+J**).
2. Click **⋮** (three dots) next to `TakeMeToYourSpeaker.exe`.
3. Click **Keep**. If Chrome asks again, click **Keep anyway**.

**Windows says "Windows protected your PC"**

1. Click **More info**.
2. Click **Run anyway**.

> Only do this for a copy that you got from the Releases page. Never run a copy from another website.

---

## ⚠️ Good to know

- The program changes only Windows sound choices that you click: the default device, mute, device volume, app volume, and a device on or off. Each one has an Undo.
- It never changes exclusive mode, sample rate, sound enhancements, drivers or the registry. To find who uses the mic, it only **reads** the Windows mic privacy list.
- Front, back, up and down in the Headphone Test are real only with Windows spatial sound (for example Windows Sonic for Headphones). Without it they are an estimate.
- App and brand names are trademarks of their owners. This is a fan project with no connection to them.

**Credits:** Windows sound with [NAudio](https://github.com/naudio/NAudio) (MIT license). Earl's speech font is [Audiowide](https://fonts.google.com/specimen/Audiowide) and the title font is [Righteous](https://fonts.google.com/specimen/Righteous), both under the SIL Open Font License 1.1 (the license texts are built into the program).

---

## 🧪 Build and test (developers)

Windows, .NET 8 SDK:

```
python assets/make_art.py
python assets/make_holiday_art.py
dotnet publish src/Tmtys.App -c Release -o out
```

`make_art.py` draws the pixel art, makes the icon and downloads the fonts. Tests:

```
dotnet run --project tests/Tmtys.Core.Tests -c Release
```

Layout screenshots (normal window, full screen wide and tall, light and dark): `TakeMeToYourSpeaker.exe --screenshots <folder>`.

<div align="center">

*I come in peace... and in stereo.* 🛸

</div>
