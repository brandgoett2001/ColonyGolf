"""v0.5 previews (mockups drawn with Pillow, not in-game screenshots):
previews/v05_trophy.png, v05_scoreboard_mock.png, v05_results_letter_mock.png, v05_tee_gizmos_mock.png.
Run: python3 art/make_previews_v05.py
"""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..")
TEX = os.path.join(ROOT, "ColonyGolf", "Textures")
OUT = os.path.join(ROOT, "previews")
G = "/usr/share/fonts/truetype/sand-box/google/"
ARIMO = G + "Arimo/Arimo-VariableFont_wght.ttf"
TITLE = G + "Lilita One/LilitaOne-Regular.ttf"


def f(size, bold=False):
    font = ImageFont.truetype(ARIMO, size)
    try:
        font.set_variation_by_axes([700 if bold else 400])
    except Exception:
        pass
    return font


WIN_BG = (21, 25, 29)
WIN_BORDER = (97, 108, 118)
TEXT = (232, 232, 232)
GRAY = (170, 170, 170)
DIM = (140, 140, 140)
GOLD = (255, 219, 102)
GREEN = (120, 200, 110)
RED = (230, 110, 90)
BTN = (54, 62, 70)


def tex(path, size):
    return Image.open(os.path.join(TEX, path)).convert("RGBA").resize((size, size), Image.LANCZOS)


def window(w, h):
    img = Image.new("RGBA", (w, h), WIN_BG + (255,))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=WIN_BORDER, width=2)
    return img, d


def button(d, box, label, font):
    d.rectangle(box, fill=BTN, outline=(120, 130, 140))
    x0, y0, x1, y1 = box
    tw = d.textlength(label, font=font)
    d.text(((x0 + x1 - tw) / 2, (y0 + y1) / 2 - font.size * 0.6), label, font=font, fill=TEXT)


def mock_badge(img, y=None):
    d = ImageDraw.Draw(img)
    d.text((img.width - 190, img.height - 80 if y is None else y), "mockup, not a screenshot", font=f(13), fill=(120, 120, 120))


def scoreboard():
    w, h = 720, 470
    img, d = window(w, h)
    d.text((18, 14), "Golf Tournament #2", font=f(24, True), fill=TEXT)
    d.text((w - 30, 12), "×", font=f(26), fill=GRAY)
    d.text((18, 54), "6 holes, par 22   |   In play, 1 day 5 hours left", font=f(15), fill=(200, 200, 200))
    cols = [("Pos", 44), ("Golfer", 236), ("Thru", 70), ("To par", 70), ("Strokes", 70), ("Status", 230)]
    x = 18
    for name, cw in cols:
        d.text((x + 4, 86), name, font=f(15), fill=GRAY)
        x += cw
    d.line((18, 110, w - 18, 110), fill=(90, 90, 90))
    rows = [
        ("1", "Shadow  (rival)", "F", "-2", "20", "Finished", GOLD, None, GREEN),
        ("T2", "Brandon  (rival)", "5", "-1", "17", "Playing hole 6", TEXT, (60, 110, 60), GREEN),
        ("T2", "Mara", "4", "-1", "13", "Playing hole 5", TEXT, (60, 110, 60), GREEN),
        ("4", "Ollie", "4", "+2", "16", "Off the course (eating)", TEXT, None, RED),
        ("5", "Priya", "2", "+1", "8", "Playing hole 3", TEXT, (60, 110, 60), RED),
        ("-", "Jonah", "-", "-", "-", "Waiting to tee off", TEXT, None, None),
        ("6", "Kestrel", "3", "+4", "15", "Withdrew (downed)", (140, 140, 140), None, RED),
    ]
    y = 116
    for i, (pos, name, thru, par, st, status, color, hl, parcol) in enumerate(rows):
        if i % 2 == 1:
            d.rectangle((18, y, w - 34, y + 27), fill=(32, 36, 40))
        if hl:
            d.rectangle((18, y, w - 34, y + 27), fill=(34, 52, 36))
        x = 18
        for (name_, cw), val in zip(cols, (pos, name, thru, par, st, status)):
            d.text((x + 4, y + 6), val, font=f(15), fill=color)
            x += cw
        if parcol:
            px = 18 + 44 + 236 + 70
            d.rectangle((px + 1, y + 6, px + 3, y + 21), fill=parcol)
        y += 28
    button(d, (18, h - 53, 188, h - 18), "Call off tournament", f(15))
    button(d, (198, h - 53, 368, h - 18), "Golf leaderboard", f(15))
    button(d, (w - 138, h - 53, w - 18, h - 18), "Close", f(15))
    mock_badge(img)
    return img


def letter():
    w, h = 640, 520
    img, d = window(w, h)
    d.rectangle((0, 0, w, 6), fill=(80, 170, 90))
    d.text((24, 22), "Shadow wins the golf tournament", font=f(22, True), fill=TEXT)
    body = [
        "Shadow wins golf tournament #2 at -2 (20 strokes)!",
        "Bragging rights: Shadow finished ahead of rival Brandon.",
        "",
        "Final standings:",
        "  1. Shadow   -2   20",
        "  2. Brandon   -1   21",
        "  3. Mara   E   22",
        "  4. Ollie   +3   25",
        "  5. Priya   +5   27",
        "  6. Kestrel   +4   DNF after 3 (downed)",
        "  7. Jonah   -   DNF after 0 (ran out of time)",
        "",
        "Shadow takes home an engraved golf trophy. Install it",
        "somewhere nice; it adds beauty to the room.",
    ]
    y = 66
    for line in body:
        d.text((24, y), line, font=f(16), fill=TEXT)
        y += 24
    button(d, (24, h - 56, 224, h - 20), "Jump to location", f(15))
    button(d, (w - 164, h - 56, w - 24, h - 20), "OK", f(15))
    img.alpha_composite(tex("Things/Building/ColonyGolf/GolfTrophy.png", 150), (w - 190, 150))
    mock_badge(img)
    return img


def trophy_preview():
    w, h = 900, 420
    img = Image.new("RGBA", (w, h), (52, 46, 40, 255))
    d = ImageDraw.Draw(img)
    # Wood floor planks.
    for yy in range(0, h, 30):
        d.rectangle((0, yy, w, yy + 28), fill=(118, 86, 56) if (yy // 30) % 2 else (124, 92, 60))
        d.line((0, yy + 29, w, yy + 29), fill=(86, 62, 40), width=2)
    img.alpha_composite(tex("Things/Building/ColonyGolf/GolfTrophy.png", 300), (40, 60))
    d.text((60, 20), "Golf trophy (1x1, minifiable)", font=ImageFont.truetype(TITLE, 26), fill=(250, 236, 200),
           stroke_width=3, stroke_fill=(30, 26, 22))
    # Inspect pane mock.
    px, py, pw, ph = 380, 70, 490, 300
    d.rectangle((px, py, px + pw, py + ph), fill=WIN_BG, outline=WIN_BORDER, width=2)
    d.text((px + 14, py + 10), "golf trophy (Shadow)", font=f(20, True), fill=TEXT)
    lines = [
        "Beauty 30   Market value 500   Mass 3 kg",
        "Engraved: tournament #2 champion Shadow, -2 (20),",
        "  14th of Aprimay, 5502",
        "",
        "Description (flavor) ends with the plate:",
        "  Colony Golf Tournament #2",
        "  Champion: Shadow",
        "  20 strokes (-2) over 6 holes",
        "  14th of Aprimay, 5502",
    ]
    y = py + 46
    for line in lines:
        d.text((px + 14, y), line, font=f(15), fill=TEXT if not line.startswith("  ") else GOLD)
        y += 26
    small = [("Speech: golf banter", "Things/Mote/SpeechSymbols/ColonyGolf_Banter.png"),
             ("Speech: trash talk", "Things/Mote/SpeechSymbols/ColonyGolf_TrashTalk.png")]
    for i, (label, p) in enumerate(small):
        img.alpha_composite(tex(p, 48), (40 + i * 170, 352))
        d.text((92 + i * 170, 364), label.split(": ")[1], font=f(14, True), fill=(250, 240, 220))
    return img


def gizmos():
    w, h = 900, 200
    img = Image.new("RGBA", (w, h), (40, 44, 40, 255))
    d = ImageDraw.Draw(img)
    items = [
        ("Link to hole", "UI/Commands/ColonyGolf_LinkHole.png"),
        ("Course hole: 1", "UI/Commands/ColonyGolf_CourseNumber.png"),
        ("Rotate markers", "UI/Commands/ColonyGolf_RotateTee.png"),
        ("Tee markers", "UI/Commands/ColonyGolf_TeeColor.png"),
        ("Hold a tournament", "UI/Commands/ColonyGolf_Tournament.png"),
        ("DEV: Golf tools", "UI/Commands/ColonyGolf_DevTools.png"),
        ("Golf leaderboard", "UI/Commands/ColonyGolf_Leaderboard.png"),
    ]
    x = 20
    for label, p in items:
        d.rectangle((x, 40, x + 110, 150), fill=(62, 66, 62), outline=(130, 130, 120))
        img.alpha_composite(tex(p, 84), (x + 13, 48))
        lw = d.textlength(label, font=f(12, True))
        d.text((x + 55 - lw / 2, 134), label, font=f(12, True), fill=TEXT)
        x += 122
    d.text((20, 10), "Tee gizmos in v0.5 (tournament button on course tees; dev tools only in dev mode)", font=f(15), fill=(220, 220, 200))
    mock_badge(img, y=img.height - 30)
    return img


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (("v05_trophy.png", trophy_preview), ("v05_scoreboard_mock.png", scoreboard),
                     ("v05_results_letter_mock.png", letter), ("v05_tee_gizmos_mock.png", gizmos)):
        fn().convert("RGB").save(os.path.join(OUT, name))
        print("wrote previews/" + name)
