"""Strips of 8 x 4 frames for the paintings that come alive.

Frame 0 is the ordinary picture. Frames 1-19 change it, 20-31 repeat until the
doors close. Needs the cut-outs from postacie.py. Run: python3 zywe.py [names]
"""
import math, sys
import cv2
import numpy as np
from PIL import Image
import obrazy as o
from tekstury import noise, smooth, save

COLS, ROWS, CELL, START, COUNT = 8, 4, 256, 20, 32
CACHE = "/tmp/korytarze/postac_"


def ease(i, a, b):
    t = min(1., max(0., (i - a) / (b - a)))
    return t * t * (3 - 2 * t)


def loop(i, k=1, shift=0.):
    """Seamless wave for the looping part."""
    return math.sin(2 * math.pi * (k * (i - START) / (COUNT - START) + shift))


def sprite(name):
    a = np.asarray(Image.open(CACHE + name + ".png").convert("RGBA"), np.float32) / 255
    return a[..., :3], a[..., 3]


def paste(img, name, x, y, height, shade=(1, 1, 1), opacity=1., cut=None, flip=False, blur=0.):
    """Feet at (x, y) in fractions of the picture, `height` too. `cut`: water line."""
    rgb, a = sprite(name)
    ys, xs = np.nonzero(a > .05)
    rgb, a = rgb[ys.min():ys.max() + 1, xs.min():xs.max() + 1], a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    if flip: rgb, a = rgb[:, ::-1], a[:, ::-1]
    h, w = img.shape[:2]
    H = max(3, int(height * h)); W = max(2, int(H * a.shape[1] / a.shape[0]))
    inter = cv2.INTER_AREA if H < a.shape[0] else cv2.INTER_CUBIC
    rgb, a = cv2.resize(rgb, (W, H), interpolation=inter), np.clip(cv2.resize(a, (W, H), interpolation=inter), 0, 1)
    if blur: a = cv2.GaussianBlur(a, (0, 0), blur)
    if cut is not None:
        edge = np.arange(H)[:, None] / H
        a = a * smooth(cut + .035, cut - .02, edge + .012 * np.sin(np.arange(W)[None] * .55))
    x0, y0 = int(x * w - W / 2), int(y * h - H)
    sx, sy = max(0, -x0), max(0, -y0)
    ex, ey = min(W, w - x0), min(H, h - y0)
    if ex <= sx or ey <= sy: return img
    out = img.copy()
    k = (a[sy:ey, sx:ex] * opacity)[..., None]
    zone = out[y0 + sy:y0 + ey, x0 + sx:x0 + ex]
    out[y0 + sy:y0 + ey, x0 + sx:x0 + ex] = zone * (1 - k) + rgb[sy:ey, sx:ex] * np.asarray(shade, np.float32) * k
    return out


def strip(name, frame, w, h, quality=90):
    sheet = np.zeros((ROWS * CELL, COLS * CELL, 3), np.float32)
    for i in range(COUNT):
        f = np.clip(frame(i, w, h), 0, 1).astype(np.float32)
        y, x = i // COLS * CELL, i % COLS * CELL
        sheet[y:y + CELL, x:x + CELL] = cv2.resize(f, (CELL, CELL), interpolation=cv2.INTER_AREA)
    save("Zywy_" + name, sheet, quality)


# ---------------------------------------------------------------------------
def portret(i, w, h):
    """The lift operator in oils. The other one takes his place in the frame."""
    x, y = o.grid(w, h)
    dark = ease(i, 3, 16)
    back = np.array([.205, .150, .095], np.float32) * (1.30 - 1.15 * np.hypot((x - .44) * .9, y - .42))[..., None] * (1 - .45 * dark)
    back = back + .016 * cv2.resize(noise(256, 256, 2, 50, .9, seed=700 + (i // 3) * (i > 0)), (w, h))[..., None]
    def man(name):
        rgb, a = sprite(name)
        return cv2.resize(rgb, (w, h), interpolation=cv2.INTER_AREA), cv2.resize(a, (w, h), interpolation=cv2.INTER_AREA)
    if i >= START:
        order = [6, 7, 8, 9, 8, 7, 6, 7, 8, 9, 8, 7]
        k = order[i - START]
    else:
        k = 1 + int(round(5 * ease(i, 8, 19)))
    a_rgb, a_a = man("portret_0"); b_rgb, b_a = man(f"portret_{k}")
    # Paint runs from the top: the cap first, the smile last.
    n = cv2.resize(noise(256, 256, 3, 24, .9, 1, .4, 710), (w, h))
    t = smooth(-.10, .10, ease(i, 1, 12) * 1.5 - .15 - y + .055 * n)
    rgb = a_rgb * (1 - t[..., None]) + b_rgb * t[..., None]; al = a_a * (1 - t) + b_a * t
    img = back * (1 - al[..., None]) + rgb * 1.05 * al[..., None]
    if i >= 8:
        # The arrows light up in turn, like a lift that cannot decide.
        lit = smooth(.34, .44, b_rgb[..., 0] - b_rgb[..., 2]) * smooth(.60, .75, b_rgb[..., 0]) * b_a * smooth(.14, .11, np.abs(y - .34)) * (y > .25)
        side = smooth(.42, .47, x) if i % 4 < 2 else smooth(.47, .42, x)
        g = lit * (.35 + .65 * side) * ease(i, 8, 14)
        img = img + (cv2.GaussianBlur(g, (0, 0), 1.0) * .9 + cv2.GaussianBlur(g, (0, 0), 7) * 1.5)[..., None] * np.array([1., .70, .30], np.float32)
    return o.oil(img, 2)


def brzozy(i, w, h):
    """Someone steps out from behind the birch."""
    def ghost(img):
        if i < 3: return img
        t = ease(i, 3, 17)
        k = 0 if i < 9 else 1 if i < 13 else 2 if i < 17 else 3
        x = .455 - .120 * t
        if i >= START: k, x = (3, 3, 2, 2, 2, 3, 3, 3, 2, 2, 3, 3)[i - START], .335 + .008 * loop(i)
        img = paste(img, f"reka_{k}", x + .02, .905, .80, (.05, .04, .04), .55 * t, flip=True, blur=5)
        return paste(img, f"reka_{k}", x, .90, .78, (1.02, .98, .92), min(1, .5 + t), flip=True)
    return o.birches(w, h, ghost, .75 * ease(i, 2, 14))


def jelen(i, w, h, **k):
    t = ease(i, 2, 13)
    evil = ease(i, 9, 18)
    k = dict(dict(at=(.45, .80), size=.43), **k)
    if i >= START:
        return o.stag(w, h, 1., 1., .30 + .10 * loop(i), .45 + .55 * max(0, loop(i, 1, .15)), glint=.55 + .45 * abs(loop(i, 1)), **k)
    return o.stag(w, h, t, evil, .30 * ease(i, 12, 19), .45 * ease(i, 14, 19), **k)


def jelen_pion(i, w, h):
    return jelen(i, w, h, at=(.29, .945), size=.43)


def kwiaty(i, w, h):
    look = (0., 0.)
    shut = ()
    if i >= START:
        gaze = [(0, .1), (0, .1), (-.9, .1), (-.9, .2), (-.9, .1), (0, .1), (0, .1), (.9, 0), (.9, .1), (.9, .1), (0, .1), (0, .1)]
        look = gaze[i - START]
        shut = {23: (4, 12), 27: (0, 8, 20), 30: (16, 24)}.get(i, ())
    elif i > 12:
        look = [(-.8, -.3), (-.8, -.3), (.8, -.2), (.8, .1), (.3, .1), (0, .1), (0, .1)][i - 13]
    return o.bouquet(w, h, ease(i, 5, 12), ease(i, 1, 15), look, shut)


def jezioro(i, w, h):
    """A woman in the water. Each time you look she stands closer."""
    steps = [(4, .22, .60, .13), (7, .30, .66, .21), (10, .40, .74, .33), (13, .47, .86, .52), (16, .50, 1.10, .86)]
    def ghost(img):
        now = [s for s in steps if i >= s[0]]
        if not now: return img
        _, x, y, size = now[-1]
        k = (len(now) * 2) % 3
        if i >= START:
            k = (1, 1, 0, 0, 3, 4, 4, 4, 3, 0, 2, 2)[i - START]; x += .006 * loop(i)
        cut = .60 if size < .6 else .68
        water = y - size * (1 - cut)
        # Broken reflection first, then the figure down to her waist.
        rgb = paste(np.zeros_like(img), f"kobieta_{k}", x, y, size, (1, 1, 1), 1., cut)
        al = paste(np.zeros_like(img), f"kobieta_{k}", x, y, size, (0, 0, 0), 1., cut)
        m = np.clip(paste(np.zeros_like(img) + 1, f"kobieta_{k}", x, y, size, (0, 0, 0), 1., cut)[..., 0], 0, 1)
        line = int(water * h)
        ref, rm = np.zeros_like(img), np.ones(img.shape[:2], np.float32)
        n = min(line, h - line)
        if n > 0:
            ref[line:line + n], rm[line:line + n] = rgb[line - n:line][::-1], m[line - n:line][::-1]
        wob = (np.sin(np.arange(h) * .9 + i * 1.7) * w * .006).astype(int)
        for yy in range(line, min(h, line + n)):
            ref[yy], rm[yy] = np.roll(ref[yy], wob[yy], 0), np.roll(rm[yy], wob[yy], 0)
        img = img * (1 - (1 - rm)[..., None] * .38) + ref * .38
        img = paste(img, f"kobieta_{k}", x, y, size, (.92, .95, .96), 1., cut)
        ring = np.exp(-(((o.grid(w, h)[1] - water) / .008) ** 2)) * np.exp(-(((o.grid(w, h)[0] - x) / (size * .23)) ** 4))
        return img + (ring * .22)[..., None]
    return o.lake(w, h, ghost, .60 * ease(i, 2, 12))


def morze(i, w, h):
    """The storm grows a face while the ship goes down."""
    rgb, a = sprite("twarz")
    g = rgb @ np.array([.3, .6, .1], np.float32); g = np.clip(np.where(a > .5, g, .02) * 1.35, 0, 1)
    grow = 1.02 + .10 * ease(i, 3, 19) + (.012 * loop(i) if i >= START else 0)
    H = int(h * .80 * grow)
    f = cv2.GaussianBlur(cv2.resize(g, (H, H)), (0, 0), 1.6)
    m = cv2.GaussianBlur(cv2.resize((a > .5).astype(np.float32), (H, H)), (0, 0), 11)
    m *= smooth(1., .70, np.arange(H)[:, None] / H)
    face, mask = np.zeros((h, w), np.float32), np.zeros((h, w), np.float32)
    x0, y0 = int(.36 * w - H / 2), int(-.07 * h)
    ys, xs = slice(max(0, y0), min(h, y0 + H)), slice(max(0, x0), min(w, x0 + H))
    face[ys, xs] = f[ys.start - y0:ys.stop - y0, xs.start - x0:xs.stop - x0]; mask[ys, xs] = m[ys.start - y0:ys.stop - y0, xs.start - x0:xs.stop - x0]
    drift = cv2.resize(noise(256, 256, 3, 30, .9, 1, 1.6, 720), (w, h))
    def clouds(img):
        t = ease(i, 2, 16)
        img = img * (1 - .35 * t)
        k = (mask * t * np.clip(.92 + .10 * drift, 0, 1))[..., None]
        return img * (1 - k) + (face[..., None] ** 1.15 * np.array([.62, .66, .63], np.float32) + .035) * k
    s = ease(i, 5, 19)
    if i >= START: s = 1
    return o.sea(w, h, clouds, s, .55 * ease(i, 4, 16), .5 * ease(i, 2, 14))


NIGHT = {}


def miasto(i, w, h):
    """The moon over the city opens."""
    if i < 2: eye = None
    elif i < START: eye = (max(.03, ease(i, 5, 11)) * (.1 if i == 14 else 1), [0, .28, .28, -.28, -.28, 0, 0][min(6, max(0, i - 11))] if i > 11 else 0., .06)
    else:
        gx = [0, 0, 0, .26, .26, 0, 0, 0, -.26, -.26, 0, 0][i - START]
        eye = (.08 if i in (22, 27) else 1., gx, .10)
    img = o.night(1024, 512, (.60, .235), 1., eye, 1 - .92 * ease(i, 3, 15), 1 + .9 * ease(i, 4, 12))
    return o.photo(cv2.resize(np.clip(img[:, 60:716] * 1.9, 0, 1), (w, h), interpolation=cv2.INTER_AREA), 311 + i)


def tramwaj(i, w, h):
    """A man stands between the rails. He is nearer after every cut."""
    steps = [(3, .52, .60, .15), (6, .51, .66, .24), (9, .50, .75, .37), (12, .495, .90, .58), (15, .49, 1.16, .94)]
    def ghost(img):
        now = [s for s in steps if i >= s[0]]
        if not now: return img
        _, x, y, size = now[-1]
        k = 0 if i < 15 else 1 if i < 18 else 2
        if i >= START: k = (2, 2, 1, 1, 2, 2, 2, 1, 0, 0, 1, 2)[i - START]
        img = paste(img, f"stoi_{k}", x, y, size, (.80, .80, .80), 1.)
        return img
    flick = 1. if i < 3 else (.25 if i in (4, 7, 10, 13, 16) else .8)
    return o.photo(o.tram(w, h, ghost, flick) * (1 - .35 * ease(i, 2, 14)), 312 + i)


def hotel(i, w, h):
    """All lights come on. Every window has somebody in it."""
    order = np.random.default_rng(9).permutation(35)
    count = 35 * ease(i, 2, 13)
    def windows(row, col, lit):
        n = int(order[row * 5 + col])
        if i < 2: return lit, 0.
        on = n < count or lit
        if i >= START:
            # They go dark again, all but one, and that one comes closer.
            one = (row, col) == (0, 2)
            phase = (i - START)
            if phase >= 5 and not one: return False, 0.
            return True, 1.15 + (.55 if one and phase >= 5 else 0)
        return on, (ease(i, 8, 17) if on else 0.)
    return o.photo(o.facade(w, h, windows, 1. if i < 6 or i % 3 else .2), 314 + i)


ALL = dict(portret=(portret, 270, 360), brzozy=(brzozy, 270, 360), jelen=(jelen, 360, 270), jelen_pion=(jelen_pion, 270, 360), kwiaty=(kwiaty, 270, 360),
           jezioro=(jezioro, 360, 270), morze=(morze, 360, 270), miasto=(miasto, 360, 270), tramwaj=(tramwaj, 360, 270), hotel=(hotel, 270, 360))
if __name__ == "__main__":
    for name, (f, w, h) in ALL.items():
        if len(sys.argv) < 2 or name in sys.argv[1:]:
            strip(name, f, w, h)
