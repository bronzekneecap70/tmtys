"""Builds the pixel art for Take Me To Your Speaker (original design): Earl E. Adopter and his UFO
(it is under a tarp, so nobody can see it).

Outputs:
  art_preview.png   all frames side by side (preview for review)
  app.ico           icon for the .exe (Earl's head on a dark tile with a mustard edge)
  ../src/Tmtys.App/Art/EarlArt.cs   all frames as data for the app
Also downloads the speech font (fetch_font.py).
"""
import os
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))

PAL = {
    "K": (59, 42, 30),     # outline dark brown
    "G": (150, 200, 112),  # alien skin
    "g": (104, 156, 82),   # skin shadow
    "W": (250, 246, 236),  # eye white / shine
    "k": (30, 24, 20),     # pupil, glasses frame
    "Y": (217, 168, 60),   # mustard beanie
    "y": (176, 128, 40),   # beanie shadow
    "M": (122, 78, 44),    # fake mustache
    "F": (196, 70, 58),    # flannel red
    "f": (122, 40, 34),    # flannel dark line
    "J": (60, 96, 150),    # skinny jeans
    "j": (42, 70, 116),
    "S": (246, 240, 228),  # sneakers
    "R": (232, 70, 58),    # pop red
    "B": (47, 111, 214),   # pop blue
    "E": (58, 166, 85),    # pop green
    "O": (214, 120, 52),   # headphones orange
    "o": (160, 86, 36),
    "A": (176, 180, 188),  # mic / UFO silver
    "D": (150, 214, 232),  # UFO glass dome
    "a": (120, 124, 134),
    "C": (240, 226, 196),  # latte cup
    "c": (150, 104, 66),   # cup sleeve
    "T": (150, 120, 84),   # tarp
    "t": (112, 88, 60),
    "L": (247, 197, 49),   # pop yellow
}

class Canvas:
    def __init__(s, w, h): s.w, s.h, s.g = w, h, [["."] * w for _ in range(h)]
    def p(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h: s.g[y][x] = c
    def r(s, x0, y0, x1, y1, c):
        for y in range(y0 + 1, y1 + 2):  # +1: keep a top row free for the outline
            for x in range(x0, x1 + 1): s.p(x, y, c)
    def outline(s):
        out = [row[:] for row in s.g]
        for y in range(s.h):
            for x in range(s.w):
                if s.g[y][x] != ".": continue
                for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)):
                    nx, ny = x+dx, y+dy
                    if 0 <= nx < s.w and 0 <= ny < s.h and s.g[ny][nx] != ".":
                        out[y][x] = "K"; break
        s.g = out
    def img(s, scale):
        im = Image.new("RGBA", (s.w*scale, s.h*scale), (0,0,0,0))
        d = ImageDraw.Draw(im)
        for y in range(s.h):
            for x in range(s.w):
                c = s.g[y][x]
                if c != ".":
                    d.rectangle([x*scale, y*scale, x*scale+scale-1, y*scale+scale-1], fill=PAL[c])
        return im

def earl(slip=False):
    c = Canvas(46, 59)
    # head (big humanoid head)
    c.r(12, 8, 29, 22, "G"); c.r(13, 23, 28, 23, "G"); c.r(11, 10, 11, 20, "G"); c.r(30, 10, 30, 20, "G")
    c.r(11, 17, 13, 22, "g"); c.r(28, 21, 29, 23, "g")
    # ears (human-like, too small)
    c.r(10, 14, 10, 17, "g"); c.r(31, 14, 31, 17, "g")
    # slouchy beanie
    c.r(12, 1, 29, 8, "Y"); c.r(14, 0, 27, 0, "Y"); c.r(26, 2, 32, 6, "Y"); c.r(31, 7, 33, 8, "Y")
    c.r(11, 7, 30, 8, "y")
    for x in range(12, 30, 3): c.r(x, 7, x, 8, "Y")
    # third eye on forehead, peeking over glasses
    c.r(19, 10, 22, 12, "W"); c.r(20, 11, 21, 11, "k")
    # thick glasses
    c.r(12, 13, 19, 17, "k"); c.r(22, 13, 29, 17, "k"); c.r(20, 14, 21, 14, "k")
    c.r(13, 14, 18, 16, "W"); c.r(23, 14, 28, 16, "W")
    c.r(15, 15, 16, 16, "k"); c.r(25, 15, 26, 16, "k")
    c.r(10, 14, 11, 14, "k"); c.r(30, 14, 31, 14, "k")
    # crooked fake mustache (tilted, one side falling off)
    if slip:  # the fake mustache slips down and to the side
        c.r(17, 20, 23, 20, "M"); c.r(21, 21, 28, 21, "M"); c.r(27, 22, 30, 22, "M")
    else:
        c.r(15, 18, 20, 18, "M"); c.r(18, 19, 25, 19, "M"); c.r(24, 20, 27, 20, "M"); c.r(14, 17, 15, 17, "M")
    if not slip:
        c.r(19, 21, 22, 21, "k")
    else:
        c.r(19, 19, 21, 19, "k")  # mouth shows where the mustache was
    # neck
    c.r(18, 24, 23, 25, "g")
    # flannel torso
    c.r(13, 26, 28, 39, "F")
    for y in range(27, 40, 4): c.r(13, y, 28, y, "f")
    for x in range(15, 29, 4): c.r(x, 26, x, 39, "f")
    c.r(19, 26, 22, 28, "W")  # undershirt V
    c.r(20, 29, 21, 39, "f")
    # retro headphones around neck
    c.r(14, 24, 27, 24, "O"); c.r(12, 23, 14, 27, "O"); c.r(27, 23, 29, 27, "O")
    c.r(12, 26, 14, 27, "o"); c.r(27, 26, 29, 27, "o")
    # left arm + oat milk latte
    c.r(9, 27, 12, 36, "F"); c.r(9, 30, 12, 30, "f"); c.r(9, 34, 12, 34, "f")
    c.r(9, 37, 12, 38, "G")
    c.r(5, 33, 10, 40, "C"); c.r(5, 36, 10, 37, "c"); c.r(4, 32, 11, 32, "W")
    # right arm raised with vintage mic
    c.r(29, 27, 34, 31, "F"); c.r(35, 23, 38, 31, "F"); c.r(35, 27, 38, 27, "f")
    c.r(35, 20, 38, 22, "G")
    c.r(36, 17, 37, 19, "a"); c.r(34, 12, 39, 16, "A"); c.r(35, 11, 38, 11, "A")
    for x in range(35, 39, 2): c.r(x, 13, x, 15, "a")
    c.r(34, 16, 39, 16, "L")
    # belt + skinny jeans (rolled cuffs)
    c.r(14, 40, 27, 40, "c")
    c.r(14, 41, 19, 51, "J"); c.r(22, 41, 27, 51, "J"); c.r(18, 41, 19, 51, "j"); c.r(26, 41, 27, 51, "j")
    c.r(14, 50, 19, 51, "B"); c.r(22, 50, 27, 51, "B")
    # sneakers with pop stripe
    c.r(12, 52, 20, 55, "S"); c.r(21, 52, 29, 55, "S")
    c.r(13, 53, 18, 53, "R"); c.r(22, 53, 27, 53, "R"); c.r(12, 55, 20, 55, "k"); c.r(21, 55, 29, 55, "k")
    c.outline()
    return c

def ufo(blink=False):
    c = Canvas(46, 26)
    # glass dome (fully visible, with a shine)
    c.r(16, 2, 29, 9, "D"); c.r(18, 1, 27, 1, "D"); c.r(18, 3, 20, 5, "W")
    # big silver saucer body with rim lights
    c.r(6, 10, 39, 13, "A"); c.r(2, 14, 43, 17, "A"); c.r(6, 18, 39, 19, "a")
    lights = "LEBR" if blink else "RLEB"   # the lights take turns (blink)
    for i, x in enumerate(range(5, 42, 6)): c.r(x, 15, x+1, 16, lights[i % 4])
    # small tarp that hides almost nothing (draped over one side)
    c.r(22, 9, 34, 12, "T"); c.r(26, 13, 37, 20, "T"); c.r(28, 21, 33, 21, "T")
    for x in range(24, 36, 4): c.r(x, 10, x, 20, "t")
    # landing legs
    c.r(9, 20, 10, 23, "a"); c.r(35, 20, 36, 23, "a"); c.r(8, 23, 11, 23, "a"); c.r(34, 23, 37, 23, "a")
    c.outline()
    return c

STRIPE = [(232, 70, 58), (247, 197, 49), (58, 166, 85), (47, 111, 214)]


def rows(c):
    return ["".join(r) for r in c.g]


def shift_down(rs, n=1):
    w = len(rs[0])
    return ["." * w] * n + rs[:-n]


def earl_frames():
    ok = earl()
    base = rows(ok) + ["." * ok.w]          # one free row at the bottom for the bounce
    frames = {"earl_ok": base, "earl_idle": shift_down(base)}
    slip = earl(slip=True)
    frames["earl_slip"] = rows(slip) + ["." * slip.w]
    frames["earl_bust"] = bust_rows(ok)
    return frames


def bust_rows(c):
    """Head and shoulders with the headphones: the top 34 rows, without the latte and the mic hand."""
    rs = [r[7:35] for r in rows(c)[:34]]
    # the last column has the edge of the mic below the beanie: leave it out
    return [r if y < 10 else r[:-1] + "." for y, r in enumerate(rs)]


def ufo_frames():
    return {"ufo_a": rows(ufo()), "ufo_b": rows(ufo(blink=True))}


def write_cs(frames):
    lines = ["// <auto-generated> by assets/make_art.py. Do not edit by hand. </auto-generated>",
             "namespace Tmtys.App.Art;", "",
             "/// <summary>Earl E. Adopter and his UFO. '.' is transparent; other characters map to Colors.</summary>",
             "public static class EarlArt", "{",
             "    public static readonly IReadOnlyDictionary<string, string[]> Frames = new Dictionary<string, string[]>",
             "    {"]
    for name, rs in frames.items():
        lines.append(f'        ["{name}"] = new[]')
        lines.append("        {")
        lines += [f'            "{r}",' for r in rs]
        lines.append("        },")
    lines.append("    };")
    lines.append("")
    lines.append("    public static readonly IReadOnlyDictionary<char, int> Colors = new Dictionary<char, int>")
    lines.append("    {")
    used = sorted({ch for rs in frames.values() for r in rs for ch in r} - {"."})
    for ch in used:
        r, g, b = PAL[ch]
        lines.append(f"        ['{ch}'] = 0x{r:02X}{g:02X}{b:02X},")
    lines.append("    };")
    lines.append("}")
    path = os.path.join(HERE, "..", "src", "Tmtys.App", "Art", "EarlArt.cs")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


def to_img(rs, scale):
    im = Image.new("RGBA", (len(rs[0]) * scale, len(rs) * scale), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for y, r in enumerate(rs):
        for x, ch in enumerate(r):
            if ch != ".":
                d.rectangle([x * scale, y * scale, x * scale + scale - 1, y * scale + scale - 1], fill=PAL[ch])
    return im


def write_preview(frames):
    imgs = [to_img(rs, 5) for rs in frames.values()]
    w = sum(i.width for i in imgs) + 20 * (len(imgs) + 1)
    h = max(i.height for i in imgs) + 60
    out = Image.new("RGB", (w, h), (242, 230, 204))
    d = ImageDraw.Draw(out)
    for i, col in enumerate(STRIPE):
        d.rectangle([0, i * 5, w, i * 5 + 4], fill=col)
    x = 20
    for im in imgs:
        out.paste(im, (x, h - im.height - 20), im)
        x += im.width + 20
    out.save(os.path.join(HERE, "art_preview.png"))


def write_icon(frames):
    """Earl's head (beanie to chin, no mic) on a dark tile with a 1-pixel mustard edge and cut corners
    (the family icon style)."""
    rs = [r[8:34] for r in frames["earl_ok"][:26]]   # head columns only: the mic is to the right
    head = to_img(rs, 1)
    n = 32
    card, edge = (30, 22, 16), PAL["Y"]   # deep brown, mustard
    tile = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    for y in range(n):
        for x in range(n):
            corner = min(x, n - 1 - x) + min(y, n - 1 - y)
            if corner >= 2:
                on_edge = min(x, n - 1 - x, y, n - 1 - y) == 0 or corner == 2
                tile.putpixel((x, y), (edge if on_edge else card) + (255,))
    inner = Image.new("RGBA", (n - 2, n - 2), (0, 0, 0, 0))
    inner.paste(head, ((n - 2 - head.width) // 2, n - 2 - head.height), head)
    tile.alpha_composite(inner, (1, 1))
    for y in range(n):
        for x in range(n):
            if tile.getpixel((x, y))[3] and (min(x, n - 1 - x, y, n - 1 - y) == 0
                                             or min(x, n - 1 - x) + min(y, n - 1 - y) == 2):
                tile.putpixel((x, y), edge + (255,))
    sizes = [16, 24, 32, 48, 64, 128, 256]
    big = tile.resize((256, 256), Image.NEAREST)
    big.save(os.path.join(HERE, "app.ico"), sizes=[(s, s) for s in sizes])
    big.save(os.path.join(HERE, "icon_256.png"))


def write_mascot_set(frames):
    """Family rule 9: bust, full body and icon as PNG files (assets/mascot)."""
    out = os.path.join(HERE, "mascot")
    os.makedirs(out, exist_ok=True)
    to_img(frames["earl_bust"], 8).save(os.path.join(out, "earl-bust.png"))
    to_img(frames["earl_ok"], 8).save(os.path.join(out, "earl-full.png"))
    to_img(frames["ufo_a"], 8).save(os.path.join(out, "ufo.png"))


def main():
    frames = {**earl_frames(), **ufo_frames()}
    widths = {len(r) for rs in frames.values() for r in rs}
    write_cs(frames)
    write_preview(frames)
    write_icon(frames)
    write_mascot_set(frames)
    import shutil
    shutil.copyfile(os.path.join(HERE, "icon_256.png"), os.path.join(HERE, "mascot", "earl-icon.png"))
    import fetch_font
    fetch_font.fetch()


if __name__ == "__main__":
    main()
