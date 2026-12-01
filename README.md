<p align="center"><img src="assets/icon_256.png" alt="Take Me To Your Speaker icon" width="128"></p>

# Take Me To Your Speaker

A free, portable Windows program that helps you fix your mic and your speakers or headset, in plain words.
Earl E. Adopter, a totally normal human (with a third eye and a UFO under a tarp), helps you.

Not released yet.

- Checks your sound and tells you the fix. Small fixes (pick the right device, unmute, volume) happen only
  after you click, and each one has an Undo button.
- Never installs drivers, never changes sound effects or Windows settings that are not about the fix you clicked.
- Sends nothing by itself. Your mic sound stays on this PC; the test recording is never saved.
  "Report a bug" and "Request a feature" send only the text you see, and only when you click Send.

## What it does

- **Quick Check**: one click before a game or a call. Listens to the mic level for 3 seconds (nothing is saved), checks mute, volume, mic privacy and chat devices, then says Ready or lists the problems with Fix buttons and a "Fix all" button. "Ignore" hides a problem you do not care about (saved on this PC; "Stop ignoring" brings it back).
- **My Devices**: your mics, speakers and headsets, which one Windows uses, "Use this one", "Unmute".
- **Setups**: 3 saved sound setups (Gaming, Meeting, Music; rename them and pick one of 8 pixel icons). "Save what I use now" keeps the mic, the speaker or headset and their volumes; "Use" puts them back in one click, and one Undo puts the old sound back. Also in the tray menu.
- **Mic Test**: live level bar, record 5 seconds and hear it back, the Mic Level Helper, and **Who Is Listening**: the apps that use your mic now and when others used it last (read from the Windows mic privacy list, read only), with steps to pick the mic in Discord, Teams, Zoom and Steam.
- **Headphone Test**: a sound from 6 places (left, right, front, back, up, down), with a test volume slider. Real 3D with Windows spatial sound, a stereo estimate without it. **Sound Check**: quiet bass, middle and high tones and a left/center/right balance test, with one plain line and a tip for each.
- **Fix My Problem**: Nobody Hears Me, I Hear Nothing, Too Quiet, Echo, Friends Hear My Game.
- **App Volumes**: the volume of each app that plays sound now.
- **Mute key**: Ctrl+Alt+M (change it in Settings > Mute Key) mutes and unmutes your mic in every app and game. A soft beep and a small "MIC MUTED" / "MIC ON" sign show the new state (both can be turned off). It never takes the focus from your game.
- **New device card**: when you plug in a mic, speaker or headset for the first time and Windows does not use it, a small card asks "Use it" or "Not now" (bottom-right, closes after 20 seconds, Undo works). When the device in use is unplugged, a short note says what Windows uses now. Settings > New Device Notifications: on/off, first time only or every time, close time, forget unplugged devices.
- **Tray icon**: the X button hides the window in the tray, so the mute key keeps working (can be turned off). Click the icon to open; right-click to mute, pick a mic or a speaker, or quit. A red dot shows a muted mic. Only one copy runs: a second start opens the first window. The power button next to the gear quits fully. "Start with Windows" (off by default) puts a shortcut in your own Startup folder and starts in the tray.
- Every change has an Undo button at the bottom.
- **Settings** (gear next to the Online/Offline sign): theme (Same as Windows, Light, Dark), Earl, logs,
  Report a bug, Request a feature, About.
- **Holiday costumes**: Earl dresses up for 8 holidays (1 week before to 1 day after), from the PC clock only. Turn off in Settings > Earl. Preview: `--holiday=christmas`.
- **Offline by default.** Online is only used to send a report, and only until the program closes.
- **Local log**: `%LOCALAPPDATA%\TakeMeToYourSpeaker\logs`, kept 7 days, no device names, user and PC name removed.
  It is only sent if you tick "Add the log" in Report a bug and read it first.

Uses NAudio (MIT license) for Windows sound.

## Build (Windows, .NET 8 SDK)

```
python assets/make_art.py
dotnet publish src/Tmtys.App -c Release -o out
```

`make_art.py` draws the pixel art, makes the icon and downloads the fonts (Audiowide for Earl's speech, Righteous for titles; both SIL Open Font License 1.1).

## Tests

```
cd tests/Tmtys.Core.Tests
dotnet run
```
