"""v0.7 art: dogleg corner flag, hedge planter, yardage marker, ball washer,
clubhouse scoreboard (north/east/south), golf bag rack and the dogleg gizmo
icons. Drawn from scratch with Pillow (CC0, like the rest of the mod's art).
Run: python3 art/make_art_v07.py   (make_art.py also calls make_all()).
"""
import os
from PIL import Image, ImageDraw, ImageFilter

from make_art import TEX, SS, OUTLINE, WHITE, WOOD, RED, canvas, s, shadow, ball
from make_art_v05 import finish_clean, WOOD_DARK
from make_art_v06 import rr, circ

B = os.path.join(TEX, "Things/Building/ColonyGolf")
ICON = os.path.join(TEX, "UI/Commands")

ORANGE = (236, 132, 40, 255)
ORANGE_DARK = (176, 88, 22, 255)
LEAF = (70, 128, 56, 255)
LEAF_DARK = (46, 94, 40, 255)
LEAF_LIGHT = (108, 166, 76, 255)
BOARD = (40, 84, 58, 255)
BOARD_DARK = (28, 60, 42, 255)
CHALK = (232, 236, 226, 255)
GOLD = (232, 190, 64, 255)
GOLD_DARK = (176, 132, 30, 255)
WOOD_LIGHT = (196, 146, 92, 255)
BAG_BASE = (232, 232, 232, 255)
BAG_SHADE = (176, 176, 176, 255)
TRIM = (120, 78, 44, 255)
STRAP = (150, 40, 36, 255)
WOOD_HEAD = (110, 70, 38, 255)
WOOD_HEAD_HI = (170, 120, 70, 255)
CRADLE = (64, 44, 26, 255)
STEEL = (186, 190, 196, 255)
STEEL_DARK = (120, 124, 130, 255)
WASHER = (52, 112, 72, 255)
WASHER_DARK = (34, 78, 50, 255)


def rect_canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def finish_rect(img, w, h, path):
    """finish_clean for non-square textures (premultiplied downscale + edge bleed)."""
    out = img.convert("RGBa").resize((w, h), Image.LANCZOS).convert("RGBA")
    rgb = out.convert("RGB")
    a = out.split()[3]
    bled = rgb
    for _ in range(4):
        bled = bled.filter(ImageFilter.MaxFilter(3))
    solid = Image.composite(rgb, bled, a.point(lambda p: 255 if p > 0 else 0))
    solid.putalpha(a)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    solid.save(path)
    print("wrote", os.path.relpath(path, os.path.join(TEX, "..")))


def poly(d, pts, fill):
    d.polygon([tuple(s(p)) for p in pts], fill=fill)


# ---- Dogleg corner flag ---------------------------------------------------------

def draw_pennant(d, x, base_y, top_y, flag=ORANGE, flag_dark=ORANGE_DARK):
    d.line(s((x, base_y, x, top_y)), fill=OUTLINE, width=s(7))
    d.line(s((x, base_y - 2, x, top_y + 2)), fill=WHITE, width=s(3))
    poly(d, [(x + 2, top_y - 2), (x + 40, top_y + 13), (x + 2, top_y + 30)], OUTLINE)
    poly(d, [(x + 5, top_y + 3), (x + 32, top_y + 13), (x + 5, top_y + 24)], flag)
    poly(d, [(x + 5, top_y + 15), (x + 32, top_y + 13), (x + 5, top_y + 24)], flag_dark)


def make_dogleg_marker():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Small base disc with a bent-arrow decal.
    d.ellipse(s((34, 82, 94, 112)), fill=OUTLINE)
    d.ellipse(s((38, 85, 90, 109)), fill=(226, 222, 206, 255))
    d.line(s((48, 101, 64, 96, 66, 90)), fill=ORANGE_DARK, width=s(4), joint="curve")
    poly(d, [(61, 92), (66, 86), (71, 92)], ORANGE_DARK)
    draw_pennant(d, 60, 96, 22)
    img = shadow(img, blur=5, offset=(3, 3), alpha=80)
    finish_clean(img, 128, os.path.join(B, "DoglegMarker.png"))


# ---- Hedge planter --------------------------------------------------------------

def make_hedge():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Planter box (front face visible at the bottom).
    rr(d, (10, 58, 118, 118), 6, WOOD_DARK)
    d.rectangle(s((10, 92, 118, 118)), fill=WOOD)
    for x in (34, 64, 94):
        d.line(s((x, 94, x, 116)), fill=WOOD_DARK, width=s(2))
    d.line(s((10, 92, 118, 92)), fill=OUTLINE, width=s(3))
    # Boxwood: overlapping clumps, darker at the bottom.
    clumps = [(26, 62, 20), (52, 54, 23), (78, 56, 22), (102, 64, 18), (38, 78, 18), (66, 76, 20), (92, 80, 17)]
    for cx, cy, r in clumps:
        circ(d, cx, cy, r + 4, OUTLINE)
    for cx, cy, r in clumps:
        circ(d, cx, cy, r, LEAF_DARK)
    for cx, cy, r in clumps:
        circ(d, cx - 2, cy - 3, r - 4, LEAF)
    for cx, cy, r in clumps:
        circ(d, cx - 6, cy - 8, r * 0.35, LEAF_LIGHT)
    img = shadow(img, blur=6, offset=(3, 4), alpha=90)
    finish_clean(img, 128, os.path.join(B, "Hedge.png"))


# ---- Yardage marker -------------------------------------------------------------

def make_yardage_marker():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    d.ellipse(s((30, 38, 98, 94)), fill=OUTLINE)
    d.ellipse(s((34, 42, 94, 90)), fill=WOOD)
    d.ellipse(s((40, 47, 88, 85)), fill=WHITE)
    d.ellipse(s((50, 55, 78, 77)), fill=RED)
    d.ellipse(s((54, 58, 66, 66)), fill=(240, 120, 110, 255))
    img = shadow(img, blur=3, offset=(1, 2), alpha=60)
    finish_clean(img, 128, os.path.join(B, "YardageMarker.png"))


# ---- Ball washer ----------------------------------------------------------------

def make_ball_washer():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Base plate and post.
    d.ellipse(s((40, 100, 88, 118)), fill=OUTLINE)
    d.ellipse(s((44, 103, 84, 115)), fill=STEEL_DARK)
    rr(d, (58, 50, 70, 110), 3, WASHER_DARK, ow=3)
    # Washer head.
    rr(d, (36, 18, 92, 58), 8, WASHER)
    d.rounded_rectangle(s((40, 22, 88, 34)), radius=s(5), fill=(84, 150, 104, 255))
    # Plunger handle on top, crank on the side.
    d.rectangle(s((60, 6, 68, 20)), fill=OUTLINE)
    d.rectangle(s((62, 8, 66, 20)), fill=STEEL)
    rr(d, (52, 2, 76, 10), 3, (40, 40, 42, 255), ow=2)
    d.line(s((92, 38, 104, 38, 104, 28)), fill=OUTLINE, width=s(6))
    d.line(s((92, 38, 104, 38, 104, 28)), fill=STEEL, width=s(2))
    # Towel hanging from the post.
    poly(d, [(68, 62), (84, 64), (82, 92), (70, 90)], OUTLINE)
    poly(d, [(70, 65), (82, 66), (80, 89), (72, 87)], WHITE)
    d.line(s((72, 80, 80, 81)), fill=(196, 52, 44, 255), width=s(2))
    ball(d, 46, 44, 6)
    img = shadow(img, blur=5, offset=(3, 4), alpha=85)
    finish_clean(img, 128, os.path.join(B, "BallWasher.png"))


# ---- Golf bag rack --------------------------------------------------------------
# v0.9.2: draw a real front, back and side elevation, all right-side up.
# The v0.7.1 art was one front view rotated 0 / -90 / 180, so north was
# upside down and east looked like the rack was lying on its side.

def _club_heads_front(d, cx, top, variant=0):
    """A few club shafts and heads sticking out of a bag, viewed from the front."""
    # (dx, top_adjust, kind)
    sets = (
        ((-7, 0, "wood"), (0, -4, "iron"), (7, 4, "iron"), (12, 8, "putter")),
        ((-6, -2, "iron"), (2, 0, "wood"), (9, 6, "iron")),
        ((-8, 2, "putter"), (-1, -3, "iron"), (6, 1, "wood"), (11, 7, "iron")),
    )
    for dx, adj, kind in sets[variant % 3]:
        x = cx + dx
        t = top + adj
        d.line(s((x, t + 5, x, top + 22)), fill=OUTLINE, width=s(4))
        d.line(s((x, t + 5, x, top + 22)), fill=STEEL_DARK, width=s(2))
        if kind == "wood":
            d.ellipse(s((x - 8, t - 3, x + 5, t + 7)), fill=OUTLINE)
            d.ellipse(s((x - 6, t - 1, x + 3, t + 5)), fill=WOOD_HEAD)
            d.ellipse(s((x - 5, t, x - 2, t + 2)), fill=WOOD_HEAD_HI)
        elif kind == "iron":
            d.polygon([tuple(s(p)) for p in ((x - 1, t + 6), (x - 9, t + 1), (x - 8, t - 2), (x + 2, t + 2))], fill=OUTLINE)
            d.polygon([tuple(s(p)) for p in ((x, t + 5), (x - 7, t + 1), (x - 6, t), (x + 1, t + 3))], fill=STEEL)
        else:
            d.rectangle(s((x - 8, t - 1, x + 2, t + 5)), fill=OUTLINE)
            d.rectangle(s((x - 6, t + 1, x + 1, t + 3)), fill=STEEL)


def _bag_front(d, cx, foot, w, h, variant=0):
    """Upright front-facing bag. foot is the bottom y of the leather base."""
    x0, x1 = cx - w / 2, cx + w / 2
    y0, y1 = foot - h, foot
    _club_heads_front(d, cx, y0 - 26, variant)
    rr(d, (x0, y0, x1, y1), 6, BAG_BASE, ow=3)
    # Right-side shade.
    d.rectangle(s((x1 - 6, y0 + 4, x1, y1 - 4)), fill=BAG_SHADE)
    # Collar and base trim.
    d.rounded_rectangle(s((x0, y0, x1, y0 + 8)), radius=s(4), fill=TRIM)
    d.rounded_rectangle(s((x0, y1 - 8, x1, y1)), radius=s(4), fill=TRIM)
    # Pocket.
    pw = w * 0.42
    d.rounded_rectangle(s((cx - pw / 2 - 1, y0 + h * 0.38, cx + pw / 2 + 1, y0 + h * 0.72)), radius=s(3), fill=OUTLINE)
    d.rounded_rectangle(s((cx - pw / 2, y0 + h * 0.40, cx + pw / 2, y0 + h * 0.70)), radius=s(3), fill=TRIM)


def _bag_back(d, cx, foot, w, h, variant=0):
    """Back of a bag: darker, no pocket, clubs still peek over the top."""
    x0, x1 = cx - w / 2, cx + w / 2
    y0, y1 = foot - h, foot
    _club_heads_front(d, cx, y0 - 26, variant)
    rr(d, (x0, y0, x1, y1), 6, TRIM, ow=3)
    d.rectangle(s((x0 + 3, y0 + 8, x1 - 3, y1 - 8)), fill=WOOD_DARK)
    d.rounded_rectangle(s((x0, y0, x1, y0 + 8)), radius=s(4), fill=(90, 58, 32, 255))
    d.rounded_rectangle(s((x0, y1 - 8, x1, y1)), radius=s(4), fill=(90, 58, 32, 255))
    # Center seam.
    d.line(s((cx, y0 + 10, cx, y1 - 10)), fill=OUTLINE, width=s(2))


def _club_heads_side(d, cx, top, variant=0):
    """Club shafts in profile (heads point toward +x). Drawn upright; the bag layer is rotated."""
    sets = ((-2, "wood"), (2, "iron"), (6, "iron")) if variant != 1 else ((-1, "iron"), (3, "wood"), (7, "putter"))
    for i, (dx, kind) in enumerate(sets):
        x = cx + dx
        t = top + i * 2
        d.line(s((x, t + 5, x, top + 24)), fill=OUTLINE, width=s(4))
        d.line(s((x, t + 5, x, top + 24)), fill=STEEL_DARK, width=s(2))
        if kind == "wood":
            d.ellipse(s((x - 2, t - 3, x + 11, t + 6)), fill=OUTLINE)
            d.ellipse(s((x, t - 1, x + 9, t + 4)), fill=WOOD_HEAD)
            d.ellipse(s((x + 5, t, x + 8, t + 2)), fill=WOOD_HEAD_HI)
        elif kind == "iron":
            d.polygon([tuple(s(p)) for p in ((x - 1, t + 5), (x + 8, t - 1), (x + 8, t + 3), (x, t + 7))], fill=OUTLINE)
            d.polygon([tuple(s(p)) for p in ((x, t + 5), (x + 6, t + 1), (x + 6, t + 3), (x + 1, t + 6))], fill=STEEL)
        else:
            d.rectangle(s((x - 1, t - 1, x + 8, t + 4)), fill=OUTLINE)
            d.rectangle(s((x, t, x + 6, t + 3)), fill=STEEL)


def _bag_side(img, foot, cx, depth, h, variant=0, lean=-12):
    """Bag in profile, leaning toward +x (the front). Drawn on a layer and rotated."""
    layer = canvas(128)
    d = ImageDraw.Draw(layer)
    x0, x1 = cx - depth / 2, cx + depth / 2
    y0, y1 = foot - h, foot
    _club_heads_side(d, cx + 2, y0 - 24, variant=variant)
    rr(d, (x0, y0, x1, y1), 6, BAG_BASE, ow=3)
    d.rectangle(s((x1 - 6, y0 + 6, x1, y1 - 6)), fill=BAG_SHADE)
    d.rounded_rectangle(s((x0, y0, x1, y0 + 8)), radius=s(4), fill=TRIM)
    d.rounded_rectangle(s((x0, y1 - 8, x1, y1)), radius=s(4), fill=TRIM)
    # Side strap, a gentle bulge toward the front.
    d.line(s((x1 - 1, y0 + 16, x1 + 6, (y0 + y1) / 2, x1 - 1, y1 - 14)), fill=OUTLINE, width=s(5), joint="curve")
    d.line(s((x1 - 1, y0 + 16, x1 + 6, (y0 + y1) / 2, x1 - 1, y1 - 14)), fill=(70, 50, 34, 255), width=s(2), joint="curve")
    layer = layer.rotate(lean, resample=Image.BICUBIC, center=(s(cx), s(foot - 2)))
    return Image.alpha_composite(img, layer)


def draw_rack_south():
    """Front of the rack: three bags facing you, feet at the bottom, clubs up."""
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Posts first. The upper rail sits at the bag necks so clubs clear it.
    for x in (10, 110):
        rr(d, (x, 32, x + 8, 114), 2, WOOD_DARK)
    rr(d, (8, 38, 120, 54), 4, WOOD_DARK)
    d.rectangle(s((12, 41, 116, 46)), fill=WOOD_LIGHT)
    # Red straps on the rail, one over each slot.
    for cx in (34, 64, 94):
        d.rectangle(s((cx - 3, 36, cx + 3, 56)), fill=OUTLINE)
        d.rectangle(s((cx - 1, 38, cx + 1, 54)), fill=STRAP)
    # Base with three cradles (behind the bags so they sit in the holes).
    rr(d, (6, 92, 122, 116), 5, WOOD)
    d.rectangle(s((8, 94, 120, 100)), fill=WOOD_LIGHT)
    for cx in (34, 64, 94):
        d.ellipse(s((cx - 14, 98, cx + 14, 114)), fill=OUTLINE)
        d.ellipse(s((cx - 11, 100, cx + 11, 112)), fill=CRADLE)
    # Bags: neck at the rail, clubs drawn after so they stand above it.
    for i, cx in enumerate((34, 64, 94)):
        _bag_front(d, cx, foot=110, w=28, h=66, variant=i)
    return shadow(img, blur=5, offset=(3, 4), alpha=85)


def draw_rack_north():
    """Back of the rack: a plank backboard, right-side up, clubs peek over the top."""
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Club heads first so they sit above the backboard.
    for i, cx in enumerate((34, 64, 94)):
        _club_heads_front(d, cx, 12, variant=i)
    for x in (10, 110):
        rr(d, (x, 32, x + 8, 114), 2, WOOD_DARK)
    # Solid backboard with plank lines and a cross brace, like the scoreboard back.
    rr(d, (8, 32, 120, 104), 5, WOOD_DARK)
    for y in range(36, 100, 14):
        d.rectangle(s((14, y, 114, y + 11)), fill=WOOD)
        d.line(s((14, y + 11, 114, y + 11)), fill=WOOD_DARK, width=s(2))
    d.line(s((20, 44, 108, 92)), fill=WOOD_DARK, width=s(5))
    d.line(s((20, 92, 108, 44)), fill=WOOD_DARK, width=s(5))
    d.line(s((14, 36, 114, 36)), fill=WOOD_LIGHT, width=s(2))
    # Base from behind (no cradle holes).
    rr(d, (6, 98, 122, 116), 5, WOOD_DARK)
    d.rectangle(s((8, 100, 120, 106)), fill=WOOD)
    return shadow(img, blur=5, offset=(3, 4), alpha=85)


def draw_rack_east():
    """Side of the rack, standing upright. Front faces right (east); west flips this."""
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # Two upright posts and a nearly level top rail (a slight recede, not a slanted crane).
    rr(d, (42, 32, 54, 114), 2, WOOD_DARK)
    rr(d, (76, 36, 88, 114), 2, WOOD)
    rr(d, (40, 36, 90, 52), 4, WOOD_DARK)
    d.rectangle(s((44, 39, 86, 46)), fill=WOOD_LIGHT)
    # Red strap around the rail.
    d.rectangle(s((62, 34, 68, 54)), fill=OUTLINE)
    d.rectangle(s((64, 36, 66, 52)), fill=STRAP)
    # Base, a little deeper front-to-back, feet at the bottom.
    rr(d, (34, 94, 98, 116), 5, WOOD)
    d.rectangle(s((36, 96, 96, 102)), fill=WOOD_LIGHT)
    # Bag in profile, leaning toward the front (right). West is this texture flipped.
    img = _bag_side(img, foot=112, cx=62, depth=28, h=66, variant=0, lean=-10)
    return shadow(img, blur=5, offset=(3, 4), alpha=85)


def make_bag_rack():
    path = os.path.join(B, "GolfBagRack")
    south = draw_rack_south()
    finish_clean(south, 128, path + "_south.png")
    # Unsuffixed copy is the architect-menu icon and a fallback for older previews.
    finish_clean(south, 128, path + ".png")
    finish_clean(draw_rack_north(), 128, path + "_north.png")
    finish_clean(draw_rack_east(), 128, path + "_east.png")


# ---- Scoreboard -----------------------------------------------------------------

def draw_scoreboard_south():
    """Front of the board, 256x128 texels: what you see with the default rotation."""
    img = rect_canvas(256, 128)
    d = ImageDraw.Draw(img)
    # Posts and feet.
    for x in (22, 222):
        rr(d, (x, 60, x + 12, 122), 2, WOOD_DARK)
        d.rounded_rectangle(s((x - 6, 116, x + 18, 124)), radius=s(2), fill=OUTLINE)
    # Board frame.
    rr(d, (8, 6, 248, 104), 6, WOOD)
    d.rectangle(s((14, 12, 242, 98)), fill=BOARD)
    d.line(s((14, 12, 242, 12)), fill=WOOD_LIGHT, width=s(2))
    # Header plate with a little flag.
    rr(d, (80, 0, 176, 22), 4, (226, 216, 186, 255), ow=3)
    d.line(s((94, 18, 94, 4)), fill=OUTLINE, width=s(2))
    poly(d, [(95, 4), (106, 8), (95, 12)], RED)
    for i, x in enumerate(range(112, 168, 9)):
        d.rectangle(s((x, 9, x + 5, 13)), fill=(80, 70, 56, 255))
    # Rows: position number (gold), a name (chalk), a score box.
    for row in range(4):
        y = 30 + row * 17
        d.rectangle(s((24, y, 36, y + 10)), fill=GOLD if row == 0 else GOLD_DARK)
        w = (120, 96, 108, 84)[row]
        d.rectangle(s((46, y + 3, 46 + w, y + 7)), fill=CHALK)
        d.rectangle(s((190, y, 230, y + 10)), fill=BOARD_DARK)
        d.rectangle(s((196, y + 3, 224, y + 7)), fill=CHALK if row else (240, 210, 110, 255))
    # Chalk dust and highlight.
    d.line(s((16, 96, 240, 96)), fill=BOARD_DARK, width=s(3))
    return shadow(img, blur=6, offset=(3, 4), alpha=90)


def draw_scoreboard_north():
    """Back of the board: plain planks and bracing."""
    img = rect_canvas(256, 128)
    d = ImageDraw.Draw(img)
    for x in (22, 222):
        rr(d, (x, 60, x + 12, 122), 2, WOOD_DARK)
        d.rounded_rectangle(s((x - 6, 116, x + 18, 124)), radius=s(2), fill=OUTLINE)
    rr(d, (8, 6, 248, 104), 6, WOOD_DARK)
    for y in range(12, 100, 14):
        d.rectangle(s((14, y, 242, y + 11)), fill=WOOD)
        d.line(s((14, y + 11, 242, y + 11)), fill=WOOD_DARK, width=s(2))
    d.line(s((20, 20, 236, 92)), fill=WOOD_DARK, width=s(6))
    d.line(s((20, 92, 236, 20)), fill=WOOD_DARK, width=s(6))
    return shadow(img, blur=6, offset=(3, 4), alpha=90)


def draw_scoreboard_east():
    """Side view, 128x256 texels (the board seen edge-on, standing tall)."""
    img = rect_canvas(128, 256)
    d = ImageDraw.Draw(img)
    # Foot running front to back.
    rr(d, (40, 222, 92, 236), 3, WOOD_DARK)
    # Edge of the board: frame with a sliver of green face.
    rr(d, (56, 14, 76, 228), 4, WOOD)
    d.rectangle(s((70, 18, 74, 224)), fill=BOARD)
    d.line(s((60, 18, 60, 224)), fill=WOOD_LIGHT, width=s(2))
    # Header plate sticking up.
    rr(d, (58, 4, 74, 22), 2, (226, 216, 186, 255), ow=2)
    return shadow(img, blur=6, offset=(3, 4), alpha=90)


def make_scoreboard():
    path = os.path.join(B, "Scoreboard")
    finish_rect(draw_scoreboard_south(), 256, 128, path + "_south.png")
    finish_rect(draw_scoreboard_north(), 256, 128, path + "_north.png")
    finish_rect(draw_scoreboard_east(), 128, 256, path + "_east.png")


# ---- Dogleg gizmo icons ---------------------------------------------------------

def draw_dogleg_icon(d):
    # Fairway bending right: tee bottom-left, corner flag top-left, green right.
    d.line(s((26, 112, 26, 38, 98, 38)), fill=OUTLINE, width=s(26), joint="curve")
    d.line(s((26, 112, 26, 38, 98, 38)), fill=(110, 170, 80, 255), width=s(18), joint="curve")
    d.line(s((26, 106, 26, 40, 92, 40)), fill=WHITE, width=s(3), joint="curve")
    circ(d, 104, 38, 16, OUTLINE)
    circ(d, 104, 38, 13, (124, 190, 96, 255))
    d.line(s((104, 38, 104, 12)), fill=OUTLINE, width=s(3))
    poly(d, [(105, 12), (120, 18), (105, 24)], RED)
    draw_pennant_small(d, 22, 44, 14)


def draw_pennant_small(d, x, base_y, top_y):
    d.line(s((x, base_y, x, top_y)), fill=OUTLINE, width=s(5))
    d.line(s((x, base_y - 1, x, top_y + 1)), fill=WHITE, width=s(2))
    poly(d, [(x + 2, top_y - 1), (x + 22, top_y + 8), (x + 2, top_y + 17)], OUTLINE)
    poly(d, [(x + 4, top_y + 2), (x + 17, top_y + 8), (x + 4, top_y + 14)], ORANGE)


def make_dogleg_icons():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    draw_dogleg_icon(d)
    circ(d, 96, 96, 22, OUTLINE)
    circ(d, 96, 96, 18, (80, 170, 90, 255))
    d.rectangle(s((86, 93, 106, 99)), fill=WHITE)
    d.rectangle(s((93, 86, 99, 106)), fill=WHITE)
    finish_clean(img, 64, os.path.join(ICON, "ColonyGolf_DoglegAdd.png"))

    img = canvas(128)
    d = ImageDraw.Draw(img)
    draw_dogleg_icon(d)
    circ(d, 96, 96, 22, OUTLINE)
    circ(d, 96, 96, 18, (200, 60, 50, 255))
    d.line(s((87, 87, 105, 105)), fill=WHITE, width=s(6))
    d.line(s((105, 87, 87, 105)), fill=WHITE, width=s(6))
    finish_clean(img, 64, os.path.join(ICON, "ColonyGolf_DoglegClear.png"))


def make_all():
    make_dogleg_marker()
    make_hedge()
    make_yardage_marker()
    make_ball_washer()
    make_bag_rack()
    make_scoreboard()
    make_dogleg_icons()


if __name__ == "__main__":
    make_all()
