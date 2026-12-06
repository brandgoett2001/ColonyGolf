"""v1.0.1 Workshop key art (art only): previews/v101_preview_A.png and _B.png, and
ColonyGolf/About/Preview.png (a copy of the chosen variant).

A stylized key-art scene of a RimWorld-style colony course, built from the mod's own
textures (tee, hole and flag, bag rack, cart, windsock, scoreboard, trophy, hedge, and
the Fairway / Rough / PuttingGreen / Bunker / WaterHazard / TeeBox ground textures)
plus a few things drawn here from scratch (soil, trees, pawns, ball trail, logo).
It is NOT a gameplay screenshot. Nothing is copied from the base game.

Logo font: Fraunces (variable), tagline and credit: Josefin Sans. Both are Google Fonts
under the SIL Open Font License 1.1.

Rendered at 2x (2560x1440) and downsampled to 1280x720.
Run: python3 art/make_preview_v101.py
"""
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..")
TEX = os.path.join(ROOT, "ColonyGolf", "Textures")
OUTDIR = os.path.join(ROOT, "previews")
FONTS = "/usr/share/fonts/truetype/sand-box/google/"
FRAUNCES = FONTS + "Fraunces/Fraunces-VariableFont_SOFT,WONK,opsz,wght.ttf"
FRAUNCES_I = FONTS + "Fraunces/Fraunces-Italic-VariableFont_SOFT,WONK,opsz,wght.ttf"
JOSEFIN = FONTS + "Josefin Sans/JosefinSans-VariableFont_wght.ttf"

SS = 2
W, H = 1280, 720
CW, CH = W * SS, H * SS
KS = 1.55          # canvas px per texture px for every mod sprite (one scale for all)
OUTLINE = (34, 30, 26)
LIGHT = np.array([-0.62, -0.78])   # light comes from the upper left

# ----------------------------------------------------------------------------- helpers


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def fbm(seed, octaves, w=CW, h=CH):
    """Value noise in about [-1, 1]. octaves: list of (feature size in canvas px, amplitude)."""
    out = np.zeros((h, w), np.float32)
    tot = 0.0
    for i, (size, amp) in enumerate(octaves):
        rs = np.random.RandomState(seed * 101 + i)
        gw, gh = int(w / size) + 3, int(h / size) + 3
        g = rs.rand(gh, gw).astype(np.float32)
        im = Image.fromarray(g, mode="F").resize((gw * 16, gh * 16), Image.BICUBIC)
        im = im.resize((int(gw * size), int(gh * size)), Image.BICUBIC)
        a = np.asarray(im)[:h, :w]
        out += (a - 0.5) * 2 * amp
        tot += amp
    return out / max(tot, 1e-6)


def tex_rgb(rel):
    return Image.open(os.path.join(TEX, rel)).convert("RGB")


def tile_fill(rel, span, angle=0.0, shift=(0, 0)):
    """Tile a ground texture so one texture covers `span` canvas px, rotated by angle."""
    im = tex_rgb(rel).resize((int(span), int(span)), Image.LANCZOS)
    diag = int(math.hypot(CW, CH)) + int(span) * 2
    n = diag // int(span) + 2
    big = Image.new("RGB", (n * int(span), n * int(span)))
    for ix in range(n):
        for iy in range(n):
            big.paste(im, (ix * int(span), iy * int(span)))
    big = big.rotate(angle, resample=Image.BICUBIC)
    cx, cy = big.width // 2 + shift[0], big.height // 2 + shift[1]
    crop = big.crop((cx - CW // 2, cy - CH // 2, cx - CW // 2 + CW, cy - CH // 2 + CH))
    return np.asarray(crop, np.float32)


def mask_from(draw_fn, blur, noise_seed, noise_amp, soft=0.07, noise_size=70):
    m = Image.new("L", (CW, CH), 0)
    draw_fn(ImageDraw.Draw(m))
    a = np.asarray(m.filter(ImageFilter.GaussianBlur(blur)), np.float32) / 255.0
    n = fbm(noise_seed, [(noise_size, 1.0), (noise_size / 2.4, 0.5)]) * noise_amp
    return smoothstep(0.5 - soft, 0.5 + soft, a + n)


def mix(base, layer, m, strength=1.0):
    return base * (1 - m[..., None] * strength) + layer * (m[..., None] * strength)


def P(x, y):
    return (x * SS, y * SS)


def bezier_path(pts, steps=240):
    """Catmull-Rom through points (final px) -> list of canvas points."""
    pts = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = pts[i - 1], pts[i], pts[i + 1], pts[i + 2]
        for j in range(steps // (len(pts) - 3)):
            t = j / (steps // (len(pts) - 3))
            t2, t3 = t * t, t * t * t
            x = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3)
            y = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)
            out.append((x * SS, y * SS))
    out.append((pts[-2][0] * SS, pts[-2][1] * SS))
    return out


def width_at(t, profile):
    """profile: list of (t, width in final px) -> linear interpolation."""
    for (t0, w0), (t1, w1) in zip(profile, profile[1:]):
        if t0 <= t <= t1:
            u = (t - t0) / max(t1 - t0, 1e-6)
            u = u * u * (3 - 2 * u)
            return (w0 + (w1 - w0) * u) * SS
    return profile[-1][1] * SS


# ----------------------------------------------------------------------------- sprites


def load_sprite(rel, mult=1.0):
    im = Image.open(os.path.join(TEX, "Things", rel)).convert("RGBA")
    s = KS * mult
    return im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)


def shadow_layer(im, dx, dy, blur, alpha, color=(26, 20, 12)):
    a = im.split()[3]
    pad = int(blur * 3 + max(abs(dx), abs(dy)) + 4)
    big = Image.new("L", (im.width + pad * 2, im.height + pad * 2), 0)
    big.paste(a, (pad, pad))
    big = big.filter(ImageFilter.GaussianBlur(blur))
    big = big.point(lambda v: int(v * alpha))
    sh = Image.new("RGBA", big.size, color + (0,))
    sh.putalpha(big)
    return sh, pad


def put(scene, im, x, y, anchor=(0.5, 0.5), sh=(14, 20, 9, 0.34), ao=0.20):
    """Place a sprite at final-px position (x, y); anchor is the sprite fraction that lands there."""
    px = int(x * SS - im.width * anchor[0])
    py = int(y * SS - im.height * anchor[1])
    if ao:
        s2, pad = shadow_layer(im, 0, 3, 16, ao)
        scene.alpha_composite(s2, (px - pad, py - pad))
    if sh:
        s1, pad = shadow_layer(im, sh[0], sh[1], sh[2], sh[3])
        scene.alpha_composite(s1, (px - pad, py - pad))
    scene.alpha_composite(im, (px, py))


def make_tree(seed, diameter, palette=0):
    """Top-down tree canopy in the mod's flat, thick-outline style (drawn from scratch)."""
    rnd = random.Random(seed)
    R = 2  # local oversample
    D = int(diameter * R)
    pad = 16 * R
    img = Image.new("RGBA", (D + pad * 2, D + pad * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = cy = D / 2 + pad
    pals = [
        ((44, 84, 44), (68, 112, 54), (98, 140, 70), (128, 164, 86)),
        ((50, 86, 48), (76, 118, 56), (108, 146, 72), (140, 170, 88)),
        ((58, 90, 44), (88, 122, 52), (120, 150, 66), (150, 172, 80)),
    ][palette % 3]
    dark, base, mid, hi = pals
    blobs = []
    n = 15
    for i in range(n):
        ang = rnd.uniform(0, math.tau)
        rad = (D * 0.30) * math.sqrt(rnd.random())
        r = D * rnd.uniform(0.17, 0.25)
        blobs.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad, r))
    blobs.append((cx, cy, D * 0.30))
    ow = 6 * R
    for bx, by, r in blobs:
        d.ellipse((bx - r - ow, by - r - ow, bx + r + ow, by + r + ow), fill=OUTLINE + (255,))
    for bx, by, r in blobs:
        d.ellipse((bx - r, by - r, bx + r, by + r), fill=dark + (255,))
    for bx, by, r in blobs:
        rr = r * 0.82
        d.ellipse((bx - rr - r * 0.10, by - rr - r * 0.14, bx + rr - r * 0.10, by + rr - r * 0.14), fill=base + (255,))
    for bx, by, r in blobs:
        rr = r * 0.50
        d.ellipse((bx - rr - r * 0.22, by - rr - r * 0.30, bx + rr - r * 0.22, by + rr - r * 0.30), fill=mid + (255,))
    for bx, by, r in blobs:
        if rnd.random() < 0.6:
            rr = r * 0.20
            d.ellipse((bx - rr - r * 0.34, by - rr - r * 0.42, bx + rr - r * 0.34, by + rr - r * 0.42), fill=hi + (255,))
    # a few dark leaf gaps
    for _ in range(18):
        a = rnd.uniform(0, math.tau)
        rad = D * 0.38 * math.sqrt(rnd.random())
        gx, gy = cx + math.cos(a) * rad, cy + math.sin(a) * rad
        rr = D * rnd.uniform(0.012, 0.024)
        d.ellipse((gx - rr, gy - rr, gx + rr, gy + rr), fill=dark + (255,))
    return img.resize((img.width // R, img.height // R), Image.LANCZOS)


def make_pawn(shirt, hair, skin=(222, 182, 148), swing=False, facing="east", seed=1):
    """A small RimWorld-style top-down colonist silhouette: shoulders, head, hair, a club."""
    R = 4
    S = int(64 * R)
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = S / 2, S / 2

    def ell(box, fill, ow=0):
        x0, y0, x1, y1 = box
        if ow:
            d.ellipse((x0 - ow, y0 - ow, x1 + ow, y1 + ow), fill=OUTLINE + (255,))
        d.ellipse(box, fill=fill + (255,))

    o = 2.6 * R
    if swing:
        # club: shaft from hands out front to the ball, head at the end
        d.line((cx + 6 * R, cy - 4 * R, cx + 30 * R, cy - 14 * R), fill=OUTLINE + (255,), width=int(4.2 * R))
        d.line((cx + 6 * R, cy - 4 * R, cx + 30 * R, cy - 14 * R), fill=(176, 180, 186, 255), width=int(1.8 * R))
        ell((cx + 28 * R, cy - 18 * R, cx + 36 * R, cy - 11 * R), (150, 154, 160), ow=1.8 * R)
    # shoulders / torso (wider across the north-south axis since he faces east)
    ell((cx - 9 * R, cy - 15 * R, cx + 8 * R, cy + 15 * R), shirt, ow=o)
    # arms
    ell((cx + 1 * R, cy - 13 * R, cx + 13 * R, cy - 4 * R), shirt, ow=o * 0.8)
    ell((cx + 1 * R, cy - 1 * R, cx + 13 * R, cy + 8 * R), shirt, ow=o * 0.8)
    ell((cx + 11 * R, cy - 9 * R, cx + 17 * R, cy - 3 * R), skin, ow=1.6 * R)
    ell((cx + 11 * R, cy + 1 * R, cx + 17 * R, cy + 7 * R), skin, ow=1.6 * R)
    # head
    ell((cx - 7 * R, cy - 10 * R, cx + 9 * R, cy + 9 * R), skin, ow=o)
    # hair covers the back / top of the head
    d.pieslice((cx - 7 * R, cy - 10 * R, cx + 9 * R, cy + 9 * R), 100, 262, fill=hair + (255,))
    ell((cx - 6 * R, cy - 9 * R, cx + 3 * R, cy + 8 * R), hair)
    return img.resize((int(S / R * SS * 1.6), int(S / R * SS * 1.6)), Image.LANCZOS)


# ----------------------------------------------------------------------------- the scene


def build_ground(layout):
    T, G = layout["tee"], layout["green"]
    # --- soil base
    n1 = fbm(11, [(260, 1.0), (90, 0.7), (30, 0.4)])
    soil_a = np.array([112, 92, 70], np.float32)
    soil_b = np.array([86, 70, 52], np.float32)
    t = (n1 * 0.5 + 0.5)[..., None]
    ground = soil_a * t + soil_b * (1 - t)
    sp = fbm(5, [(6, 1.0), (3, 0.8)])
    ground += (np.clip(sp - 0.35, 0, 1) * 70)[..., None] * np.array([1.0, 0.9, 0.75], np.float32)  # pebbles
    ground -= (np.clip(-sp - 0.35, 0, 1) * 40)[..., None]

    # --- rough grass over most of the frame, soil showing at the margins
    yy, xx = np.mgrid[0:CH, 0:CW].astype(np.float32)
    edge = np.minimum.reduce([xx / (CW * 0.5), (CW - xx) / (CW * 0.5), yy / (CH * 0.5), (CH - yy) / (CH * 0.5)])
    edge = np.clip(edge * 3.2, 0, 1)
    gn = fbm(21, [(520, 1.0), (180, 0.7), (60, 0.35)])
    soil_zone = np.zeros((CH, CW), np.float32)
    for (zx, zy, zr) in layout["soil"]:
        soil_zone = np.maximum(soil_zone, np.clip(1 - np.hypot(xx - zx * SS, yy - zy * SS) / (zr * SS), 0, 1))
    grass_amt = smoothstep(0.30, 0.46, edge * 0.55 + 0.45 + gn * 0.30 - soil_zone * 0.85)
    rough = tile_fill("Terrain/ColonyGolf/Rough.png", 2.6 * 128 * KS * 0.5, 17)
    rough = rough * np.array([1.30, 1.20, 1.02], np.float32)   # a little warmer / drier
    # dry patches inside the rough
    dry = smoothstep(0.35, 0.7, fbm(31, [(300, 1.0), (110, 0.5)]) * 0.5 + 0.5)
    rough = rough * (1 - dry[..., None] * 0.20) + np.array([120, 108, 62], np.float32) * (dry[..., None] * 0.20)
    ground = mix(ground, rough, grass_amt)
    # dark soil fringe at the grass edge (grass lip)
    lip = smoothstep(0.0, 1.0, 1 - np.abs(grass_amt - 0.5) * 2) * 0.22
    ground = ground * (1 - lip[..., None]) + np.array([52, 44, 30], np.float32) * lip[..., None]

    # --- fairway: a dogleg path with a width profile
    path = bezier_path(layout["path"], 300)
    prof = layout["width"]
    angle = layout["stripe_angle"]

    def draw_fairway(grow):
        def fn(d):
            for i, (x, y) in enumerate(path):
                w = width_at(i / (len(path) - 1), prof) + grow
                d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=255)
        return fn

    semi = mask_from(draw_fairway(20 * SS), 12 * SS, 41, 0.10, soft=0.10)
    fair = mask_from(draw_fairway(0), 8 * SS, 43, 0.07, soft=0.05)
    fairway = tile_fill("Terrain/ColonyGolf/Fairway.png", 4.0 * 128 * KS * 0.55, angle)
    fm = fairway.mean((0, 1))
    fairway = (fm + (fairway - fm) * 1.55) * np.array([1.30, 1.22, 1.12], np.float32)
    semicut = rough * 0.72 + fairway * 0.40
    ground = mix(ground, semicut, semi, 0.8)
    ground = mix(ground, fairway, fair)
    # fairway edge definition: thin darker rim
    rim = smoothstep(0.0, 1.0, 1 - np.abs(fair - 0.5) * 2) * 0.12
    ground = ground * (1 - rim[..., None]) + np.array([40, 66, 34], np.float32) * rim[..., None]

    # --- tee box
    tx, ty = T
    teebox = mask_from(lambda d: d.rounded_rectangle(P(tx - 78, ty - 54) + P(tx + 62, ty + 52), radius=30 * SS, fill=255), 6 * SS, 51, 0.05, soft=0.04)
    tb = tile_fill("Terrain/ColonyGolf/TeeBox.png", 3.2 * 128 * KS * 0.5, 0)
    tb = tb * np.array([1.25, 1.2, 1.1], np.float32)
    ground = mix(ground, tb, teebox)

    # --- green with a fringe
    gx, gy = G
    ra, rb = layout["green_r"]
    def draw_green(grow):
        def fn(d):
            d.ellipse(P(gx - ra - grow, gy - rb - grow) + P(gx + ra + grow, gy + rb + grow), fill=255)
            d.ellipse(P(gx - ra * 0.75 - grow - 30, gy - rb * 0.6 - grow + 8) + P(gx + ra * 0.55 + grow - 30, gy + rb * 0.9 + grow + 8), fill=255)
        return fn
    fringe = mask_from(draw_green(16), 8 * SS, 61, 0.08, soft=0.06)
    green = mask_from(draw_green(0), 5 * SS, 63, 0.06, soft=0.04)
    gtex = tile_fill("Terrain/ColonyGolf/PuttingGreen.png", 2.4 * 128 * KS, 0)
    gtex = gtex * np.array([1.05, 1.03, 0.94], np.float32)
    ground = mix(ground, fairway * 0.92, fringe, 0.95)
    ground = mix(ground, gtex, green)

    # --- bunkers
    for (bx, by, ba, bb, rot) in layout["bunkers"]:
        def draw_b(d, bx=bx, by=by, ba=ba, bb=bb):
            d.ellipse(P(bx - ba, by - bb) + P(bx + ba, by + bb), fill=255)
            d.ellipse(P(bx - ba * 0.2, by - bb * 1.0) + P(bx + ba * 1.0, by + bb * 0.4), fill=255)
        bm = mask_from(draw_b, 6 * SS, 71 + int(bx), 0.08, soft=0.05, noise_size=50)
        # lip shadow: bunkers are sunk, so the upper-left inner edge is dark
        bm_shift = np.roll(np.roll(bm, int(6 * SS), axis=0), int(5 * SS), axis=1)
        inner = np.clip(bm - bm_shift, 0, 1)
        sand = tile_fill("Terrain/ColonyGolf/Bunker.png", 3.0 * 128 * KS * 0.5, 13) * np.array([1.0, 0.97, 0.88], np.float32)
        outer_rim = np.clip(np.asarray(Image.fromarray((bm * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(7 * SS)), np.float32) / 255.0 - bm * 0.0, 0, 1)
        ground = mix(ground, ground * 0.7, np.clip(outer_rim * (1 - bm) * 0.9, 0, 1))
        ground = mix(ground, sand, bm)
        ground = mix(ground, np.array([120, 98, 64], np.float32), inner, 0.55)

    # --- pond with a soft muddy bank
    for (px_, py_, pa, pb_) in layout["ponds"]:
        def draw_p(d, px_=px_, py_=py_, pa=pa, pb_=pb_):
            d.ellipse(P(px_ - pa, py_ - pb_) + P(px_ + pa, py_ + pb_), fill=255)
            d.ellipse(P(px_ - pa * 0.2, py_ - pb_ * 0.9) + P(px_ + pa * 1.05, py_ + pb_ * 0.5), fill=255)
        wm = mask_from(draw_p, 9 * SS, 81 + int(px_), 0.09, soft=0.06, noise_size=60)
        bank = mask_from(lambda d, f=draw_p: f(d), 22 * SS, 83 + int(px_), 0.10, soft=0.2, noise_size=60)
        bank = np.clip(np.asarray(Image.fromarray((wm * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(14 * SS)), np.float32) / 255.0 * 1.6, 0, 1)
        ground = mix(ground, ground * np.array([0.78, 0.74, 0.62], np.float32), np.clip(bank * (1 - wm), 0, 1), 0.9)
        water = tile_fill("Terrain/ColonyGolf/WaterHazard.png", 4.2 * 128 * KS * 0.5, 8) * np.array([0.92, 0.98, 1.0], np.float32)
        # depth: darker toward the middle, lighter at the shore
        dist = np.asarray(Image.fromarray((wm * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(26 * SS)), np.float32) / 255.0
        water = water * (0.78 + 0.34 * (1 - dist))[..., None]
        # sky reflection streaks
        streak = fbm(91, [(160, 1.0), (40, 0.4)])
        water = water + (np.clip(streak, 0, 1) * 22)[..., None]
        ground = mix(ground, water, wm)
        shore = np.clip(1 - np.abs(wm - 0.5) * 2, 0, 1) * 0.18
        ground = ground * (1 - shore[..., None]) + np.array([188, 196, 170], np.float32) * shore[..., None]

    # a few embedded stones on the soil (simple, outlined, drawn here)
    img = Image.fromarray(np.clip(ground, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    d = ImageDraw.Draw(img)
    rnd = random.Random(7)
    for (sx, sy, sr) in layout["stones"]:
        for k in range(rnd.randint(2, 3)):
            ox, oy = rnd.uniform(-sr, sr) * 1.1, rnd.uniform(-sr, sr) * 0.7
            r = sr * rnd.uniform(0.45, 0.9) * SS
            cx, cy = (sx + ox) * SS, (sy + oy) * SS
            d.ellipse((cx - r - 2 * SS, cy - r * 0.8 - 2 * SS + 3, cx + r + 2 * SS, cy + r * 0.8 + 2 * SS + 3), fill=(30, 24, 16, 90))
            d.ellipse((cx - r - 1.5 * SS, cy - r * 0.8 - 1.5 * SS, cx + r + 1.5 * SS, cy + r * 0.8 + 1.5 * SS), fill=OUTLINE + (255,))
            d.ellipse((cx - r, cy - r * 0.8, cx + r, cy + r * 0.8), fill=(126, 120, 108, 255))
            d.ellipse((cx - r * 0.7, cy - r * 0.62, cx + r * 0.25, cy + r * 0.05), fill=(156, 150, 136, 255))
    return img


def ball_arc(scene, layout):
    T, G = layout["tee"], layout["flag_base"]
    hmax = layout["arc_h"]
    t_ball = layout["ball_t"]

    def pos(t):
        gx = T[0] + (G[0] - T[0]) * t
        gy = T[1] + (G[1] - T[1]) * t
        h = hmax * 4 * t * (1 - t)
        return gx, gy, h

    # ground track (faint dotted line where the ball's shadow runs)
    sh = Image.new("RGBA", scene.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    for i in range(0, 60):
        t = 0.03 + i / 60 * (t_ball - 0.03)
        gx, gy, h = pos(t)
        a = int(60 * (1 - 0.6 * min(1, h / hmax)))
        r = (2.6 + 1.6 * (h / hmax)) * SS
        sd.ellipse(((gx + 6 * (h / hmax)) * SS - r, (gy + 10 * (h / hmax)) * SS - r * 0.6, (gx + 6 * (h / hmax)) * SS + r, (gy + 10 * (h / hmax)) * SS + r * 0.6), fill=(20, 16, 10, a))
    scene.alpha_composite(sh.filter(ImageFilter.GaussianBlur(1.5 * SS)))

    # soft trail: tapered, fading in toward the ball
    trail = Image.new("RGBA", scene.size, (0, 0, 0, 0))
    td = ImageDraw.Draw(trail)
    N = 150
    for i in range(N):
        t = 0.015 + (t_ball - 0.015) * i / N
        gx, gy, h = pos(t)
        u = i / N
        r = (1.2 + 4.8 * u ** 1.4) * SS
        a = int(255 * (u ** 1.5) * 0.9)
        td.ellipse((gx * SS - r, (gy - h) * SS - r, gx * SS + r, (gy - h) * SS + r), fill=(255, 250, 232, a))
    glow = trail.filter(ImageFilter.GaussianBlur(7 * SS))
    glow2 = glow.copy()
    glow2.putalpha(glow.split()[3].point(lambda v: int(v * 0.9)))
    scene.alpha_composite(glow2)
    scene.alpha_composite(trail.filter(ImageFilter.GaussianBlur(0.6 * SS)))

    # the ball, with a ground shadow
    gx, gy, h = pos(t_ball)
    br = 14 * SS
    ball = load_sprite("Mote/ColonyGolf_Ball.png", 1.0)
    ball = ball.resize((int(br * 2), int(br * 2)), Image.LANCZOS)
    shadow = Image.new("RGBA", scene.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).ellipse(((gx + 10) * SS - 9 * SS, (gy + 14) * SS - 5 * SS, (gx + 10) * SS + 9 * SS, (gy + 14) * SS + 5 * SS), fill=(20, 16, 10, 120))
    scene.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(3 * SS)))
    halo = Image.new("RGBA", scene.size, (0, 0, 0, 0))
    ImageDraw.Draw(halo).ellipse((gx * SS - br * 2.2, (gy - h) * SS - br * 2.2, gx * SS + br * 2.2, (gy - h) * SS + br * 2.2), fill=(255, 244, 214, 120))
    scene.alpha_composite(halo.filter(ImageFilter.GaussianBlur(10 * SS)))
    scene.alpha_composite(ball, (int(gx * SS - br), int((gy - h) * SS - br)))
    return pos


def grade(scene, layout, scrim=None):
    """Warm afternoon light, vignette, a touch of desaturation, light grain."""
    a = np.asarray(scene.convert("RGB"), np.float32)
    yy, xx = np.mgrid[0:CH, 0:CW].astype(np.float32)
    nx, ny = xx / CW, yy / CH
    # warm key light from the upper left, cooler fill to the lower right
    k = np.clip(1.0 - (nx * 0.55 + ny * 0.45), 0, 1)
    warm = np.stack([1.0 + 0.10 * k, 1.0 + 0.02 * k, 1.0 - 0.10 * k], -1)
    cool = np.stack([0.93 + 0.0 * k, 0.95 + 0.0 * k, 1.0 + 0.0 * k], -1)
    t = smoothstep(0.0, 1.0, np.clip(nx * 0.5 + ny * 0.5, 0, 1))[..., None]
    a = a * (warm * (1 - t) + cool * t) * 1.27
    # sun glow from the upper left
    glow = np.exp(-(((nx - 0.05) / 0.55) ** 2 + ((ny + 0.05) / 0.65) ** 2))
    a = a + glow[..., None] * np.array([26, 18, 4], np.float32)
    # dappled afternoon light (large soft patches)
    dap = fbm(77, [(520, 1.0), (190, 0.5)])
    a = a * (1 + 0.075 * dap)[..., None]
    # slight desaturation
    lum = (a * np.array([0.299, 0.587, 0.114], np.float32)).sum(-1, keepdims=True)
    a = lum + (a - lum) * 0.88
    # vignette
    v = np.clip(np.hypot((nx - 0.5) * 1.15, (ny - 0.5) * 1.25) / 0.78, 0, 1)
    a = a * (1 - 0.27 * v ** 2.2)[..., None]
    # grain
    a = a + np.random.RandomState(5).normal(0, 0.9, a.shape[:2])[..., None]
    if scrim is not None:
        a = a * (1 - scrim[..., None])
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGB").convert("RGBA")


# ----------------------------------------------------------------------------- logo


def fraunces(size, wght=900, soft=60, opsz=144, italic=False):
    f = ImageFont.truetype(FRAUNCES_I if italic else FRAUNCES, int(size))
    f.set_variation_by_axes([opsz, wght, soft, 0])
    return f


def josefin(size, wght=600):
    f = ImageFont.truetype(JOSEFIN, int(size))
    f.set_variation_by_axes([wght])
    return f


def line_layout(text, font, track, ball_for=None):
    """Return per-char (char, x offset, advance). ball_for: char that becomes a golf ball."""
    cap = font.getbbox("H")[3] - font.getbbox("H")[1]
    out, x = [], 0.0
    for ch in text:
        if ch == ball_for:
            adv = cap * 1.06
        else:
            adv = font.getlength(ch)
        out.append((ch, x, adv))
        x += adv + track
    return out, x - track, cap


def draw_logo_line(scene, text, font, left, baseline, track, ball_for=None, flag=False, outline=13, tint=None):
    """Render one logo line at canvas coords (left, baseline). Returns (width, cap height)."""
    chars, width, cap = line_layout(text, font, track, ball_for)
    pad = int(outline * 4 + 80)
    lw, lh = int(width + pad * 2), int(cap * 2.4 + pad * 2)
    ox, oy = pad, int(cap * 1.5 + pad)       # origin of the baseline inside the layer
    m_fill = Image.new("L", (lw, lh), 0)
    m_out = Image.new("L", (lw, lh), 0)
    df, do = ImageDraw.Draw(m_fill), ImageDraw.Draw(m_out)
    ball_layer = Image.new("RGBA", (lw, lh), (0, 0, 0, 0))
    ball_info = None
    for ch, x, adv in chars:
        if ch == ball_for:
            ball_info = (ox + x + adv / 2, oy - cap / 2, adv / 2)
            r = adv / 2
            do.ellipse((ball_info[0] - r - outline, ball_info[1] - r - outline, ball_info[0] + r + outline, ball_info[1] + r + outline), fill=255)
            continue
        df.text((ox + x, oy), ch, font=font, fill=255, anchor="ls")
        do.text((ox + x, oy), ch, font=font, fill=255, anchor="ls", stroke_width=outline)
    # soft ground shadow
    sh = m_out.filter(ImageFilter.GaussianBlur(9))
    sh_rgba = Image.new("RGBA", (lw, lh), (24, 16, 8, 0))
    sh_rgba.putalpha(sh.point(lambda v: int(v * 0.55)))
    # outline
    ol = Image.new("RGBA", (lw, lh), (38, 28, 20, 0))
    ol.putalpha(m_out)
    # gradient fill through the glyph mask
    top = (255, 248, 228) if tint is None else tint[0]
    bot = (236, 204, 148) if tint is None else tint[1]
    grad = Image.new("RGBA", (lw, lh))
    gd = ImageDraw.Draw(grad)
    y0, y1 = oy - cap, oy
    for y in range(lh):
        u = min(1, max(0, (y - y0) / max(1, y1 - y0)))
        c = tuple(int(top[i] + (bot[i] - top[i]) * u) for i in range(3))
        gd.line((0, y, lw, y), fill=c + (255,))
    fill = grad.copy()
    fill.putalpha(m_fill)
    # bevel: bright top edge, darker bottom edge, from offset copies of the mask
    sh_dn = ImageChops.offset(m_fill, 0, int(outline * 0.28))
    hi = ImageChops.subtract(m_fill, sh_dn)
    hi_l = Image.new("RGBA", (lw, lh), (255, 255, 255, 0))
    hi_l.putalpha(hi.point(lambda v: int(v * 0.85)))
    sh_up = ImageChops.offset(m_fill, 0, -int(outline * 0.32))
    lo = ImageChops.subtract(m_fill, sh_up)
    lo_l = Image.new("RGBA", (lw, lh), (150, 100, 50, 0))
    lo_l.putalpha(lo.point(lambda v: int(v * 0.55)))
    layer = Image.new("RGBA", (lw, lh), (0, 0, 0, 0))
    layer.alpha_composite(ImageChops.offset(sh_rgba, int(outline * 0.4), int(outline * 0.9)))
    layer.alpha_composite(ol)
    layer.alpha_composite(fill)
    layer.alpha_composite(lo_l)
    layer.alpha_composite(hi_l)
    if ball_info:
        bx, by, r = ball_info
        bd = ImageDraw.Draw(ball_layer)
        bd.ellipse((bx - r, by - r, bx + r, by + r), fill=(246, 244, 236, 255))
        # shading and dimples
        shade = Image.new("RGBA", (lw, lh), (0, 0, 0, 0))
        sd = ImageDraw.Draw(shade)
        sd.ellipse((bx - r * 0.2, by - r * 0.1, bx + r * 1.05, by + r * 1.1), fill=(150, 156, 160, 110))
        sd = shade.filter(ImageFilter.GaussianBlur(r * 0.2))
        clip = Image.new("L", (lw, lh), 0)
        ImageDraw.Draw(clip).ellipse((bx - r, by - r, bx + r, by + r), fill=255)
        sd.putalpha(ImageChops.multiply(sd.split()[3], clip))
        ball_layer.alpha_composite(sd)
        bd = ImageDraw.Draw(ball_layer)
        q = r * 0.06
        row = 0
        yy_ = -r * 0.85
        while yy_ < r * 0.9:
            xx_ = -r * 0.85 + (q * 1.9 if row % 2 else 0)
            while xx_ < r * 0.9:
                if math.hypot(xx_, yy_) < r * 0.8:
                    dx, dy = bx + xx_, by + yy_
                    bd.ellipse((dx - q, dy - q, dx + q, dy + q), fill=(128, 134, 138, 62))
                xx_ += q * 3.8
            yy_ += q * 3.3
            row += 1
        hl = Image.new("RGBA", (lw, lh), (0, 0, 0, 0))
        ImageDraw.Draw(hl).ellipse((bx - r * 0.58, by - r * 0.66, bx - r * 0.2, by - r * 0.34), fill=(255, 255, 255, 120))
        ball_layer.alpha_composite(hl.filter(ImageFilter.GaussianBlur(r * 0.07)))
        layer.alpha_composite(ball_layer)
        # a pin flag planted on the ball
        if flag:
            fd = ImageDraw.Draw(layer)
            px_, py_ = bx + r * 0.25, by - r * 0.92
            fd.line((px_, py_, px_, py_ - cap * 0.62), fill=OUTLINE + (255,), width=int(cap * 0.075))
            fd.line((px_, py_, px_, py_ - cap * 0.62), fill=(245, 242, 232, 255), width=int(cap * 0.03))
            top_y = py_ - cap * 0.62
            fl = [(px_, top_y), (px_ + cap * 0.42, top_y + cap * 0.14), (px_, top_y + cap * 0.28)]
            fd.polygon([(x - cap * 0.02, y) for x, y in fl], fill=OUTLINE + (255,))
            fd.polygon([(px_ + cap * 0.02, top_y + cap * 0.04), (px_ + cap * 0.33, top_y + cap * 0.14), (px_ + cap * 0.02, top_y + cap * 0.24)], fill=(196, 62, 52, 255))
    scene.alpha_composite(layer, (int(left - ox), int(baseline - oy)))
    return width, cap


def draw_text(scene, text, font, x, y, fill, track=0, anchor="l", shadow=True, alpha=255):
    """Small text with letter spacing. x,y canvas; y is the baseline."""
    total = sum(font.getlength(c) for c in text) + track * (len(text) - 1)
    sx = x - (total if anchor == "r" else total / 2 if anchor == "m" else 0)
    layer = Image.new("RGBA", scene.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    if shadow:
        cx = sx
        for c in text:
            d.text((cx + 2, y + 3), c, font=font, fill=(18, 12, 6, int(alpha * 0.75)), anchor="ls")
            cx += font.getlength(c) + track
        layer = layer.filter(ImageFilter.GaussianBlur(2.5))
        d = ImageDraw.Draw(layer)
    cx = sx
    for c in text:
        d.text((cx, y), c, font=font, fill=fill + (alpha,), anchor="ls")
        cx += font.getlength(c) + track
    scene.alpha_composite(layer)
    return total


# ----------------------------------------------------------------------------- layouts

LAYOUT_A = dict(
    tee=(215, 590),
    path=[(215, 590), (380, 616), (560, 612), (720, 566), (850, 500), (950, 440), (1010, 392)],
    width=[(0.0, 100), (0.25, 138), (0.5, 120), (0.75, 140), (1.0, 150)],
    stripe_angle=-8,
    green=(1010, 392), green_r=(96, 64), flag_base=(1010, 390),
    bunkers=[(925, 474, 56, 30, 0)],
    ponds=[(610, 440, 104, 50)],
    soil=[(40, 720, 320), (1240, 700, 340), (700, 790, 260), (1270, 20, 240), (20, 20, 200)],
    stones=[(60, 676, 14), (1200, 660, 12), (1236, 110, 10)],
    arc_h=200, ball_t=0.80,
    trees=[(30, 420, 200, 1, 0), (40, 650, 170, 2, 1), (1215, 110, 210, 5, 1), (1215, 590, 200, 7, 0),
           (1100, 668, 150, 8, 1), (760, 150, 120, 3, 2)],
    hedges=[(300, 506), (385, 506), (470, 506)],
    rack=(125, 505), cart=(950, 612), windsock=(1115, 470), scoreboard=(985, 205), trophy=(1120, 250),
    pawns=[("golfer", 172, 616), ("buddy", 120, 580)],
    title="A",
)

LAYOUT_B = dict(
    tee=(225, 612),
    path=[(225, 612), (390, 630), (570, 626), (730, 585), (860, 520), (960, 465), (1030, 425)],
    width=[(0.0, 100), (0.25, 138), (0.5, 120), (0.75, 140), (1.0, 150)],
    stripe_angle=-10,
    green=(1030, 425), green_r=(96, 64), flag_base=(1030, 423),
    bunkers=[(945, 506, 56, 30, 0)],
    ponds=[(625, 470, 104, 50)],
    soil=[(30, 730, 330), (1250, 710, 340), (700, 800, 260), (1270, 360, 150), (20, 330, 160)],
    stones=[(1200, 676, 12)],
    arc_h=165, ball_t=0.80,
    trees=[(60, 420, 200, 11, 1), (1235, 440, 190, 14, 0), (1215, 625, 190, 16, 1), (60, 270, 160, 18, 2),
           (1240, 250, 150, 15, 2)],
    hedges=[(310, 545), (395, 545), (480, 545)],
    rack=(125, 520), cart=(960, 640), windsock=(1135, 490), scoreboard=None, trophy=(1120, 330),
    pawns=[("golfer", 182, 638), ("buddy", 130, 602)],
    title="B",
)


def render(layout, scrim_fn=None):
    ground = build_ground(layout)
    scene = ground.copy()
    items = []
    # trees and hedges: y_base used to sort
    for (x, y, dia, seed, pal) in layout["trees"]:
        tree = make_tree(seed, dia * SS, pal)
        items.append((y + dia * 0.3, lambda s, t=tree, x=x, y=y, dia=dia: put(s, t, x, y, sh=(dia * 0.20, dia * 0.26, 11, 0.38), ao=0.0)))
    hedge = load_sprite("Building/ColonyGolf/Hedge.png", 1.0)
    for (x, y) in layout["hedges"]:
        items.append((y + 50, lambda s, x=x, y=y: put(s, hedge, x, y)))
    rack = load_sprite("Building/ColonyGolf/GolfBagRack_south.png", 1.0)
    items.append((layout["rack"][1] + 40, lambda s: put(s, rack, *layout["rack"])))
    cart = load_sprite("Building/ColonyGolf/GolfCart_east.png", 1.0)
    items.append((layout["cart"][1] + 40, lambda s: put(s, cart, *layout["cart"], sh=(12, 18, 9, 0.38))))
    wind = load_sprite("Building/ColonyGolf/Windsock_1.png", 1.0)
    wb = wind.getbbox()
    wind = wind.crop(wb)
    wind = wind.resize((int(wind.width * 1.5), int(wind.height * 1.5)), Image.LANCZOS)
    items.append((layout["windsock"][1] + 30, lambda s: put(s, wind, *layout["windsock"])))
    sb = load_sprite("Building/ColonyGolf/Scoreboard_south.png", 1.0)
    if layout.get("scoreboard"):
        items.append((layout["scoreboard"][1] + 40, lambda s: put(s, sb, *layout["scoreboard"])))
    tro = load_sprite("Building/ColonyGolf/GolfTrophy.png", 1.0)
    items.append((layout["trophy"][1] + 40, lambda s: put(s, tro, *layout["trophy"])))
    # tee and hole
    tee = load_sprite("Building/ColonyGolf/GolfTee.png", 1.0)
    hole = load_sprite("Building/ColonyGolf/GolfHole.png", 1.0)
    tx, ty = layout["tee"]
    items.append((ty - 5, lambda s: put(s, tee, tx, ty, sh=None, ao=0.0)))
    gx, gy = layout["flag_base"]
    items.append((gy, lambda s: put(s, hole, gx, gy, anchor=(0.5, 76 / 128), sh=(10, 13, 5, 0.32), ao=0.0)))
    # pawns
    for kind, x, y in layout["pawns"]:
        if kind == "golfer":
            p = make_pawn((70, 98, 150), (92, 58, 34), swing=True)
        else:
            p = make_pawn((150, 66, 56), (40, 32, 26))
        items.append((y + 20, lambda s, p=p, x=x, y=y: put(s, p, x, y, sh=(8, 11, 4, 0.40), ao=0.0)))
    for _, fn in sorted(items, key=lambda it: it[0]):
        fn(scene)
    ball_arc(scene, layout)
    scrim = scrim_fn() if scrim_fn else None
    return grade(scene, layout, scrim)


# ----------------------------------------------------------------------------- compose + main

TAGLINE = "BUILD THE COURSE  \u00b7  CHASE THE ACE"
CREDIT = "KRAB SHACK GAMES"


def scrim_A():
    yy, xx = np.mgrid[0:CH, 0:CW].astype(np.float32)
    return 0.50 * np.exp(-(((xx / SS - 60) / 640) ** 2 + ((yy / SS - 170) / 260) ** 2))


def scrim_B():
    yy, xx = np.mgrid[0:CH, 0:CW].astype(np.float32)
    y = yy / SS
    band = np.clip(1 - y / 300, 0, 1) ** 1.4
    side = np.exp(-(((xx / SS - 640) / 560) ** 2))
    return 0.55 * band * (0.55 + 0.45 * side)


def compose(variant):
    layout = LAYOUT_A if variant == "A" else LAYOUT_B
    scene = render(layout, scrim_A if variant == "A" else scrim_B)
    if variant == "A":
        f1, f2 = fraunces(118 * SS, 900, 40), fraunces(176 * SS, 900, 40)
        w1, c1 = draw_logo_line(scene, "COLONY", f1, 56 * SS, 138 * SS, 7 * SS, outline=int(9 * SS))
        draw_logo_line(scene, "GOLF", f2, 56 * SS, 278 * SS, 8 * SS, ball_for="O", flag=False, outline=int(10 * SS),
                       tint=((255, 232, 190), (232, 176, 110)))
        ft = josefin(25 * SS, 700)
        draw_text(scene, TAGLINE, ft, 62 * SS, 330 * SS, (250, 240, 214), track=3.2 * SS)
        draw_text(scene, CREDIT, josefin(15 * SS, 700), 1252 * SS, 702 * SS, (244, 236, 214), track=3.6 * SS, anchor="r", alpha=225)
    else:
        f1 = fraunces(132 * SS, 900, 40)
        text = "COLONY GOLF"
        # center: measure first
        chars, width, cap = line_layout(text, f1, 6 * SS, ball_for="O")
        # the first O in COLONY should stay a letter; only the O of GOLF is a ball
        draw_logo_line_split(scene, f1, 640 * SS, 178 * SS)
        ft = josefin(26 * SS, 700)
        draw_text(scene, TAGLINE, ft, 640 * SS, 232 * SS, (250, 240, 214), track=3.4 * SS, anchor="m")
        draw_text(scene, CREDIT, josefin(15 * SS, 700), 1252 * SS, 702 * SS, (244, 236, 214), track=3.6 * SS, anchor="r", alpha=225)
    return scene


def draw_logo_line_split(scene, font, cx, baseline):
    """Single centered line 'COLONY GOLF' with the ball replacing the O in GOLF only."""
    track = 6 * SS
    outline = int(9 * SS)
    a, wa, cap = line_layout("COLONY", font, track)
    gap = font.getlength(" ") * 1.7
    b, wb, _ = line_layout("GOLF", font, track, ball_for="O")
    total = wa + gap + wb
    left = cx - total / 2
    draw_logo_line(scene, "COLONY", font, left, baseline, track, outline=outline)
    draw_logo_line(scene, "GOLF", font, left + wa + gap, baseline, track, ball_for="O", flag=True, outline=outline,
                   tint=((255, 232, 190), (232, 176, 110)))


def finish(img):
    return img.convert("RGB").resize((W, H), Image.LANCZOS)


def shrink(im, limit=950_000):
    """Steam's Workshop preview limit is 1 MB: keep full color if it fits, else a dithered 256-color palette."""
    import io
    b = io.BytesIO()
    im.save(b, "PNG", optimize=True)
    if b.tell() <= limit:
        return im
    return im.quantize(256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.FLOYDSTEINBERG).convert("RGB") if False else \
        im.quantize(256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.FLOYDSTEINBERG)


def main(choice=None):
    os.makedirs(OUTDIR, exist_ok=True)
    outs = {}
    for v in ("A", "B"):
        im = finish(compose(v))
        p = os.path.join(OUTDIR, "v101_preview_%s.png" % v)
        im = shrink(im)
        im.save(p, optimize=True)
        outs[v] = p
        im.resize((200, 112), Image.LANCZOS).save("/tmp/thumb_%s.png" % v)
        print("wrote", p)
    if choice:
        Image.open(outs[choice]).save(os.path.join(ROOT, "ColonyGolf", "About", "Preview.png"), optimize=True)
        print("Preview.png <-", choice)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else None)
