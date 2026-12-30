"""Turns the landings, the cabin and their baked light into Unity assets.

    python3 wypiek.py 0 1 2 3 4 5 6 7 K     first, only after a change of geometry or lamps
    python3 eksport.py                      models, light, materials and Winda.unity
    python3 eksport.py swiatlo scena        only the chosen steps
    python3 eksport.py modele K 3           only the chosen rooms

Everything is written to Horror/Assets/Korytarze. In the scene the script owns objects with
ids from 910000000 up. It removes them first, so it can be run again and again.
"""
import hashlib
import json
import re
import sys
from pathlib import Path
import bpy
import cv2
import numpy as np
import xxhash
import kabina, pietra, scena, wypiek
from klocki import FACING, Mesh, turn
from materialy import MATERIALS, names

ASSETS = scena.HERE.parents[1] / "Horror/Assets"
OUT = ASSETS / "Korytarze"
SCENE = ASSETS / "Scenes/Winda.unity"
PLAN = scena.CACHE / "plan.json"
FIRST = 910000000
ROOMS = ["K"] + list(range(8))
CANVAS = {"Obraz_" + k for k in ("portret", "brzozy", "jelen_pion", "kwiaty", "hotel", "jelen", "jezioro", "morze", "miasto", "tramwaj")}
TITLES = dict(portret="Portret", brzozy="Brzozy", jelen="Jeleń", jelen_pion="Jeleń", kwiaty="Kwiaty", jezioro="Jezioro", morze="Morze",
              miasto="Miasto", tramwaj="Tramwaj", hotel="Hotel", palac="Pałac", ksiezyc="Księżyc", most="Most")
GLASS = (.300, .124)     # lit part of the indicator above the door
END = {0: 7.45, 1: 13.4, 2: 8.7, 3: 9.3, 4: 14.6, 5: 9.6, 6: 8.9, 7: 11.2}
# Where the visitor from event 29 stands: (x, z), from the far end to the door.
PATH = {
    0: [(.35, 6.75), (-1.05, 5.95), (-.62, 4.55), (-.10, 3.05), (0, 1.98)],
    1: [(0, 12.35), (.05, 9.1), (-.05, 6.3), (0, 3.7), (0, 1.98)],
    2: [(0, 8.25), (.10, 6.5), (-.05, 4.8), (0, 3.3), (0, 1.98)],
    3: [(-.62, 8.55), (-.10, 7.3), (.05, 5.5), (0, 3.5), (0, 1.98)],
    4: [(0, 13.6), (.05, 9.9), (-.10, 6.6), (0, 3.8), (0, 1.98)],
    5: [(0, 9.1), (.05, 7.1), (-.05, 5.2), (0, 3.4), (0, 1.98)],
    6: [(0, 8.45), (.05, 6.8), (0, 5.0), (0, 3.4), (0, 1.98)],
    7: [(.24, 10.1), (.05, 8.0), (-.05, 5.8), (0, 3.6), (0, 1.98)],
}


# ---------------------------------------------------------------------------
# asset files
def guid(path):
    return hashlib.md5(("hotel/" + str(path)).encode()).hexdigest()


def asset(path):
    return guid(Path(path).resolve().relative_to(ASSETS.resolve()))


def known(path):
    """GUID of a file that came to the project another way."""
    return re.search(r"guid: (\w+)", Path(str(path) + ".meta").read_text())[1]


def meta(path, body):
    path = Path(path)
    path.with_name(path.name + ".meta").write_text(f"fileFormatVersion: 2\nguid: {asset(path)}\n{body}  userData:\n  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8")


def folder(path):
    path.mkdir(parents=True, exist_ok=True)
    meta(path, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n")


def picture_meta(path, srgb=True, mips=True, repeat=(0, 0), aniso=8, compression=2, size=2048, extra=""):
    meta(path, f"""TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: {int(mips)}
    sRGBTexture: {int(srgb)}
  isReadable: 0
{extra}  textureFormat: 1
  maxTextureSize: {size}
  textureSettings:
    serializedVersion: 2
    filterMode: {2 if mips else 1}
    aniso: {aniso}
    mipBias: 0
    wrapU: {repeat[0]}
    wrapV: {repeat[1]}
    wrapW: 0
  nPOTScale: 0
  compressionQuality: 90
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {size}
    textureFormat: -1
    textureCompression: {compression}
    compressionQuality: 90
    overridden: 0
""")


def model_meta(path):
    meta(path, """ModelImporter:
  serializedVersion: 22200
  internalIDToNameTable: []
  externalObjects: {}
  materials:
    materialImportMode: 0
  animations:
    legacyGenerateAnimations: 4
    importConstraints: 0
    clipAnimations: []
    isReadable: 0
  meshes:
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    importVisibility: 0
    importBlendShapes: 0
    importCameras: 0
    importLights: 0
    fileIdsGeneration: 2
    swapUVChannels: 0
    generateSecondaryUV: 0
    useFileUnits: 1
    keepQuads: 0
    weldVertices: 1
    bakeAxisConversion: 0
    preserveHierarchy: 1
    indexFormat: 0
    useFileScale: 1
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 2
    normalCalculationMode: 4
  importAnimation: 0
  animationType: 0
""")


def code_meta(path, kind):
    if not Path(str(path) + ".meta").exists():
        body = {"cs": "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n",
                "shader": "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n",
                "cginc": "ShaderIncludeImporter:\n  externalObjects: {}\n"}[kind]
        meta(path, body)


# ---------------------------------------------------------------------------
# light
def tone_range(x, low, high):
    return float(np.clip(np.percentile(x, 99.8), low, high))


def store(img, path, peak, power):
    """Eight bits with the steps moved to the dark end. The shader raises it back."""
    x = np.clip(img / peak, 0, 1) ** (1 / power) * 255
    x += np.random.default_rng(7).uniform(-.5, .5, x.shape[:2])[..., None]
    cv2.imwrite(str(path), np.clip(x + .5, 0, 255).astype(np.uint8)[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 94, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])


def light(n):
    folder(OUT / "Swiatlo")
    prefix = "Kabina" if n == "K" else f"Pietro{n}"
    ranges = []
    for kind, power, limits in (("lampy", 3, (1.2, 5.)), ("reszta", 3, (.4, 3.)), ("odbicie_lampy", 2, (1., 4.)), ("odbicie_reszta", 2, (.3, 2.))):
        src = wypiek.OUT / f"{n}_{kind}.npy"
        if not src.exists():
            ranges.append(1.)
            continue
        img = np.maximum(np.load(src).astype(np.float32), 0)
        peak = tone_range(img, *limits)
        dst = OUT / "Swiatlo" / f"{prefix}_{kind.title()}.jpg"
        store(img, dst, peak, power)
        mirror = "odbicie" in kind
        picture_meta(dst, srgb=False, mips=mirror, repeat=(0, 1) if mirror else (1, 1), aniso=1)
        ranges.append(round(peak, 4))
    return ranges


# ---------------------------------------------------------------------------
# geometry
def weld(tri):
    """Shared corners, so that the file stays small."""
    v, i = np.unique(np.round(tri.reshape(-1, 3), 5), axis=0, return_inverse=True)
    return v, i.reshape(-1, 3)


def fbx_mesh(name, a, pick, uv1, glow=False):
    """Unity axes in, one Blender object out. Its importer mirrors x back."""
    v, tri = weld(a["pos"][pick])
    good = (tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2])
    idx = np.nonzero(pick)[0][good]; tri = tri[good][:, ::-1]
    n = len(tri)
    me = bpy.data.meshes.new(name)
    me.vertices.add(len(v)); me.vertices.foreach_set("co", scena.b(v).ravel())
    me.loops.add(3 * n); me.loops.foreach_set("vertex_index", tri.ravel().astype(np.int32))
    me.polygons.add(n); me.polygons.foreach_set("loop_start", np.arange(0, 3 * n, 3))
    me.uv_layers.new(name="UV0").data.foreach_set("uv", a["uv"][idx][:, ::-1].ravel())
    me.uv_layers.new(name="UV1").data.foreach_set("uv", uv1[idx][:, ::-1].ravel())
    if glow:
        c = np.ones((3 * n, 4)); c[:, :3] = np.repeat(a["glow"][idx], 3, 0)
        me.color_attributes.new("Glow", "FLOAT_COLOR", "CORNER").data.foreach_set("color", c.ravel())
    me.update()
    me.normals_split_custom_set(scena.b(a["normal"][idx][:, ::-1]).reshape(-1, 3))
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)


def quat(m):
    """Rotation matrix -> (x, y, z, w)."""
    m = np.asarray(m, float)
    w = np.sqrt(max(0, 1 + m[0, 0] + m[1, 1] + m[2, 2])) / 2
    if w > 1e-3:
        return [(m[2, 1] - m[1, 2]) / (4 * w), (m[0, 2] - m[2, 0]) / (4 * w), (m[1, 0] - m[0, 1]) / (4 * w), w]
    x = np.sqrt(max(0, 1 + m[0, 0] - m[1, 1] - m[2, 2])) / 2; y = np.sqrt(max(0, 1 - m[0, 0] + m[1, 1] - m[2, 2])) / 2; z = np.sqrt(max(0, 1 - m[0, 0] - m[1, 1] + m[2, 2])) / 2
    return [x, y * (1 if m[0, 1] + m[1, 0] >= 0 else -1), z * (1 if m[0, 2] + m[2, 0] >= 0 else -1), w]


def surfaces(prefix, floor, a, uv1):
    """One mesh per material."""
    table = names(floor)
    mats = np.array([table[m] for m in a["mat"]])
    out = []
    for m in sorted(set(mats)):
        name = f"{prefix}_{m}"
        fbx_mesh(name, a, mats == m, uv1, glow=bool(MATERIALS[m].get("emission")))
        out.append(dict(name=m, mesh=name, material=m))
    return out


def halos(l, prefix):
    """Quads for Hotel/Poswiata: uv1.x holds their size."""
    spots = []
    for d in l.lamps:
        x, y, z = d["pos"]
        if x < -2.9 and l.floor == 3:
            continue
        size = 1.5 if "size" in d else 1.05 if d["radius"] > .09 else .42 if l.floor == 0 and y > 2.2 else .74
        spots.append(((x, y, z), size, (1, 0, 0) if d["group"] == "near" else (0, 1, 0)))
    for d in l.rest:
        if d.get("shade"):
            spots.append((d["pos"], .55, (0, 0, 1)))
    pos, uv, uv1, glow = [], [], [], []
    for (x, y, z), s, g in spots:
        q = [(x - s / 2, y - s / 2, z), (x - s / 2, y + s / 2, z), (x + s / 2, y + s / 2, z), (x + s / 2, y - s / 2, z)]; t = [(0, 0), (0, 1), (1, 1), (1, 0)]
        for c in ((0, 1, 2), (0, 2, 3)):
            pos.append([q[i] for i in c]); uv.append([t[i] for i in c]); uv1.append([(s, 0)] * 3); glow.append(g)
    a = dict(pos=np.array(pos), uv=np.array(uv, float), normal=np.tile((0., 0, -1), (len(pos), 3, 1)), glow=np.array(glow, float))
    name = f"{prefix}_Poswiata"
    fbx_mesh(name, a, np.ones(len(pos), bool), np.array(uv1, float), glow=True)
    return dict(name="Poświata", mesh=name, material="PoswiataZimna" if l.floor == 6 else "Poswiata")


def outage(l):
    """Edges of darkness that switch the lamps off one after another, from the far end."""
    z = sorted({round(d["pos"][2], 2) for d in l.lamps if not (l.floor == 3 and d["pos"][0] < -2.9)}, reverse=True)
    groups = [[z[0]]]
    for v in z[1:]:
        if groups[-1][0] - v < .95: groups[-1].append(v)
        else: groups.append([v])
    out = []
    for g, nxt in zip(groups, groups[1:] + [None]):
        width = 1.6 if nxt is None else float(np.clip((g[-1] - nxt[0]) * 1.1, .8, 2.2))
        out.append((round(g[-1] - width / 2 - .06, 3), round(width, 3)))
    out[-1] = (-6., 1.)
    return out


def export(name):
    folder(OUT / "Modele")
    path = OUT / "Modele" / f"{name}.fbx"
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=False, object_types={"MESH"}, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS",
                             bake_space_transform=True, use_mesh_modifiers=False, mesh_smooth_type="OFF", colors_type="LINEAR", bake_anim=False, path_mode="STRIP")
    model_meta(path)


def begin():
    scena.reset()
    bpy.ops.preferences.addon_enable(module="io_scene_fbx")


def landing(n):
    begin()
    l = pietra.build(n)
    prefix = f"P{n}"
    uv = np.load(wypiek.OUT / f"{n}_uv.npy")
    shell = l.m.arrays()
    at = len(shell["pos"])
    room = dict(shell=surfaces(prefix, n, shell, uv[:at]), pictures=[])
    for k, p in enumerate(l.pictures, 1):
        local = p["mesh"].arrays(); c = len(local["pos"])
        rot = FACING[p["rot"]] @ turn(p["tilt"], "z")
        # The frame hangs on its hook.
        moved = dict(local, pos=local["pos"] - (0, p["hook"], 0))
        room["pictures"].append(dict(title=TITLES[p["key"]], parts=surfaces(f"{prefix}_Obraz{k}", n, moved, uv[at:at + c]), alive=bool(p["alive"]), mirror=p["view"] == "mirror",
                                     pos=(np.array(p["at"], float) + rot @ (0, p["hook"], 0)).tolist(), rot=quat(rot), size=list(p["size"])))
        at += c
    assert at == len(uv), (n, at, len(uv))
    room["halo"] = halos(l, prefix)
    room["outage"] = outage(l); room["path"] = PATH[n]
    x0, x1 = (-3.30, 2.55) if n == 0 else (-pietra.A, pietra.A)
    room.update(probe=list(l.probe), low=[x0, 0, 1.41], high=[x1, pietra.HC, END[n]])
    export(f"Pietro{n}")
    return room


def cabin():
    begin()
    uv, at = np.load(wypiek.OUT / "K_uv.npy"), 0
    room = dict(parts={})
    for name, (m, pos, rot) in kabina.build().items():
        a = m.arrays(); c = len(a["pos"])
        room["parts"][name] = dict(surfaces=surfaces(f"K_{name}", "K", a, uv[at:at + c]), pos=list(map(float, pos)), rot=quat(FACING[rot] if rot else np.eye(3)))
        at += c
    assert at == len(uv), (at, len(uv))
    room.update(probe=[0, 1.45, -.15], low=[-kabina.XW, 0, kabina.ZB], high=[kabina.XW, kabina.TOP, 1.27])
    export("Kabina")
    return room


# ---------------------------------------------------------------------------
# materials
def yaml_material(name, shader, textures, floats, colors, keywords=(), queue=-1, where=None):
    shader = shader if isinstance(shader, Path) else OUT / "Shadery" / (shader + ".shader")
    env = "".join(f"    - {k}:\n        m_Texture: {{fileID: 2800000, guid: {g}, type: 3}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n" for k, g in textures.items())
    fl = "\n" * bool(floats) + "".join(f"    - {k}: {v:g}\n" for k, v in floats.items())
    co = "\n" * bool(colors) + "".join(f"    - {k}: {{r: {v[0]:g}, g: {v[1]:g}, b: {v[2]:g}, a: {v[3] if len(v) > 3 else 1:g}}}\n" for k, v in colors.items())
    kw = "  m_ValidKeywords: []\n" if not keywords else "  m_ValidKeywords:\n" + "".join(f"  - {k}\n" for k in keywords)
    path = (where or OUT / "Materialy") / f"{name}.mat"
    path.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_Shader: {{fileID: 4800000, guid: {asset(shader)}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
{kw}  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: {queue}
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:{' []' if not textures else chr(10) + env.rstrip(chr(10))}
    m_Ints: []
    m_Floats:{fl or " []" + chr(10)}    m_Colors:{co or " []" + chr(10)}  m_BuildTextureStacks: []
""", encoding="utf-8")
    meta(path, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n")


def materials():
    for d in (OUT, OUT / "Materialy", OUT / "Shadery", OUT / "Tekstury"):
        folder(d)
    for f in (OUT / "Shadery").glob("*.shader"): code_meta(f, "shader")
    for f in (OUT / "Shadery").glob("*.cginc"): code_meta(f, "cginc")
    masks = {m["tex"] for m in MATERIALS.values() if m["mask"]}
    data = masks | {m["normal"] for m in MATERIALS.values() if m.get("normal")} | {"Cyfry"}
    tiled = {m["tex"] for m in MATERIALS.values() if m["tile"]} | {m["normal"] for m in MATERIALS.values() if m.get("normal")}
    for f in sorted((OUT / "Tekstury").glob("*.jpg")):
        wrap = 0 if f.stem in tiled else 1
        picture_meta(f, srgb=f.stem not in data, repeat=(wrap, wrap))
    tex = lambda name: asset(OUT / "Tekstury" / f"{name}.jpg")
    white = (1., 1., 1.)
    for name, m in MATERIALS.items():
        if name in CANVAS:
            yaml_material(name, "Obraz", {"_MainTex": tex(m["tex"])}, {"_Smooth": m["smooth"], "_Frame": 0, "_Next": 0, "_Alive": 0}, {"_Color": white})
            continue
        if name == "Przycisk":
            yaml_material(name, "Przycisk", {"_MainTex": tex("Cyfry")}, {"_Glow": 0}, {"_Ink": (.93, .89, .78), "_Lit": (1, .80, .40), "_Body": (.105, .092, .085)})
            continue
        tile = m["tile"] or (1, 1)
        textures = {"_MainTex": tex(m["tex"])}
        keys = []
        if m["mask"]: keys.append("_PATTERN")
        if m.get("normal"): keys.append("_RELIEF"); textures["_BumpMap"] = tex(m["normal"])
        yaml_material(name, "Wnetrze", textures,
                      {"_Pattern": int(m["mask"]), "_Relief": int(bool(m.get("normal"))), "_Smooth": m["smooth"], "_Metal": m["metal"], "_Emission": m.get("emission", 0), "_Cull": 0 if m.get("two_sided") else 2},
                      {"_Color": m["color"], "_Color2": m.get("color2", white), "_Color3": m.get("color3", (0, 0, 0)), "_EmissionColor": white, "_Tile": (1 / tile[0], 1 / tile[1], 0, 0)}, keys)
    yaml_material("Wskaznik", "Wskaznik", {"_MainTex": tex("Cyfry")}, {"_Digit": 0, "_Direction": 0, "_Glow": 1, "_Wide": GLASS[0] / GLASS[1]}, {"_Lit": (1., .62, .22)})
    yaml_material("Poswiata", "Poswiata", {}, {"_Strength": .30}, {"_Color": (1., .78, .50)}, queue=3000)
    yaml_material("PoswiataZimna", "Poswiata", {}, {"_Strength": .20}, {"_Color": (.80, .92, 1.)}, queue=3000)


def resources():
    """Files that the game loads by name: the menu and the visitor from test 29."""
    menu, hall = ASSETS / "Resources/Menu", ASSETS / "Resources/Korytarz"
    folder(menu); folder(hall)
    for f in list(menu.glob("*.shader")) + list(hall.glob("*.shader")): code_meta(f, "shader")
    for name in ("Tytul.png", "Tytul_Swiatlo.png", "Przyciski.png", "Skrzydlo.jpg"):
        picture_meta(menu / name, repeat=(1, 1), aniso=1, compression=0, extra="  alphaUsage: 1\n  alphaIsTransparency: 1\n")
    meta(menu / "Jost.ttf", "TrueTypeFontImporter:\n  externalObjects: {}\n  serializedVersion: 4\n  fontSize: 32\n  forceTextureCase: -2\n  characterSpacing: 0\n  characterPadding: 1\n"
         "  includeFontData: 1\n  fontNames:\n  - Jost\n  fallbackFontReferences: []\n  customCharacters:\n  fontRenderingMode: 0\n  ascentCalculationMode: 1\n"
         "  useLegacyBoundsCalculation: 0\n  shouldRoundAdvanceValue: 1\n")
    meta(menu / "Jost-LICENSE.txt", "TextScriptImporter:\n  externalObjects: {}\n")
    yaml_material("Oczy", "Poswiata", {}, {"_Strength": .85}, {"_Color": (1., .55, .18)}, queue=3000, where=hall)
    yaml_material("Zjawa", hall / "Zjawa.shader", {"_MainTex": known(ASSETS / "Resources/Porter/Porter.jpg")}, {"_Eyes": 1, "_Lean": 0}, {}, where=hall)


# ---------------------------------------------------------------------------
# scene
def mesh_id(name):
    """Unity names the parts of a model with this hash (fileIdsGeneration 2)."""
    v = xxhash.xxh64(f"Type:Mesh->{name}0".encode()).intdigest()
    return v - (1 << 64) if v >> 63 else v


NONE = "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n"
num = lambda v: f"{round(float(v), 6) + 0.:g}" if abs(float(v)) > 1e-7 else "0"
vec = lambda v: "{" + ", ".join(f"{k}: {num(x)}" for k, x in zip("xyzw", v)) + "}"


class SceneFile:
    def __init__(self, path):
        text = path.read_text(encoding="utf-8")
        cut = text.index("--- !u!")
        self.path, self.head = path, text[:cut]
        self.docs = {}
        for m in re.finditer(r"^--- !u!(\d+) &(-?\d+)[^\n]*\n(?:.*\n)*?(?=--- !u!|\Z)", text[cut:], re.M):
            self.docs[int(m[2])] = [int(m[1]), m[0]]
        self.next = FIRST
        for i in [i for i in self.docs if FIRST <= i < FIRST + 10000000]:
            del self.docs[i]
        for d in self.docs.values():
            d[1] = re.sub(r"^  - (?:component: )?\{fileID: 91\d{7}\}\n", "", d[1], flags=re.M)
            d[1] = re.sub(r"^  m_Children:\n(?!  - )", "  m_Children: []\n", d[1], flags=re.M)

    # reading
    def field(self, i, key):
        m = re.search(rf"^  {key}: (.*)$", self.docs[i][1], re.M)
        return m[1] if m else None

    def ref(self, i, key):
        return int(re.search(r"fileID: (-?\d+)", self.field(i, key))[1])

    def name(self, tr):
        return json.loads(self.field(self.ref(tr, "m_GameObject"), "m_Name")) if self.field(self.ref(tr, "m_GameObject"), "m_Name").startswith('"') else self.field(self.ref(tr, "m_GameObject"), "m_Name")

    def children(self, tr):
        m = re.search(r"^  m_Children:\n((?:  - \{fileID: -?\d+\}\n)*)", self.docs[tr][1], re.M)
        return [int(x) for x in re.findall(r"fileID: (-?\d+)", m[1])] if m else []

    def find(self, path):
        """Transform by names from the root of the scene."""
        now = [i for i, (t, _) in self.docs.items() if t == 4 and self.ref(i, "m_Father") == 0]
        for part in path.split("/"):
            hit = [i for i in now if self.name(i) == part]
            assert len(hit) == 1, (path, part, len(hit))
            now = self.children(hit[0])
        return hit[0]

    def components(self, tr):
        go = self.ref(tr, "m_GameObject")
        return go, [int(x) for x in re.findall(r"component: \{fileID: (-?\d+)\}", self.docs[go][1])]

    def component(self, tr, kind):
        return next((i for i in self.components(tr)[1] if self.docs[i][0] == kind), None)

    # writing
    def edit(self, i, pattern, value):
        new, n = re.subn(pattern, lambda m: value, self.docs[i][1], count=1, flags=re.M)
        assert n == 1, (i, pattern)
        self.docs[i][1] = new

    def set_children(self, tr, ids):
        body = "  m_Children: []\n" if not ids else "  m_Children:\n" + "".join(f"  - {{fileID: {i}}}\n" for i in ids)
        self.edit(tr, r"^  m_Children:(?: \[\])?\n(?:  - \{fileID: -?\d+\}\n)*", body)

    def delete(self, tr):
        """The object with everything below it."""
        for c in self.children(tr): self.delete(c)
        go, comps = self.components(tr)
        parent = self.ref(tr, "m_Father")
        for i in comps + [go]: del self.docs[i]
        if parent in self.docs:
            self.set_children(parent, [c for c in self.children(parent) if c != tr])

    def drop(self, tr, kind):
        """Remove one component."""
        i = self.component(tr, kind)
        if i is None: return
        go, _ = self.components(tr)
        self.edit(go, rf"^  - component: \{{fileID: {i}\}}\n", "")
        del self.docs[i]

    def place(self, tr, pos=None, rot=None, scale=None):
        if pos is not None: self.edit(tr, r"^  m_LocalPosition: .*$", f"  m_LocalPosition: {vec(pos)}")
        if rot is not None: self.edit(tr, r"^  m_LocalRotation: .*$", f"  m_LocalRotation: {vec(rot)}")
        if scale is not None: self.edit(tr, r"^  m_LocalScale: .*$", f"  m_LocalScale: {vec(scale)}")

    def paint(self, renderer, material):
        self.edit(renderer, r"^  - \{fileID: 2100000, guid: \w+, type: 2\}$", f"  - {{fileID: 2100000, guid: {asset(OUT / 'Materialy' / (material + '.mat'))}, type: 2}}")

    def new(self, kind, text):
        i = self.next; self.next += 1
        self.docs[i] = [kind, f"--- !u!{kind} &{i}\n{text}"]
        return i

    def mesh(self, go, model, mesh, material):
        f = self.new(33, f"MeshFilter:\n{NONE}  m_GameObject: {{fileID: {go}}}\n  m_Mesh: {{fileID: {mesh_id(mesh)}, guid: {asset(OUT / 'Modele' / (model + '.fbx'))}, type: 3}}\n")
        r = self.new(23, f"""MeshRenderer:
{NONE}  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 0
  m_DynamicOccludee: 1
  m_MotionVectors: 2
  m_LightProbeUsage: 0
  m_ReflectionProbeUsage: 0
  m_RenderingLayerMask: 1
  m_Materials:
  - {{fileID: 2100000, guid: {asset(OUT / 'Materialy' / (material + '.mat'))}, type: 2}}
  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_LightmapParameters: {{fileID: 0}}
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: 0
""")
        return f, r

    def attach(self, go, comps):
        """Add components to an existing object."""
        m = re.search(r"^  m_Component:\n(?:  - component: \{fileID: -?\d+\}\n)*", self.docs[go][1], re.M)
        self.docs[go][1] = self.docs[go][1].replace(m[0], m[0] + "".join(f"  - component: {{fileID: {c}}}\n" for c in comps))

    def object(self, parent, name, pos=(0, 0, 0), rot=(0, 0, 0, 1), part=None, model=None):
        """New child. Returns (transform, renderer)."""
        go = self.new(1, ""); tr = self.new(4, "")
        comps, renderer = [tr], None
        if part:
            f, renderer = self.mesh(go, model, part["mesh"], part["material"]); comps += [f, renderer]
        self.docs[go][1] = f"--- !u!1 &{go}\nGameObject:\n{NONE}  serializedVersion: 6\n  m_Component:\n" + "".join(f"  - component: {{fileID: {c}}}\n" for c in comps) + \
            f"  m_Layer: 0\n  m_Name: {json.dumps(name, ensure_ascii=False)}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n"
        self.docs[tr][1] = f"--- !u!4 &{tr}\nTransform:\n{NONE}  m_GameObject: {{fileID: {go}}}\n  serializedVersion: 2\n  m_LocalRotation: {vec(rot)}\n  m_LocalPosition: {vec(pos)}\n" + \
            f"  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {{fileID: {parent}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n"
        self.set_children(parent, self.children(parent) + [tr])
        return tr, renderer

    def script(self, tr, code, fields):
        go, _ = self.components(tr)
        i = self.new(114, f"MonoBehaviour:\n{NONE}  m_GameObject: {{fileID: {go}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {asset(ASSETS / 'Code' / (code + '.cs'))}, type: 3}}\n  m_Name:\n  m_EditorClassIdentifier:\n{fields}")
        self.attach(go, [i])
        return i

    def save(self):
        ids = set(self.docs)
        for i, (_, t) in self.docs.items():
            for m in re.finditer(r"\{fileID: (-?\d+)\}", t):
                assert int(m[1]) == 0 or int(m[1]) in ids, (i, m[1], t[:200])
        self.path.write_text(self.head + "".join(t for _, t in self.docs.values()), encoding="utf-8")


def picture_ref(prefix, kind):
    path = OUT / "Swiatlo" / f"{prefix}_{kind}.jpg"
    return f"{{fileID: 2800000, guid: {asset(path)}, type: 3}}" if path.exists() else "{fileID: 0}"


def baked_room(s, tr, prefix, room, inside):
    v = lambda p: vec(p)
    return s.script(tr, "BakedRoom", f"  lamps: {picture_ref(prefix, 'Lampy')}\n  rest: {picture_ref(prefix, 'Reszta')}\n  lampReflection: {picture_ref(prefix, 'Odbicie_Lampy')}\n"
                    f"  restReflection: {picture_ref(prefix, 'Odbicie_Reszta')}\n  range: {vec(room['range'])}\n  probe: {v(room['probe'])}\n  boxMin: {v(room['low'])}\n  boxMax: {v(room['high'])}\n"
                    f"  exposure: 1.7\n  inCabin: {int(inside)}\n")


def scene(plan):
    s = SceneFile(SCENE)
    halls = []
    roots = {int(s.name(t).split()[0]): t for t in s.children(s.find("Piętra"))}
    for n in range(8):
        room = plan[str(n)]
        hall = next(c for c in s.children(roots[n]) if s.name(c) == "Korytarz")
        for c in s.children(hall):
            if s.name(c) != "Światło": s.delete(c)
        lights = [s.component(c, 108) for c in s.children(hall)]
        model = f"Pietro{n}"
        inside, _ = s.object(hall, "Wystrój")
        for p in room["shell"]: s.object(inside, p["name"], part=p, model=model)
        wall, _ = s.object(hall, "Obrazy")
        frames = ""
        for p in room["pictures"]:
            tr, _ = s.object(wall, p["title"], p["pos"], p["rot"])
            for q in p["parts"]:
                _, r = s.object(tr, "Płótno" if q["material"] in CANVAS else q["name"], part=q, model=model)
                if q["material"] in CANVAS:
                    frames += f"  - frame: {{fileID: {tr}}}\n    canvas: {{fileID: {r}}}\n    inMirror: {int(p['mirror'])}\n"
        s.object(hall, "Poświata", part=room["halo"], model=model)
        baked_room(s, hall, model, room, False)
        halls.append(s.script(hall, "Corridor", f"  paintings:{' []' if not frames else ''}\n{frames}  lights:\n" + "".join(f"  - {{fileID: {i}}}\n" for i in lights) +
                              "  outage:\n" + "".join(f"  - {vec(v)}\n" for v in room["outage"]) + "  path:\n" + "".join(f"  - {vec(v)}\n" for v in room["path"])))

    room = plan["K"]; parts = room["parts"]; model = "Kabina"
    root = s.find("Winda/Kabina")
    get = lambda path: s.find("Winda/Kabina/" + path)
    def fill(tr, *part_names):
        for k in part_names:
            for p in parts[k]["surfaces"]: s.object(tr, p["name"], part=p, model=model)
    inside = get("Wnętrze")
    for c in s.children(inside):
        if s.name(c) not in ("Światło", "Plafon"): s.delete(c)
    lamp = get("Wnętrze/Plafon")
    s.place(lamp, (0, 0, 0), scale=(1, 1, 1))
    for kind in (33, 23): s.drop(lamp, kind)
    s.attach(s.ref(lamp, "m_GameObject"), s.mesh(s.ref(lamp, "m_GameObject"), model, parts["Lampa"]["surfaces"][0]["mesh"], "Pryzmat"))
    fill(s.object(inside, "Wystrój")[0], "Wnetrze")
    front = get("Wejście")
    for c in s.children(front):
        if s.name(c) != "Piętro": s.delete(c)
    s.place(get("Wejście/Piętro"), (0, 2.325, 1.0855), scale=(*GLASS, 1))
    s.paint(s.component(get("Wejście/Piętro"), 23), "Wskaznik")
    fill(s.object(front, "Wystrój", (.22, 0, 0))[0], "Wejscie")
    board = get("Panel pięter")
    s.place(board, parts["Panel"]["pos"])
    for c in s.children(board):
        if s.name(c) == "Płyta": s.delete(c)
    fill(s.object(board, "Tablica")[0], "Panel")
    for n in range(8):
        b = get(f"Panel pięter/Przycisk {n}")
        s.place(b, np.subtract(parts[f"Przycisk{n}"]["pos"], parts["Panel"]["pos"]))
        key, face = get(f"Panel pięter/Przycisk {n}/Klawisz"), get(f"Panel pięter/Przycisk {n}/Cyfra {n}")
        for kind in (33, 23): s.drop(key, kind)
        s.place(key, (0, 0, 0), scale=(1, 1, 1))
        box = s.component(key, 65)     # the label beside the button can be clicked as well
        s.edit(box, r"^  m_Size: .*$", "  m_Size: {x: 0.31, y: 0.126, z: 0.06}"); s.edit(box, r"^  m_Center: .*$", "  m_Center: {x: 0.083, y: 0, z: -0.012}")
        s.place(face, (0, 0, 0), scale=(1, 1, 1))
        p = parts[f"Przycisk{n}"]["surfaces"][0]
        f, r = s.component(face, 33), s.component(face, 23)
        s.edit(f, r"^  m_Mesh: .*$", f"  m_Mesh: {{fileID: {mesh_id(p['mesh'])}, guid: {asset(OUT / 'Modele/Kabina.fbx')}, type: 3}}")
        s.paint(r, "Przycisk")
    # The shaft doors on every floor are a second pair of the same leaves.
    for doors in [get("Drzwi przesuwne")] + [next(c for c in s.children(roots[n]) if s.name(c) == "Drzwi przesuwne") for n in range(8)]:
        for side, part in (("Lewe skrzydło", "DrzwiLewe"), ("Prawe skrzydło", "DrzwiPrawe")):
            leaf = next(c for c in s.children(doors) if s.name(c) == side)
            for c in s.children(leaf): s.delete(c)
            fill(leaf, part)
        if doors != get("Drzwi przesuwne"): baked_room(s, doors, "Kabina", room, True)
    glass = get("Lustro")
    for c in s.children(glass):
        if s.name(c) != "Tafla": s.delete(c)
    fill(s.object(glass, "Rama", rot=parts["RamaLustra"]["rot"])[0], "RamaLustra")
    baked_room(s, root, "Kabina", room, True)

    station = next(i for i in s.components(s.find("Winda"))[1] if s.docs[i][0] == 114)
    text = re.sub(r"^  corridors:\n(?:  - \{fileID: -?\d+\}\n)*", "", s.docs[station][1], flags=re.M)
    s.docs[station][1] = text.rstrip("\n") + "\n  corridors:\n" + "".join(f"  - {{fileID: {i}}}\n" for i in halls)
    s.save()


if __name__ == "__main__":
    rooms = [r for r in ROOMS if str(r) in sys.argv[1:]] or ROOMS
    steps = [a for a in sys.argv[1:] if a in ("swiatlo", "modele", "materialy", "scena")] or ["swiatlo", "modele", "materialy", "scena"]
    plan = json.loads(PLAN.read_text()) if PLAN.exists() else {}
    if "materialy" in steps:
        materials(); resources(); print("materialy", flush=True)
    for n in rooms:
        if "modele" in steps:
            keep = plan.get(str(n), {}).get("range")
            plan[str(n)] = cabin() if n == "K" else landing(n)
            if keep: plan[str(n)]["range"] = keep
        if "swiatlo" in steps:
            plan.setdefault(str(n), {})["range"] = light(n)
        print(n, flush=True)
        PLAN.write_text(json.dumps(plan))
    if "scena" in steps:
        for f in (ASSETS / "Code").glob("*.cs"): code_meta(f, "cs")
        scene(plan); print("scena", flush=True)
