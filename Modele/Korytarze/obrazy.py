"""Pictures, door plates, signs, the lobby rug and night views. Run: python3 obrazy.py [names]"""
import math, sys
import cairocffi as cairo
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from tekstury import noise, smooth, ramp, save, leaf, lozenge, Canvas, OUT
from pathlib import Path

FONTS = Path(__file__).resolve().parents[2] / "Archiwum/Hotel/Browser/fonts"
SANS, SERIF = str(FONTS / "Jost_400Regular.ttf"), str(FONTS / "CormorantGaramond_400Regular.ttf")


def alpha(w, h, draw, ss=1):
    s = cairo.ImageSurface(cairo.FORMAT_A8, w * ss, h * ss)
    c = cairo.Context(s)
    c.scale(ss, ss)
    draw(c)
    s.flush()
    a = np.frombuffer(s.get_data(), np.uint8).reshape(h * ss, s.get_stride())[:, :w * ss].astype(np.float32) / 255
    return a if ss == 1 else cv2.resize(a, (w, h), interpolation=cv2.INTER_AREA)


def over(img, color, a):
    a = np.asarray(a, np.float32)[..., None]
    return img * (1 - a) + np.asarray(color, np.float32) * a


def grid(w, h):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return x / w, y / h


def ridge(w, h, base, amp, seed, low=1, high=24, power=1.2):
    r = np.random.default_rng(seed)
    x = np.arange(w) / w
    y = sum(amp * k ** -power * np.sin(2 * np.pi * (k * x * .5 + r.random())) for k in range(low, high))
    yy = np.arange(h)[:, None] / h
    return smooth(-.004, .004, yy - (base - y)[None])


def trees(w, h, base, size, count, seed, x0=0., x1=1.):
    r = np.random.default_rng(seed)
    def draw(c):
        for _ in range(count):
            x, s = r.uniform(x0, x1) * w, size * h * r.uniform(.55, 1.25)
            c.rectangle(x - s * .025, base * h - s * .5, s * .05, s * .55)
            c.fill()
            for _ in range(150):
                # Small tufts inside an uneven crown, thinner towards its edge.
                a = r.uniform(0, 7)
                d = r.uniform(0, 1) ** .55 * s * (.30 + .06 * math.sin(3 * a + s))
                c.arc(x + math.cos(a) * d * .86, base * h - s * .68 + math.sin(a) * d * 1.05, s * r.uniform(.018, .06), 0, 7)
                c.fill()
    return alpha(w, h, draw)


def oil(img, size=4, varnish=True):
    u = (np.clip(img, 0, 1) * 255).astype(np.uint8)
    p = cv2.xphoto.oilPainting(u, size, 1).astype(np.float32) / 255
    p = .75 * p + .25 * img
    h, w = p.shape[:2]
    canvas = noise(512, 512, 90, 250, 0, seed=5)[:h % 513 or 512, :w % 513 or 512]
    canvas = cv2.resize(canvas, (w, h))
    p = p * (1 + .035 * canvas)[..., None]
    if varnish:
        x, y = grid(w, h)
        d = np.hypot((x - .5) * 1.25, (y - .5) * 1.25)
        p = p * np.array([1., .93, .78], np.float32) * (1.04 - .62 * d ** 2.2)[..., None]
    return np.clip(p, 0, 1)


def sky(w, h, stops, seed, cloud=.10):
    x, y = grid(w, h)
    img = ramp(y, stops).astype(np.float32)
    n = cv2.resize(noise(512, 512, 2, 60, 1.25, 1, 2.6, seed), (w, h))
    return img + (n * cloud * smooth(.75, .1, y))[..., None] * np.array([1, .92, .8], np.float32)


def lake(w=640, h=480, ghost=None, dusk=0.):
    img = sky(w, h, [(0, (.27, .33, .37)), (.33, (.60, .52, .40)), (.50, (.86, .66, .40)), (1, (.5, .42, .3))], 3)
    img = over(img, (.32, .32, .30), ridge(w, h, .47, .035, 4))
    img = over(img, (.20, .21, .165), trees(w, h, .555, .16, 34, 6))
    x, y = grid(w, h)
    water = smooth(.545, .552, y)
    mirror = cv2.GaussianBlur(np.flipud(img), (0, 0), 3.5)
    mirror = np.roll(mirror, int(.10 * h), 0)
    ripples = cv2.resize(noise(512, 512, 6, 120, .8, 1, .12, 8), (w, h))
    img = img * (1 - water[..., None]) + (mirror * .74 + ripples[..., None] * .022) * water[..., None]
    img = img * (1 - dusk * np.array([.62, .50, .40], np.float32))
    if ghost: img = ghost(img)
    img = over(img, (.115, .105, .075), ridge(w, h, .93, .06, 9, high=40, power=1))
    img = over(img, (.085, .085, .058), trees(w, h, 1.0, .82, 3, 10, .02, .17))
    img = over(img, (.10, .095, .062), trees(w, h, .97, .56, 3, 12, .86, .98))
    return oil(img)


def birches(w=480, h=640, ghost=None, dusk=0.):
    img = sky(w, h, [(0, (.58, .60, .52)), (.45, (.74, .64, .42)), (.62, (.55, .43, .24)), (1, (.30, .22, .12))], 21, .05)
    img = over(img, (.50, .36, .16), .8 * trees(w, h, .60, .52, 26, 22))
    img = over(img, (.36, .25, .11), ridge(w, h, .64, .03, 23))
    r = np.random.default_rng(24)
    for d, n, tone in ((.4, 13, (.60, .56, .47)), (.7, 8, (.74, .71, .62)), (1., 5, (.88, .85, .76))):
        if d == 1.:
            img = img * (1 - dusk * np.array([.55, .52, .42], np.float32))
            if ghost: img = ghost(img)
            tone = tuple(v * (1 - .45 * dusk) for v in tone)
        spec = [(r.uniform(0, 1), r.uniform(-.03, .03)) for _ in range(n)]
        def trunks(c):
            for x0, lean in spec:
                wd = .012 + .024 * d
                c.move_to((x0 - wd) * w, (.63 + .30 * d) * h)
                c.line_to((x0 + lean - wd * .55) * w, 0); c.line_to((x0 + lean + wd * .55) * w, 0); c.line_to((x0 + wd) * w, (.63 + .30 * d) * h); c.fill()
        a = alpha(w, h, trunks)
        shade = np.clip(1 - .55 * smooth(-.5, 1.4, np.gradient(cv2.GaussianBlur(a, (0, 0), 5 * d + 2), axis=1) * 26), .3, 1)
        img = img * (1 - a[..., None]) + np.array(tone, np.float32) * shade[..., None] * a[..., None]
        def marks(c):
            for x0, lean in spec:
                for _ in range(int(15 + 14 * d)):
                    y = r.uniform(0, .6 + .3 * d)
                    c.rectangle((x0 + lean * (1 - y) + r.uniform(-.02, .012) * d) * w, y * h, r.uniform(.008, .028) * d * w, r.uniform(.0025, .008) * h); c.fill()
        img = over(img, (.13, .115, .095), np.minimum(alpha(w, h, marks), a) * .9)
    img = over(img, (.62, .42, .14), .62 * smooth(1.1, 1.9, cv2.resize(noise(512, 512, 30, 160, .4, seed=26), (w, h))) * smooth(.52, .16, grid(w, h)[1]))
    return oil(img)


def sea(w=640, h=480, clouds=None, sink=0., tilt=0., dusk=0.):
    img = sky(w, h, [(0, (.16, .19, .22)), (.4, (.42, .43, .41)), (.56, (.62, .57, .46)), (1, (.2, .24, .25))], 41, .16)
    if clouds: img = clouds(img)
    x, y = grid(w, h)
    waves = cv2.resize(noise(512, 512, 5, 110, .95, 1, .22, 42), (w, h))
    water = ramp(np.clip((y - .55) / .45, 0, 1), [(0, (.38, .42, .40)), (.4, (.20, .27, .28)), (1, (.085, .125, .14))]) + (waves * (.03 + .09 * np.clip(y - .55, 0, 1)))[..., None]
    img = np.where((y > .555)[..., None], water, img).astype(np.float32)
    img = over(img, (.70, .70, .64), .55 * smooth(1.1, 2.2, waves) * smooth(.60, .9, y))
    def ship(c):
        c.rectangle(0, 0, w, .592 * h); c.clip()
        c.translate(.60 * w, (.585 + .17 * sink) * h); c.rotate(tilt); c.scale(w * .11, w * .11)
        c.move_to(-.62, -.10); c.line_to(.66, -.13); c.line_to(.46, .10); c.line_to(-.46, .10); c.fill()
        for m, t in ((-.28, 1.05), (.12, 1.25), (.42, .9)):
            c.rectangle(m - .012, -t, .024, t); c.fill()
            for k in range(3):
                y0 = -t * (.94 - .27 * k); c.move_to(m - .13 - .035 * k, y0 + .22 * t); c.curve_to(m - .05, y0 + .12, m - .05, y0 + .05, m - .10 - .03 * k, y0)
                c.line_to(m + .10 + .03 * k, y0); c.curve_to(m + .16, y0 + .06, m + .16, y0 + .14, m + .13 + .035 * k, y0 + .22 * t); c.fill()
    img = over(img, (.09, .085, .08), alpha(w, h, ship) * .92)
    return oil(img * (1 - .35 * dusk))


def stag(w=640, h=480, turn=0., evil=0., tilt=0., jaw=0., at=(.50, .70), size=.30, glint=1.):
    """The picture every Polish hotel had: a stag at dawn. `turn` brings the head round to us."""
    k = 1 - .55 * evil
    img = sky(w, h, [(0, (.36 * k, .40 * k, .38 * k)), (.35, (.72 * k, .62 * k, .42 * k)), (.55, (.90 * k, .74 * (k - .15 * evil), .46 * (k - .2 * evil))), (1, (.45, .36, .2))], 61, .07)
    img = over(img, (.50 * k, .47 * k, .37 * k), .85 * trees(w, h, .60, .34, 40, 62))
    img = over(img, (.30 * k, .29 * k, .20 * k), trees(w, h, .66, .46, 9, 63, -.02, .30))
    img = over(img, (.27 * k, .265 * k, .18 * k), trees(w, h, .66, .52, 7, 64, .78, 1.02))
    img = over(img, (.33 * k, .30 * k, .16 * k), ridge(w, h, .69, .022, 65))
    unit = h * size
    def place(c):
        c.translate(at[0] * w, at[1] * h); c.scale(unit, unit)
    def body(c):
        place(c)
        c.move_to(-.55, -.62); c.curve_to(-.30, -.74, .05, -.66, .22, -.70); c.curve_to(.34, -.80, .40, -1.02, .44, -1.16)
        c.line_to(.62, -1.12); c.curve_to(.60, -.94, .56, -.70, .46, -.50); c.curve_to(.36, -.30, .16, -.31, 0, -.30); c.curve_to(-.20, -.24, -.36, -.30, -.50, -.26)
        c.curve_to(-.66, -.34, -.66, -.55, -.55, -.62); c.fill()
        c.set_line_cap(cairo.LINE_CAP_ROUND)
        for x0, x1, x2 in ((-.50, -.60, -.54), (-.36, -.34, -.40), (.24, .30, .25), (.38, .46, .48)):
            c.set_line_width(.105); c.move_to(x0, -.40); c.line_to((x0 + x1) / 2, -.16); c.stroke()
            c.set_line_width(.055); c.move_to((x0 + x1) / 2, -.18); c.line_to(x1, .10); c.line_to(x2, .40); c.stroke()
    # The head is drawn from the side, then narrows and opens again from the front.
    side = max(0., 1 - 2 * turn); front = max(0., 2 * turn - 1)
    def head(c):
        place(c); c.translate(.52, -1.17); c.rotate(tilt)
        if side:
            c.scale(max(.16, side), 1)
            c.move_to(-.09, .06); c.curve_to(-.06, -.10, .06, -.11, .14, -.05); c.line_to(.31, .07); c.curve_to(.32, .13, .26, .155, .18, .125); c.curve_to(.08, .16, -.02, .20, -.09, .06); c.fill()
            leaf(c, -.05, -.05, math.radians(-150), .15, .035)
        else:
            c.scale(.42 + .58 * front, 1)
            c.move_to(-.105, -.09); c.curve_to(-.09, -.16, .09, -.16, .105, -.09); c.curve_to(.10, .04, .062, .12, .052, .215); c.curve_to(.035, .255, -.035, .255, -.052, .215); c.curve_to(-.062, .12, -.10, .04, -.105, -.09); c.fill()
            leaf(c, -.09, -.08, math.radians(-160), .18, .04); leaf(c, .09, -.08, math.radians(-20), .18, .04)
            if jaw:
                c.move_to(-.045, .20); c.curve_to(-.040, .24 + .20 * jaw, .040, .24 + .20 * jaw, .045, .20); c.fill()
    def antlers(c):
        place(c); c.translate(.52, -1.25); c.rotate(tilt); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_width(.032)
        spread = .35 + .65 * front if front else .55
        for s_ in (-1, 1):
            g = spread if (front or s_ > 0) else -.55
            if side: g = (.30 if s_ > 0 else -.28) * (.6 + .4 * side)
            else: g = s_ * (.30 + .14 * front)
            c.move_to(s_ * .045, 0); c.curve_to(g * 1.2, -.18, g * 1.5, -.42, g * .9, -.74); c.stroke()
            for t, dx, dy in ((.25, .16, -.13), (.5, .20, -.15), (.75, .15, -.15)):
                px = s_ * .045 * (1 - t) + g * 1.15 * math.sin(math.pi * min(1, t * .8 + .15)); py = -.72 * t
                c.move_to(px, py); c.line_to(px + math.copysign(dx, g) * .8, py + dy); c.stroke()
    fur = np.array([.20, .125, .07], np.float32) * (1 - .35 * evil); warm = np.array([.20, .12, .05], np.float32) * k
    for draw in (antlers, body, head):
        a = alpha(w, h, draw, 2)
        soft = cv2.GaussianBlur(a, (0, 0), 6 * w / 640)
        lit = np.clip(.5 + 9 * (soft - np.roll(soft, max(2, int(4 * w / 640)), 0)), 0, 1)
        col = fur + lit[..., None] * warm
        if draw is head: col = col * (1 - .85 * evil) + (np.array([.60, .56, .46], np.float32) * (.45 + .55 * lit[..., None])) * .85 * evil
        if draw is antlers: col = col * 1.2
        img = img * (1 - a[..., None]) + col * a[..., None]
    if front > .2:
        def holes(c):
            place(c); c.translate(.52, -1.17); c.rotate(tilt); c.scale(.42 + .58 * front, 1)
            for s_ in (-1, 1):
                c.save(); c.translate(s_ * .062, -.035); c.scale(1, 1.25); c.arc(0, 0, .021 + .019 * evil, 0, 7); c.fill(); c.restore()
                c.arc(s_ * .018, .195, .010, 0, 7); c.fill()
            if jaw:
                c.move_to(-.034, .215); c.curve_to(-.030, .23 + .16 * jaw, .030, .23 + .16 * jaw, .034, .215); c.fill()
        img = over(img, (.025, .015, .012), alpha(w, h, holes, 2) * min(1, front * 1.4))
        def glints(c):
            place(c); c.translate(.52, -1.17); c.rotate(tilt); c.scale(.42 + .58 * front, 1)
            for s_ in (-1, 1): c.arc(s_ * .062, -.035, .0125, 0, 7); c.fill()
        if evil: img = over(img, (1., .80, .42), alpha(w, h, glints, 2) * evil * glint)
    grass = cv2.resize(noise(512, 512, 40, 240, .3, 1, .18, 66), (w, h))
    img = over(img, (.20 * k, .185 * k, .09 * k), smooth(.86, 1.02, grid(w, h)[1] + .06 * grass) * .9)
    return oil(img, 4 if w > 400 else 2)


def bouquet(w=480, h=640, eyes=0., wilt=0., look=(0., 0.), shut=()):
    x, y = grid(w, h)
    img = np.array([.20, .165, .125], np.float32) * (1.25 - .8 * np.hypot(x - .42, y - .42))[..., None] + .02 * cv2.resize(noise(512, 512, 2, 40, 1, seed=81), (w, h))[..., None]
    img = over(img, (.24, .15, .09), smooth(.795, .80, y)); img = img * (1 - .35 * smooth(.80, 1.0, y))[..., None]
    def vase(c):
        c.move_to(.40 * w, .56 * h); c.curve_to(.27 * w, .66 * h, .32 * w, .80 * h, .42 * w, .865 * h); c.line_to(.58 * w, .865 * h); c.curve_to(.68 * w, .80 * h, .73 * w, .66 * h, .60 * w, .56 * h); c.fill()
    a = alpha(w, h, vase)
    glaze = np.array([.30, .36, .37], np.float32) * (1.35 - 2.2 * np.abs(x - .43))[..., None] + (.5 * np.exp(-((x - .40) / .02) ** 2 - ((y - .68) / .06) ** 2))[..., None]
    img = img * (1 - a[..., None]) + glaze * a[..., None]
    r = np.random.default_rng(83)
    for _ in range(46):
        px, py, an = r.normal(.5, .15) * w, r.normal(.40, .10) * h, r.uniform(0, 7)
        img = over(img, np.array([.20, .24, .11]) * (1 - np.array([.1, .55, .4]) * wilt) * r.uniform(.5, 1.3), alpha(w, h, lambda c: leaf(c, px, py + .05 * wilt * h, an, .16 * w, .024 * w)) * .9)
    for i in range(30):
        px, py, s = r.normal(.5, .15) * w, r.normal(.355, .105) * h, r.uniform(.035, .068) * w
        base = np.array([(.70, .30, .24), (.82, .72, .56), (.58, .18, .17), (.76, .52, .34)][i % 4])
        base = base * (1 - .62 * wilt) + np.array([.16, .05, .06]) * wilt
        py += .035 * wilt * h * r.uniform(.2, 1.4)
        for k, q in enumerate((1., .72, .42)):
            def bloom(c):
                for j in range(9):
                    an = j * 2 * math.pi / 9 + k * .35
                    c.arc(px + math.cos(an) * s * q * .62, py + math.sin(an) * s * q * .62, s * q * .46, 0, 7); c.fill()
            img = over(img, base * (.62 + .24 * k) * r.uniform(.85, 1.1), alpha(w, h, bloom))
        if eyes and i % 2 == 0:
            lid = eyes * (0.08 if i in shut else 1.)
            def ball(c): c.save(); c.translate(px, py); c.scale(1, max(.03, .78 * lid)); c.arc(0, 0, s * .74, 0, 7); c.restore(); c.fill()
            def iris(c): c.save(); ball(c); c.new_path(); c.restore(); c.arc(px + look[0] * s * .30, py + look[1] * s * .24, s * .36, 0, 7); c.fill()
            def pupil(c): c.arc(px + look[0] * s * .30, py + look[1] * s * .24, s * .19, 0, 7); c.fill()
            m = alpha(w, h, ball, 2)
            img = over(img, (.07, .02, .02), np.clip(cv2.GaussianBlur(m, (0, 0), 2.2) * 1.5, 0, 1) * eyes * .8)
            img = over(img, (.86, .82, .70), m)
            img = over(img, (.30, .36, .22), np.minimum(alpha(w, h, iris, 2), m)); img = over(img, (.02, .015, .015), np.minimum(alpha(w, h, pupil, 2), m))
            def spark(c): c.arc(px + (look[0] * .30 - .10) * s, py + (look[1] * .24 - .12) * s, s * .07, 0, 7); c.fill()
            img = over(img, (1, 1, .95), np.minimum(alpha(w, h, spark, 2), m))
    return oil(img, 3 if w > 400 else 1)


def buildings(w, h, base, lo, hi, step, seed, lit=.2, tone=.05, warm=(1., .78, .42)):
    """Returns the block mask and its lit windows."""
    r = np.random.default_rng(seed)
    mask, win = np.zeros((h, w), np.float32), np.zeros((h, w, 3), np.float32)
    x = -step
    while x < w:
        bw, bh = int(step * r.uniform(.6, 1.7)), int(h * r.uniform(lo, hi))
        top = int(base * h) - bh
        x0, x1 = max(0, int(x)), min(w, int(x) + bw)
        if x1 > x0:
            mask[max(0, top):int(base * h), x0:x1] = 1
            ww, wh = max(2, step // 14), max(3, step // 9)
            for wy in range(top + wh * 2, int(base * h) - wh * 2, wh * 2 + 1):
                stair = r.random() < .08
                for wx in range(int(x) + ww * 2, int(x) + bw - ww * 2, ww * 3):
                    if r.random() < (lit * 2.4 if stair else lit) and 0 <= wx < w - ww and wy >= 0:
                        c = np.array(warm if r.random() < .82 else (.62, .78, .95)) * r.uniform(.35, 1.)
                        win[wy:wy + wh, wx:wx + ww] = c
            if r.random() < .5:
                ax = int(x + bw * r.uniform(.3, .7))
                if 0 <= ax < w - 2:
                    mask[max(0, top - int(h * .03)):max(0, top), ax:ax + max(1, step // 40)] = 1
        x += bw + r.uniform(-.1, .35) * step * .5
    return mask, win * mask[..., None]


def palace(c, x, base, s):
    """Stepped tower with a spire, the landmark of Warsaw."""
    c.save(); c.translate(x, base); c.scale(s, s)
    for w, y0, y1 in ((.74, 0, .13), (.60, .13, .19), (.225, .19, .60), (.175, .60, .665), (.125, .665, .71), (.075, .71, .75)):
        c.rectangle(-w / 2, -y1, w, y1 - y0); c.fill()
    for sx in (-1, 1):
        for px, pw, ph in ((.335, .055, .20), (.205, .05, .27), (.098, .022, .635), (.074, .018, .70)):
            c.rectangle(sx * px - pw / 2, -ph, pw, ph); c.fill()
    c.move_to(-.026, -.75); c.line_to(0, -1.03); c.line_to(.026, -.75); c.fill()
    c.restore()


def night(w=2048, h=1024, moon=(.60, .235), dim=1., eye=None, lights=1., size=1.):
    x, y = grid(w, h)
    img = ramp(y, [(0, (.018, .026, .050)), (.42, (.042, .056, .092)), (.64, (.120, .100, .105)), (.74, (.215, .145, .100)), (1, (.03, .03, .04))]).astype(np.float32)
    cl = cv2.resize(noise(1024, 1024, 2, 70, 1.3, 1, 2.8, 201), (w, h))
    mx, my = moon
    d = np.hypot((x - mx) * w / h, y - my)
    glow = np.exp(-(d / .23) ** 1.15)
    img += (np.clip(cl, -1, 2.4) * (.014 + .125 * glow) * smooth(.75, .3, y))[..., None] * np.array([.80, .88, 1.], np.float32)
    img += glow[..., None] * np.array([.17, .205, .25], np.float32)
    disc = smooth(.0405 * size, .0385 * size, d)
    mare = cv2.resize(noise(512, 512, 10, 60, .9, seed=203), (w, h))
    img = over(img, (0, 0, 0), disc) + (disc * np.clip(.80 + .10 * mare, .50, .97))[..., None] * np.array([1., .965, .87], np.float32)
    if eye:
        # (opening, gaze x, gaze y): the moon looks back.
        gap, gx, gy = eye
        dx, dy = (x - mx) * w / h / (.039 * size), (y - my) / (.039 * size)
        lid = np.sqrt(np.clip(1 - dx * dx, 0, 1)) * max(.02, gap)
        white = disc * smooth(.10, -.02, np.abs(dy) - lid)
        ir = smooth(.60, .52, np.hypot(dx - gx, dy - gy)); pu = smooth(.29, .22, np.hypot((dx - gx) * 1.9, dy - gy))
        ball = np.ones((h, w, 3), np.float32) * np.array([.90, .86, .74], np.float32) * (1 - .30 * np.clip(dx * dx + dy * dy, 0, 1))[..., None]
        ball = over(ball, (.42, .13, .07), ir); ball = over(ball, (.62, .30, .10), ir * smooth(.36, .50, np.hypot(dx - gx, dy - gy)) * .6); ball = over(ball, (.01, .01, .01), pu)
        img = over(img, (.055, .05, .06), disc * .96)
        img = img * (1 - white[..., None]) + ball * white[..., None]
    veil = smooth(.4, 1.7, cl) * smooth(.12, .0, np.abs(y - my - .022)) * .5
    img = over(img, (.24, .27, .32), veil * disc)
    img = np.clip(img, 0, 1)
    for base, lo, hi, step, seed, lit, tone in ((.80, .05, .135, 58, 211, .26, .080), (.875, .08, .215, 108, 212, .20, .050)):
        m, win = buildings(w, h, base, lo, hi, step, seed, lit)
        tint = np.array([1.18, 1.0, .98], np.float32) * tone
        img = img * (1 - m[..., None]) + tint * m[..., None]
        img += win * (.66 if step < 80 else .92) * lights
        if step < 80:
            a = alpha(w, h, lambda c: palace(c, .295 * w, .85 * h, .60 * h), 2)
            face = np.array([.150, .132, .122], np.float32) * (1.25 - .75 * smooth(.25, .85, y))[..., None]
            img = img * (1 - a[..., None]) + face * a[..., None]
            r = np.random.default_rng(215)
            for _ in range(230):
                px, py = int((.295 + r.uniform(-.021, .021)) * w), int(r.uniform(.50, .74) * h)
                if a[py, px] > .9:
                    img[py:py + 3, px:px + 2] = np.array([.95, .74, .42]) * r.uniform(.4, 1) * lights + .05
            for py in (.245, .345):
                img += (np.exp(-(np.hypot((x - .295) * w, (y - py) * h) / 3.4) ** 2))[..., None] * np.array([1., .16, .10], np.float32)
    # Near roofs with wet tiles and chimneys.
    def roofs(c):
        r = np.random.default_rng(217)
        px = -.05
        while px < 1.05:
            rw, rh = r.uniform(.12, .22), r.uniform(.07, .12)
            c.move_to(px * w, h); c.line_to(px * w, (.985 - rh * .4) * h); c.line_to((px + rw * .5) * w, (.985 - rh) * h); c.line_to((px + rw) * w, (.985 - rh * .4) * h); c.line_to((px + rw) * w, h); c.fill()
            c.rectangle((px + rw * r.uniform(.2, .7)) * w, (.96 - rh) * h, .012 * w, .06 * h); c.fill()
            px += rw * r.uniform(.8, .98)
    a = alpha(w, h, roofs)
    edge = np.clip(cv2.GaussianBlur(a, (0, 0), 2) - np.roll(cv2.GaussianBlur(a, (0, 0), 2), 5, 0), 0, 1)
    img = over(img, (.022, .024, .031), a) + (edge * 1.4)[..., None] * np.array([.10, .125, .16], np.float32)
    street = np.exp(-((y - .885) / .018) ** 2) * np.clip(cv2.resize(noise(1024, 64, 4, 90, .2, seed=219), (w, h)) - .7, 0, 2)
    img += (street * .42 * lights)[..., None] * np.array([1., .60, .24], np.float32)
    return np.clip(img + .5 * cv2.GaussianBlur(np.clip(img - .45, 0, 1), (0, 0), 7), 0, 1) * dim


def miasto():
    save("Miasto", night(), 94)


def photo(img, seed, contrast=1.15):
    """Silver print: warm black, grain and a slightly uneven edge."""
    g = np.clip(img @ np.array([.30, .56, .14], np.float32), 0, 1) ** .74
    g = np.clip((g - .5) * contrast + .5, 0, 1)
    h, w = g.shape
    g = g + .035 * cv2.resize(noise(512, 512, 90, 256, 0, seed=seed), (w, h))
    x, y = grid(w, h)
    g *= 1.03 - .5 * np.hypot((x - .5), (y - .5)) ** 2
    return ramp(np.clip(g, 0, 1), [(0, (.055, .050, .045)), (.5, (.44, .415, .37)), (1, (.90, .865, .78))]).astype(np.float32)


def tram(w=448, h=336, ghost=None, lamps=1.):
    x, y = grid(w, h)
    img = np.array([.58, .60, .62], np.float32) * (1 - .55 * y)[..., None] + .02 * cv2.resize(noise(512, 512, 2, 50, 1, seed=301), (w, h))[..., None]
    for side in (-1, 1):
        for i in range(5):
            z0, z1 = 1 + i * .8, 1 + (i + .82) * .8
            def block(c):
                xs = [.5 + side * .55 / z for z in (z0, z1)]
                t = .95 if i % 2 else 1.2
                c.move_to(xs[0] * w, (.50 + .22 / z0) * h); c.line_to(xs[0] * w, (.5 - t * .5 / z0) * h); c.line_to(xs[1] * w, (.5 - t * .5 / z1) * h); c.line_to(xs[1] * w, (.5 + .22 / z1) * h); c.fill()
            img = over(img, np.array([.20, .20, .21]) + .05 * i, alpha(w, h, block))
    def road(c):
        c.move_to(.5 * w, .52 * h); c.line_to(-.3 * w, h); c.line_to(1.3 * w, h); c.fill()
    img = over(img, (.33, .33, .34), alpha(w, h, road))
    def rails(c):
        c.set_line_width(w * .004)
        for o in (-.20, -.10, .08, .20):
            c.move_to(.5 * w, .52 * h); c.line_to((.5 + o * 2.3) * w, h); c.stroke()
    img = over(img, (.75, .76, .78), alpha(w, h, rails) * .8)
    def car(c):
        c.rectangle(.405 * w, .36 * h, .20 * w, .315 * h); c.fill()
    img = over(img, (.24, .23, .23), alpha(w, h, car))
    def glass(c):
        for i in range(3):
            c.rectangle((.418 + .0615 * i) * w, .395 * h, .052 * w, .095 * h); c.fill()
        c.rectangle(.47 * w, .367 * h, .07 * w, .021 * h); c.fill()
        for sx in (.432, .572):
            c.arc(sx * w, .60 * h, .0105 * w, 0, 7); c.fill()
    img = over(img, (.93 * lamps, .92 * lamps, .88 * lamps), alpha(w, h, glass))
    if ghost: img = ghost(img)
    def wires(c):
        c.set_line_width(w * .0022)
        for o in (-.6, -.12, .16, .7):
            c.move_to(.5 * w, .47 * h); c.line_to((.5 + o) * w, 0); c.stroke()
        c.move_to(.46 * w, .36 * h); c.line_to(.505 * w, .30 * h); c.line_to(.55 * w, .36 * h); c.stroke()
    return over(img, (.10, .10, .11), alpha(w, h, wires) * .8)


def facade(w=336, h=448, windows=None, sign=1.):
    x, y = grid(w, h)
    img = np.array([.10, .11, .14], np.float32) * (1.3 - .5 * y)[..., None]
    def house(c):
        c.rectangle(.10 * w, .14 * h, .80 * w, .80 * h); c.fill()
        c.rectangle(.07 * w, .125 * h, .86 * w, .022 * h); c.fill()
    img = over(img, (.30, .285, .27), alpha(w, h, house))
    r = np.random.default_rng(320)
    for i in range(7):
        for k in range(5):
            lit = (i, k) in ((1, 3), (4, 1), (5, 3), (0, 2)) or r.random() < .12
            who = 0.
            if windows: lit, who = windows(i, k, lit)
            def window(c):
                c.rectangle((.155 + .148 * k) * w, (.18 + .094 * i) * h, .088 * w, .062 * h); c.fill()
            pane = alpha(w, h, window)
            img = over(img, (.96, .84, .55) if lit else (.075, .08, .095), pane)
            if who:
                # Somebody stands close to the glass.
                def person(c):
                    cx, y0 = (.199 + .148 * k) * w, (.18 + .094 * i) * h
                    c.arc(cx, y0 + .024 * h, .0105 * w * (1 + .3 * who), 0, 7); c.fill()
                    c.move_to(cx - .026 * w * who, y0 + .064 * h); c.curve_to(cx - .024 * w * who, y0 + .036 * h, cx + .024 * w * who, y0 + .036 * h, cx + .026 * w * who, y0 + .064 * h); c.fill()
                img = over(img, (.02, .015, .015), np.minimum(alpha(w, h, person, 2), pane))
            def bars(c):
                c.rectangle((.197 + .148 * k) * w, (.18 + .094 * i) * h, .005 * w, .062 * h); c.fill()
            img = over(img, (.20, .19, .18), alpha(w, h, bars))
    def door(c):
        c.rectangle(.40 * w, .855 * h, .20 * w, .085 * h); c.fill()
    img = over(img, (.95, .85, .60), alpha(w, h, door))
    u = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)); dr = ImageDraw.Draw(u)
    dr.text((w * .5, h * .098), "HOTEL POLONEZ", font=ImageFont.truetype(SANS, int(w * .078)), fill=tuple(int(v * sign + 40 * (1 - sign)) for v in (250, 238, 210)), anchor="mm")
    img = np.asarray(u, np.float32) / 255
    glow = np.exp(-((x - .5) / .3) ** 2 - ((y - .92) / .06) ** 2) * .28
    return img + glow[..., None]


def bridge(w=448, h=336):
    x, y = grid(w, h)
    img = ramp(y, [(0, (.52, .55, .58)), (.52, (.86, .86, .84)), (.56, (.62, .64, .66)), (1, (.22, .24, .27))]).astype(np.float32)
    img = over(img, (.50, .51, .52), ridge(w, h, .52, .02, 331))
    def span(c):
        c.set_line_width(h * .012)
        c.move_to(-.05 * w, .455 * h); c.line_to(1.05 * w, .43 * h); c.stroke()
        c.set_line_width(h * .008)
        for i in range(4):
            x0, x1 = (-.05 + .28 * i) * w, (.23 + .28 * i) * w
            c.move_to(x0, .455 * h); c.curve_to(x0 + .07 * w, .24 * h, x1 - .07 * w, .24 * h, x1, .447 * h); c.stroke()
            for j in range(1, 8):
                t = j / 8; px = x0 + (x1 - x0) * t; py = .45 - .16 * 4 * t * (1 - t) * .98
                c.set_line_width(h * .004); c.move_to(px, py * h); c.line_to(px, .45 * h); c.stroke(); c.set_line_width(h * .008)
            c.rectangle(x1 - .012 * w, .45 * h, .024 * w, .16 * h); c.fill()
    a = alpha(w, h, span)
    img = over(img, (.13, .135, .145), a)
    img = over(img, (.24, .25, .27), .6 * np.roll(np.flipud(a), int(.10 * h), 0) * smooth(.56, .60, y))
    return img + (.03 * cv2.resize(noise(512, 512, 8, 120, .7, 1, .15, 333), (w, h)) * smooth(.56, .64, y))[..., None]


def obrazy():
    """Atlas 2048 x 1024. Rectangles in pixels are listed in PICTURES in budowa.py."""
    img = np.full((1024, 2048, 3), .05, np.float32)
    def put(p, x, y, w, h):
        img[y:y + h, x:x + w] = cv2.resize(p.astype(np.float32), (w, h), interpolation=cv2.INTER_AREA)
    put(lake(), 0, 0, 640, 480)
    put(stag(), 640, 0, 640, 480)
    put(sea(), 0, 480, 640, 480)
    put(birches(), 1280, 0, 360, 480)
    put(bouquet(), 1640, 0, 360, 480)
    n = night(1024, 512)
    put(photo(np.clip(n[:, 60:716] * 1.9, 0, 1), 311), 640, 480, 448, 336)
    put(photo(tram(), 312), 1088, 480, 448, 336)
    put(photo(bridge(), 313, 1.05), 1536, 480, 448, 336)
    put(photo(facade(), 314), 640, 816, 156, 208)
    moon = n[40:240, 470:770]
    put(photo(np.clip(moon * 1.75, 0, 1), 315, 1.3), 800, 816, 312, 208)
    put(photo(np.clip(night(1024, 512, (.2, .3))[190:470, 150:500] * 2.2, 0, 1), 316), 1116, 816, 260, 208)
    save("Obrazy", img, 94)


def plate(d, box, text, size, fill, font=SANS, spacing=0.):
    f = ImageFont.truetype(font, size)
    x0, y0, x1, y1 = box
    if spacing:
        widths = [f.getlength(ch) for ch in text]
        total = sum(widths) + spacing * (len(text) - 1)
        x = (x0 + x1 - total) / 2
        for ch, w in zip(text, widths):
            d.text((x, (y0 + y1) / 2), ch, font=f, fill=fill, anchor="lm", stroke_width=max(1, size // 28), stroke_fill=fill)
            x += w + spacing
    else:
        d.text(((x0 + x1) / 2, (y0 + y1) / 2), text, font=f, fill=fill, anchor="mm", stroke_width=max(1, size // 30), stroke_fill=fill)


ROOMS = {n: [f"{n}{i:02d}" for i in range(1, 13)] for n in range(1, 8)}


def tablice():
    """Enamel plates. 2048 x 1024: landing signs on the left, rooms on the right."""
    S = 2
    im = Image.new("RGB", (2048 * S, 1024 * S), (24, 24, 24)); d = ImageDraw.Draw(im)
    cream, gold, green, red = (226, 212, 176), (190, 146, 78), (19, 34, 30), (104, 22, 24)
    def frame(x, y, w, h, bg, line):
        d.rectangle([x * S, y * S, (x + w) * S - 1, (y + h) * S - 1], fill=bg)
        d.rounded_rectangle([(x + 6) * S, (y + 6) * S, (x + w - 6) * S, (y + h - 6) * S], 9 * S, outline=line, width=2 * S)
    for n in range(8):
        y = n * 128
        frame(0, y, 1024, 128, green, gold)
        if n == 0:
            plate(d, (0, y * S, 1024 * S, (y + 126) * S), "PARTER", 76 * S, cream, SANS, 20 * S)
            continue
        d.rounded_rectangle([18 * S, (y + 14) * S, 156 * S, (y + 114) * S], 8 * S, fill=gold)
        plate(d, (18 * S, (y + 12) * S, 156 * S, (y + 110) * S), str(n), 100 * S, green)
        plate(d, (176 * S, y * S, 610 * S, (y + 124) * S), "PIĘTRO", 70 * S, cream, SANS, 12 * S)
        d.line([628 * S, (y + 28) * S, 628 * S, (y + 100) * S], fill=gold, width=2 * S)
        plate(d, (640 * S, y * S, 1010 * S, (y + 124) * S), "SALE 601–604" if n == 6 else f"{n}01 – {n}{12 if n < 7 else '06'}", (44 if n == 6 else 54) * S, cream)
    for n, rooms in ROOMS.items():
        for i, text in enumerate(rooms):
            x, y = 1024 + (i % 6) * 160, (n - 1) * 128 + (i // 6) * 64
            d.rectangle([x * S, y * S, (x + 160) * S - 1, (y + 64) * S - 1], fill=(176, 132, 66))
            d.rounded_rectangle([(x + 5) * S, (y + 5) * S, (x + 155) * S, (y + 59) * S], 8 * S, fill=(30, 26, 23), outline=(118, 84, 40), width=1 * S)
            plate(d, (x * S, y * S, (x + 160) * S, (y + 61) * S), text, 46 * S, cream, SANS, 5 * S)
    y = 896
    for i, (t, bg, ink, size) in enumerate((("RECEPCJA", green, cream, 36), ("SALA KONFERENCYJNA", green, cream, 19), ("HYDRANT", red, (240, 232, 214), 38), ("WYJŚCIE", (14, 70, 44), (214, 240, 220), 40))):
        x = 1024 + i * 256
        frame(x, y, 256, 64, bg, gold if i < 2 else ink)
        plate(d, (x * S, y * S, (x + 256) * S, (y + 61) * S), t, size * S, ink, SANS, 2 * S)
    for i, t in enumerate(("CISZA NOCNA  22 – 6", "NIE PALIĆ")):
        x = 1024 + i * 384
        frame(x, 960, 384, 64, (222, 210, 180), (90, 66, 40))
        plate(d, (x * S, 960 * S, (x + 384) * S, 1021 * S), t, 32 * S, (52, 38, 28), SANS, 1 * S)
    d.rectangle([1792 * S, 960 * S, 1920 * S, 1024 * S], fill=(212, 208, 196))
    im = im.resize((2048, 1024), Image.LANCZOS)
    a = np.asarray(im, np.float32) / 255
    wear = cv2.resize(noise(1024, 1024, 3, 200, .6, seed=401), (2048, 1024))
    save("Tablice", a * (1 + .045 * wear)[..., None], 95)


def dywan():
    """Persian style rug for the lobby, 1.9 x 2.7 m."""
    w, h = 1024, 1456
    px = w / 1.9
    x, y = np.meshgrid((np.arange(w) + .5) / px, (np.arange(h) + .5) / px)
    W, H = 1.9, h / px
    edge = np.minimum(np.minimum(x, W - x), np.minimum(y, H - y))
    burg, navy, ivory, gold, rust, green = [np.array(c, np.float32) for c in ((.36, .085, .085), (.095, .105, .170), (.70, .60, .43), (.60, .42, .20), (.52, .21, .12), (.20, .24, .17))]
    img = np.broadcast_to(burg, (h, w, 3)).astype(np.float32).copy()
    def draw(color, fn, a=1.):
        nonlocal img
        def go(c):
            c.scale(px, px); fn(c)
        img = over(img, color, alpha(w, h, go) * a)
    def ring(a, b):
        return smooth(-.0012, .0012, np.minimum(edge - a, b - edge))
    # Field: a trellis of small guls around one stepped medallion.
    def field(c, inner):
        for k in range(-9, 10):
            for i in range(-5, 6):
                cx, cy = W / 2 + (i + (.5 if k % 2 else 0)) * .205, H / 2 + k * .128
                if min(cx, W - cx, cy, H - cy) < .33: continue
                if (abs(cx - W / 2) / .46 + abs(cy - H / 2) / .70) < 1.: continue
                s = .034 * (1 - .45 * inner)
                c.move_to(cx - s * 1.25, cy); c.line_to(cx, cy - s); c.line_to(cx + s * 1.25, cy); c.line_to(cx, cy + s); c.close_path(); c.fill()
                if not inner:
                    for q in range(4):
                        leaf(c, cx, cy, math.radians(45 + 90 * q), .058, .0095)
    draw(gold, lambda c: field(c, 0), .85); draw(navy, lambda c: field(c, 1))
    def medal(s):
        def go(c):
            pts = []
            for t in range(0, 361, 5):
                a = math.radians(t); r = 1 + .07 * math.cos(8 * a)
                pts.append((W / 2 + s * .42 * r * math.copysign(abs(math.cos(a)) ** 1.25, math.cos(a)), H / 2 + s * .62 * r * math.copysign(abs(math.sin(a)) ** 1.25, math.sin(a))))
            for p in pts: c.line_to(*p)
            c.fill()
        return go
    for s, col in ((1.07, gold), (1.03, navy), (.80, ivory), (.77, rust), (.50, gold), (.47, burg), (.20, ivory), (.16, navy)):
        draw(col, medal(s))
    def rays(c, r0, r1, n, wd):
        for i in range(n):
            a = 2 * math.pi * i / n
            leaf(c, W / 2 + r0 * .42 * math.cos(a), H / 2 + r0 * .62 * math.sin(a), math.atan2(.62 * math.sin(a), .42 * math.cos(a)), (r1 - r0) * .5, wd)
    draw(ivory, lambda c: rays(c, .85, 1.0, 28, .0085)); draw(gold, lambda c: rays(c, .52, .74, 18, .013)); draw(ivory, lambda c: rays(c, .22, .45, 12, .013))
    # Borders, outside in.
    for a, b, col in ((0, .30, navy), (0, .016, burg), (.016, .052, ivory), (.056, .062, gold), (.234, .240, gold), (.244, .280, ivory), (.284, .300, burg)):
        img = over(img, col, ring(a, b))
    def border(c, d, gap, fn):
        for horizontal in (1, 0):
            L = (W if horizontal else H) - 2 * d
            n = round(L / gap)
            for i in range(n + (1 if horizontal else 0)):
                t = d + (L * i / n if horizontal else L * (i + .5) / n)
                for side in (0, 1):
                    p = (t, d if not side else H - d) if horizontal else (d if not side else W - d, t)
                    c.save(); c.translate(*p); c.rotate(0 if horizontal else math.pi / 2); fn(c, i, side); c.restore()
    def rosette(c, i, s):
        for q in range(8): leaf(c, 0, 0, q * math.pi / 4, .040 if i % 2 else .047, .0115)
    def heart(c, i, s): c.arc(0, 0, .0125, 0, 7); c.fill()
    def vine(c, i, s):
        for u in (-1, 1):
            leaf(c, .052 * u, .004, math.radians(-28 if u > 0 else 208), .040, .0085, .004); leaf(c, .050 * u, .0, math.radians(38 if u > 0 else 142), .034, .0075, -.004)
    draw(rust, lambda c: border(c, .148, .148, rosette)); draw(gold, lambda c: border(c, .148, .148, vine)); draw(ivory, lambda c: border(c, .148, .148, heart))
    def tooth(c, i, s): c.move_to(-.012, .009); c.line_to(0, -.010); c.line_to(.012, .009); c.fill()
    draw(burg, lambda c: border(c, .034, .034, tooth)); draw(navy, lambda c: border(c, .262, .034, tooth))
    knots = noise(1024, 1456, 160, 500, 0, seed=501)
    abrash = noise(1024, 1456, 1, 9, 1, .25, 1.6, 502)
    img *= (1 + .10 * knots + .055 * abrash)[..., None]
    img = cv2.GaussianBlur(img, (0, 0), .55)
    save("Dywan", img, 93)


def firanka():
    """Lobby window at night behind a lace curtain. The view is part of the picture."""
    w, h = 1024, 1024
    x, y = grid(w, h)
    img = np.array([.030, .042, .070], np.float32) * (1.4 - .7 * y)[..., None]
    for px, py, r, c in ((.30, .47, .030, (1., .72, .36)), (.71, .50, .022, (1., .74, .40)), (.56, .44, .011, (.9, .8, .6)), (.12, .53, .012, (1., .45, .25)), (.88, .56, .013, (1., .5, .3))):
        d = np.hypot(x - px, y - py)
        img += (np.exp(-(d / r) ** 2) * .9 + np.exp(-(d / (r * 5)) ** 1.3) * .16)[..., None] * np.array(c, np.float32)
    phase = x * 2 * np.pi * 11 + 1.1 * np.sin(x * 9.7) + .6 * np.sin(y * 4 + x * 20)
    fold = .5 + .5 * np.sin(phase)
    net = np.maximum(smooth(.70, 1., np.abs(np.sin(x * np.pi * 150 + .4 * np.sin(phase)))), smooth(.70, 1., np.abs(np.sin(y * np.pi * 150))))
    cv = Canvas(w, h, w)
    r = np.random.default_rng(12)
    for k in range(9):
        for i in range(8):
            cv.stamp(lambda c: [leaf(c, 0, 0, a * math.pi / 3 + k, .032, .0085) for a in range(6)], (i + (.5 if k % 2 else 0)) / 8, .10 + k * .105, r.uniform(.85, 1.15), 0, False, False)
    for i in range(22):
        cv.stamp(lambda c: (c.arc(0, 0, .021, 0, 7), c.fill()), (i + .5) / 22, .985, 1, 0, False, False)
    lace = np.clip(.16 + .20 * net + .60 * cv.array() + .5 * smooth(.955, .965, y) + .45 * smooth(.045, .03, y), 0, 1) * (.50 + .50 * fold)
    img = img * (1 - .72 * lace)[..., None] + (lace * (.30 + .42 * fold))[..., None] * np.array([.60, .60, .58], np.float32)
    save("Firanka", img, 92)


# Flat colours for small props. Index = row * 8 + column. See SWATCH in budowa.py.
SWATCHES = [
    (.030, .030, .032), (.10, .095, .09), (.30, .29, .27), (.62, .60, .55), (.86, .83, .75), (.93, .91, .86), (.20, .075, .045), (.33, .15, .08),
    (.12, .165, .055), (.20, .27, .085), (.29, .36, .13), (.43, .055, .050), (.44, .066, .052), (.10, .14, .20), (.17, .25, .33), (.40, .47, .50),
    (.20, .115, .062), (.115, .062, .034), (.46, .30, .16), (.60, .45, .27), (.74, .62, .42), (.80, .72, .56), (.40, .33, .22), (.24, .20, .145),
    (.36, .31, .14), (.50, .41, .17), (.35, .20, .30), (.55, .32, .36), (.70, .52, .44), (.47, .23, .11), (.66, .34, .13), (.28, .17, .07),
    (.055, .060, .068), (.16, .17, .18), (.24, .25, .26), (.46, .47, .48), (.30, .10, .08), (.14, .20, .15), (.22, .30, .25), (.52, .56, .50),
]


def drobiazgi():
    img = np.full((256, 256, 3), .5, np.float32)
    for i, c in enumerate(SWATCHES):
        y, x = i // 8 * 32, i % 8 * 32
        img[y:y + 32, x:x + 32] = c
    save("Drobiazgi", img * (1 + .04 * noise(256, 256, 20, 120, .2, seed=601))[..., None], 97)


LABELS = {7: "TARAS", 6: "SALE", 5: "501 – 512", 4: "401 – 412", 3: "301 – 312", 2: "201 – 212", 1: "101 – 112", 0: "RECEPCJA"}


def panel_windy():
    """Engraved brass plate of the lift, 0.36 x 1.25 m. Rows match ROWS in kabina.py."""
    from kabina import PLATE, ROWS
    S = 2
    pw, ph = PLATE
    k = 1400
    w, h = int(pw * k), int(ph * k)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    brush = cv2.resize(noise(1024, 1024, 20, 500, .3, 26, 1, 801), (w, h))
    base = ramp(np.clip(.60 + .055 * brush + .05 * cv2.resize(noise(256, 256, 1, 8, 1, seed=802), (w, h)), 0, 1), [(0, (.30, .19, .08)), (.45, (.60, .42, .19)), (.75, (.76, .56, .28)), (1, (.88, .69, .40))])
    im = Image.fromarray((np.clip(base, 0, 1) * 255).astype(np.uint8)).resize((w * S, h * S), Image.BICUBIC)
    d = ImageDraw.Draw(im)
    ink, soft = (22, 13, 7), (80, 50, 20)
    def text(cx, cy, t, mm, spacing=0., font=SANS, fill=ink, anchor="m"):
        size = int(mm / 1000 * k * S * 1.38)
        f = ImageFont.truetype(font, size)
        widths = [f.getlength(c) for c in t]; gap = spacing * size
        total = sum(widths) + gap * (len(t) - 1)
        X = cx * k * S - (total / 2 if anchor == "m" else 0); Y = cy * k * S
        for c, cwid in zip(t, widths):
            d.text((X + 1.5, Y + 1.5), c, font=f, fill=(230, 190, 120), anchor="lm", stroke_width=max(1, size // 26), stroke_fill=(236, 200, 132))
            d.text((X, Y), c, font=f, fill=fill, anchor="lm", stroke_width=max(1, size // 26), stroke_fill=fill)
            X += cwid + gap
    m = .012 * k * S
    d.rounded_rectangle([m, m, w * S - m, h * S - m], .010 * k * S, outline=soft, width=int(.0016 * k * S))
    text(pw / 2, .046, "HOTEL", 11, .55); text(pw / 2, .077, "POLONEZ", 21, .22)
    d.line([.10 * k * S, .105 * k * S, (pw - .10) * k * S, .105 * k * S], fill=soft, width=int(.0012 * k * S))
    for n, row in ROWS.items():
        cy = ph / 2 - row
        strong = n in (0, 6, 7)
        text(.172, cy, LABELS[n], 20 if strong else 19, .02 if strong else 0., SANS, ink, "l")
        if n:
            d.line([.178 * k * S, (cy + .066) * k * S, (pw - .030) * k * S, (cy + .066) * k * S], fill=(150, 106, 50), width=int(.0008 * k * S))
    text(pw / 2, ph - .046, "DŹWIG OSOBOWY   ·   450 kg   ·   6 OSÓB", 7.2, .02); text(pw / 2, ph - .030, "ZREMB  WARSZAWA  1974", 5.4, .10, fill=soft)
    save("PanelWindy", np.asarray(im.resize((w, (h + 3) // 4 * 4), Image.LANCZOS), np.float32) / 255, 94)     # blocks of four for compression


def cyfry():
    """Numerals for the round buttons and the indicator: four columns, two rows."""
    S, c = 2, 256
    im = Image.new("L", (c * 4 * S, c * 2 * S), 0); d = ImageDraw.Draw(im)
    f = ImageFont.truetype(SANS, int(c * S * .74))
    for n in range(8):
        cx, cy = (n % 4 + .5) * c * S, (n // 4 + .5) * c * S
        l, t, r_, b = d.textbbox((0, 0), str(n), font=f, stroke_width=int(c * S * .012))
        d.text((cx - (l + r_) / 2, cy - (t + b) / 2), str(n), font=f, fill=255, stroke_width=int(c * S * .012), stroke_fill=255)
    a = np.asarray(im.resize((c * 4, c * 2), Image.LANCZOS), np.float32) / 255
    # R: the numeral, G: its glow through the bakelite.
    save("Cyfry", np.stack([a, np.clip(cv2.GaussianBlur(a, (0, 0), 9) * 1.5, 0, 1), np.clip(cv2.GaussianBlur(a, (0, 0), 30) * 1.7, 0, 1)], -1), 95)


ALL = [panel_windy, cyfry, miasto, obrazy, tablice, dywan, firanka, drobiazgi]
if __name__ == "__main__":
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]:
            f()
