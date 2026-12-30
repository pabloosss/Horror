"""Reimport and check the actual Unity asset in Blender 4.3.2.
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2_test.py
"""
from pathlib import Path
import re
import sys

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from marian_test import CLIPS, ROOT, check, scan, xyz
from wzor_twarzy import GROUP, NAME, PIVOT

TEXTURES = {"Kolor": (2048, 2048), "Twarz": (2048, 2048), "Relief": (2048, 2048), "Negatyw": (1024, 1024),
            "Wstawki": (1024, 512), "Wlosy": (2048, 1024)}
SHAPES = set("""
    Open Close Round Wide Teeth JawForward Tongue Frown BrowUp Cheek Fear Monster
    SmileL SmileR BlinkL BlinkR Pupil LookLeft LookRight LookUp LookDown
""".split())


def check_rig(rig, body):
    bones = rig.data.bones
    expected = set()

    def chain(parent, *names):
        for name in names:
            bone = bones.get(name)
            check(bone and (bone.parent.name if bone.parent else None) == parent,
                  f"missing or misplaced bone {name}, expected parent {parent}")
            expected.add(name)
            parent = name

    chain(None, "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head")
    for side in ("Left", "Right"):
        chain("Hips", side+"UpperLeg", side+"LowerLeg", side+"Foot", side+"Toes")
        chain("UpperChest", side+"Shoulder", side+"UpperArm", side+"LowerArm", side+"Hand")
        for finger in ("Thumb", "Index", "Middle", "Ring", "Little"):
            chain(side+"Hand", *(side+finger+part for part in ("Proximal", "Intermediate", "Distal")))
    check(set(body.vertex_groups.keys()) == expected, "expected 52 skinning groups")
    check(body.find_armature() == rig, "skin not bound to the rig")
    for name in ("EyeCentre", "EyeAxis", "EyeUp"):
        chain("Head", name)
    check(set(bones.keys()) == expected, "unexpected bones")

    def eye(name):
        return np.array(rig.matrix_world @ bones[name].head_local)

    centre = eye("EyeCentre")
    check(1.59 < centre[2] < 1.67 and abs(centre[0]) < .005, "eye centre")
    check(np.allclose(eye("EyeAxis")-centre, (0, -.045, 0), atol=.0001), "gaze axis")
    check(np.allclose(eye("EyeUp")-centre, (0, 0, .045), atol=.0001), "eye vertical")
    for name, pos in (("Sole", (0,0,0)), ("Forward", (0,-1,0)), ("Vertical", (0,0,1))):
        obj = bpy.context.scene.objects[name]
        check(np.allclose(obj.matrix_world.translation, pos, atol=.0001), "orientation "+name)
    print(" 52 body and finger bones, 3 head markers, 3 orientation markers")


def values(items, field, size):
    data = np.empty(size * len(items), dtype=np.float32)
    items.foreach_get(field, data)
    check(np.isfinite(data).all(), "non-finite "+field)
    return data.reshape(-1, size)


def check_surface(file, body):
    mesh = body.data
    rest = xyz(body)
    check(np.isfinite(rest).all() and abs(rest[:, 2].min()) < .002 and
          1.72 < rest[:, 2].max() < 1.80, "rest height or ground origin")
    check(all(len(p.vertices) == 3 for p in mesh.polygons), "non-triangulated mesh")
    check(mesh.uv_layers.keys() == ["UVMap", "Rodzaj"], "UV channel order")
    base, part = (values(layer.data, "uv", 2) for layer in mesh.uv_layers)
    check(base.min() >= 0 and base.max() <= 1 and (np.ptp(base, axis=0) > .5).all(), "texture coordinates")
    # MarianSkin.shader reads the part from the second channel. All corners of
    # a triangle must agree, or it would blend two textures.
    part = part[:, 0].reshape(-1, 3)
    kind = np.rint(part[:, 0]).astype(int)
    check(np.abs(part-kind[:, None]).max() < .001 and set(kind) == set(range(4)), "part numbers")
    attr = mesh.color_attributes.get("Maska")
    check(attr and attr.domain == "CORNER", "missing vertex shade")
    shade = values(attr.data, "color", 4)[:, 0]*1.25
    check(.2 < shade.min() < .6 and .95 < shade.max() <= 1.25, "vertex shade")
    for name, size in TEXTURES.items():
        path = file.with_name(f"{file.stem}_{name}.png")
        check(path.is_file() and Path(str(path)+".meta").is_file(), "missing texture "+name)
        image = bpy.data.images.load(str(path))
        check(tuple(image.size) == size and image.channels >= 3, "resolution of "+name)
        bpy.data.images.remove(image)
    # Unity welds equal corners on import. Two points of the face may share a
    # place only if every shape moves them together, or a lip would tear.
    keys = mesh.shape_keys.key_blocks
    basis = values(keys["Basis"].data, "co", 3)
    moves = np.hstack([values(k.data, "co", 3)-basis for k in keys[1:]])
    _, first, same = np.unique(np.round(basis, 6), axis=0, return_index=True, return_inverse=True)
    check(np.abs(moves-moves[first[same.ravel()]]).max() < 2e-5, "coincident vertices move apart")
    counts = np.bincount(kind, minlength=4)
    print(f" {len(mesh.vertices)} vertices, {len(mesh.polygons)} triangles: body {counts[0]}, skin {counts[1]},"
          f" eyes and mouth {counts[2]}, hair {counts[3]}")
    return kind


def check_eyes(body, kind):
    mesh = body.data
    triangles = np.empty(len(mesh.loops), dtype=np.int32)
    mesh.loops.foreach_get("vertex_index", triangles)
    triangles = triangles.reshape(-1, 3)
    rest = xyz(body)
    # Both balls sit above the mouth and take part in LookLeft. Skip the
    # lashes and the locks, they never hide a gap on their own.
    keys = mesh.shape_keys.key_blocks
    height = rest[triangles].mean(axis=1)[:, 2]
    eye_faces = (kind == 2) & (height > 1.61)
    solid = kind != 3
    triangles, eye_faces = triangles[solid], eye_faces[solid]
    basis = values(keys["Basis"].data, "co", 3)
    blink = sum(values(keys[k].data, "co", 3) - basis for k in ("BlinkL", "BlinkR"))
    closed = rest + blink @ np.asarray(body.matrix_world)[:3, :3].T
    glance = sum(values(keys[k].data, "co", 3) - basis for k in ("LookLeft", "LookDown", "Pupil", "Frown"))
    looking = closed + glance @ np.asarray(body.matrix_world)[:3, :3].T
    neutral, shut, squint, turned = (BVHTree.FromPolygons(points, triangles, all_triangles=True)
                                     for points in (rest, closed, .5*(rest+closed), looking))

    def sees_eye(tree, origin, direction):
        face = tree.ray_cast(origin, direction)[2]
        return face is not None and eye_faces[face]

    # Sample each eye's projected bounds at 1 mm intervals. The old outer
    # corners hid the whites from the front but exposed them in profile.
    eyes = rest[triangles[eye_faces].ravel()]
    for side, sign in (("L", 1), ("R", -1)):
        eye = eyes[sign * eyes[:, 0] > 0]
        check(len(eye), side+" missing eye geometry")
        xs, ys, zs = (np.arange(axis.min(), axis.max(), .001) for axis in eye.T)
        mid = eye.mean(axis=0)
        oblique = [(mid[0]+sign*(.1+w), mid[1]-.1+w, z) for z in zs for w in np.arange(-.02,.02,.0005)]
        for view, origins, direction in (
            ("three-quarter", oblique, (-sign, 1, 0)),
            ("front", [(x, -.2, z) for x in xs for z in zs], (0, 1, 0)),
            ("profile", [(.2*sign, y, z) for y in ys for z in zs], (-sign, 0, 0)),
        ):
            check(any(sees_eye(neutral, p, direction) for p in origins),
                  f"{side} eye hidden in neutral pose ({view})")
            check(not any(sees_eye(shut, p, direction) for p in origins),
                  f"{side} eye visible during full blink ({view})")
            check(not any(sees_eye(turned, p, direction) for p in origins),
                  f"{side} eye penetrates closed lid with diagonal gaze ({view})")
            if view == "front":
                visible = [sum(sees_eye(t, p, direction) for p in origins) for t in (neutral, squint)]
                check(0 < visible[1] < visible[0], side+" invalid half blink")
    print(" Both eyes: open, half blink, closed and diagonal gaze, front / three-quarter / profile")


def check_head(body, kind):
    mesh = body.data
    tri = np.empty(len(mesh.loops), dtype=np.int32)
    mesh.loops.foreach_get("vertex_index", tri)
    tri = tri.reshape(-1, 3)
    rest = xyz(body)*1000
    x, y, z = rest.T
    region = (abs(x) <= 45) & (y < -45) & (z >= 1545) & (z <= 1587)
    lips = tri[(kind == 1) & region[tri].all(axis=1)]
    check(len(lips) > 1000, "missing lip surface")
    keys = mesh.shape_keys.key_blocks
    basis = values(keys["Basis"].data, "co", 3)
    matrix = np.asarray(body.matrix_world)[:3,:3].T*1000
    delta = {k: (values(keys[k].data, "co", 3)-basis) @ matrix for k in SHAPES}
    poses = {
        "rest": {}, "closed": {"Close": 1.}, "smile": {"SmileL": .8, "SmileR": .8},
        "a": {"Open": .96}, "o": {"Round": .84, "Open": .12}, "i": {"Wide": .74, "Open": .2},
        "f": {"Teeth": .9}, "fear": {"Fear": 1.},
        "mirror": {"Monster": 1., "Fear": .56, "Open": .74, "Teeth": .86, "JawForward": .34},
    }
    # Hair is left out: its cards have holes by design.
    closed = tri[kind != 3]
    for label, weights in poses.items():
        points = rest + sum(delta[k]*v for k, v in weights.items())
        a, b, c = points[lips].transpose(1,0,2)
        front = np.cross(b-a, c-a)
        area = np.linalg.norm(front, axis=1)
        turned = area[front[:, 1] > 0].sum()/area.sum()
        # The inner rim of the lip rolls back when the other self gapes.
        check(turned < (.12 if label == "mirror" else .03), f"{label} folded mouth {turned:.3f}")
        tree = BVHTree.FromPolygons(points, closed, all_triangles=True)
        for u in np.arange(-29.,29.,.5):
            for h in np.arange(1550.,1577.,.5):
                p = tree.ray_cast((u, -155., h), (0, 1, 0))[0]
                check(p is not None and p.y < 20., label+" hole near lip or cheek")
    # No view from the player's side may look past the hair into an open skull.
    skin = BVHTree.FromPolygons(rest, tri[kind == 1], all_triangles=True)
    centre = np.array([0., 30., 1640.])
    for angle in np.linspace(0, 2*np.pi, 72, endpoint=False):
        for rise in np.linspace(-.25, 1.3, 16):
            d = np.array([np.sin(angle)*np.cos(rise), -np.cos(angle)*np.cos(rise), np.sin(rise)])
            check(skin.ray_cast(centre+d*400, -d)[0] is not None, "open skull")
    print(f" Closed skull and {len(poses)} lip poses, 6264 frontal rays per pose")


def check_template(path):
    # Simulate File -> Append in a blank Blender file. The template must not
    # bring in the passenger body, skeleton, animation or a foreign driver.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(path), link=False, assets_only=True) as (available, add):
        check(NAME in available.objects, "missing reusable head")
        add.objects = [NAME]
    head, = add.objects
    check(len(bpy.data.objects) == 1 and not head.parent and not head.modifiers, "template dependency")
    check(set(head.data.shape_keys.key_blocks.keys()) == SHAPES | {"Basis"}, "template keys")
    drivers = head.active_material.node_tree.animation_data.drivers
    check(any(d.driver.variables[0].targets[0].id == head.data.shape_keys for d in drivers),
          "template material must follow its own Monster key")
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False)
    head, original = bpy.data.objects[NAME], bpy.data.objects["MarianV2"]
    group = original.vertex_groups[GROUP].index
    ids = [v.index for v in original.data.vertices if any(g.group == group for g in v.groups)]
    check(len(head.data.vertices) == len(ids) < len(original.data.vertices), "template selection")
    for key in head.data.shape_keys.key_blocks:
        src = original.data.shape_keys.key_blocks[key.name]
        check(np.allclose(values(key.data,"co",3) + PIVOT, values(src.data,"co",3)[ids],
                          atol=2e-6, rtol=0), "template drift: "+key.name)
    print(f" Independent {NAME} with {len(ids)} vertices, local material and all poses")


def check_face(body):
    keys = body.data.shape_keys
    check(keys and set(keys.key_blocks.keys()) == SHAPES | {"Basis"}, "facial controls")
    basis = values(keys.reference_key.data, "co", 3)
    check(np.allclose(basis, values(body.data.vertices, "co", 3), atol=1e-6), "non-neutral bind pose")
    offsets = {}
    for name in sorted(SHAPES):
        key = keys.key_blocks[name]
        check(key.relative_key == keys.reference_key and abs(key.value) < .0001, name+" baseline")
        delta = values(key.data, "co", 3) - basis
        offsets[name] = delta.ravel()
        distance = np.linalg.norm(delta, axis=1)
        moved = distance > .0001
        check(moved.sum() > 10 and .0005 < distance.max() < .1, name+" ineffective or excessive motion")
        check(basis[moved, 2].min() > 1.45, name+" moves the body")
        if name.startswith(("Blink", "Smile")):
            sign = 1 if name.endswith("L") else -1
            check(sign * basis[distance.argmax(), 0] > .008, name+" wrong side")
        if name.startswith("Look"):
            axis = 0 if name in ("LookLeft", "LookRight") else 2
            sign = 1 if name in ("LookLeft", "LookUp") else -1
            for side in (-1, 1):
                eye = moved & (basis[:, 0]*side > .01)
                check(eye.any() and sign*delta[eye, axis].mean() > .0005, name+" eye direction")
        if name == "Open":
            check(delta[:, 2].min() < -.005, "jaw fails to lower")
    # MarianFace uses two signed gaze sliders. Opposite directions on the
    # same axis are mutually exclusive. Test all four reachable quadrants.
    expressions = [v for k, v in offsets.items() if not k.startswith("Look")]
    for horizontal in ("LookLeft", "LookRight"):
        for vertical in ("LookUp", "LookDown"):
            active = expressions + [offsets[horizontal], offsets[vertical]]
            check(np.linalg.matrix_rank(np.stack(active), tol=1e-5) == len(active),
                  f"dependent controls with {horizontal}, {vertical}")
    # Stock FBX baking may include a constant zero track for each morph.
    for action in bpy.data.actions:
        for curve in action.fcurves:
            if curve.data_path.startswith("key_blocks["):
                check(np.abs(values(curve.keyframe_points, "co", 2)[:, 1]).max() < .0001,
                      action.name+" overwrites facial controls with a non-neutral pose")
    print(f" {len(SHAPES)} facial shapes, 4 gaze quadrants, neutral animation tracks")


def main():
    args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    check(len(args) <= 1, "expected at most one MarianV2.fbx path")
    file = Path(args[0]).resolve() if args else ROOT/"MarianV2.fbx"
    meta = Path(str(file)+".meta").read_text()
    for name, value in (("importBlendShapes", 1), ("weldVertices", 1), ("optimizeGameObjects", 0),
                        ("normalImportMode", 0), ("blendShapeNormalImportMode", 2)):
        check(re.search(rf"^\s*{name}: {value}\s*$", meta, re.M), "Unity import "+name)
    # Share the V1 sole, swing, support, timing, clip join and skin tolerances.
    _, joints, _ = scan(file, expected_bones=55)
    objects = bpy.context.scene.objects
    rig, = (obj for obj in objects if obj.type == "ARMATURE")
    body, = (obj for obj in objects if obj.type == "MESH")
    check_rig(rig, body)
    kind = check_surface(file, body)
    check_face(body)
    check_eyes(body, kind)
    check_head(body, kind)
    if not args:
        check_template(Path(__file__).resolve().parents[1]/"Meshy/MarianV2/MarianV2.blend")
    print(f"PASS: Marian V2, {len(CLIPS)} clips, {sum(map(len, joints.values()))} skeletal samples")


if __name__ == "__main__":
    main()
