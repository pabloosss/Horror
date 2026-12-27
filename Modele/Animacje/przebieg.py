"""Distance-driven sprint for Blender, metres, +Z up, -Y travel, L on +X.

pose(d, gaze) and rest() return {name: (head, tail, world_delta)}. The unit
quaternion maps the bind axis to the posed axis, independently of bone roll.
There is no forward root travel. External motion is (0, -d, 0). For another
T-pose, pass a bind mapping with the same keys to both functions. All limb
lengths, joint offsets and the reference height then follow the new rig.
"""
from math import cos, sin, sqrt, radians, tau
from mathutils import Vector, Quaternion

STEP = 1.23              # metres per footfall at 4.1 m/s, 18 frames at 60 Hz
STRIDE = 2 * STEP
STANCE = .77             # distance with the forefoot planted
LOOK = 80.0              # degrees, positive gaze looks towards anatomical right
SIDES = (('L', 1), ('R', -1))


def _point(u, v, depth):
    return Vector(((u - 576) / 828, depth / 828, (1630 - v) / 828))


def _reference():
    def chain(names, points, side=1):
        p = [_point(576 + side*(u-576), v, y) for u, v, y in points]
        return dict(zip(names, zip(p, p[1:])))

    bind = chain(('Pelvis', 'Spine', 'Chest', 'Neck', 'Head'), [
        (576, 786, 0), (576, 658, 0), (576, 518, -3), (576, 379, -5),
        (576, 281, -14), (576, 82, -23)])
    for s, k in SIDES:
        bind.update(chain((s+'Arm', s+'Forearm', s+'Hand'), [
            (740, 402, 0), (897, 438, 5), (1030, 452, -5), (1145, 520, -23)], k))
        bind.update(chain((s+'Thigh', s+'Shin', s+'Foot'), [
            (652, 787, 0), (671, 1156, -19), (655, 1513, 0), (673, 1602, -126)], k))
    return bind


BIND = _reference()


def rest(bind=BIND):
    return {name: (a.copy(), b.copy(), Quaternion()) for name, (a, b) in bind.items()}


def _axis(bind, name):
    return bind[name][1] - bind[name][0]


def _turn(pitch, tilt, yaw):
    # Roll about the sightline first so head tilt does not change the gaze angle.
    return (Quaternion((0, 0, 1), radians(yaw)) @ Quaternion((1, 0, 0), radians(pitch))
            @ Quaternion((0, 1, 0), radians(tilt)))


def _track(u, keys):
    """Cubic Hermite segments. Derivatives are with respect to distance."""
    for (a, v, dv), (b, w, dw) in zip(keys, keys[1:]):
        if u <= b:
            x = (u-a)/(b-a)
            return v + (w-v)*x*x*(3-2*x) + (b-a)*x*(1-x)*((1-x)*dv - x*dw)
    return keys[-1][1]


# During recovery the heel first kicks back, folds under the thigh, then
# reaches forward. Both ends of the Y curve have ground speed and zero lift.
_SWING_Y = ((STANCE, STANCE, 1.), (1.045, .928, 0.), (1.36, .708, -1.5),
            (1.78, .008, -1.37), (2.18, -.201, 0.), (STRIDE, 0., 1.))
_SWING_Z = ((STANCE, 0., 0.), (1.04, .165, .94), (1.36, .402, 0.),
            (1.77, .246, -.49), (2.14, .092, -.30), (STRIDE, 0., 0.))
_ROLL = ((0., 5., -41.), (.18, 0., 0.), (.37, 0., 0.), (.61, 17., 148.),
         (STANCE, 45., 162.), (1.12, 81., 0.), (1.51, 61., -81.),
         (1.95, 21., -67.), (2.19, 13., -24.), (STRIDE, 5., -41.))


def _foot(bind, s, k, d, size):
    u = (d if k > 0 else d + STEP) % STRIDE
    start, end = bind[s+'Foot']
    pivot = Vector((end.x, end.y, 0.))
    travel = u if u <= STANCE else _track(u, _SWING_Y)
    lift = 0. if u <= STANCE else _track(u, _SWING_Z)
    roll = Quaternion((1, 0, 0), radians(_track(u, _ROLL)))
    # Roll the sole around a fixed point under the toes. Its world Y stays
    # constant throughout stance even if the body accelerates or turns.
    contact = Vector((k*(.093*size + .11*lift), travel-.402, size*lift))
    return contact + roll @ (start-pivot), roll


def _leg(out, bind, s, k, hip, ankle, roll):
    a, b, c = s+'Thigh', s+'Shin', s+'Foot'
    upper, lower = _axis(bind, a), _axis(bind, b)
    axis = ankle-hip
    d = axis.length
    axis.normalize()
    pole = Vector((.22*k, -1., 0.))
    pole = (pole - axis*axis.dot(pole)).normalized()
    x = (d*d + upper.length_squared - lower.length_squared) / (2*d)
    knee = hip + axis*x + pole*sqrt(max(0., upper.length_squared - x*x))
    out[a] = (hip, knee, upper.rotation_difference(knee-hip))
    out[b] = (knee, ankle, lower.rotation_difference(ankle-knee))
    out[c] = (ankle, ankle + roll @ _axis(bind, c), roll)


def _arm(out, bind, s, k, shoulder, phase, gaze):
    # Counter the leading knee. The elbow folds on the forward swing, while
    # the hanging wrist trails behind it and snaps inward as the arm reverses.
    swing = k*cos(phase + .67)
    lead = (1-swing)*.5
    rear = 26 + 51*swing + k*4*sin(phase) - 6*k*gaze
    fore = rear - 78 - 28*lead + 10*k*sin(phase+.33)
    wrist = -16 + 34*k*cos(phase+.12) - 6*k*gaze
    angles = ((s+'Arm', rear, .36 + .10*k*sin(phase+.4), 12.),
              (s+'Forearm', fore, .08 - .49*lead, 24.),
              (s+'Hand', wrist, -.10 - .14*lead, 36.))
    a = shoulder
    down = Vector((0., 0., -1.))
    for name, pitch, spread, pronation in angles:
        axis = _axis(bind, name)
        angle = radians(pitch)
        direction = Vector((k*spread, sin(angle), -cos(angle))).normalized()
        # Lower the T-pose arm first, then swing about the transverse axis.
        # This keeps palms facing inward through both ends of the stride.
        q = Quaternion((1, 0, 0), angle) @ axis.rotation_difference(down)
        q = (q @ axis).rotation_difference(direction) @ q
        q = Quaternion(direction, radians(k*pronation)) @ q
        b = a + q @ axis
        out[name] = (a, b, q)
        a = b


def pose(distance, gaze, bind=BIND):
    """Sample with gaze in [-1, 1]. Set it to +1 for a glance towards -X."""
    gaze = max(-1., min(1., gaze))
    phase = tau*(distance % STRIDE)/STRIDE
    loading = cos(phase - .78)
    bounce = sin(2*phase)
    size = bind['Pelvis'][0].z / BIND['Pelvis'][0].z
    pivot = Vector((.026*loading, -.032 + .008*sin(2*phase-.4),
                    .898 - .044*bounce + .005*loading)) * size
    pelvis = _turn(11 + 2*bounce, 3.6*loading, -9*cos(phase+.3))
    legs = []
    for s, k in SIDES:
        a, b = s+'Thigh', s+'Shin'
        offset = pelvis @ (bind[a][0] - bind['Pelvis'][0])
        foot, roll = _foot(bind, s, k, distance, size)
        # Keep a little flexion even on shorter target legs. Lower the pelvis
        # before solving either knee, preserving both lengths and sole contact.
        reach = _axis(bind, a).length + _axis(bind, b).length - .008*size
        horizontal = (pivot + offset - foot).xy.length_squared
        pivot.z = min(pivot.z, foot.z + sqrt(max(0., reach*reach-horizontal)) - offset.z)
        legs.append((s, k, offset, foot, roll))

    out = {}
    for s, k, offset, foot, roll in legs:
        _leg(out, bind, s, k, pivot+offset, foot, roll)

    turn = 13*cos(phase+.39) - 15*gaze
    lean = 39 + 4.2*sin(2*phase-.53) + 2*abs(gaze)
    head_yaw = -LOOK*gaze + 2.4*sin(phase-.22)*(1-abs(gaze))
    rotations = (
        ('Pelvis', pelvis),
        ('Spine', _turn(.73*lean, -2*loading, .48*turn)),
        ('Chest', _turn(lean, -6*loading + 3*gaze, turn)),
        ('Neck', _turn(.53*lean, 5*gaze, .53*head_yaw + .47*turn)),
        ('Head', _turn(4 + 2.8*sin(2*phase-.84), 12*gaze - 3.6*loading, head_yaw)))
    a = pivot
    for name, q in rotations:
        b = a + q @ _axis(bind, name)
        out[name] = (a, b, q)
        a = b
    for s, k in SIDES:
        shoulder = out['Chest'][0] + out['Chest'][2] @ (bind[s+'Arm'][0] - bind['Chest'][0])
        _arm(out, bind, s, k, shoulder, phase, gaze)
    return out
