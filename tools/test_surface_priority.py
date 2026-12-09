"""Offline test for the v1.2 golf-surface priority (mirrors GolfTerrain.LieAt in C#).

There is no game in the build environment, so this checks the decision rules:
  ground: our painted golf terrain > extension on the terrain > vanilla water > plain
  then a spawned thing in the cell with the extension replaces the ground lie
  (several things: lost ball > water > bunker > rough > fairway).
It also checks that the C# source still follows the same order.
Usage: python3 tools/test_surface_priority.py
"""
import os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTED = {
    "ColonyGolf_TeeBox": "tee",
    "ColonyGolf_Fairway": "fairway", "ColonyGolf_Fairway_H": "fairway",
    "ColonyGolf_Fairway_D1": "fairway", "ColonyGolf_Fairway_D2": "fairway",
    "ColonyGolf_Rough": "rough",
    "ColonyGolf_PuttingGreen": "green",
    "ColonyGolf_Bunker": "bunker",
    "ColonyGolf_WaterHazard": "water",
}
SEVERITY = {"lost": 4, "water": 3, "bunker": 2, "rough": 1, "fairway": 0}


def ground_lie(terrain, ext=None, is_water=False):
    if terrain is None:
        return "plain"
    if terrain in PAINTED:
        return PAINTED[terrain]
    if ext is not None:
        return ext
    if is_water:
        return "water"
    return "plain"


def lie_at(terrain, terrain_ext=None, is_water=False, things=()):
    best = None
    for t in things:
        if t is None:
            continue
        if best is None or SEVERITY.get(t, -1) > SEVERITY.get(best, -1):
            best = t
    if best is not None and best in SEVERITY:
        return best
    return ground_lie(terrain, terrain_ext, is_water)


CASES = [
    # (name, kwargs, expected)
    ("plain ground", dict(terrain="Soil"), "plain"),
    ("vanilla water", dict(terrain="WaterDeep", is_water=True), "water"),
    ("painted fairway", dict(terrain="ColonyGolf_Fairway"), "fairway"),
    ("painted bunker", dict(terrain="ColonyGolf_Bunker"), "bunker"),
    ("painted water hazard", dict(terrain="ColonyGolf_WaterHazard"), "water"),
    ("extension on terrain beats vanilla water", dict(terrain="WaterDeep", terrain_ext="rough", is_water=True), "rough"),
    ("extension lost ball on terrain", dict(terrain="Mud", terrain_ext="lost"), "lost"),
    ("our painted terrain beats an extension on it", dict(terrain="ColonyGolf_Fairway", terrain_ext="lost"), "fairway"),
    ("thing lost ball on plain", dict(terrain="Soil", things=["lost"]), "lost"),
    ("thing water on fairway", dict(terrain="ColonyGolf_Fairway", things=["water"]), "water"),
    ("thing fairway on vanilla water", dict(terrain="WaterDeep", is_water=True, things=["fairway"]), "fairway"),
    ("several things: most severe wins", dict(terrain="Soil", things=["fairway", "bunker", "lost", "rough"]), "lost"),
    ("several things: water over bunker", dict(terrain="Soil", things=["bunker", "water"]), "water"),
    ("null thing entries are skipped", dict(terrain="Soil", things=[None, "rough", None]), "rough"),
    ("no terrain def", dict(terrain=None), "plain"),
]

fails = 0
for name, kw, expected in CASES:
    got = lie_at(**kw)
    status = "ok  " if got == expected else "FAIL"
    if got != expected:
        fails += 1
    print(f"{status} {name}: {got} (expected {expected})")

# The C# must follow the same order.
src = open(os.path.join(ROOT, "src/ColonyGolf/Source/GolfTerrain.cs"), encoding="utf-8").read()
lie_at_body = src[src.index("public static GolfLie LieAt"):src.index("public static GolfLie GroundLieAt")]
if lie_at_body.index("TryThingSurface") > lie_at_body.index("GroundLieAt"):
    print("FAIL C#: LieAt should check thing surfaces before the ground"); fails += 1
else:
    print("ok   C#: LieAt checks thing surfaces before the ground")
ground = src[src.index("public static GolfLie GroundLieAt"):src.index("public static bool TryThingSurface")]
order = [ground.index("ColonyGolf_WaterHazard"), ground.index("TryExtensionLie"), ground.index("t.IsWater")]
if order != sorted(order):
    print("FAIL C#: ground order should be painted > extension > IsWater"); fails += 1
else:
    print("ok   C#: ground order is painted > extension > IsWater")

shot = open(os.path.join(ROOT, "src/ColonyGolf/Source/GolfShot.cs"), encoding="utf-8").read()
if "GolfLie.LostBall" not in shot or "r.lostBall = true" not in shot:
    print("FAIL C#: shot code doesn't handle lost-ball surfaces"); fails += 1
else:
    print("ok   C#: shot code handles lost-ball surfaces")

print("ALL SURFACE PRIORITY TESTS PASSED" if fails == 0 else f"{fails} FAILED")
sys.exit(0 if fails == 0 else 1)
