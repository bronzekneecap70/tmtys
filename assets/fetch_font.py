"""Downloads the fonts at build time (they are not stored in the repository).

Audiowide by Astigmatic (Earl's speech) and Righteous by Astigmatic (program titles),
both SIL Open Font License 1.1, from the Google Fonts repository.
The files are pinned to one commit and checked with SHA-256, so the build always gets
exactly these bytes. The license text is built into the program next to the font.
"""
import hashlib
import os
import urllib.request

COMMIT = "5026800714d07231937d92eb4cceabf06e05d74e"
BASE = f"https://raw.githubusercontent.com/google/fonts/{COMMIT}/ofl/"
# local name -> (path in the Google Fonts repository, SHA-256)
FILES = {
    "Audiowide-Regular.ttf": ("audiowide/Audiowide-Regular.ttf", "c7c0f2b0f6fad8c623e31772ce79f94a4edb9321ffce9fce978ea892d20ae730"),
    "Audiowide-OFL.txt": ("audiowide/OFL.txt", "4fe01b13ffb41faa8f030d84843a95dab32792dfeeca7c072abbfd3f4d6896ad"),
    "Righteous-Regular.ttf": ("righteous/Righteous-Regular.ttf", "2ffb3fe5c27d7e6571210b800448c4e234e651b46c6b4426c1bb567e5341348a"),
    "Righteous-OFL.txt": ("righteous/OFL.txt", "1c5bc055869d5e9151ec7774082727db720ec4293c65be67f91a4bdcaeb02998"),
}
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts")


def _sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def fetch() -> None:
    os.makedirs(OUT, exist_ok=True)
    for name, (remote, expected) in FILES.items():
        path = os.path.join(OUT, name)
        if os.path.exists(path):
            with open(path, "rb") as f:
                if _sha256(f.read()) == expected:
                    continue
        with urllib.request.urlopen(BASE + remote, timeout=60) as response:
            data = response.read()
        if _sha256(data) != expected:
            raise SystemExit(f"{name}: checksum does not match. Build stopped.")
        with open(path, "wb") as f:
            f.write(data)


if __name__ == "__main__":
    fetch()
