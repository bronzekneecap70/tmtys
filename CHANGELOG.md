# Change log

## 1.1.4

- Now built on .NET 10, Microsoft's current long-term version, so it gets Windows security fixes again (support for .NET 8 ended in November 2026).

## 1.1.3

- Fix: "Start with Windows" starts the program hidden in the tray again. Before, the window opened.
- Fix: a second start of the program no longer ends with an error in the background. The open copy comes to the front.
- The build machine now checks these starts on each build.

## 1.1.2

- Fix: the Headphone Test uses Windows spatial sound again when it is on (real 3D places). The check failed with "Specified cast is not valid" and always fell back to the stereo estimate.

## 1.1.1

- Fix: the "Unplugged" note no longer comes up when you click Turn off (or Undo) in the program. Nothing was unplugged then.
- Fix: the update window shows the list of changes as plain text (no stray ** marks).
- New: a "What's New" pop-up after each update. It does not lock the window.

## 1.1.0

- Who Is Listening shows the mic each app uses now. An **OTHER MIC** tag shows when an app does not use the mic that Windows uses.
- New corner card: when Windows, a game or another app moves your sound or your mic to another device, Earl asks **Put it back** or **Keep it**. Turn it off in Settings > New Device Notifications.

## 1.0.1

- New program icon: Earl on a dark tile with a mustard edge, like the rest of the Pixel Posse.

## 1.0.0 - first public release

- Quick Check: one click before a game or a call, with Fix, Fix all and Ignore.
- My Devices: pick the mic and speaker Windows uses, unmute, turn devices off and on.
- Setups: Gaming, Meeting and Music, with your own names and pixel icons.
- Mic Test: level bar, 5 second recording (memory only), Mic Level Helper, Who Is Listening.
- Headphone Test: 6 places, test volume, Sound Check (bass, middle, highs, balance).
- Fix My Problem: Nobody Hears Me, I Hear Nothing, Too Quiet, Echo, Friends Hear My Game.
- App Volumes: the volume of each app that plays sound now.
- Mute key (Ctrl+Alt+M), tray icon, new device card, unplug note, Start with Windows.
- One blue Undo for every change, light and dark themes, holiday costumes, Check for updates.
