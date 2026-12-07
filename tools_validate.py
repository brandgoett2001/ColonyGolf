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

for p in ("About/About.xml", "About/Preview.png", "1.6/Assemblies/ColonyGolf.dll", "1.7/Assemblies/ColonyGolf.dll", "LoadFolders.xml"):
    if not os.path.exists(f"{MOD}/{p}"): fail(f"missing {p}")
print("ALL CHECKS PASSED" if ok else "CHECKS FAILED")
sys.exit(0 if ok else 1)
