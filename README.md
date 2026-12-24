<div align="center">

<img src="docs/icon.png" width="140" alt="Take Me To Your Speaker icon: Earl E. Adopter, a pixel-art hipster with a beanie and thick glasses">

# Take Me To Your Speaker

**Your friendly helper for mics, speakers and headsets on Windows.**
*Greetings, fellow human. Let us fix your sound.*

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No install](https://img.shields.io/badge/install-none%20needed-2ea44f)
![You decide](https://img.shields.io/badge/changes-only%20when%20you%20click-E8463A)
![Sends nothing](https://img.shields.io/badge/your%20sound-stays%20on%20your%20PC-2F6FD6)
![Free](https://img.shields.io/badge/price-free-F7C531)

[**⬇️ Download the newest version**](../../releases/latest)

</div>

<p align="center"><a href="https://github.com/bronzekneecap70/PixelPosse"><b>🔥 Part of the Pixel Posse</b></a>: eight free Windows helpers with pixel-art mascots. Get them all in one download.</p>

> [!WARNING]
> **This is a very early version.** Not every feature is fully tested yet. Please use it at your own risk and be careful.
> The Undo button is there to help, but do not count on it to put every change back.

---

## 👽 What is this?

Nobody hears you on Discord? Your game plays in the wrong headset? Your friends hear your game through your mic? Your mic is too quiet, too loud, or full of noise?

Take Me To Your Speaker finds the cause and tells you the fix, in plain words. Most fixes are one click, and every change has an **Undo**.

Your guide is **Earl E. Adopter**, a totally normal human with a slouchy beanie, thick glasses, a crooked mustache and an oat milk latte. He is definitely not an alien. That third eye is a fashion choice. The UFO under the tarp is a food truck.

<div align="center">
<img src="assets/mascot/earl-full.png" width="160" alt="Earl E. Adopter, full body: green skin, mustard beanie, red flannel, vintage mic and a latte">
</div>

> **Take Me To Your Speaker changes nothing unless you click.** It checks and tells. Small fixes (pick the right device, unmute, set a volume, turn a device off or on) happen only after you click a button, and the blue **Undo** button tries to put each change back. It never installs drivers, never adds sound effects, never needs admin rights, and never changes the settings of other programs.

---

## 🛸 What you get

### ✅ Quick Check

One click before a game or a call. Earl listens to your mic for 3 seconds (only the level, nothing is recorded or saved), plays a short sound and asks if you heard it, and checks mute, volumes, the Windows mic privacy setting and the chat devices.

You get **READY**, or a short list of problems. Each problem has its own **Fix** button, and **Fix all** does every one-click fix at once. A problem you do not care about? Click **Ignore**, and it no longer stops "ready". You can stop ignoring it at any time.

<div align="center">
<img src="docs/screenshots/quick-check.png" width="720" alt="The Quick Check page in light mode">
</div>

### 🎧 My Devices

Your mics, speakers and headsets in one list. Two small tags show what Windows does now:

| Tag | What it means |
|---|---|
| **IN USE** | Windows uses this device for normal sound: games, music, videos and Windows sounds. |
| **CHAT** | Chat and call apps (Discord, Teams, Zoom) use this device when their own device setting is "Default". |

**Use this one** makes a device the Windows default for all sound and for chat. Earl checks that Windows really took the change, and tells you if it did not. You can also unmute a device, or turn a device off so it does not show in Windows and in your apps (the same as Disable in the Windows sound window). Every change has an Undo.

### 🎤 Mic Test

- **Level and Recording:** a live level bar. Record 5 seconds and hear yourself back. The recording stays in memory only, is never saved to disk, and is deleted after you hear it.
- **Mic Level Helper:** says if you are too quiet, too loud (your voice clips), or have too much background noise, with the fix.
- **Who Is Listening:** the apps that use your mic now, and the apps that used it before, with the time. For each app that uses a mic now, it shows which mic, and an **OTHER MIC** tag when that is not the mic Windows uses. It reads the Windows mic privacy list and the Windows sound sessions, and it changes nothing. Step-by-step help shows how to pick your mic inside Discord, Teams, Zoom and Steam.

<div align="center">
<img src="docs/screenshots/who-is-listening.png" width="720" alt="Who Is Listening">
</div>

### 🔊 Headphone Test

- **6 Places:** a soft chime from the left, right, front, back, above and below. Left and right find a broken side or swapped headphones. With Windows spatial sound (for example Windows Sonic for Headphones) the other places are real 3D. Without it, they are an estimate. Pick the device to play on with the **Play on** buttons, and set the test volume first. The test volume never changes your Windows volume.
- **Sound Check:** quiet bass, middle and high tones, and a balance test with 5 sounds in a new order each time. You get one plain line with a tip for the bass, the highs and the balance.

### 🛠️ Fix My Problem

Pick your problem: **Nobody Hears Me**, **I Hear Nothing**, **Too Quiet**, **Echo**, or **Friends Hear My Game**. Earl checks the usual causes (muted device, wrong default device, volume at 0, mic privacy blocked, device unplugged or turned off, app volume at 0, "Stereo Mix" as the mic) and shows the fix. Things that Windows cannot show (for example the mute switch on your headset cable) are marked **Check yourself**.

<div align="center">
<img src="docs/screenshots/fix-my-problem.png" width="720" alt="Fix My Problem">
</div>

### 🎚️ App Volumes

The volume of each app that plays sound now, with a slider, and an **Unmute** button for a muted app. **Unmute all** turns every muted app back on. Only the volume inside Windows changes. The app's own settings stay the same.

### 🎮 Setups

Three saved sound setups: **Gaming**, **Meeting** and **Music**. Give each one your own name and a pixel icon. **Save what I use now** keeps the mic, the speaker or headset, and their volumes. **Use** puts them all back in one click, and the blue Undo puts your old sound back. Your setups are in the tray menu too.

<div align="center">
<img src="docs/screenshots/setups.png" width="720" alt="The Setups page in dark mode">
</div>

---

## 🎛️ Always there

**Mute key.** **Ctrl+Alt+M** mutes and unmutes your mic in every app and game, also when the window is hidden. A soft beep and a small **MIC MUTED** / **MIC ON** sign in the corner show the new state. The sign never takes the focus from your game. Change the key, the beep and the sign in **Settings > Mute Key and Tray**.

**Tray icon.** The X button hides the window in the tray, so the mute key keeps working. **Left-click** the icon to open the window. **Right-click** it to mute, pick a mic, pick a speaker or headset, use a setup, or quit. A red dot on the icon shows a muted mic. The **power button** next to the gear closes the program fully. You can also let the X button close the program.

**New device card.** Plug in a new headset, and a small card asks **Use it** or **Not now**. Unplug the device in use, and a short note says what Windows uses now. If Windows, a game or another app moves your sound or your mic to another device, a card asks **Put it back** or **Keep it**. Change both in **Settings > New Device Notifications**.

**Start with Windows.** Off by default. Turn it on in **Settings > Mute Key and Tray**. It puts a shortcut in your own Startup folder (no admin), and the program starts in the tray.

<div align="center">
<img src="docs/screenshots/mute-key.png" width="560" alt="Settings, Mute Key and Tray">
<br>
<img src="docs/screenshots/new-device-card.png" width="300" alt="The new device card">
<img src="docs/screenshots/mute-sign.png" width="200" alt="The MIC MUTED sign">
</div>

---

## ↩️ Your PC, your choice

- Every change needs your click first. Nothing changes by itself.
- Every change goes on the Undo list. The blue **Undo** button at the bottom of the window puts the newest change back, one at a time.
- After each change, a short note says what changed.
- Changes that cannot be undone (for example an update) ask you first, and then tell you one more time that they cannot be undone.

---

## 🌗 Light, dark and vertical monitors

- Click the **gear** (top left, next to Online), then **Look**, to choose **Same as Windows**, **Light** or **Dark**. The program only reads the Windows setting. It never changes it.
- The window works in a normal window, full screen and on a tall (vertical) monitor. In a tall window, the page list moves to the top.

<div align="center">
<img src="docs/screenshots/tall.png" width="300" alt="The program on a tall monitor in dark mode">
</div>

## 🎃 Holiday costumes

Near Halloween, Christmas, New Year, Valentine's Day, St. Patrick's Day, Easter, 4th of July and Thanksgiving, Earl wears a costume and has holiday sayings. The program uses only your PC clock. Turn it off in **Settings > Earl**.

<div align="center">
<img src="docs/screenshots/halloween.png" width="560" alt="Earl in his Halloween costume">
</div>

---

## 🔒 Privacy

Short version: **your sound stays on your PC.**

- ❌ No account, no ads, no tracking.
- ❌ It never sends your device list, your app list, your user name or your PC name.
- ❌ Your mic sound stays in memory. The test recording is never saved to disk.
- ❌ It never needs admin rights.
- ✅ **Offline by default.** The **Online / Offline** button at the top left shows the state. When it is Offline, the program makes no connections at all. Online is used only after you click, and only until the program closes.
- ✅ **Who Is Listening** reads the Windows mic privacy list and sound sessions. It shows only the program names, never folder paths, and it changes nothing.
- ✅ Online, the program connects only for these:

| Feature | What is sent |
|---|---|
| Report a Bug | Only the text you see and can change. If you tick **Add the log**, the last log lines (you read them first; device names, user name and PC name are not in the log). |
| Request a Feature | Only the text you see and can change, plus the program version. |
| Check for updates | Nothing about you. It asks the public GitHub release page for the newest version. **Update now** downloads the new `TakeMeToYourSpeaker.exe`, checks its SHA-256, starts it, and the old version closes. |

Nothing is sent until you click **Send**, and a second box tells you that a sent report cannot be taken back. **Copy text** sends nothing. Reports go through a small relay into a private inbox. The relay does not store IP addresses or anything else about you.

**Logs:** the program writes one small log file per day and deletes it after 7 days. The log has no user name, no PC name and no device names, and it stays on your PC: `%LOCALAPPDATA%\TakeMeToYourSpeaker\logs`. Click the **gear**, then **Logs and Reports**, to open the folder. Your settings are saved in the same folder.

---

## 🚀 Get started

1. Open the [**Releases**](../../releases/latest) page and download **`TakeMeToYourSpeaker.exe`**.
2. Double-click it. You do not need to install anything.
3. Click **Quick Check**.

**Requirements:** Windows 10 or 11 (64-bit). A mic and a speaker or headset, of course.

**What's new?** See the [change log](CHANGELOG.md). To update, click the **gear**, then **About**, then **Check for updates** (Online only). The program never checks by itself. The old version closes by itself after the update.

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

To check your copy, compare its SHA-256 with the `TakeMeToYourSpeaker.exe.sha256` file on the Releases page. In PowerShell: `Get-FileHash .\TakeMeToYourSpeaker.exe`.

---

## 🐛 Found a bug? Have an idea?

Click the **gear**, then **Logs and Reports**, then **Report a bug** or **Request a feature**. Write what happened, read the full text, and click **Send** (Online only). Or click **Copy text** and paste it where you like.

---

## ❓ Questions

**Does it change my Windows sound settings?**
Only the ones you click: the default device, mute, device volume, app volume, and a device on or off. Each one has an Undo. It never changes exclusive mode, sample rate, sound enhancements, drivers or the registry.

**I clicked "Use this one", but my game or Discord still uses the old device.**
An app that has its own device setting keeps its own choice. Set it to "Default" in the app (Who Is Listening has the steps for Discord, Teams, Zoom and Steam). Some apps move to the new device only after a restart.

**Who Is Listening does not show Discord.**
An app shows as "listening now" only while it uses the mic, for example in a call or in its mic test. Discord that is only open does not use the mic.

**Front, back, up and down sound the same.**
That is normal on plain stereo. They are real only with Windows spatial sound (for example Windows Sonic for Headphones). Left and right are always exact.

**Why does the mute key not work?**
Another program may use the same key. Settings > Mute Key and Tray shows this, and you can pick another key.

---

## ⚠️ Good to know

- App and brand names are trademarks of their owners. This is a fan project with no connection to them.
- **Credits:** Windows sound with [NAudio](https://github.com/naudio/NAudio) (MIT license). Earl's speech font is [Audiowide](https://fonts.google.com/specimen/Audiowide) and the title font is [Righteous](https://fonts.google.com/specimen/Righteous), both under the SIL Open Font License 1.1 (the license texts are built into the program).
- Part of the **Pixel Posse** family, with [Settings Sensei](https://github.com/bronzekneecap70/SettingsSensei) and [Cowboy Cooling](https://github.com/bronzekneecap70/cowboy-cooling).

---

## 🧪 Build it yourself (developers)

Windows, .NET 10 SDK, Python 3 with Pillow:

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

## 💬 A note from the creator

This program is part of the Pixel Posse, a side project I built to make game settings and everyday PC problems easier to figure out.

A heads-up: I don't have the time to learn all of this on my own, so AI helped write the code. If that's not for you, this is your warning.

This is my first time making something like this, so please be careful. Read what the program tells you before you click, and don't push any changes you're unsure about.

If something could be easier, please send a **Request a Feature**. Your idea might help you and a lot of other people too. If something goes wrong, please send a **Report a Bug** so I can track it down and fix it. You'll find both in the gear menu.

Thanks for giving the posse a try!

---

<div align="center">

*I come in peace... and in stereo.* 🛸

</div>
