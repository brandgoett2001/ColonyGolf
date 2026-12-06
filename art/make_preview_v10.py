"""v1.0 Workshop key art: ColonyGolf/About/Preview.png (1280x720, 16:9).

Stylized key art made only from the mod's own textures and a Lilita One title.
It is not a gameplay screenshot. Run: python3 art/make_preview_v10.py
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "ColonyGolf")
TEX = os.path.join(ROOT, "Textures")
FONT = "/usr/share/fonts/truetype/sand-box/google/Lilita One/LilitaOne-Regular.ttf"
OUTLINE = (34, 30, 26, 255)
CREAM = (250, 244, 226, 255)
W, H = 1280, 720
SS = 2


def tex(rel, size=None, flip=False):
    im = Image.open(os.path.join(TEX, "Things", rel)).convert("RGBA")
    if size:
        w = int(size * im.width / 128) if isinstance(size, (int, float)) and im.width != im.height else size
        h = int(size * im.height / im.width) if im.width != im.height else size
        im = im.resize((w if im.width != im.height else size, h), Image.LANCZOS)
    return im


def put(img, im, cx, cy):
    img.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))


def text(d, xy, s, size, fill=CREAM, stroke=0, anchor="ma"):
    f = ImageFont.truetype(FONT, size * SS)
    d.text((xy[0] * SS, xy[1] * SS), s, font=f, fill=fill, anchor=anchor,
           stroke_width=stroke * SS, stroke_fill=OUTLINE)


def main():
    img = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 255))
    d = ImageDraw.Draw(img)
    # Mown stripes.
    for i, x in enumerate(range(0, W, 90)):
        d.rectangle((x * SS, 0, (x + 90) * SS, H * SS), fill=(88, 140, 62, 255) if i % 2 else (98, 152, 70, 255))
    # Vignette-ish darker top for the title.
    shade = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    for y in range(0, 300 * SS):
        a = int(70 * (1 - y / (300 * SS)))
        sd.line((0, y, W * SS, y), fill=(20, 40, 20, a))
    img.alpha_composite(shade)
    d = ImageDraw.Draw(img)

    # Fairway, pond, bunker.
    d.ellipse((60 * SS, 330 * SS, 1220 * SS, 700 * SS), fill=OUTLINE)
    d.ellipse((68 * SS, 338 * SS, 1212 * SS, 692 * SS), fill=(118, 176, 84, 255))
    d.ellipse((540 * SS, 570 * SS, 720 * SS, 660 * SS), fill=OUTLINE)
    d.ellipse((548 * SS, 576 * SS, 712 * SS, 654 * SS), fill=(70, 128, 180, 255))
    d.ellipse((770 * SS, 590 * SS, 920 * SS, 662 * SS), fill=OUTLINE)
    d.ellipse((776 * SS, 596 * SS, 914 * SS, 656 * SS), fill=(226, 204, 146, 255))

    # Ball flight, tee left to hole right.
    tee_c, hole_c = (170, 520), (1070, 470)
    pts = []
    for i in range(51):
        t = i / 50
        pts.append((tee_c[0] + (hole_c[0] - tee_c[0]) * t,
                    tee_c[1] + (hole_c[1] - tee_c[1]) * t - math.sin(t * math.pi) * 130))
    for i in range(0, 50, 2):
        d.line([(p[0] * SS, p[1] * SS) for p in (pts[i], pts[i + 1])], fill=CREAM, width=7 * SS)

    def S(rel, px, flip=False):
        im = Image.open(os.path.join(TEX, "Things", rel)).convert("RGBA")
        scale = px / 128
        im = im.resize((int(im.width * scale * SS), int(im.height * scale * SS)), Image.LANCZOS)
        return im.transpose(Image.FLIP_LEFT_RIGHT) if flip else im

    def P(im, cx, cy):
        img.alpha_composite(im, (int(cx * SS - im.width / 2), int(cy * SS - im.height / 2)))

    P(S("Building/ColonyGolf/GolfTee.png", 150), *tee_c)
    P(S("Building/ColonyGolf/Hedge.png", 120), 330, 440)
    P(S("Building/ColonyGolf/GolfCart_east.png", 118), 400, 600)
    P(S("Building/ColonyGolf/YardageMarker.png", 70), 520, 500)
    P(S("Building/ColonyGolf/BallWasher.png", 110), 700, 430)
    P(S("Building/ColonyGolf/Windsock_1.png", 180), 910, 430)
    P(S("Building/ColonyGolf/GolfBagRack_south.png", 130), 180, 640)
    P(S("Building/ColonyGolf/Scoreboard_south.png", 190), 1085, 608)
    P(S("Building/ColonyGolf/GolfTrophy.png", 110), 1195, 450)
    P(S("Item/ColonyGolf/GolfClubs.png", 90), 270, 650)
    P(S("Building/ColonyGolf/GolfHole.png", 200), hole_c[0], hole_c[1] - 25)
    P(S("Mote/ColonyGolf_Ball.png", 54), *pts[25])

    # Title.
    d = ImageDraw.Draw(img)
    text(d, (W / 2, 28), "COLONY GOLF", 168, stroke=11)
    text(d, (W / 2, 214), "Build a course. Level your golfers. Chase the hole in one.", 44, stroke=7)
    text(d, (W / 2, 276), "Tournaments  \u2022  Weather  \u2022  Visiting golfers  \u2022  RimWorld 1.6 & 1.7", 30, stroke=5,
         fill=(255, 236, 160, 255))
    text(d, (W - 28, H - 26), "Krab Shack Games", 28, stroke=4, anchor="rd")

    out = img.resize((W, H), Image.LANCZOS).convert("RGB")
    path = os.path.join(ROOT, "About", "Preview.png")
    out.save(path, optimize=True)
    print("wrote", os.path.relpath(path, os.path.join(ROOT, "..")), out.size, os.path.getsize(path), "bytes")


if __name__ == "__main__":
    main()
