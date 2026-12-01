"""Holiday costumes for Earl E. Adopter and his UFO (owner approved: concept sheet "holiday-preview").
Costumes are layers drawn over Earl's real pixel art from make_art.py.

Outputs:
  holiday_preview.png                        all costumes side by side (for review)
  ../src/Tmtys.App/Art/EarlHolidayArt.cs     frames "<frame>@<holiday>" as data for the app

Holiday frames are 12 art pixels wider on the left (the Thanksgiving turkey) and 14 taller on top (hats).
Earl stands at the same place: the frames line up at the bottom right, like the normal frames.
"""
import os
from PIL import Image, ImageDraw
import make_art as base

HERE = os.path.dirname(os.path.abspath(__file__))
LEFT, TOP = 12, 14          # extra room for costumes
W, H = 46, 60               # Earl's normal frame (59 rows + 1 free row for the bounce)
PAD = 16
OUTLINE = base.PAL["K"]

RED, WHITE, GREEN, DGREEN, GOLD, BLUE = (214, 52, 52), (246, 244, 238), (58, 160, 80), (30, 110, 55), (240, 196, 60), (50, 90, 200)
HOLIDAYS = ["halloween", "christmas", "newyear", "valentine", "stpatrick", "easter", "july4", "thanksgiving"]


# ---------- Earl's "costume" for Halloween: his real face (he says it is a costume) ----------
def alien_canvas():
    c = base.earl()
    g = [[ch if ch != "K" else "." for ch in row] for row in c.g]

    def put(x, y, ch):
        if 0 <= y < len(g) and 0 <= x < len(g[0]): g[y][x] = ch
    for y in range(0, 10):
        for x in range(9, 36): put(x, y, ".")
    for y, (a, b) in zip(range(3, 11), [(16, 25), (14, 27), (13, 28), (12, 29), (12, 29), (11, 30), (11, 30), (11, 30)]):
        for x in range(a, b + 1): put(x, y, "G")
    for y in range(14, 19):
        for x in range(11, 31):
            if g[y][x] in "kW": put(x, y, "G")
    for x in range(9, 11): put(x, 14, "."); put(x, 15, "." if g[15][x] == "k" else g[15][x])
    for x in range(31, 33): put(x, 14, "."); put(x, 15, "." if g[15][x] == "k" else g[15][x])
    for y, (a, b) in zip(range(14, 19), [(14, 17), (13, 18), (13, 18), (14, 18), (15, 17)]):
        for x in range(a, b + 1): put(x, y, "k")
    for y, (a, b) in zip(range(14, 19), [(24, 27), (23, 28), (23, 28), (23, 27), (24, 26)]):
        for x in range(a, b + 1): put(x, y, "k")
    put(15, 15, "W"); put(25, 15, "W")
    for y in range(17, 22):
        for x in range(10, 32):
            if g[y][x] == "M": put(x, y, "G")
    swap = {"F": "A", "f": "a", "c": "L", "J": "A", "j": "a", "B": "a", "S": "A", "R": "E", "W": "D"}
    for y in range(24, len(g)):
        for x in range(len(g[0])):
            if g[y][x] in swap and not (4 <= x <= 11 and 32 <= y <= 42): g[y][x] = swap[g[y][x]]
    c.g = g
    c.outline()
    return c


def rows_img(rs):
    return base.to_img(rs, 1)


# ---------- layers ----------
class L:
    def __init__(s, w, h): s.im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); s.d = ImageDraw.Draw(s.im)
    def r(s, x0, y0, x1, y1, c): s.d.rectangle([x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD], fill=c)
    def p(s, x, y, c): s.r(x, y, x, y, c)
    def poly(s, pts, c): s.d.polygon([(x + PAD, y + PAD) for x, y in pts], fill=c)
    def ell(s, x0, y0, x1, y1, c): s.d.ellipse([x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD], fill=c)


def outlined(layer):
    im = layer.copy(); px = layer.load(); out = im.load(); w, h = im.size
    for y in range(h):
        for x in range(w):
            if px[x, y][3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3]:
                    out[x, y] = OUTLINE + (255,); break
    return im


def recolor_where(img, fn):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            c = px[x, y]
            if c[3]:
                n = fn(x, y, c[:3])
                if n: px[x, y] = n + (255,)


def compose(b, box, behind=None, front=None, recolor=None):
    """Layers over a base image; then cut to box = (left, top, right, bottom) in the base's own pixels."""
    w, h = b.width + 2 * PAD, b.height + 2 * PAD
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    if behind:
        l = L(w, h); behind(l); out.alpha_composite(outlined(l.im))
    b = b.copy()
    if recolor: recolor(b)
    out.alpha_composite(b, (PAD, PAD))
    if front:
        l = L(w, h); front(l); out.alpha_composite(outlined(l.im))
    x0, y0, x1, y1 = box
    return out.crop((x0 + PAD, y0 + PAD, x1 + PAD, y1 + PAD))


def santa_hat(l, x0, x1, ybase, tipx, tipy):
    l.poly([(x0, ybase), (x1, ybase), (tipx, tipy)], RED)
    l.r(x0 - 1, ybase - 1, x1 + 1, ybase + 1, WHITE)
    l.ell(tipx - 2, tipy - 2, tipx + 2, tipy + 2, WHITE)


def party_hat(l, cx, ybase, h=10, w=4):
    l.poly([(cx - w, ybase), (cx + w, ybase), (cx, ybase - h)], (90, 120, 230))
    for i, yy in enumerate(range(ybase - h + 3, ybase, 3)):
        half = int(w * (yy - (ybase - h)) / h)
        l.r(cx - half, yy, cx + half, yy, (250, 210, 70) if i % 2 else (240, 90, 140))
    l.ell(cx - 1, ybase - h - 2, cx + 1, ybase - h, (250, 210, 70))


def top_hat(l, x0, x1, ybase, h, col, band, buckle=GOLD):
    l.r(x0 - 2, ybase - 1, x1 + 2, ybase, col)
    l.r(x0, ybase - h, x1, ybase - 1, col)
    l.r(x0, ybase - 4, x1, ybase - 3, band)
    cx = (x0 + x1) // 2
    l.r(cx - 1, ybase - 5, cx + 1, ybase - 2, buckle); l.p(cx, ybase - 4, band)


def bunny_ears(l, xa, xb, ybase, h=11):
    for x in (xa, xb):
        l.ell(x - 2, ybase - h, x + 2, ybase, WHITE)
        l.r(x, ybase - h + 3, x, ybase - 2, (244, 170, 190))


def heart(l, cx, cy, s, col):
    l.ell(cx - s, cy - s, cx, cy, col); l.ell(cx, cy - s, cx + s, cy, col)
    l.poly([(cx - s, cy - s // 2 + 1), (cx + s, cy - s // 2 + 1), (cx, cy + s)], col)


def shamrock(l, cx, cy, col=GREEN):
    for dx, dy in ((-2, 0), (2, 0), (0, -2)): l.ell(cx + dx - 1, cy + dy - 1, cx + dx + 1, cy + dy + 1, col)
    l.r(cx, cy + 1, cx, cy + 3, DGREEN)


def costume(h, b, dy=0):
    """Earl's costume for holiday h over base image b. dy moves the layers down (the idle bounce)."""
    box = (-LEFT, -TOP, W, H)
    if h == "christmas":
        def rc(img):
            def f(x, y, c):
                y -= dy
                if 27 <= y <= 40 and 8 <= x <= 39 and c in ((196, 70, 58), (122, 40, 34)):
                    if y in (30, 31, 37, 38): return WHITE if (x + y) % 2 else RED
                    if y in (33, 34) and x % 4 == 0: return WHITE
                    return (40, 130, 70)
                return None
            recolor_where(img, f)
        return compose(b, box, recolor=rc, front=lambda l: (l.p(17, 32 + dy, GOLD), l.p(24, 35 + dy, GOLD)))
    if h == "newyear":
        return compose(b, box, front=lambda l: party_hat(l, 22, 1 + dy, 11, 5))
    if h == "valentine":
        def rc(img):
            def f(x, y, c):
                y -= dy
                if 14 <= y <= 18 and 9 <= x <= 32:
                    if c == (30, 24, 20): return (230, 60, 110)
                    if c == (250, 246, 236): return (255, 170, 200)
                return None
            recolor_where(img, f)
        return compose(b, box, recolor=rc, front=lambda l: (heart(l, 16, 16 + dy, 3, (240, 110, 150)), heart(l, 26, 16 + dy, 3, (240, 110, 150))))
    if h == "stpatrick":
        return compose(b, box, front=lambda l: (top_hat(l, 13, 30, 9 + dy, 12, DGREEN, (20, 60, 30)), shamrock(l, 22, 31 + dy)))
    if h == "easter":
        def front(l):
            bunny_ears(l, 15, 27, 2 + dy, 12)
            l.ell(2, 30 + dy, 13, 43 + dy, (190, 225, 245)); l.r(3, 36 + dy, 12, 37 + dy, (176, 180, 188))
            for x in range(4, 12, 3): l.p(x, 36 + dy, [RED, GOLD, GREEN][x % 3])
            l.ell(5, 31 + dy, 10, 35 + dy, (150, 214, 232))
        return compose(b, box, front=front)
    if h == "july4":
        def front(l):
            l.poly([(12, 24 + dy), (30, 24 + dy), (21, 32 + dy)], RED)
            for y in (26, 28): l.r(14 + (y - 24), y + dy, 28 - (y - 24), y + dy, WHITE)
            l.r(17, 24 + dy, 21, 25 + dy, BLUE)
        return compose(b, box, front=front)
    if h == "thanksgiving":
        def front(l):
            l.ell(-6, 30 + dy, 13, 44 + dy, (170, 100, 45)); l.ell(-4, 31 + dy, 11, 38 + dy, (200, 130, 60))
            l.r(-8, 34 + dy, -4, 36 + dy, (210, 150, 80)); l.ell(-10, 33 + dy, -7, 37 + dy, WHITE)
            l.r(11, 39 + dy, 15, 41 + dy, (210, 150, 80)); l.ell(14, 38 + dy, 17, 42 + dy, WHITE)
            l.r(19, 22 + dy, 22, 23 + dy, (20, 16, 16))  # open mouth: a whole turkey, of course
        return compose(b, box, front=front)
    return compose(b, box)  # halloween: the base is already his "costume"


def ufo_costume(h, b):
    box = (0, 0, b.width, b.height)
    if h == "christmas":
        def front(l):
            for i, x in enumerate(range(3, 44, 3)): l.p(x, 13, [RED, GREEN, GOLD, BLUE][i % 4])
        return compose(b, box, front=front)
    return None


# ---------- image -> character rows ----------
def to_rows(img, palette):
    """palette maps (r,g,b) -> char; new colors get new characters."""
    free = iter("0123456789bdehilmnpqrsuvwxzHINPQUVXZ#$%&*+=?@")
    rs = []
    px = img.load()
    for y in range(img.height):
        row = []
        for x in range(img.width):
            c = px[x, y]
            if c[3] < 128: row.append("."); continue
            rgb = c[:3]
            if rgb not in palette:
                used = set(palette.values())
                ch = next(ch for ch in free if ch not in used)
                palette[rgb] = ch
            row.append(palette[rgb])
        rs.append("".join(row))
    return rs


def frames():
    palette = {v: k for k, v in base.PAL.items()}
    out = {}
    normal = base.earl_frames()
    for h in HOLIDAYS:
        if h == "halloween":
            alien = base.rows(alien_canvas()) + ["." * W]
            ok = rows_img(alien); idle = rows_img(base.shift_down(alien)); slip = ok
        else:
            ok, idle, slip = (rows_img(normal[n]) for n in ("earl_ok", "earl_idle", "earl_slip"))
        out[f"earl_ok@{h}"] = to_rows(costume(h, ok), palette)
        out[f"earl_idle@{h}"] = to_rows(costume(h, idle, dy=1), palette)
        out[f"earl_slip@{h}"] = to_rows(costume(h, slip), palette)
        for u in ("ufo_a", "ufo_b"):
            img = ufo_costume(h, rows_img(base.ufo_frames()[u]))
            if img is not None: out[f"{u}@{h}"] = to_rows(img, palette)
    return out, {ch: rgb for rgb, ch in palette.items()}


def write_cs(fr, colors):
    lines = ["// <auto-generated> by assets/make_holiday_art.py. Do not edit by hand. </auto-generated>",
             "namespace Tmtys.App.Art;", "",
             "/// <summary>Earl's holiday costumes: frame name + \"@\" + holiday. '.' is transparent; other characters map to Colors.</summary>",
             "public static class EarlHolidayArt", "{",
             f"    /// <summary>Holiday frames have this many extra art pixels on the left and on top (for the costume).</summary>",
             f"    public const int ExtraLeft = {LEFT}, ExtraTop = {TOP};", "",
             "    public static readonly IReadOnlyDictionary<string, string[]> Frames = new Dictionary<string, string[]>",
             "    {"]
    for name, rs in fr.items():
        lines.append(f'        ["{name}"] = new[]')
        lines.append("        {")
        lines += [f'            "{r}",' for r in rs]
        lines.append("        },")
    lines += ["    };", "",
              "    public static readonly IReadOnlyDictionary<char, int> Colors = new Dictionary<char, int>", "    {"]
    used = sorted({ch for rs in fr.values() for r in rs for ch in r} - {"."})
    for ch in used:
        r, g, b = colors[ch]
        lines.append(f"        ['{ch}'] = 0x{r:02X}{g:02X}{b:02X},")
    lines += ["    };", "}"]
    with open(os.path.join(HERE, "..", "src", "Tmtys.App", "Art", "EarlHolidayArt.cs"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


def write_preview(fr, colors):
    def img(rs, s):
        im = Image.new("RGBA", (len(rs[0]) * s, len(rs) * s), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        for y, r in enumerate(rs):
            for x, ch in enumerate(r):
                if ch != ".": d.rectangle([x * s, y * s, x * s + s - 1, y * s + s - 1], fill=colors[ch])
        return im
    s = 4
    cell = ((W + LEFT) * s + 20, (H + TOP) * s + 20)
    out = Image.new("RGB", (cell[0] * len(HOLIDAYS), cell[1]), (242, 230, 204))
    for i, h in enumerate(HOLIDAYS):
        e = img(fr[f"earl_ok@{h}"], s)
        out.paste(e, (i * cell[0] + 10, 10), e)
    out.save(os.path.join(HERE, "holiday_preview.png"))


if __name__ == "__main__":
    fr, colors = frames()
    assert all(len(rs) == H + TOP and all(len(r) == W + LEFT for r in rs) for n, rs in fr.items() if n.startswith("earl")), "Earl holiday frames must all be the same size"
    write_cs(fr, colors)
    write_preview(fr, colors)
    print(len(fr), "frames,", len(colors), "colors")
