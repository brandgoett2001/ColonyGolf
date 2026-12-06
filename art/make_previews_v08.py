"""v0.8 review images (Pillow mockups, not in-game screenshots), saved to previews/:
v08_wind.png (windsock stages, the wind arrow, a drifting shot with and without aiming off),
v08_conditions.png (tee inspect text with wind, rain, fog and cold hints, and the tuning table),
v08_majors.png (the four major trophies, a History window with MAJOR tags, the major letter),
v08_storm.png (postponed and resumed messages, the scoreboard pause line).
Run: python3 art/make_previews_v08.py
"""
import math
import os
from PIL import Image, ImageDraw

from make_previews_v06 import font, OUT, TEX, grass, tex, put, label
from make_previews_v061 import rr

BG = (28, 30, 32)
TXT = (232, 232, 226)
DIM = (176, 176, 170)


def rotated(t, heading, size):
    """A texture whose art points east, turned to compass heading (0 north, 90 east)."""
    t = t.resize((size, size), Image.LANCZOS)
    return t.rotate(90 - heading, resample=Image.BICUBIC, expand=False)


def arrow_img(heading, length):
    a = tex("Things/Mote/ColonyGolf_WindArrow.png")
    w, h = int(length * 0.55), int(length)
    a = a.resize((w, h), Image.LANCZOS)
    return a.rotate(-heading, resample=Image.BICUBIC, expand=True)


def paste_center(img, t, cx, cy):
    img.alpha_composite(t, (int(cx - t.width / 2), int(cy - t.height / 2)))


def wind_sheet():
    W, H = 1340, 700
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Wind (v0.8)", font=font(30, True), fill=TXT)
    d.text((40, 62), "A windsock reads the course wind at a glance. A wind arrow rides with every ball in the air.",
           font=font(16), fill=DIM)

    # Windsock row.
    g = grass(1260, 190)
    img.alpha_composite(g, (40, 100))
    d = ImageDraw.Draw(img)
    stages = [("Calm  (0%)", 0, 180), ("Breezy NW  (70%)", 1, 135), ("Gale S  (200%)", 2, 0)]
    for i, (name, st, heading) in enumerate(stages):
        cx = 40 + 210 + i * 420
        paste_center(img, rotated(tex(f"Things/Building/ColonyGolf/Windsock_{st}.png"), heading + 0, 192), cx, 195)
        label(d, cx, 262, name, 17)
    # An arrow next to the stages.
    for i, (hd, ln) in enumerate([(135, 70), (0, 100)]):
        pass

    # Drift diagram: same shot, wind from the west (blowing east) at 100%.
    y0 = 330
    d.text((40, y0), "A 10-cell drive in a 100% crosswind, wind blowing east (sideways distances drawn 3x so you can see them)", font=font(18, True), fill=TXT)
    panel = grass(1260, 300)
    img.alpha_composite(panel, (40, y0 + 36))
    d = ImageDraw.Draw(img)
    px, py = 40, y0 + 36
    sy = 22           # pixels per cell along the shot
    sx = 72           # pixels per cell sideways (3x)
    drift = 0.89      # cells at strength 1.0 over a 10-cell carry
    cases = [("Level 0: aims off 35%", 0.35, (255, 170, 90), 230),
             ("Level 10: aims off 60%", 0.60, (255, 235, 120), 540),
             ("Level 20: aims off 85%", 0.85, (130, 210, 255), 850),
             ("No compensation", 0.0, (255, 255, 255), 1160)]
    for name, comp, col, ox in cases:
        t0 = (px + ox - 120, py + 280)
        c0 = (t0[0], t0[1] - 10 * sy)
        aim = (c0[0] - drift * comp * sx, c0[1])
        land = (aim[0] + drift * sx, aim[1])
        paste_center(img, tex("Things/Building/ColonyGolf/GolfHole.png").resize((54, 54), Image.LANCZOS), c0[0], c0[1] - 4)
        d = ImageDraw.Draw(img)
        d.line((t0[0], t0[1], aim[0], aim[1]), fill=col + (120,), width=2)
        pts = []
        for k in range(0, 41):
            t = k / 40
            pts.append((t0[0] + (aim[0] - t0[0]) * t + drift * sx * t * t, t0[1] + (aim[1] - t0[1]) * t))
        d.line(pts, fill=col + (255,), width=4)
        d.ellipse((land[0] - 7, land[1] - 7, land[0] + 7, land[1] + 7), fill=(255, 255, 255, 255), outline=(30, 30, 30, 255))
        paste_center(img, tex("Things/Building/ColonyGolf/GolfTee.png").resize((54, 54), Image.LANCZOS), t0[0], t0[1])
        miss = abs(land[0] - c0[0]) / sx
        d = ImageDraw.Draw(img)
        d.text((t0[0] + 60, py + 10), name, font=font(15, True), fill=col + (255,))
        d.text((t0[0] + 60, py + 32), f"misses the line by {miss:.2f} cells", font=font(14), fill=(250, 250, 240, 255))
        paste_center(img, arrow_img(90, 60), t0[0] + 40, t0[1] - 100)
    d = ImageDraw.Draw(img)
    d.text((px + 8, py + 276), "Drift = wind x 1.4 cells/sec x airtime; airtime grows with the carry. Putts never leave the ground, so they don't drift.",
           font=font(13), fill=(250, 250, 240, 255))
    img.convert("RGB").save(os.path.join(OUT, "v08_wind.png"))


def inspect_panel(d, x, y, w, title, lines, accent):
    lh = 21
    h = 46 + lh * len(lines)
    rr(d, (x, y, x + w, y + h), 6, (46, 48, 50), (90, 90, 90), 1)
    d.text((x + 14, y + 10), title, font=font(18, True), fill=accent)
    for i, (txt, col) in enumerate(lines):
        d.text((x + 14, y + 40 + i * lh), txt, font=font(14), fill=col)
    return h


def conditions_sheet():
    W, H = 1180, 720
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Conditions on the course (v0.8)", font=font(30, True), fill=TXT)
    d.text((40, 62), "Select a tee, hole or windsock: the inspect pane reads the wind for that hole, and the hints say what the weather is doing.",
           font=font(16), fill=DIM)
    wcol = (255, 236, 130)
    ok = (222, 222, 216)
    inspect_panel(d, 40, 100, 520, "Golf tee  -  Hole 3", [
        ("Par 4, hole is 24 cells away", ok),
        ("Wind: Breezy, from the north-west (95%) - headwind and crosswind from the left", wcol),
        ("Raining: greens roll slower, fairways give 30% less roll, and the rough is stickier.", (150, 200, 255)),
        ("Course hole 3 of 9 (course par 36)", ok),
    ], (240, 240, 232))
    inspect_panel(d, 600, 100, 540, "Golf tee  -  Hole 7", [
        ("Par 3, hole is 11 cells away", ok),
        ("Wind: Windy, from the east (130%) - tailwind", (255, 180, 100)),
        ("Fog: shots carry 10% shorter and fly less true; pins beyond 26 cells can't be seen.", (200, 210, 220)),
        ("Bitterly cold (-6C): only golfers dressed warmly will play.", (160, 200, 255)),
    ], (240, 240, 232))
    inspect_panel(d, 40, 290, 520, "Golf tee  -  Hole 1  (winter)", [
        ("Par 5, hole is 33 cells away", ok),
        ("Wind: Calm", (190, 230, 190)),
        ("Deep snow on the fairway and rough: balls roll 28% less.", (210, 230, 255)),
        ("Greens, tees and bunkers stay clear of snow.", ok),
    ], (240, 240, 232))
    inspect_panel(d, 600, 290, 540, "Windsock", [
        ("Wind: Gale, from the south-west (210%)", (255, 115, 90)),
        ("Thunderstorm: golfers have gone indoors.", (255, 150, 130)),
        ("Damp ground: greens roll slower, fairways give 33% less roll, and the rough is stickier.", (150, 200, 255)),
    ], (240, 240, 232))

    # Tuning table.
    y = 470
    d.text((40, y), "What each condition does", font=font(22, True), fill=TXT)
    rows = [
        ("Wind", "Drift = strength x 1.4 cells/s x airtime (6 + 3.2 x carry ticks), max 4.5 cells. Golfers cancel 35% (level 0) to 85% (top level) by aiming off. Putts: none."),
        ("Wet ground", "Soaks over an hour of rain, dries in ~0.4 day. Roll: fairway -50%, tee -40%, green -35%, rough -70% at full wet. Rough reach -12%, accuracy -15%. Putts -8% (long), more misses short."),
        ("Fog", "Reach -10%, aim scatter +20%, distance scatter +10%, no pin beyond 26 cells, hole-out chance halved."),
        ("Snow", "Fairway/rough roll up to -55% (from 0.10 deep, full at 0.60). Greens and tees stay clear (v0.6.1)."),
        ("Storm / cold / heat", "Thunderstorm: nobody starts, golfers stop, tournaments postpone. Below 5C only warm-dressed golfers; above 38C only heat-tolerant ones."),
    ]
    for i, (a, b) in enumerate(rows):
        yy = y + 38 + i * 44
        d.text((40, yy), a, font=font(16, True), fill=(250, 230, 150))
        import textwrap
        for k, ln in enumerate(textwrap.wrap(b, 125)):
            d.text((210, yy + k * 18), ln, font=font(14), fill=ok)
    img.convert("RGB").save(os.path.join(OUT, "v08_conditions.png"))


def majors_sheet():
    W, H = 1180, 760
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Seasonal majors (v0.8)", font=font(30, True), fill=TXT)
    d.text((40, 62), "One major per season, with its own gold trophy ribbon and a MAJOR tag in Tournament History.",
           font=font(16), fill=DIM)
    names = [("Spring Open", "Spring", (150, 224, 140)), ("Summer Championship", "Summer", (255, 220, 90)),
             ("Autumn Classic", "Autumn", (244, 158, 76)), ("Winter Invitational", "Winter", (158, 208, 255))]
    g = grass(1100, 190)
    img.alpha_composite(g, (40, 100))
    d = ImageDraw.Draw(img)
    for i, (n, s, col) in enumerate(names):
        cx = 40 + 140 + i * 270
        put(img, tex(f"Things/Building/ColonyGolf/MajorTrophy_{s}.png"), cx, 190, 160)
        label(d, cx, 268, n, 17)
    put(img, tex("Things/Building/ColonyGolf/GolfTrophy.png"), 1090, 160, 60)
    label(d, 1090, 195, "ordinary", 13)

    # History window excerpt.
    x0, y0 = 40, 330
    rr(d, (x0, y0, x0 + 560, y0 + 390), 8, (40, 42, 44), (90, 90, 90), 1)
    d.text((x0 + 16, y0 + 12), "Tournament History", font=font(22, True), fill=TXT)
    d.text((x0 + 16, y0 + 44), "9 tournaments (4 majors), 1 called off   |   most titles: Simpson (3)", font=font(13), fill=DIM)
    rows = [("#9  Brenda  -3", "Winter Invitational", (158, 208, 255), "5th of Decembary, 5502  ·  6 golfers  ·  9 holes, par 36"),
            ("#8  Simpson  -1", "", None, "2nd of Septober, 5502  ·  5 golfers  ·  9 holes, par 36"),
            ("#7  Tynan  E", "Autumn Classic", (244, 158, 76), "12th of Septober, 5502  ·  8 golfers  ·  9 holes, par 36"),
            ("#6  Simpson  -2", "Summer Championship", (255, 220, 90), "9th of Jugust, 5502  ·  7 golfers  ·  9 holes, par 36"),
            ("#5  Called off", "Spring Open", (150, 224, 140), "course changed during play")]
    for i, (a, tag, col, sub) in enumerate(rows):
        yy = y0 + 76 + i * 60
        if i == 0:
            d.rectangle((x0 + 8, yy, x0 + 552, yy + 56), fill=(70, 74, 80))
        d.text((x0 + 18, yy + 6), a, font=font(18), fill=(240, 240, 232) if "Called" not in a else (180, 180, 180))
        if tag:
            f = font(12, True)
            w = d.textlength(tag.upper(), font=f)
            d.text((x0 + 546 - w, yy + 10), tag.upper(), font=f, fill=col)
        d.text((x0 + 18, yy + 32), sub, font=font(12), fill=(176, 176, 170))

    # Letter.
    x1 = 640
    rr(d, (x1, y0, x1 + 500, y0 + 390), 8, (44, 52, 40), (110, 130, 90), 1)
    d.text((x1 + 18, y0 + 14), "Summer Championship: tournament #6", font=font(19, True), fill=(250, 235, 170))
    body = [
        "It's summer, and the colony has organized the Summer",
        "Championship! One major is held every season, and this",
        "is the one for summer.",
        "",
        "The winner takes home a special gold trophy and a bigger",
        "mood boost than at an ordinary tournament.",
        "",
        "Format: one round of stroke play, 9 holes, par 36.",
        "Play is postponed during danger, thunderstorms and at",
        "night (and picks up again afterward).",
        "",
        "Field: Simpson, Brenda, Tynan, Lyle, Aisha, Cole, Mira...",
    ]
    for i, t in enumerate(body):
        d.text((x1 + 18, y0 + 52 + i * 24), t, font=font(14), fill=(232, 234, 224))
    d.text((x1 + 18, y0 + 52 + 12 * 24 + 6), "Winner mood: +20 for 12 days (ordinary: +12 for 6 days)", font=font(14, True), fill=(160, 230, 160))
    img.convert("RGB").save(os.path.join(OUT, "v08_majors.png"))


def storm_sheet():
    W, H = 1180, 560
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Storms and extreme weather (v0.8)", font=font(30, True), fill=TXT)
    d.text((40, 62), "Tournaments are postponed, never cancelled, and pick up where they left off.", font=font(16), fill=DIM)
    msgs = [
        ("Thunderstorm! Summer Championship is postponed until the storm passes. Golfers are heading indoors.", (255, 150, 130)),
        ("Brenda stopped golfing after 4 of 9 holes: a thunderstorm rolled in.", (200, 200, 196)),
        ("The storm has passed. Summer Championship is back on!", (140, 230, 150)),
        ("Winter Invitational is postponed: it's too cold to play (-14C). Play resumes when it's comfortable again.", (255, 150, 130)),
        ("It's comfortable again. Winter Invitational is back on!", (140, 230, 150)),
    ]
    for i, (t, col) in enumerate(msgs):
        yy = 110 + i * 46
        rr(d, (40, yy, 1140, yy + 36), 4, (52, 38, 38) if col[0] > 200 else (38, 52, 40) if col[1] > 200 else (48, 48, 48), (30, 30, 30), 1)
        d.text((56, yy + 8), t, font=font(15), fill=col)
    # Scoreboard header line.
    rr(d, (40, 360, 1140, 520), 6, (40, 42, 44), (90, 90, 90), 1)
    d.text((56, 372), "Summer Championship  (tournament #6)", font=font(22, True), fill=(255, 220, 90))
    d.text((56, 408), "9 holes, par 36   |   Postponed: thunderstorm", font=font(15), fill=(200, 200, 196))
    d.text((56, 446), "Simpson    -1    thru 6    thunderstorm", font=font(15), fill=TXT)
    d.text((56, 472), "Brenda      E    thru 4    thunderstorm", font=font(15), fill=TXT)
    img.convert("RGB").save(os.path.join(OUT, "v08_storm.png"))


if __name__ == "__main__":
    wind_sheet()
    conditions_sheet()
    majors_sheet()
    storm_sheet()
    print("wrote previews/v08_*.png")
