"""Preview images of the v0.4 terrain for review (not shipped in the mod).

Writes to previews/:
- v04_terrains.png: every golf surface side by side, 8 x 8 cells each at 48 px per cell.
- v04_fairway_directions.png: the four fairway stripe variants.
- v04_course_mock.png: a mock 2-hole layout drawn the way the game tiles terrain
  (one texture per 16 x 16 cells, in world space), with fairway cells striped by
  the same nearest-hole rule the mod uses.
Run: python3 art/make_previews.py  (from the repository root)
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..")
T = os.path.join(ROOT, "ColonyGolf", "Textures")
OUT = os.path.join(ROOT, "previews")
FONT = "/usr/share/fonts/truetype/sand-box/google/Lilita One/LilitaOne-Regular.ttf"
os.makedirs(OUT, exist_ok=True)
font = ImageFont.truetype(FONT, 26)
small = ImageFont.truetype(FONT, 20)


def tex(name):
    return Image.open(os.path.join(T, "Terrain", "ColonyGolf", name + ".png")).convert("RGB")


def tiled(name):
    im = tex(name)
    t = Image.new("RGB", (2048, 2048))
    for a in range(2):
        for b in range(2):
            t.paste(im, (a * 1024, b * 1024))
    return t


def strip(items, cells, path, title=None):
    W = 384
    top = 48 + (40 if title else 0)
    sheet = Image.new("RGB", (len(items) * (W + 12) + 12, W + top + 12), (40, 36, 32))
    d = ImageDraw.Draw(sheet)
    if title:
        d.text((12, 8), title, font=font, fill=(250, 236, 200))
    half = cells * 64 // 2
    for i, (n, label) in enumerate(items):
        c = tiled(n).crop((1024 - half, 1024 - half, 1024 + half, 1024 + half)).resize((W, W), Image.LANCZOS)
        sheet.paste(c, (12 + i * (W + 12), top))
        d.text((12 + i * (W + 12), top - 36), label, font=font, fill=(240, 236, 220))
    sheet.save(path)
    print("wrote", os.path.relpath(path, ROOT))


def variant_for(dx, dz):
    if dx == 0 and dz == 0:
        return "Fairway"
    ax, az = abs(dx), abs(dz)
    if ax > az * 2.414:
        return "Fairway_H"
    if az > ax * 2.414:
        return "Fairway"
    return "Fairway_D1" if (dx > 0) == (dz > 0) else "Fairway_D2"


def course_mock():
    """30 x 20 cells. Hole A runs east-west, hole B runs diagonally SW to NE."""
    CW, CH, PPC = 30, 20, 40
    holes = [((3, 14), (20, 14)), ((10, 2), (25, 11))]  # (tee, cup) in cell coords, z up
    texs = {n: tex(n) for n in ("Rough", "Fairway", "Fairway_H", "Fairway_D1", "Fairway_D2",
                                "TeeBox", "PuttingGreen", "Bunker", "WaterHazard")}

    def seg_dist(p, a, b):
        ax, az = a; bx, bz = b; px, pz = p
        vx, vz = bx - ax, bz - az
        L = vx * vx + vz * vz
        t = max(0, min(1, ((px - ax) * vx + (pz - az) * vz) / L))
        return math.hypot(ax + vx * t - px, az + vz * t - pz)

    grid = {}
    for x in range(CW):
        for z in range(CH):
            grid[(x, z)] = "Rough"
            for (tee, cup) in holes:
                if seg_dist((x, z), tee, cup) <= 1.6:
                    grid[(x, z)] = "FAIR"
    for (tee, cup) in holes:
        for x in range(tee[0] - 1, tee[0] + 2):
            for z in range(tee[1] - 1, tee[1] + 2):
                grid[(x, z)] = "TeeBox"
        for x in range(cup[0] - 2, cup[0] + 3):
            for z in range(cup[1] - 2, cup[1] + 3):
                if math.hypot(x - cup[0], z - cup[1]) <= 2.4:
                    grid[(x, z)] = "PuttingGreen"
    for c in ((22, 11), (23, 11), (22, 10)):
        grid[c] = "Bunker"
    for x in range(14, 17):
        for z in range(4, 8):
            grid[(x, z)] = "WaterHazard"
    # Stripe fairway cells by the nearest hole, like GolfFairwayStriper.
    for c, v in list(grid.items()):
        if v != "FAIR":
            continue
        best, d = None, 1e9
        for (tee, cup) in holes:
            dd = seg_dist(c, tee, cup)
            if dd < d:
                d, best = dd, (cup[0] - tee[0], cup[1] - tee[1])
        grid[c] = variant_for(*best) if d <= 40 else "Fairway"

    img = Image.new("RGB", (CW * PPC, CH * PPC))
    for (x, z), name in grid.items():
        # World-space mapping: a texture spans 16 x 16 cells; image rows run north (top) to south.
        t = texs[name]
        sx, sy = (x % 16) * 64, (15 - (z % 16)) * 64
        cell = t.crop((sx, sy, sx + 64, sy + 64)).resize((PPC, PPC), Image.LANCZOS)
        img.paste(cell, (x * PPC, (CH - 1 - z) * PPC))
    img = img.convert("RGBA")
    tee_img = Image.open(os.path.join(T, "Things/Building/ColonyGolf/GolfTee.png")).convert("RGBA").resize((PPC, PPC))
    hole_img = Image.open(os.path.join(T, "Things/Building/ColonyGolf/GolfHole.png")).convert("RGBA").resize((PPC, PPC))
    for (tee, cup) in holes:
        ang = math.degrees(math.atan2(cup[1] - tee[1], cup[0] - tee[0]))
        # Markers face the hole: the tee's "north" side points at the cup (rotated in 90 degree steps).
        rot = round((ang - 90) / 90) * 90
        img.alpha_composite(tee_img.rotate(rot), (tee[0] * PPC, (CH - 1 - tee[1]) * PPC))
        img.alpha_composite(hole_img, (cup[0] * PPC, (CH - 1 - cup[1]) * PPC))
    d = ImageDraw.Draw(img)
    d.text((10, 8), "Mock course: east-west hole (top), diagonal hole (bottom). Fairway stripes follow each hole.",
           font=small, fill=(255, 250, 230), stroke_width=3, stroke_fill=(30, 26, 22))
    path = os.path.join(OUT, "v04_course_mock.png")
    img.convert("RGB").save(path)
    print("wrote", os.path.relpath(path, ROOT))


if __name__ == "__main__":
    strip([("TeeBox", "Tee box"), ("Fairway", "Fairway"), ("Rough", "Rough"), ("PuttingGreen", "Putting green"),
           ("Bunker", "Bunker sand"), ("WaterHazard", "Water hazard")], 8,
          os.path.join(OUT, "v04_terrains.png"), "Colony Golf v0.4 terrain (8 x 8 cells each)")
    strip([("Fairway", "North-south hole"), ("Fairway_H", "East-west hole"),
           ("Fairway_D1", "Diagonal hole (SW to NE)"), ("Fairway_D2", "Diagonal hole (NW to SE)")], 12,
          os.path.join(OUT, "v04_fairway_directions.png"), "Fairway stripe variants (picked automatically per hole)")
    course_mock()
