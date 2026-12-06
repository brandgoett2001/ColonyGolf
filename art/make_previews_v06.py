"""v0.6 previews (Pillow mockups, not in-game screenshots):
previews/v06_cart.png (cart in each rotation, the empty bay, a riding golfer)
previews/v06_clubs.png (club set tinted by a few stuffs, at item scale).
Run: python3 art/make_previews_v06.py
"""
import os
import random
from PIL import Image, ImageDraw, ImageFont, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..")
TEX = os.path.join(ROOT, "ColonyGolf", "Textures")
OUT = os.path.join(ROOT, "previews")
G = "/usr/share/fonts/truetype/sand-box/google/"
ARIMO = G + "Arimo/Arimo-VariableFont_wght.ttf"
CELL = 96


def font(size, bold=False):
    f = ImageFont.truetype(ARIMO, size)
    try:
        f.set_variation_by_axes([700 if bold else 400])
    except Exception:
        pass
    return f


def grass(w, h):
    rnd = random.Random(6)
    img = Image.new("RGBA", (w, h), (92, 128, 60, 255))
    d = ImageDraw.Draw(img)
    for _ in range(w * h // 60):
        x, y = rnd.randrange(w), rnd.randrange(h)
        c = rnd.choice([(84, 120, 54), (102, 138, 66), (96, 132, 58)])
        d.rectangle((x, y, x + 2, y + 2), fill=c + (255,))
    for x in range(0, w, CELL):
        d.line((x, 0, x, h), fill=(0, 0, 0, 28))
    for y in range(0, h, CELL):
        d.line((0, y, w, y), fill=(0, 0, 0, 28))
    return img


def tex(rel):
    return Image.open(os.path.join(TEX, rel)).convert("RGBA")


def put(img, t, cx, cy, size, flip=False):
    t = t.resize((size, size), Image.LANCZOS)
    if flip:
        t = t.transpose(Image.FLIP_LEFT_RIGHT)
    img.alpha_composite(t, (int(cx - size / 2), int(cy - size / 2)))


def label(d, x, y, text, size=16):
    f = font(size, True)
    w = d.textlength(text, font=f)
    d.text((x - w / 2 + 1, y + 1), text, font=f, fill=(0, 0, 0, 200))
    d.text((x - w / 2, y), text, font=f, fill=(250, 248, 238, 255))


def pawn(img, cx, cy):
    d = ImageDraw.Draw(img)
    d.ellipse((cx - 22, cy - 20, cx + 22, cy + 26), fill=(34, 30, 26, 255))
    d.ellipse((cx - 19, cy - 17, cx + 19, cy + 23), fill=(70, 110, 170, 255))
    d.ellipse((cx - 17, cy - 44, cx + 17, cy - 10), fill=(34, 30, 26, 255))
    d.ellipse((cx - 14, cy - 41, cx + 14, cy - 13), fill=(232, 196, 160, 255))
    d.pieslice((cx - 15, cy - 43, cx + 15, cy - 15), 180, 360, fill=(110, 70, 40, 255))


def cart_sheet():
    W, H = CELL * 12, CELL * 5
    img = grass(W, H)
    d = ImageDraw.Draw(img)
    size = CELL * 2
    spots = [("North", "GolfCart_north.png", False), ("East", "GolfCart_east.png", False),
             ("South", "GolfCart_south.png", False), ("West (flipped east)", "GolfCart_east.png", True)]
    for i, (name, f, flip) in enumerate(spots):
        cx = CELL * (1.5 + i * 2.2)
        put(img, tex("Things/Building/ColonyGolf/" + f), cx, CELL * 2.2, size, flip)
        label(d, cx, CELL * 3.4, name)
    # Empty bay while the cart is out, and a golfer riding it.
    cx = CELL * 10.6
    put(img, tex("Things/Building/ColonyGolf/GolfCartBay_north.png"), cx, CELL * 2.2, size)
    label(d, cx, CELL * 3.4, "Bay (cart out)")
    rx, ry = CELL * 4.0, CELL * 4.35
    put(img, tex("Things/Building/ColonyGolf/GolfCart_east.png"), rx, ry + 0.15 * CELL, size)
    pawn(img, int(rx), int(ry))
    label(d, rx + CELL * 2.3, ry - 10, "Riding (+60% move speed)")
    label(d, W / 2, 10, "Colony Golf v0.6: golf cart (mockup, 2x2-cell texture on a 1x2 footprint)", 18)
    img.convert("RGB").save(os.path.join(OUT, "v06_cart.png"))
    print("wrote previews/v06_cart.png")


def tinted(color):
    base = tex("Things/Item/ColonyGolf/GolfClubs.png")
    mask = Image.open(os.path.join(TEX, "Things/Item/ColonyGolf/GolfClubs_m.png")).convert("RGB").split()[0]
    tint = Image.new("RGBA", base.size, color + (255,))
    mult = ImageChops.multiply(base, tint)
    mult.putalpha(base.split()[3])
    return Image.composite(mult, base, mask)


def clubs_sheet():
    W, H = CELL * 8, CELL * 3
    img = grass(W, H)
    d = ImageDraw.Draw(img)
    stuffs = [("Steel", (159, 155, 152)), ("Wood", (133, 97, 67)), ("Plasteel", (160, 178, 181)),
              ("Gold", (255, 235, 122)), ("Uranium", (110, 110, 110)), ("Silver", (180, 173, 150))]
    for i, (name, col) in enumerate(stuffs):
        cx = CELL * (0.9 + i * 1.25)
        put(img, tinted(col), cx, CELL * 1.25, int(CELL * 1.1))
        label(d, cx, CELL * 2.05, name, 15)
    label(d, W / 2, 10, "Golf club set, tinted by stuff (mockup)", 18)
    big = tinted((159, 155, 152)).resize((256, 256), Image.LANCZOS)
    img2 = Image.new("RGBA", (W, H + 280), (40, 40, 40, 255))
    img2.alpha_composite(img, (0, 0))
    img2.alpha_composite(big, (W // 2 - 128, H + 12))
    label(ImageDraw.Draw(img2), W // 2 + 230, H + 130, "Steel, 2x", 15)
    img2.convert("RGB").save(os.path.join(OUT, "v06_clubs.png"))
    print("wrote previews/v06_clubs.png")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    cart_sheet()
    clubs_sheet()
