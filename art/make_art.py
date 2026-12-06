"""Generates Colony Golf's textures and preview image with Pillow.

RimWorld style: flat colors, a little shading, thick dark outlines, top-down view.
Everything is drawn at 4x size and scaled down for smooth edges.
Run: python3 art/make_art.py  (from the repository root)
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ColonyGolf")
TEX = os.path.join(ROOT, "Textures")
SS = 4  # supersampling factor

OUTLINE = (34, 30, 26, 255)
GREEN_DARK = (63, 112, 50, 255)
GREEN = (92, 150, 66, 255)
GREEN_LIGHT = (124, 181, 88, 255)
WHITE = (241, 240, 232, 255)
RED = (196, 52, 44, 255)
RED_DARK = (140, 34, 30, 255)
WOOD = (160, 112, 64, 255)
STEEL = (176, 178, 182, 255)
FONT_DIR = "/usr/share/fonts/truetype/sand-box/google"


def canvas(size):
    return Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))


def finish(img, size, path):
    out = img.resize((size, size), Image.LANCZOS)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    print("wrote", os.path.relpath(path, ROOT))


def s(v):
    """Scale a coordinate (or tuple of them) from 128-space to supersampled space."""
    if isinstance(v, (tuple, list)):
        return [x * SS for x in v]
    return v * SS


def shadow(img, blur=6, offset=(3, 4), alpha=90):
    """Soft drop shadow under the existing shape, like RimWorld buildings."""
    a = img.split()[3]
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sh.putalpha(a.point(lambda p: alpha if p > 0 else 0))
    sh = sh.filter(ImageFilter.GaussianBlur(s(blur) / 2))
    base = Image.new("RGBA", img.size, (0, 0, 0, 0))
    base.paste(sh, (s(offset[0]), s(offset[1])), sh)
    return Image.alpha_composite(base, img)


def ball(d, cx, cy, r):
    d.ellipse(s((cx - r - 2, cy - r - 2, cx + r + 2, cy + r + 2)), fill=OUTLINE)
    d.ellipse(s((cx - r, cy - r, cx + r, cy + r)), fill=WHITE)
    d.ellipse(s((cx - r * 0.2, cy - r * 0.2, cx + r * 0.7, cy + r * 0.7)), fill=(214, 214, 206, 255))
    d.ellipse(s((cx - r * 0.6, cy - r * 0.6, cx - r * 0.1, cy - r * 0.1)), fill=(255, 255, 255, 255))


TEE_COLORS = {  # name: (main, dark, highlight)
    "": ((196, 52, 44, 255), (140, 34, 30, 255), (240, 120, 110, 255)),
    "_White": ((238, 236, 228, 255), (176, 172, 162, 255), (255, 255, 255, 255)),
    "_Blue": ((58, 104, 196, 255), (36, 66, 136, 255), (130, 170, 240, 255)),
    "_Gold": ((230, 180, 50, 255), (170, 124, 26, 255), (255, 228, 130, 255)),
}
FLAG_COLORS = {
    "": ((196, 52, 44, 255), (140, 34, 30, 255)),
    "_Yellow": ((236, 196, 48, 255), (178, 140, 22, 255)),
    "_Blue": ((58, 104, 196, 255), (36, 66, 136, 255)),
    "_White": ((240, 238, 230, 255), (184, 180, 170, 255)),
}


def marker(d, cx, cy, main, dark, hi, r=11):
    """A chunky round tee marker seen from above, with a stubby shadow side."""
    d.ellipse(s((cx - r - 3, cy - r - 3, cx + r + 3, cy + r + 3)), fill=OUTLINE)
    d.ellipse(s((cx - r, cy - r, cx + r, cy + r)), fill=dark)
    d.ellipse(s((cx - r, cy - r - 2, cx + r - 2, cy + r - 4)), fill=main)
    d.ellipse(s((cx - r * 0.55, cy - r * 0.75, cx - r * 0.05, cy - r * 0.25)), fill=hi)


def make_tee():
    """Tee markers and a wooden peg on a faint worn patch, so it sits well on
    plain ground and on the painted tee box alike. One file per marker color."""
    for suffix, (main, dark, hi) in TEE_COLORS.items():
        # Faint worn turf patch (mostly transparent), drawn under everything.
        patch = Image.new("RGBA", (128 * SS, 128 * SS), (80, 128, 58, 0))  # same RGB, so the blur doesn't darken
        pd = ImageDraw.Draw(patch)
        pd.ellipse(s((14, 34, 114, 98)), fill=(80, 128, 58, 80))
        patch = patch.filter(ImageFilter.GaussianBlur(s(6)))
        img = canvas(128)
        d = ImageDraw.Draw(img)
        # Divots: little scuffs of dirt.
        for (x, y) in ((48, 80), (82, 50), (74, 84)):
            d.ellipse(s((x - 5, y - 2.5, x + 5, y + 2.5)), fill=(120, 92, 60, 170))
        # Markers, slightly in front of the peg.
        marker(d, 26, 64, main, dark, hi)
        marker(d, 102, 64, main, dark, hi)
        # Wooden tee peg (the ball itself is drawn by the mod in game).
        d.ellipse(s((57, 58, 71, 72)), fill=OUTLINE)
        d.ellipse(s((60, 61, 68, 69)), fill=WOOD)
        d.ellipse(s((61.5, 62, 65.5, 66)), fill=(206, 162, 108, 255))
        patch.alpha_composite(shadow(img, blur=4, offset=(2, 3), alpha=80))
        finish(patch, 128, os.path.join(TEX, f"Things/Building/ColonyGolf/GolfTee{suffix}.png"))


def draw_cup(d):
    """Cup centered at (64, 76) in 128-space (matches GolfBallRenderer.CupOffset)."""
    d.ellipse(s((51, 68, 77, 85)), fill=OUTLINE)
    d.ellipse(s((53.5, 70, 74.5, 83)), fill=(232, 232, 226, 255))  # white cup liner rim
    d.ellipse(s((55.5, 71.5, 72.5, 82)), fill=(16, 14, 12, 255))
    d.ellipse(s((56, 71.5, 72, 75.5)), fill=(58, 52, 44, 255))


def make_hole():
    """Cup on a small soft apron, plus flag variants and a cup-only version."""
    def apron():
        a = Image.new("RGBA", (128 * SS, 128 * SS), (124, 158, 84, 0))  # same RGB, so the blur doesn't darken
        ad = ImageDraw.Draw(a)
        ad.ellipse(s((24, 46, 104, 106)), fill=(124, 158, 84, 150))
        ad.ellipse(s((36, 56, 92, 98)), fill=(124, 158, 84, 210))
        return a.filter(ImageFilter.GaussianBlur(s(6)))

    def base():
        return canvas(128)

    def done(img, path, **kw):
        a = apron()
        a.alpha_composite(shadow(img, **kw))
        finish(a, 128, path)

    # Cup only.
    img = base()
    d = ImageDraw.Draw(img)
    draw_cup(d)
    done(img, os.path.join(TEX, "Things/Building/ColonyGolf/GolfHole_Cup.png"), blur=2, offset=(1, 1), alpha=40)

    for suffix, (main, dark) in FLAG_COLORS.items():
        img = base()
        d = ImageDraw.Draw(img)
        draw_cup(d)
        # Flagstick rising from the cup (slight 3/4 view like RimWorld).
        d.line(s((64, 78, 66, 10)), fill=OUTLINE, width=s(6))
        d.line(s((64, 78, 66, 10)), fill=(236, 236, 230, 255), width=s(3))
        for y in (24, 40, 56):  # stick bands
            d.line(s((65.2, y, 65.8, y + 5)), fill=(40, 40, 40, 255), width=s(3))
        # Waving flag: outline, two-tone fill, and a little curl.
        outline = [(64, 7), (90, 11), (116, 8), (110, 22), (116, 36), (90, 38), (64, 42)]
        fill = [(67, 11), (90, 15), (109, 13), (104, 22), (109, 32), (90, 34), (67, 38)]
        lower = [(67, 25), (90, 26), (104, 22), (109, 32), (90, 34), (67, 38)]
        d.polygon([tuple(s(p)) for p in outline], fill=OUTLINE)
        d.polygon([tuple(s(p)) for p in fill], fill=main)
        d.polygon([tuple(s(p)) for p in lower], fill=dark)
        d.ellipse(s((61, 3, 70, 12)), fill=OUTLINE)
        d.ellipse(s((62.5, 4.5, 68.5, 10.5)), fill=(230, 196, 70, 255))
        done(img, os.path.join(TEX, f"Things/Building/ColonyGolf/GolfHole{suffix}.png"))


def make_ball():
    """In-game ball (drawn by GolfBallRenderer) and its soft ground shadow."""
    img = canvas(64)
    d = ImageDraw.Draw(img)
    ball(d, 32, 32, 26)  # canvas(64) uses 64-space coordinates
    finish(img, 64, os.path.join(TEX, "Things/Mote/ColonyGolf_Ball.png"))
    sh = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse((12, 18, 52, 46), fill=(0, 0, 0, 150))
    sh = sh.filter(ImageFilter.GaussianBlur(4))
    sh.save(os.path.join(TEX, "Things/Mote/ColonyGolf_BallShadow.png"))
    print("wrote Textures/Things/Mote/ColonyGolf_BallShadow.png")


def make_course_icon():
    """Gizmo icon: a numbered flag (course hole number)."""
    img = canvas(128)
    d = ImageDraw.Draw(img)
    d.line(s((40, 116, 40, 14)), fill=OUTLINE, width=s(10))
    d.line(s((40, 116, 40, 14)), fill=STEEL, width=s(5))
    d.polygon([tuple(s(p)) for p in [(36, 8), (122, 34), (36, 70)]], fill=OUTLINE)
    d.polygon([tuple(s(p)) for p in [(44, 16), (110, 35), (44, 60)]], fill=RED)
    font = ImageFont.truetype(os.path.join(FONT_DIR, "Lilita One/LilitaOne-Regular.ttf"), s(40))
    d.text((s(52), s(15)), "#", font=font, fill=WHITE, stroke_width=s(2), stroke_fill=OUTLINE)
    d.ellipse(s((22, 104, 58, 122)), fill=OUTLINE)
    d.ellipse(s((26, 107, 54, 119)), fill=(18, 16, 14, 255))
    finish(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_CourseNumber.png"))


def make_link_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Ball at bottom-left, dashed arc to a flag at top-right.
    pts = [(28 + t * 70, 100 - math.sin(t * math.pi) * 60 - t * 40) for t in [i / 24 for i in range(25)]]
    for i in range(0, 24, 2):
        d.line(s(pts[i] + pts[i + 1]), fill=OUTLINE, width=s(9))
    for i in range(0, 24, 2):
        d.line(s(pts[i] + pts[i + 1]), fill=WHITE, width=s(5))
    d.line(s((96, 110, 96, 26)), fill=OUTLINE, width=s(9))
    d.line(s((96, 110, 96, 26)), fill=STEEL, width=s(5))
    d.polygon([tuple(s(p)) for p in [(94, 18), (124, 34), (94, 50)]], fill=OUTLINE)
    d.polygon([tuple(s(p)) for p in [(98, 24), (117, 34), (98, 44)]], fill=RED)
    ball(d, 26, 102, 14)
    finish(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_LinkHole.png"))


def make_leaderboard_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    gold, gold_dark = (232, 190, 64, 255), (176, 132, 30, 255)
    # Trophy cup.
    d.rounded_rectangle(s((34, 14, 94, 70)), radius=s(22), fill=OUTLINE)
    d.rectangle(s((34, 14, 94, 40)), fill=OUTLINE)
    d.rounded_rectangle(s((39, 18, 89, 65)), radius=s(19), fill=gold)
    d.rectangle(s((39, 18, 89, 40)), fill=gold)
    d.rectangle(s((70, 20, 84, 60)), fill=gold_dark)
    for x0 in (14, 84):  # handles
        d.arc(s((x0, 22, x0 + 30, 52)), 0, 360, fill=OUTLINE, width=s(8))
        d.arc(s((x0 + 2, 24, x0 + 28, 50)), 0, 360, fill=gold, width=s(4))
    d.rectangle(s((56, 66, 72, 90)), fill=OUTLINE)
    d.rectangle(s((59, 66, 69, 90)), fill=gold_dark)
    d.rounded_rectangle(s((34, 88, 94, 112)), radius=s(5), fill=OUTLINE)
    d.rounded_rectangle(s((38, 92, 90, 108)), radius=s(3), fill=WOOD)
    ball(d, 64, 38, 10)
    finish(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_Leaderboard.png"))


def make_flag_style_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    for i, (main, dark) in enumerate(list(FLAG_COLORS.values())[:3]):
        x = 18 + i * 34
        d.line(s((x, 118, x, 20)), fill=OUTLINE, width=s(8))
        d.line(s((x, 118, x, 20)), fill=WHITE, width=s(4))
        d.polygon([tuple(s(p)) for p in [(x - 2, 14), (x + 34, 30), (x - 2, 48)]], fill=OUTLINE)
        d.polygon([tuple(s(p)) for p in [(x + 3, 21), (x + 26, 31), (x + 3, 41)]], fill=main)
    finish(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_FlagStyle.png"))


def make_tee_color_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    cols = list(TEE_COLORS.values())
    for (cx, cy), (main, dark, hi) in zip(((36, 40), (92, 40), (36, 92), (92, 92)), cols):
        marker(d, cx, cy, main, dark, hi, r=20)
    finish(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_TeeColor.png"))


def make_rotate_icon():
    """Gizmo icon: a tee marker pair with a curved rotate arrow."""
    img = canvas(128)
    d = ImageDraw.Draw(img)
    main, dark, hi = TEE_COLORS[""]
    d.arc(s((16, 16, 112, 112)), 200, 520 - 40, fill=OUTLINE, width=s(16))
    d.arc(s((20, 20, 108, 108)), 204, 516 - 44, fill=WHITE, width=s(8))
    # Arrow head at the end of the arc (about 120 degrees).
    ang = math.radians(118)
    cx, cy = 64 + 44 * math.cos(ang), 64 + 44 * math.sin(ang)
    head = [(cx - 18, cy - 6), (cx + 12, cy - 18), (cx + 4, cy + 16)]
    d.polygon([tuple(s(p)) for p in head], fill=OUTLINE)
    head_in = [(cx - 10, cy - 4), (cx + 7, cy - 11), (cx + 2, cy + 8)]
    d.polygon([tuple(s(p)) for p in head_in], fill=WHITE)
    marker(d, 46, 64, main, dark, hi, r=11)
    marker(d, 82, 64, main, dark, hi, r=11)
    finish(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_RotateTee.png"))


def make_crown():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    gold, gold_dark = (240, 196, 60, 255), (180, 134, 28, 255)
    pts = [(10, 100), (16, 34), (40, 66), (64, 18), (88, 66), (112, 34), (118, 100)]
    d.polygon([tuple(s(p)) for p in pts], fill=OUTLINE)
    inner = [(18, 94), (22, 48), (42, 76), (64, 32), (86, 76), (106, 48), (110, 94)]
    d.polygon([tuple(s(p)) for p in inner], fill=gold)
    d.rectangle(s((14, 92, 114, 114)), fill=OUTLINE)
    d.rectangle(s((19, 96, 109, 109)), fill=gold_dark)
    for x, y in ((16, 30), (64, 14), (112, 30)):
        d.ellipse(s((x - 9, y - 9, x + 9, y + 9)), fill=OUTLINE)
        d.ellipse(s((x - 5, y - 5, x + 5, y + 5)), fill=(230, 70, 70, 255))
    ball(d, 64, 80, 9)
    finish(img, 64, os.path.join(TEX, "UI/Icons/ColonyGolf_Crown.png"))


def make_terrain():
    """Seamless 512px terrain textures. Noise is made in frequency space, so it
    wraps around perfectly and the textures tile without seams."""
    import numpy as np
    rng = np.random.default_rng(7)
    N = 512

    def noise(scale, seed):
        r = np.random.default_rng(seed)
        f = np.fft.fftfreq(N)
        fx, fy = np.meshgrid(f, f)
        k = np.sqrt(fx ** 2 + fy ** 2)
        amp = np.exp(-(k * scale) ** 2)
        amp[0, 0] = 0
        spec = amp * np.exp(2j * np.pi * r.random((N, N)))
        n = np.real(np.fft.ifft2(spec))
        return (n - n.mean()) / (n.std() + 1e-9)

    yy, xx = np.mgrid[0:N, 0:N]

    def save(arr, name):
        arr = np.clip(arr, 0, 255).astype(np.uint8)
        path = os.path.join(TEX, f"Terrain/ColonyGolf/{name}.png")
        os.makedirs(os.path.dirname(path), exist_ok=True)
        Image.fromarray(arr, "RGB").save(path)
        print("wrote", os.path.relpath(path, ROOT))

    def colorize(base, n, var):
        return np.stack([base[i] + n * var[i] for i in range(3)], axis=-1)

    fine = noise(400, 1)    # grain
    mid = noise(60, 2)      # blotches
    blades = noise(900, 3)  # very fine

    # Tee box: short bright turf in a soft checkerboard mow.
    chk = ((xx // 64 + yy // 64) % 2) * 2 - 1
    save(colorize((104, 160, 72), 0.5 * fine + 0.4 * mid + 0.35 * chk, (9, 12, 7)), "TeeBox")
    # Fairway: wide mowing stripes.
    stripe = np.sin(xx / N * 2 * np.pi * 4)
    stripe = np.sign(stripe) * np.minimum(1, np.abs(stripe) * 4)
    save(colorize((96, 152, 66), 0.45 * fine + 0.5 * mid + 0.45 * stripe, (8, 12, 6)), "Fairway")
    # Rough: darker, shaggy and blotchy.
    save(colorize((66, 108, 46), 1.1 * blades + 0.7 * mid + 0.6 * fine, (10, 15, 8)), "Rough")
    # Putting green: smooth, bright, very fine stripes.
    gstripe = np.sign(np.sin(yy / N * 2 * np.pi * 8))
    save(colorize((120, 184, 86), 0.25 * fine + 0.25 * mid + 0.25 * gstripe, (6, 9, 5)), "PuttingGreen")
    # Bunker sand: warm grain plus gentle rake lines.
    rake = np.sin((xx + 0.35 * yy) / N * 2 * np.pi * 16 + mid * 0.6)
    save(colorize((222, 200, 146), 0.9 * blades + 0.4 * mid + 0.35 * rake, (9, 9, 8)), "Bunker")
    # Water hazard: blue with soft ripples and light caustics.
    rip = noise(140, 4)
    caust = np.abs(noise(90, 5))
    w = colorize((58, 112, 160), 0.6 * rip + 0.3 * mid, (8, 10, 12))
    w += np.clip(caust[..., None] - 1.2, 0, 2) * np.array([10, 14, 16]) * 0.8
    save(w, "WaterHazard")


def make_preview():
    """640x360 preview: a little course on grass with the mod's name."""
    W, H = 640, 360
    img = Image.new("RGBA", (W * 2, H * 2), (0, 0, 0, 255))
    d = ImageDraw.Draw(img)
    # Grass with soft stripes.
    for i, x in enumerate(range(0, W * 2, 80)):
        d.rectangle((x, 0, x + 80, H * 2), fill=(86, 138, 60, 255) if i % 2 else (96, 150, 68, 255))
    # Fairway.
    d.ellipse((140, 330, 1180, 640), fill=(118, 176, 84, 255))
    # Sand trap and pond.
    d.ellipse((760, 560, 930, 650), fill=OUTLINE)
    d.ellipse((766, 566, 924, 644), fill=(226, 204, 146, 255))
    d.ellipse((380, 590, 560, 690), fill=OUTLINE)
    d.ellipse((386, 596, 554, 684), fill=(70, 128, 180, 255))
    # Ball flight: dashed arc from tee to green.
    tee_c, hole_c = (250, 520), (1030, 470)
    pts = []
    for i in range(41):
        t = i / 40
        x = tee_c[0] + (hole_c[0] - tee_c[0]) * t
        y = tee_c[1] + (hole_c[1] - tee_c[1]) * t - math.sin(t * math.pi) * 170
        pts.append((x, y))
    for i in range(0, 40, 2):
        d.line(pts[i] + pts[i + 1], fill=WHITE, width=6)
    img = img.convert("RGBA")
    tee = Image.open(os.path.join(TEX, "Things/Building/ColonyGolf/GolfTee.png")).resize((200, 200), Image.LANCZOS)
    hole = Image.open(os.path.join(TEX, "Things/Building/ColonyGolf/GolfHole.png")).resize((240, 240), Image.LANCZOS)
    img.alpha_composite(tee, (tee_c[0] - 100, tee_c[1] - 100))
    b = Image.open(os.path.join(TEX, "Things/Mote/ColonyGolf_Ball.png")).resize((40, 40), Image.LANCZOS)
    img.alpha_composite(b, (pts[22][0].__int__() - 20, pts[22][1].__int__() - 20))
    img.alpha_composite(hole, (hole_c[0] - 120, hole_c[1] - 150))
    # Title.
    d = ImageDraw.Draw(img)
    title_font = ImageFont.truetype(os.path.join(FONT_DIR, "Lilita One/LilitaOne-Regular.ttf"), 132)
    sub_font = ImageFont.truetype(os.path.join(FONT_DIR, "Lilita One/LilitaOne-Regular.ttf"), 46)
    for text, font, y, fill in (("COLONY GOLF", title_font, 40, (250, 244, 226, 255)),
                                ("Build a course. Level your golfers. Chase the hole in one.", sub_font, 196, (250, 244, 226, 255))):
        w = d.textlength(text, font=font)
        x = (W * 2 - w) / 2
        d.text((x, y), text, font=font, fill=fill, stroke_width=10 if font is title_font else 6, stroke_fill=OUTLINE)
    tag_font = ImageFont.truetype(os.path.join(FONT_DIR, "Lilita One/LilitaOne-Regular.ttf"), 30)
    d.text((W * 2 - 330, H * 2 - 56), "Krab Shack Games", font=tag_font, fill=(250, 244, 226, 255), stroke_width=4, stroke_fill=OUTLINE)
    out = img.resize((W, H), Image.LANCZOS).convert("RGB")
    # v1.0: the Workshop key art lives in art/make_preview_v10.py (it writes About/Preview.png).
    # Small square mod icon for the mod list.
    icon = Image.new("RGBA", (256, 256), (96, 150, 68, 255))
    icon.alpha_composite(hole.resize((230, 230), Image.LANCZOS), (13, 18))
    icon.save(os.path.join(ROOT, "About/ModIcon.png"))
    print("wrote About/ModIcon.png")


if __name__ == "__main__":
    make_tee()
    make_hole()
    make_ball()
    make_course_icon()
    make_link_icon()
    make_leaderboard_icon()
    make_flag_style_icon()
    make_tee_color_icon()
    make_crown()
    make_rotate_icon()
    import make_terrain  # v0.4 painterly terrain (art/make_terrain.py)
    make_terrain.make_all()
    import make_art_v05  # v0.5 trophy, tournament icons, speech symbols
    make_art_v05.make_all()
    import make_art_v06  # v0.6 golf clubs, golf cart, cart bay
    make_art_v06.make_all()
    import make_art_v07  # v0.7 course pieces and clubhouse
    make_art_v07.make_all()
    import make_art_v08  # v0.8 wind arrow, windsock, major trophies
    make_art_v08.make_all()
    import make_art_v09  # v0.9 visiting golfer icons
    make_art_v09.make_all()
    make_preview()
    import make_preview_v101  # v1.0.1 Workshop key art (About/Preview.png; variant A)
    make_preview_v101.main('A')
