"""Renders cut-outs of the game's own characters for the haunted paintings.

python3 postacie.py  ->  /tmp/korytarze/postac_*.png (premultiplied RGBA)
"""
import importlib.util, math, struct, sys, time
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector
import scena

RES = scena.HERE.parents[1] / "Horror/Assets/Resources"
_spec = importlib.util.spec_from_file_location("bake", scena.HERE.parent / "Animacje/bake.py")
bake = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(bake)


def paint(ob, texture, rough=.7):
    m = bpy.data.materials.new("m"); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    n = nt.nodes.new("ShaderNodeTexImage"); n.image = bpy.data.images.load(str(texture), check_existing=True)
    nt.links.new(n.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = rough
    ob.data.materials.clear(); ob.data.materials.append(m)


def raw(path):
    """The compact mesh format read by PorterModel.ReadMesh."""
    d = path.read_bytes(); n, t = struct.unpack_from("<ii", d, 0)
    v = np.frombuffer(d, "<f4", n * 5, 8).reshape(n, 5)
    i = np.frombuffer(d, "<u2", t * 3, 8 + n * 20).reshape(t, 3)
    return v[:, :3].astype(float), v[:, 3:].astype(float), i


def solid(name, p, uv, tri):
    # Unity axes. These models look towards -z, the camera in `scena` handles that.
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(q) for q in scena.b(p)], [], [tuple(int(k) for k in t[::-1]) for t in tri])
    l = me.uv_layers.new(name="uv")
    for lp in me.loops: l.data[lp.index].uv = uv[lp.vertex_index]
    for f in me.polygons: f.use_smooth = True
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob


def bend(p, pivot, low, high, yaw=0., roll=0., pitch=0.):
    """Rotate everything above the neck, easing in between two heights."""
    w = np.clip((p[:, 1] - low) / (high - low), 0, 1); w = (w * w * (3 - 2 * w))[:, None]
    from klocki import turn
    r = turn(yaw) @ turn(roll, "z") @ turn(pitch, "x")
    return p * (1 - w) + ((p - pivot) @ r.T + pivot) * w


def light(pos, power, color, size=.7, target=(0, 1.5, 0)):
    l = bpy.data.lights.new("l", "AREA"); l.energy = power; l.color = color; l.size = size
    o = bpy.data.objects.new("l", l); bpy.context.scene.collection.objects.link(o)
    o.location = scena.b(pos); o.rotation_euler = (Vector(scena.b(target)) - o.location).to_track_quat("-Z", "Y").to_euler()


def begin():
    sc = scena.reset()
    sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
    sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.02, .02, .024, 1)
    return sc


def snap(name, eye, target, fov, w, h):
    sc = bpy.context.scene
    f = np.subtract(target, eye)
    scena.camera(eye, f, (0, 1, 0), fov)
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.filepath = str(scena.CACHE / f"postac_{name}.png")
    t = time.time(); bpy.ops.render.render(write_still=True); print("->", name, f"{time.time() - t:.1f}s", flush=True)


def portrait_light():
    light((-.95, 2.15, -1.15), 34, (1., .86, .66), .55); light((1.25, 1.55, -.7), 5, (.62, .74, 1.), 1.1); light((.7, 2.0, .9), 26, (1., .74, .5), .5)


def portraits():
    """Same uniform cut, same pose. Only the man inside changes."""
    begin(); portrait_light()
    p, uv, t = raw(RES / "Operator/OperatorBody.bytes"); paint(solid("tulow", p, uv, t), RES / "Operator/Operator.jpg")
    p, uv, t = raw(RES / "Operator/OperatorHead.bytes")
    paint(solid("glowa", bend(p, (0, 1.453, 0), .5, .6, yaw=22, pitch=2), uv, t), RES / "Operator/Operator.jpg")
    snap("portret_0", (.12, 1.50, -1.75), (0, 1.445, 0), 25., 360, 480)
    keys = [(22, 0, 0), (17, 2, 0), (9, 5, 1), (0, 9, 2), (-3, 15, 4), (-4, 21, 5), (-3, 25, 6), (-6, 26, 7), (-2, 24, 5)]
    for i, (yaw, roll, pitch) in enumerate(keys):
        begin(); portrait_light()
        p, uv, t = raw(RES / "Porter/PorterMesh.bytes")
        s = .835       # shoulder to shoulder with the operator
        q = bend(p, (0, 1.666, 0), 1.63, 1.75, yaw, roll, pitch) * s + (0, -.012, 0)
        paint(solid("zmiennik", q, uv, t), RES / "Porter/Porter.jpg")
        snap(f"portret_{i + 1}", (.12, 1.50, -1.75), (0, 1.445, 0), 25., 360, 480)


def rigged(path, texture):
    before = set(bpy.data.objects)
    bpy.ops.wm.fbx_import(filepath=str(path))
    new = [o for o in bpy.data.objects if o not in before]
    arm = [o for o in new if o.type == "ARMATURE"][0]
    if arm.animation_data: arm.animation_data_clear()
    for o in new:
        if o.type == "MESH": paint(o, texture)
    return arm


def woman():
    """The nurse from the archive, standing in the water of the lake."""
    for i, (take, t) in enumerate((("Idle", .3), ("Idle", 1.55), ("Idle", 2.6), ("Glass", .8), ("Glass", 1.9))):
        begin()
        light((-1.6, 2.6, -1.8), 60, (.78, .88, 1.), .9); light((1.6, 1.8, 1.2), 46, (1., .82, .58), .8)
        arm = rigged(RES / "Monsters/Pielegniarka.fbx", RES / "Monsters/Pielegniarka_Kolor.jpg")
        rig = bake.Rig(arm, False); _, _, q = rig.pose(take, t); W = arm.matrix_world
        for bone in arm.pose.bones:
            if bone.name in q:
                rest = (W @ bone.bone.matrix_local).to_3x3().normalized()
                m = (q[bone.name].to_matrix() @ rest).to_4x4(); m.translation = rig.pos[bone.name]
                bone.matrix = W.inverted() @ m; bpy.context.view_layer.update()
        # Models look towards Blender's -Y, which is +z here. Look at them from there.
        snap(f"kobieta_{i}", (.25, 1.25, 4.6), (0, 1.0, 0), 26., 320, 480)


def long_arm():
    """The runner from the archive with his arm hanging down."""
    for i, (lean, tilt, reach) in enumerate(((0, 0, 0), (2, 8, .2), (4, 17, .5), (3, 24, .9))):
        begin()
        light((-1.4, 2.4, 2.4), 70, (1., .88, .66), .9); light((1.7, 1.6, -1.0), 40, (1., .72, .4), .8)
        arm = rigged(RES / "Runner/Bellhop.fbx", RES / "Runner/Bellhop01.jpg")
        W = arm.matrix_world
        names = {b.name.split(":")[-1]: b for b in arm.pose.bones}
        def spin(bone, axis, deg):
            b = names.get(bone)
            if not b: return
            m = W @ b.matrix; p = m.translation.copy()
            b.matrix = W.inverted() @ (Matrix.Translation(p) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-p) @ m); bpy.context.view_layer.update()
        for s, k in (("Left", 1), ("Right", -1)):
            a, b_ = W @ names[s + "Arm"].head, W @ names[s + "ForeArm"].head
            v = b_ - a
            # Bring each upper arm next to the body whatever the bind pose was.
            now = math.degrees(math.atan2(v.z, v.x * k))
            spin(s + "Arm", "Y", k * (now + 82 - (26 * reach if k > 0 else 0)))
            spin(s + "Arm", "X", -34 * reach if k > 0 else 0)
            spin(s + "ForeArm", "X", -30 * reach if k > 0 else -4)
        spin("Spine", "Y", lean); spin("Neck", "Y", tilt * .5); spin("Head", "Y", tilt * .5)
        snap(f"reka_{i}", (.1, 1.2, 4.6), (0, .98, 0), 27., 400, 480)


def guest():
    """The man with lift buttons for eyes, full height."""
    for i, (yaw, roll) in enumerate(((0, 0), (0, 12), (0, 24))):
        begin()
        light((-1.2, 2.6, -2.2), 60, (1., .92, .8), .8); light((1.4, 1.7, .9), 34, (.8, .88, 1.), .8)
        p, uv, t = raw(RES / "Porter/PorterMesh.bytes")
        paint(solid("zmiennik", bend(p, (0, 1.666, 0), 1.63, 1.75, yaw, roll), uv, t), RES / "Porter/Porter.jpg")
        snap(f"stoi_{i}", (0, 1.25, -4.9), (0, 1.04, 0), 26., 256, 480)


def cloud_face():
    begin()
    light((-.7, 2.6, 1.6), 40, (1, 1, 1), .5, (0, 1.7, 0)); light((.9, 1.5, 1.0), 7, (1, 1, 1), .8, (0, 1.7, 0))
    rigged(RES / "Monsters/Pajeczak.fbx", RES / "Monsters/Pajeczak_Kolor.jpg")
    snap("twarz", (0, 1.70, 1.35), (0, 1.745, 0), 17., 480, 480)


if __name__ == "__main__":
    for f in (portraits, woman, long_arm, guest, cloud_face):
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]:
            f()
