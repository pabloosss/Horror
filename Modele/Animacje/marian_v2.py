"""Generate Marian V2. Blender 4.3.2, metres. Front = -Y, up = Z, his left = +X.
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2.py

The body is the unmodified Meshy scan. Its head comes off above the collar and
the one from Glowa.npz takes its place. To change the face edit marian_glowa and
run zbuduj.py there first. Vertices of the head are kept in millimetres.
"""
from pathlib import Path
import sys

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True
from fbx_paths import portable
from marian_ruch import animate
from wzor_twarzy import PIVOT, make_template

SOURCE = HERE.parent/'Meshy'/'MarianV2'
OUT = HERE.parents[1]/'Horror'/'Assets'/'Resources'/'Marian'
NAME = 'MarianV2'
# UV1.x tells MarianSkin.shader which texture a triangle uses.
CLOTH, SKIN, INSERT, HAIR = range(4)
KINDS = {'skin': SKIN, 'ins': INSERT, 'hair': HAIR}
# The head is a little larger than in the scan, like in the concept drawing.
SCALE = 1.08
CENTRE = np.array([0., 48., 1500.])
EYES = ((np.array([0., -57.5, 1631.])-CENTRE)*SCALE+CENTRE)*.001
LABELS = {'skora': 'Skora', 'okoL': 'Oko.L', 'okoR': 'Oko.R', 'jama': 'Jama ustna', 'zebyG': 'Gorne zeby',
          'zebyD': 'Dolne zeby', 'jezyk': 'Jezyk', 'uchoL': 'Ucho.L', 'uchoR': 'Ucho.R', 'wlosy': 'Wlosy',
          'wasy': 'Wasy', 'rzesy': 'Rzesy'}


def smooth(a, b, t):
    f = np.clip((t-a)/(b-a), 0, 1)
    return (3-2*f)*f*f


def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE/'Zrodlo.fbx'), use_image_search=False, use_anim=False)
    m, rig = (next(o for o in bpy.context.scene.objects if o.type == t) for t in ('MESH', 'ARMATURE'))
    assert len(rig.data.bones) == 52 and len(m.data.polygons) == 28437
    mat, arm = m.matrix_world.copy(), rig.matrix_world.copy()
    m.parent = None
    m.matrix_parent_inverse = Matrix.Identity(4)
    for obj, world in ((m, mat), (rig, arm)):
        obj.data.transform(world)
        obj.matrix_world = Matrix.Identity(4)
    m.parent = rig
    m.name = m.data.name = NAME
    rig.name = rig.data.name = 'Szkielet'
    bpy.context.view_layer.update()
    image = next(n.image for n in m.active_material.node_tree.nodes if n.type == 'TEX_IMAGE')
    (OUT/(NAME+'_Kolor.png')).write_bytes(image.packed_file.data)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for name, off in (('EyeCentre', (0, 0, 0)), ('EyeAxis', (0, -.045, 0)), ('EyeUp', (0, 0, .045))):
        b = rig.data.edit_bones.new(name)
        b.head = Vector(EYES)+Vector(off)
        b.tail = b.head+Vector((0, 0, .015))
        b.parent = rig.data.edit_bones['Head']
        b.use_deform = False
    bpy.ops.object.mode_set(mode='OBJECT')
    return m, rig, image


class Atlas:
    """Colours of the scan, to tell skin, paper hair and cloth apart."""

    def __init__(self, image):
        self.w, self.h = image.size
        self.px = np.array(image.pixels[:], np.float32).reshape(self.h, self.w, -1)[..., :3]

    def at(self, uv):
        uv = np.asarray(uv)
        x = np.clip((uv[..., 0]*self.w).astype(int), 0, self.w-1)
        y = np.clip((uv[..., 1]*self.h).astype(int), 0, self.h-1)
        return self.px[y, x]


def behead(bm, atlas):
    """Take the scanned head off above the collar: skin, paper hair and the broken mouth."""
    uv = bm.loops.layers.uv.active
    faces = list(bm.faces)
    UV = np.array([[l[uv].uv[:] for l in f.loops] for f in faces])
    P = np.array([[v.co[:] for v in f.verts] for f in faces])*1000
    bar = np.array([[1/3]*3, [.6, .2, .2], [.2, .6, .2], [.2, .2, .6]])
    colour = atlas.at(np.einsum('kb,tbj->tkj', bar, UV)).mean(1)
    r, g, b = colour.T
    saturation = (colour.max(1)-colour.min(1))/(colour.max(1)+1e-6)
    x, y, z = P.mean(1).T
    skin = (saturation > .24) & (r > b+.10) & (r > .40) & (g > .28)
    grey = (saturation < .24) & (r > .42) & (z > 1517)
    cloth = ((b > r+.02) | ((r > .2) & (g < .27) & (b < .36))) & (z < 1552)
    remove = (((z > 1436) & (skin | grey) & ~cloth) | (z > 1549)) & (abs(x) < 130)
    bmesh.ops.delete(bm, geom=[faces[i] for i in np.nonzero(remove)[0]], context='FACES')
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=1e-6)
    # small islands left over from the hair
    seen, drop = set(), []
    for start in bm.verts:
        if start in seen:
            continue
        seen.add(start)
        island, queue = [start], [start]
        while queue:
            v = queue.pop()
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in seen:
                    seen.add(w)
                    island.append(w)
                    queue.append(w)
        if len(island) < 400 and min(v.co.z for v in island) > 1.40:
            drop += island
    bmesh.ops.delete(bm, geom=drop, context='VERTS')


def patch(bm):
    """Replace the untextured caps of the scanner and close its missing triangles."""
    uv = bm.loops.layers.uv.active
    caps = [f for f in bm.faces if max(l[uv].uv.y for l in f.loops) < .004]
    bmesh.ops.delete(bm, geom=caps, context='FACES')
    old = set(bm.faces)
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=9)
    new = [f for f in bm.faces if f not in old]
    bm.normal_update()
    for f in new:
        for l in f.loops:
            near = [k[uv].uv.copy() for k in l.vert.link_loops if k.face in old]
            if near:
                l[uv].uv = min(near, key=lambda q: sum((q-r).length for r in near))
        corners = [l[uv].uv.copy() for l in f.loops]
        if max((p-q).length for p in corners for q in corners) > .03:
            # A hole on a texture seam takes the colour of one side.
            o = f.loops[0].vert.co
            a = (f.loops[1].vert.co-o).normalized()
            b = f.normal.cross(a)
            for l in f.loops:
                l[uv].uv = corners[0]+Vector(((l.vert.co-o).dot(a), (l.vert.co-o).dot(b)))*.4
    bmesh.ops.triangulate(bm, faces=[f for f in new if len(f.verts) > 3])


def hem(bm, atlas):
    """Smooth the cut edge of the shirt collar instead of the teeth left by the scan."""
    uv = bm.loops.layers.uv.active

    def blue(f):
        q = sum((l[uv].uv for l in f.loops), Vector((0, 0)))/len(f.loops)
        r, _, b = atlas.at(q)
        c = f.calc_center_median()
        return b > r+.02 and b > .33 and c.z > 1.335 and abs(c.x) < .12 and c.y < .09

    shirt = [f for f in bm.faces if blue(f)]
    keep = set(shirt)
    for f in shirt:
        for e in f.edges:
            for g in e.link_faces:
                if g not in keep and sum(any(k in keep for k in d.link_faces if k is not g) for d in g.edges) >= 2:
                    keep.add(g)
    edges = list({e for f in keep for e in f.edges})
    bmesh.ops.subdivide_edges(bm, edges=edges, cuts=1, smooth=.6, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])

    def at_neck(e):
        return (min(v.co.z for v in e.verts) > 1.42 and max(abs(v.co.x) for v in e.verts) < .12
                and max(v.co.y for v in e.verts) < .115)

    rim = [e for e in bm.edges if e.is_boundary and at_neck(e)]
    line = {v: [e.other_vert(v) for e in rim if v in e.verts] for e in rim for v in e.verts}
    # Alternate steps in and out keep the collar from shrinking.
    for k in range(36):
        step = .5 if k % 2 == 0 else -.52
        moved = {v: v.co+step*((n[0].co+n[1].co)/2-v.co) for v, n in line.items() if len(n) == 2}
        for v, co in moved.items():
            v.co = co
    inner = {v for f in bm.faces if blue(f) for v in f.verts if v not in line and v.co.z > 1.35}
    for _ in range(5):
        moved = {v: v.co+.38*(sum((e.other_vert(v).co for e in v.link_edges), Vector())/len(v.link_edges)-v.co)
                 for v in inner}
        for v, co in moved.items():
            v.co = co


def read_head():
    data = np.load(SOURCE/'Glowa.npz')
    shapes = [str(s) for s in data['ksztalty']]
    parts = []
    for i, name in enumerate(data['czesci']):
        p = {k: data[f'{k}{i}'].astype(float) for k in ('X', 'UV', 'C', 'D')}
        p.update(name=str(name), kind=KINDS[str(data[f'M{i}'])], F=data[f'F{i}'],
                 N=data[f'N{i}'].astype(float) if f'N{i}' in data.files else None)
        z = p['X'][:, 2]
        # The neck returns to its own size inside the collar.
        grow = 1+(SCALE-1)*(smooth(1462, 1520, z) if name == 'skora' else np.ones(len(z)))[:, None]
        p['X'] = (p['X']-CENTRE)*grow+CENTRE
        p['D'] = p['D']*grow
        parts.append(p)
    return parts, shapes


def vertex_normals(X, F):
    n = np.zeros_like(X)
    face = np.cross(X[F[:, 1]]-X[F[:, 0]], X[F[:, 2]]-X[F[:, 0]])
    for k in range(3):
        np.add.at(n, F[:, k], face)
    return n/(np.linalg.norm(n, axis=1, keepdims=True)+1e-12)


def creased(X, F, angle=115.):
    """Corner normals of the clothes. The two sides of a thin collar keep their own."""
    face = np.cross(X[F[:, 1]]-X[F[:, 0]], X[F[:, 2]]-X[F[:, 0]])
    unit = face/(np.linalg.norm(face, axis=1, keepdims=True)+1e-12)
    corners = np.argsort(F.ravel(), kind='stable')
    out = np.empty((F.size, 3))
    for c in np.split(corners, np.nonzero(np.diff(F.ravel()[corners]))[0]+1):
        f = c//3
        out[c] = (unit[f] @ unit[f].T > np.cos(np.radians(angle))) @ face[f]
    return out/(np.linalg.norm(out, axis=1, keepdims=True)+1e-12)


def occlusion(X, F, body, triangles, rays=72, reach=70.):
    """Share of the surroundings each point of the skin can see, with the collar in the way."""
    N = vertex_normals(X, F)
    tree = BVHTree.FromPolygons([tuple(p) for p in np.vstack([X, body])],
                                [tuple(f) for f in np.vstack([F, triangles+len(X)]).tolist()], all_triangles=True)
    d = np.random.default_rng(1).normal(size=(rays, 3))
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    out = np.ones(len(X))
    for i, (p, n) in enumerate(zip(X, N)):
        hidden = total = 0.
        for v in d:
            c = v @ n
            total += abs(c)
            hit = tree.ray_cast(p+n*.35, v if c > 0 else -v, reach)
            if hit[0] is not None:
                hidden += abs(c)*(1-hit[3]/reach)**.7
        if total > 1e-6:
            out[i] = max(.34, 1-.72*hidden/total)
    return out


def soften(a, F, rounds=14):
    """Even out a value over the mesh, so that shade never shows single triangles."""
    e = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0)
    n = len(a)
    count = np.bincount(e.ravel(), minlength=n).clip(1)
    for _ in range(rounds):
        a = .45*a+.55*(np.bincount(e[:, 0], a[e[:, 1]], n)+np.bincount(e[:, 1], a[e[:, 0]], n))/count
    return a


def join(m, parts, shapes):
    """One mesh: body, head, weights, both UV layers, shade and facial shapes."""
    me = m.data
    nb = len(me.vertices)
    body = np.array([v.co[:] for v in me.vertices])*1000
    tri = np.array([p.vertices[:] for p in me.polygons])
    uv = np.empty(len(me.loops)*2)
    me.uv_layers[0].data.foreach_get('uv', uv)
    names = [g.name for g in m.vertex_groups]
    start = np.cumsum([nb]+[len(p['X']) for p in parts])
    X = np.vstack([body]+[p['X'] for p in parts])
    F = np.vstack([tri]+[p['F']+s for p, s in zip(parts, start)])
    UV = np.concatenate([uv.reshape(-1, 3, 2)]+[p['UV'][p['F']] for p in parts])
    kind = np.concatenate([np.full(nb, CLOTH)]+[np.full(len(p['X']), p['kind']) for p in parts])

    # Shade from the lid, the collar and the mouth itself. The rest of the
    # light is Unity's. One vertex colour, stored below 1 to leave headroom.
    solid = [p for p in parts if p['kind'] == SKIN or p['name'] == 'jama']
    at = np.cumsum([0]+[len(p['X']) for p in solid])
    sx, sf = np.vstack([p['X'] for p in solid]), np.vstack([p['F']+a for p, a in zip(solid, at)])
    ao = occlusion(sx, sf, body, tri[body[tri].mean(1)[:, 2] > 1330])
    even = np.maximum(.46, soften(ao, sf))
    ao[:at[1]] = even[:at[1]]
    seen = {p['name']: ao[a:b] for p, a, b in zip(solid, at, at[1:])}
    shade = np.concatenate([np.ones(nb)]+[p['C']*seen.get(p['name'], 1.) for p in parts])

    # Weights of the scan for the body, head and neck by height for the skin.
    W = np.zeros((len(X), len(names)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    top = start[0]+len(parts[0]['X'])
    x, y, z = X[nb:top].T
    crown = np.interp(y, [-60, 20, 100], [1514, 1532, 1560])
    head = smooth(crown-46, crown, z)
    chest = .55*smooth(1492, 1448, z)*(1-head)
    W[nb:top, names.index('Head')] = head
    W[nb:top, names.index('Neck')] = 1-head-chest
    W[nb:top, names.index('UpperChest')] = chest
    W[top:, names.index('Head')] = 1.
    weak = np.sort(W, axis=1)[:, -4][:, None]
    W[W < np.maximum(weak, 1e-4)] = 0
    W /= W.sum(1, keepdims=True)

    new = bpy.data.meshes.new(NAME)
    new.from_pydata((X*.001).tolist(), [], F.tolist())
    m.data = new
    bpy.data.meshes.remove(me)
    new.name = NAME
    corner = F.reshape(-1)
    layer = new.uv_layers.new(name='UVMap')
    layer.data.foreach_set('uv', UV.reshape(-1).astype(np.float32))
    layer = new.uv_layers.new(name='Rodzaj')
    layer.data.foreach_set('uv', np.column_stack([kind[corner], np.zeros(len(corner))]).reshape(-1).astype(np.float32))
    colour = np.zeros((len(X), 4), np.float32)
    colour[:, 0] = np.clip(shade/1.25, 0, 1)
    colour[:, 3] = 1
    attr = new.color_attributes.new('Maska', 'FLOAT_COLOR', 'POINT')
    attr.data.foreach_set('color', colour.ravel())
    new.color_attributes.active_color = attr
    new.shade_smooth()
    normal = np.empty(len(X)*3)
    new.vertices.foreach_get('normal', normal)
    normal = normal.reshape(-1, 3)
    for p, s in zip(parts, start):
        if p['N'] is not None:
            normal[s:s+len(p['X'])] = p['N']
    normal = normal[corner]
    normal[:tri.size] = creased(body, tri)
    new.normals_split_custom_set(normal.tolist())
    m.vertex_groups.clear()
    for i, name in enumerate(names):
        g = m.vertex_groups.new(name=name)
        for v in np.nonzero(W[:, i])[0]:
            g.add([int(v)], float(W[v, i]), 'REPLACE')

    m.shape_key_add(name='Basis', from_mix=False)
    for k, name in enumerate(shapes):
        delta = np.vstack([np.zeros((nb, 3))]+[p['D'][k] for p in parts])
        key = m.shape_key_add(name=name, from_mix=False)
        key.data.foreach_set('co', ((X+delta)*.001).astype(np.float32).ravel())
        key.value = 0.
    if not any(q.type == 'ARMATURE' for q in m.modifiers):
        m.modifiers.new('Szkielet', 'ARMATURE').object = m.parent
    print('Mesh', len(X), len(F), 'body', nb, flush=True)
    return {p['name']: range(s, s+len(p['X'])) for p, s in zip(parts, start)}


def material(m):
    """Preview of MarianSkin.shader. It reads the textures of the game itself."""
    mat = bpy.data.materials.new(NAME)
    mat.use_nodes = True
    m.data.materials.append(mat)
    nt = mat.node_tree
    nt.nodes.clear()

    def node(kind, x, y, **values):
        n = nt.nodes.new('ShaderNode'+kind)
        n.location = (x, y)
        for k, v in values.items():
            setattr(n, k, v)
        return n

    def link(a, b):
        nt.links.new(a, b)

    def mix(f, a, b, x, y, blend='MIX'):
        n = node('MixRGB', x, y, blend_type=blend)
        for value, socket in zip((f, a, b), n.inputs):
            if hasattr(value, 'links'):
                link(value, socket)
            else:
                socket.default_value = value if isinstance(value, float) else (*value, 1)
        return n.outputs[0]

    uv = node('UVMap', -1300, 200, uv_map='UVMap')
    images = {}
    for i, name in enumerate(('Kolor', 'Twarz', 'Negatyw', 'Relief', 'Wstawki', 'Wlosy')):
        t = node('TexImage', -1050, 700-280*i)
        t.image = bpy.data.images.load(str(OUT/f'{NAME}_{name}.png'), check_existing=True)
        if name == 'Relief':
            t.image.colorspace_settings.name = 'Non-Color'
        link(uv.outputs[0], t.inputs[0])
        images[name] = t.outputs
    part = node('SeparateXYZ', -1050, -1050)
    link(node('UVMap', -1300, -1050, uv_map='Rodzaj').outputs[0], part.inputs[0])

    def is_kind(k):
        n = node('Math', -820, -1000-170*k, operation='COMPARE')
        link(part.outputs[0], n.inputs[0])
        n.inputs[1].default_value, n.inputs[2].default_value = k, .5
        return n.outputs[0]

    monster = node('Value', -820, 900)
    monster.label = 'Monster'
    driver = monster.outputs[0].driver_add('default_value').driver
    driver.type = 'AVERAGE'
    target = driver.variables.new().targets[0]
    target.id_type = 'KEY'
    target.id = m.data.shape_keys
    target.data_path = 'key_blocks["Monster"].value'
    amount = monster.outputs[0]
    grey = node('RGBToBW', -780, 720)
    link(images['Kolor'][0], grey.inputs[0])
    ash = mix(1., grey.outputs[0], (.21, .24, .27), -600, 720, 'MULTIPLY')
    cloth = mix(amount, images['Kolor'][0], ash, -400, 700)
    face = mix(amount, images['Twarz'][0], images['Negatyw'][0], -600, 380)
    colour = mix(is_kind(SKIN), cloth, face, -200, 500)
    colour = mix(is_kind(INSERT), colour, images['Wstawki'][0], 0, 400)
    hair = is_kind(HAIR)
    colour = mix(hair, colour, images['Wlosy'][0], 200, 300)
    shade = node('SeparateXYZ', 0, 0)
    link(node('VertexColor', -200, 0, layer_name='Maska').outputs[0], shade.inputs[0])
    light = node('Math', 200, 0, operation='MULTIPLY', use_clamp=True)
    link(shade.outputs[0], light.inputs[0])
    light.inputs[1].default_value = 1.25
    colour = mix(.75, colour, light.outputs[0], 400, 250, 'MULTIPLY')
    cover = node('Math', 400, -200, operation='MAXIMUM')
    inverse = node('Math', 200, -200, operation='SUBTRACT')
    inverse.inputs[0].default_value = 1
    link(hair, inverse.inputs[1])
    link(inverse.outputs[0], cover.inputs[0])
    link(images['Wlosy'][1], cover.inputs[1])
    relief = node('NormalMap', 400, -420, uv_map='UVMap')
    link(is_kind(SKIN), relief.inputs[0])
    link(images['Relief'][0], relief.inputs[1])
    surface = node('BsdfPrincipled', 700, 300)
    surface.inputs['Roughness'].default_value = .62
    surface.inputs['Specular IOR Level'].default_value = .3
    link(colour, surface.inputs['Base Color'])
    link(cover.outputs[0], surface.inputs['Alpha'])
    link(relief.outputs[0], surface.inputs['Normal'])
    link(surface.outputs[0], node('OutputMaterial', 1000, 300).inputs[0])


def editing_groups(m, ranges):
    # Blender-only selection sets. They are never used as skin weights.
    first, last = min(r.start for r in ranges.values()), max(r.stop for r in ranges.values())
    for name, ids in {'Glowa': range(first, last), **{LABELS[k]: r for k, r in ranges.items()}}.items():
        m.vertex_groups.new(name='Edytuj - '+name).add(list(ids), 1., 'REPLACE')
    m.vertex_groups.active_index = m.vertex_groups['Edytuj - Skora'].index
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = m
    m.select_set(True)
    m.active_shape_key_index = 1
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.overlay.show_overlays = False
            space.shading.type = 'MATERIAL'
            space.region_3d.view_distance = .36
            space.region_3d.view_rotation = (.70710678, .70710678, 0, 0)
            space.region_3d.view_perspective = 'ORTHO'
            space.region_3d.view_location = (0, -.045, 1.62)
        if area.type == 'PROPERTIES':
            area.spaces.active.context = 'DATA'


def export(m):
    # Stock FBX viewers need only one diffuse texture. MarianSkin.shader
    # finds the others in Resources and reads the part from the second UV.
    plain = bpy.data.materials.new(NAME+'_FBX')
    plain.use_nodes = True
    surface = next(n for n in plain.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    texture = plain.node_tree.nodes.new('ShaderNodeTexImage')
    texture.image = next(i for i in bpy.data.images if i.name.startswith(NAME+'_Kolor'))
    plain.node_tree.links.new(texture.outputs[0], surface.inputs['Base Color'])
    m.data.materials[0] = plain
    dest = OUT/(NAME+'.fbx')
    bpy.ops.export_scene.fbx(
        filepath=str(dest), axis_forward='-Z', axis_up='Y', object_types={'ARMATURE', 'MESH', 'EMPTY'},
        use_mesh_modifiers=False, add_leaf_bones=False, apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_step=1.,
        bake_anim_simplify_factor=0., colors_type='LINEAR', path_mode='STRIP', embed_textures=False)
    portable(dest, (NAME+'_Kolor.png').encode())
    print('Saved', dest)


def build():
    m, rig, image = load()
    atlas = Atlas(image)
    bm = bmesh.new()
    bm.from_mesh(m.data)
    behead(bm, atlas)
    patch(bm)
    hem(bm, atlas)
    bm.to_mesh(m.data)
    bm.free()
    parts, shapes = read_head()
    ranges = join(m, parts, shapes)
    bpy.data.images.remove(image)
    material(m)
    for tag, pos in (('Sole', (0, 0, 0)), ('Vertical', (0, 0, 1)), ('Forward', (0, -1, 0))):
        marker = bpy.data.objects.new(tag, None)
        bpy.context.collection.objects.link(marker)
        marker.location = pos
    animate(rig, m)
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.frame_set(0)
    scene.frame_end = 180
    bpy.context.preferences.filepaths.save_version = 0
    editing_groups(m, ranges)
    make_template(m)
    blend = str(SOURCE/(NAME+'.blend'))
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    bpy.ops.file.make_paths_relative()
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
    for group in list(m.vertex_groups)[::-1]:
        if group.name.startswith('Edytuj - '):
            m.vertex_groups.remove(group)
    m.active_shape_key_index = 0
    export(m)


if __name__ == '__main__':
    build()
