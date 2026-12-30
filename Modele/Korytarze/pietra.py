"""Eight landings of the hotel. Local origin: middle of the lift door, floor level.

The player only ever looks through a 1.46 m wide door from 2.3 m behind it. Each
landing is composed for that view and for the mirror, which sees the left wall
right behind the door. Passengers use x -0.6..1.55 up to z = 4. Keep it empty.
"""
import math
import numpy as np
from klocki import Mesh, turn
import czesci as c
from czesci import HC, NEAR, FAR, REST, atlas

A, Z0 = 1.53, 1.496            # half width by the lift, corridor face of the lift wall
WARM, LAMP, COLD, MOON = (1., .66, .36), (1., .74, .47), (.80, .95, 1.), (.42, .60, 1.)
ROOM = lambda floor, i: atlas(1024 + ((i - 1) % 6) * 160, (floor - 1) * 128 + ((i - 1) // 6) * 64, 160, 64, pad=3)
SIGN = lambda floor: atlas(0, floor * 128, 1024, 128, pad=2)
DIGIT = lambda floor: atlas(18, floor * 128 + 14, 138, 100, pad=3)


class Landing:
    def __init__(self, floor):
        self.floor, self.m, self.lamps = floor, Mesh(seed=1000 + floor), []
        self.rest = []         # extra lights: windows, open rooms, the cabin
        self.pictures = []     # separate objects, some of them come alive
        self.probe = (0., 1.5, 5.5)

    # walls -----------------------------------------------------------------
    def left(self, x, z0, z1, doors=(), **k):
        self.m.add(c.wall(z1 - z0, [dict(x=d - z0, w=c.DOOR_W, h=c.DOOR_H) for d in doors], **k), (x, 0, z0), "+x")

    def right(self, x, z0, z1, doors=(), **k):
        self.m.add(c.wall(z1 - z0, [dict(x=z1 - d, w=c.DOOR_W, h=c.DOOR_H) for d in doors], **k), (x, 0, z1), "-x")

    def back(self, z, x0, x1, doors=(), window=None, **k):
        ops = [dict(x=d - x0, w=k.pop("door_w", c.DOOR_W), h=c.DOOR_H) for d in doors]
        if window:
            ops.append(dict(x=window[0] - x0, w=window[1], h=window[3], y=window[2]))
        self.m.add(c.wall(x1 - x0, ops, **k), (x0, 0, z))

    def on(self, side, part, along, y=0., wall=0., off=0., **k):
        """Hang a part on the wall at `wall`: L/R take z, E takes x."""
        at, rot = {"L": ((wall + off, y, along), "+x"), "R": ((wall - off, y, along), "-x"), "E": ((along, y, wall - off), "-z")}[side]
        self.m.add(part, at, rot, **k)

    def picture(self, side, key, w, along, y, wall, frame="zloto", tilt=0., view="front"):
        """Hung on a hook, so that the frame can swing. `view`: seen from the door or in the mirror."""
        at, rot = {"L": ((wall, y, along), "+x"), "R": ((wall, y, along), "-x"), "E": ((along, y, wall), "-z")}[side]
        h = w * c.FORMAT[key]
        self.pictures.append(dict(key=key, mesh=c.picture(key, w, frame), at=at, rot=rot, tilt=tilt, view=view, hook=h * .5 + .04,
                                  size=(w, h), alive=key in c.ALIVE))

    def put(self, part, x, z, spin=0., y=0., **k):
        self.m.add(part, (x, y, z), turn(spin), **k)

    # light -----------------------------------------------------------------
    def lamp(self, pos, power, glow, color=LAMP, radius=.07):
        self.lamps.append(dict(pos=tuple(map(float, pos)), power=power, color=color, radius=radius, group="near" if glow == NEAR else "far"))

    def sconce(self, side, along, wall, glow, y=1.76, power=9.):
        self.on(side, c.sconce(glow if power else (0, 0, 0)), along, y, wall)
        o = .165
        p = {"L": (wall + o, y + .16, along), "R": (wall - o, y + .16, along), "E": (along, y + .16, wall - o)}[side]
        if power:
            self.lamp(p, power, glow)

    def plafon(self, x, z, glow, power=11., y=HC):
        self.put(c.plafon(glow), x, z, y=y)
        self.lamp((x, y - .13, z), power, glow, radius=.10)

    # shells ----------------------------------------------------------------
    def lift_wall(self, half=A, half_r=None):
        """Seen edge-on from the cabin. The far side only matters for the light."""
        m, r = self.m, half_r or half
        w, h = .73, 2.16
        for a, b in ((-half, -w), (w, r)):
            m.add(c.prop(c.TAUPE, lambda k: k.rect(-b, 0, -a, HC, 0, "?", dens=.25)), (0, 0, Z0), "+z")
        m.add(c.prop(c.TAUPE, lambda k: k.rect(-w, h, w, HC, 0, "?", dens=.25)), (0, 0, Z0), "+z")
        # Shaft side, a dark strip above the lining when the doors slide open.
        for x0, y0, x1, y1 in ((-half, 0, -w - .02, HC), (w + .02, 0, r, HC), (-w - .02, h + .02, w + .02, HC)):
            m.add(c.prop(c.BLACK, lambda k: k.rect(x0, y0, x1, y1, 1.418, "?", dens=.15)))
        # Brass lining and a worn sill between the shaft doors and the carpet.
        m.box(-w - .03, -w, 0, h, 1.412, Z0 + .012, "mosiadz", bevel=.004, skip="lb")
        m.box(w, w + .03, 0, h, 1.412, Z0 + .012, "mosiadz", bevel=.004, skip="rb")
        m.box(-w - .03, w + .03, h, h + .03, 1.412, Z0 + .012, "mosiadz", "x", bevel=.004, skip="t")
        for i in range(4):
            m.box(-w, w, -.012, .002, 1.3585 + .034 * i, 1.3585 + .034 * i + .028, "mosiadz", "x", bevel=.003, skip="b")
        m.add(c.prop(c.BLACK, lambda k: k.floor(-w, 1.35, w, 1.50, -.008, "?", dens=.3)))

    def shell(self, z0, z1, x0, x1, floor="parkiet", y=-.006, dens=1.):
        m = self.m
        # Split long strips so that lightmap charts stay compact.
        n = max(1, round((z1 - z0) / 2.4))
        for i in range(n):
            a, b = z0 + (z1 - z0) * i / n, z0 + (z1 - z0) * (i + 1) / n
            m.floor(x0, a, x1, b, y if floor != "wykladzina" else 0., floor, 45 if floor == "parkiet" else 0, dens=dens)
            m.ceiling(x0, a, x1, b, HC, dens=dens * .8)

    def runner(self, z0, z1, x=0., half=.75):
        n = max(1, round((z1 - z0) / 2.4))
        for i in range(n):
            a, b = z0 + (z1 - z0) * i / n, z0 + (z1 - z0) * (i + 1) / n
            self.m.floor(x - half, a, x + half, b, 0., "chodnik", uv=(0, a, 1.5, b))
        self.m.add(c.prop(c.CHARCOAL, lambda k: k.box(x - half, x + half, -.0058, -.0004, z0, z1, "?", skip="tb")))

    def arch(self, z, inner, top=2.30, depth=.24, half=A, dado="boazeria", wood="drewno", pier=None, **k):
        """Two piers and a lintel between the lift lobby and the corridor."""
        m = self.m
        self.back(z, -half, -inner, dado=dado, wood=wood, cornice=False, **k)
        self.back(z, inner, half, dado=dado, wood=wood, cornice=False, **k)
        m.rect(-inner, top, inner, HC, z, "tapeta")
        m.add(c.wall(2 * half, (), dado=None, skirting=False, paper="?", trim=wood), (-half, 0, z))
        # Only the cornice of that last wall is wanted.
        for i in range(len(m) - 1, -1, -1):
            if m.mat[i] == "?":
                for q in (m.pts, m.uvs, m.mat, m.glow, m.dens, m.group):
                    del q[i]
        m.sweep([(-inner, -.008, z), (-inner, top, z), (inner, top, z), (inner, -.008, z)], (0, 0, -1), [(s * .72, t * 1.1 + .018 * (s > 0 or t > 0)) for s, t in c.CASING], wood, side=-1)
        m.box(-inner - .02, -inner, -.008, top, z - .018, z + depth, wood, skip="lbtfk"); m.box(inner, inner + .02, -.008, top, z - .018, z + depth, wood, skip="rbtfk")
        m.box(-inner, inner, top, top + .02, z - .018, z + depth, wood, "x", skip="lrtfk")
        for s in (-1, 1):      # panelled reveals
            f = "+x" if s < 0 else "-x"
            part = Mesh(seed=5)
            for y0, y1 in ((.16, .84), (.98, top - .10)):
                part.panel(.045, y0, depth - .03, y1, [(0, -.001), (.004, -.006), (.012, -.006), (.016, -.001)], wood)
            m.add(part, (s * inner, 0, z if s < 0 else z + depth), f)
        self.on("E", c.sign(SIGN(self.floor), 1.30), 0, top + .163, z)
        self.on("E", c.sign(DIGIT(self.floor), .205), (half + inner) / 2 - .035, 1.42, z)
        if pier:
            self.picture("E", pier, .285, -(half + inner) / 2 - .015, 1.375, z, "zloto" if pier != "hotel" else "foto")


def cabin_spill(l):
    """The cabin is always lit while the player can see the landing."""
    l.rest.append(dict(kind="area", pos=(.22, 2.44, -.06), look=(0, -1, 0), size=(1.5, 1.3), power=16., color=(1., .80, .58)))


def corridor(l, z_arch, inner, z_end, left, right, dado, wood="drewno", carpet="runner", lamps=(), top=2.30, lobby=8., pier=None, **k):
    """Lift lobby, arch, long corridor with numbered doors."""
    f = l.floor
    l.lift_wall()
    floor = "wykladzina" if carpet == "wykladzina" else "parkiet"
    l.shell(1.36, z_arch, -A, A, floor)
    l.left(-A, Z0, z_arch, dado=dado, wood=wood, **k)
    l.right(A, Z0, z_arch, dado=dado, wood=wood, **k)
    l.arch(z_arch, inner, top, dado=dado, wood=wood, pier=pier, **k)
    z1 = z_arch + .24
    l.shell(z_arch, z_end, -inner, inner, floor)
    l.left(-inner, z1, z_end, [d for d, *_ in left], dado=dado, wood=wood, **k)
    l.right(inner, z1, z_end, [d for d, *_ in right], dado=dado, wood=wood, **k)
    if carpet == "runner":
        l.runner(1.50, z_end - .12)
    for side, wall, doors in (("L", -inner, left), ("R", inner, right)):
        for z, num, *opt in doors:
            o = opt[0] if opt else {}
            l.on(side, c.door(f"{f}{num:02d}", wood, plate=ROOM(f, num), **o), z, 0, wall)
    for side, z, glow in lamps:
        l.sconce(side, z, {"L": -inner, "R": inner}[side], glow)
    # Above the passengers, just out of the player's sight.
    l.plafon(0, 2.80, NEAR, lobby)
    mid = (A + inner) / 2
    for s in (-1, 1):
        l.sconce("E", s * mid, z_arch, NEAR)


# ---------------------------------------------------------------------------
def pietro1():
    """Sage damask, brass lamps, moonlight behind the curtains at the end."""
    l = Landing(1)
    ze = 13.4
    corridor(l, 4.40, 1.05, ze, [(5.75, 1), (8.75, 3), (11.75, 5)], [(7.25, 2), (10.25, 4)], None,
             lamps=[("L", 7.25, FAR), ("R", 8.75, FAR), ("L", 10.25, FAR), ("R", 5.75, NEAR)], pier="portret")
    window_end(l, ze, 1.05, 1.16, "firana")
    l.put(c.fern(3, 1.05), .0, ze - .62)
    l.picture("L", "kwiaty", .56, 2.72, 1.70, -A, view="mirror")
    l.on("L", c.console(), 2.72, 0, -A)
    l.on("L", Mesh().add(c.doily(.14), (.24, 0, 0)).add(c.vase(), (.24, .001, 0)).add(c.letters(), (-.26, 0, 0)), 2.72, .80, -A, off=.17)
    l.on("E", c.switch(), 1.42, 1.22, 4.40)
    l.probe = (0, 1.5, 6.5)
    return l


def window_end(l, z, inner, w, view, curtain="zaslona", h=1.42, sill=.86, moon=26., heater=True, dado=None, wood="drewno"):
    l.back(z, -inner, inner, window=(0, w, sill, h), dado=dado, wood=wood, cornice=True)
    if view == "miasto":
        a = w / h
        # Crop the panorama so that the moon and the tower both stay in the frame.
        uh = .86; uw = uh * a * .5
        l.on("E", c.window(w, h, view, (.44 - uw / 2, .10, .44 + uw / 2, .10 + uh)), 0, sill, z)
    else:
        l.on("E", c.window(w, h), 0, sill, z)
        l.m.add(c.prop(c.NAVY, lambda k: k.rect(-w / 2, sill, w / 2, sill + h, z + .196, "?", dens=.2)))
        l.on("E", c.sheer(w + .12, sill + h - .02, 9, w, sill - .06, h), 0, .06, z, off=.115)
    top = sill + h + .13
    if curtain:
        for s in (-1, 1):
            l.on("E", c.drape(.44, top - .02, 4, s, gather=.42), s * (w / 2 + .10), .02, z, off=.15)
        l.m.tube([(-w / 2 - .36, top + .015, z - .165), (w / 2 + .36, top + .015, z - .165)], .013, "mosiadz", 10)
        for s in (-1, 1):
            l.m.ball(.026, "mosiadz", (s * (w / 2 + .37), top + .015, z - .165), 12, 8)
    if heater:
        l.on("E", c.radiator(12), 0, .02, z, off=.11)
    l.rest.append(dict(kind="area", pos=(0, sill + h / 2, z - .22), look=(0, -.25, -1), size=(w, h), power=moon, color=MOON))


def pietro2():
    """Marian's floor. Brick stripes and the photographs he left on the walls."""
    l = Landing(2)
    ze, h = 8.7, A
    l.lift_wall()
    l.shell(1.36, ze, -h, h, "wykladzina")
    l.left(-h, Z0, ze, [5.05, 7.45], dado="boazeria"); l.right(h, Z0, ze, [6.55], dado="boazeria")
    l.back(ze, -h, h, [0], dado="boazeria")
    for z, n in ((5.05, 1), (7.45, 3)): l.on("L", c.door(f"20{n}", plate=ROOM(2, n)), z, 0, -h)
    l.on("R", c.door("202", plate=ROOM(2, 2)), 6.55, 0, h)
    l.on("E", c.door("212", plate=ROOM(2, 12), light=(0, 0, 1)), 0, 0, ze)
    l.put(c.doormat(), 0, ze - .30)
    for key, x in (("miasto", -1.075), ("tramwaj", 1.075)):
        l.picture("E", key, .64, x, 1.50, ze, "foto")
    l.picture("L", "hotel", .50, 2.45, 1.62, -h, "foto", view="mirror")
    for key, z, w, tilt in (("palac", 3.20, .46, 0), ("ksiezyc", 3.92, .54, 0), ("most", 6.24, .60, -1.8)):
        l.picture("L", key, w, z, 1.60, -h, "foto", tilt)
    l.picture("R", "ksiezyc", .60, 5.1, 1.60, h, "foto")
    hanging_sign(l, 4.55)
    l.plafon(0, 3.15, NEAR, 13.); l.plafon(0, 6.35, FAR, 13.)
    l.sconce("E", -.68, ze, FAR, y=2.02, power=4.); l.sconce("E", .68, ze, FAR, y=2.02, power=4.)
    l.put(bench(), -h + .24, 6.24, 90)
    l.rest.append(dict(kind="area", pos=(0, .02, ze - .03), look=(0, .12, -1), size=(.85, .02), power=.30, color=WARM))
    l.probe = (0, 1.5, 5.4)
    return l


def hanging_sign(l, z, y=2.36, w=1.44):
    f = l.floor
    l.on("E", c.sign(SIGN(f), w, .022), 0, y, z)
    for s in (-1, 1):
        l.m.tube([(s * w * .40, y + w * .0625, z - .011), (s * w * .40, HC, z - .011)], .0045, "mosiadz", 6)


def bench(w=.95, d=.34, wood="drewno"):
    m = Mesh(seed=32)
    m.add(c.prop(c.OXBLOOD, lambda k: k.box(-w / 2, w / 2, .40, .47, -d / 2, d / 2, "?", "x", bevel=.026)))
    m.box(-w / 2 + .01, w / 2 - .01, .345, .405, -d / 2 + .015, d / 2 - .015, wood, "x", bevel=.004)
    for x in (-w / 2 + .05, w / 2 - .05):
        for z in (-d / 2 + .05, d / 2 - .05):
            m.tube([(x, .36, z), (x, 0, z)], [.020, .013], wood, 10)
    return m


def pietro3():
    """Helena's floor. Blue flowers, white panels, letters on the console."""
    l = Landing(3)
    ze, b = 9.3, 1.10
    corridor(l, 4.40, b, 7.85, [(5.70, 1)], [(6.80, 2)], "boazeria", wood="biel", lamps=[("L", 7.05, FAR), ("R", 5.45, NEAR)], pier="brzozy")
    # The corridor turns left behind the corner, towards light we cannot see.
    l.shell(7.85, ze, -4.6, b, "parkiet")
    l.runner(7.73, 8.62)
    l.right(b, 7.85, ze, dado="boazeria", wood="biel")
    l.back(ze, -4.6, b, dado="boazeria", wood="biel")
    l.m.add(c.wall(4.6 - b, (), dado="boazeria", wood="biel"), (-b, 0, 7.85), "+z")
    l.m.add(c.prop(c.CHARCOAL, lambda k: k.rect(0, 0, ze - 7.85, HC, 0, "?", dens=.2)), (-4.6, 0, 7.85), "+x")
    l.on("E", c.console(1.0, .34, .80, "drewno"), 0, 0, ze)
    l.picture("E", "kwiaty", .70, 0, 1.70, ze)
    top = Mesh().add(c.doily(.15), (-.02, 0, 0)).add(c.vase(seed=8), (-.02, .001, 0)).add(c.letters(), (.31, 0, -.02))
    l.on("E", top, 0, .80, ze, off=.17)
    l.sconce("E", -.62, ze, FAR, power=8.); l.sconce("E", .62, ze, FAR, power=8.)
    l.picture("L", "jezioro", .78, 2.62, 1.62, -A, view="mirror")
    l.put(c.fern(11, .95), -A + .30, 3.95)
    l.lamp((-3.3, 2.2, 8.6), 22., FAR, radius=.1)
    l.probe = (0, 1.5, 6.4)
    return l


def pietro4():
    """The businessman's floor. One door was left ajar."""
    l = Landing(4)
    ze = 14.6
    corridor(l, 4.40, 1.05, ze, [(6.35, 1, dict(ajar=34., hinge="r")), (9.35, 3), (12.35, 5)], [(5.55, 2), (8.0, 4), (11.0, 6)], "deski",
             lamps=[("R", 6.80, NEAR), ("L", 7.85, FAR), ("R", 9.5, FAR), ("L", 10.85, FAR)], carpet="wykladzina", pier="jelen_pion")
    l.back(ze, -1.05, 1.05, [0], dado="deski")
    l.on("E", c.door("7", style="gladkie"), 0, 0, ze)
    room(l, -1.05, 6.35)
    l.put(c.shoes(), .76, 5.16, -82)
    l.put(c.newspaper(), .70, 8.02, -72)
    l.picture("L", "morze", .78, 2.62, 1.62, -A, view="mirror")
    l.on("L", c.armchair(c.BOTTLE, "drewno"), 3.55, 0, -A, off=.42)
    l.on("L", c.ashtray(), 2.98, 0, -A, off=.26)
    l.on("E", c.switch(), 1.42, 1.22, 4.40)
    l.probe = (0, 1.5, 6.6)
    return l


def room(l, wall, z, depth=2.2, half=1.1):
    """A plain lit room behind an open door on the left."""
    m = l.m
    x0 = wall - .115
    box = [((x0, 0, z - half), "+z", 0, depth), ((x0 - depth, 0, z + half), "-z", 0, depth)]
    m.add(c.prop(c.STRAW, lambda k: k.rect(0, 0, depth, HC, 0, "?", dens=.2)), (x0, 0, z - half), "+z")
    m.add(c.prop(c.STRAW, lambda k: k.rect(0, 0, depth, HC, 0, "?", dens=.2)), (x0 - depth, 0, z + half), "-z")
    m.add(c.prop(c.STRAW, lambda k: k.rect(0, 0, 2 * half, HC, 0, "?", dens=.2)), (x0 - depth, 0, z - half), "+x")
    for a, b, y0 in ((z - half, z - c.DOOR_W / 2, 0), (z + c.DOOR_W / 2, z + half, 0), (z - c.DOOR_W / 2, z + c.DOOR_W / 2, c.DOOR_H)):
        m.add(c.prop(c.STRAW, lambda k: k.rect(0, y0, b - a, HC, 0, "?", dens=.2)), (x0, 0, b), "-x")
    m.floor(x0 - depth, z - half, x0, z + half, -.004, "parkiet", 45, dens=.25)
    m.floor(wall - .115, z - c.DOOR_W / 2, wall, z + c.DOOR_W / 2, -.003, "parkiet", 45, dens=.6)
    m.ceiling(x0 - depth, z - half, x0, z + half, HC, dens=.2)
    l.rest.append(dict(kind="point", pos=(x0 - 1.15, 1.95, z + .10), power=120., color=WARM, radius=.09))


def pietro5():
    """Ochre flowers, gilded frames and a luggage cart nobody came back for."""
    l = Landing(5)
    ze, h = 9.6, A
    l.lift_wall()
    l.shell(1.36, ze, -h, h, "parkiet"); l.runner(1.50, ze - .10)
    l.left(-h, Z0, ze, [4.95, 8.10], dado=None); l.right(h, Z0, ze, [6.10], dado=None)
    w = 1.56
    l.m.add(c.wall(2 * h, [dict(x=h, w=w, h=c.DOOR_H)], dado=None), (-h, 0, ze))
    double_doors(l, 0, ze, w)
    for z, n in ((4.95, 1), (8.10, 3)): l.on("L", c.door(f"50{n}", plate=ROOM(5, n)), z, 0, -h)
    for z, n in ((6.10, 2),): l.on("R", c.door(f"50{n}", plate=ROOM(5, n)), z, 0, h)
    l.picture("E", "brzozy", .40, -1.205, 1.62, ze); l.picture("E", "portret", .40, 1.205, 1.62, ze)
    l.picture("L", "jezioro", .78, 6.55, 1.62, -h)
    l.picture("L", "jelen", .80, 2.70, 1.62, -h, view="mirror")
    l.picture("R", "morze", .66, 7.60, 1.62, h)
    l.put(c.cart(), .98, 7.45, 74)
    l.sconce("L", 5.78, -h, NEAR); l.sconce("L", 7.32, -h, FAR); l.sconce("R", 5.25, h, NEAR); l.sconce("R", 8.22, h, FAR); l.sconce("L", 3.92, -h, NEAR)
    l.plafon(0, 8.45, FAR, 7.)
    hanging_sign(l, 4.55)
    l.probe = (0, 1.5, 6.2)
    return l


def double_doors(l, x, z, w, glass=None, wood="drewno", plate=None):
    m, h = l.m, c.DOOR_H
    m.sweep([(x - w / 2, -.008, z), (x - w / 2, h, z), (x + w / 2, h, z), (x + w / 2, -.008, z)], (0, 0, -1), c.CASING, wood, side=-1)
    m.box(x - w / 2 - .02, x - w / 2, 0, h, z, z + .1, wood, skip="lbtfk"); m.box(x + w / 2, x + w / 2 + .02, 0, h, z, z + .1, wood, skip="rbtfk"); m.box(x - w / 2, x + w / 2, h, h + .02, z, z + .1, wood, "x", skip="lrtfk")
    lw = w / 2 - .006
    for s in (-1, 1):
        if glass:
            leaf = Mesh(seed=6)
            st = .10
            for a in (0, lw - st): leaf.box(a, a + st, 0, h - .02, 0, .042, wood, bevel=.003)
            for y0, y1 in ((0, .24), (.96, 1.06), (h - .14, h - .02)): leaf.box(st, lw - st, y0, y1, 0, .042, wood, "x", bevel=.003)
            for y0, y1 in ((.24, .96), (1.06, h - .14)):
                # A lamp stands behind the reeded glass, a little above the handles.
                for i in range(4):
                    for j in range(5):
                        xa, xb = st + (lw - 2 * st) * i / 4, st + (lw - 2 * st) * (i + 1) / 4
                        ya, yb = y0 + (y1 - y0) * j / 5, y0 + (y1 - y0) * (j + 1) / 5
                        far = math.hypot((xa + xb) / 2 - (lw if s < 0 else 0), ((ya + yb) / 2 - 1.35) * .8)
                        g = .34 + .66 * math.exp(-(far / .62) ** 2)
                        leaf.rect(xa, ya, xb, yb, .020, "klosz_mrozony", glow=tuple(g * q for q in glass), dens=.7)
        else:
            leaf = c.leaf_door(lw, h - .02, wood)
        leaf.add(c.handle(-s), (lw - .055 if s < 0 else .055, 1.02, 0))
        m.add(leaf, (x - w / 2 + .004 if s < 0 else x + .002, .012, z + .045))
    m.box(x - .016, x + .016, .012, h - .01, z + .036, z + .046, wood, bevel=.004, skip="k")


def pietro6():
    """Conference floor from the seventies: veneer, ovals and cold tubes."""
    l = Landing(6)
    ze, h = 8.9, A
    l.lift_wall()
    l.shell(1.36, ze, -h, h, "wykladzina")
    k = dict(dado="panele", wood="jesion", trim="czern", rail=1.22)
    l.left(-h, Z0, ze, [7.35], **k); l.right(h, Z0, ze, [5.2], **k)
    w = 1.56
    l.m.add(c.wall(2 * h, [dict(x=h, w=w, h=c.DOOR_H)], **k), (-h, 0, ze))
    double_doors(l, 0, ze, w, glass=(0, 0, 1), wood="jesion")
    l.on("E", c.sign(atlas(1280, 896, 256, 64, pad=2), .74), 0, 2.33, ze)
    l.on("L", c.door("601", "jesion", "gladkie", plate=ROOM(6, 1)), 7.35, 0, -h)
    l.on("R", c.door("602", "jesion", "gladkie", plate=ROOM(6, 2)), 5.2, 0, h)
    for z, spin in ((5.35, -98), (6.35, -80)):
        l.put(c.armchair(c.ORANGE), -h + .48, z, spin)
    l.put(c.low_table(), -h + .42, 5.86, dens=.8)
    l.put(c.ashtray(), -h + .20, 4.72)
    l.put(c.newspaper(), -h + .42, 5.86, 24, y=.456)
    l.on("L", wall_clock(), 5.86, 1.78, -h)
    l.picture("L", "tramwaj", .74, 2.62, 1.72, -h, "foto", view="mirror")
    l.picture("E", "hotel", .33, 1.245, 1.70, ze, "foto")
    for z, g in ((3.0, NEAR), (5.95, FAR)):
        l.put(c.swietlowka(g), 0, z, 90, y=HC)
        l.lamps.append(dict(pos=(0, HC - .075, z), power=62. if g == NEAR else 46., color=COLD, size=(.26, 1.16), group="near" if g == NEAR else "far"))
    hanging_sign(l, 4.45, 2.185)
    l.put(c.fern(17, 1.0, stand=False), h - .28, 7.9, y=.0)
    l.rest.append(dict(kind="area", pos=(0, 1.15, ze - .02), look=(0, -.15, -1), size=(w * .8, 1.6), power=11., color=WARM))
    l.probe = (0, 1.5, 5.4)
    return l


def wall_clock():
    """Stopped at a quarter past three."""
    m = Mesh(seed=51)
    m.lathe([(0, 0), (.150, 0), (.156, .008), (.156, .040), (.146, .046), (.140, .034)], "czern", 36, (0, 0, 0), turn(-90, "x"))
    m.add(c.prop(c.SNOW, lambda k: k.lathe([(0, 0), (.142, 0), (.142, .031), (0, .031)], "?", 36, (0, 0, 0), turn(-90, "x"))))
    def marks(k):
        for i in range(12):
            a = math.radians(30 * i); r0, r1, w = (.112, .134, .0045) if i % 3 else (.104, .134, .007)
            part = Mesh(); part.rect(-w, r0, w, r1, 0, "?"); k.add(part, (0, 0, -.0318), turn(-math.degrees(a), "z"))
        for deg, ln, w in ((-97.5, .078, .0055), (-90, .118, .0038)):
            part = Mesh(); part.rect(-w, -.018, w, ln, 0, "?"); k.add(part, (0, 0, -.0330 - ln * .004), turn(deg, "z"))
    m.add(c.prop(c.BLACK, marks))
    return m


def pietro7():
    """Top floor. Half of the lamps are dead, the moon does the rest."""
    l = Landing(7)
    ze, b = 11.2, 1.18
    corridor(l, 4.40, b, ze, [(6.0, 1), (9.0, 3)], [(7.5, 2)], "lamperia", wood="drewno", carpet=None, lamps=[("L", 7.5, FAR)], lobby=3., pier="hotel")
    # Dead lamp opposite.
    l.sconce("R", 6.1, b, FAR, power=0)
    window_end(l, ze, b, 1.44, "miasto", h=1.62, sill=.62, moon=9., heater=False, dado="lamperia")
    l.on("E", c.radiator(16), 0, -.06, ze, off=.11)
    l.put(c.tripod(), -.42, ze - .95, 20)
    l.rest.append(dict(kind="sun", look=(.10, -.60, -1.), power=1.5, color=(.60, .74, 1.), angle=1.6))
    l.on("L", c.hydrant(), 3.45, 1.02, -A)
    l.picture("L", "miasto", .72, 2.45, 1.66, -A, "foto", view="mirror")
    l.probe = (0, 1.5, 7.)
    return l


def parter():
    """Reception, after the first drawings of the hotel."""
    l = Landing(0)
    m = l.m
    x0, x1, ze = -3.30, 2.55, 7.45
    l.lift_wall(-x0, x1)
    l.shell(1.36, ze, x0, x1, "kafle")
    m.floor(-.95, 1.78, .95, 4.48, 0., "dywan", uv=(0, 0, 1, 1))
    m.add(c.prop(c.CHARCOAL, lambda k: k.box(-.95, .95, -.0058, -.0004, 1.78, 4.48, "?", skip="tb")))
    # Window with a lace curtain, pillar, reception under the key rack.
    l.back(ze, x0, -1.98, window=(-2.66, 1.02, .84, 1.42), dado="boazeria")
    l.on("E", c.window(1.02, 1.42, None, wood="drewno"), -2.66, .84, ze)
    m.rect(-3.30, .30, -2.02, 2.36, ze - .085, "firanka", uv=(0, 0, 1, 1), glow=(0, 0, 1), dens=.8)
    m.tube([(-3.28, 2.385, ze - .09), (-2.0, 2.385, ze - .09)], .014, "mosiadz", 10)
    px0, px1, pz = -1.98, -1.36, ze - .34
    l.back(pz, px0, px1, dado="boazeria", ends=(.128, .128))
    # The left side of the pillar looks towards -x, the right one towards +x.
    l.m.add(c.wall(.34, (), dado="boazeria"), (px0, 0, ze), "-x"); l.m.add(c.wall(.34, (), dado="boazeria"), (px1, 0, pz), "+x")
    l.sconce("E", (px0 + px1) / 2, pz, FAR, power=11.)
    l.back(ze, px1, x1, dado="boazeria")
    l.left(x0, Z0, ze, dado="boazeria"); l.right(x1, Z0, ze, dado="boazeria")
    key_rack(l, .36, ze)
    l.picture("E", "jezioro", .54, -1.0, 1.86, ze)
    l.on("E", c.sign(atlas(1024, 896, 256, 64, pad=2), .80), .36, 2.462, ze - .225)
    reception(l, .42, 5.35)
    l.put(c.fern(23, 1.25), -1.62, 5.85)
    # Seats by the left wall, seen in the mirror.
    for z, spin in ((3.55, -99), (4.75, -80)): l.put(c.armchair(c.OXBLOOD, "drewno"), x0 + .52, z, spin)
    l.put(c.low_table("drewno"), x0 + .46, 4.15)
    l.picture("L", "morze", 1.02, 4.15, 1.70, x0, view="mirror")
    l.sconce("L", 3.25, x0, NEAR, power=7.); l.sconce("L", 5.05, x0, NEAR, power=7.)
    l.sconce("R", 3.6, x1, NEAR, power=8.); l.sconce("R", 5.7, x1, FAR, power=7.)
    chandelier(l, -.10, 3.9)
    l.probe = (0, 1.45, 4.6)
    l.rest.append(dict(kind="area", pos=(-2.66, 1.5, ze - .14), look=(0, -.2, -1), size=(1.2, 1.7), power=5., color=(.55, .68, 1.)))
    return l


def chandelier(l, x, z, y=2.27, r=.30):
    m = l.m
    m.lathe([(0, HC), (.055, HC), (.050, HC - .020), (.018, HC - .045), (0, HC - .046)][::-1], "mosiadz", 20, (x, 0, z))
    m.tube([(x, HC - .03, z), (x, y - .02, z)], .009, "mosiadz", 8)
    m.lathe([(0, y - .075), (.012, y - .070), (.030, y - .045), (.040, y - .020), (.026, y + .005), (.014, y + .040), (0, y + .042)], "mosiadz", 18, (x, 0, z))
    for i in range(5):
        a = 2 * math.pi * i / 5 + .35
        d = np.array([math.cos(a), 0, math.sin(a)])
        p = lambda t, h: tuple(np.array([x, y + h, z]) + d * r * t)
        m.tube([p(.08, -.02), p(.30, -.055), p(.60, -.060), p(.86, -.035), p(1., .0)], .0075, "mosiadz", 8)
        q = np.array(p(1., 0))
        m.lathe([(0, 0), (.010, 0), (.026, .012), (.042, .030), (.040, .036), (0, .036)], "mosiadz", 16, tuple(q))
        m.ball(.062, "klosz", tuple(q + (0, .088, 0)), 20, 12, glow=NEAR, dens=.4)
        l.lamp(q + (0, .088, 0), 4.2, NEAR, radius=.055)


def key_rack(l, x, z, w=1.98, y0=.98, y1=2.30, d=.20, wood="drewno"):
    m = l.m
    z0 = z - d
    m.box(x - w / 2, x + w / 2, y1, y1 + .035, z0 - .02, z, wood, "x", bevel=.006); m.box(x - w / 2, x + w / 2, y0 - .03, y0, z0, z, wood, "x", bevel=.004)
    m.sweep([(x - w / 2 - .01, y1 + .035, z0 + .01), (x + w / 2 + .01, y1 + .035, z0 + .01)], (0, 0, -1), [(0, 0), (0, .02), (.02, .04), (.05, .05), (.062, .05), (.062, 0)], wood, side=-1, caps=True)
    cols, rows = 11, 7
    m.rect(x - w / 2, y0, x + w / 2, y1, z - .012, wood, "x", dens=.6)
    for i in range(cols + 1):
        a = x - w / 2 + w * i / cols
        t = .016 if i in (0, cols) else .007
        m.box(a - t, a + t, y0, y1, z0, z - .012, wood, bevel=.002, skip="kbt")
    for j in range(1, rows):
        b = y0 + (y1 - y0) * j / rows
        m.box(x - w / 2, x + w / 2, b - .006, b + .006, z0 + .004, z - .012, wood, "x", bevel=.002, skip="klr")
    r = np.random.default_rng(4)
    cw, ch = w / cols, (y1 - y0) / rows
    for i in range(cols):
        for j in range(rows):
            if r.random() < .24:
                continue
            hx, hy, hz = x - w / 2 + cw * (i + .5), y0 + ch * (j + .86), z0 + .012
            m.tube([(hx, hy, hz + .10), (hx, hy, hz), (hx, hy + .010, hz - .006)], .0022, "mosiadz", 5)
            key = Mesh(seed=i * 7 + j)
            key.lathe([(0, 0), (.0165, 0), (.0165, .006), (0, .006)], "mosiadz", 12, (0, -.058, .003), turn(90, "x"))
            key.box(-.0022, .0022, -.046, -.004, -.001, .001, "mosiadz")
            m.add(key, (hx, hy - .002, hz - .004), turn(r.uniform(-9, 9), "z"))
            if r.random() < .16:
                m.add(c.prop(c.WHITE, lambda k: k.box(-.050, .050, 0, .003, -.035, .035, "?")), (hx, y0 + ch * j + .012, z0 + .09), turn(8, "x"))


def reception(l, x, z, w=2.10, h=1.06, d=.62, wood="drewno"):
    """Counter with a rounded corner on the left, like in the drawing."""
    m = l.m
    r = .46
    xl, xr = x - w / 2, x + w / 2 + .9
    arc = [(xl + r - r * math.cos(a), z + r - r * math.sin(a)) for a in np.linspace(0, math.pi / 2, 9)]
    outline = [(xl, z + d + .55)] + arc + [(xr, z)]
    # Front made of straight facets with panels, plinth and a moulded top.
    for (ax, az), (bx, bz) in zip(outline, outline[1:]):
        ln = math.hypot(bx - ax, bz - az)
        part = Mesh(seed=int(ln * 1000))
        if ln > .30:
            n = max(1, round(ln / .56)); p = ln / n
            part.rect(0, 0, ln, .20, 0, wood, "x", part.shift()); part.rect(0, h - .13, ln, h, 0, wood, "x", part.shift())
            for i in range(n + 1):
                a, b = max(0, i * p - .05), min(ln, i * p + .05)
                part.rect(a, .20, b, h - .13, 0, wood, off=part.shift())
            for i in range(n):
                part.panel(i * p + .05, .20, (i + 1) * p - .05, h - .13, [(0, 0), (.008, -.010), (.022, -.004), (.030, .008), (.052, .008), (.078, -.002)], wood)
        else:
            part.rect(0, 0, ln, h, 0, wood, off=(ax * 3, az * 3))
        ang = math.degrees(math.atan2(bz - az, bx - ax))
        m.add(part, (ax, 0, az), turn(-ang))
    path = [(px, 0, pz) for px, pz in outline]
    m.sweep(path, (0, 1, 0), [(0, 0), (.020, 0), (.020, .10), (.012, .112), (0, .115)], wood, side=-1)
    m.sweep([(px, h, pz) for px, pz in outline], (0, 1, 0), [(-.02, -.045), (.012, -.045), (.022, -.025), (.050, -.012), (.062, .0), (.062, .024), (.052, .034), (-.02, .034)], wood, side=-1)
    # Counter top as a fan of slabs along the outline.
    inner = [(max(px, xl) + (d if pz > z + r - .01 else d), pz) if pz > z + r - .01 else (px, z + d) for px, pz in outline]
    top = h + .034
    centre = (xl + r + .10, z + r + .10)
    for i, ((ax, az), (bx, bz)) in enumerate(zip(outline, outline[1:])):
        if i == 0:
            q = [(ax, az), (ax + d, az), (bx + d, bz), (bx, bz)]
        elif i == len(outline) - 2:
            q = [(ax, az), (ax, az + d), (bx, bz + d), (bx, bz)]
        else:
            q = [(ax, az), (xl + d, z + d), (bx, bz)]
        pts = [(px, top, pz) for px, pz in q]
        if np.cross(np.subtract(pts[1], pts[0]), np.subtract(pts[2], pts[0]))[1] < 0:
            pts = pts[::-1]
        m.face(pts, wood, "x", (3.1, 1.7))
    m.face([(xl + r, top, z), (xl + d, top, z + d), (xl + d + .001, top, z + d), (xl + r + .001, top, z)], wood, "x", (3.1, 1.7))
    y = top
    l.put(c.desk_lamp(REST), x + .30, z + .27, y=y)
    l.rest.append(dict(kind="point", pos=(x + .30, y + .30, z + .27), power=8.5, color=(1., .68, .38), radius=.05, shade=True))
    bell = Mesh(seed=61)
    bell.lathe([(0, 0), (.048, 0), (.048, .010), (.010, .014), (0, .014)], "mosiadz", 24); bell.lathe([(.046, .018), (.043, .034), (.030, .050), (.012, .058), (0, .059)], "mosiadz", 24); bell.lathe([(0, .056), (.006, .058), (.006, .070), (0, .073)], "mosiadz", 10)
    l.put(bell, x - .20, z + .20, y=y)
    book = Mesh(seed=62)
    for s in (-1, 1):
        def page(u, v, s=s): return (s * u * .20, .010 + .020 * math.sin(math.pi * min(1, u * 1.02) ** .6) * (1 - .35 * u), (v - .5) * .27)
        g = Mesh(); g.cloth(lambda u, v: page(u if s > 0 else 1 - u, v), 8, 1, "?")
        if np.cross(g.pts[0][1] - g.pts[0][0], g.pts[0][2] - g.pts[0][0])[1] < 0:
            g.pts = [p[::-1] for p in g.pts]
        for i in range(len(g.mat)): g.group[i] = 1
        book.add(c.tint(g, c.WHITE))
        for k in range(7):
            book.add(c.prop(c.ASH, lambda q: q.floor(min(s * .03, s * .17), -.098 + k * .031, max(s * .03, s * .17), -.0955 + k * .031, .0305, "?")))
    book.add(c.prop(c.OXBLOOD, lambda k: k.box(-.21, .21, 0, .009, -.142, .142, "?", bevel=.002)))
    l.put(book, x - .56, z + .30, 6, y=y)
    # Rotary telephone.
    tel = c.prop(c.BLACK, lambda k: (k.box(-.095, .095, 0, .045, -.10, .085, "?", bevel=.018), k.box(-.062, .062, .03, .085, -.045, .075, "?", bevel=.022),
                                     k.tube([(-.105, .118, .02), (-.075, .126, .02), (0, .128, .02), (.075, .126, .02), (.105, .118, .02)], [.024, .015, .013, .015, .024], "?", 10),
                                     k.box(-.055, -.035, .08, .112, .005, .035, "?"), k.box(.035, .055, .08, .112, .005, .035, "?")))
    tel.add(c.prop(c.SILVER, lambda k: k.lathe([(0, 0), (.040, 0), (.040, .006), (.016, .008), (0, .008)], "?", 20, (0, .058, -.066), turn(58, "x") @ turn(180, "x"))))
    l.put(tel, x + .78, z + .30, -14, y=y)


FLOORS = [parter, pietro1, pietro2, pietro3, pietro4, pietro5, pietro6, pietro7]


def build(n):
    l = FLOORS[n]()
    cabin_spill(l)
    return l


def arrays(l):
    """The whole landing in one set of triangles. `part` is 0 for the shell, k for picture k."""
    out = [l.m.arrays()]
    for p in l.pictures:
        m = Mesh().add(Mesh().add(p["mesh"], rot=turn(p["tilt"], "z")), p["at"], p["rot"])
        out.append(m.arrays())
    part = np.concatenate([np.full(len(a["pos"]), i) for i, a in enumerate(out)])
    joined = {k: np.concatenate([a[k] for a in out]) for k in out[0]}
    joined["part"] = part
    return joined


if __name__ == "__main__":
    import collections, sys, time
    for n in map(int, sys.argv[1:] or range(8)):
        t = time.time(); l = build(n); a = arrays(l)
        print(n, len(a["pos"]), "trojkatow", dict(collections.Counter(a["mat"]).most_common(30)), f"{time.time() - t:.1f}s")
