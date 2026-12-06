"""v0.6.1 preview mock: Tournament History window.
Run: python3 art/make_previews_v061.py
"""
import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
OUT = os.path.join(ROOT, "previews")
G = "/usr/share/fonts/truetype/sand-box/google/"
ARIMO = G + "Arimo/Arimo-VariableFont_wght.ttf"


def font(size, bold=False):
    f = ImageFont.truetype(ARIMO, size)
    try:
        f.set_variation_by_axes([700 if bold else 400])
    except Exception:
        pass
    return f


def rr(d, box, r, fill, outline=None, w=1):
    d.rounded_rectangle(box, radius=r, fill=fill, outline=outline, width=w)


def main():
    W, H = 1100, 720
    img = Image.new("RGB", (W, H), (28, 30, 32))
    d = ImageDraw.Draw(img)
    # Window chrome
    rr(d, (30, 24, W - 30, H - 24), 8, (58, 58, 60), (20, 20, 20), 2)
    # title
    d.text((50, 40), "Tournament History", font=font(28, True), fill=(240, 240, 236))
    d.text((50, 78), "12 tournaments   |   most titles: Simpson (5)   |   best winning score: -6 (#3, Simpson)",
           font=font(15), fill=(190, 190, 186))
    d.line((50, 108, W - 50, 108), fill=(90, 90, 90), width=1)
    # Left list
    lx, ly, lw, lh = 50, 122, 340, 500
    rr(d, (lx, ly, lx + lw, ly + lh), 4, (44, 44, 46), (30, 30, 30), 1)
    rows = [
        (True, "#12  Simpson  -2", "15th of Jugust, 5500  ·  8 golfers  ·  3 holes, par 12"),
        (False, "#11  Shadow  E", "3rd of Jugust, 5500  ·  8 golfers  ·  3 holes, par 12"),
        (False, "#10  Called off", "28th of July, 5500  ·  6 golfers  ·  called off by the colony"),
        (False, "#9  Simpson  -1", "12th of July, 5500  ·  8 golfers  ·  3 holes, par 12"),
        (False, "#8  Alicia  +2", "20th of June, 5500  ·  7 golfers  ·  3 holes, par 12"),
        (False, "#7  Simpson  -4", "2nd of June, 5500  ·  8 golfers  ·  3 holes, par 12"),
        (False, "#6  no finisher", "18th of May, 5500  ·  4 golfers"),
        (False, "#5  Shadow  +1", "1st of May, 5500  ·  8 golfers  ·  3 holes, par 12"),
        (False, "#4  Simpson  E", "14th of April, 5500  ·  8 golfers  ·  3 holes, par 12"),
        (False, "#3  Simpson  -6", "28th of March, 5500  ·  8 golfers  ·  3 holes, par 12"),
    ]
    rh = 46
    for i, (sel, title, sub) in enumerate(rows):
        y = ly + 4 + i * rh
        box = (lx + 4, y, lx + lw - 20, y + rh - 2)
        if sel:
            d.rectangle(box, fill=(80, 92, 64))
        elif i % 2:
            d.rectangle(box, fill=(50, 50, 52))
        col = (230, 230, 224) if not title.startswith("#10") and "no finisher" not in title else (170, 170, 166)
        d.text((lx + 14, y + 4), title, font=font(16, True), fill=col)
        d.text((lx + 14, y + 24), sub, font=font(12), fill=(160, 160, 156))
    # Right detail
    rx, ry, rw = 406, 122, W - 50 - 406
    rr(d, (rx, ry, rx + rw, ry + lh), 4, (44, 44, 46), (30, 30, 30), 1)
    d.text((rx + 16, ry + 10), "Tournament #12", font=font(22, True), fill=(240, 240, 236))
    d.text((rx + 16, ry + 42), "Simpson won at -2 (34 strokes)   |   15th of Jugust, 5500  ·  8 golfers  ·  3 holes, par 12",
           font=font(14), fill=(190, 190, 186))
    headers = [("Pos", 16), ("Golfer", 70), ("Total", 250), ("To par", 320), ("Holes", 400), ("Status", 500)]
    hy = ry + 80
    for label, x in headers:
        d.text((rx + x, hy), label, font=font(13, True), fill=(170, 170, 166))
    d.line((rx + 12, hy + 22, rx + rw - 12, hy + 22), fill=(90, 90, 90), width=1)
    standings = [
        (True, False, "1", "Simpson  (winner)", "34", "-2", "3-4-4", "Finished", (255, 220, 110)),
        (False, False, "2", "Shadow  (rival)", "36", "E", "4-5-3", "Finished", (230, 230, 224)),
        (False, False, "3", "Alicia", "37", "+1", "5-4-4", "Finished", (230, 230, 224)),
        (False, False, "4", "Tobin", "38", "+2", "4-5-5", "Finished", (230, 230, 224)),
        (False, True, "5", "Mira  (deceased)", "40", "+4", "6-5-5", "Finished", (140, 140, 138)),
        (False, False, "6", "Dax", "28", "+4", "5-6", "Did not finish (drafted)", (170, 170, 166)),
        (False, False, "-", "Ren", "-", "-", "-", "Did not start", (170, 170, 166)),
        (False, False, "-", "Bram", "-", "-", "-", "Did not start", (170, 170, 166)),
    ]
    for i, (win, dead, pos, name, total, par, holes, status, col) in enumerate(standings):
        y = hy + 28 + i * 28
        if win:
            d.rectangle((rx + 8, y - 2, rx + rw - 8, y + 26), fill=(90, 78, 40))
        elif i % 2:
            d.rectangle((rx + 8, y - 2, rx + rw - 8, y + 26), fill=(50, 50, 52))
        vals = [pos, name, total, par, holes, status]
        xs = [16, 70, 250, 320, 400, 500]
        for v, x in zip(vals, xs):
            d.text((rx + x, y + 4), v, font=font(14, bold=(win and v == name)), fill=col)
    # Close button
    bx, by, bw, bh = W // 2 - 60, H - 90, 120, 36
    rr(d, (bx, by, bx + bw, by + bh), 4, (70, 70, 72), (20, 20, 20), 1)
    tw = d.textlength("Close", font=font(16, True))
    d.text((bx + (bw - tw) / 2, by + 8), "Close", font=font(16, True), fill=(230, 230, 224))
    d.text((50, H - 48), "Colony Golf v0.6.1  ·  Tournament History (mockup, not an in-game screenshot)",
           font=font(13), fill=(140, 140, 136))
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "v061_tournament_history.png")
    img.save(path)
    print("wrote", path)

if __name__ == "__main__":
    main()
