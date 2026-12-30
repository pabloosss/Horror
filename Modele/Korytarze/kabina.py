"""The lift cabin. Origin: middle of the floor, same axes and sizes as before.

Doors, buttons, mirror and lamp keep their places in Winda.unity; only their
looks are built here. Every movable piece is a separate part.
"""
import math
import numpy as np
from klocki import Mesh, turn
import czesci as c
from czesci import NEAR, atlas

XW, ZB, ZF, TOP = 1.37, -1.33, 1.153, 2.49      # inner faces of the walls and ceiling
DOOR_X, DOOR_W, DOOR_H = -.22, 1.46, 2.16
PLATE = (.36, 1.25)
PANEL = (.925, 1.560, ZF)
BUTTON_X = -.092
# Height of each button from the middle of the plate. The lobby stands a little apart.
ROWS = {n: (-.495 if n == 0 else -.495 + .162 + .132 * (n - 1)) for n in range(8)}
RING, CAP = .055, .043


def wall_panels(length, top, seed, rail_gap=None, first=0.):
    """Mahogany sheets between slim brass strips, brass kick plate below. Faces -z."""
    m = Mesh(seed=seed)
    n = max(1, round(length / .56)); p = length / n
    m.add(c.prop(c.BLACK, lambda k: k.rect(0, 0, length, top, 0, "?", dens=.2)))
    for i in range(n):
        a, b = i * p + .010, (i + 1) * p - .010
        m.box(a, b, .150, top - .070, -.020, 0, "drewno", bevel=.004, skip="kf")
        # Book-matched veneer: every second sheet is turned over.
        m.rect(a + .004, .154, b - .004, top - .074, -.020, "fornir", uv=(0, 0, 1, 1) if i % 2 else (1, 0, 0, 1))
    for i in range(n + 1):
        x = min(max(i * p, .006), length - .006)
        m.box(x - .006, x + .006, .150, top - .070, -.016, 0, "mosiadz", bevel=.002, skip="k", dens=.5)
    m.box(0, length, 0, .150, -.024, 0, "mosiadz", "x", bevel=.004, skip="kb")
    m.sweep([(0, top - .070, 0), (length, top - .070, 0)], (0, 0, -1), [(0, 0), (0, .024), (.010, .030), (.040, .030), (.052, .042), (.070, .042), (.070, 0)], "drewno", side=-1)
    m.sweep([(0, .150, 0), (length, .150, 0)], (0, 0, -1), [(0, .020), (.004, .028), (.012, .028), (.016, .020)], "mosiadz", side=-1, dens=.5)
    return m


def handrail(length, off=.078, y=.925, r=.0205):
    m = Mesh(seed=int(length * 50))
    bend = .055
    path = [(0, y, -.018), (0, y, -off + bend)] + [(bend * (1 - math.cos(a)), y, -off + bend - bend * math.sin(a)) for a in np.linspace(.3, math.pi / 2, 5)]
    path += [(length - q[0], q[1], q[2]) for q in reversed(path)]
    m.tube(path, r, "mosiadz", 16)
    for x in (0, length):
        m.lathe([(0, 0), (.040, 0), (.040, .005), (.032, .011), (.024, .014), (0, .014)], "mosiadz", 22, (x, y, -.020), turn(-90, "x"))
    k = max(1, round(length / .85))
    for i in range(1, k):
        x = length * i / k
        m.tube([(x, y - .010, -.020), (x, y - .034, -.046), (x, y - .018, -off)], .0085, "mosiadz", 9)
        m.lathe([(0, 0), (.026, 0), (.026, .005), (.016, .010), (0, .010)], "mosiadz", 16, (x, y - .008, -.020), turn(-90, "x"))
    return m


def interior():
    m = Mesh(seed=900)
    # Floor: carpet in a brass-edged field, dark wood around.
    m.floor(-XW, ZB, XW, 1.250, -.004, "drewno", dens=.8)
    m.floor(-XW + .13, ZB + .13, XW - .13, ZF - .10, 0., "wykladzina")
    for a, b, d, e in ((-XW + .115, -XW + .13, ZB + .115, ZF - .085), (XW - .13, XW - .115, ZB + .115, ZF - .085)):
        m.box(a, b, -.006, .002, d, e, "mosiadz", "z", bevel=.002, skip="b", dens=.5)
    for a, b in ((ZB + .115, ZB + .13), (ZF - .10, ZF - .085)):
        m.box(-XW + .13, XW - .13, -.006, .002, a, b, "mosiadz", "x", bevel=.002, skip="b", dens=.5)
    # Walls. Right one stays plain behind the mirror.
    depth = ZF - ZB
    m.add(wall_panels(depth, TOP, 901), (-XW, 0, ZB), "+x")
    m.add(wall_panels(depth, TOP, 902), (XW, 0, ZF), "-x")
    m.add(wall_panels(2 * XW, TOP, 903), (XW, 0, ZB), "+z")
    m.add(handrail(depth - .34), (-XW, 0, ZB + .17), "+x")
    m.add(handrail(depth - .34), (XW, 0, ZF - .17), "-x")
    m.add(handrail(2 * XW - .44), (XW - .22, 0, ZB), "+z")
    # Ceiling: a coffer with two lamp covers.
    m.ceiling(-XW, ZB, XW, ZF, TOP, "drewno", dens=.7)
    zc = -.06
    for s in (-1, 1):
        x0, x1 = (-.80, -.012) if s < 0 else (.012, .80)
        m.sweep([(x0, TOP, zc - .66), (x0, TOP, zc + .66), (x1, TOP, zc + .66), (x1, TOP, zc - .66)], (0, -1, 0),
                [(0, .012), (.004, .026), (.022, .032), (.040, .026), (.046, 0)], "mosiadz", closed=True, side=1)
        m.sweep([(x0, TOP, zc - .66), (x0, TOP, zc + .66), (x1, TOP, zc + .66), (x1, TOP, zc - .66)], (0, -1, 0),
                [(0, .012), (.004, .026), (.022, .032), (.040, .026), (.046, 0)], "mosiadz", closed=True, side=-1, dens=.3)
    return m


def lamp_covers():
    m = Mesh(seed=910)
    zc = -.06
    for x0, x1 in ((-.756, -.056), (.056, .756)):
        for i in range(4):
            a, b = zc - .616 + 1.232 * i / 4, zc - .616 + 1.232 * (i + 1) / 4
            m.ceiling(x0, a, x1, b, TOP - .016, "pryzmat", dens=.4)
            m.glow[-1] = NEAR
    return m


def entrance():
    """Front wall with a stepped brass frame, sill and the housing of the indicator."""
    m = Mesh(seed=920)
    x0, x1, h = DOOR_X - DOOR_W / 2, DOOR_X + DOOR_W / 2, DOOR_H
    left, right = x0 + XW, XW - x1
    for a, w in ((-XW, left), (x1, right)):
        part = Mesh(seed=int(w * 100))
        part.add(c.prop(c.BLACK, lambda k: k.rect(0, 0, w, TOP, 0, "?", dens=.2)))
        part.box(.004, w - .004, .150, TOP - .070, -.018, 0, "drewno", bevel=.004, skip="kf")
        turns = w / .60
        part.rect(.008, .154, w - .008, TOP - .074, -.018, "fornir", uv=(.5 - turns / 2, 0, .5 + turns / 2, 1))
        part.box(0, w, 0, .150, -.024, 0, "mosiadz", "x", bevel=.004, skip="kb")
        part.sweep([(0, TOP - .070, 0), (w, TOP - .070, 0)], (0, 0, -1), [(0, 0), (0, .024), (.010, .030), (.040, .030), (.052, .042), (.070, .042), (.070, 0)], "drewno", side=-1)
        m.add(part, (a, 0, ZF))
    m.box(x0, x1, h, TOP - .070, ZF - .018, ZF, "drewno", "x", bevel=.004, skip="k")
    m.sweep([(x0, TOP - .070, ZF), (x1, TOP - .070, ZF)], (0, 0, -1), [(0, 0), (0, .024), (.010, .030), (.040, .030), (.052, .042), (.070, .042), (.070, 0)], "drewno", side=-1)
    frame = [(0, 0), (0, .036), (.010, .046), (.052, .046), (.060, .038), (.066, .038), (.074, .030), (.108, .030), (.116, .018), (.116, 0)]
    m.sweep([(x0, 0, ZF), (x0, h, ZF), (x1, h, ZF), (x1, 0, ZF)], (0, 0, -1), frame, "mosiadz", side=-1)
    # Jambs up to the door leaves.
    m.box(x0 - .03, x0, 0, h, ZF, 1.262, "mosiadz", skip="lbtfk"); m.box(x1, x1 + .03, 0, h, ZF, 1.262, "mosiadz", skip="rbtfk")
    m.box(x0, x1, h, h + .03, ZF, 1.262, "mosiadz", "x", skip="lrtfk")
    for i in range(7):
        z = 1.075 + .0395 * i
        m.box(x0, x1, -.006, .003, z, z + .032, "mosiadz", "x", bevel=.003, skip="b")
    # Indicator: black enamel in a brass surround, screws in the corners.
    ix, iy = DOOR_X, 2.325
    m.box(ix - .170, ix + .170, iy - .080, iy + .080, ZF - .062, ZF - .018, "mosiadz", "x", bevel=.008, skip="k")
    m.box(ix - .152, ix + .152, iy - .064, iy + .064, ZF - .0655, ZF - .060, "czern", "x", bevel=.003, skip="k")
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.lathe([(0, 0), (.0055, 0), (.0045, .003), (0, .0035)], "mosiadz", 10, (ix + sx * .160, iy + sy * .071, ZF - .062), turn(-90, "x"))
    return m


def panel():
    m = Mesh(seed=930)
    w, h = PLATE
    m.box(-w / 2, w / 2, -h / 2, h / 2, -.034, -.018, "mosiadz", bevel=.006, skip="k")
    m.rect(-w / 2 + .006, -h / 2 + .006, w / 2 - .006, h / 2 - .006, -.0344, "panel_windy", uv=(.006 / w, .006 / h, 1 - .006 / w, 1 - .006 / h))
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.lathe([(0, 0), (.0075, 0), (.0060, .004), (0, .0045)], "mosiadz", 12, (sx * (w / 2 - .022), sy * (h / 2 - .022), -.0344), turn(-90, "x"))
    for n, y in ROWS.items():
        # Knurled ring around each cap.
        m.lathe([(RING + .004, 0), (RING + .004, .004), (RING, .011), (RING - .006, .015), (CAP + .003, .015), (CAP + .001, .009)], "mosiadz", 40, (BUTTON_X, y, -.0344), turn(-90, "x"), dens=1.2)
    return m


def cap(n):
    """Slightly domed bakelite button. UV0 is its numeral in the atlas `Cyfry`."""
    m = Mesh(seed=940 + n)
    seg = 40
    u0, v0 = (n % 4) / 4, 1 - (n // 4 + 1) / 2
    prof = [(CAP, .004), (CAP, .014), (CAP * .93, .0185), (CAP * .72, .0205), (CAP * .36, .0215), (0, .0220)]
    g = m.new_group()
    def at(r, a, z): return (r * math.sin(a), r * math.cos(a), -z)
    def uv(p): return (u0 + (.5 + p[0] / CAP * .5) / 4, v0 + (.5 + p[1] / CAP * .5) / 2)
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
            q = [at(r0, a0, z0), at(r0, a1, z0), at(r1, a1, z1), at(r1, a0, z1)]
            if r1 == 0: q = q[:3]
            n3 = np.cross(np.subtract(q[1], q[0]), np.subtract(q[2], q[0]))
            mid = np.mean(q, 0) * (1, 1, 0) + (0, 0, -.03)
            if np.dot(n3, mid) < 0: q = q[::-1]
            m.face(q, "przycisk", uv=[uv(p) for p in q], group=g)
    return m


def door_leaf(side):
    """Brushed sheet with two shallow panels and a rubber edge. Leaf width 0.73 m, closing edge towards the middle."""
    m = Mesh(seed=950 + side)
    w, h = .73, DOOR_H
    z = -.024
    for (a, b, d, e) in ((-w / 2, -w / 2 + .085, 0, h), (w / 2 - .085, w / 2, 0, h)):
        m.rect(a, d, b, e, z, "stal", off=(.1, .2))
    for d, e in ((0, .22), (1.02, 1.12), (h - .16, h)):
        m.rect(-w / 2 + .085, d, w / 2 - .085, e, z, "stal", off=(.1, .2))
    for d, e in ((.22, 1.02), (1.12, h - .16)):
        m.panel(-w / 2 + .085, d, w / 2 - .085, e, [(0, 0), (.010, .007), (.016, .007), (.030, .0)], "stal", z)
        m.sweep([(-w / 2 + .125, d + .040, z), (-w / 2 + .125, e - .040, z), (w / 2 - .125, e - .040, z), (w / 2 - .125, d + .040, z)], (0, 0, -1), [(0, 0), (.002, .003), (.007, .003), (.009, 0)], "mosiadz", closed=True, dens=.5)
    m.box(-w / 2, w / 2, 0, h, z, .024, "stal", skip="f", dens=.35)
    x = w / 2 if side < 0 else -w / 2
    m.add(c.prop(c.BLACK, lambda k: k.box(x - .007, x + .007, 0, h, z - .004, .024, "?", bevel=.003, skip="b")))
    return m


def mirror_frame():
    """Around the pane at x = 1.325, 2.14 x 1.24 m, facing -x. Local origin: middle of the pane."""
    m = Mesh(seed=960)
    w, h = 2.14 / 2, 1.24 / 2
    prof = [(-.004, .002), (.002, .010), (.010, .012), (.016, .022), (.030, .030), (.050, .032), (.066, .026), (.074, .014), (.082, .012), (.086, .004), (.086, -.045)]
    path = [(-w, -h, 0), (-w, h, 0), (w, h, 0), (w, -h, 0)]
    m.sweep(path, (0, 0, -1), prof, "mosiadz", closed=True, side=-1)
    m.add(c.prop(c.BLACK, lambda k: k.rect(-w, -h, w, h, .004, "?", dens=.2)))
    return m


PARTS = dict(Wnetrze=interior, Lampa=lamp_covers, Wejscie=entrance, Panel=panel, RamaLustra=mirror_frame)


def build():
    """name -> (mesh in its own axes, position, rotation) in cabin space, doors closed."""
    out = {k: (f(), (0, 0, 0), None) for k, f in PARTS.items()}
    out["Panel"] = (panel(), PANEL, None)
    out["RamaLustra"] = (mirror_frame(), (1.325, 1.68, -.05), "-x")
    for n, y in ROWS.items():
        out[f"Przycisk{n}"] = (cap(n), (PANEL[0] + BUTTON_X, PANEL[1] + y, PANEL[2] - .0344), None)
    for side, name in ((-1, "DrzwiLewe"), (1, "DrzwiPrawe")):
        out[name] = (door_leaf(side), (DOOR_X + side * .365, 0, 1.297), None)
    return out


def arrays(parts):
    out = [Mesh().add(m, at, rot).arrays() for m, at, rot in parts.values()]
    part = np.concatenate([np.full(len(a["pos"]), i) for i, a in enumerate(out)])
    joined = {k: np.concatenate([a[k] for a in out]) for k in out[0]}
    joined["part"] = part
    return joined


LAMP = dict(kind="area", pos=(0, TOP - .03, -.06), look=(0, -1, 0), size=(1.5, 1.22), power=34., color=(1., .80, .58), group="near")

if __name__ == "__main__":
    p = build()
    for k, (m, at, rot) in p.items(): print(k, len(m.arrays()["pos"]), at)
