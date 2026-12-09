"""Offline checks for Colony Golf (no game needed):
- every XML file is well-formed
- mod defNames referenced by other defs / by C# [DefOf] exist
- C# class names used in XML exist in the built DLL
- every texPath / icon path has a PNG
"""
import glob, os, re, sys, subprocess
import xml.etree.ElementTree as ET

MOD = "ColonyGolf"
ok = True
def fail(msg):
    global ok; ok = False; print("FAIL:", msg)

defs = {}
for f in glob.glob(f"{MOD}/**/*.xml", recursive=True):
    try:
        root = ET.parse(f).getroot()
    except ET.ParseError as e:
        fail(f"{f}: {e}"); continue
    if root.tag == "Defs":
        for d in root:
            name = d.findtext("defName")
            if name: defs.setdefault(d.tag, set()).add(name)
print("Defs found:", {k: sorted(v) for k, v in defs.items()})

all_mod_names = set().union(*defs.values())
# References from XML to mod defs (anything starting with ColonyGolf_ that isn't an abstract Name).
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    text = open(f).read()
    for ref in set(re.findall(r">(ColonyGolf_[A-Za-z]+)<", text)):
        if ref not in all_mod_names: fail(f"{f}: unknown def reference {ref}")

# C# DefOf fields must match defs of the right type.
src = open("src/ColonyGolf/Source/GolfDefOf.cs").read()
for typ, name in re.findall(r"public static (\w+Def) (ColonyGolf_\w+);", src):
    if name not in defs.get(typ, set()): fail(f"DefOf {typ}.{name} has no matching XML def")

# Classes referenced in XML must be in the DLL.
dll_types = subprocess.run(["strings", f"{MOD}/1.6/Assemblies/ColonyGolf.dll"], capture_output=True, text=True).stdout.split()
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    for cls in re.findall(r"<(?:thingClass|giverClass|driverClass|workerClass)>ColonyGolf\.(\w+)<", open(f).read()):
        if cls not in dll_types: fail(f"{f}: class {cls} not found in DLL")

# Textures.
paths = []
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    paths += re.findall(r"<texPath>([^<]+)<", open(f).read())
paths += re.findall(r'Get\("([^"]+)"\)', src)
paths += re.findall(r'MatFrom\("([^"]+)"', src)
paths += re.findall(r'"(Things/Building/ColonyGolf/[^"]+)"', src)
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    paths += re.findall(r"<texturePath>([^<]+)<", open(f).read())
    paths += re.findall(r"<symbol>([^<]+)<", open(f).read())
# Thoughts referenced by interactions must exist.
_thoughts = set()
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    _thoughts |= set(re.findall(r"<ThoughtDef>\s*<defName>([^<]+)<", open(f).read()))
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    for t in re.findall(r"<(?:initiatorThought|recipientThought)>([^<]+)<", open(f).read()):
        if t not in _thoughts: fail(f"{f}: interaction thought {t} not defined")
# Sounds.
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    for clip in re.findall(r"<clipPath>([^<]+)<", open(f).read()):
        if not any(os.path.exists(f"{MOD}/Sounds/{clip}.{ext}") for ext in ("wav", "ogg")):
            fail(f"missing sound {clip}")
if not os.path.exists(f"{MOD}/LICENSE-Sounds.txt"): fail("missing LICENSE-Sounds.txt")
for p in paths:
    if not os.path.exists(f"{MOD}/Textures/{p}.png"):
        # Graphic_Multi: needs at least _north (east/south fall back; west flips east).
        multi = [f"{MOD}/Textures/{p}_{d}.png" for d in ("north", "east", "south")]
        if not all(os.path.exists(m) for m in multi):
            fail(f"missing texture {p}.png (or {p}_north/_east/_south.png)")
# Storage buildings must use Blueprint_Storage and ship default/fixed settings.
# Otherwise Frame.CompleteConstruction calls StorageSettings.CopyFrom on a null
# frame settings object when a colonist finishes the building (RimWorld 1.7 NRE).
storage_classes = set()
for f in glob.glob("src/ColonyGolf/Source/*.cs"):
    for cls in re.findall(r"class\s+(\w+)\s*:\s*Building_Storage\b", open(f).read()):
        storage_classes.add(cls)
for f in glob.glob(f"{MOD}/Defs/**/*.xml", recursive=True):
    for d in ET.parse(f).getroot():
        if d.tag != "ThingDef":
            continue
        name = d.findtext("defName") or "?"
        cls = (d.findtext("thingClass") or "").split(".")[-1]
        bld = d.find("building")
        is_storage = cls in storage_classes or (bld is not None and (
            bld.find("fixedStorageSettings") is not None or bld.find("defaultStorageSettings") is not None
            or bld.find("storageGroupTag") is not None))
        if not is_storage:
            continue
        if cls not in storage_classes and bld is not None and bld.find("fixedStorageSettings") is None and bld.find("defaultStorageSettings") is None:
            continue
        if bld is None:
            fail(f"{name}: storage building has no <building> block"); continue
        bp = (bld.findtext("blueprintClass") or "").split(".")[-1]
        if bp != "Blueprint_Storage":
            fail(f"{name}: storage building must set <blueprintClass>Blueprint_Storage</blueprintClass> (has {bp or 'none'}) so the frame gets storage settings")
        if bld.find("fixedStorageSettings") is None and bld.find("defaultStorageSettings") is None:
            fail(f"{name}: storage building needs fixedStorageSettings or defaultStorageSettings")

# v1.1 soft integration: Hospitality and Hotels and Recreation must stay optional.
# No Harmony, no compile-time reference to either mod, and no dependency or load order in About.xml.
about = open(f"{MOD}/About/About.xml", encoding="utf-8").read()
for token in ("Orion.Hospitality", "ROBTRG.HotelsAndRecreation", "HotelsAndRecreation"):
    # Mentioning a mod in the description text is fine; declaring it as a dependency or load order is not.
    for tag in ("modDependencies", "loadAfter", "loadBefore", "forceLoadAfter", "forceLoadBefore", "incompatibleWith", "modDependenciesByVersion", "loadAfterByVersion"):
        m = re.search(rf"<{tag}>(.*?)</{tag}>", about, re.S)
        if m and token in m.group(1):
            fail(f"About.xml lists {token} in <{tag}>: guest golf must stay an optional soft integration")
csproj = open("src/ColonyGolf/ColonyGolf.csproj", encoding="utf-8").read()
for bad in ("Harmony", "Hospitality", "RJWHotel", "HotelsAndRecreation"):
    if bad.lower() in csproj.lower():
        fail(f"csproj references {bad}: the mod must compile without it")
for f in glob.glob("src/ColonyGolf/Source/*.cs"):
    text = open(f, encoding="utf-8").read()
    for m in re.finditer(r"^\s*using\s+([\w.]+)\s*;", text, re.M):
        ns = m.group(1)
        if ns.startswith(("HarmonyLib", "Hospitality", "RJWHotel")):
            fail(f"{os.path.basename(f)}: 'using {ns}' is a compile-time reference to another mod")
    if "[HarmonyPatch" in text:
        fail(f"{os.path.basename(f)}: Harmony patch found (v1.1 stays patch-free)")
for dll in ("1.6", "1.7"):
    raw = open(f"{MOD}/{dll}/Assemblies/ColonyGolf.dll", "rb").read()
    for bad in (b"0Harmony", b"Hospitality, Version", b"RJWHotel, Version"):
        if bad in raw:
            fail(f"{dll} DLL has an assembly reference ({bad.decode()}) to another mod")
# The guest job must exist (JobDefOf field check above covers the DefOf side).
if "ColonyGolf_PlayGuest" not in open(f"{MOD}/Defs/JobDefs/Jobs_Golf.xml", encoding="utf-8").read():
    fail("Jobs_Golf.xml has no ColonyGolf_PlayGuest")

# v1.2: the cell-only foliage work giver must not scan things. WorkGiverDef.scanThings defaults
# to true, and the default thing request is Undefined, which makes ListerThings.ThingsMatching throw.
import xml.etree.ElementTree as _ET
_wg = None
for d in _ET.parse(f"{MOD}/Defs/WorkGiverDefs/WorkGivers_Golf.xml").getroot().findall("WorkGiverDef"):
    if d.findtext("defName") == "ColonyGolf_WorkPlantFoliage": _wg = d
if _wg is None:
    fail("ColonyGolf_WorkPlantFoliage def missing")
else:
    if _wg.findtext("scanCells") != "true": fail("ColonyGolf_WorkPlantFoliage should scan cells")
    if _wg.findtext("scanThings") != "false": fail("ColonyGolf_WorkPlantFoliage must set <scanThings>false</scanThings> (v1.2 crash fix)")
_fol = open("src/ColonyGolf/Source/GolfFoliage.cs", encoding="utf-8").read()
for needle in ("ThingRequest.ForGroup(ThingRequestGroup.Nothing)", "PotentialWorkThingsGlobal", "override bool ShouldSkip"):
    if needle not in _fol: fail(f"GolfFoliage.cs is missing the v1.2 safety net: {needle}")

# v1.2: the golf surface extension for other mods must be in both DLLs, and the modder doc's XML must parse.
for dll in ("1.6", "1.7"):
    raw = open(f"{MOD}/{dll}/Assemblies/ColonyGolf.dll", "rb").read()
    if b"GolfSurfaceExtension" not in raw: fail(f"{dll} DLL has no GolfSurfaceExtension")
_doc = "docs/MODDERS.md"
if not os.path.exists(_doc):
    fail("docs/MODDERS.md missing")
else:
    _blocks = re.findall(r"```xml\n(.*?)```", open(_doc, encoding="utf-8").read(), re.S)
    if len(_blocks) < 2: fail("docs/MODDERS.md should have the patch example and the def example")
    for b in _blocks:
        try:
            _root = _ET.fromstring(b)
        except _ET.ParseError as e:
            fail(f"docs/MODDERS.md XML example is not well-formed: {e}"); continue
        if "PatchOperationAddModExtension" in b:
            op = _root.find("Operation")
            if op is None or op.get("Class") != "PatchOperationAddModExtension": fail("docs/MODDERS.md patch example: Operation must be PatchOperationAddModExtension")
            elif op.find("xpath") is None or op.find("value") is None: fail("docs/MODDERS.md patch example: needs <xpath> and <value> as children of Operation")
            elif op.find("value/li") is None or op.find("value/li").get("Class") != "ColonyGolf.GolfSurfaceExtension":
                fail("docs/MODDERS.md patch example: <value> needs <li Class=\"ColonyGolf.GolfSurfaceExtension\">")
_ext = open("src/ColonyGolf/Source/GolfSurfaceExtension.cs", encoding="utf-8").read()
for v in ("Fairway", "Rough", "Bunker", "Water", "LostBall"):
    if not re.search(rf"^\s+{v},", _ext, re.M): fail(f"GolfSurface enum missing {v}")

# v1.2 hedge fix: tree and hedge tools must place their own order, and the plant must come from
# the order's kind, never from a species stored for the other kind.
_fol2 = open("src/ColonyGolf/Source/GolfFoliage.cs", encoding="utf-8").read()
_dd = {d.findtext("defName"): d for d in _ET.parse(f"{MOD}/Defs/DesignationDefs/Designations_Golf.xml").getroot().findall("DesignationDef")}
for _n, _tex in (("ColonyGolf_PlantTree", "Things/Mote/ColonyGolf_PlantFoliage"), ("ColonyGolf_PlantHedge", "Things/Mote/ColonyGolf_PlantHedge")):
    if _n not in _dd: fail(f"designation def {_n} missing")
    elif _dd[_n].findtext("texturePath") != _tex: fail(f"{_n} should use {_tex}")
if not os.path.exists(f"{MOD}/Textures/Things/Mote/ColonyGolf_PlantHedge.png"): fail("hedge order marker texture missing")
_tree_cls = _fol2[_fol2.index("public class Designator_PlantGolfTree"):_fol2.index("public class Designator_PlantGolfHedge")]
_hedge_cls = _fol2[_fol2.index("public class Designator_PlantGolfHedge"):_fol2.index("public class WorkGiver_PlantGolfFoliage")]
if "OrderDef => GolfDefOf.ColonyGolf_PlantTree" not in _tree_cls: fail("Golf tree tool must place ColonyGolf_PlantTree")
if "OrderDef => GolfDefOf.ColonyGolf_PlantHedge" not in _hedge_cls: fail("Golf hedge tool must place ColonyGolf_PlantHedge")
if "SpeciesList() => GolfFoliage.Shrubs()" not in _hedge_cls: fail("Golf hedge tool must list shrubs")
if "new Designation(c, OrderDef)" not in _fol2: fail("DesignateSingleCell must place the tool's own order (OrderDef)")
if "job.plantDefToSow = GolfFoliage.PlantForOrder(cell, pawn.Map)" not in _fol2: fail("JobOnCell must store the plant on the job")
if "case GolfFoliageKind.Hedge:" not in _fol2 or "DefaultShrub()" not in _fol2: fail("PlantForOrder must resolve hedge orders to a shrub")
if "private List<IntVec3> cells" in _fol2 or "private List<ThingDef> plants" in _fol2: fail("foliage species storage should be the dictionary, not parallel lists")
for dll in ("1.6", "1.7"):
    raw = open(f"{MOD}/{dll}/Assemblies/ColonyGolf.dll", "rb").read()
    for _n in ("ColonyGolf_PlantTree", "ColonyGolf_PlantHedge"):
        if _n.encode("ascii") not in raw: fail(f"{dll} DLL has no {_n}")
# v1.2 hedge plant: its own def (never a tree), art present, first/default hedge option, flow simulation passes.
if "ColonyGolf_HedgePlant" not in defs.get("ThingDef", set()): fail("ColonyGolf_HedgePlant plant def missing")
if not os.path.exists(f"{MOD}/Textures/Things/Plant/ColonyGolf_Hedge.png"): fail("hedge plant texture missing")
if 'HedgePlantName = "ColonyGolf_HedgePlant"' not in _fol2 or "GetNamedSilentFail(HedgePlantName)" not in _fol2: fail("DefaultShrub must prefer the golf hedge plant")
if '"ColonyGolf_HedgePlant", "Plant_Bush"' not in _fol2: fail("the golf hedge plant must be the first hedge option")
for dll in ("1.6", "1.7"):
    if "ColonyGolf_HedgePlant".encode("utf-16-le") not in open(f"{MOD}/{dll}/Assemblies/ColonyGolf.dll", "rb").read(): fail(f"{dll} DLL has no ColonyGolf_HedgePlant")
_sim = subprocess.run([sys.executable, "tools/sim_hedge_flow.py"], capture_output=True, text=True)
print(_sim.stdout.strip().splitlines()[-1] if _sim.stdout.strip() else "no sim output")
if _sim.returncode != 0: fail("tools/sim_hedge_flow.py failed:\n" + _sim.stdout + _sim.stderr)
# v1.2 art pass: foliage textures are 64x64 and the art script + credits ship.
from PIL import Image as _Img
for _p in ("Things/Plant/ColonyGolf_Hedge", "Things/Building/ColonyGolf/Hedge", "Things/Mote/ColonyGolf_PlantHedge", "Things/Mote/ColonyGolf_PlantFoliage"):
    _im = _Img.open(f"{MOD}/Textures/{_p}.png")
    if _im.size != (64, 64): fail(f"{_p}.png should be 64x64 (vanilla plant scale), is {_im.size}")
if not os.path.exists("art/make_art_v12.py"): fail("art/make_art_v12.py missing")
if not os.path.exists(f"{MOD}/LICENSE-Art.txt"): fail("ColonyGolf/LICENSE-Art.txt (art credits) missing")
# Dark-disc fix: the order markers must not sit on a dark backing disc, and the hedge plants must not
# carry a baked dark ground shadow. Test: the fraction of the outer ring of the texture (more than
# 24 px from the centre of the 64x64 image) that comes out clearly darker than grass (96,120,64).
# Before the fix the markers scored about 0.42 and the hedges about 0.30; after it 0.02-0.10 and 0.22.
import numpy as _np
_bg = _np.array([96, 120, 64.])
_yy, _xx = _np.mgrid[0:64, 0:64]
_outer = _np.hypot(_xx - 31.5, _yy - 31.5) > 24
for _p, _lim in (("Things/Mote/ColonyGolf_PlantFoliage", 0.15), ("Things/Mote/ColonyGolf_PlantHedge", 0.15), ("Things/Plant/ColonyGolf_Hedge", 0.26), ("Things/Building/ColonyGolf/Hedge", 0.26)):
    _a = _np.array(_Img.open(f"{MOD}/Textures/{_p}.png").convert("RGBA")).astype(float)
    _al = _a[..., 3:4] / 255
    _lum = (_a[..., :3] * _al + _bg * (1 - _al)).mean(axis=2)
    _frac = float(((_lum < _bg.mean() - 12) & _outer).sum()) / float(_outer.sum())
    if _frac > _lim: fail(f"{_p}.png has a dark disc or shadow near its edge (outer darkened fraction {_frac:.2f} > {_lim})")
# Light-halo fix: no pale glow outline around the markers or hedge plants. Test: pixels outside the
# icon's solid core (1 px margin) that come out clearly lighter than grass (92,116,62).
# The build before this fix had 60-69 such pixels on each marker; now there are none.
from PIL import ImageFilter as _IF2
_bg2 = _np.array([92, 116, 62.])
for _p in ("Things/Mote/ColonyGolf_PlantFoliage", "Things/Mote/ColonyGolf_PlantHedge", "Things/Plant/ColonyGolf_Hedge", "Things/Building/ColonyGolf/Hedge"):
    _im = _Img.open(f"{MOD}/Textures/{_p}.png").convert("RGBA")
    _a = _np.array(_im).astype(float)
    _al = _a[..., 3:4] / 255
    _lum = (_a[..., :3] * _al + _bg2 * (1 - _al)).mean(axis=2)
    _core = _np.array(_im.split()[3].point(lambda v: 255 if v > 140 else 0).filter(_IF2.MaxFilter(3))) > 0
    _light = int(((_lum > _bg2.mean() + 22) & ~_core).sum())
    if _light > 10: fail(f"{_p}.png has a light halo/glow outline ({_light} lightened pixels outside the icon)")
    # Transparent pixels must carry a neighbouring colour, not white (mipmaps would bleed a white fringe).
    _zero = _a[..., 3] == 0
    if _zero.sum() and (_a[..., :3][_zero].mean(axis=0) > 200).any(): fail(f"{_p}.png: transparent pixels are white")
# The modders guide ships inside the mod folder (Workshop upload).
if not os.path.exists(f"{MOD}/docs/MODDERS.md"): fail("ColonyGolf/docs/MODDERS.md missing (modders guide should ship with the mod)")
elif open(f"{MOD}/docs/MODDERS.md", "rb").read() != open("docs/MODDERS.md", "rb").read(): fail("ColonyGolf/docs/MODDERS.md differs from docs/MODDERS.md")

for p in ("About/About.xml", "About/Preview.png", "1.6/Assemblies/ColonyGolf.dll", "1.7/Assemblies/ColonyGolf.dll", "LoadFolders.xml"):
    if not os.path.exists(f"{MOD}/{p}"): fail(f"missing {p}")
print("ALL CHECKS PASSED" if ok else "CHECKS FAILED")
sys.exit(0 if ok else 1)
