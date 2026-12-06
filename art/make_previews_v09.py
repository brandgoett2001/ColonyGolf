"""v0.9 review images (Pillow MOCKUPS, not in-game screenshots), saved to previews/:
v09_arrival.png   visiting golfers walking in from the map edge, and the arrival letter.
v09_scorecard.png Past tournaments with a live VISITORS scorecard (teal rows, a skipped hole, a challenger).
v09_challenge.png scoreboard gizmos, the Challenge a visitor menu, and the match letter.
v09_departure.png happy and unhappy departure letters (green fee, tips, goodwill).
v09_settings.png  the mod settings page and the Course rating breakdown.
Every image carries a MOCKUP banner. Text matches the strings in the v0.9 source.
Run: python3 art/make_previews_v09.py
"""
import os
from PIL import Image, ImageDraw

from make_previews_v06 import font, OUT, tex, grass, put, label, CELL
from make_previews_v061 import rr

BG = (28, 30, 32)
WIN = (58, 58, 60)
TXT = (232, 232, 226)
DIM = (176, 176, 170)
TEAL = (115, 224, 217)
GOLD = (255, 219, 102)
GREEN_T = (140, 255, 140)
RED_T = (255, 153, 128)


def banner(img, text="MOCKUP: drawn with Pillow from the v0.9 strings, not an in-game screenshot"):
    d = ImageDraw.Draw(img)
    f = font(15, True)
    w = d.textlength(text, font=f)
    x = img.width - w - 30
    rr(d, (x - 12, 8, img.width - 14, 36), 6, (150, 40, 34), (20, 20, 20), 2)
    d.text((x, 14), text, font=f, fill=(255, 240, 230))


def wrap(d, text, f, width):
    out = []
    for para in text.split("\n"):
        if not para:
            out.append("")
            continue
        indent = para[:len(para) - len(para.lstrip(" "))]
        para = para.lstrip(" ")
        line = indent
        for word in para.split(" "):
            t = (line + " " + word) if line.strip() else indent + word
            if d.textlength(t, font=f) <= width:
                line = t
            else:
                out.append(line)
                line = indent + word
        out.append(line)
    return out


def letter(img, x, y, w, h, title, body, accent=(90, 170, 90), fsize=15):
    d = ImageDraw.Draw(img)
    rr(d, (x, y, x + w, y + h), 8, WIN + (255,), (20, 20, 20), 2)
    d.rectangle((x + 2, y + 2, x + w - 2, y + 8), fill=accent)
    d.text((x + 18, y + 18), title, font=font(21, True), fill=TXT)
    f = font(fsize)
    yy = y + 56
    for line in wrap(d, body, f, w - 36):
        lead = len(line) - len(line.lstrip(" "))
        d.text((x + 18 + lead * 8, yy), line.lstrip(" "), font=f, fill=TXT)
        yy += fsize + 5
    rr(d, (x + w / 2 - 60, y + h - 46, x + w / 2 + 60, y + h - 14), 5, (90, 90, 92), (30, 30, 30), 1)
    label(d, x + w / 2, y + h - 39, "Close", 15)
    return yy


def visitor(img, cx, cy, body=(60, 175, 168)):
    d = ImageDraw.Draw(img)
    d.ellipse((cx - 20, cy - 18, cx + 20, cy + 24), fill=(34, 30, 26, 255))
    d.ellipse((cx - 17, cy - 15, cx + 17, cy + 21), fill=body + (255,))
    d.ellipse((cx - 15, cy - 40, cx + 15, cy - 10), fill=(34, 30, 26, 255))
    d.ellipse((cx - 12, cy - 37, cx + 12, cy - 13), fill=(232, 196, 160, 255))
    d.rounded_rectangle((cx + 12, cy - 22, cx + 24, cy + 14), radius=4, fill=(34, 30, 26, 255))
    d.rounded_rectangle((cx + 14, cy - 20, cx + 22, cy + 12), radius=3, fill=(196, 120, 60, 255))


def arrival():
    W, H = 1500, 820
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Visiting golfers arrive (v0.9)", font=font(30, True), fill=TXT)
    d.text((40, 62), "1 to 3 golfers from a friendly or neutral faction walk in from the map edge, borrow clubs at the bag rack, then play the course in order.",
           font=font(16), fill=DIM)
    g = grass(820, 640)
    img.alpha_composite(g, (40, 110))
    d = ImageDraw.Draw(img)
    # map edge
    d.rectangle((40, 110, 52, 750), fill=(20, 20, 20, 255))
    label(d, 120, 120, "map edge", 14)
    # clubhouse room with bag rack and scoreboard
    rr(d, (520, 140, 820, 330), 4, (122, 98, 70, 255), (60, 46, 30, 255), 6)
    label(d, 670, 150, "Clubhouse", 15)
    put(img, tex("Things/Building/ColonyGolf/GolfBagRack_south.png"), 600, 240, CELL)
    put(img, tex("Things/Building/ColonyGolf/Scoreboard_south.png"), 740, 230, CELL)
    d = ImageDraw.Draw(img)
    label(d, 600, 196, "bag rack", 13)
    # tees and holes
    put(img, tex("Things/Building/ColonyGolf/GolfTee.png"), 330, 520, 80)
    put(img, tex("Things/Building/ColonyGolf/GolfHole.png"), 520, 690, 80)
    put(img, tex("Things/Building/ColonyGolf/GolfTee.png"), 640, 560, 80)
    put(img, tex("Things/Building/ColonyGolf/GolfHole.png"), 760, 420, 80)
    d = ImageDraw.Draw(img)
    label(d, 330, 556, "Hole 1", 14)
    label(d, 640, 596, "Hole 2", 14)
    # walking path from edge to rack, rack to tee
    pts = [(70, 420), (200, 360), (400, 300), (640, 270)]
    for a, b in zip(pts, pts[1:]):
        d.line((a, b), fill=(255, 255, 255, 170), width=4)
    d.line(((560, 270), (420, 420), (340, 490)), fill=(255, 255, 255, 120), width=3)
    visitor(img, 120, 400)
    visitor(img, 180, 372)
    visitor(img, 668, 282)
    d = ImageDraw.Draw(img)
    label(d, 150, 430, "Visitors (teal)", 14)
    label(d, 668, 312, "Borrowed masterwork clubs", 14)
    body = ("2 golfers from the Free Pine Union heard about your course and walked in to play a round: "
            "Marla (a touring pro) and Okoye.\n\n"
            "Course: 6 holes, par 22. Course rating 70% (good).\n"
            "Green fee: about 161 silver for a full round, paid when they leave. Great rounds, holes in one and a beautiful course earn tips.\n\n"
            "They'll borrow clubs from your bag rack and play the course in order. Their scores go on the scorecard, marked as visitors.\n\n"
            "Keep them safe, don't leave them very hungry or very tired, and keep the course tidy, or they'll pay less and leave unhappy.\n\n"
            "Feeling competitive? Use \"Challenge a visitor\" on the golf scoreboard, a bag rack or a course tee to send your best golfer out for a match.")
    letter(img, 890, 110, 570, 640, "Visiting golfers: Free Pine Union", body, accent=(90, 170, 220))
    banner(img)
    img.convert("RGB").save(os.path.join(OUT, "v09_arrival.png"))


def scorecard():
    W, H = 1500, 760
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    rr(d, (30, 50, W - 30, H - 20), 8, WIN + (255,), (20, 20, 20), 2)
    d.text((54, 66), "Tournament History", font=font(26, True), fill=TXT)
    d.text((54, 106), "4 tournaments (1 major)   |   most titles: Hana (2)   |   best winning score: -3 (#4, Hana)   |   2 visits",
           font=font(15), fill=DIM)
    # list
    rr(d, (50, 140, 400, H - 80), 4, (46, 46, 48), (30, 30, 30), 1)
    rows = [("Visitors (live): Marla  -2", "Free Pine Union  ·  2 golfers  ·  6 holes, par 22  ·  playing now", True, True),
            ("#4  Hana  -3", "15th of Aprimay, 5502  ·  5 golfers  ·  6 holes, par 22", False, False),
            ("Visitors: Okoye  +2", "Silver Hill Traders  ·  1 golfer  ·  6 holes  ·  96 silver", True, False),
            ("#3  Bryce  E", "3rd of Aprimay, 5502  ·  4 golfers  ·  6 holes, par 22", False, False)]
    for i, (t, sub, vis, sel) in enumerate(rows):
        y = 146 + i * 50
        if sel:
            d.rectangle((54, y, 396, y + 46), fill=(80, 80, 70))
        d.text((62, y + 4), t, font=font(16), fill=TXT)
        if vis:
            d.text((330, y + 7), "VISITORS", font=font(12, True), fill=TEAL)
        d.text((62, y + 26), sub, font=font(11), fill=DIM)
    # detail
    x0 = 420
    d.text((x0, 146), "Visitors from Free Pine Union", font=font(22, True), fill=TEAL)
    d.text((x0, 180), "Visiting golfers, playing now (live scorecard; not a tournament)   |   Free Pine Union  ·  2 golfers  ·  6 holes, par 22  ·  playing now",
           font=font(13), fill=DIM)
    sw = [((255, 204, 51), "Ace (boxed)"), ((255, 199, 64), "Eagle or better"), ((89, 217, 89), "Birdie"), (None, "Par"),
          ((242, 115, 89), "Bogey"), ((230, 64, 51), "Double bogey+")]
    lx = x0
    for c, n in sw:
        d.rectangle((lx, 212, lx + 12, 224), fill=c if c else None, outline=(150, 150, 150))
        d.text((lx + 16, 210), n, font=font(12), fill=DIM)
        lx += 24 + d.textlength(n, font=font(12)) + 14
    cols = ["Pos", "Golfer"] + [str(i) for i in range(1, 7)] + ["Total", "To par", ""]
    widths = [44, 300] + [46] * 6 + [60, 66, 70]
    y = 240
    xx = x0
    for c, w in zip(cols, widths):
        d.text((xx + 6, y + 4), c, font=font(14), fill=(190, 190, 190))
        xx += w
    pars = [4, 3, 5, 4, 3, 3]
    y += 26
    d.rectangle((x0, y, x0 + sum(widths), y + 24), fill=(70, 70, 66))
    xx = x0 + 44
    d.text((xx + 6, y + 4), "Par", font=font(14), fill=(217, 217, 178))
    xx += 300
    for p in pars:
        d.text((xx + 18, y + 4), str(p), font=font(14), fill=(217, 217, 178))
        xx += 46
    d.text((xx + 14, y + 4), "22", font=font(14), fill=(217, 217, 178))
    entries = [("1", "Marla (visiting pro)", [3, 3, 4, 0, None, None], "-2", "Part", TEAL),
               ("2", "Okoye (visitor)", [5, 2, 5, 0, None, None], "E", "Part", TEAL),
               ("3", "Hana (challenger)", [None, 3, 5, None, None, None], "E", "Match", (255, 219, 140))]
    colors = {-2: (255, 199, 64, 140), -1: (89, 217, 89, 110), 1: (242, 115, 89, 90), 2: (230, 64, 51, 120)}
    y += 30
    for i, (pos, name, holes, top, status, col) in enumerate(entries):
        if i % 2 == 1:
            d.rectangle((x0, y, x0 + sum(widths), y + 28), fill=(66, 66, 68))
        xx = x0
        d.text((xx + 6, y + 5), pos, font=font(15), fill=col); xx += 44
        d.text((xx + 6, y + 5), name, font=font(15), fill=col); xx += 300
        tot = 0
        for h, s in enumerate(holes):
            if s is None or s == 0:
                d.text((xx + 19, y + 5), "-", font=font(15), fill=(115, 115, 115))
            else:
                tot += s
                dd = s - pars[h]
                if s == 1:
                    d.rectangle((xx + 4, y + 3, xx + 42, y + 25), fill=(255, 204, 51), outline=(255, 230, 102), width=2)
                elif dd != 0:
                    c = colors[max(-2, min(2, dd))]
                    d.rectangle((xx + 4, y + 3, xx + 42, y + 25), fill=c[:3])
                d.text((xx + 19, y + 5), str(s), font=font(15), fill=TXT)
            xx += 46
        d.text((xx + 14, y + 5), str(tot), font=font(15), fill=col); xx += 60
        tc = GREEN_T if top.startswith("-") else RED_T if top.startswith("+") else col
        d.text((xx + 14, y + 5), top, font=font(15), fill=tc); xx += 66
        d.text((xx + 6, y + 5), status, font=font(15), fill=col)
        y += 30
    notes = ["Visitor rows are teal and named \"(visitor)\" or \"(visiting pro)\"; your challenger is gold, named \"(challenger)\".",
             "Hole 4 shows \"-\": its cup was walled off mid-round, so the visitors skipped it (tooltip: \"Hole 4: not played\").",
             "While visitors play, the live scorecard sits at the top of Past tournaments; when they leave it's filed with the",
             "tournaments under a teal VISITORS tag. Visits never count as tournaments, titles or majors.",
             "The scoreboard's inspect pane shows the same progress: \"Marla: -2 thru 3\"."]
    yy = y + 30
    for n in notes:
        d.text((x0, yy), n, font=font(14), fill=DIM)
        yy += 22
    banner(img)
    img.convert("RGB").save(os.path.join(OUT, "v09_scorecard.png"))


def gizmo(img, x, y, icon, text):
    d = ImageDraw.Draw(img)
    rr(d, (x, y, x + 96, y + 96), 4, (70, 70, 64), (30, 30, 30), 2)
    t = tex(icon).resize((72, 72), Image.LANCZOS)
    img.alpha_composite(t, (x + 12, y + 6))
    d = ImageDraw.Draw(img)
    f = font(12)
    lines = wrap(d, text, f, 92)
    yy = y + 98
    for ln in lines:
        w = d.textlength(ln, font=f)
        d.text((x + 48 - w / 2, yy), ln, font=f, fill=TXT)
        yy += 14


def challenge():
    W, H = 1500, 800
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Rivalry: challenge a visitor (v0.9)", font=font(30, True), fill=TXT)
    d.text((40, 62), "On the golf scoreboard, a bag rack or a course tee. Your best free golfer (highest golf level) plays from the visitor's hole.",
           font=font(16), fill=DIM)
    # inspect pane
    rr(d, (40, 110, 520, 420), 6, WIN + (255,), (20, 20, 20), 2)
    d.text((56, 122), "Golf scoreboard", font=font(19, True), fill=TXT)
    lines = ["Colony Champion: Hana (level 14)", "Last tournament #4: Hana won at -3 (15th of Aprimay, 5502)",
             "Clubhouse: yes (impressiveness 62, mood +4)", "Visitors from Free Pine Union",
             "  Marla: -2 thru 3", "  Okoye: E thru 3"]
    for i, ln in enumerate(lines):
        d.text((56, 156 + i * 24), ln, font=font(15), fill=TEAL if i >= 3 else TXT)
    gx = 40
    for icon, text in [("UI/Commands/ColonyGolf_Challenge.png", "Challenge a visitor"),
                       ("UI/Commands/ColonyGolf_Visitors.png", "Course rating: 70%"),
                       ("UI/Commands/ColonyGolf_Leaderboard.png", "Golf leaderboard"),
                       ("UI/Commands/ColonyGolf_Tournament.png", "Past tournaments")]:
        gizmo(img, gx, 440, icon, text)
        gx += 110
    # float menu
    d = ImageDraw.Draw(img)
    rr(d, (40, 610, 620, 700), 4, (40, 40, 42), (90, 90, 90), 1)
    d.text((54, 622), "Hana challenges Marla (level 17, pro, -2 thru 3)", font=font(16), fill=TXT)
    d.text((54, 660), "Hana challenges Okoye (level 9, E thru 3)", font=font(16), fill=TXT)
    d.rectangle((42, 612, 618, 650), outline=(200, 200, 120))
    d.text((40, 712), "Disabled with a reason when nobody is free: \"Can't start a match: no golfer is free (Hana: drafted).\"",
           font=font(14), fill=DIM)
    d.text((40, 734), "One match per visit. Lowest total over the holes both played wins.", font=font(14), fill=DIM)
    # letters
    letter(img, 660, 110, 800, 300, "Hana beat a visitor",
           "Match: Hana beat Marla, 11 to 12 over 3 holes. Hana is walking on air.\n\n"
           "Mood: beat a visiting golfer +8 (3 days).", accent=(90, 170, 90), fsize=16)
    letter(img, 660, 440, 800, 300, "Hana lost a match",
           "Match: Marla beat Hana, 10 to 13 over 3 holes. Hana is grumbling about the greens.\n\n"
           "Mood: lost to a visiting golfer -5 (2 days).", accent=(160, 160, 160), fsize=16)
    banner(img)
    img.convert("RGB").save(os.path.join(OUT, "v09_challenge.png"))


def departure():
    W, H = 1500, 800
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    d.text((40, 22), "Payoff and risk: departure letters (v0.9)", font=font(30, True), fill=TXT)
    happy = ("The golfers from Free Pine Union finished their round and are heading home happy.\n\n"
             "Scorecard:\n"
             "  Marla (golf level 17, touring pro): 19 over 6 holes (-3), 1 hole in one\n"
             "  Okoye (golf level 9): 24 over 6 holes (+2)\n\n"
             "Green fee: 161 silver.\n"
             "Tips: 115 silver (Marla's great round (-3), Marla's hole in one).\n"
             "Total paid: 276 silver, left by the golf bag rack.\n"
             "Goodwill with Free Pine Union: +4.\n"
             "The borrowed clubs are back in the rack.\n"
             "Course rating at the end of the round: 70% (good).\n\n"
             "The full scorecard is in Past tournaments, marked VISITORS.")
    letter(img, 40, 80, 700, 680, "Golfers leave happy: +276 silver", happy, accent=(90, 170, 90))
    sad = ("The golfers from Silver Hill Traders are leaving unhappy.\n"
           "The course was messy (filth along the holes or damaged golf buildings), so they knocked 40% off the fee.\n\n"
           "Scorecard:\n"
           "  Okoye (golf level 9): 26 over 6 holes (+4)\n\n"
           "Green fee: 43 silver.\n"
           "Total paid: 43 silver, left by the golf bag rack.\n"
           "Goodwill with Silver Hill Traders: -2.\n"
           "Course rating at the end of the round: 48% (modest).\n\n"
           "The full scorecard is in Past tournaments, marked VISITORS.")
    letter(img, 760, 80, 700, 520, "Golfers leave unhappy", sad, accent=(190, 70, 60))
    d = ImageDraw.Draw(img)
    notes = ["Other outcomes:",
             "  A visitor hurt or downed on your land: no fee, goodwill -8, they all leave at once.",
             "  Left very hungry or very tired for about 6 hours: half fee, goodwill -3.",
             "  Ran out of time: paid for the holes played, goodwill +1.",
             "  Never got to play (no reachable holes): a short neutral letter, no fee."]
    yy = 620
    for n in notes:
        lead = len(n) - len(n.lstrip(" "))
        d.text((770 + lead * 8, yy), n.lstrip(" "), font=font(15), fill=DIM)
        yy += 24
    banner(img)
    img.convert("RGB").save(os.path.join(OUT, "v09_departure.png"))


def settings():
    W, H = 1500, 760
    img = Image.new("RGBA", (W, H), BG + (255,))
    d = ImageDraw.Draw(img)
    rr(d, (30, 50, 760, H - 20), 8, WIN + (255,), (20, 20, 20), 2)
    d.text((54, 66), "Mod settings: Colony Golf", font=font(24, True), fill=TXT)
    d.text((54, 112), "Visiting golfers", font=font(22, True), fill=TXT)
    d.line((54, 146, 610, 146), fill=(120, 120, 120))
    d.text((54, 160), "Allow visiting golfers", font=font(16), fill=TXT)
    d.rectangle((586, 160, 606, 180), fill=(90, 170, 90), outline=(20, 20, 20))
    d.line((589, 170, 594, 176, 603, 163), fill=TXT, width=3)

    def slider(y, text, frac):
        d.text((54, y), text, font=font(16), fill=TXT)
        d.line((54, y + 34, 610, y + 34), fill=(150, 150, 150), width=3)
        x = 54 + 556 * frac
        d.rectangle((x - 5, y + 24, x + 5, y + 44), fill=(220, 220, 220), outline=(20, 20, 20))

    slider(200, "Visit frequency: 1.00x", (1 - 0.25) / 3.75)
    slider(260, "Green fee multiplier: 1.00x", 1 / 3)
    f = font(14)
    yy = 330
    for ln in wrap(d, "Visitors only come when at least one numbered course hole and a golf bag rack exist, the weather is fit for golf, nothing dangerous is on the map and no tournament is underway. A better course (more holes, a clubhouse, Golf trees and hedges, real greens, tidy and well kept) brings them more often and earns bigger fees.", f, 556):
        d.text((54, yy), ln, font=f, fill=DIM)
        yy += 20
    rr(d, (54, yy + 16, 610, yy + 48), 5, (90, 90, 92), (30, 30, 30), 1)
    label(d, 332, yy + 23, "Reset visitor settings", 15)
    body = ("Course rating: 70% (good)\n"
            "  Holes: 6 of 9 for full marks (+20)\n"
            "  Clubhouse: yes (+20)\n"
            "  Trees, shrubs and hedges along the holes: 5 of 12 (+6)\n"
            "  Holes with a putting green: 3 of 6 (+8)\n"
            "  Upkeep: 3 filth near the course, buildings at 98% (+17)\n\n"
            "Visiting golfers come about every 11.3 days on average (at least 4 days apart).\n"
            "They could arrive any morning now.")
    letter(img, 790, 50, 680, 420, "Course rating", body, accent=(90, 170, 220))
    d = ImageDraw.Draw(img)
    cap = ("Opened from the \"Course rating\" button on the golf scoreboard. Rating mix: 30% holes (9 for full marks), "
           "20% clubhouse, 15% trees, shrubs and hedges along the holes, 15% putting greens, 20% upkeep. 75% or more is a "
           "beautiful course (+25% tips). Messy (filth by the holes, tracked dirt counting a quarter, or golf buildings under "
           "60% hit points) cuts the fee by 40% and costs goodwill.")
    yy = 490
    for ln in wrap(d, cap, font(15), 660):
        d.text((800, yy), ln, font=font(15), fill=DIM)
        yy += 22
    banner(img)
    img.convert("RGB").save(os.path.join(OUT, "v09_settings.png"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    arrival()
    scorecard()
    challenge()
    departure()
    settings()
    for n in ("arrival", "scorecard", "challenge", "departure", "settings"):
        print("wrote previews/v09_%s.png" % n)
