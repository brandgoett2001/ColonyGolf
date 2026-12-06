"""Colony Golf terrain textures, v0.4.

RimWorld paints one terrain texture over a 16 x 16 cell area, so these are
1024 px (64 px per cell, like vanilla) and tile seamlessly. The look aims for
vanilla's painterly, slightly desaturated ground: soft layered noise plus
small brush dabs, never flat gradients.

Each surface has its own identity:
- Tee box: short, manicured turf cut into neat squares (one per cell).
- Fairway: mid green with wide mowing stripes. Four variants (vertical,
  horizontal and two diagonals); the mod picks one per cell to follow the
  nearest tee-to-hole line.
- Rough: dark, shaggy, tufted green-brown.
- Putting green: bright, very smooth, fine-grained.
- Bunker: warm raked sand.
- Water hazard: muted blue-green pond water with soft ripples.

Run: python3 art/make_terrain.py  (from the repository root)
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ColonyGolf")
OUT = os.path.join(ROOT, "Textures", "Terrain", "ColonyGolf")
N = 1024
CELL = N // 16


def fractal(seed, octaves=((8, 1.0), (24, 0.55), (70, 0.3), (200, 0.15))):
    """Seamless fractal noise (sum of band-limited FFT noises), mean 0, std 1."""
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(N) * N  # cycles per texture
    fx, fy = np.meshgrid(f, f)
    k = np.sqrt(fx ** 2 + fy ** 2)
    total = np.zeros((N, N))
    for freq, amp in octaves:
        band = np.exp(-((k - freq) / (freq * 0.5)) ** 2)
        band[0, 0] = 0
        spec = band * np.exp(2j * np.pi * rng.random((N, N)))
        n = np.real(np.fft.ifft2(spec))
        total += amp * n / (n.std() + 1e-9)
    return total / total.std()


def grain(seed, sigma=0.8):
    rng = np.random.default_rng(seed)
    g = rng.standard_normal((N, N))
    img = Image.fromarray(((g * 40) + 128).clip(0, 255).astype(np.uint8), "L")
    g = np.asarray(img.filter(ImageFilter.GaussianBlur(sigma)), dtype=float)
    return (g - g.mean()) / (g.std() + 1e-9)


def to_img(rgb):
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")


def shade(base, *layers):
    """base color plus sum of (noise, per-channel amplitude) layers."""
    out = np.zeros((N, N, 3)) + np.array(base, dtype=float)
    for noise, amp in layers:
        out += noise[..., None] * np.array(amp, dtype=float)
    return out


def dabs(img, seed, count, colors, size, alpha, elong=1.0, angle=None, blur=0.6):
    """Scatter small painterly brush dabs, wrapping around the edges so the
    texture still tiles."""
    rng = np.random.default_rng(seed)
    layer = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for _ in range(count):
        x, y = rng.random() * N, rng.random() * N
        r = size * (0.6 + rng.random() * 0.8)
        a = angle if angle is not None else rng.random() * math.pi
        a += rng.normal(0, 0.25)
        dx, dy = math.cos(a) * r * elong, math.sin(a) * r * elong
        col = colors[rng.integers(len(colors))]
        col = tuple(int(c) for c in col) + (int(alpha * (0.6 + 0.4 * rng.random())),)
        w = max(1, int(r * 0.9))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                px, py = x + ox, y + oy
                if -40 < px < N + 40 and -40 < py < N + 40:
                    d.line((px - dx, py - dy, px + dx, py + dy), fill=col, width=w)
    if blur:
        # Blur with wrap: tile 3x3, blur, crop the middle.
        big = Image.new("RGBA", (N * 3, N * 3))
        for i in range(3):
            for j in range(3):
                big.paste(layer, (i * N, j * N))
        layer = big.filter(ImageFilter.GaussianBlur(blur)).crop((N, N, 2 * N, 2 * N))
    base = img.convert("RGBA")
    base.alpha_composite(layer)
    return base.convert("RGB")


def desat(img, amount=0.12):
    a = np.asarray(img, dtype=float)
    lum = a.mean(axis=2, keepdims=True)
    return to_img(a * (1 - amount) + lum * amount)


yy, xx = np.mgrid[0:N, 0:N]


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".png")
    img.save(path, optimize=True)
    print("wrote", os.path.relpath(path, ROOT))
    return img


def tee_box():
    big, fine = fractal(11, ((6, 1.0), (20, 0.5))), grain(12, 0.7)
    rgb = shade((108, 138, 72), (big, (5, 6, 4)), (fine, (6, 8, 5)))
    # Neat turf squares: each cell is a cut square, alternating mow direction.
    cx, cy = xx // CELL, yy // CELL
    checker = ((cx + cy) % 2) * 2 - 1
    rgb += checker[..., None] * np.array([4.5, 6.0, 3.5])
    # Fine mowing streaks inside each square (along x or y depending on the square).
    streak_a = np.sin(2 * math.pi * yy * 320 / N + fine * 0.6)  # whole cycles per texture: seamless
    streak_b = np.sin(2 * math.pi * xx * 320 / N + fine * 0.6)
    streak = np.where(checker > 0, streak_a, streak_b)
    rgb += streak[..., None] * np.array([2.0, 2.6, 1.6])
    # A thin, slightly darker seam where squares meet (subtle border look).
    ex = np.minimum(xx % CELL, CELL - 1 - xx % CELL)
    ey = np.minimum(yy % CELL, CELL - 1 - yy % CELL)
    edge = np.minimum(ex, ey)
    seam = np.clip(1.6 - edge, 0, 1)
    rgb -= seam[..., None] * np.array([16, 18, 12])
    img = dabs(to_img(rgb), 13, 900, [(122, 152, 84), (96, 124, 64)], 2.2, 60, elong=1.2)
    return save(desat(img, 0.1), "TeeBox")


def fairway(direction, name):
    """direction: 'v' stripes run north-south, 'h' east-west, 'd1' and 'd2' diagonals."""
    big, mid, fine = fractal(21), fractal(22, ((40, 1.0), (110, 0.6))), grain(23, 0.9)
    rgb = shade((98, 126, 64), (big, (3, 4, 2.5)), (mid, (2, 3, 2)), (fine, (4.5, 5.5, 3.5)))
    # Phases use whole cycles per texture so every variant tiles seamlessly.
    # Straight stripes: 4 light/dark pairs per texture (each band 2 cells wide).
    # Diagonals: 4 pairs along x+y (or x-y), so bands are about 1.4 cells wide.
    if direction == "v":
        u = xx
    elif direction == "h":
        u = yy
    elif direction == "d1":
        u = xx + yy
    else:
        u = xx - yy
    s = np.sin(2 * math.pi * u * 4 / N + mid * 0.12)
    stripe = np.tanh(s * 3.0)  # soft-edged bands, not hard digital lines
    rgb += stripe[..., None] * np.array([10, 13, 7])
    # Grain streaks running along the stripe.
    streak = np.sin(2 * math.pi * u * 190 / N + fine * 0.9) * 0.5 + fine * 0.5
    rgb += streak[..., None] * np.array([2.2, 2.8, 1.8])
    ang = {"v": math.pi / 2, "h": 0.0, "d1": -math.pi / 4, "d2": math.pi / 4}[direction]
    img = dabs(to_img(rgb), 24, 1400, [(110, 140, 74), (86, 112, 58), (102, 128, 66)], 2.0, 55,
               elong=2.2, angle=ang)
    return save(desat(img, 0.1), name)


def rough():
    big = fractal(31, ((5, 1.0), (14, 0.8), (40, 0.5)))
    fine = grain(32, 1.0)
    rgb = shade((70, 82, 46), (big, (7, 8, 5)), (fine, (6, 7, 5)))
    # Brownish thatch patches.
    thatch = np.clip(fractal(33, ((10, 1.0), (30, 0.5))) - 0.6, 0, 2)
    rgb += thatch[..., None] * np.array([10, 4, 1])
    img = to_img(rgb)
    # Tufts: clusters of short blades in dark and light greens and dry browns.
    img = dabs(img, 34, 5000, [(52, 64, 34), (58, 72, 38), (46, 56, 30)], 3.2, 150, elong=1.6, blur=0.7)
    img = dabs(img, 35, 4200, [(96, 110, 60), (104, 112, 64), (112, 108, 66)], 2.6, 120, elong=1.6, blur=0.6)
    img = dabs(img, 36, 900, [(122, 112, 70), (90, 80, 50)], 2.2, 90, elong=1.8, blur=0.5)
    return save(desat(img, 0.12), "Rough")


def putting_green():
    big = fractal(41, ((4, 1.0), (12, 0.4)))
    fine = grain(42, 0.6)
    rgb = shade((124, 160, 84), (big, (3, 4, 2.5)), (fine, (3.5, 4.5, 3)))
    # Very faint, narrow cross-cut pattern (fine, not stripy).
    cut = np.sin(2 * math.pi * xx / (CELL / 2)) * np.sin(2 * math.pi * yy / (CELL / 2))
    rgb += cut[..., None] * np.array([1.6, 2.2, 1.2])
    img = dabs(to_img(rgb), 43, 1200, [(132, 168, 90), (116, 150, 78)], 1.4, 50, elong=1.0, blur=0.5)
    return save(desat(img, 0.08), "PuttingGreen")


def bunker():
    big = fractal(51, ((5, 1.0), (16, 0.5)))
    fine = grain(52, 0.6)
    rgb = shade((198, 178, 134), (big, (6, 6, 5)), (fine, (7, 7, 6)))
    # Gentle rake lines that wander a little.
    wob = fractal(53, ((3, 1.0),)) * 18
    rake = np.sin(2 * math.pi * (yy + wob) * 72 / N)
    rgb += np.tanh(rake * 2)[..., None] * np.array([4.5, 4.2, 3.5])
    img = dabs(to_img(rgb), 54, 2500, [(170, 150, 112), (214, 196, 154), (186, 160, 118)], 1.3, 110, blur=0.4)
    return save(desat(img, 0.1), "Bunker")


def water():
    big = fractal(61, ((4, 1.0), (10, 0.6)))
    rip = fractal(62, ((30, 1.0), (60, 0.5)))
    rgb = shade((62, 96, 108), (big, (5, 7, 8)), (rip, (3, 4.5, 5)))
    # Soft light ripples: thin bright crests of a smooth noise field.
    crest = np.exp(-((fractal(63, ((18, 1.0), (36, 0.4))) % 1.0) - 0.5) ** 2 / 0.004)
    rgb += crest[..., None] * np.array([10, 13, 13]) * 0.5
    img = to_img(rgb).filter(ImageFilter.GaussianBlur(0.6))
    img = dabs(img, 64, 700, [(88, 124, 134), (52, 82, 94)], 3.0, 50, elong=2.5, angle=0.15, blur=1.2)
    return save(desat(img, 0.1), "WaterHazard")


FAIRWAYS = (("v", "Fairway"), ("h", "Fairway_H"), ("d1", "Fairway_D1"), ("d2", "Fairway_D2"))


def make_all():
    tee_box()
    for d, name in FAIRWAYS:
        fairway(d, name)
    rough()
    putting_green()
    bunker()
    water()


if __name__ == "__main__":
    make_all()
