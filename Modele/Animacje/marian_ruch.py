"""Marian and Negatyw share these 30 Hz actions. Blender 4.3, +Z up, -Y front.
Wejscie/Postoj/Wyjscie use cabin coordinates. Chod is a one-metre in-place loop.
"""
import sys
from pathlib import Path
from math import sin, tau, pi

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from helena import SIDES, FPS, bake, ease, rz, turn
from biznesmen_ruch import legs, walk
from nasluchujacy import arm


STEP = 15
CROSSING = 10*STEP + 2
CLIPS = (('Wejscie', CROSSING), ('Postoj', 6*FPS),
         ('Wyjscie', CROSSING), ('Chod', 2*STEP))


def trajectory(rest, label, frame):
    # Reuse the businessman's footfalls at a more deliberate cadence.
    # Contact frames 16, 31, ... 151, with one still frame at each end.
    if label == 'Chod':
        return walk(rest, label, frame*13/(STEP*FPS))
    if label == 'Postoj':
        label, frame = 'Wejscie', CROSSING
    source = 1 + (frame-1)*13/STEP
    center, yaw, feet, drive, amp, swing, lead = walk(rest, label, source/FPS)
    # Leave room for his jacket next to the mirror. Apply the same spatial
    # adjustment to the foot targets, keeping each supporting foot stationary.
    for point in (center, feet[1][0], feet[-1][0]):
        point.x += .09*ease(.24, .65, -point.x)*(1-ease(.61, 1.06, -point.y))
    # The left shoe clears the right one during the turn out of the doorway.
    if label == 'Wyjscie' and 91 < frame < 106:
        feet[1][0].x += .045*sin(pi*(frame-91)/STEP)**2
    return center, yaw, feet, drive, amp, swing, lead


def pose(rest, label, t, height=None):
    f = round(t*FPS)
    center, yaw, feet, drive, _, swing, lead = trajectory(rest, label, f)
    idle = label == 'Postoj'
    phase = tau*t/6 if idle else 0.
    breath = .82*sin(phase*2) + .18*sin(phase)
    sway = sin(phase)
    # A quiet glance at the indicator, followed by a check of the camera.
    def glance(start, peak, release, end):
        return ease(start, peak, t)*(1-ease(release, end, t)) if idle else 0.
    up = glance(1.03, 1.52, 2.30, 2.92)
    down = glance(3.84, 4.42, 4.86, 5.57)
    hip = center + rz(yaw) @ (rest['Hips'] + Vector((.013*sway, 0, -.009+.0015*breath)))
    if height is not None:
        hip.z = height
    p = {'Hips':turn(yaw-3.4*swing, 0, 1.05*swing+.45*sway)}
    legs(rest, p, hip, feet, 1.)

    forward = 3.6 + 2.1*drive - .85*breath + 2.*down
    twist = 7.3*swing + .22*lead - 3.7*up
    roll = .95*swing - 1.1*sway
    for name,w in (('Spine',.28),('Chest',.64),('UpperChest',1.)):
        p[name] = turn(yaw - 3.4*swing + w*twist, forward*w, roll*w)
    gaze = yaw + .84*lead - 15*up + 2.1*sway
    pitch = 5.1 + .85*swing + 17*down - 12*up - .55*breath
    p['Neck'] = turn(.55*yaw+.45*gaze, .53*forward+.47*pitch, .5*roll)
    p['Head'] = turn(gaze, pitch, roll + 1.3*up)
    for side,k in SIDES:
        p[side+'Shoulder'] = p['UpperChest'] @ turn(0, 0, 4*k)
        cycle = k*swing
        # The forearm stays a little forward, the wrist trails the elbow.
        q = {}
        arm(rest, q, side, k, (
            (5-12*cycle+.8*breath, .46+.035*drive+.027*max(0., k*sway), 9.),
            (-12-16*cycle-1.6*drive+.7*breath, .025, 15.),
            (-8-12*cycle+.62*breath, -.098, 19.)),
            [a+.8*sway for a in (11,16,12)])
        thumb = q[side+'Hand']
        for part, flex in (('Proximal', 2.), ('Intermediate', 5.), ('Distal', 4.)):
            thumb = thumb @ rz(-k*(flex+.5*breath))
            q[side+'Thumb'+part] = thumb
        direction = rz(yaw+1.8*swing+.14*lead)
        for name, rotation in q.items():
            p[name] = direction @ rotation
    return hip, p


def animate(rig, body):
    """Bake the four actions after the generator sets up the bind pose."""
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.render.fps_base = 1.
    rig.animation_data_create()
    rest = {b.name:b.head_local.copy() for b in rig.data.bones}
    for label, frames in CLIPS:
        loop = label == 'Chod'
        # Anticipate heel strikes. Never raise the hips beyond the longer
        # leg's reach. Keep the two clip joins exactly at the authored pose.
        limit = np.array([pose(rest, label, i/FPS)[0].z
                          for i in range(frames+1-int(loop))])
        heights = limit
        for _ in range(12):
            values = np.pad(heights, 1, mode='wrap' if loop else 'edge')
            heights = np.minimum(limit, (values[:-2]+2*values[1:-1]+values[2:])*.25)
            if not loop:
                heights[[0,-1]] = limit[[0,-1]]

        def sample(rest, label, t):
            return pose(rest, label, t, heights[round(t*FPS) % len(heights)])

        bake(rig, body, label, frames, sample)
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
