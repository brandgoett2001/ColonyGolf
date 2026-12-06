"""v0.8 art: wind arrow (flight/overlay), windsock in three fill stages, and the
four seasonal major trophies (spring, summer, autumn, winter ribbons).
Drawn from scratch with Pillow (CC0, like the rest of the mod's art).
Run: python3 art/make_art_v08.py   (make_art.py also calls make_all()).
"""
import math
import os
from PIL import Image, ImageDraw

from make_art import TEX, SS, OUTLINE, WHITE, canvas, s, shadow
from make_art_v05 import finish_clean, draw_trophy, GOLD, GOLD_DARK, GOLD_LIGHT, WOOD_DARK
from make_art_v07 import rect_canvas, finish_rect, ORANGE, ORANGE_DARK, STEEL, STEEL_DARK

B = os.path.join(TEX, "Things/Building/ColonyGolf")
MOTE = os.path.join(TEX, "Things/Mote")

SOCK_WHITE = (244, 242, 232, 255)
SOCK_WHITE_SHADE = (214, 212, 202, 255)
SOCK_ORANGE = (240, 126, 36, 255)
SOCK_ORANGE_SHADE = (196, 92, 22, 255)


# ---- Wind arrow -------------------------------------------------------------------

def make_wind_arrow():
    """Points up (north); the game rotates it to the wind's heading. 64x128, soft white with a dark edge."""
    w, h = 64, 128
    img = rect_canvas(w, h)
    d = ImageDraw.Draw(img)
    pts = [(32, 6), (58, 52), (42, 52), (42, 118), (22, 118), (22, 52), (6, 52)]
    outline = [(32, 0), (64, 56), (46, 56), (46, 124), (18, 124), (18, 56), (0, 56)]
    d.polygon([tuple(s(p)) for p in outline], fill=OUTLINE)
    d.polygon([tuple(s(p)) for p in pts], fill=(236, 246, 255, 235))
    # a lighter stripe down the shaft and the left half of the head for a little depth
    d.polygon([tuple(s(p)) for p in [(32, 12), (32, 52), (10, 52)]], fill=(255, 255, 255, 240))
    d.polygon([tuple(s(p)) for p in [(32, 12), (54, 52), (32, 52)]], fill=(196, 218, 240, 235))
    d.rectangle(s((22, 52, 32, 118)), fill=(255, 255, 255, 240))
    d.rectangle(s((32, 52, 42, 118)), fill=(196, 218, 240, 235))
    finish_rect(img, w, h, os.path.join(MOTE, "ColonyGolf_WindArrow.png"))


# ---- Windsock ---------------------------------------------------------------------

def sock_path(length, mouth, tip, sag, n=40):
    """Centerline points (x, y) and half-height for a streaming sock starting at the pole ring (128, 128)."""
    pts = []
    for i in range(n + 1):
        t = i / n
        x = 128 + length * t
        y = 128 + sag * t * t
        half = mouth + (tip - mouth) * t
        pts.append((x, y, half))
    return pts


def draw_sock(d, length, mouth, tip, sag, bands):
    path = sock_path(length, mouth, tip, sag)
    # outline hull
    top = [(x, y - hh - 4) for x, y, hh in path]
    bot = [(x, y + hh + 4) for x, y, hh in reversed(path)]
    d.polygon([tuple(s(p)) for p in top + bot], fill=OUTLINE)
    n = len(path) - 1
    for b in range(bands):
        i0 = int(round(b * n / bands))
        i1 = int(round((b + 1) * n / bands))
        seg = path[i0:i1 + 1]
        top = [(x, y - hh) for x, y, hh in seg]
        bot = [(x, y + hh) for x, y, hh in reversed(seg)]
        color = SOCK_ORANGE if b % 2 == 0 else SOCK_WHITE
        shade = SOCK_ORANGE_SHADE if b % 2 == 0 else SOCK_WHITE_SHADE
        d.polygon([tuple(s(p)) for p in top + bot], fill=color)
        # shading along the lower half of each band
        mid = [(x, y + hh * 0.25) for x, y, hh in seg]
        low = [(x, y + hh) for x, y, hh in reversed(seg)]
        d.polygon([tuple(s(p)) for p in mid + low], fill=shade)
    # open mouth at the tip (dark hole)
    x, y, hh = path[-1]
    d.ellipse(s((x - hh * 0.35, y - hh * 0.8, x + hh * 0.35, y + hh * 0.8)), fill=(70, 50, 40, 255))


def make_windsock(stage):
    img = canvas(256)
    d = ImageDraw.Draw(img)
    # Pole base: a round steel footing, seen from above, with the pole top and mounting ring.
    d.ellipse(s((108, 108, 148, 148)), fill=OUTLINE)
    d.ellipse(s((112, 112, 144, 144)), fill=STEEL_DARK)
    d.ellipse(s((114, 113, 140, 138)), fill=STEEL)
    if stage == 2:
        draw_sock(d, 104, 22, 11, 0, 5)
    elif stage == 1:
        draw_sock(d, 74, 21, 10, 14, 4)
    else:
        # limp: the sock hangs from the ring in a short drooping stub
        draw_sock(d, 34, 17, 9, 12, 3)
    # ring over the sock mouth
    d.ellipse(s((118, 118, 138, 138)), fill=OUTLINE)
    d.ellipse(s((121, 121, 135, 135)), fill=STEEL)
    d.ellipse(s((124, 124, 132, 132)), fill=STEEL_DARK)
    img = shadow(img, blur=4, offset=(3, 4), alpha=70)
    finish_clean(img, 256, os.path.join(B, f"Windsock_{stage}.png"))


# ---- Major trophies ---------------------------------------------------------------

SEASONS = {
    "Spring": dict(ribbon=(238, 142, 178, 255), ribbon_dark=(188, 96, 134, 255), gem=(150, 214, 120, 255)),
    "Summer": dict(ribbon=(246, 176, 48, 255), ribbon_dark=(196, 126, 24, 255), gem=(255, 214, 80, 255)),
    "Autumn": dict(ribbon=(208, 94, 40, 255), ribbon_dark=(150, 62, 24, 255), gem=(232, 140, 50, 255)),
    "Winter": dict(ribbon=(110, 170, 232, 255), ribbon_dark=(70, 122, 188, 255), gem=(200, 232, 255, 255)),
}


def emblem(d, season, cx, cy, col):
    """A tiny seasonal emblem on the plate: blossom, sun, leaf or snowflake."""
    if season == "Spring":
        for k in range(5):
            a = math.radians(k * 72 - 90)
            px, py = cx + math.cos(a) * 4.2, cy + math.sin(a) * 4.2
            d.ellipse(s((px - 2.6, py - 2.6, px + 2.6, py + 2.6)), fill=col)
        d.ellipse(s((cx - 1.8, cy - 1.8, cx + 1.8, cy + 1.8)), fill=(255, 236, 120, 255))
    elif season == "Summer":
        for k in range(8):
            a = math.radians(k * 45)
            d.line(s((cx + math.cos(a) * 3.5, cy + math.sin(a) * 3.5, cx + math.cos(a) * 6.2, cy + math.sin(a) * 6.2)), fill=col, width=int(s(1.6)))
        d.ellipse(s((cx - 3.2, cy - 3.2, cx + 3.2, cy + 3.2)), fill=col)
    elif season == "Autumn":
        pts = [(cx, cy - 6), (cx + 4.5, cy - 1), (cx + 3, cy + 2), (cx + 4, cy + 5), (cx, cy + 3), (cx - 4, cy + 5), (cx - 3, cy + 2), (cx - 4.5, cy - 1)]
        d.polygon([tuple(s(p)) for p in pts], fill=col)
        d.line(s((cx, cy + 2, cx, cy + 7)), fill=col, width=int(s(1.4)))
    else:
        for k in range(3):
            a = math.radians(k * 60 + 90)
            d.line(s((cx - math.cos(a) * 6, cy - math.sin(a) * 6, cx + math.cos(a) * 6, cy + math.sin(a) * 6)), fill=col, width=int(s(1.7)))
        d.ellipse(s((cx - 1.8, cy - 1.8, cx + 1.8, cy + 1.8)), fill=col)


def make_major_trophy(season):
    pal = SEASONS[season]
    img = canvas(128)
    d = ImageDraw.Draw(img)
    draw_trophy(d)
    # A dark show-case plinth edge and a bigger gem under the cup make it read as "the big one".
    d.rounded_rectangle(s((20, 86, 108, 94)), radius=s(3), fill=OUTLINE)
    d.rounded_rectangle(s((23, 88, 105, 92)), radius=s(2), fill=WOOD_DARK)
    # Seasonal ribbon tied around the stem with two tails over the plinth.
    d.polygon([tuple(s(p)) for p in [(56, 70), (72, 70), (80, 96), (73, 92), (70, 98), (64, 76)]], fill=OUTLINE)
    d.polygon([tuple(s(p)) for p in [(58, 71), (70, 71), (77, 93), (72, 90), (70, 95), (63, 76)]], fill=pal["ribbon"])
    d.polygon([tuple(s(p)) for p in [(56, 70), (72, 70), (48, 96), (55, 92), (58, 98), (62, 76)]], fill=OUTLINE)
    d.polygon([tuple(s(p)) for p in [(58, 71), (70, 71), (52, 93), (56, 90), (58, 95), (63, 76)]], fill=pal["ribbon_dark"])
    d.rounded_rectangle(s((52, 64, 76, 74)), radius=s(3), fill=OUTLINE)
    d.rounded_rectangle(s((54, 66, 74, 72)), radius=s(2), fill=pal["ribbon"])
    d.ellipse(s((60, 65, 68, 73)), fill=OUTLINE)
    d.ellipse(s((61.5, 66.5, 66.5, 71.5)), fill=pal["gem"])
    # Seasonal emblem on the brass plate.
    emblem(d, season, 64, 105, pal["ribbon_dark"])
    # Sparkles around the cup.
    for (sx, sy, r) in [(14, 12, 6), (116, 20, 5), (110, 6, 3)]:
        d.polygon([tuple(s(p)) for p in [(sx, sy - r), (sx + r * 0.28, sy - r * 0.28), (sx + r, sy), (sx + r * 0.28, sy + r * 0.28),
                                          (sx, sy + r), (sx - r * 0.28, sy + r * 0.28), (sx - r, sy), (sx - r * 0.28, sy - r * 0.28)]],
                  fill=(255, 250, 214, 255))
    img = shadow(img, blur=4, offset=(2, 3), alpha=80)
    finish_clean(img, 128, os.path.join(B, f"MajorTrophy_{season}.png"))


def make_all():
    make_wind_arrow()
    for stage in (0, 1, 2):
        make_windsock(stage)
    for season in SEASONS:
        make_major_trophy(season)


if __name__ == "__main__":
    make_all()
