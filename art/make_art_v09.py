"""v0.9 art: command icons for visiting golfers.
- ColonyGolf_Challenge: two crossed golf clubs over a ball (challenge a visitor to a match).
- ColonyGolf_Visitors: a flag on a green with a walking golfer arriving (course rating).
Drawn from scratch with Pillow (CC0, like the rest of the mod's art).
Run: python3 art/make_art_v09.py   (make_art.py also calls make_all()).
"""
import os
from PIL import ImageDraw

from make_art import TEX, OUTLINE, WHITE, RED, GREEN, GREEN_DARK, GREEN_LIGHT, STEEL, canvas, s, ball
from make_art_v05 import finish_clean, GOLD, GOLD_DARK

TEAL = (72, 190, 180, 255)
TEAL_DARK = (40, 130, 124, 255)
GRIP = (52, 48, 44, 255)
STEEL_DARK = (120, 124, 130, 255)


def club(d, x0, y0, x1, y1, head_dir):
    """A club from grip (x0, y0) to head (x1, y1). head_dir = +1 puts the head toward +x."""
    d.line(s((x0, y0, x1, y1)), fill=OUTLINE, width=s(11))
    d.line(s((x0, y0, x1, y1)), fill=STEEL, width=s(5))
    # grip
    gx = x0 + (x1 - x0) * 0.22
    gy = y0 + (y1 - y0) * 0.22
    d.line(s((x0, y0, gx, gy)), fill=OUTLINE, width=s(15))
    d.line(s((x0, y0, gx, gy)), fill=GRIP, width=s(9))
    # head
    hx0, hx1 = (x1 - 4, x1 + 22) if head_dir > 0 else (x1 - 22, x1 + 4)
    d.rounded_rectangle(s((hx0 - 3, y1 - 6, hx1 + 3, y1 + 13)), radius=s(7), fill=OUTLINE)
    d.rounded_rectangle(s((hx0, y1 - 3, hx1, y1 + 10)), radius=s(5), fill=STEEL)
    d.rounded_rectangle(s((hx0 + 2, y1 + 4, hx1 - 2, y1 + 9)), radius=s(2), fill=STEEL_DARK)


def make_challenge_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # orange-gold burst behind: it's a contest
    pts = []
    import math
    for i in range(16):
        r = 56 if i % 2 == 0 else 40
        a = math.pi * 2 * i / 16 - math.pi / 2
        pts.append((64 + r * math.cos(a), 62 + r * math.sin(a)))
    d.polygon([tuple(s(p)) for p in pts], fill=OUTLINE)
    pts2 = []
    for i in range(16):
        r = 51 if i % 2 == 0 else 36
        a = math.pi * 2 * i / 16 - math.pi / 2
        pts2.append((64 + r * math.cos(a), 62 + r * math.sin(a)))
    d.polygon([tuple(s(p)) for p in pts2], fill=GOLD)
    d.ellipse(s((34, 32, 94, 92)), fill=GOLD_DARK)
    # two crossed clubs
    club(d, 20, 14, 94, 100, +1)
    club(d, 108, 14, 34, 100, -1)
    # ball where they meet
    ball(d, 64, 98, 11)
    finish_clean(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_Challenge.png"))


def make_visitors_icon():
    img = canvas(128)
    d = ImageDraw.Draw(img)
    # putting green
    d.ellipse(s((10, 70, 118, 122)), fill=OUTLINE)
    d.ellipse(s((14, 74, 114, 118)), fill=GREEN)
    d.ellipse(s((24, 80, 96, 110)), fill=GREEN_LIGHT)
    d.ellipse(s((76, 94, 90, 102)), fill=GREEN_DARK)
    # flag
    d.line(s((83, 18, 83, 98)), fill=OUTLINE, width=s(8))
    d.line(s((83, 20, 83, 97)), fill=WHITE, width=s(4))
    d.polygon([tuple(s(p)) for p in [(85, 14), (122, 28), (85, 44)]], fill=OUTLINE)
    d.polygon([tuple(s(p)) for p in [(87, 19), (114, 28), (87, 39)]], fill=RED)
    # arriving golfer: teal figure with a bag, walking in from the left
    d.ellipse(s((22, 14, 46, 38)), fill=OUTLINE)
    d.ellipse(s((26, 18, 42, 34)), fill=(232, 196, 160, 255))
    d.rounded_rectangle(s((20, 36, 48, 74)), radius=s(9), fill=OUTLINE)
    d.rounded_rectangle(s((24, 40, 44, 70)), radius=s(6), fill=TEAL)
    d.rectangle(s((34, 40, 44, 70)), fill=TEAL_DARK)
    # legs mid-stride
    d.line(s((28, 70, 20, 94)), fill=OUTLINE, width=s(11))
    d.line(s((40, 70, 50, 92)), fill=OUTLINE, width=s(11))
    d.line(s((28, 70, 21, 92)), fill=(70, 70, 86, 255), width=s(5))
    d.line(s((40, 70, 49, 90)), fill=(70, 70, 86, 255), width=s(5))
    # golf bag on the back with club heads poking out
    d.rounded_rectangle(s((44, 34, 62, 72)), radius=s(6), fill=OUTLINE)
    d.rounded_rectangle(s((47, 37, 59, 69)), radius=s(4), fill=(196, 120, 60, 255))
    for x in (49, 54, 58):
        d.line(s((x, 36, x + 3, 22)), fill=OUTLINE, width=s(5))
        d.line(s((x, 36, x + 3, 23)), fill=STEEL, width=s(2))
    # motion lines
    for y in (48, 58, 68):
        d.line(s((2, y, 14, y)), fill=OUTLINE, width=s(5))
        d.line(s((3, y, 13, y)), fill=WHITE, width=s(2))
    finish_clean(img, 64, os.path.join(TEX, "UI/Commands/ColonyGolf_Visitors.png"))


def make_all():
    make_challenge_icon()
    make_visitors_icon()


if __name__ == "__main__":
    make_all()
