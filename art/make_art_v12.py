"""v1.2 art pass: golf hedge (plant + old building) and the two order markers, redrawn in a
RimWorld-like painted style: muted olive palette, soft dabbed leaf texture, a thin wobbly dark
outline, a three-quarter view (lighter clipped top, darker front) and a soft ground shadow.

Original, code-made art: every pixel is generated here (numpy + Pillow, fixed seeds). No game
art is read or copied. Run from the repo root: python3 art/make_art_v12.py
Writes:
  ColonyGolf/Textures/Things/Plant/ColonyGolf_Hedge.png           64x64  (the planted golf hedge)
  ColonyGolf/Textures/Things/Building/ColonyGolf/Hedge.png         64x64  (old v0.7 hedge building)
  ColonyGolf/Textures/Things/Mote/ColonyGolf_PlantHedge.png        64x64  (hedge order marker)
  ColonyGolf/Textures/Things/Mote/ColonyGolf_PlantFoliage.png      64x64  (tree order marker)
"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SS = 4                      # supersample factor
OUT = 64
W = OUT * SS
T = "ColonyGolf/Textures/Things"

# Muted, slightly desaturated olive greens (hand-picked; not sampled from any game file).
LIGHT = [(104, 114, 58), (94, 106, 52), (112, 120, 60)]
MID = [(76, 88, 44), (68, 80, 40), (82, 92, 46)]
DARK = [(50, 60, 34), (44, 54, 30), (56, 64, 36)]
OUTLINE = (44, 42, 24)
BARK = [(104, 76, 44), (88, 62, 36), (72, 50, 30)]


def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def noise1d(rng, n, octaves=((3, 1.0), (7, 0.55), (13, 0.3))):
    out = np.zeros(n)
    for freq, amp in octaves:
        ph = rng.uniform(0, 2 * math.pi, 2)
        t = np.linspace(0, 2 * math.pi, n, endpoint=False)
        out += amp * (np.sin(freq * t + ph[0]) * 0.6 + np.sin((freq * 2 + 1) * t + ph[1]) * 0.4)
    return out / sum(a for _, a in octaves)


def blob_mask(cx, cy, ax, by, n, bumps, rng, size=W):
    """Wobbly superellipse mask (clipped-hedge box with scalloped edge)."""
    pts = []
    N = 360
    nz = noise1d(rng, N)
    nz2 = noise1d(rng, N, ((19, 1.0), (29, 0.6)))
    for i in range(N):
        a = 2 * math.pi * i / N
        c, s = math.cos(a), math.sin(a)
        r = (abs(c) ** n + abs(s) ** n) ** (-1.0 / n)
        wob = 1 + bumps * (0.6 * nz[i] + 0.4 * nz2[i])
        pts.append((cx + ax * r * c * wob, cy + by * r * s * wob))
    m = Image.new("L", (size, size), 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return m


def dab_layer(mask, base_fn, rng, count, size_rng, light_dir=(-0.5, -0.8)):
    """Painterly leaf dabs, coloured by base_fn(x, y) with a random tone shift, clipped to mask."""
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    mb = np.array(mask)
    ys, xs = np.nonzero(mb > 128)
    for _ in range(count):
        i = rng.integers(0, len(xs))
        x, y = xs[i], ys[i]
        r = rng.uniform(*size_rng)
        tone = rng.choice(3, p=[0.28, 0.44, 0.28])
        bc = base_fn(x, y)
        pal = (LIGHT, MID, DARK)[tone]
        col = lerp(bc, pal[rng.integers(0, 3)], 0.55)
        ang = rng.uniform(0, math.pi)
        rx, ry = r * 1.35, r * 0.8
        pts = []
        for k in range(10):
            t = 2 * math.pi * k / 10
            px = rx * math.cos(t) * (1 + rng.uniform(-0.12, 0.12))
            py = ry * math.sin(t) * (1 + rng.uniform(-0.12, 0.12))
            pts.append((x + px * math.cos(ang) - py * math.sin(ang), y + px * math.sin(ang) + py * math.cos(ang)))
        d.polygon(pts, fill=col + (int(rng.uniform(150, 235)),))
    return layer


def outline_of(mask, thick):
    dil = mask.filter(ImageFilter.MaxFilter(thick * 2 + 1)).filter(ImageFilter.GaussianBlur(thick * 0.35))
    ring = np.clip(np.array(dil, dtype=np.float32) - np.array(mask, dtype=np.float32) * 0.9, 0, 255)
    return Image.fromarray(ring.astype(np.uint8), "L")


def shadow(img, cx, cy, rx, ry, alpha=95):
    sh = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(22, 26, 14, alpha))
    sh = sh.filter(ImageFilter.GaussianBlur(SS * 2.2))
    return Image.alpha_composite(sh, img)


def _premul(arr):
    al = arr[..., 3:4] / 255.0
    out = arr.copy()
    out[..., :3] = arr[..., :3] * al
    return out


def _unpremul(arr):
    al = arr[..., 3:4] / 255.0
    out = arr.copy()
    out[..., :3] = np.where(al > 0.002, arr[..., :3] / np.maximum(al, 1e-6), 0)
    return out


def bleed_edges(img, passes=8):
    """Fill the RGB of transparent pixels with the colour of the nearest painted pixels, so that
    filtering and mipmaps never pull a black or white fringe into the edge. Alpha is untouched."""
    arr = np.array(img).astype(np.float32)
    rgb = arr[..., :3].copy()
    known = arr[..., 3] > 8
    for _ in range(passes):
        acc = np.zeros_like(rgb); cnt = np.zeros(known.shape, np.float32)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx == 0 and dy == 0: continue
                sh = np.roll(np.roll(rgb, dy, axis=0), dx, axis=1)
                kn = np.roll(np.roll(known, dy, axis=0), dx, axis=1)
                acc += sh * kn[..., None]; cnt += kn
        fill = (~known) & (cnt > 0)
        rgb[fill] = acc[fill] / cnt[fill][..., None]
        known = known | fill
    arr[..., :3] = rgb
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")


def finish(img, path, alpha_scale=1.0):
    # Blur in premultiplied alpha so transparent (black) pixels cannot darken the edge.
    arr = _premul(np.array(img).astype(np.float32))
    blurred = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(SS * 0.35))
    arr = _unpremul(np.array(blurred).astype(np.float32))
    out = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA").resize((OUT, OUT), Image.LANCZOS)
    if alpha_scale != 1.0:
        o = np.array(out).astype(np.float32)
        o[..., 3] *= alpha_scale
        out = Image.fromarray(np.clip(o, 0, 255).astype(np.uint8), "RGBA")
    out = bleed_edges(out)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return out


def hedge(seed, cx=0.5, cy=0.50, half_w=0.45, half_h=0.32):
    """A clipped boxwood hedge: rounded-box mass, lighter flat top, darker front, soft base shadow."""
    rng = np.random.default_rng(seed)
    cxp, cyp = cx * W, cy * W
    ax, by = half_w * W, half_h * W
    mask = blob_mask(cxp, cyp, ax, by, 2.7, 0.085, rng)
    top_edge = cyp - by
    height = 2 * by

    def base(x, y):
        t = (y - top_edge) / height            # 0 top .. 1 bottom
        if t < 0.34:                           # clipped top face, catches the light
            return lerp(LIGHT[1], MID[0], t / 0.34 * 0.5)
        return lerp(MID[0], DARK[0], min(1.0, (t - 0.34) / 0.66) * 0.95)

    # flat colour underpaint
    arr = np.zeros((W, W, 4), np.uint8)
    for y in range(W):
        arr[y, :, :3] = base(0, y)
    layer = Image.fromarray(arr, "RGBA")
    layer.putalpha(mask)
    mass = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    mass.paste(layer, (0, 0), mask)
    dabs = dab_layer(mask, base, rng, 2600, (SS * 1.6, SS * 3.4))
    clipped = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    clipped.paste(dabs, (0, 0), mask)
    mass = Image.alpha_composite(mass, clipped)
    mass = mass.filter(ImageFilter.GaussianBlur(SS * 0.6))
    # a few crisp highlights on the top edge, and dark gaps near the base
    d = ImageDraw.Draw(mass)
    mb = np.array(mask)
    for _ in range(90):
        x = rng.uniform(cxp - ax * 0.85, cxp + ax * 0.85)
        y = rng.uniform(top_edge + height * 0.04, top_edge + height * 0.30)
        if mb[int(y), int(x)] > 200:
            r = rng.uniform(SS * 1.1, SS * 2.4)
            d.ellipse((x - r * 1.3, y - r * 0.7, x + r * 1.3, y + r * 0.7), fill=LIGHT[rng.integers(0, 3)] + (170,))
    for _ in range(120):
        x = rng.uniform(cxp - ax * 0.9, cxp + ax * 0.9)
        y = rng.uniform(top_edge + height * 0.55, top_edge + height * 0.96)
        if mb[int(y), int(x)] > 200:
            r = rng.uniform(SS * 1.0, SS * 2.2)
            d.ellipse((x - r * 1.2, y - r * 0.7, x + r * 1.2, y + r * 0.7), fill=DARK[rng.integers(0, 3)] + (170,))
    # keep only the mass shape, then the thin dark outline
    final = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    final.paste(mass, (0, 0), mask)
    ring = outline_of(mask, int(SS * 1.1))
    ol = Image.new("RGBA", (W, W), OUTLINE + (0,))
    ol.putalpha(ring.point(lambda v: int(v * 0.72)))
    final = Image.alpha_composite(ol, final)
    return final


def oak_icon(seed):
    """A small oak: leaf-cluster canopy on a short brown trunk (for the order marker)."""
    rng = np.random.default_rng(seed)
    cx = W * 0.5
    canopy = Image.new("L", (W, W), 0)
    cd = ImageDraw.Draw(canopy)
    for (dx, dy, r) in [(0, -0.20, 0.20), (-0.17, -0.10, 0.15), (0.17, -0.10, 0.15), (-0.08, -0.02, 0.15), (0.09, -0.01, 0.15), (0, -0.30, 0.13)]:
        pts = []
        for k in range(24):
            t = 2 * math.pi * k / 24
            rr = r * W * (1 + rng.uniform(-0.12, 0.12))
            pts.append((cx + dx * W + rr * math.cos(t), W * 0.43 + dy * W + rr * math.sin(t)))
        cd.polygon(pts, fill=255)
    trunk = Image.new("L", (W, W), 0)
    td = ImageDraw.Draw(trunk)
    td.polygon([(cx - W * 0.05, W * 0.40), (cx + W * 0.05, W * 0.40), (cx + W * 0.06, W * 0.60), (cx + W * 0.11, W * 0.75), (cx - W * 0.11, W * 0.75), (cx - W * 0.06, W * 0.60)], fill=255)
    tmask = trunk.filter(ImageFilter.GaussianBlur(SS * 0.6)).point(lambda v: 255 if v > 110 else 0)
    cmask = canopy.filter(ImageFilter.GaussianBlur(SS * 0.8)).point(lambda v: 255 if v > 110 else 0)
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    # trunk
    tl = Image.new("RGBA", (W, W), BARK[1] + (255,))
    tdr = ImageDraw.Draw(tl)
    tdr.rectangle((cx + W * 0.01, 0, W, W), fill=BARK[2] + (255,))
    img.paste(tl, (0, 0), tmask)
    # canopy with dabs
    top = W * 0.43 - 0.45 * W * 0.5

    def base(x, y):
        t = np.clip((y - W * 0.1) / (W * 0.45), 0, 1)
        return lerp(LIGHT[1], DARK[0], t * 0.9)
    arr = np.zeros((W, W, 4), np.uint8)
    for y in range(W): arr[y, :, :3] = base(0, y)
    base_l = Image.fromarray(arr, "RGBA")
    cl = Image.new("RGBA", (W, W), (0, 0, 0, 0)); cl.paste(base_l, (0, 0), cmask)
    dab = dab_layer(cmask, base, rng, 700, (SS * 1.4, SS * 2.8))
    cp = Image.new("RGBA", (W, W), (0, 0, 0, 0)); cp.paste(dab, (0, 0), cmask)
    cl = Image.alpha_composite(cl, cp)
    img.paste(cl, (0, 0), cmask)
    both = ImageChops_lighter(cmask, tmask)
    ring = outline_of(both, int(SS * 1.1))
    ol = Image.new("RGBA", (W, W), OUTLINE + (0,)); ol.putalpha(ring.point(lambda v: int(v * 0.9)))
    return Image.alpha_composite(ol, img)


def ImageChops_lighter(a, b):
    from PIL import ImageChops
    return ImageChops.lighter(a, b)


def shrink_into(img, scale, dy=0.0):
    """Scale an icon painting down and centre it on the plate (leaves a margin inside the disc)."""
    s = int(W * scale)
    small = img.resize((s, s), Image.LANCZOS)
    out = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    out.alpha_composite(small, ((W - s) // 2, (W - s) // 2 + int(W * dy)))
    return out


def main():
    plant = hedge(seed=12)
    finish(plant, f"{T}/Plant/ColonyGolf_Hedge.png")
    # Old v0.7 hedge building: the same boxwood look, no planter box, slightly different clip.
    finish(hedge(seed=77), f"{T}/Building/ColonyGolf/Hedge.png")
    # Order markers
    h = hedge(seed=5, half_w=0.46, half_h=0.32)
    finish(shrink_into(h, 0.86, 0.0), f"{T}/Mote/ColonyGolf_PlantHedge.png", alpha_scale=0.85)
    o = oak_icon(3)
    finish(shrink_into(o, 0.86, 0.0), f"{T}/Mote/ColonyGolf_PlantFoliage.png", alpha_scale=0.85)
    print("wrote 4 textures")


if __name__ == "__main__":
    main()
