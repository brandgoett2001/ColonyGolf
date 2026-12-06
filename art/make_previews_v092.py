"""v0.9.2 review image (not shipped in the zip): golf bag rack in all 4 rotations.

This is a render of the building textures on a clubhouse floor, not an in-game
screenshot. West is the east texture flipped, the same way RimWorld does it
when no _west art is present.

Run: python3 art/make_previews_v092.py
"""
import os
import random
from PIL import Image, ImageDraw, ImageOps

from make_previews_v06 import font, label, tex, OUT, CELL

HERE = os.path.dirname(os.path.abspath(__file__))
BASE = "Things/Building/ColonyGolf/"


def wood_floor(w, h, cell=CELL):
    rnd = random.Random(92)
    img = Image.new("RGBA", (w, h), (150, 108, 70, 255))
    d = ImageDraw.Draw(img)
    for y in range(0, h, cell):
        for x in range(0, w, cell):
            shade = rnd.choice([(150, 108, 70), (158, 114, 74), (142, 102, 66), (146, 106, 68)])
            d.rectangle((x, y, x + cell - 1, y + cell - 1), fill=shade + (255,))
            # faint plank lines
            for i in range(1, 4):
                yy = y + i * cell // 4
                d.line((x + 2, yy, x + cell - 3, yy), fill=(120, 82, 50, 40))
    for x in range(0, w, cell):
        d.line((x, 0, x, h), fill=(90, 60, 36, 70))
    for y in range(0, h, cell):
        d.line((0, y, w, y), fill=(90, 60, 36, 70))
    return img


def rack(name, flip=False):
    im = tex(BASE + name).convert("RGBA")
    if flip:
        im = ImageOps.mirror(im)
    return im


def main():
    # Four cells in a row, plus title and caption.
    pad = 48
    size = CELL * 2  # 2x display of the 1-cell texture
    gap = 28
    W = pad * 2 + size * 4 + gap * 3
    H = 460
    img = Image.new("RGBA", (W, H), (28, 30, 32, 255))
    d = ImageDraw.Draw(img)
    d.text((pad, 20), "Golf bag rack  —  all 4 rotations  (v0.9.2)", font=font(26, True), fill=(240, 240, 236))
    d.text((pad, 56), "Render of the building textures, not an in-game screenshot.",
           font=font(15), fill=(190, 190, 186))

    floor_h = size + 36
    spots = [
        ("North  (back)", "GolfBagRack_north.png", False),
        ("East  (side, front faces right)", "GolfBagRack_east.png", False),
        ("South  (front, default)", "GolfBagRack_south.png", False),
        ("West  (east texture flipped)", "GolfBagRack_east.png", True),
    ]
    for i, (name, f, flip) in enumerate(spots):
        x0 = pad + i * (size + gap)
        y0 = 100
        tile = wood_floor(size, floor_h, cell=size // 2)
        img.alpha_composite(tile, (x0, y0))
        t = rack(f, flip=flip).resize((size, size), Image.Resampling.LANCZOS)
        # Sit the rack on the floor tile, leaving a little board at the bottom.
        img.alpha_composite(t, (x0, y0 + 8))
        label(d, x0 + size / 2, y0 + floor_h + 12, name, 15)

    cap = ("Each facing is drawn right-side up from the top-down camera: feet at the bottom, clubs at the top. "
           "West has no unique texture; RimWorld mirrors the east art, so the bag leans toward the front on both sides.")
    # wrap caption
    f = font(14)
    words = cap.split()
    lines, cur = [], ""
    max_w = W - pad * 2
    for w in words:
        trial = (cur + " " + w).strip()
        if d.textlength(trial, font=f) <= max_w:
            cur = trial
        else:
            lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    y = 100 + floor_h + 48
    for line in lines:
        d.text((pad, y), line, font=f, fill=(180, 180, 176))
        y += 20

    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "v092_rack_rotations.png")
    img.convert("RGB").save(path)
    print("wrote", path, img.size)


if __name__ == "__main__":
    main()
