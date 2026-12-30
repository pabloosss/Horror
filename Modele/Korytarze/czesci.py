"""Furniture and joinery made of the kit. Wall parts face -z with the wall at z = 0."""
import math
import numpy as np
from klocki import Mesh, turn

HC = 2.67                      # ceiling
DOOR_W, DOOR_H = .92, 2.07
CASING = [(0, 0), (0, .018), (.012, .027), (.058, .027), (.068, .036), (.090, .036), (.104, .022), (.104, 0)]
SKIRTING = [(0, 0), (0, .022), (.095, .022), (.112, .016), (.128, .009), (.135, 0)]
CORNICE = [(0, .125), (.012, .125), (.020, .110), (.030, .108), (.060, .072), (.092, .034), (.100, .030), (.108, .018), (.128, .014), (.128, 0)]
CHAIR_RAIL = [(0, 0), (.004, .026), (.014, .034), (.020, .046), (.034, .048), (.042, .036), (.046, 0)]
# x, y, width, height in the 2048 x 1024 atlas "Obrazy".
# Paintings that come alive have their own strip of frames instead of a place in the atlas.
FORMAT = dict(portret=4 / 3, brzozy=4 / 3, jelen_pion=4 / 3, kwiaty=4 / 3, hotel=4 / 3, jelen=3 / 4, jezioro=3 / 4, morze=3 / 4,
              miasto=3 / 4, tramwaj=3 / 4, most=3 / 4, ksiezyc=2 / 3, palac=4 / 5)
ALIVE = ("portret", "brzozy", "jelen_pion", "kwiaty", "hotel", "jelen", "jezioro", "morze", "miasto", "tramwaj")
FRAMES = (8, 4)                # columns and rows of a strip
PICTURES = dict(jezioro=(0, 0, 640, 480), jelen=(640, 0, 640, 480), morze=(0, 480, 640, 480), brzozy=(1280, 0, 360, 480),
                kwiaty=(1640, 0, 360, 480), miasto=(640, 480, 448, 336), tramwaj=(1088, 480, 448, 336), most=(1536, 480, 448, 336),
                hotel=(640, 816, 156, 208), ksiezyc=(800, 816, 312, 208), palac=(1116, 816, 260, 208))
NEAR, FAR, REST = (1, 0, 0), (0, 1, 0), (0, 0, 1)
# Palette indices, see SWATCHES in obrazy.py.
BLACK, CHARCOAL, GREY, CREAM, WHITE, SNOW, LEATHER, TAN = range(8)
LEAF0, LEAF1, LEAF2, RED, SCARLET, NAVY, STEEL, SKY = range(8, 16)
BROWN, UMBER, KRAFT, STRAW, SAND, IVORY, KHAKI, TAUPE = range(16, 24)
MUSTARD, OCHRE, PLUM, ROSE, BLUSH, RUST, ORANGE, SOIL = range(24, 32)
IRON, SLATE, ASH, SILVER, OXBLOOD, BOTTLE, MOSS, CELADON = range(32, 40)


def atlas(x, y, w, h, tw=2048, th=1024, pad=1.5):
    return ((x + pad) / tw, 1 - (y + h - pad) / th, (x + w - pad) / tw, 1 - (y + pad) / th)


def tint(m, index):
    """Repaint the last faces with one flat colour from the palette."""
    u, v = (index % 8 + .5) / 8, 1 - (index // 8 + .5) / 8
    for i, mat in enumerate(m.mat):
        if mat == "?":
            m.mat[i] = "drobiazgi"
            c = m.uvs[i] - m.uvs[i].mean(0)
            m.uvs[i] = np.clip(c * .02, -.04, .04) + (u, v)
    return m


def prop(index, build):
    m = Mesh(seed=index)
    build(m)
    return tint(m, index)


# ---- joinery --------------------------------------------------------------
def leaf_door(w, h, wood, style="cztery"):
    m = Mesh(seed=int(w * 100) + len(style))
    st, top, low = .112, .115, .215
    lock0, lock1 = .84, 1.0
    y_mid = [(low, lock0), (lock1, h - top)]
    if style == "gladkie":
        m.rect(0, 0, w, h, 0, wood, off=m.shift())
        m.sweep([(.10, .12, 0), (.10, h - .12, 0), (w - .10, h - .12, 0), (w - .10, .12, 0)], (0, 0, -1), [(0, 0), (.003, .008), (.013, .008), (.016, 0)], wood, closed=True)
    else:
        for x0 in (0, w - st):
            m.rect(x0, 0, x0 + st, h, 0, wood, off=m.shift())
        for y0, y1 in ((0, low), (lock0, lock1), (h - top, h)):
            m.rect(st, y0, w - st, y1, 0, wood, "x", m.shift())
        cols = [(st, w - st)] if style == "dwie" else [(st, w / 2 - .045), (w / 2 + .045, w - st)]
        for y0, y1 in y_mid:
            if len(cols) == 2:
                m.rect(cols[0][1], y0, cols[1][0], y1, 0, wood, off=m.shift())
            for x0, x1 in cols:
                m.panel(x0, y0, x1, y1, [(0, 0), (.007, .004), (.017, .014), (.040, .014), (.068, .004)], wood)
    m.box(0, w, 0, h, 0, .042, wood, skip="f")
    return m


def handle(side=1):
    """Lever on a long plate; the lever points along -side * x."""
    m = Mesh(seed=3)
    m.box(-.021, .021, -.115, .115, -.006, 0, "mosiadz", bevel=.003, skip="k")
    m.lathe([(.0, 0), (.0145, 0), (.0135, .010), (0, .010)], "mosiadz", 12, (0, .035, -.006), turn(90, "x"))
    m.tube([(0, .035, -.008), (0, .035, -.042), (-side * .008, .035, -.052), (-side * .022, .035, -.056), (-side * .118, .031, -.054)], [.0082, .0078, .0080, .0080, .0072], "mosiadz", 9)
    m.add(prop(BLACK, lambda k: k.rect(-.0035, -.062, .0035, -.042, -.0066, "?")))
    return m


def door(number=None, wood="drewno", style="cztery", ajar=0., hinge="l", light=None, plate=None, casing=True, w=DOOR_W, h=DOOR_H):
    m = Mesh(seed=int(number or 7))
    if casing:
        m.sweep([(-w / 2, -.008, 0), (-w / 2, h, 0), (w / 2, h, 0), (w / 2, -.008, 0)], (0, 0, -1), CASING, wood, side=-1)
    d = .115
    m.box(-w / 2 - .02, -w / 2, 0, h, 0, d, wood, skip="lbtfk")
    m.box(w / 2, w / 2 + .02, 0, h, 0, d, wood, skip="rbtfk")
    m.box(-w / 2, w / 2, h, h + .02, 0, d, wood, "x", skip="lrtfk")
    m.box(-w / 2, w / 2, -.008, .011, .004, d, "mosiadz", "x", bevel=.003, skip="bk")
    lw, lh = w - .010, h - .022
    leaf = leaf_door(lw, lh, wood, style)
    lever = handle(1 if hinge == "l" else -1)
    # Modelled with the hinge on the left; the lock is near x = lw.
    leaf.add(lever, (lw - .062 if hinge == "l" else .062, 1.02, 0))
    if plate:
        x0 = lw / 2
        leaf.box(x0 - .083, x0 + .083, 1.625, 1.693, -.007, 0, "mosiadz", "x", bevel=.002, skip="k")
        leaf.rect(x0 - .080, 1.627, x0 + .080, 1.691, -.0076, "tablice", uv=plate)
        leaf.lathe([(0, 0), (.011, 0), (.009, .006), (.0045, .007), (0, .005)], "mosiadz", 10, (x0, 1.52, 0), turn(90, "x"))
    z = .050
    if ajar:
        pivot = np.array([-w / 2 + .005 if hinge == "l" else w / 2 - .005, .015, z])
        spin = turn(ajar if hinge == "l" else -ajar)
        shift = np.array([0, 0, 0]) if hinge == "l" else np.array([-lw, 0, 0])
        m.add(leaf, pivot + spin @ shift, spin)
    else:
        m.add(leaf, (-w / 2 + .005, .015, z))
        back = prop(BLACK, lambda k: k.rect(-w / 2, 0, w / 2, h, d - .004, "?", dens=.1))
        m.add(back)
        if light:
            m.rect(-w / 2 + .01, .011, w / 2 - .01, .019, d - .008, "klosz", glow=light, dens=.1)
    return m


def boazeria(m, x0, x1, wood, top=.90, z=-.018):
    n = max(1, round((x1 - x0) / .58))
    p = (x1 - x0) / n
    st, y0 = .058, .128
    r0, r1 = y0 + .062, top - .066
    m.rect(x0, y0, x1, r0, z, wood, "x", m.shift())
    m.rect(x0, r1, x1, top, z, wood, "x", m.shift())
    for i in range(n + 1):
        a = max(x0, x0 + i * p - st)
        b = min(x1, x0 + i * p + st)
        m.rect(a, r0, b, r1, z, wood, off=m.shift())
    for i in range(n):
        m.panel(x0 + i * p + st, r0, x0 + (i + 1) * p - st, r1, [(0, 0), (.006, .003), (.015, .012), (.034, .012), (.058, .003)], wood, z)


def deski(m, x0, x1, wood, top=.90, z=-.015):
    n = max(1, round((x1 - x0) / .092))
    p = (x1 - x0) / n
    for i in range(n):
        a, b = x0 + i * p, x0 + (i + 1) * p
        off = m.shift()
        m.rect(a + .005, .12, b - .005, top, z, wood, off=off)
        m.face([(a, .12, z + .006), (a, top, z + .006), (a + .005, top, z), (a + .005, .12, z)], wood, off=off, dens=.7)
        m.face([(b - .005, .12, z), (b - .005, top, z), (b, top, z + .006), (b, .12, z + .006)], wood, off=off, dens=.7)


def panele(m, x0, x1, wood, top, z=-.016):
    """Seventies veneer sheets with dark shadow gaps."""
    n = max(1, round((x1 - x0) / .62))
    p = (x1 - x0) / n
    m.add(prop(BLACK, lambda k: k.rect(x0, 0, x1, top, -.002, "?", dens=.3)))
    for i in range(n):
        m.box(x0 + i * p + .005, x0 + (i + 1) * p - .005, .10, top, z, -.002, wood, bevel=.002, skip="kb")


def wall(length, openings=(), dado="boazeria", paper="tapeta", wood="drewno", trim=None, skirting=True, cornice=True, top=HC, ends=(0, 0), rail=.90):
    """One straight wall from x = 0 to length. Openings: dict(x, w, h, y=0)."""
    m = Mesh(seed=int(length * 97) + len(openings) * 5)
    trim = trim or wood
    ops = sorted(openings, key=lambda o: o["x"])
    cut = {"boazeria": rail, "deski": rail, "panele": rail, "lamperia": 1.32, None: 0}[dado]
    x = 0.
    spans = []
    for o in ops + [None]:
        x1 = o["x"] - o["w"] / 2 if o else length
        if x1 > x + 1e-4:
            m.rect(x, -.01 if dado is None else cut, x1, top, 0, paper)
            if dado:
                m.rect(x, -.01, x1, cut, 0, "lamperia" if dado == "lamperia" else paper, dens=1. if dado == "lamperia" else .05)
            c = .104
            spans.append((x + (c if x > 0 else 0), x1 - (c if o else 0)))
        if o:
            a, b, sill = x1, x1 + o["w"], o.get("y", 0)
            m.rect(a, o["h"] + sill, b, top, 0, paper)
            if sill:
                m.rect(a, -.01, b, sill, 0, paper)
                if spans and dado:
                    spans.append((a, b))
            x = b
    for a, b in spans:
        if b - a < .03:
            continue
        if dado in ("boazeria", "deski"):
            (boazeria if dado == "boazeria" else deski)(m, a, b, wood, rail)
            m.sweep([(a, rail, 0), (b, rail, 0)], (0, 0, -1), CHAIR_RAIL, wood, side=-1, caps=True)
        elif dado == "panele":
            panele(m, a, b, wood, rail)
            m.sweep([(a, rail, 0), (b, rail, 0)], (0, 0, -1), [(0, 0), (0, .026), (.022, .026), (.022, 0)], wood, side=-1, caps=True, smooth=False)
        elif dado == "lamperia":
            m.add(prop(UMBER, lambda k: k.rect(a, 1.318, b, 1.334, -.0012, "?")))
        if skirting:
            m.sweep([(a, -.008, 0), (b, -.008, 0)], (0, 0, -1), [(s, t + (.018 if dado in ("boazeria", "deski") else 0)) if t else (s, 0) for s, t in SKIRTING], trim, side=-1, caps=True)
    if cornice:
        m.sweep([(-ends[0], top, 0), (length + ends[1], top, 0)], (0, 0, -1), CORNICE, "sztukateria")
    return m


def picture(key, w, frame="zloto"):
    h = w * FORMAT[key]
    m = Mesh(seed=len(key) + int(w * 100))
    if frame == "zloto":
        k = max(.55, min(1., w / .55))
        prof, mat = [(s * k, t) for s, t in ((0, .006), (.006, .016), (.018, .016), (.024, .026), (.040, .036), (.052, .034), (.060, .022), (.070, .024), (.076, .012), (.076, 0))], "rama"
    else:
        prof, mat = [(0, .006), (.002, .020), (.020, .020), (.022, 0)], "czern"
    pad = 0. if frame != "foto" else .075 * w
    c = [(-w / 2 - pad, -h / 2 - pad, 0), (-w / 2 - pad, h / 2 + pad, 0), (w / 2 + pad, h / 2 + pad, 0), (w / 2 + pad, -h / 2 - pad, 0)]
    m.sweep(c, (0, 0, -1), prof, mat, closed=True, side=-1)
    if pad:
        m.add(prop(WHITE, lambda k: k.rect(-w / 2 - pad, -h / 2 - pad, w / 2 + pad, h / 2 + pad, -.006, "?")))
    if key in ALIVE:
        cols, rows = FRAMES    # the first frame sits in the top left corner
        m.rect(-w / 2, -h / 2, w / 2, h / 2, -.0075, "obraz_" + key, uv=(0, 1 - 1 / rows, 1 / cols, 1))
    else:
        x, y, pw, ph = PICTURES[key]
        m.rect(-w / 2, -h / 2, w / 2, h / 2, -.0075, "obrazy", uv=atlas(x, y, pw, ph))
    return m


def sign(u, w, thick=.012, mat="tablice"):
    """Flat plate with a region of the atlas `Tablice` given as atlas(...)."""
    h = w * ((u[3] - u[1]) * 1024) / ((u[2] - u[0]) * 2048)
    m = Mesh(seed=9)
    m.box(-w / 2, w / 2, -h / 2, h / 2, -thick, 0, "mosiadz", "x", bevel=.003, skip="k")
    m.rect(-w / 2 + .004, -h / 2 + .004, w / 2 - .004, h / 2 - .004, -thick - .0006, mat, uv=u)
    return m


# ---- lamps ----------------------------------------------------------------
def sconce(glow):
    """Opal globe on a brass arm. The globe is centred at y = .16, z = -.165."""
    m = Mesh(seed=21)
    m.lathe([(0, 0), (.058, 0), (.056, .008), (.044, .014), (.040, .020), (.018, .026), (0, .028)], "mosiadz", 22, (0, 0, 0), turn(-90, "x") @ np.diag([1., 1, 1]))
    path = [(0, 0, -.02)]
    for i in range(13):
        a = math.pi * (.98 + .92 * i / 12)
        path.append((0, .012 + .070 * math.sin(a) * 1.0, -.094 + .072 * math.cos(a)))
    path = [(0, 0, -.018), (0, -.012, -.040), (0, -.034, -.064), (0, -.047, -.094), (0, -.041, -.126), (0, -.018, -.150), (0, .014, -.163), (0, .050, -.165)]
    m.tube(path, .0085, "mosiadz", 10)
    m.lathe([(0, .042), (.012, .042), (.016, .052), (.030, .060), (.045, .074), (.050, .090), (.046, .094), (0, .094)], "mosiadz", 20, (0, 0, -.165))
    m.ball(.078, "klosz", (0, .160, -.165), 24, 14, glow=glow, dens=.4)
    m.lathe([(.010, .236), (.012, .242), (.006, .250), (.004, .258), (0, .262)], "mosiadz", 10, (0, 0, -.165))
    return m


def plafon(glow, r=.17):
    m = Mesh(seed=22)
    m.lathe([(r + .012, -.030), (r + .022, -.022), (r + .022, -.006), (r + .010, 0)], "mosiadz", 30)
    m.lathe([(0, -.105), (r * .35, -.100), (r * .68, -.080), (r * .90, -.052), (r, -.024)], "klosz", 30, glow=glow, dens=.5)
    m.lathe([(0, -.122), (.007, -.120), (.010, -.112), (.006, -.104)], "mosiadz", 10)
    return m


def swietlowka(glow, w=1.2, d=.30):
    """Fluorescent fitting with a prismatic cover."""
    m = Mesh(seed=23)
    m.box(-w / 2, w / 2, -.055, 0, -d / 2, d / 2, "biel", "x", bevel=.004, skip="t")
    m.ceiling(-w / 2 + .02, -d / 2 + .02, w / 2 - .02, d / 2 - .02, -.0565, "klosz", dens=.5)
    m.glow[-1] = glow
    for k in range(1, 4):
        x = -w / 2 + w * k / 4
        m.box(x - .004, x + .004, -.060, -.055, -d / 2 + .018, d / 2 - .018, "biel", skip="t")
    return m


def desk_lamp(glow):
    m = Mesh(seed=24)
    m.lathe([(0, 0), (.082, 0), (.084, .010), (.060, .022), (.026, .034), (.018, .060), (.026, .085), (.030, .120), (.020, .160), (.013, .190), (.013, .285), (0, .285)], "mosiadz", 22)
    n = 26
    for i in range(n):   # pleated shade
        a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        am = (a0 + a1) / 2
        def p(a, r, y): return (r * math.cos(a), y, r * math.sin(a))
        for b0, b1, s0, s1 in ((a0, am, 0, 1), (am, a1, 1, 0)):
            k0, k1 = 1 - .035 * s0, 1 - .035 * s1
            m.face([p(b0, .152 * k0, .235), p(b0, .078 * k0, .405), p(b1, .078 * k1, .405), p(b1, .152 * k1, .235)], "abazur", glow=glow, uv=[(i * .1 + s0 * .05, 0), (i * .1 + s0 * .05, .2), (i * .1 + s1 * .05, .2), (i * .1 + s1 * .05, 0)], dens=.6)
    m.lathe([(.150, .228), (.157, .230), (.157, .238), (.150, .240)], "mosiadz", n)
    m.lathe([(.077, .402), (.082, .404), (.082, .411), (.077, .412)], "mosiadz", n)
    return m


# ---- furniture and props --------------------------------------------------
def fern(seed=1, size=1., stand=True):
    m = Mesh(seed=seed)
    r = np.random.default_rng(seed)
    base = 0.
    if stand:
        m.lathe([(0, 0), (.165, 0), (.170, .025), (.150, .050), (.118, .070), (.092, .110), (.080, .150), (.074, .30), (.070, .58), (.078, .66), (.104, .70), (.132, .725), (.160, .735), (.165, .755), (0, .758)], "mosiadz", 26, dens=.8)
        base = .758
    m.add(prop(OXBLOOD, lambda k: k.lathe([(0, 0), (.088, 0), (.104, .05), (.120, .135), (.134, .150), (.134, .172), (.116, .172), (.112, .150), (0, .150)], "?", 22)), (0, base, 0))
    top = np.array([0, base + .15, 0])
    leaves = Mesh(seed=seed)
    for f in range(34):
        az, reach, rise = r.uniform(0, 2 * math.pi), size * r.uniform(.22, .52), size * r.uniform(.16, .52)
        d = np.array([math.cos(az), 0, math.sin(az)])
        side = np.array([-d[2], 0, d[0]])
        def at(t):
            return top + d * reach * t ** .85 + np.array([0, rise * (1.9 * t - 1.75 * t * t * (1.05 if reach > .3 else .8)), 0])
        n = 15
        prev = at(0.)
        for i in range(1, n + 1):
            t = i / n
            p = at(t)
            ax = (p - prev) / (np.linalg.norm(p - prev) + 1e-9)
            up = np.cross(ax, side); up /= np.linalg.norm(up)
            ln = size * .085 * math.sin(math.pi * min(1, .16 + .84 * t) ** .8) * r.uniform(.85, 1.1) + .010
            for s in (-1, 1):
                tip = p + side * s * ln + ax * ln * .42 - np.array([0, ln * .30, 0])
                w = ax * ln * .17
                mid = p + (tip - p) * .5 + up * ln * .08
                q = [p - w, mid + w * 1.15, tip, mid - w * .9]
                leaves.face(q[:3], "lisc"); leaves.face([q[0], q[2], q[3]], "lisc")
            leaves.face([prev - side * .0022, p - side * .0016, p + side * .0016, prev + side * .0022], "lisc")
            prev = p
        shade = r.choice([LEAF0, LEAF1, LEAF1, LEAF2])
        u, v = (shade % 8 + .5) / 8, 1 - (shade // 8 + .5) / 8
        for i in range(len(leaves.uvs)):
            if leaves.mat[i] == "lisc" and leaves.dens[i] == 1.:
                leaves.uvs[i] = np.zeros((len(leaves.pts[i]), 2)) + (u, v) + r.uniform(-.03, .03, 2)
                leaves.dens[i] = .55
    return m.add(leaves)


def console(w=.95, d=.34, h=.80, wood="drewno"):
    m = Mesh(seed=31)
    m.box(-w / 2, w / 2, h - .026, h, -d, 0, wood, "x", bevel=.007)
    m.box(-w / 2 + .035, w / 2 - .035, h - .125, h - .026, -d + .03, -.01, wood, "x", bevel=.003, skip="t")
    for x in (-w / 4 + .01, w / 4 - .01):
        m.panel(x - w * .205, h - .115, x + w * .205, h - .036, [(0, 0), (.003, -.006), (.010, -.009)], wood, -d + .03)
        m.lathe([(0, 0), (.006, 0), (.006, .010), (.011, .015), (.011, .021), (0, .025)], "mosiadz", 12, (x, h - .075, -d + .021), turn(90, "x"))
    for x in (-w / 2 + .055, w / 2 - .055):
        for z in (-d + .05, -.035):
            m.tube([(x, h - .10, z), (x, h * .5, z), (x, .0, z)], [.022, .018, .012], wood, 10)
    return m


def vase(flowers=True, seed=5):
    m = prop(STEEL, lambda k: k.lathe([(0, 0), (.040, 0), (.044, .008), (.070, .060), (.078, .110), (.062, .165), (.036, .200), (.034, .222), (.046, .238), (.040, .240), (.030, .222), (0, .215)], "?", 24))
    if flowers:
        r = np.random.default_rng(seed)
        for i in range(17):
            az, sp, hh = r.uniform(0, 7), r.uniform(.02, .15), r.uniform(.12, .30)
            tip = np.array([math.cos(az) * sp, .22 + hh, math.sin(az) * sp])
            m.add(prop(KHAKI, lambda k: k.tube([(0, .20, 0), tuple(tip * (.5, .5, .5) + (0, .12, 0)), tuple(tip)], .0022, "?", 5, cap=False)))
            c = [BLUSH, ROSE, STRAW, RUST][i % 4]
            m.add(prop(c, lambda k: k.ball(r.uniform(.016, .027), "?", tuple(tip), 8, 5, squash=.75)))
            for _ in range(2):
                a2 = r.uniform(0, 7)
                m.add(prop(c, lambda k: k.ball(.010, "?", tuple(tip + (math.cos(a2) * .02, .006, math.sin(a2) * .02)), 6, 4)))
    return m


def doily(r=.13):
    def build(k):
        n = 32
        pts = [(math.cos(2 * math.pi * i / n) * r * (1 + .05 * (i % 2)), 0, -math.sin(2 * math.pi * i / n) * r * (1 + .05 * (i % 2))) for i in range(n)]
        for i in range(1, n - 1):
            q = [pts[0], pts[i], pts[i + 1]]
            if np.cross(np.subtract(q[1], q[0]), np.subtract(q[2], q[0]))[1] < 0:
                q = q[::-1]
            k.face(q, "?")
    return prop(SNOW, build)


def letters(seed=2):
    r = np.random.default_rng(seed)
    m = Mesh()
    for i in range(5):
        m.add(prop([WHITE, SNOW, IVORY, KRAFT, SKY][i], lambda k: k.box(-.085, .085, 0, .0035, -.055, .055, "?", bevel=.0008)), (r.uniform(-.012, .012), .0035 * i, r.uniform(-.01, .01)), turn(r.uniform(-14, 14)))
    return m


def armchair(cloth=ORANGE, wood="jesion"):
    """Low chair with a bent frame, seat towards -z."""
    m = Mesh(seed=41)
    def cushion(k, x0, x1, y0, y1, z0, z1): k.box(x0, x1, y0, y1, z0, z1, "?", bevel=.035)
    seat = prop(cloth, lambda k: cushion(k, -.27, .27, 0, .115, -.27, .27))
    back = prop(cloth, lambda k: cushion(k, -.27, .27, 0, .52, -.055, .055))
    m.add(seat, (0, .315, -.02), turn(-6, "x"))
    m.add(back, (0, .375, .265), turn(17, "x"))
    for s in (-1, 1):
        x = .315 * s
        m.tube([(x, 0, -.335), (x, .30, -.300), (x, .545, -.262)], .017, wood, 8)
        m.tube([(x, 0, .40), (x, .30, .30), (x, .575, .215)], .017, wood, 8)
        m.box(x - .032, x + .032, .545, .572, -.33, .275, wood, "z", bevel=.010)
        m.tube([(x, .300, -.300), (x, .275, .305)], .014, wood, 8)
    for z, y in ((-.27, .295), (.27, .285)):
        m.box(-.315, .315, y - .022, y + .022, z - .012, z + .012, wood, "x", bevel=.004)
    return m


def low_table(wood="jesion"):
    m = Mesh(seed=42)
    m.lathe([(0, .430), (.300, .430), (.312, .438), (.312, .450), (.304, .456), (0, .456)], wood, 32)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .4
        m.tube([(.12 * math.cos(a), .43, .12 * math.sin(a)), (.245 * math.cos(a), 0, .245 * math.sin(a))], [.017, .010], wood, 8)
    return m


def ashtray():
    m = Mesh(seed=43)
    m.lathe([(0, 0), (.115, 0), (.118, .012), (.040, .030), (.014, .045), (.011, .30), (.011, .56), (.030, .585), (.085, .600), (.092, .628), (.082, .632), (.070, .612), (0, .608)], "mosiadz", 24)
    return m


def suitcase(w=.62, h=.42, d=.19, color=LEATHER):
    m = prop(color, lambda k: k.box(-w / 2, w / 2, 0, h, -d / 2, d / 2, "?", "x", bevel=.022))
    for s in (-1, 1):
        m.add(prop(SOIL, lambda k: k.box(s * w * .27 - .017, s * w * .27 + .017, -.001, h + .003, -d / 2 - .003, d / 2 + .003, "?", bevel=.002)))
        m.box(s * w * .27 - .020, s * w * .27 + .020, h * .66, h * .66 + .045, -d / 2 - .008, -d / 2, "mosiadz", bevel=.003, skip="k")
        for y0 in (0, h - .05):
            m.add(prop(SOIL, lambda k: k.box(s * w / 2 - (.05 if s > 0 else -.003), s * w / 2 + (.003 if s > 0 else .05), y0 - .002, y0 + .052, -d / 2 - .003, d / 2 + .003, "?", bevel=.010)))
    m.add(prop(SOIL, lambda k: k.tube([(-.065, h, 0), (-.060, h + .035, 0), (-.04, h + .048, 0), (.04, h + .048, 0), (.060, h + .035, 0), (.065, h, 0)], .0085, "?", 8)))
    m.box(-.035, .035, h * .66, h * .66 + .035, -d / 2 - .006, -d / 2, "mosiadz", bevel=.003, skip="k")
    return m


def cart():
    """Brass birdcage luggage cart, long side along x."""
    m = Mesh(seed=44)
    m.box(-.50, .50, .150, .195, -.29, .29, "mosiadz", "x", bevel=.012)
    m.add(prop(OXBLOOD, lambda k: k.box(-.475, .475, .192, .207, -.265, .265, "?", bevel=.005)))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube([(sx * .47, .19, sz * .262), (sx * .47, 1.18, sz * .262)] + [(sx * (.47 - .43 * (1 - math.cos(a))), 1.18 + .47 * math.sin(a), sz * (.262 - .235 * (1 - math.cos(a)))) for a in np.linspace(.16, math.pi / 2, 9)], .0145, "mosiadz", 10)
            m.add(prop(BLACK, lambda k: k.lathe([(0, 0), (.066, 0), (.071, .007), (.071, .026), (.066, .033), (0, .033)], "?", 20)), (sx * .43, .072, sz * .245 - .016), turn(90, "x"))
            m.tube([(sx * .43, .15, sz * .245), (sx * .43, .10, sz * .245)], .018, "mosiadz", 8)
    m.ball(.032, "mosiadz", (0, 1.665, 0), 14, 9)
    m.tube([(-.34, 1.60, 0), (.34, 1.60, 0)], .011, "mosiadz", 8)
    m.add(suitcase(.62, .43, .20, LEATHER), (-.10, .207, .05), turn(4))
    m.add(suitcase(.46, .32, .16, NAVY), (.12, .640, .05), turn(-9))
    m.add(suitcase(.40, .30, .14, TAN), (.20, .207, -.165), turn(-3))
    return m


def shoes(color=BLACK):
    """A pair left outside the door for polishing, toes towards -z."""
    m = Mesh()
    for s in (-1, 1):
        def body(k, s=s):
            n, rings = 14, []
            for i in range(n + 1):
                t = i / n
                z = .145 - .29 * t
                w = .030 + .014 * math.sin(math.pi * min(1, t * 1.25)) if t < .8 else .043 * math.sqrt(max(0., 1 - ((t - .8) / .2) ** 2)) + .001
                h = (.092 if t < .38 else .092 - .052 * ((t - .38) / .34) if t < .72 else .040) * (1 if t < .9 else math.sqrt(max(.02, 1 - ((t - .9) / .105) ** 2)))
                rings.append([(w * math.cos(a), .016 + h * max(0, math.sin(a)) ** .8, z) for a in np.linspace(0, math.pi, 9)])
            g = k.new_group()
            for a, b in zip(rings, rings[1:]):
                for j in range(8):
                    k.face([a[j], b[j], b[j + 1], a[j + 1]], "?", group=g)
        m.add(prop(color, body), (.062 * s, 0, 0), turn(5 * s))
        m.add(prop(SOIL, lambda k: k.box(-.040, .040, 0, .017, -.142, .146, "?", bevel=.012)), (.062 * s, 0, 0), turn(5 * s))
        m.add(prop(CHARCOAL, lambda k: k.floor(-.021, .045, .021, .125, .1075, "?")), (.062 * s, 0, 0), turn(5 * s))
    return m


def newspaper():
    m = Mesh()
    m.add(prop(IVORY, lambda k: k.box(-.145, .145, 0, .012, -.10, .10, "?", bevel=.004)))
    for i in range(4):
        m.add(prop(GREY, lambda k: k.floor(-.13, -.045 + .035 * i, -.13 + (.26 if i % 2 else .20), -.030 + .035 * i, .0125, "?")))
    m.add(prop(CHARCOAL, lambda k: k.floor(-.13, .06, .10, .088, .0125, "?")))
    return m


def doormat(w=.66, d=.40):
    return prop(SOIL, lambda k: k.box(-w / 2, w / 2, 0, .014, -d / 2, d / 2, "?", "x", bevel=.005, skip="b"))


def radiator(ribs=13):
    """Cast iron radiator, the kind every building from the fifties has."""
    def build(k):
        p = .058
        for i in range(ribs):
            x = (i - (ribs - 1) / 2) * p
            for z in (-.055, .0, .055):
                k.tube([(x, .11, z), (x, .62, z)], .0165, "?", 8, cap=False)
            for y in (.105, .625):
                k.box(x - .025, x + .025, y - .035, y + .035, -.080, .080, "?", bevel=.020)
        L = ribs * p / 2
        for y in (.105, .625):
            k.tube([(-L - .02, y, 0), (L + .02, y, 0)], .022, "?", 10)
        k.tube([(L, .105, 0), (L + .08, .105, 0), (L + .10, .085, 0), (L + .10, 0, 0)], .013, "?", 8)
        k.tube([(L, .625, 0), (L + .15, .625, 0), (L + .17, .605, 0), (L + .17, 0, 0)], .013, "?", 8)
    return prop(CREAM, build)


def hydrant():
    m = prop(SCARLET, lambda k: (k.panel(-.33, 0, .33, .66, [(0, -.018), (.030, -.018), (.034, -.012)], "?"), k.box(-.33, .33, 0, .66, -.018, 0, "?", skip="fk")))
    m.rect(-.24, .42, .24, .54, -.0135, "tablice", uv=atlas(1536, 896, 256, 64))
    m.lathe([(0, 0), (.018, 0), (.018, .012), (0, .014)], "mosiadz", 12, (.24, .20, -.013), turn(90, "x"))
    return m


def switch():
    m = prop(IVORY, lambda k: k.box(-.040, .040, -.040, .040, -.010, 0, "?", bevel=.004, skip="k"))
    m.add(prop(WHITE, lambda k: k.box(-.016, .016, -.026, .026, -.015, -.008, "?", bevel=.003, skip="k")))
    return m


def tripod():
    m = Mesh(seed=46)
    for i in range(3):
        a = math.radians(90 + 120 * i)
        foot = np.array([.36 * math.cos(a), 0, .36 * math.sin(a)])
        m.tube([(0, 1.24, 0), tuple(foot * .5 + (0, .62, 0)), tuple(foot)], [.017, .015, .010], "jesion", 8)
        m.tube([tuple(foot * .46 + (0, .66, 0)), tuple(foot * .54 + (0, .57, 0))], .021, "mosiadz", 8)
    m.lathe([(0, 1.20), (.045, 1.20), (.048, 1.235), (.030, 1.25), (.020, 1.30), (.050, 1.31), (.050, 1.322), (0, 1.322)], "mosiadz", 16)
    m.tube([(0, 1.28, 0), (.06, 1.25, .14), (.075, 1.235, .19)], .007, "czern", 7)
    return m


def drape(w, h, folds, side=1, gather=.35, depth=.045, mat="zaslona"):
    """Heavy curtain hanging from y = h, tied back a little towards `side`."""
    m = Mesh(seed=47)
    def f(u, v):
        y = v * h
        tie = math.exp(-((v - .40) / .17) ** 2) * gather
        x = (u - .5) * w
        edge = side * w / 2
        x = x + (edge - x) * tie
        k = 1 - .55 * tie
        a = u * folds * 2 * math.pi
        z = -depth * (.5 + .5 * math.sin(a + .5 * math.sin(3 * v))) * k * (1 - .35 * v) - .012
        return (x + .012 * math.cos(a) * k, y + .012 * math.sin(a * .5) * (1 - v), z)
    m.cloth(f, folds * 8, 12, mat, scale=(w * 1.7, h))
    return m


def sheer(w, h, folds, pane_w, sill, pane_h, mat="firana"):
    """Net curtain with the moonlit panes and the dark bars of the window behind it."""
    m = Mesh(seed=48)
    def f(u, v):
        a = u * folds * 2 * math.pi + .7 * math.sin(u * 11)
        return ((u - .5) * w, v * h, -.020 * math.sin(a) * (1 - .3 * v))
    nu, nv = folds * 8, 34
    m.cloth(f, nu, nv, mat, scale=(w * 1.5, h))
    for i in range(nu):
        for j in range(nv):
            x, y = ((i + .5) / nu - .5) * w, (j + .5) / nv * h - sill
            inside = min(pane_w / 2 - abs(x), y, pane_h - y)
            bar = min(abs(x) - .045, abs(y - pane_h * .70) - .030, inside - .045)
            if y < pane_h * .70:
                bar = min(bar, abs(abs(x) - pane_w / 4) - .012)
            g = .06 if inside < 0 else .20 + .80 * max(0., min(1., bar / .035 + .2))
            g *= .62 + .38 * max(0., min(1., (y + .1) / pane_h))
            m.glow[i * nv + j] = (0, 0, g)
    return m


def window(w, h, view=None, uv=None, glow=REST, wood="biel"):
    """Two casements in a deep reveal. Local origin: middle of the sill."""
    m = Mesh(seed=49)
    m.sweep([(-w / 2, 0, 0), (-w / 2, h, 0), (w / 2, h, 0), (w / 2, 0, 0)], (0, 0, -1), CASING, wood, side=-1)
    m.box(-w / 2 - .13, w / 2 + .13, -.035, 0, -.085, .20, wood, "x", bevel=.008, skip="k")
    m.box(-w / 2 - .10, w / 2 + .10, -.10, -.035, -.022, 0, wood, "x", bevel=.004, skip="k")
    d = .20
    m.box(-w / 2 - .02, -w / 2, 0, h, 0, d, wood, skip="lbtfk"); m.box(w / 2, w / 2 + .02, 0, h, 0, d, wood, skip="rbtfk")
    m.box(-w / 2, w / 2, h, h + .02, 0, d, wood, "x", skip="lrtfk")
    f, z0, z1 = .055, .115, .160
    for s in (-1, 1):
        a, b = (-w / 2, 0) if s < 0 else (0, w / 2)
        m.box(a, a + f, 0, h, z0, z1, wood, bevel=.006, skip="k"); m.box(b - f, b, 0, h, z0, z1, wood, bevel=.006, skip="k")
        for y0, y1 in ((0, f), (h - f, h), (h * .70 - .02, h * .70 + .02)):
            m.box(a + f, b - f, y0, y1, z0, z1, wood, "x", bevel=.006, skip="k")
        m.box((a + b) / 2 - .012, (a + b) / 2 + .012, f, h * .70, z0 + .008, z1, wood, bevel=.004, skip="k")
    m.lathe([(0, 0), (.008, 0), (.008, .02), (0, .02)], "mosiadz", 10, (0, h * .40, z0), turn(90, "x"))
    m.box(-.006, .006, h * .40 - .075, h * .40 + .012, z0 - .030, z0 - .018, "mosiadz", bevel=.003)
    if view:
        m.rect(-w / 2, 0, w / 2, h, d - .004, view, uv=uv, glow=glow, dens=.15)
    return m
