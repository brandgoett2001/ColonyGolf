"""Data-level simulation of the Golf hedge/tree flow, selection to spawned plant.

No game needed. It loads the REAL vanilla plant defs (tools/fixtures/vanilla_plants_core.json, the
Core 1.6 ThingDef XML for the bushes, oaks and their abstract bases) plus Colony Golf's own plant
defs, resolves XML inheritance, and then walks the same steps the mod does:

  designator species list and default -> pick from the menu -> DesignateSingleCell (order + stored
  species per cell) -> work giver (PlantForOrder -> job.plantDefToSow) -> job driver -> spawned def

For every species a hedge tool can offer it asserts the spawned plant is not a tree by any of the
game's tests (PlantProperties.IsTree = harvestTag Wood or forceIsTree; treeCategory; TreeBase parent)
and that its art is not a tree texture. Run: python3 tools/sim_hedge_flow.py (exit 0 = pass).
The names and the default are read from GolfFoliage.cs, so the C# and this check stay in step.
"""
import glob, json, os, re, sys
import xml.etree.ElementTree as ET

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ok = True
def fail(m):
    global ok; ok = False; print("FAIL:", m)

# ---- load defs (vanilla fixture + this mod) --------------------------------------------------
raw = []
for xml in json.load(open(f"{ROOT}/tools/fixtures/vanilla_plants_core.json")).values():
    raw.append(ET.fromstring(xml))
for f in glob.glob(f"{ROOT}/ColonyGolf/Defs/**/*.xml", recursive=True):
    r = ET.parse(f).getroot()
    if r.tag == "Defs": raw.extend(d for d in r if d.tag == "ThingDef")

by_abs = {d.get("Name"): d for d in raw if d.get("Name")}
def merge(parent, child):
    """XML def inheritance: child nodes replace/extend parent nodes recursively (li lists replace)."""
    out = ET.Element(child.tag, child.attrib)
    kids = {}
    for n in list(parent):
        kids[n.tag] = n
    for n in list(child):
        if n.tag in kids and len(list(n)) and n.tag != "li" and not any(c.tag == "li" for c in n):
            kids[n.tag] = merge(kids[n.tag], n)
        else:
            kids[n.tag] = n
    for n in kids.values(): out.append(n)
    return out
def resolve(d):
    p = d.get("ParentName")
    if p is None: return d, [d.get("Name") or d.findtext("defName")]
    base, chain = resolve(by_abs[p])
    m = merge(base, d)
    m.set("Name", d.get("Name") or "")
    return m, [d.findtext("defName") or d.get("Name")] + chain

defs = {}
for d in raw:
    n = d.findtext("defName")
    if not n: continue
    try: full, chain = resolve(d)
    except KeyError: continue          # a mod building whose vanilla parent isn't in the fixture
    plant = full.find("plant")
    gd = full.find("graphicData")
    defs[n] = {
        "chain": chain,
        "isTree": plant is not None and ((plant.findtext("harvestTag") == "Wood") or (plant.findtext("forceIsTree") or "").lower() == "true"),
        "treeCategory": plant.findtext("treeCategory") if plant is not None else None,
        "tex": gd.findtext("texPath") if gd is not None else None,
        "label": full.findtext("label"),
        "hasPlant": plant is not None,
    }

# ---- read the C# side (names and defaults) ---------------------------------------------------
cs = open(f"{ROOT}/src/ColonyGolf/Source/GolfFoliage.cs").read()
shrub_names = re.findall(r'"([A-Za-z_]+)"', re.search(r"ShrubDefNames =\s*\{(.*?)\};", cs, re.S).group(1))
hedge_plant = re.search(r'HedgePlantName = "(\w+)"', cs).group(1)
default_tree = "Plant_TreeOak"

# ---- model of the mod's flow -----------------------------------------------------------------
def trees():  return sorted(n for n, d in defs.items() if d["hasPlant"] and d["isTree"])
def shrubs(): return [n for n in shrub_names if n in defs and defs[n]["hasPlant"]]   # GetNamedSilentFail

class Map:  # designations by (cell, order def) and the per-cell species dictionary
    def __init__(s): s.orders = {}; s.planned = {}; s.plants = {}
def kind_of(order): return {"ColonyGolf_PlantTree": "Tree", "ColonyGolf_PlantHedge": "Hedge"}.get(order, "Legacy")
def designate(m, cell, order, species):          # DesignateSingleCell
    m.orders.pop(cell, None); m.orders[cell] = order; m.planned[cell] = species
def plant_for_order(m, cell):                    # GolfFoliage.PlantForOrder
    order = m.orders.get(cell)
    if order is None: return None
    stored = m.planned.get(cell); k = kind_of(order)
    if k == "Tree": return stored if stored and defs[stored]["isTree"] else default_tree
    if k == "Hedge": return stored if stored in shrub_names and stored != "ColonyGolf_Hedge" else (hedge_plant if hedge_plant in defs else "Plant_Bush")
    return stored
def work_giver_job(m, cell):                     # JobOnCell: job.plantDefToSow
    p = plant_for_order(m, cell)
    return {"plantDefToSow": p} if p else None
def driver_finish(m, cell, job):                 # JobDriver finish toil -> FinishPlanting
    d = job["plantDefToSow"] or plant_for_order(m, cell)
    m.orders.pop(cell, None); m.planned.pop(cell, None)
    m.plants[cell] = d                           # GenSpawn.Spawn(def)
    return d

def run(order, species, cell=(5, 5)):
    m = Map(); designate(m, cell, order, species)
    job = work_giver_job(m, cell)
    return driver_finish(m, cell, job)

# ---- assertions ------------------------------------------------------------------------------
tree_tex = {defs[n]["tex"] for n in trees()}
if hedge_plant not in defs: fail(f"{hedge_plant} is not defined by the mod's XML")
if shrub_names[0] != hedge_plant: fail("the golf hedge plant should be the first hedge option (and the default)")
if not trees(): fail("no tree defs in the fixture")
if default_tree not in defs: fail("fixture is missing Plant_TreeOak")

hedge_options = shrubs()
if hedge_plant not in hedge_options: fail("hedge menu does not offer the golf hedge")
default_hedge = hedge_options[0]
print("Hedge menu offers:", hedge_options, "| default:", default_hedge)
print("Tree defs known:", len(trees()), "| tree textures:", sorted(t for t in tree_tex if t)[:4], "...")

for sp in hedge_options:
    got = run("ColonyGolf_PlantHedge", sp)
    d = defs[got]
    why = []
    if got != sp: why.append(f"spawned {got}, menu said {sp}")
    if d["isTree"]: why.append("def IsTree")
    if d["treeCategory"] not in (None, "None"): why.append(f"treeCategory {d['treeCategory']}")
    if "TreeBase" in d["chain"] or "DeciduousTreeBase" in d["chain"]: why.append(f"tree parent {d['chain']}")
    if d["tex"] in tree_tex: why.append(f"tree texture {d['tex']}")
    if "Tree" in (d["tex"] or ""): why.append(f"texture path looks like a tree: {d['tex']}")
    print(f"  hedge menu '{sp}' -> spawns {got} (tex {d['tex']}, chain {d['chain']})", "FAIL " + "; ".join(why) if why else "ok")
    if why: fail(f"hedge option {sp}: " + "; ".join(why))

# Default selection with no right-click, a stale/empty stored species, and a tree species forced into a hedge order.
if defs[run("ColonyGolf_PlantHedge", default_hedge)]["isTree"]: fail("default hedge plants a tree")
if defs[run("ColonyGolf_PlantHedge", None)]["isTree"]: fail("hedge order with no stored species plants a tree")
if defs[run("ColonyGolf_PlantHedge", default_tree)]["isTree"]: fail("hedge order with a tree stored must not plant that tree")
if run("ColonyGolf_PlantTree", default_tree) != default_tree: fail("tree tool must plant the chosen tree")
if not defs[run("ColonyGolf_PlantTree", None)]["isTree"]: fail("tree order with nothing stored should fall back to a tree")

# Two cells, tree and hedge, marked in either order: each keeps its own species.
m = Map()
designate(m, (1, 1), "ColonyGolf_PlantHedge", default_hedge); designate(m, (2, 1), "ColonyGolf_PlantTree", default_tree)
designate(m, (3, 1), "ColonyGolf_PlantHedge", "Plant_Bush")
got = {c: driver_finish(m, c, work_giver_job(m, c)) for c in ((3, 1), (1, 1), (2, 1))}
if defs[got[(1, 1)]]["isTree"] or defs[got[(3, 1)]]["isTree"] or not defs[got[(2, 1)]]["isTree"]: fail(f"mixed marking mixed up species: {got}")

# The hedge plant def itself must be a plain, tree-free plant.
h = defs.get(hedge_plant)
if h:
    if h["tex"] in tree_tex or (h["tex"] or "").find("Tree") >= 0: fail("hedge plant art is a tree texture")
    if h["chain"] != [hedge_plant, "PlantBaseNonEdible"]: fail(f"hedge plant inherits an unexpected chain {h['chain']}")
    if not os.path.exists(f"{ROOT}/ColonyGolf/Textures/{h['tex']}.png"): fail(f"hedge art {h['tex']}.png missing")

print("HEDGE FLOW OK" if ok else "HEDGE FLOW FAILED")
sys.exit(0 if ok else 1)
