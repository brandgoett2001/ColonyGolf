"""v0.7 review images (not shipped): dogleg hole with trees, the course pieces,
a clubhouse room, and the Tournament History scorecard.
Run: python3 art/make_previews_v07.py
"""
import math
import os
import random
from PIL import Image, ImageDraw

from make_previews_v06 import font, tex, put, label, pawn, TEX, OUT
from make_previews_v061 import rr

C = 34  # cell size in the dogleg diagram


def tree(img, cx, cy, r, rnd):
    d = ImageDraw.Draw(img)
    d.ellipse((cx - r + 5, cy - r + 8, cx + r + 5, cy + r + 8), fill=(0, 0, 0, 60))
    for _ in range(6):
        a = rnd.uniform(0, 6.28)
        ox, oy = math.cos(a) * r * 0.45, math.sin(a) * r * 0.45
        rr2 = r * rnd.uniform(0.5, 0.7)
        d.ellipse((cx + ox - rr2 - 2, cy + oy - rr2 - 2, cx + ox + rr2 + 2, cy + oy + rr2 + 2), fill=(30, 46, 26, 255))
    for _ in range(6):
        a = rnd.uniform(0, 6.28)
        ox, oy = math.cos(a) * r * 0.45, math.sin(a) * r * 0.45
        rr2 = r * rnd.uniform(0.45, 0.62)
        col = rnd.choice([(52, 96, 44), (62, 110, 50), (46, 88, 40)])
        d.ellipse((cx + ox - rr2, cy + oy - rr2, cx + ox + rr2, cy + oy + rr2), fill=col + (255,))
    d.ellipse((cx - r * 0.45, cy - r * 0.55, cx, cy - r * 0.1), fill=(96, 150, 72, 255))


def dashed(d, pts, fill, width, dash=10, gap=7):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        L = math.hypot(x1 - x0, y1 - y0)
        t = 0.0
        while t < L:
            t2 = min(L, t + dash)
            d.line((x0 + (x1 - x0) * t / L, y0 + (y1 - y0) * t / L, x0 + (x1 - x0) * t2 / L, y0 + (y1 - y0) * t2 / L), fill=fill, width=width)
            t = t2 + gap


def dogleg_preview():
    cols, rows = 19, 18
    W, H = cols * C + 380, rows * C
    img = Image.new("RGBA", (W, H), (30, 32, 34, 255))
    rnd = random.Random(7)
    field = Image.new("RGBA", (cols * C, rows * C), (92, 128, 60, 255))
    fd = ImageDraw.Draw(field)
    for _ in range(3000):
        x, y = rnd.randrange(cols * C), rnd.randrange(rows * C)
        fd.rectangle((x, y, x + 2, y + 2), fill=rnd.choice([(84, 120, 54), (102, 138, 66)]) + (255,))

    def P(cx, cz):  # cell -> pixel center (z up)
        return (cx * C + C / 2, (rows - 1 - cz) * C + C / 2)

    tee, corner, hole = (2, 1), (2, 16), (16, 16)
    # Fairway along both legs, stripes along each leg.
    for (a, b, horiz) in ((tee, corner, False), (corner, hole, True)):
        x0, y0 = P(*a)
        x1, y1 = P(*b)
        box = (min(x0, x1) - 2.2 * C, min(y0, y1) - 2.2 * C, max(x0, x1) + 2.2 * C, max(y0, y1) + 2.2 * C)
        fd.rectangle(box, fill=(118, 170, 80, 255))
        if horiz:
            for i, y in enumerate(range(int(box[1]), int(box[3]), C)):
                if i % 2: fd.rectangle((box[0], y, box[2], y + C), fill=(128, 180, 88, 255))
        else:
            for i, x in enumerate(range(int(box[0]), int(box[2]), C)):
                if i % 2: fd.rectangle((x, box[1], x + C, box[3]), fill=(128, 180, 88, 255))
    gx, gy = P(*hole)
    fd.ellipse((gx - 3 * C, gy - 2.4 * C, gx + 2.6 * C, gy + 2.6 * C), fill=(140, 196, 100, 255))
    bx, by = P(13, 13)
    fd.ellipse((bx - 1.3 * C, by - 0.8 * C, bx + 1.3 * C, by + 0.8 * C), fill=(222, 204, 150, 255))
    tx, ty = P(*tee)
    fd.rectangle((tx - 1.5 * C, ty - 1 * C, tx + 1.5 * C, ty + 0.5 * C), fill=(110, 160, 80, 255))
    for x in range(0, cols * C, C): fd.line((x, 0, x, rows * C), fill=(0, 0, 0, 22))
    for y in range(0, rows * C, C): fd.line((0, y, cols * C, y), fill=(0, 0, 0, 22))
    img.alpha_composite(field, (0, 0))
    d = ImageDraw.Draw(img)
    # Trees inside the bend and a hedge line.
    for (cx, cz) in [(6, 6), (8, 8), (6, 10), (9, 4), (11, 7), (8, 11), (11, 10), (13, 5), (5, 3), (14, 8)]:
        x, y = P(cx, cz)
        tree(img, x, y, C * 0.85, rnd)
    for cz in range(5, 12):
        x, y = P(4, cz)
        put(img, tex("Things/Building/ColonyGolf/Hedge.png"), x, y, C)
    # Paths: lay-up route and the risky cut.
    d.line([P(*tee), P(*corner), P(*hole)], fill=(70, 220, 90, 255), width=3)
    dashed(d, [P(*tee), P(*hole)], (255, 170, 60, 255), 3)
    put(img, tex("Things/Building/ColonyGolf/GolfTee.png"), *P(*tee), C)
    put(img, tex("Things/Building/ColonyGolf/DoglegMarker.png"), *P(*corner), C)
    put(img, tex("Things/Building/ColonyGolf/GolfHole.png"), *P(*hole), C)
    put(img, tex("Things/Building/ColonyGolf/YardageMarker.png"), *P(2, 9), C)
    put(img, tex("Things/Building/ColonyGolf/BallWasher.png"), *P(4, 1), C)
    label(d, P(*corner)[0] + 70, P(*corner)[1] - 34, "corner 1", 14)
    label(d, P(2, 9)[0] + 30, P(2, 9)[1] - 26, "14", 14)
    # Side panel.
    x0 = cols * C + 20
    d.text((x0, 20), "v0.7 dogleg hole", font=font(24, True), fill=(240, 240, 236))
    lines = [
        ("Green line: lay-up route", (110, 230, 120)),
        ("tee > corner 1 > hole", (210, 210, 206)),
        ("15 + 14 = 29 cells  =  par 5", (210, 210, 206)),
        ("(straight: 21 cells, would be par 4)", (160, 160, 156)),
        ("", None),
        ("Orange dashes: cutting the corner", (255, 180, 80)),
        ("chance = 0.1 + 0.5 x skill", (210, 210, 206)),
        ("   - 1.5 x tree risk, max 60%", (210, 210, 206)),
        ("only if the pin is within reach", (160, 160, 156)),
        ("", None),
        ("Trees and hedges clip low balls", (140, 200, 110)),
        ("mature tree: 40% low, 10% canopy", (210, 210, 206)),
        ("young tree: 25% low", (210, 210, 206)),
        ("hedge: 35% low", (210, 210, 206)),
        ("low = first 15% / last 20% of flight", (160, 160, 156)),
        ("golfers aim up to 18 degrees around", (160, 160, 156)),
    ]
    y = 64
    for t, col in lines:
        if col: d.text((x0, y), t, font=font(16, t.endswith("route") or t.startswith("Orange") or t.startswith("Trees")), fill=col)
        y += 26
    img.convert("RGB").save(os.path.join(OUT, "v07_dogleg.png"))
    print("wrote previews/v07_dogleg.png")


def pieces_preview():
    W, H = 1180, 380
    img = Image.new("RGBA", (W, H), (92, 128, 60, 255))
    rnd = random.Random(3)
    d = ImageDraw.Draw(img)
    for _ in range(4000):
        x, y = rnd.randrange(W), rnd.randrange(H)
        d.rectangle((x, y, x + 2, y + 2), fill=rnd.choice([(84, 120, 54), (102, 138, 66)]) + (255,))
    items = [
        ("Hedge", "Hedge.png", "15 wood · Beauty 3", 1),
        ("Yardage marker", "YardageMarker.png", "6 wood · Beauty 1", 1),
        ("Ball washer", "BallWasher.png", "20 steel · Beauty 3", 1),
        ("Golf bag rack", "GolfBagRack.png", "40 wood · Beauty 2", 1),
        ("Dogleg corner", "DoglegMarker.png", "free (tee button)", 1),
    ]
    x = 90
    for name, f, cost, _ in items:
        put(img, tex("Things/Building/ColonyGolf/" + f), x, 150, 128)
        label(d, x, 236, name, 17)
        label(d, x, 262, cost, 13)
        x += 175
    sb = tex("Things/Building/ColonyGolf/Scoreboard_south.png").resize((256, 128), Image.LANCZOS)
    img.alpha_composite(sb, (x - 40, 86))
    label(d, x + 88, 236, "Golf scoreboard (2x1)", 17)
    label(d, x + 88, 262, "50 wood + 20 steel · Beauty 4", 13)
    label(d, W // 2, 22, "Colony Golf v0.7 course pieces (Architect > Recreation)", 20)
    label(d, W // 2, 330, "A scoreboard or bag rack turns a room into a clubhouse; trophies make it nicer", 15)
    img.convert("RGB").save(os.path.join(OUT, "v07_course_pieces.png"))
    print("wrote previews/v07_course_pieces.png")


def clubhouse_preview():
    cell = 64
    cols, rows = 11, 8
    W, H = cols * cell + 420, rows * cell
    img = Image.new("RGBA", (W, H), (30, 32, 34, 255))
    d = ImageDraw.Draw(img)
    # Wood floor and walls.
    for y in range(rows):
        for x in range(cols):
            col = (150, 108, 66) if (x + y) % 2 else (142, 102, 62)
            d.rectangle((x * cell, y * cell, x * cell + cell - 1, y * cell + cell - 1), fill=col + (255,))
            d.line((x * cell, y * cell + cell // 2, x * cell + cell, y * cell + cell // 2), fill=(120, 86, 52, 255))
    for x in range(cols):
        for y in (0, rows - 1):
            d.rectangle((x * cell, y * cell, x * cell + cell - 1, y * cell + cell - 1), fill=(96, 92, 88, 255), outline=(60, 58, 56, 255))
    for y in range(rows):
        for x in (0, cols - 1):
            d.rectangle((x * cell, y * cell, x * cell + cell - 1, y * cell + cell - 1), fill=(96, 92, 88, 255), outline=(60, 58, 56, 255))
    d.rectangle((5 * cell, (rows - 1) * cell, 6 * cell - 1, rows * cell - 1), fill=(120, 84, 50, 255))
    sb = tex("Things/Building/ColonyGolf/Scoreboard_south.png").resize((2 * cell, cell), Image.LANCZOS)
    img.alpha_composite(sb, (4 * cell, cell))
    for cx in (2, 8):
        put(img, tex("Things/Building/ColonyGolf/GolfTrophy.png"), cx * cell + cell / 2, cell * 1.5, cell)
    put(img, tex("Things/Building/ColonyGolf/GolfBagRack.png"), 1.5 * cell, 5.5 * cell, cell)
    put(img, tex("Things/Item/ColonyGolf/GolfClubs.png"), 1.5 * cell, 5.3 * cell, int(cell * 0.8))
    put(img, tex("Things/Building/ColonyGolf/BallWasher.png"), 9.5 * cell, 5.5 * cell, cell)
    # A table with chairs.
    d.rectangle((5 * cell + 6, 4 * cell + 6, 7 * cell - 6, 5 * cell - 6), fill=(110, 74, 42, 255), outline=(40, 30, 22, 255), width=3)
    for (cx, cy) in ((4.5, 4.5), (7.5, 4.5)):
        d.rounded_rectangle((cx * cell - 18, cy * cell - 18, cx * cell + 18, cy * cell + 18), 6, fill=(126, 88, 52, 255), outline=(40, 30, 22, 255), width=3)
    pawn(img, int(4.5 * cell), int(4.5 * cell))
    pawn(img, int(5.5 * cell), int(3.0 * cell))
    # Side panel: room stats and mood line.
    x0 = cols * cell + 24
    rr(d, (x0, 20, W - 20, 230), 6, (50, 50, 52, 255), (20, 20, 20, 255), 2)
    d.text((x0 + 14, 30), "Clubhouse (somewhat impressive)", font=font(17, True), fill=(240, 240, 236))
    stats = ["Impressiveness  41", "Wealth  1,840", "Space  48", "Beauty  2.1", "Cleanliness  0.4"]
    for i, t in enumerate(stats):
        d.text((x0 + 14, 62 + i * 24), t, font=font(15), fill=(210, 210, 206))
    d.text((x0 + 14, 190), "scoreboard + 2 trophies: 35 + 10 x 2 + 4 per joy bldg", font=font(13), fill=(160, 160, 156))
    rr(d, (x0, 250, W - 20, 400), 6, (50, 50, 52, 255), (20, 20, 20, 255), 2)
    d.text((x0 + 14, 260), "Mood (golfed in the last day)", font=font(17, True), fill=(240, 240, 236))
    moods = [("relaxing at the clubhouse", "+2", "impressiveness < 30"),
             ("relaxing at a fine clubhouse", "+4", "30 to 64"),
             ("relaxing at a grand clubhouse", "+6", "65 and up")]
    for i, (t, v, n) in enumerate(moods):
        y = 292 + i * 34
        d.text((x0 + 14, y), t, font=font(15, i == 1), fill=(240, 240, 236) if i == 1 else (190, 190, 186))
        d.text((W - 70, y), v, font=font(15, True), fill=(120, 230, 120))
        d.text((x0 + 14, y + 17), n, font=font(11), fill=(150, 150, 146))
    d.text((x0, 420), "Read the scoreboard: golf recreation.", font=font(14), fill=(200, 200, 196))
    d.text((x0, 442), "Buttons: leaderboard, live scoreboard,", font=font(14), fill=(200, 200, 196))
    d.text((x0, 462), "past tournaments.", font=font(14), fill=(200, 200, 196))
    img.convert("RGB").save(os.path.join(OUT, "v07_clubhouse.png"))
    print("wrote previews/v07_clubhouse.png")


def scorecard_preview():
    W, H = 1120, 470
    img = Image.new("RGB", (W, H), (28, 30, 32))
    d = ImageDraw.Draw(img)
    rr(d, (20, 16, W - 20, H - 16), 8, (58, 58, 60), (20, 20, 20), 2)
    d.text((40, 30), "Tournament #12", font=font(24, True), fill=(240, 240, 236))
    d.text((40, 64), "Simpson won at -2 (31 strokes)   |   15th of Jugust, 5500 · 6 golfers · 9 holes, par 33", font=font(15), fill=(200, 200, 196))
    # Legend
    lx = 40
    leg = [((255, 204, 51), "Ace (boxed)"), ((214, 170, 60), "Eagle or better"), ((80, 170, 80), "Birdie"), (None, "Par"),
           ((170, 90, 70), "Bogey"), ((170, 50, 40), "Double bogey+")]
    for col, t in leg:
        d.rectangle((lx, 98, lx + 12, 110), fill=col or (58, 58, 60), outline=(150, 150, 150))
        d.text((lx + 17, 96), t, font=font(12), fill=(200, 200, 196))
        lx += 34 + d.textlength(t, font=font(12))
    pars = [3, 4, 3, 5, 4, 3, 4, 3, 4]
    rows = [("1", "Simpson (winner)", [2, 4, 3, 5, 3, 3, 4, 1, 6], "Done", True),
            ("2", "Shadow", [3, 4, 4, 4, 4, 3, 5, 3, 4], "Done", False),
            ("T3", "Alicia", [3, 5, 3, 6, 4, 2, 4, 3, 5], "Done", False),
            ("T3", "Ramirez", [4, 4, 3, 5, 5, 3, 3, 3, 5], "Done", False),
            ("5", "Okafor", [3, 6, 4, 5, 4, 4, 5, 3, 5], "Done", False),
            ("-", "Bean", [5, 4, 4], "DNF", False)]
    x0, y0 = 40, 126
    PosW, NameW, HW, TW, PW = 46, 230, 44, 70, 70
    head = ["Pos", "Golfer"] + [str(i + 1) for i in range(9)] + ["Total", "To par", ""]

    def xs():
        out = [x0, x0 + PosW]
        x = x0 + PosW + NameW
        for _ in range(9):
            out.append(x); x += HW
        out += [x, x + TW, x + TW + PW]
        return out
    X = xs()
    f = font(15)
    for i, t in enumerate(head):
        w = HW if 2 <= i <= 10 else (TW if i == 11 else PW)
        if i < 2: d.text((X[i] + 4, y0 + 3), t, font=f, fill=(190, 190, 186))
        else: d.text((X[i] + (w - d.textlength(t, font=f)) / 2, y0 + 3), t, font=f, fill=(190, 190, 186))
    y = y0 + 26
    d.rectangle((x0, y, X[-1] + 60, y + 24), fill=(66, 66, 68))
    d.text((X[1] + 4, y + 3), "Par", font=f, fill=(220, 220, 180))
    for i, p in enumerate(pars):
        d.text((X[2 + i] + (HW - d.textlength(str(p), font=f)) / 2, y + 3), str(p), font=f, fill=(220, 220, 180))
    d.text((X[11] + (TW - d.textlength("33", font=f)) / 2, y + 3), "33", font=f, fill=(220, 220, 180))
    y += 28
    d.line((x0, y, X[-1] + 60, y), fill=(100, 100, 100))
    y += 4
    for r, (pos, name, strokes, status, win) in enumerate(rows):
        ry = y + r * 32
        if win: d.rectangle((x0, ry, X[-1] + 60, ry + 30), fill=(92, 84, 58))
        elif r % 2: d.rectangle((x0, ry, X[-1] + 60, ry + 30), fill=(64, 64, 66))
        col = (255, 220, 110) if win else ((180, 180, 176) if status != "Done" else (236, 236, 230))
        d.text((X[0] + 4, ry + 6), pos, font=f, fill=col)
        d.text((X[1] + 4, ry + 6), name, font=f, fill=col)
        for h in range(9):
            cx = X[2 + h]
            if h >= len(strokes):
                d.text((cx + (HW - d.textlength("-", font=f)) / 2, ry + 6), "-", font=f, fill=(110, 110, 110))
                continue
            s, p = strokes[h], pars[h]
            dd = s - p
            box = (cx + 3, ry + 3, cx + HW - 3, ry + 27)
            tc = (236, 236, 230)
            if s == 1:
                d.rectangle(box, fill=(170, 140, 50), outline=(255, 226, 100), width=2); tc = (255, 244, 190)
            elif dd <= -2: d.rectangle(box, fill=(140, 120, 60)); tc = (220, 255, 220)
            elif dd == -1: d.rectangle(box, fill=(70, 120, 70)); tc = (220, 255, 220)
            elif dd == 1: d.rectangle(box, fill=(110, 80, 74)); tc = (255, 220, 210)
            elif dd >= 2: d.rectangle(box, fill=(130, 58, 50)); tc = (255, 220, 210)
            d.text((cx + (HW - d.textlength(str(s), font=f)) / 2, ry + 6), str(s), font=f, fill=tc)
        tot = sum(strokes)
        tp = tot - sum(pars[:len(strokes)])
        tps = "E" if tp == 0 else (f"+{tp}" if tp > 0 else str(tp))
        d.text((X[11] + (TW - d.textlength(str(tot), font=f)) / 2, ry + 6), str(tot), font=f, fill=col)
        pc = (140, 255, 140) if tp < 0 else ((255, 160, 130) if tp > 0 else col)
        d.text((X[12] + (PW - d.textlength(tps, font=f)) / 2, ry + 6), tps, font=f, fill=pc)
        d.text((X[13] + 4, ry + 6), status, font=f, fill=col)
    # Tooltip
    tx, ty = X[2 + 7] + 30, y + 22
    rr(d, (tx, ty, tx + 250, ty + 30), 3, (24, 24, 26), (110, 110, 110), 1)
    d.text((tx + 8, ty + 7), "Hole 8: 1 stroke, par 3: HOLE IN ONE!", font=font(13), fill=(240, 240, 236))
    img.save(os.path.join(OUT, "v07_scorecard.png"))
    print("wrote previews/v07_scorecard.png")


if __name__ == "__main__":
    dogleg_preview()
    pieces_preview()
    clubhouse_preview()
    scorecard_preview()
