"""v0.5 art: tournament trophy, tournament and dev gizmo icons, speech symbols.

Run on its own (python3 art/make_art_v05.py) or via make_art.py.
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

from make_art import TEX, SS, OUTLINE, WHITE, WOOD, RED, canvas, s, shadow, ball

GOLD = (236, 192, 62, 255)
GOLD_DARK = (178, 132, 30, 255)
GOLD_LIGHT = (255, 234, 150, 255)
WOOD_DARK = (112, 74, 40, 255)
PLATE = (214, 206, 180, 255)


def finish_clean(img, size, path):
    """Downscale in premultiplied alpha and bleed edge colors into transparent
    pixels, so RimWorld's texture filtering never shows dark fringes."""
    out = img.convert("RGBa").resize((size, size), Image.LANCZOS).convert("RGBA")
    rgb = out.convert("RGB")
    a = out.split()[3]
    bled = rgb
    for _ in range(4):
        bled = bled.filter(ImageFilter.MaxFilter(3))
    solid = Image.composite(rgb, bled, a.point(lambda p: 255 if p > 0 else 0))
    final = solid.copy()
    final.putalpha(a)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    final.save(path)
    print("wrote", os.path.relpath(path, os.path.join(TEX, "..")))


def poly(d, pts, fill):
    d.polygon([tuple(s(p)) for p in pts], fill=fill)


def draw_trophy(d, ox=0, oy=0, scale=1.0):
    def P(x, y):
        return (ox + x * scale, oy + y * scale)

    def R(x0, y0, x1, y1):
        a, b = P(x0, y0), P(x1, y1)
        return s((a[0], a[1], b[0], b[1]))

    # Wooden plinth with a brass plate.
    d.rounded_rectangle(R(22, 88, 106, 122), radius=s(6 * scale), fill=OUTLINE)
    d.rounded_rectangle(R(26, 92, 102, 118), radius=s(4 * scale), fill=WOOD)
    d.rectangle(R(26, 108, 102, 118), fill=WOOD_DARK)
    d.rounded_rectangle(R(28, 88, 100, 95), radius=s(2 * scale), fill=(184, 130, 80, 255))
    d.rounded_rectangle(R(42, 98, 86, 112), radius=s(2 * scale), fill=OUTLINE)
    d.rounded_rectangle(R(44, 100, 84, 110), radius=s(1.5 * scale), fill=GOLD_LIGHT)
    for yy in (103, 107):  # engraving lines
        d.line(R(50, yy, 78, yy), fill=GOLD_DARK, width=max(1, int(s(1.4 * scale))))

    # Stem and foot.
    d.polygon([tuple(s(P(*p))) for p in [(44, 90), (84, 90), (76, 78), (52, 78)]], fill=OUTLINE)
    d.polygon([tuple(s(P(*p))) for p in [(48, 87), (80, 87), (73, 80), (55, 80)]], fill=GOLD_DARK)
    d.rectangle(R(56, 58, 72, 80), fill=OUTLINE)
    d.rectangle(R(59, 58, 69, 80), fill=GOLD)
    d.rectangle(R(65, 58, 69, 80), fill=GOLD_DARK)
    d.ellipse(R(52, 64, 76, 72), fill=OUTLINE)
    d.ellipse(R(55, 65, 73, 71), fill=GOLD)

    # Handles.
    for x0 in (12, 82):
        d.arc(R(x0, 18, x0 + 34, 52), 0, 360, fill=OUTLINE, width=int(s(8 * scale)))
        d.arc(R(x0 + 2, 20, x0 + 32, 50), 0, 360, fill=GOLD, width=int(s(4 * scale)))

    # Cup bowl.
    d.rounded_rectangle(R(30, 10, 98, 66), radius=s(26 * scale), fill=OUTLINE)
    d.rectangle(R(30, 10, 98, 36), fill=OUTLINE)
    d.rounded_rectangle(R(35, 14, 93, 61), radius=s(22 * scale), fill=GOLD)
    d.rectangle(R(35, 14, 93, 36), fill=GOLD)
    d.rounded_rectangle(R(72, 16, 89, 57), radius=s(9 * scale), fill=GOLD_DARK)
    d.rounded_rectangle(R(41, 18, 50, 48), radius=s(4 * scale), fill=GOLD_LIGHT)
    # Rim.
    d.rounded_rectangle(R(28, 8, 100, 18), radius=s(4 * scale), fill=OUTLINE)
    d.rounded_rectangle(R(31, 10, 97, 16), radius=s(3 * scale), fill=GOLD_LIGHT)

    # Golf flag emblem on the bowl.
    d.line(R(62, 24, 62, 50), fill=OUTLINE, width=int(s(4 * scale)))
    d.polygon([tuple(s(P(*p))) for p in [(63, 23), (78, 29), (63, 35)]], fill=OUTLINE)
    d.polygon([tuple(s(P(*p))) for p in [(64, 25), (74, 29), (64, 33)]], fill=RED)
    d.ellipse(R(54, 48, 72, 54), fill=GOLD_DARK)
    # Ball resting in the bowl.
    cx, cy = P(52, 52)
    ball(d, cx, cy, 6 * scale)


def make_trophy():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    draw_trophy(d)
    img = shadow(img, blur=4, offset=(2, 3), alpha=80)
    finish_clean(img, 128, os.path.join(TEX, "Things/Building/ColonyGolf/GolfTrophy.png"))


def make_tournament_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Pennant banner across the top, trophy below.
    d.line(s((6, 14, 122, 14)), fill=OUTLINE, width=s(5))
    cols = [RED, (64, 120, 200, 255), GOLD, (90, 160, 70, 255), WHITE]
    for i, c in enumerate(cols):
        x = 10 + i * 23
        poly(d, [(x - 1, 12), (x + 21, 12), (x + 10, 36)], OUTLINE)
        poly(d, [(x + 3, 15), (x + 17, 15), (x + 10, 30)], c)
    draw_trophy(d, ox=22, oy=38, scale=0.68)
    finish_clean(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_Tournament.png"))


def make_dev_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # A wrench crossed with a golf club.
    d.line(s((22, 108, 98, 28)), fill=OUTLINE, width=s(16))
    d.line(s((22, 108, 98, 28)), fill=(176, 178, 182, 255), width=s(9))
    d.ellipse(s((82, 10, 120, 48)), fill=OUTLINE)
    d.ellipse(s((88, 16, 114, 42)), fill=(176, 178, 182, 255))
    poly(d, [(100, 6), (124, 8), (106, 30)], (0, 0, 0, 0))
    d.pieslice(s((90, 2, 126, 38)), 260, 350, fill=(0, 0, 0, 0))
    d.line(s((30, 24, 100, 108)), fill=OUTLINE, width=s(12))
    d.line(s((30, 24, 100, 108)), fill=WOOD, width=s(6))
    d.rounded_rectangle(s((88, 98, 124, 118)), radius=s(6), fill=OUTLINE)
    d.rounded_rectangle(s((92, 102, 120, 114)), radius=s(4), fill=(70, 72, 78, 255))
    d.rounded_rectangle(s((4, 4, 50, 34)), radius=s(6), fill=OUTLINE)
    d.rounded_rectangle(s((8, 8, 46, 30)), radius=s(4), fill=(210, 70, 60, 255))
    # "DEV" pips
    for i in range(3):
        d.ellipse(s((14 + i * 11, 15, 21 + i * 11, 22)), fill=WHITE)
    finish_clean(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_DevTools.png"))


def bubble(d, fill):
    d.rounded_rectangle(s((6, 10, 122, 96)), radius=s(30), fill=OUTLINE)
    poly(d, [(30, 86), (22, 122), (62, 90)], OUTLINE)
    d.rounded_rectangle(s((12, 16, 116, 90)), radius=s(25), fill=fill)
    poly(d, [(34, 84), (28, 112), (56, 86)], fill)


def make_speech_symbols():
    # Banter: a speech bubble with a golf ball and a flag.
    img = canvas(128)
    d = ImageDraw.Draw(img)
    bubble(d, (236, 236, 226, 255))
    d.line(s((76, 74, 76, 26)), fill=OUTLINE, width=s(5))
    poly(d, [(78, 24), (102, 34), (78, 44)], RED)
    d.ellipse(s((66, 70, 90, 80)), fill=(60, 120, 50, 255))
    ball(d, 44, 54, 13)
    finish_clean(img, 64, os.path.join(TEX, "Things/Mote/SpeechSymbols/ColonyGolf_Banter.png"))

    # Trash talk: a hot red bubble with a ball and an anger mark.
    img = canvas(128)
    d = ImageDraw.Draw(img)
    bubble(d, (226, 96, 70, 255))
    ball(d, 46, 54, 14)
    cx, cy = 86, 46
    for ang in (45, 135, 225, 315):
        a = math.radians(ang)
        x1, y1 = cx + 7 * math.cos(a), cy + 7 * math.sin(a)
        x2, y2 = cx + 20 * math.cos(a), cy + 20 * math.sin(a)
        d.line(s((x1, y1, x2, y2)), fill=OUTLINE, width=s(9))
        d.line(s((x1, y1, x2, y2)), fill=(255, 236, 200, 255), width=s(4))
    finish_clean(img, 64, os.path.join(TEX, "Things/Mote/SpeechSymbols/ColonyGolf_TrashTalk.png"))


def make_all():
    make_trophy()
    make_tournament_icon()
    make_dev_icon()
    make_speech_symbols()


if __name__ == "__main__":
    make_all()
