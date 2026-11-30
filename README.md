# Take Me To Your Speaker

A free, portable Windows program that helps you fix your mic and your speakers or headset, in plain words.
Earl E. Adopter, a totally normal human (with a third eye and a UFO under a tarp), helps you.

Not released yet.

- Checks your sound and tells you the fix. Small fixes (pick the right device, unmute, volume) happen only
  after you click, and each one has an Undo button.
- Never installs drivers, never changes sound effects or Windows settings that are not about the fix you clicked.
- Sends nothing by itself. Your mic sound stays on this PC; the test recording is never saved.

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
