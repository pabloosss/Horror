"""Marian and his negative. Blender 4.3, Cycles CPU. Run from repository root:
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/marian.py
"""
from pathlib import Path
import sys
import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from fbx_paths import portable
from marian_ruch import animate

SRC = HERE.parent/'Meshy'/'Marian'
OUT = HERE.parents[1]/'Horror'/'Assets'/'Resources'/'Marian'
EYE = Vector((-.008, -.074, 1.6315))


def smooth(a, b, x):
    t = np.clip((x-a)/(b-a), 0., 1.)
    return t*t*(3.-2.*t)


def prepare(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SRC/'Marian.fbx'), use_image_search=False, use_anim=False)
    ctx = bpy.context
    mesh, rig = (next(o for o in ctx.scene.objects if o.type == kind)
                 for kind in ('MESH', 'ARMATURE'))
    m, r = mesh.matrix_world.copy(), rig.matrix_world.copy()
    mesh.parent = None
    mesh.matrix_parent_inverse = Matrix.Identity(4)
    for o, mat in ((mesh, m), (rig, r)):
        o.data.transform(mat)
        o.matrix_world = Matrix.Identity(4)
    mesh.parent = rig
    mesh.name = mesh.data.name = name
    rig.name = rig.data.name = 'Szkielet'
    ctx.view_layer.update()
    assert len(rig.data.bones) == 56 and mesh.modifiers[0].object == rig
    ctx.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for tag, offset in [('EyeCentre', (0,0,0)), ('EyeAxis', (0,-.045,0)), ('EyeUp', (0,0,.045))]:
        bone = rig.data.edit_bones.new(tag)
        bone.head = EYE + Vector(offset)
        bone.tail = bone.head + Vector((0,0,.015))
        bone.parent = rig.data.edit_bones['Head']
        bone.use_deform = False
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    ctx.view_layer.objects.active = mesh
    mesh.select_set(True)
    # Merge the split normals at UV seams without welding neighbouring fingers.
    if mesh.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=1.e-6)
    # Refine just the front of the head. Keep all original skin weights on
    # the body and leave the seam UVs on the individual polygon corners.
    edges = [e for e in bm.edges if all(v.co.z > 1.51 and v.co.y < -.021
                                       and abs(v.co.x) < .092 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm, edges=edges, cuts=1, use_grid_fill=True)
    front = [v for v in bm.verts if v.co.z > 1.515 and v.co.y < -.027 and abs(v.co.x) < .09]
    for _ in range(3):
        bmesh.ops.smooth_vert(bm, verts=front, factor=.46, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bmesh.ops.triangulate(bm, faces=[p for p in bm.faces if len(p.verts) > 3])
    bm.to_mesh(mesh.data)
    bm.free()
    bpy.ops.object.shade_smooth()
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    return mesh, rig


def sculpt(mesh, negative):
    # Project each portrait against the same physical eyelids, nose, moustache
    # and jaw. Attributes exist only while baking, never in the animated FBX.
    points = np.array([v.co[:] for v in mesh.data.vertices])
    x, y, z = points.T
    # Rigid camera parts must not shear as the spine counter-rotates.
    # Retain soft weights on the straps and the transition to the neck.
    camera_parts = np.flatnonzero((z > 1.071) & (z < 1.205) & (y < -.14) & (abs(x) < .083))
    skull = np.flatnonzero(z > 1.524)
    for indices, name in [(camera_parts, 'Chest'), (skull, 'Head')]:
        ids = indices.tolist()
        for group in mesh.vertex_groups:
            group.remove(ids)
        mesh.vertex_groups[name].add(ids, 1., 'REPLACE')

    zmarks = (1.492, 1.519, 1.549, 1.566, 1.576, 1.595, 1.6315, 1.652, 1.714, 1.75)
    if negative:
        rows = (279, 254, 228, 213, 201, 182, 142, 119, 49, 17)
        cx = np.interp(z, (1.51, 1.59, 1.632, 1.72), (515, 513, 510, 510))
        scale = np.interp(z, (1.515, 1.57, 1.63, 1.7), (1110, 1100, 1010, 990))
        tilt = .036
    else:
        rows = (257, 230, 207, 194, 184, 174, 133.5, 114, 51, 23)
        cx = np.interp(z, (1.51, 1.59, 1.632, 1.72), (501, 500, 498, 499))
        scale = np.interp(z, (1.515, 1.57, 1.63, 1.7), (942, 965, 958, 955))
        tilt = -.015
    dx = x - np.interp(z, (1.515, 1.57, 1.596, 1.6315, 1.714), (-.004, -.0055, -.008, EYE.x, -.008))
    u = (cx + scale*dx)/1024
    v = 1.-(np.interp(z, zmarks, rows) + tilt*dx*1000)/1536
    face = (smooth(-.02, -.062, y) * smooth(.084, .060, abs(dx)) *
            smooth(1.502, 1.529, z) * smooth(1.721, 1.696, z))
    # Hair and palms are separate islands in the original FBX. Follow their
    # edges all the way to the cuffs rather than slicing them with a plane.
    connected = [[] for _ in points]
    for e in mesh.data.edges:
        i, j = e.vertices
        connected[i].append(j)
        connected[j].append(i)

    def island(seed):
        seen = np.zeros(len(points), bool)
        seen[seed] = True
        pending = [seed]
        for i in pending:
            for j in connected[i]:
                if not seen[j]:
                    seen[j] = True
                    pending.append(j)
        return seen

    hair = island(z.argmax())
    hands = island(x.argmax()) | island(x.argmin())
    head = smooth(1.405, 1.457, z)*smooth(.106, .078, abs(x))*(~hair)
    skin = np.maximum(head, hands)

    # Reconstruct the camera body and lens markings from the same reference
    # on both versions. Mask the projection to the front of the metalwork.
    lens = smooth(-.174, -.19, y)*smooth(.082, .068, abs(x))*smooth(1.19, 1.17, z)
    camera = z < 1.24
    u[camera] = np.interp(x[camera], [-.077, -.036, -.002, .033, .078],
                          [445, 484, 515, 546, 577])/1024
    v[camera] = 1.-np.interp(z[camera], [1.075, 1.11, 1.145, 1.16, 1.181],
                            [643, 613, 584, 570, 551])/1536
    attrs = mesh.data.attributes.new('Portrait', 'FLOAT_COLOR', 'POINT')
    data = np.column_stack((u, v, face, skin)).astype(np.float32)
    attrs.data.foreach_set('color', data.ravel())

    lens_attr = mesh.data.attributes.new('CameraFront', 'FLOAT', 'POINT')
    lens_attr.data.foreach_set('value', lens.astype(np.float32))

    def feature(w, h, x0, z0):
        return np.exp(-((abs(dx)-x0)/w)**2-((z-z0)/h)**2)*smooth(-.031, -.065, y)

    # Smooth the upper lip and lift the lids. A darker, sunken orbital rim
    # surrounds the exposed eyeballs in the reflection.
    eyes = feature(.015, .008, .0315, 1.6315)
    y -= .0023*eyes
    if negative:
        chin = feature(.046, .022, 0, 1.539)
        mouth = feature(.021, .005, 0, 1.565)
        cheeks = feature(.024, .027, .048, 1.575)
        sockets = feature(.023, .017, .032, 1.632)
        brow = feature(.024, .009, .032, 1.650)
        y += .009*cheeks + .006*sockets - .008*eyes - .003*brow + .004*mouth
        x -= np.sign(dx)*(.006*cheeks+.003*chin)
        z -= .008*chin
    mesh.data.vertices.foreach_set('co', points.astype(np.float32).ravel())
    mesh.data.update()


def paint(mesh, negative):
    mat = mesh.active_material
    nt = mat.node_tree
    def node(kind):
        return nt.nodes.new('ShaderNode'+kind)

    def wire(value, socket):
        if isinstance(value, bpy.types.NodeSocket):
            nt.links.new(value, socket)
        else:
            socket.default_value = value

    def mix(factor, a, b, mode='MIX'):
        n = node('MixRGB')
        n.blend_type = mode
        for i, value in enumerate((factor, a, b)):
            wire(value, n.inputs[i])
        return n.outputs[0]

    def math(op, a, b, clamp=False):
        n = node('Math')
        n.operation = op
        n.use_clamp = clamp
        wire(a, n.inputs[0])
        wire(b, n.inputs[1])
        return n.outputs[0]

    base = next(n for n in nt.nodes if n.type == 'TEX_IMAGE').outputs['Color']
    attrs = node('Attribute')
    attrs.attribute_name = 'Portrait'
    sep = node('SeparateXYZ')
    wire(attrs.outputs['Vector'], sep.inputs[0])
    photo = node('TexImage')
    photo.image = bpy.data.images.load(str(SRC/('Negatyw.png' if negative else 'Koncepcja.png')))
    photo.interpolation = 'Cubic'
    wire(attrs.outputs['Vector'], photo.inputs['Vector'])
    if negative:
        # Keep the white hair, the cuffs and the shirt separate from the
        # ashen skin. The cracks are baked in 3D so they cross UV seams.
        rgb = node('SeparateColor')
        wire(base, rgb.inputs[0])
        redness = math('SUBTRACT', rgb.outputs[0], rgb.outputs[2])
        warmth = math('MULTIPLY', redness, 29., True)
        amber = math('SUBTRACT', rgb.outputs[1], rgb.outputs[2])
        bare = math('MULTIPLY', math('ADD', amber, .009), 78., True)
        mask = math('MULTIPLY', math('MULTIPLY', bare, warmth), attrs.outputs['Alpha'])
        bw = node('RGBToBW')
        wire(base, bw.inputs[0])
        ash = mix(1., bw.outputs[0], (.204,.179,.176,1.), 'MULTIPLY')
        pos = node('NewGeometry').outputs['Position']
        noise = node('TexNoise')
        wire(pos, noise.inputs['Vector'])
        noise.inputs['Scale'].default_value = 81.
        noise.inputs['Detail'].default_value = 5.
        noise.inputs['Roughness'].default_value = .73
        ash = mix(.74, ash, noise.outputs[0], 'OVERLAY')
        cells = node('TexVoronoi')
        cells.feature = 'DISTANCE_TO_EDGE'
        wire(mix(.012, pos, noise.outputs['Color'], 'ADD'), cells.inputs['Vector'])
        cells.inputs['Scale'].default_value = 57.
        cracks = math('SUBTRACT', 1., math('MULTIPLY', cells.outputs['Distance'], 25.), True)
        ash = mix(cracks, ash, (.048,.043,.039,1.), 'ADD')
        base = mix(mask, base, ash)
    camera = node('TexImage')
    camera.image = bpy.data.images.load(str(SRC/'Koncepcja.png'), check_existing=True)
    wire(attrs.outputs['Vector'], camera.inputs['Vector'])
    lens = node('Attribute')
    lens.attribute_name = 'CameraFront'
    base = mix(lens.outputs['Fac'], base, camera.outputs['Color'])
    pigment = mix(sep.outputs['Z'], base, photo.outputs['Color'])
    emission = node('Emission')
    wire(pigment, emission.inputs['Color'])
    wire(emission.outputs[0], next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL').inputs[0])
    name = mesh.name+'_Kolor'
    path = OUT/(name+'.png')
    dest = bpy.data.images.new(name, width=2048, height=2048, alpha=False)
    target = node('TexImage')
    target.image = dest
    nt.nodes.active = target
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    scene.render.bake.margin = 6
    scene.render.bake.margin_type = 'EXTEND'
    bpy.ops.object.bake(type='EMIT')
    dest.file_format = 'PNG'
    dest.filepath_raw = str(path)
    dest.save()
    mesh.data.attributes.remove(mesh.data.attributes['Portrait'])
    mesh.data.attributes.remove(mesh.data.attributes['CameraFront'])
    mat.name = mesh.name
    nt.nodes.clear()
    tex = node('TexImage')
    tex.image = bpy.data.images.load(str(path), check_existing=False)
    bsdf = node('BsdfPrincipled')
    bsdf.inputs['Roughness'].default_value = .79
    bsdf.inputs['Specular IOR Level'].default_value = .2
    wire(tex.outputs['Color'], bsdf.inputs['Base Color'])
    wire(bsdf.outputs[0], node('OutputMaterial').inputs[0])
    return path


def build(name):
    OUT.mkdir(parents=True, exist_ok=True)
    mesh, rig = prepare(name)
    sculpt(mesh, name == 'Negatyw')
    path = paint(mesh, name == 'Negatyw')
    animate(rig, mesh)
    for tag, pos in [('Sole',(0,0,0)), ('Vertical',(0,0,1)), ('Forward',(0,-1,0))]:
        marker = bpy.data.objects.new(tag, None)
        bpy.context.collection.objects.link(marker)
        marker.location = pos
    dest = OUT/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(dest), axis_forward='-Z', axis_up='Y',
        object_types={'ARMATURE','MESH','EMPTY'}, use_mesh_modifiers=False,
        add_leaf_bones=False, apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=0.,
        path_mode='STRIP', embed_textures=False)
    portable(dest, path.name.encode())
    print(dest, len(mesh.data.polygons), 'triangles', len(rig.data.bones), 'bones')


if __name__ == '__main__':
    for key in ('Marian', 'Negatyw'):
        build(key)
