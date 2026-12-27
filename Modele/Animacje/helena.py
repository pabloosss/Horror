"""Blender 4.3: blender -b -t 4 -P Modele/Animacje/helena.py
Use -- Helena or -- Usmiech for one rig. Distances are in metres.
Razem uses the cabin origin. Other clips use the passenger's standing mark.
Footprints use Unity X/Z. The Blender figure faces -Y, anatomical left is +X.
"""
from math import radians, pi, sin, cos, sqrt
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector as V, Quaternion as Q, Matrix as M

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'Modele/Meshy/Helena'
OUT = ROOT / 'Horror/Assets/Resources/Helena'
FPS = 30
SIDES = (('Left', 1), ('Right', -1))
UP = V((0, 0, 1))
sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from fbx_paths import portable


def ease(a, b, t):
    x = max(0., min(1., (t-a)/(b-a)))
    return x*x*(3-2*x)


def mix(a, b, t):
    return a+(b-a)*t


def rz(angle):
    return Q(UP, -radians(angle))


def turn(yaw, nod=0., tilt=0.):
    return rz(yaw) @ Q((1, 0, 0), radians(nod)) @ Q((0, 1, 0), radians(tilt))


# Centre and toe direction of the successive landings. At most one shoe
# moves at a time, including the two short steps of the turn at the end.
STAND = (0., 0., 68)
HALL = (.15, 2.67, 183)
ENTRY = [HALL, (.13, 2.27, 183), (.10, 1.83, 183), (.08, 1.37, 183),
         (.05, .91, 183), (.03, .47, 182), (.15, .17, 135), STAND, STAND]
EXIT = [STAND, (.02, .10, 18), (.04, .45, 4), (.06, .90, 3),
        (.09, 1.35, 3), (.11, 1.82, 3), (.14, 2.28, 4), (.16, 2.73, 6),
        (.22, 3.16, 13), (.35, 3.55, 24), (.52, 3.88, 30)]


def footprint(mark, sign):
    x, z, yaw = mark
    return V((-x, -z, 0.)) + rz(yaw) @ V((sign*.092, 0., 0.)), yaw


# Separate routes through the same opening. These marks use the cabin origin
# for both characters. The second follows once the first has cleared the sill.
PAIR = [(-.59,1.79,164), (-.54,1.52,166), (-.465,1.16,171),
        (-.41,.78,173), (-.37,.39,146), (-.37,.02,68), (-.37,.02,68)]
FOLLOW = [(-1.31,1.855,115), (-.965,1.80,90), (-.54,1.72,119),
          (-.23,1.42,142), (-.064,1.075,125), (.27,.86,105), (.27,.86,105)]


def walk(t, leaving, route=None):
    marks = route or (EXIT if leaving else ENTRY)
    count = len(marks)-1
    frame = min(float(count), max(0., (t-.04)/.44))
    i = min(count-1, int(frame))
    u = frame - i
    # The first and penultimate landings use the foot on the inside of the pivot.
    moving = (1 if i % 2 == 0 else -1) * (1 if leaving else -1)
    a, ya = footprint(marks[max(0, i-1)], moving)
    b, yb = footprint(marks[i+1], moving)
    fixed, yf = footprint(marks[i], -moving)
    sweep = ease(.04, .97, u)
    flight = sin(pi*sweep)
    pos = a.lerp(b, sweep)
    pos += rz(mix(ya, yb, sweep)) @ V((.022*moving*flight, 0., .064*flight))
    feet = {moving: (pos, mix(ya, yb, sweep), flight*(16-27*sweep)),
            -moving: (fixed, yf, 0)}
    # Smooth pelvic path passes over the planted shoe. Arm and shoulder
    # swing follow distance, which also damps them during the turn.
    center = (a.lerp(b, u) + fixed)*.5
    yaw = .5*(yf+mix(ya, yb, ease(0, 1, u)))
    travel = min(1., (a-b).length/.68)
    amp = ease(0, .85, frame) * (1 if leaving else 1-ease(count-1.4, count, frame))
    swing = moving*cos(pi*u)*amp
    center += rz(yaw) @ V((-.025*moving*sin(pi*u), 0., .020*sin(pi*u)**2*travel))
    # Head leads the turn. Keep the gaze lowered on the way in.
    lead = -25*ease(count-3.5, count-2, frame)*(1-ease(count-2, count-.4, frame)) if not leaving else -18*sin(pi*min(1., frame/2))
    return feet, center, yaw, swing, amp, lead


def pose(rest, label, t):
    demon = label in ('Krok', 'Spojrzenie')
    if label in ('Pierwsza','Druga'):
        behind = label == 'Druga'
        feet, center, yaw, swing, amp, lead = walk(t-(.90 if behind else 0), False, FOLLOW if behind else PAIR)
    elif label in ('Wejscie', 'Wyjscie'):
        feet, center, yaw, swing, amp, lead = walk(t, label == 'Wyjscie')
    else:
        feet = {k: (*footprint(STAND,k), 0) for _, k in SIDES}
        center, yaw, swing, amp, lead = V(), 68., 0., 0., 0.
    phase = 2*pi*t/6 if label in ('Postoj', 'Spojrzenie') else 0
    breath = sin(phase*2) * .75 + sin(phase)*.25
    center += rz(yaw) @ V((.017*sin(phase), .003*breath, .002*breath))
    lean = step = curl = 0.
    if demon:
        # First the head turns. She shifts onto the right foot. Only the
        # left foot then advances. At contact the shoulders keep coming.
        at = t if label == 'Krok' else 4.5
        lean = ease(.5, 3.48, at)
        curl = ease(2.15, 3.58, at) + .21*sin(phase*2)
        step = ease(3.50, 4.09, at)
        weight = ease(3.55, 4.39, at)
        center = V((-.338*weight, .059*weight, -.022*lean - .016*weight + .003*breath))
        center += rz(85) @ V((-.041*ease(3.,3.55,at)*(1-weight),0,0))
        left, _, _ = feet[1]
        feet[1] = (left.lerp(V((-.553,-.015,0)), step)+UP*.081*sin(pi*step),
                   68+34*step, sin(pi*step)*(15-21*step))
        yaw = 68+21*lean+9*weight
    p = {}
    hip = rest['Hips'] + center
    hip.z -= .014 + .021*amp
    p['Hips'] = turn(yaw-5.0*swing, 0, 1.6*swing)
    # Two-link IK in world space with a forward, slightly outward pole.
    legs = []
    for side,k in SIDES:
        a,b,c = [side+n for n in ('UpperLeg','LowerLeg','Foot')]
        thigh, shin = rest[b]-rest[a], rest[c]-rest[b]
        place, angle, roll = feet[k]
        ankle = place+UP*rest[c].z
        base = p['Hips'] @ (rest[a]-rest['Hips'])
        reach = thigh.length+shin.length-.003
        hip.z = min(hip.z, ankle.z+sqrt(max(0,reach**2-(hip+base-ankle).xy.length_squared))-base.z)
        legs.append((a,b,c,thigh,shin,ankle,angle,roll,base,k))
    for a,b,c,thigh,shin,ankle,angle,roll,base,k in legs:
        axis = ankle-hip-base
        d = axis.length
        axis.normalize()
        pole = rz(angle) @ V((.075*k,-1,0))
        pole = (pole-axis*axis.dot(pole)).normalized()
        x = (d*d+thigh.length_squared-shin.length_squared)/(2*d)
        upper = axis*x + pole*sqrt(max(0,thigh.length_squared-x*x))
        for name, vec, goal in ((a,thigh,upper),(b,shin,axis*d-upper)):
            rot = rz(angle)
            p[name] = (rot@vec).rotation_difference(goal) @ rot
        p[c] = turn(angle,roll)
    thorax = 5+3*amp+.95*breath+lean*13+step*7
    for name,w in (('Spine',.28),('Chest',.64),('UpperChest',1.)):
        p[name] = turn(yaw+(11*w-5)*swing+lean*6*w, thorax*w, w*(1.6*sin(phase)+4*lean))
    gaze = yaw + lead - 6 - 4*sin(phase)
    down = 13 - 5*amp + 1.6*breath
    if demon:
        gaze = mix(gaze, 101, lean)
        down = mix(down, -1.5, lean)
    p['Neck'] = turn(mix(yaw,gaze,.48),mix(thorax,down,.48),5*lean)
    p['Head'] = turn(gaze, down, -2+13*lean-5*step+1.4*sin(phase))
    for side, k in SIDES:
        p[side+'Shoulder'] = p['UpperChest'] @ Q((0,1,0),radians(k*(8-12*lean)))
        arm = side+'UpperArm'
        elbow = side+'LowerArm'
        hand = side+'Hand'
        cycle = k*swing
        # Swing the arms opposite the lead knee. Lower T-pose arms with
        # palms inward before adding the swing, wrist lag and finger flexion.
        for name, nxt, spread, pitch, twist in (
            (arm, elbow, .22+.24*lean, 5-18*cycle-13*step*k, 9.),
            (elbow, hand, .035+.125*lean, -11-23*cycle-8*lean-19*step*k, 18.),
            (hand, side+'MiddleProximal', -.075+.09*lean, -6-17*cycle-15*step*k, 20.)):
            if name == hand and nxt not in rest: nxt = side+'IndexProximal'
            axis = rest[nxt]-rest[name]
            pitch += 1.9*sin(phase*2+k*.5)-1.9*sin(k*.5)
            direction = V((k*spread, sin(radians(pitch)), -cos(radians(pitch)))).normalized()
            rot = Q((1,0,0), radians(pitch)) @ axis.rotation_difference(-UP)
            rot = (rot@axis).rotation_difference(direction) @ rot
            p[name] = rz(yaw+3*cycle) @ Q(direction,radians(k*twist)) @ rot
        for f, finger in enumerate(('Index','Middle','Ring','Little')):
            q = p[hand]
            for j, part in enumerate(('Proximal','Intermediate','Distal')):
                name = side+finger+part
                flex = 10+f*3+curl*(12+j*4)+sin(phase)*2
                q = q @ Q((0,1,0),radians(k*flex))
                p[name] = q
    return hip,p


def bake(obj, body, label, frames, sampler=pose):
    action = bpy.data.actions.new(label)
    action.use_fake_user = True
    obj.animation_data.action = action
    bones = obj.data.bones
    rest = {b.name:b.head_local.copy() for b in bones}
    basis = {b.name:b.matrix_local.to_quaternion() for b in bones}
    previous = {}
    for f in range(frames+1):
        hip, rotations = sampler(rest, label, f/FPS)
        for bone in bones:
            n = bone.name
            if n not in rotations: continue
            q = rotations[n]
            if bone.parent: q = rotations[bone.parent.name].inverted() @ q
            local = basis[n].inverted() @ q @ basis[n]
            if n in previous: local.make_compatible(previous[n])
            previous[n] = local
            bp = obj.pose.bones[n]
            bp.rotation_mode = 'QUATERNION'
            bp.rotation_quaternion = local
            bp.keyframe_insert('rotation_quaternion', frame=f, group=n)
            if n == 'Hips':
                bp.location = basis[n].inverted() @ (hip-rest[n])
                bp.keyframe_insert('location', frame=f, group=n)
    # Match the actual soles, not the height of the foot bone.
    for f in range(frames+1):
        bpy.context.scene.frame_set(f)
        deps = bpy.context.evaluated_depsgraph_get()
        mesh = body.evaluated_get(deps).data
        points = np.empty(3*len(mesh.vertices),dtype=np.float32)
        mesh.vertices.foreach_get('co',points)
        floor = float(points[2::3].min())
        bp = obj.pose.bones['Hips']
        bp.location += basis['Hips'].inverted() @ V((0,0,.001-floor))
        bp.keyframe_insert('location', frame=f, group='Hips')
    print(label, frames/FPS, 'seconds')


def build(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.fps = FPS
    bpy.ops.import_scene.fbx(filepath=str(SRC/(name+'.fbx')), use_anim=False, use_image_search=False)
    body = next(o for o in s.objects if o.type == 'MESH')
    rig = next(o for o in s.objects if o.type == 'ARMATURE')
    demon = name == 'Usmiech'
    height = 1.71 if demon else 1.68
    corners = [body.matrix_world @ V(p) for p in body.bound_box]
    scale = height / (max(p.z for p in corners) - min(p.z for p in corners))
    # Apply the same rest transform to the mesh and the armature.
    mesh_basis, arm_basis = body.matrix_world.copy(), rig.matrix_world.copy()
    body.parent = None
    body.matrix_parent_inverse = M.Identity(4)
    for o,basis in ((body,mesh_basis),(rig,arm_basis)):
        o.data.transform(M.Scale(scale,4) @ basis)
        o.matrix_world = M.Identity(4)
    body.parent = rig
    body.name = name
    rig.name = 'Szkielet'
    bpy.context.view_layer.update()
    assert len(rig.data.bones) == 52 and body.modifiers[0].object == rig
    tex = next(n for n in body.active_material.node_tree.nodes if n.type == 'TEX_IMAGE')
    path = OUT/(name+'_Kolor.png')
    raw = tex.image.packed_file.data
    if not path.exists() or path.read_bytes() != raw: path.write_bytes(raw)
    tex.image = bpy.data.images.load(str(path), check_existing=False)
    # Measured in the original meshes. The three non-deforming locators
    # stay with the skull and make eye shading independent of FBX bone roll.
    ctx = bpy.context
    ctx.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    eye = V((-.0016,-.0457,.8829) if demon else (-.0016,-.0473,.8709))
    angle = -11.5 if demon else 0
    for tag,offset in [('EyeCentre',V()), ('EyeAxis',V((0,-.045,0))), ('EyeUp',turn(0,0,angle) @ V((0,0,.045)))]:
        bone = rig.data.edit_bones.new(tag)
        bone.head = (eye+offset)*scale
        bone.tail = bone.head + UP*.015
        bone.parent = rig.data.edit_bones['Head']
        bone.use_deform = False
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.animation_data_create()
    actions = [('Krok',135), ('Spojrzenie',180)] if demon else [('Wejscie',108),('Postoj',180),('Wyjscie',138)]
    for label,frames in actions: bake(rig, body, label, frames)
    role = 'Druga' if demon else 'Pierwsza'
    def twins(rest, label, t): return pose(rest, role, t)
    bake(rig, body, 'Razem', 108, twins)
    for tag,position in [('Sole',(0,0,0)), ('Vertical',(0,0,1)), ('Forward',(0,-1,0))]:
        locator = bpy.data.objects.new(tag,None)
        bpy.context.collection.objects.link(locator)
        locator.location = position
    rig.animation_data.action = None
    for bp in rig.pose.bones: bp.matrix_basis = M.Identity(4)
    ctx.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')), use_selection=False,
        axis_forward='-Z', axis_up='Y', object_types={'ARMATURE','MESH','EMPTY'},
        use_mesh_modifiers=False, add_leaf_bones=False, apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=0.,
        path_mode='STRIP', embed_textures=False)
    portable(OUT/(name+'.fbx'), path.name.encode())
    print(name,len(body.data.polygons),'triangles',height,'metres')


if __name__ == '__main__':
    for actor in (sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else ['Helena','Usmiech']):
        assert actor in ('Helena', 'Usmiech')
        build(actor)
