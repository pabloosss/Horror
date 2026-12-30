"""Tileable textures for the hotel landings. Run: python3 tekstury.py [names]

Everything is drawn from code, so the hotel owns every pixel. Masks carry
pattern in R, a second pattern in G and fabric or paper grain in B. Colours of
masks are chosen per floor in the Unity materials.
"""
import math, sys
from pathlib import Path
import cairocffi as cairo
import cv2
import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Horror/Assets/Korytarze/Tekstury"
N = 1024
rng = np.random.default_rng(1995)


def noise(w=N, h=N, low=1, high=64, power=1., ax=1., ay=1., seed=0):
    """Periodic noise from a band of random waves, zero mean, unit deviation."""
    r = np.random.default_rng(seed + 77)
    fy = np.fft.fftfreq(h, 1 / h)[:, None] * ay
    fx = np.fft.rfftfreq(w, 1 / w)[None] * ax
    f = np.hypot(fx, fy)
    amp = np.where((f >= low) & (f <= high), np.maximum(f, 1e-6) ** -power, 0)
    z = np.fft.irfft2(amp * np.exp(2j * np.pi * r.random(amp.shape)), (h, w))
    return ((z - z.mean()) / (z.std() + 1e-9)).astype(np.float32)


def smooth(a, b, x):
    x = np.clip((x - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)


def ramp(t, stops):
    xs = [s[0] for s in stops]
    return np.stack([np.interp(t, xs, [s[1][c] for s in stops]) for c in range(3)], -1)


def save(name, rgb, quality=93):
    OUT.mkdir(parents=True, exist_ok=True)
    img = np.clip(np.asarray(rgb) * 255 + .5, 0, 255).astype(np.uint8)
    flags = [cv2.IMWRITE_JPEG_QUALITY, quality, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]
    path = OUT / (name + ".jpg")
    cv2.imwrite(str(path), img[..., ::-1], flags)
    print(f"{path.name:26} {img.shape[1]}x{img.shape[0]} {path.stat().st_size // 1024} KB")


def normal_map(name, height, strength):
    """Tangent space, +Y up like Unity expects. Height is given in pixels."""
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * .5 * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * .5 * strength
    n = np.stack([-dx, dy, np.ones_like(dx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    save(name, n * .5 + .5, 95)
    return n


class Canvas:
    """Antialiased, seamless drawing. Shapes are repeated across the tile edges."""

    def __init__(self, w=N, h=N, unit=1.):
        self.w, self.h = w, h
        self.s = cairo.ImageSurface(cairo.FORMAT_A8, w, h)
        self.c = cairo.Context(self.s)
        self.unit = unit

    def stamp(self, draw, x, y, scale=1., angle=0., flip=False, wrap=True):
        for ox in ((-1, 0, 1) if wrap else (0,)):
            for oy in ((-1, 0, 1) if wrap else (0,)):
                c = self.c
                c.save()
                c.translate(x * self.w + ox * self.w, y * self.h + oy * self.h)
                c.rotate(angle)
                c.scale(-scale * self.unit if flip else scale * self.unit, scale * self.unit)
                draw(c)
                c.restore()

    def array(self):
        self.s.flush()
        a = np.frombuffer(self.s.get_data(), np.uint8).reshape(self.h, self.s.get_stride())
        return a[:, :self.w].astype(np.float32) / 255


def leaf(c, x, y, angle, length, width, bend=0.):
    c.save()
    c.translate(x, y)
    c.rotate(angle)
    c.move_to(0, 0)
    c.curve_to(length * .3, -width + bend, length * .72, -width * .8 + bend, length, bend * 1.7)
    c.curve_to(length * .72, width * .62 + bend, length * .3, width * .85 + bend * .4, 0, 0)
    c.fill()
    c.restore()


def damask(c):
    """One palmette, drawn as a half and mirrored. Units: fractions of the tile width."""
    for m in (1, -1):
        c.save()
        c.scale(m, 1)
        for i, (a, l) in enumerate(((-90, .205), (-66, .185), (-42, .158), (-17, .126), (8, .094))):
            if a == -90 and m < 0:
                continue
            leaf(c, .008 * i, .035 + .008 * i, math.radians(a), l, .025 - .0016 * i, .006 * (i > 0))
        # Acanthus scrolls below the fan.
        for k, (r, t) in enumerate(((.085, .021), (.052, .014))):
            c.save()
            c.translate(.085 + .012 * k, .118 + .062 * k)
            c.set_line_width(t)
            c.set_line_cap(cairo.LINE_CAP_ROUND)
            for j in range(26):
                a0 = math.pi * (1.05 + j * .058)
                rr = r * (1 - j / 34)
                c.line_to(rr * math.cos(a0), rr * math.sin(a0))
            c.stroke()
            c.restore()
            leaf(c, .035 + .05 * k, .165 + .05 * k, math.radians(28 + 24 * k), .11 - .02 * k, .022, -.008)
        for j in range(7):
            # Garland along an ogee towards the next repeat.
            t = j / 7
            px = .22 * math.sin(math.pi * (.13 + .74 * t)) + .012
            py = -.11 - .31 * t
            leaf(c, px, py, math.radians(-118 - 50 * t), .06, .0145, .004)
            leaf(c, px, py, math.radians(-38 - 80 * t), .05, .0125, -.004)
        c.set_line_width(.0065)
        for j in range(24):
            t = j / 23
            c.line_to(.22 * math.sin(math.pi * (.10 + .80 * t)) + .012, -.08 - .37 * t)
        c.stroke()
        c.restore()
    leaf(c, 0, .33, math.radians(-90), .115, .02)
    for i in range(5):
        a = math.radians(-90 + 72 * i)
        c.arc(.021 * math.cos(a), -.205 + .021 * math.sin(a), .0135, 0, 7)
        c.fill()


def paper(seed=0):
    """Printed paper: fine grain, slight roll shading and the seam between strips."""
    g = .5 + .035 * noise(low=60, high=420, power=.2, seed=seed) + .011 * noise(low=2, high=9, power=1, seed=seed + 1)
    x = (np.arange(N) + .5) / N
    seam = np.exp(-((x - .5) / .0009) ** 2) * .20 + np.exp(-(np.minimum(x, 1 - x) / .0009) ** 2) * .20
    return g - seam[None]


def tapeta_adamaszek():
    a = Canvas(unit=N)
    # The tile is one roll, 0.53 m, wide and 0.72 m tall. Half drop repeat.
    def motif(c):
        c.scale(1, .53 / .72)
        damask(c)
    a.stamp(motif, .5, .455, 1.30)
    b = Canvas(unit=N)
    b.stamp(motif, 0, .955, 1.30)
    def filler(c):
        c.scale(1, .53 / .72)
        for m in (1, -1):
            c.save()
            c.scale(m, 1)
            for ang, l in ((-90, .062), (-48, .058), (-8, .05), (44, .046), (90, .05)):
                leaf(c, 0, 0, math.radians(ang), l, .0125, .002)
            c.restore()
    b.stamp(filler, .5, .80, 1.15)
    b.stamp(filler, 0, .30, 1.15)
    r = np.maximum(a.array(), b.array())
    worn = smooth(-1.6, .4, noise(low=3, high=40, power=.8, seed=5))
    # A woven look inside the pattern keeps it alive under a grazing lamp.
    weave = .88 + .12 * np.sin(np.arange(N)[:, None] * 2 * np.pi / 4)
    save("Tapeta_Adamaszek", np.stack([r * (.55 + .45 * worn) * weave, np.zeros_like(r), paper(3)], -1))


def flower(c, s=1., petals=5, seed=0):
    r = np.random.default_rng(seed)
    for i in range(petals):
        a = 2 * math.pi * i / petals + r.uniform(-.14, .14)
        leaf(c, 0, 0, a, s * r.uniform(.036, .046), s * .0165)


def sprig(c, part, seed):
    r = np.random.default_rng(seed)
    pts = []
    for j in range(30):
        t = j / 29
        pts.append((.055 * math.sin(t * 3.0 + seed) * t + .018 * math.sin(7 * t), .17 - .36 * t))
    if part == 1:
        c.set_line_width(.0042)
        for p in pts:
            c.line_to(*p)
        c.stroke()
        for j in range(3, 28, 3):
            side = 1 if j // 3 % 2 else -1
            leaf(c, *pts[j], math.radians(-90 + side * r.uniform(42, 74)), r.uniform(.045, .07), .0125, side * .004)
        return
    for j, s in ((29, 1.25), (20, 1.), (11, .86)):
        x, y = pts[j]
        c.save()
        c.translate(x + (.03 if j % 2 else -.03) * (j < 29), y)
        c.rotate(r.uniform(0, 6))
        flower(c, s, seed=seed + j)
        c.restore()
    for j in (6, 15, 24):
        c.arc(pts[j][0] + r.uniform(-.045, .045), pts[j][1] + r.uniform(-.02, .02), .0072, 0, 7)
        c.fill()


def tapeta_kwiaty():
    layers = []
    places = [(.18, .20, 0, 0), (.68, .09, 1, 1), (.44, .55, 2, 1), (.93, .52, 3, 0), (.16, .83, 4, 1), (.70, .79, 5, 0)]
    for part in (0, 1):
        a = Canvas(unit=N)
        for x, y, seed, flip in places:
            a.stamp(lambda c: sprig(c, part, seed), x, y, 1.06, .22 * math.sin(seed * 2.1), bool(flip))
        layers.append(a.array())
    worn = smooth(-1.7, .3, noise(low=3, high=60, power=.7, seed=12))
    save("Tapeta_Kwiaty", np.stack([layers[0] * (.45 + .55 * worn), layers[1] * (.4 + .6 * worn), paper(9)], -1))


def tapeta_pasy():
    x = (np.arange(N) + .5) / N
    def band(c, w):
        return smooth(-.0012, .0012, w / 2 - np.abs((x - c + .5) % 1 - .5))
    r, g = np.zeros((N, N), np.float32), np.zeros((N, N), np.float32)
    for i in range(4):
        c = (i + .5) / 4
        r = np.maximum(r, band(c, .118)[None])
        for o, w in ((-.085, .006), (.085, .006), (-.074, .0022), (.074, .0022)):
            g = np.maximum(g, band(c + o, w)[None])
    a = Canvas(unit=N)
    for i in range(4):
        for k in range(5):
            y = (k + (.5 if i % 2 else 0)) / 5
            def bud(c):
                for s in (-1, 1):
                    leaf(c, 0, .012, math.radians(-90 + s * 46), .034, .0092)
                    leaf(c, 0, .012, math.radians(90 + s * 40), .024, .0065)
                leaf(c, 0, .014, math.radians(-90), .045, .0105)
            a.stamp(bud, i / 4, y)
    g = np.maximum(g, a.array() * .92)
    worn = smooth(-1.8, .2, noise(low=2, high=50, power=.8, seed=22))
    save("Tapeta_Pasy", np.stack([r * (.72 + .28 * worn), g * (.5 + .5 * worn), paper(19)], -1))


def tapeta_owale():
    """Seventies ovals for the conference floor."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    out = np.zeros((N, N), np.float32)
    second = np.zeros_like(out)
    for ox, oy in ((0, 0), (.125, .125)):
        u = ((x + ox) * 4 % 1 - .5) * 2
        v = ((y + oy) * 4 % 1 - .5) * 2
        d = (np.abs(u) ** 2.6 + np.abs(v) ** 2.6) ** (1 / 2.6)
        if ox == 0:
            ring = smooth(.018, -.018, np.abs(d - .80) - .085)
            core = smooth(.018, -.018, d - .30)
            out = np.maximum(out, ring)
            second = np.maximum(second, core)
        else:
            out = np.maximum(out, smooth(.018, -.018, d - .155))
    worn = smooth(-2, .2, noise(low=2, high=40, power=.8, seed=41))
    save("Tapeta_Owale", np.stack([out * (.7 + .3 * worn), second * (.7 + .3 * worn), paper(37)], -1))


def pile(seed, twist=1.):
    """Cut pile with footmarks and tufts."""
    return .5 + .105 * noise(low=130, high=500, power=0, seed=seed) + .05 * noise(low=20, high=130, power=.3, seed=seed + 1) \
        + .018 * noise(low=2, high=10, power=1, seed=seed + 2)


def lozenge(c, w=.052, h=.036):
    c.set_line_width(.0062)
    c.set_line_join(cairo.LINE_JOIN_MITER)
    c.move_to(-w, 0); c.line_to(0, -h); c.line_to(w, 0); c.line_to(0, h); c.close_path(); c.stroke()
    for a in (0, 90, 180, 270):
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        leaf(c, 0, 0, math.radians(a), .025 if ca * ca > .5 else .0185, .0062)
    for sx, sy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        c.arc(sx * (w + .013), sy * (h + .012), .0042, 0, 7); c.fill()


def wykladzina():
    """Wall to wall carpet, 0.64 m tile."""
    a, b = Canvas(unit=N * 1.55), Canvas(unit=N)
    for i in range(3):
        for k in range(4):
            a.stamp(lozenge, (i + (.5 if k % 2 else 0)) / 3 + .02, (k + .5) / 4, 1.)
            def dot(c):
                c.move_to(-.009, 0); c.line_to(0, -.007); c.line_to(.009, 0); c.line_to(0, .007); c.close_path(); c.fill()
            b.stamp(dot, (i + (0 if k % 2 else .5)) / 3 + .02, (k + .5) / 4, 1.5)
    tuft = .74 + .26 * smooth(-1.2, .5, noise(low=150, high=480, power=0, seed=50))
    speck = smooth(2.25, 2.75, noise(low=70, high=330, power=.1, seed=51))
    save("Wykladzina", np.stack([np.clip(a.array() * tuft + .5 * speck, 0, 1), b.array() * tuft, pile(55)], -1))


def chodnik():
    """Runner: full 1.5 m width across U, 1.5 m of length along V."""
    w = 1.5
    x = ((np.arange(N) + .5) / N - .5) * w
    edge = w / 2 - np.abs(x)
    def band(c, t):
        return smooth(-.0016, .0016, t / 2 - np.abs(edge - c))
    gold = np.zeros((N, N), np.float32)
    border = np.repeat(smooth(-.0015, .0015, .170 - edge)[None], N, 0)
    for c, t in ((.022, .010), (.046, .0045), (.166, .009), (.150, .004)):
        gold = np.maximum(gold, band(c, t)[None])
    a = Canvas(unit=N / w)
    for k in range(15):
        # Border scroll between the gold lines.
        y = (k + .5) / 15
        for s in (-1, 1):
            def scroll(c):
                c.scale(s, 1)
                leaf(c, -.030, .028, math.radians(-52), .052, .0085, .006)
                leaf(c, .024, -.022, math.radians(128), .046, .0080, .006)
                c.arc(0, 0, .0095, 0, 7); c.fill()
            a.stamp(scroll, .5 + s * (w / 2 - .098) / w, y)
    for k in range(10):
        for i in range(-3, 4):
            px = (i + (.5 if k % 2 else 0)) * .185
            if abs(px) < .52:
                a.stamp(lozenge, .5 + px / w, (k + .5) / 10, 1.18)
    tuft = .72 + .28 * smooth(-1.2, .5, noise(low=170, high=490, power=0, seed=60))
    lane = np.exp(-(x / .30) ** 2)[None] * .055
    save("Chodnik", np.stack([border, np.maximum(gold, a.array()) * tuft, pile(65) - lane], -1))


def grain(seed, w=N, h=N, bands=15, warp=1.25):
    """Flat sawn timber. Rings follow slow, stretched noise along the plank."""
    x = np.arange(w)[None] / w
    slow = noise(w, h, 1, 7, 1.15, 1., 4.2, seed)
    fine = noise(w, h, 4, 40, .9, 1., 11., seed + 1)
    t = x * bands + warp * slow + .16 * fine
    f = t - np.floor(t)
    ring = np.where(f < .82, (f / .82) ** 1.9, (1 - f) / .18)
    fibre = noise(w, h, 60, 511, .15, 1., 46., seed + 2)
    pores = smooth(1.45, 2.3, noise(w, h, 90, 511, 0, 1., 21., seed + 3))
    return ring, fibre, pores, noise(w, h, 1, 4, 1, 1, 1, seed + 4)


def drewno():
    """Stained mahogany, 0.8 m across and 1.6 m along the grain."""
    ring, fibre, pores, tone = grain(70)
    t = np.clip(.47 + .30 * (ring - .4) + .085 * fibre + .075 * tone - .20 * pores, 0, 1)
    rgb = ramp(t, [(0, (.085, .040, .026)), (.3, (.190, .092, .056)), (.55, (.318, .163, .098)), (.8, (.437, .243, .150)), (1, (.53, .32, .205))])
    save("Drewno", rgb)


def jesion():
    """Lighter veneer for the seventies floor."""
    ring, fibre, pores, tone = grain(90, bands=19, warp=1.0)
    t = np.clip(.50 + .34 * (ring - .42) + .07 * fibre + .06 * tone - .15 * pores, 0, 1)
    rgb = ramp(t, [(0, (.24, .135, .062)), (.35, (.40, .245, .125)), (.65, (.53, .345, .19)), (1, (.65, .455, .275))])
    save("Jesion", rgb)


def parkiet():
    """Herringbone, five by one staves. The tile holds one full 0.7 m period."""
    n, M = 5, 2048
    u, v = np.meshgrid((np.arange(M) + .5) / M * 2 * n, (np.arange(M) + .5) / M * 2 * n)
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    k = (i - j) % (2 * n)
    horizontal = k < n
    along = np.where(horizontal, (u - (i - k)) / n, (v - (j - (2 * n - 1 - k))) / n)
    across = np.where(horizontal, v - j, u - i)
    ident = np.where(horizontal, ((i - k) % (2 * n)) * 31 + (j % (2 * n)), 1000 + ((j - (2 * n - 1 - k)) % (2 * n)) * 31 + (i % (2 * n)))
    table = np.random.default_rng(7).random((2000, 6))
    pick = table[ident]
    ring, fibre, pores, _ = grain(110, 1024, 2048, bands=9, warp=1.6)
    sx = ((pick[..., 0] + across * .17) * 1024).astype(int) % 1024
    sy = ((pick[..., 1] + along * .42) * 2048).astype(int) % 2048
    t = .46 + .27 * (ring[sy, sx] - .4) + .075 * fibre[sy, sx] - .16 * pores[sy, sx] + .34 * (pick[..., 2] - .5)
    rgb = ramp(np.clip(t, 0, 1), [(0, (.150, .078, .040)), (.3, (.285, .160, .084)), (.55, (.425, .258, .142)), (.8, (.55, .36, .212)), (1, (.64, .455, .29))])
    gap = np.minimum(np.minimum(across, 1 - across), np.minimum(along, 1 - along) * n)
    joint = smooth(.036, .010, gap)
    rgb *= (1 - .74 * joint)[..., None]
    scuff = noise(M, M, 2, 24, .8, seed=120)
    rgb *= (1 + .055 * scuff)[..., None]
    rgb = cv2.resize(rgb.astype(np.float32), (N, N), interpolation=cv2.INTER_AREA)
    save("Parkiet", rgb)
    # Every stave settles at its own angle and catches the lamp on its own.
    crown = -((across - .5) * 2) ** 2 * .9
    lean = (pick[..., 3] - .5) * 3.4 * across + (pick[..., 4] - .5) * 2.6 * along * n
    height = crown + lean - 5.5 * joint + .10 * fibre[sy, sx]
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * .5
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * .5
    lim = 1.4
    n3 = np.stack([np.clip(-dx * 9, -lim, lim) * .55, np.clip(dy * 9, -lim, lim) * .55, np.ones_like(dx)], -1).astype(np.float32)
    n3 = cv2.resize(n3, (N, N), interpolation=cv2.INTER_AREA)
    n3 /= np.linalg.norm(n3, axis=-1, keepdims=True)
    save("Parkiet_Normal", n3 * .5 + .5, 95)


def kafle():
    """Lobby floor: cream octagons with dark insets, 1.2 m tile, four per side."""
    M, k = 2048, 4
    u, v = np.meshgrid((np.arange(M) + .5) / M * k, (np.arange(M) + .5) / M * k)
    cu, cv_ = u - np.floor(u) - .5, v - np.floor(v) - .5
    corner = .5 - np.abs(cu) + .5 - np.abs(cv_)
    cut = .205
    oct_edge = np.minimum(np.minimum(.5 - np.abs(cu), .5 - np.abs(cv_)), (corner - cut) / math.sqrt(2))
    dot_edge = (cut - corner) / math.sqrt(2)
    is_dot = dot_edge > 0
    edge = np.where(is_dot, dot_edge, oct_edge)
    grout = smooth(.0135, .0065, edge)
    ident = np.where(is_dot, 500 + (np.round(u).astype(int) % k) * 7 + np.round(v).astype(int) % k, (np.floor(u).astype(int) % k) * 7 + np.floor(v).astype(int) % k)
    pick = np.random.default_rng(17).random((900, 4))[ident]
    vein = np.abs(noise(M, M, 2, 40, 1.25, seed=130))
    cloud = noise(M, M, 1, 20, 1.1, seed=131)
    cream = np.array([.69, .60, .45]) * (1 + .07 * (pick[..., 0] - .5) + .05 * cloud)[..., None] - (smooth(.14, 0, vein) * .075)[..., None]
    coal = np.array([.175, .150, .130]) * (1 + .35 * (pick[..., 1] - .5) + .16 * cloud)[..., None] + (smooth(.08, 0, vein) * .06)[..., None]
    rgb = np.where(is_dot[..., None], coal, cream)
    rgb = rgb * (1 - .10 * smooth(.05, 0, edge))[..., None]
    rgb = rgb * (1 - grout)[..., None] + np.array([.27, .23, .18]) * grout[..., None]
    save("Kafle", cv2.resize(rgb.astype(np.float32), (N, N), interpolation=cv2.INTER_AREA))
    lean = (pick[..., 2] - .5) * cu * 9 + (pick[..., 3] - .5) * cv_ * 9
    h = cv2.resize((lean - 5 * grout + .12 * cloud).astype(np.float32), (N, N), interpolation=cv2.INTER_AREA)
    normal_map("Kafle_Normal", h, .55)


def tynk():
    """Painted ceiling plaster, 2 m tile."""
    a = noise(low=2, high=14, power=1.2, seed=140)
    b = noise(low=40, high=300, power=.6, seed=141)
    strokes = noise(low=8, high=160, power=.7, ax=1., ay=5., seed=142)
    crack = smooth(.016, .0, np.abs(noise(low=1, high=26, power=1.35, seed=143))) * smooth(.2, 1.2, noise(low=1, high=4, power=1, seed=144))
    t = 1 + .030 * a + .018 * b + .014 * strokes - .16 * crack
    save("Tynk", np.array([.80, .755, .67]) * t[..., None])


def mosiadz():
    a = noise(low=3, high=30, power=1, seed=150)
    s = noise(low=30, high=500, power=.35, ax=1, ay=24, seed=151)
    spots = smooth(1.5, 2.6, noise(low=20, high=160, power=.4, seed=152))
    t = np.clip(.56 + .04 * a + .045 * s - .16 * spots, 0, 1)
    save("Mosiadz", ramp(t, [(0, (.25, .155, .062)), (.4, (.58, .395, .165)), (.7, (.735, .53, .245)), (1, (.86, .665, .36))]))


def tkanina():
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    weave = np.sin(x * np.pi / 2) * np.sin(y * np.pi / 2)
    a = noise(low=20, high=300, power=.4, ax=1, ay=6, seed=160)
    save("Tkanina", (.72 + .055 * weave + .045 * a + .03 * noise(low=2, high=9, power=1, seed=161))[..., None] * np.array([1, .985, .95]))


def szklo():
    """Reeded glass, 0.3 m tile, soft light through every reed."""
    x = (np.arange(N) + .5) / N * 22 % 1
    reed = .74 + .26 * np.sin(np.pi * x) ** .7
    glint = np.exp(-((x - .30) / .055) ** 2) * .16
    haze = noise(low=1, high=5, power=1, seed=170) * .03
    save("SzkloPrazki", np.clip((reed + glint)[None] + haze, 0, 1)[..., None] * np.array([1, .985, .95]))


def pryzmat():
    """Prismatic cover of the cabin lamp, 0.12 m tile."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N * 6
    u, v = x % 1 - .5, y % 1 - .5
    face = np.where(np.abs(u) > np.abs(v), np.where(u > 0, .80, .92), np.where(v > 0, .72, 1.))
    edge = smooth(0, .07, np.abs(np.abs(u) - np.abs(v))) * smooth(.5, .44, np.maximum(np.abs(u), np.abs(v)))
    top = np.exp(-((u + .12) ** 2 + (v + .14) ** 2) / .012) * .25
    img = np.clip(face * (.80 + .20 * edge) + top + .02 * noise(low=1, high=8, power=1, seed=181), 0, 1)
    save("Pryzmat", img[..., None] * np.array([1, .985, .95]))


def stal():
    """Brushed door sheet, 0.5 m tile, brushed along V."""
    s = noise(low=24, high=511, power=.25, ax=1, ay=40, seed=190)
    a = noise(low=2, high=12, power=1, ax=1, ay=5, seed=191)
    scratch = smooth(2.5, 3.4, noise(low=60, high=400, power=.1, ax=1, ay=9, seed=192))
    t = np.clip(.62 + .060 * s + .022 * a + .07 * scratch, 0, 1)
    save("Stal", t[..., None] * np.array([1.0, .90, .76]))


def fornir():
    """Lacquered flame mahogany for the cabin. One picture is one wall panel, u repeats."""
    w, h = 1024, 2048
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = np.abs(x / w * 2 - 1), 1 - y / h
    drift = noise(w, h, 1, 5, 1.6, 1, 1.6, 211)
    fine = noise(w, h, 4, 26, 1.4, 1.5, .5, 212)
    # Nested arches climb along the middle and straighten out near the edges.
    arch = 8.5 * v - 5.4 * u ** 1.7 * (1 - .25 * v) + .42 * drift + .13 * fine
    ring = .5 + .5 * np.sin(2 * np.pi * arch)
    ring = .62 * ring ** 1.6 + .38 * (.5 + .5 * np.sin(2 * np.pi * arch * 2.63 + 1.1))
    fibre = noise(w, h, 40, 420, .35, 1, 30, 213)
    pores = smooth(1.5, 3.2, noise(w, h, 60, 400, .15, 1, 13, 214))
    sheen = noise(w, h, 2, 14, 1.1, .5, 2.2, 215)       # silk that runs across the grain
    t = np.clip(.44 + .20 * (ring - .45) + .040 * fibre + .050 * sheen + .045 * drift - .13 * pores, 0, 1)
    # Edges are toned darker, the way old panels were finished.
    edge = np.minimum(smooth(1.0, .86, u), 1) * smooth(0, .035, v) * smooth(1, .965, v)
    t *= .84 + .16 * edge
    save("Fornir", ramp(t, [(0, (.070, .026, .015)), (.3, (.205, .080, .042)), (.5, (.330, .142, .074)), (.7, (.430, .205, .110)), (1, (.56, .31, .18))]))


ALL = [fornir, pryzmat, stal, szklo, tapeta_adamaszek, tapeta_kwiaty, tapeta_pasy, tapeta_owale, wykladzina, chodnik, drewno, jesion, parkiet, kafle, tynk, mosiadz, tkanina]
if __name__ == "__main__":
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]:
            f()
