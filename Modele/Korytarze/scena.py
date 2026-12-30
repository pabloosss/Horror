"""Blender side: turns a landing into Cycles objects, lights and the player's camera."""
import math
from pathlib import Path
import bpy
import cv2
import numpy as np
from mathutils import Matrix, Vector
from materialy import MATERIALS, names

HERE = Path(__file__).resolve().parent
TEX = HERE.parents[1] / "Horror/Assets/Korytarze/Tekstury"
CACHE = Path("/tmp/korytarze"); CACHE.mkdir(exist_ok=True)


def b(p):
    """Unity (right, up, forward) -> Blender (left, back, up)."""
    p = np.asarray(p, float)
    return np.stack([-p[..., 0], -p[..., 2], p[..., 1]], -1)


def lin(c):
    c = np.asarray(c, float)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def albedo(name, gray=False):
    """Final colour of a material as one image, for bounce light and previews."""
    m = MATERIALS[name]
    out = CACHE / f"{name}{'_g' if gray else ''}.png"
    src = TEX / (m["tex"] + ".jpg")
    if out.exists() and out.stat().st_mtime > max(src.stat().st_mtime, (HERE / "materialy.py").stat().st_mtime):
        return out
    t = cv2.imread(str(src))[..., ::-1].astype(np.float32) / 255
    c0 = np.array(m["color"], np.float32)
    if m["mask"]:
        c1, c2 = np.array(m["color2"], np.float32), np.array(m["color3"], np.float32)
        x = c0 * (1 - t[..., :1]) + c1 * t[..., :1]
        x = (x * (1 - t[..., 1:2]) + c2 * t[..., 1:2]) * t[..., 2:3] * 2
    else:
        x = t * c0
    if gray:
        g = lin(np.clip(x, 0, 1)) @ np.array([.36, .50, .14])   # seen by a warm lamp
        x = np.repeat((np.where(g <= .0031308, g * 12.92, 1.055 * g ** (1 / 2.4) - .055))[..., None], 3, -1)
    cv2.imwrite(str(out), (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)[..., ::-1])
    return out


def material(name, preview=True, gray=False):
    key = name + ("_p" if preview else "_b") + ("g" if gray else "")
    if key in bpy.data.materials:
        return bpy.data.materials[key]
    d = MATERIALS[name]
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    uv = nt.nodes.new("ShaderNodeUVMap"); uv.uv_map = "UV0"
    mp = nt.nodes.new("ShaderNodeMapping")
    t = d["tile"] or (1, 1)
    mp.inputs["Scale"].default_value = (1 / t[0], 1 / t[1], 1)
    nt.links.new(uv.outputs[0], mp.inputs[0])
    def image(path, data=False):
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(str(path), check_existing=True)
        n.image.colorspace_settings.name = "Non-Color" if data else "sRGB"
        nt.links.new(mp.outputs[0], n.inputs[0])
        return n
    col = image(albedo(name, gray))
    if not preview:
        s = nt.nodes.new("ShaderNodeBsdfDiffuse")
        nt.links.new(col.outputs[0], s.inputs[0]); nt.links.new(s.outputs[0], out.inputs[0])
        return m
    s = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(col.outputs[0], s.inputs["Base Color"])
    s.inputs["Roughness"].default_value = 1 - d["smooth"]
    s.inputs["Metallic"].default_value = d["metal"]
    if d.get("normal"):
        n = nt.nodes.new("ShaderNodeNormalMap"); n.uv_map = "UV0"
        nt.links.new(image(TEX / (d["normal"] + ".jpg"), True).outputs[0], n.inputs["Color"])
        nt.links.new(n.outputs[0], s.inputs["Normal"])
    if d.get("emission"):
        g = nt.nodes.new("ShaderNodeVertexColor"); g.layer_name = "Glow"
        sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(g.outputs[0], sep.inputs[0])
        add = nt.nodes.new("ShaderNodeMath"); nt.links.new(sep.outputs[0], add.inputs[0]); nt.links.new(sep.outputs[1], add.inputs[1])
        add2 = nt.nodes.new("ShaderNodeMath"); nt.links.new(add.outputs[0], add2.inputs[0]); nt.links.new(sep.outputs[2], add2.inputs[1])
        mul = nt.nodes.new("ShaderNodeMath"); mul.operation = "MULTIPLY"; mul.inputs[1].default_value = d["emission"]
        nt.links.new(add2.outputs[0], mul.inputs[0])
        nt.links.new(col.outputs[0], s.inputs["Emission Color"]); nt.links.new(mul.outputs[0], s.inputs["Emission Strength"])
    nt.links.new(s.outputs[0], out.inputs[0])
    return m


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"
    sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0, 0, 0, 1)
    return sc


# Lit from inside: they glow by themselves and must not block their own lamp.
SOURCES = ("pryzmat", "klosz", "abazur", "firana", "firanka", "miasto", "klosz_mrozony")


def add_objects(a, floor, preview=True, gray=False, uv1=None, name="Pietro"):
    """One object for solid parts and one for glowing parts."""
    table = names(floor)
    src = np.isin(a["mat"], SOURCES)
    made = []
    for part, pick in (("", ~src), ("_Swiatlo", src)):
        idx = np.nonzero(pick)[0]
        if not len(idx):
            continue
        pos = b(a["pos"][idx][:, ::-1]).reshape(-1, 3)          # mirrored axes: reverse winding
        nrm = b(a["normal"][idx][:, ::-1]).reshape(-1, 3)
        n = len(idx)
        me = bpy.data.meshes.new(name + part)
        me.vertices.add(3 * n); me.vertices.foreach_set("co", pos.ravel())
        me.loops.add(3 * n); me.loops.foreach_set("vertex_index", np.arange(3 * n))
        me.polygons.add(n); me.polygons.foreach_set("loop_start", np.arange(0, 3 * n, 3))
        mats = sorted(set(table[m] for m in a["mat"][idx]))
        for m in mats:
            me.materials.append(material(m, preview, gray))
        me.polygons.foreach_set("material_index", np.array([mats.index(table[m]) for m in a["mat"][idx]], np.int32))
        l0 = me.uv_layers.new(name="UV0"); l0.data.foreach_set("uv", a["uv"][idx][:, ::-1].ravel())
        if uv1 is not None:
            l1 = me.uv_layers.new(name="UV1"); l1.data.foreach_set("uv", uv1[idx][:, ::-1].ravel())
        g = me.color_attributes.new("Glow", "FLOAT_COLOR", "CORNER")
        c = np.ones((3 * n, 4)); c[:, :3] = np.repeat(a["glow"][idx], 3, 0); g.data.foreach_set("color", c.ravel())
        me.update(); me.validate()
        me.normals_split_custom_set(nrm)
        ob = bpy.data.objects.new(name + part, me)
        bpy.context.scene.collection.objects.link(ob)
        if part:
            ob.visible_shadow = False; ob.visible_diffuse = False
        made.append(ob)
    return made


def add_light(d, color=None, scale=1.):
    kind = d.get("kind") or ("area" if "size" in d else "point")
    l = bpy.data.lights.new("l", {"point": "POINT", "area": "AREA", "sun": "SUN"}[kind])
    l.energy = d["power"] * scale
    l.color = color or d["color"]
    ob = bpy.data.objects.new("l", l); bpy.context.scene.collection.objects.link(ob)
    if kind == "point":
        l.shadow_soft_size = d["radius"]
    if kind == "sun":
        l.angle = math.radians(d["angle"])
    if kind == "area":
        l.shape = "RECTANGLE"; l.size, l.size_y = d["size"]
    if "pos" in d:
        ob.location = b(d["pos"])
    if kind != "point":
        v = Vector(b(d.get("look", (0, -1, 0))))
        ob.rotation_euler = v.to_track_quat("-Z", "Y").to_euler()
    ob["group"] = d.get("group", "rest")
    return ob


def add_lights(l):
    return [add_light(d) for d in l.lamps + l.rest]


def camera(pos, fwd, up, fov=66., aspect=16 / 9):
    c = bpy.data.cameras.new("c"); ob = bpy.data.objects.new("c", c); bpy.context.scene.collection.objects.link(ob)
    f, u = Vector(b(fwd)).normalized(), Vector(b(up)).normalized()
    r = f.cross(u).normalized(); u = r.cross(f)
    ob.matrix_world = Matrix.Translation(b(pos)) @ Matrix((r, u, -f)).transposed().to_4x4()
    c.sensor_fit = "VERTICAL"; c.angle_y = math.radians(fov); c.clip_start = .02
    bpy.context.scene.camera = ob
    return ob


def quat(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def player_camera():
    """Seat and rotation from Winda.unity. The landing starts 0.22 m left of the cabin."""
    r = quat((.03437, .17354, -.00606, .98421))
    return camera((.22, 1.545, -.82), r @ (0, 0, 1), r @ (0, 1, 0))
