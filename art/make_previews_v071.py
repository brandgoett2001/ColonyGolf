"""v0.7.1 review images (not shipped): Golf architect tab, and a foliage note
explaining that trees and hedges use vanilla plant defs (no copied art).
Run: python3 art/make_previews_v071.py
"""
import os
from PIL import Image, ImageDraw
from make_previews_v06 import font, OUT
from make_previews_v061 import rr

def golf_tab():
    W, H = 1100, 520
    img = Image.new("RGB", (W, H), (28, 30, 32))
    d = ImageDraw.Draw(img)
    d.text((40, 24), "Architect > Golf  (v0.7.1)", font=font(28, True), fill=(240, 240, 236))
    d.text((40, 64), "A new tab sits next to Recreation. Every golf building and terrain moved here.", font=font(16), fill=(190, 190, 186))
    # Bottom tab bar
    tabs = [("Structure", False), ("Zone", False), ("Production", False), ("Furniture", False),
            ("Recreation", False), ("Golf", True), ("Floors", False), ("Misc", False)]
    x, y = 40, 460
    for name, on in tabs:
        w = int(d.textlength(name, font=font(15, on))) + 24
        rr(d, (x, y, x + w, y + 36), 4, (80, 110, 64) if on else (50, 50, 52), (20, 20, 20), 1)
        d.text((x + 12, y + 8), name, font=font(15, on), fill=(240, 240, 236) if on else (180, 180, 176))
        x += w + 6
    # Items in the tab
    items = [
        "Golf tee", "Golf hole", "Golf cart",
        "Golf terrain (dropdown)", "Golf tree  (vanilla oak, poplar, pine...)",
        "Golf hedge  (vanilla bush, brambles, berry)",
        "Yardage marker", "Ball washer",
        "Golf scoreboard", "Golf bag rack  (now rotatable)",
        "Cancel", "Deconstruct",
    ]
    for i, t in enumerate(items):
        col = i % 3
        row = i // 3
        xx, yy = 50 + col * 340, 110 + row * 72
        rr(d, (xx, yy, xx + 310, yy + 58), 6, (58, 58, 60), (30, 30, 30), 1)
        d.text((xx + 16, yy + 16), t, font=font(16, True), fill=(230, 230, 224))
    img.save(os.path.join(OUT, "v071_golf_tab.png"))
    print("wrote previews/v071_golf_tab.png")

def foliage():
    W, H = 1100, 620
    img = Image.new("RGB", (W, H), (28, 30, 32))
    d = ImageDraw.Draw(img)
    d.text((40, 24), "Trees and hedges use vanilla foliage  (no copied art)", font=font(26, True), fill=(240, 240, 236))
    # Left card: trees
    rr(d, (40, 80, 530, 580), 8, (48, 52, 46), (20, 20, 20), 1)
    d.text((60, 96), "Golf tree", font=font(22, True), fill=(160, 220, 120))
    lines = [
        "Places a real vanilla tree def, for example:",
        "  Plant_TreeOak      Things/Plant/TreeOak",
        "  Plant_TreePoplar   Things/Plant/TreePoplar",
        "  Plant_TreePine     Things/Plant/TreePine",
        "  Plant_TreeBirch    Things/Plant/TreeBirch",
        "  ...plus every other tree the game has",
        "     (teak, palm, willow, maple, bamboo...)",
        "",
        "Graphics, leafless winter art and snow",
        "overlays are the game's own. Nothing is",
        "copied into this mod.",
        "",
        "A grower (Plants 3+) plants an established",
        "tree (growth 100%, 2,000 work). Golf turf",
        "has no fertility, so a sapling would never",
        "mature; this is landscaping, not farming.",
        "",
        "v0.7 clip physics already apply to any",
        "plant with IsTree, including these.",
    ]
    y = 140
    for t in lines:
        d.text((60, y), t, font=font(15), fill=(210, 210, 200))
        y += 22
    # Right card: hedges
    rr(d, (560, 80, 1060, 580), 8, (48, 52, 46), (20, 20, 20), 1)
    d.text((580, 96), "Golf hedge", font=font(22, True), fill=(160, 220, 120))
    lines = [
        "Places a real vanilla shrub def:",
        "  Plant_Bush       Things/Plant/Bush",
        "  Plant_Brambles   Things/Plant/Brambles",
        "  Plant_Berry      Things/Plant/BerryPlant",
        "  Plant_ShrubLow   Things/Plant/ShrubLow",
        "    (whichever of these the game has)",
        "",
        "Leafless path (Bush_Leafless) and snow",
        "come from the vanilla plant, so a hedge",
        "matches the bushes already on the map.",
        "",
        "A grower plants an established bush",
        "(800 work). Low shots still clip at 35%;",
        "rolling balls still stop against it.",
        "No canopy clip (that's for trees).",
        "",
        "Old v0.7 planter-box hedges stay in",
        "existing saves and still clip shots,",
        "but they are no longer buildable.",
    ]
    y = 140
    for t in lines:
        d.text((580, y), t, font=font(15), fill=(210, 210, 200))
        y += 22
    img.save(os.path.join(OUT, "v071_foliage.png"))
    print("wrote previews/v071_foliage.png")

if __name__ == "__main__":
    golf_tab()
    foliage()
