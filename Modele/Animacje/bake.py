"""Blender 4.3: blender -b --factory-startup --python-exit-code 1 -P bake.py
Append -- Pielegniarka or -- Pajeczak to bake just one character.

Author motion in metres on the game's existing skeletons. We store rotations in
the character frame relative to the parent motion. Unity converts to the actual
imported bone axes once, without a Humanoid avatar or a second set of models.
"""
import math
from math import sin, cos, pi, tau, radians, sqrt
from pathlib import Path
import struct
import sys
import bpy
from mathutils import Vector, Quaternion, Euler

ASSETS = Path(__file__).resolve().parents[2] / "Horror/Assets/Resources/Monsters"
RATE = 30
SIDES = (("Left", 1), ("Right", -1))
ROOT = "Hips"
# Each tuple gives the times of successive foot plants and forward distances.
# Nurse hesitates on her bad foot. The other creature bounds low in two bursts.
STEPS = {
    False: [(0, 0), (.51, .35), (1.05, .72), (1.35, 1.24),
            (1.61, 1.78), (1.86, 2.30), (2.12, 2.76), (2.40, 2.57)],
    True: [(0, 0), (.29, .46), (.53, .97), (.95, 1.33),
           (1.17, 1.87), (1.40, 2.44), (1.61, 2.76), (1.80, 2.52)]
}

def vec(side=0, forward=0, up=0):
    return Vector((side, -forward, up))

def rot(pitch=0, roll=0, yaw=0):
    return Euler(tuple(map(radians, (pitch, roll, yaw))), 'XYZ').to_quaternion()

def smooth(x):
    x = min(1., max(0., x))
    return x*x*(3-2*x)

def ramp(t, a, b):
    return smooth((t-a)/(b-a))

def curve(t, keys):
    # Cubic Hermite with zero slope at each reversal.
    if t <= keys[0][0]:
        return keys[0][1]
    def slope(i):
        if i <= 0 or i >= len(keys)-1:
            return 0
        a, b, c = keys[i-1:i+2]
        if (b[1]-a[1])*(c[1]-b[1]) <= 0:
            return 0
        return (c[1]-a[1])/(c[0]-a[0])
    for i, (a, v) in enumerate(keys[:-1]):
        b, w = keys[i+1]
        if t <= b:
            x = (t-a)/(b-a)
            return v+(w-v)*smooth(x)+(b-a)*x*(1-x)*((1-x)*slope(i)-x*slope(i+1))
    return keys[-1][1]

class Rig:
    def __init__(self, arm, spider):
        self.spider = spider
        self.joints = {b.name: arm.matrix_world @ b.head_local for b in arm.data.bones}
        self.parent = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
        self.names = [n for n in self.joints if not n.startswith('Bone_') or 25 <= int(n[-3:]) <= 59]
        self.steps = STEPS[spider]
        self.centres = [(0., 0.)] + [
            (self.steps[i][0], (self.steps[i][1]+self.steps[i-1][1])/2)
            for i in range(1, len(self.steps))]

    def set(self, name, orientation):
        self.q[name] = orientation.normalized()
        parent = self.parent[name]
        if parent:
            self.pos[name] = self.pos[parent] + self.q[parent] @ (self.joints[name]-self.joints[parent])

    def aim(self, a, b, direction, twist=0):
        axis = direction.normalized()
        self.set(a, Quaternion(axis, radians(twist)) @ (self.joints[b]-self.joints[a]).rotation_difference(axis))

    def foot(self, side, sign, t, move, lift):
        foot = self.joints[side+'Foot'].copy()
        height, pitch, forward = 0., 0., 0.
        for i in range(1 if sign == 1 else 2, len(self.steps), 2):
            end, land = self.steps[i]
            start = self.steps[i-1][0]
            if t < start:
                break
            if t >= end:
                forward = land
                continue
            x = (t-start)/(end-start)
            forward += (land-forward)*smooth(x)
            arc = sin(pi*x)**2
            height = arc*(.155 if self.spider else .065 if sign == -1 and i == 2 else .108)
            pitch = arc*((34*cos(pi*x)+7) if self.spider else (16*cos(pi*x)+3))
            break
        if sign == 1:
            # Back heel lifts on the final push, toes still anchored.
            height += .09*lift
            pitch += 25*lift
            forward += .035*lift
        foot += vec(sign*(.061 if self.spider else 0), forward-move, height)
        return foot, pitch

    def leg(self, side, sign, ankle, pitch, bend):
        a,b,c = [side+x for x in ('UpperLeg','LowerLeg','Foot')]
        hip = self.pos[ROOT] + self.q[ROOT] @ (self.joints[a]-self.joints[ROOT])
        L, M = (self.joints[a]-self.joints[b]).length, (self.joints[b]-self.joints[c]).length
        axis = (ankle-hip).normalized()
        d = min((ankle-hip).length, L+M-.00001)
        pole = vec(sign*bend, 1, 0)
        x = (d*d+L*L-M*M)/(2*d)
        knee = hip + axis*x + (pole-axis*axis.dot(pole)).normalized()*sqrt(max(0,L*L-x*x))
        self.aim(a, b, knee-hip)
        self.aim(b, c, ankle-knee)
        self.set(c, rot(pitch))
        self.set(side+'Toes', rot(pitch*.35))

    def pose(self, take, t):
        p = self.spider
        self.pos, self.q = {}, {}
        hunt = take == 'Approach'
        mirror = take == 'Glass'
        hit = take == 'Strike'
        h = self.steps[-1][0] if hit else (t if hunt else 0.)
        travelled = curve(h, self.centres)
        step = next((i-1+(h-self.steps[i-1][0])/(self.steps[i][0]-self.steps[i-1][0])
                     for i in range(1,len(self.steps)) if h < self.steps[i][0]),7.)
        gait = ramp(h,0,.24)*(1-ramp(step,6.21,7))
        quick = ramp(h,.88,1.3)
        phase = step*pi
        swing, weight = cos(phase)*gait, sin(phase)*gait
        # The same boundary pose joins Approach to Strike.
        clock = t if not hit else h+t
        w = tau*clock/4
        breath = sin(w*(3 if p else 2))
        shift = sin(w)
        tic = (ramp(clock%4,1.40,1.50)-ramp(clock%4,1.64,1.92)) if not (hunt or hit) else 0.
        wind = ramp(t,.01,.23) - ramp(t,.24,.51) if hit else 0.
        strike = curve(t, [(0,0),(.23,0),(.40,.66),(.52,1),(.64,.94),(.76,.97),(.96,.76)]) if hit else 0.
        # Delayed recoil keeps the wrist from stopping with the shoulder.
        claw = ramp(t,.31,.57)*(1-.18*ramp(t,.72,.96)) if hit else 0.
        show = ramp(t,.1,.97) if mirror else 0.
        snap = ramp(t,.91,1.05)-.24*ramp(t,1.19,1.45) if mirror else 0.
        crouch = (ramp(h,0,.35)-ramp(h,.69,1.07)) if p else (ramp(h,0,.48)-ramp(h,1.03,1.46))
        lower = (.155 if p else .029) + (.078 if p else .027)*crouch
        lower += (.082 if p else .040)*gait*cos(phase)**2 + (.111 if p else .08)*wind
        lower += (.012 if p else .045)*strike + (.025 if p else .027)*show
        lower -= .009*breath + (.105 if p else 0)*snap
        lateral = .018*shift - (.069 if p else .043)*weight + (.04 if p else -.038)*strike
        drive = .045*quick - .067*wind + (.275 if p else .24)*strike
        hipRot = rot(2*breath, 4*weight-1.6*shift, -7*swing+3*shift+8*strike)
        feet = [(s,k,*self.foot(s,k,h,travelled,strike)) for s,k in SIDES]
        pelvis = self.joints[ROOT] + vec(lateral,drive,-lower)
        for side,sign,ankle,_ in feet:
            up,knee,foot = [self.joints[side+n] for n in ('UpperLeg','LowerLeg','Foot')]
            length = (up-knee).length+(knee-foot).length-.004
            delta = hipRot @ (up-self.joints[ROOT])
            flat = (pelvis+delta-ankle).xy.length
            pelvis.z = min(pelvis.z, ankle.z+sqrt(max(.01,length**2-flat**2))-delta.z)
        self.pos[ROOT] = pelvis
        self.set(ROOT, hipRot)
        for side,sign,ankle,pitch in feet:
            self.leg(side, sign, ankle, pitch, .54 if p else .105)

        lean = (24 if p else 5) + 2.4*breath + (12 if p else 7)*crouch + 9*quick + 8*wind
        lean += (-2 if p else 12)*strike + (-13 if p else 4)*show + 5*snap
        tilt = (-6 if p else 4) + 3*shift - 6*weight + 9*wind - 8*strike
        turn = 11*swing + 5*shift - 15*wind + (3 if p else 14)*strike + 11*show
        for n,f in [('Spine',.36),('Chest',.76),('UpperChest',1)]:
            self.set(n,rot(lean*f,tilt*f,turn*f))
        head = (7 if p else 2) + 3*breath + 11*wind - (11 if p else -4)*strike - (7 if p else 0)*show
        cock = (7 if p else -9) + 4*shift + (14 if p else -19)*tic + (17 if p else 33)*snap
        look = 4*sin(2*w) + (19 if p else -16)*show + (-22 if p else 20)*snap
        self.set('Neck', rot(.48*(head+lean), .47*(tilt+cock), .5*(look+turn)))
        self.set('Head', rot(head, cock*(1-.83*strike), look))
        for side,k in SIDES:
            self.set(side+'Shoulder',rot(lean,tilt+k*(3*breath+7*wind-5*strike),turn-k*10*strike))
            if p:
                upper = vec(k*(.62+.54*wind+.11*breath), .12+.86*k*swing-.75*wind, -.93+.19*weight*k)
                elbow = vec(k*.15,.54+.15*breath+.34*k*swing,-.91)
                hand = vec(-k*.17,.26,-1)
                high = show*(.65+.35*k)
                upper = upper.lerp(vec(k*.92,.66,.05),high).lerp(vec(k*.54,1,.05),strike)
                elbow = elbow.lerp(vec(-k*.3,.81,.72),high).lerp(vec(-k*.17,1,.20),claw)
                hand = hand.lerp(vec(k*.23,.88,-.43),high).lerp(vec(-k*.23,1,-.25),claw)
            else:
                upper = vec(k*(.27+.055*shift+.32*wind),-.08+.53*k*swing-.49*wind,-1)
                elbow = vec(k*.10,.24+.11*breath+.44*k*swing+.42*quick,-1+.3*quick)
                hand = vec(-k*.11,.10+.14*shift,-1)
                # One hand rises towards the mouth in the glass. The other hangs loose.
                if k == 1:
                    upper = upper.lerp(vec(.19,.89,-.58),show)
                    elbow = elbow.lerp(vec(-.8,-.25,1),show) + vec(.04,.79,0)*sin(pi*show)
                    hand = hand.lerp(vec(-.13,-.05,1),show) + vec(0,.82,0)*sin(pi*show)
                else:
                    elbow = elbow.lerp(vec(-.58,.85,-.37),show)
                upper = upper.lerp(vec(k*.35,1,.12-.25*k),strike)
                elbow = elbow.lerp(vec(-k*.18,1,.35+.27*k),claw)
                hand = hand.lerp(vec(k*.04,.97,.20),claw)
            a,b,c = [side+x for x in ('UpperArm','LowerArm','Hand')]
            self.aim(a,b,upper, k*6)
            self.aim(b,c,elbow, k*(5-10*strike))
            # Follow the forearm's twist to avoid a 180 degree flip of the palm.
            axis = self.joints[side+'MiddleProximal'] - self.joints[c]
            current = self.q[b] @ axis
            self.set(c, current.rotation_difference(hand) @ self.q[b])
            for i,finger in enumerate(('Index','Middle','Ring','Little','Thumb')):
                q = self.q[c]
                curl = 7+5*sin(2*w+i*.44)+12*wind+18*claw
                if mirror and not p and k == 1:
                    curl += (0 if i == 0 else 31)*show
                for joint in ('Proximal','Intermediate','Distal'):
                    name = side+finger+joint
                    q = q @ (rot(0,k*curl*.36,0) if finger=='Thumb' else rot(-curl,0,0) if p else rot(0,k*curl,0))
                    self.set(name,q)
        if not p:
            # Seven strips of the uniform follow the corresponding thigh with a lag.
            for j,top in enumerate(range(29,60,5)):
                k = [-1,1,0,-.55,.55,-1,1][j]
                leg = 'LeftUpperLeg' if k>0 else 'RightUpperLeg'
                for level in range(5):
                    flutter = sin(phase-.6*level)*gait + .32*sin(w*2-level*.47)
                    influence = abs(k)*(.75-.08*level)
                    base = rot(-4*strike+2*level*flutter,shift+1.6*k,1.4*weight)
                    self.set('Bone_%03d'%(top-level),base.slerp(self.q[leg],influence))
        return travelled, self.pos[ROOT]-self.joints[ROOT], self.q

def bake(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(ASSETS/(name+'.fbx')),use_anim=False,use_image_search=False)
    arm, = [o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    rig = Rig(arm,name=='Pajeczak')
    output = bytearray(b'ZMK1')
    def put(fmt,*v):
        output.extend(struct.pack('<'+fmt,*v))
    def label(s):
        data = s.encode('ascii')
        put('B',len(data))
        output.extend(data)
    takes = [('Idle',120), ('Glass',60), ('Approach',54 if rig.spider else 72), ('Strike',29)]
    put('BBB',RATE,len(rig.names),len(takes))
    for bone in rig.names:
        label(bone)
    for take,count in takes:
        label(take)
        put('H',count+1)
        previous = {}
        peak = (0,'')
        for frame in range(count+1):
            distance,pivot,pose = rig.pose(take,frame/RATE)
            # Blender (left, back, up) -> character (right, up, forward).
            put('ffff',distance,-pivot.x,pivot.z,-pivot.y)
            for n in rig.names:
                parent = rig.parent[n]
                dq = pose[parent].inverted() @ pose[n] if parent else pose[n]
                if n in previous:
                    dq.make_compatible(previous[n])
                    angle = math.degrees(dq.rotation_difference(previous[n]).angle)
                    peak = max(peak,(round(angle,2),n))
                previous[n] = dq
                put('hhhh',*(round(c*32767) for c in (dq.x,-dq.z,dq.y,dq.w)))
        print(name,take,count+1,'peak angle per frame',peak)
    target = ASSETS / (name + 'Ruch.bytes')
    if not target.exists() or target.read_bytes() != output:
        target.write_bytes(output)

if __name__ == '__main__':
    characters = ('Pielegniarka', 'Pajeczak')
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if args and (len(args) != 1 or args[0] not in characters):
        raise ValueError('Po -- podaj jedną nazwę: Pielegniarka lub Pajeczak.')
    for character in args or characters:
        bake(character)
