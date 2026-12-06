"""v0.6 art: golf club set (with stuff-tint mask), golf cart (north/east/south)
and the empty cart bay. All drawn from scratch with Pillow (CC0, like the rest).
Run: python3 art/make_art_v06.py   (make_art.py also calls make_all()).
"""
import math
import os
from PIL import Image, ImageDraw

from make_art import TEX, SS, OUTLINE, WHITE, WOOD, RED, canvas, s, shadow
from make_art_v05 import finish_clean

CART = (58, 128, 84, 255)
CART_DARK = (38, 92, 60, 255)
CART_LIGHT = (96, 168, 116, 255)
TIRE = (44, 44, 46, 255)
TIRE_HI = (82, 82, 86, 255)
SEAT = (206, 182, 132, 255)
SEAT_DARK = (160, 136, 92, 255)
FLOOR = (70, 72, 74, 255)
STEEL = (186, 190, 196, 255)
STEEL_DARK = (120, 124, 130, 255)
LAMP = (255, 236, 150, 255)
BAG_BASE = (232, 232, 232, 255)   # tinted by stuff color through the mask
BAG_SHADE = (176, 176, 176, 255)
TRIM = (120, 78, 44, 255)

CART_TEX = os.path.join(TEX, "Things/Building/ColonyGolf/GolfCart")
BAY_TEX = os.path.join(TEX, "Things/Building/ColonyGolf/GolfCartBay")
CLUBS_TEX = os.path.join(TEX, "Things/Item/ColonyGolf/GolfClubs")


def rr(d, box, r, fill, outline=True, ow=4):
    if outline:
        x0, y0, x1, y1 = box
        d.rounded_rectangle(s((x0 - ow, y0 - ow, x1 + ow, y1 + ow)), radius=s(r + ow), fill=OUTLINE)
    d.rounded_rectangle(s(box), radius=s(r), fill=fill)


def circ(d, cx, cy, r, fill, ow=0):
    if ow:
        d.ellipse(s((cx - r - ow, cy - r - ow, cx + r + ow, cy + r + ow)), fill=OUTLINE)
    d.ellipse(s((cx - r, cy - r, cx + r, cy + r)), fill=fill)


def draw_cart_north():
    """Top-down cart facing north (front at the top), in 256-texel space.
    The bench seat sits at the middle of the texture, so a pawn drawn at the
    cart's center looks like it is sitting in it."""
    img = canvas(256)
    d = ImageDraw.Draw(img)
    # Wheels poke out at the sides.
    for x0 in (64, 168):
        for y0 in (40, 178):
            rr(d, (x0, y0, x0 + 24, y0 + 40), 7, TIRE, ow=3)
            d.rounded_rectangle(s((x0 + 5, y0 + 5, x0 + 10, y0 + 35)), radius=s(2), fill=TIRE_HI)
    # Chassis.
    rr(d, (78, 14, 178, 242), 26, CART)
    # Hood with a highlight and headlights.
    d.rounded_rectangle(s((82, 18, 174, 94)), radius=s(22), fill=CART_LIGHT)
    d.rounded_rectangle(s((88, 30, 168, 90)), radius=s(16), fill=CART)
    circ(d, 98, 28, 7, LAMP, ow=3)
    circ(d, 158, 28, 7, LAMP, ow=3)
    d.rectangle(s((112, 16, 144, 22)), fill=CART_DARK)
    # Windshield / dash.
    d.rectangle(s((80, 94, 176, 106)), fill=OUTLINE)
    d.rectangle(s((84, 97, 172, 103)), fill=(150, 196, 214, 255))
    # Floor and steering wheel (left-hand drive).
    d.rectangle(s((82, 106, 174, 124)), fill=FLOOR)
    d.ellipse(s((94, 104, 122, 120)), outline=OUTLINE, width=s(5))
    d.line(s((108, 112, 108, 122)), fill=OUTLINE, width=s(4))
    # Bench seat with backrest.
    rr(d, (84, 122, 172, 156), 8, SEAT, ow=3)
    d.line(s((128, 124, 128, 154)), fill=SEAT_DARK, width=s(2))
    rr(d, (84, 156, 172, 168), 5, SEAT_DARK, ow=3)
    # Roof posts at the corners of the seat area.
    for px, py in ((84, 100), (172, 100), (84, 166), (172, 166)):
        circ(d, px, py, 4, STEEL_DARK, ow=2)
    # Rear deck with a golf bag strapped on.
    d.rounded_rectangle(s((88, 176, 168, 234)), radius=s(12), fill=CART_DARK)
    d.rectangle(s((96, 200, 160, 206)), fill=STEEL_DARK)
    circ(d, 128, 204, 21, RED, ow=4)
    circ(d, 128, 204, 14, (150, 36, 32, 255))
    for (hx, hy, col) in ((120, 197, STEEL), (136, 199, STEEL), (124, 211, WOOD), (136, 212, STEEL)):
        circ(d, hx, hy, 4.5, col, ow=2)
    # Rear bumper.
    d.rectangle(s((96, 236, 160, 241)), fill=TIRE)
    return img


def draw_bay_north():
    """Empty cart spot: painted outline on the ground and a small charging post."""
    img = canvas(256)
    d = ImageDraw.Draw(img)
    paint = (238, 236, 226, 200)
    # Dashed rounded outline (1x2 cells, a bit inside the footprint).
    x0, y0, x1, y1 = 74, 12, 182, 244
    w = 5
    for y in range(y0 + 16, y1 - 16, 22):
        for x in (x0, x1 - w):
            d.rectangle(s((x, y, x + w, y + 12)), fill=paint)
    for x in range(x0 + 16, x1 - 16, 22):
        for y in (y0, y1 - w):
            d.rectangle(s((x, y, x + 12, y + w)), fill=paint)
    for cx, cy, a0 in ((x0 + 16, y0 + 16, 180), (x1 - 16, y0 + 16, 270), (x1 - 16, y1 - 16, 0), (x0 + 16, y1 - 16, 90)):
        d.arc(s((cx - 16, cy - 16, cx + 16, cy + 16)), a0, a0 + 90, fill=paint, width=s(w))
    # Golf-flag stencil in the middle.
    d.line(s((124, 104, 124, 152)), fill=paint, width=s(4))
    d.polygon([tuple(s(p)) for p in ((126, 104), (146, 112), (126, 120))], fill=paint)
    d.ellipse(s((112, 148, 136, 156)), outline=paint, width=s(3))
    # Charging post at the back with a coiled cable.
    rr(d, (118, 222, 138, 240), 4, STEEL, ow=3)
    d.rectangle(s((122, 226, 134, 232)), fill=(90, 200, 120, 255))
    d.arc(s((134, 214, 154, 234)), 200, 520, fill=OUTLINE, width=s(3))
    return img


ROT = {"north": 0, "east": -90, "south": 180}


def make_rotations(draw, path, blur, offset, alpha):
    base = draw()
    for name, ang in ROT.items():
        im = base.rotate(ang, resample=Image.BICUBIC) if ang else base
        im = shadow(im, blur=blur, offset=offset, alpha=alpha)
        finish_clean(im, 256, f"{path}_{name}.png")


def draw_clubs():
    """Golf bag item, 128 texels. Returns (base, mask)."""
    img = canvas(128)
    mask = Image.new("RGBA", img.size, (0, 0, 0, 255))
    d = ImageDraw.Draw(img)
    m = ImageDraw.Draw(mask)
    # Bag tilted a little: drawn as an upright capsule, rotated afterwards.
    # Club shafts and heads stick out of the top.
    for (x, top, head, col) in ((50, 10, "wood", WOOD), (60, 6, "iron", STEEL), (70, 12, "iron", STEEL), (78, 18, "putter", STEEL)):
        d.line(s((x, top + 6, x, 40)), fill=OUTLINE, width=s(5))
        d.line(s((x, top + 6, x, 40)), fill=STEEL_DARK, width=s(2))
        if head == "wood":
            d.ellipse(s((x - 10, top - 4, x + 6, top + 9)), fill=OUTLINE)
            d.ellipse(s((x - 8, top - 2, x + 4, top + 7)), fill=(110, 70, 38, 255))
            d.ellipse(s((x - 6, top - 1, x - 2, top + 2)), fill=(170, 120, 70, 255))
        elif head == "iron":
            d.polygon([tuple(s(p)) for p in ((x - 2, top + 8), (x - 12, top + 2), (x - 11, top - 3), (x + 2, top + 2))], fill=OUTLINE)
            d.polygon([tuple(s(p)) for p in ((x - 1, top + 6), (x - 10, top + 1), (x - 9, top - 1), (x + 1, top + 3))], fill=col)
        else:
            d.rectangle(s((x - 11, top - 1, x + 2, top + 6)), fill=OUTLINE)
            d.rectangle(s((x - 9, top + 1, x, top + 4)), fill=col)
    # Bag body (tinted).
    body = (40, 36, 88, 118)
    d.rounded_rectangle(s((body[0] - 4, body[1] - 4, body[2] + 4, body[3] + 4)), radius=s(14), fill=OUTLINE)
    d.rounded_rectangle(s(body), radius=s(10), fill=BAG_BASE)
    m.rounded_rectangle(s(body), radius=s(10), fill=(255, 0, 0, 255))
    # Shading down the right side (still tinted, just darker).
    d.rounded_rectangle(s((76, 36, 88, 118)), radius=s(10), fill=BAG_SHADE)
    d.rectangle(s((76, 36, 80, 118)), fill=BAG_SHADE)
    # Leather trim: collar, pocket, base and strap (not tinted).
    for box in ((40, 36, 88, 46), (40, 108, 88, 118)):
        d.rounded_rectangle(s(box), radius=s(5), fill=TRIM)
        m.rounded_rectangle(s(box), radius=s(5), fill=(0, 0, 0, 255))
    d.rounded_rectangle(s((48, 66, 70, 96)), radius=s(5), fill=OUTLINE)
    d.rounded_rectangle(s((50, 68, 68, 94)), radius=s(4), fill=TRIM)
    m.rounded_rectangle(s((48, 66, 70, 96)), radius=s(5), fill=(0, 0, 0, 255))
    d.line(s((86, 48, 98, 70, 88, 100)), fill=OUTLINE, width=s(7), joint="curve")
    d.line(s((86, 48, 98, 70, 88, 100)), fill=(70, 50, 34, 255), width=s(3), joint="curve")
    m.line(s((86, 48, 98, 70, 88, 100)), fill=(0, 0, 0, 255), width=s(7), joint="curve")
    img = img.rotate(-14, resample=Image.BICUBIC, center=(s(64), s(64)))
    mask = mask.rotate(-14, resample=Image.BICUBIC, center=(s(64), s(64)), fillcolor=(0, 0, 0, 255))
    img = shadow(img, blur=4, offset=(2, 3), alpha=80)
    return img, mask


def make_clubs():
    img, mask = draw_clubs()
    finish_clean(img, 128, CLUBS_TEX + ".png")
    out = mask.convert("RGB").resize((128, 128), Image.LANCZOS)
    os.makedirs(os.path.dirname(CLUBS_TEX), exist_ok=True)
    out.save(CLUBS_TEX + "_m.png")
    print("wrote", os.path.relpath(CLUBS_TEX + "_m.png", os.path.join(TEX, "..")))


def make_all():
    make_clubs()
    make_rotations(draw_cart_north, CART_TEX, blur=6, offset=(4, 6), alpha=95)
    make_rotations(draw_bay_north, BAY_TEX, blur=2, offset=(1, 2), alpha=40)


if __name__ == "__main__":
    make_all()
