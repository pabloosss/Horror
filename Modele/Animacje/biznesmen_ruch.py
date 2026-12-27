"""Bake the same five Legacy clips onto the two businessmen. Blender 4.3.
All positions, including Stoi and Zegarek, are absolute cabin-local poses
except Chod, an in-place 1 m stride. +Z up and -Y forward in Blender.
"""
from pathlib import Path
import sys
from math import cos, sin, sqrt, pi, radians
import bpy
import numpy as np
from mathutils import Vector as V, Quaternion as Q, Matrix as M

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from helena import SIDES, FPS, ease, mix, rz, turn, bake
from fbx_paths import portable

# Each mark is a foot landing in Unity X/Z plus heading in degrees.
# The lateral stance and the distance from heel to ankle come from the rig.
# Step i makes contact on frame 1 + 13*i, with alternate feet planted.
STAND = (.89, .19, 173)
HALL = (-.22, 2.70, 180)
ENTRY = [HALL, (-.22, 2.38, 180), (-.22, 1.96, 180), (-.22, 1.52, 180),
         (-.21, 1.08, 173), (-.14, .72, 151), (.17, .43, 125), (.49, .27, 112),
         (.83, .29, 121), STAND, STAND]
EXIT = [STAND, (.918, .154, 202), (.78, .21, 271), (.54, .18, 296), (.23, .44, 310),
        (.02, .81, 341), (-.03, 1.30, 367), (.16, 1.76, 391), (.56, 2., 418),
        (1.01, 2.10, 448), (1.01, 2.10, 448)]


def walk(rest, label, t):
    """Plant one sole. Sweep, lift and roll the other. The head leads the turn."""
    loop = label == 'Chod'
    leaving = label == 'Wyjscie'
    marks = EXIT if leaving else ENTRY
    frame = min(10., max(0., (t*FPS-1)/13)) if not loop else t*FPS/13
    i = min(9, int(frame))
    u = frame - i
    swing = (1 if leaving else -1) * (1 if i%2 == 0 else -1)

    def landing(j):
        if loop:
            # Remove exactly one metre of forward travel over the two steps.
            return V((0., .5*(frame-.5-j), 0.)), 0
        x, z, yaw = marks[max(0,j)]
        return V((-x,-z,0)), yaw

    # Interpolate midpoint between consecutive contacts, preserving the
    # centre's speed through intermediate marks but easing in and out.
    def midpoint(j):
        a,b = landing(max(0,j)-1 if not loop else j-1), landing(j)
        return (a[0]+b[0])*.5, (a[1]+b[1])*.5

    c0, yaw0 = midpoint(i)
    c1, yaw1 = midpoint(i+1)
    v0 = (c1-midpoint(i-1)[0])*.5 if loop or i else V()
    v1 = (midpoint(i+2)[0]-c0)*.5 if loop or i<9 else V()
    center = c0.lerp(c1, ease(0,1,u)) + u*(1-u)*((1-u)*v0-u*v1)
    yaw = mix(yaw0, yaw1, ease(0,1,u))
    amp = 1. if loop else ease(0,1,frame)*(1-ease(8.7,10,frame))
    drive = 1. if loop else amp * (.34+.66*(
        ease(1.,3.8,frame) if leaving else 1-ease(7.,9.,frame)))
    center += rz(yaw) @ V((-.036*amp*swing*sin(pi*u), 0., -.008*amp+.006*drive*sin(pi*u)**2))
    if loop:
        lead = 0.
    elif leaving:
        lead = 26*ease(0,1,frame)*(1-ease(1.7,4.2,frame)) + 17*ease(3,5,frame)*(1-ease(7.5,9.5,frame))
    else:
        lead = -19*ease(2.7,4.8,frame)*(1-ease(4.8,6.6,frame)) + 21*ease(6,7.8,frame)*(1-ease(7.8,9.8,frame))

    feet = {}
    for side,k in SIDES:
        ankle = rest[side+'Foot']
        if k != swing:
            p, direction = landing(i)
            feet[k] = (p+rz(direction)@ankle, direction, 0)
            continue
        a,ya = landing(i-1)
        b,yb = landing(i+1)
        a += rz(ya)@ankle
        b += rz(yb)@ankle
        e = ease(.045,.97,u)
        height = sin(pi*e)*(.45+.55*min(1., (b-a).length/.64))
        angle = mix(ya,yb,e)
        tip = a.lerp(b, e) + rz(angle) @ V((.019*k*height, 0., .069*height))
        feet[k] = (tip, angle, height*(15-25*e))
    return center, yaw, feet, drive, amp, swing*cos(pi*u)*drive, lead


def legs(rest, p, hip, feet, amp):
    """Two rigid segments, knee pole following the actively turning foot."""
    if amp == 0: return
    items = []
    for side,k in SIDES:
        a,b,c = [side+n for n in ('UpperLeg','LowerLeg','Foot')]
        thigh, shin = rest[b]-rest[a], rest[c]-rest[b]
        ankle,angle,roll = feet[k]
        offset = p['Hips'] @ (rest[a]-rest['Hips'])
        radius = thigh.length+shin.length-.003*amp
        hip.z = min(hip.z, ankle.z+sqrt(max(0,radius**2-(hip+offset-ankle).xy.length_squared))-offset.z)
        items.append((a,b,c,thigh,shin,ankle,angle,roll,offset,k))
    for a,b,c,thigh,shin,ankle,angle,roll,offset,k in items:
        axis = ankle-hip-offset
        d = axis.length
        axis.normalize()
        rest_axis = (thigh+shin).normalized()
        neutral = (thigh-rest_axis*thigh.dot(rest_axis)).normalized()
        pole = rz(angle) @ neutral.lerp(V((.14*k,-1,0)),amp)
        pole = (pole-axis*axis.dot(pole)).normalized()
        x = (d*d+thigh.length_squared-shin.length_squared)/(2*d)
        upper = axis*x + pole*sqrt(max(0,thigh.length_squared-x*x))
        for name, vec, goal in ((a,thigh,upper),(b,shin,axis*d-upper)):
            rot = rz(angle)
            p[name] = (rot@vec).rotation_difference(goal) @ rot
        p[c] = p[c.replace('Foot','Toes')] = turn(angle,roll)


def pose(rest, label, t, height=None):
    watch = label == 'Zegarek'
    still = label in ('Stoi', 'Zegarek')
    if still:
        center, yaw = V((-STAND[0], -STAND[1], 0)), STAND[2]
        amp = drive = recoil = lead = 0.
    else:
        center,yaw,feet,drive,amp,recoil,lead = walk(rest,label,t)
    body = rz(yaw)
    hip = center + body@rest['Hips']
    p = {n: body for n in rest}
    p['Hips'] = turn(yaw-4*recoil,0,1.1*recoil)
    if not still:
        if height is not None: hip.z = height
        legs(rest,p,hip,feet,amp)
    for n,w in [('Spine',.3),('Chest',.64),('UpperChest',1.)]:
        p[n] = turn(yaw+(9*w-4)*recoil + .22*w*lead, w*4*drive, .8*recoil)
    tilt = 41 if watch else 4+.9*recoil
    look = -9 if watch else lead
    p['Neck'] = turn(yaw+look*.37, tilt*.35)
    p['Head'] = turn(yaw+look, tilt)
    for side,k in SIDES:
        # Match PassengerRig's sequential Aim calls, including the orientation
        # of the watch dial and finger curl axes from the original bind pose.
        p[side+'Shoulder'] = p['UpperChest']
        q = p['UpperChest']
        if watch and k == 1:
            targets = ((.31,-.92,-.22,-8),(-.80,-.59,.42,50),(-.91,-.40,.15,-5))
        else:
            cycle = k*recoil
            targets = ((k*(.35+.04*drive), .04-.28*cycle,-1,10*k),
                       (k*.1,-.27-.37*cycle,-1,0),
                       (-k*.04,-.25-.31*cycle,-1,0))
        joints = [side+n for n in ('UpperArm','LowerArm','Hand','MiddleProximal')]
        for joint, child, (x,y,z,twist) in zip(joints,joints[1:],targets):
            axis = q @ (rest[child]-rest[joint])
            direction = turn(yaw+2*recoil)@V((x,y,z)).normalized()
            q = Q(direction,radians(twist)) @ axis.rotation_difference(direction) @ q
            p[joint] = q
        for finger in ('Index','Middle','Ring','Little','Thumb'):
            q = p[side+'Hand']
            for part in ('Proximal','Intermediate','Distal'):
                if finger != 'Thumb':
                    q = q @ Q((0,1,0),radians(k*(21 if part=='Proximal' else 26)))
                p[side+finger+part] = q
    return hip,p


def gait_sampler(rig, label, frames):
    # The upper limit for the pelvis comes from the longest reach needed by
    # either leg. Anticipate heel strikes so the knees do not snap straight.
    rest = {b.name:b.head_local.copy() for b in rig.data.bones}
    loop = label == 'Chod'
    limit = np.array([pose(rest,label,f/FPS)[0].z for f in range(frames+1-int(loop))])
    heights = limit
    for _ in range(12):
        h = np.pad(heights, 1, mode='wrap' if loop else 'edge')
        heights = np.minimum(limit, (h[:-2]+2*h[1:-1]+h[2:])*.25)
        if not loop: heights[[0,-1]] = limit[[0,-1]]
    def sample(rest, label, t):
        return pose(rest,label,t,heights[round(t*FPS)%len(heights)])
    return sample


def export(body, rig, path, texture_name):
    """Export a bind-pose import in a clean scene, preserving skin weights."""
    path = Path(path)
    scene = bpy.context.scene
    scene.render.fps = FPS
    mw, rw = body.matrix_world.copy(), rig.matrix_world.copy()
    body.parent = None
    body.matrix_parent_inverse = M.Identity(4)
    for obj, transform in ((body,mw),(rig,rw)):
        obj.animation_data_clear()
        obj.data.transform(transform)
        obj.matrix_world = M.Identity(4)
    body.parent = rig
    bpy.context.view_layer.update()
    assert len(rig.data.bones) == 52 and body.modifiers[0].object == rig
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    rig.animation_data_create()
    for label,frames in [('Stoi',30),('Zegarek',30),('Chod',26),('Wejscie',132),('Wyjscie',132)]:
        sampler = pose if label in ('Stoi','Zegarek') else gait_sampler(rig,label,frames)
        bake(rig,body,label,frames,sampler)
    for label,position in [('Sole',(0,0,0)),('Vertical',(0,0,1)),('Forward',(0,-1,0))]:
        marker = bpy.data.objects.new(label,None)
        bpy.context.collection.objects.link(marker)
        marker.location = position
    rig.animation_data.action = None
    for bone in rig.pose.bones: bone.matrix_basis = M.Identity(4)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=False,
        axis_forward='-Z', axis_up='Y', object_types={'ARMATURE','MESH','EMPTY'},
        use_mesh_modifiers=False, add_leaf_bones=False, apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_step=1., bake_anim_simplify_factor=0.,
        path_mode='STRIP', embed_textures=False)
    portable(path, texture_name.encode())
