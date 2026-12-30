"""Skin texture of the head."""

from uklad import *

SRC = str(SOURCE / "Portret.png")
g = lambda im, s: cv2.GaussianBlur(im, (0, 0), s)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def pushpull(c, w):
    """Fill unknown areas from known ones, coarse to fine."""
    if min(c.shape[:2]) <= 2:
        return c / np.maximum(w, 1e-6)[..., None]
    W = g(w, 1.0)[::2, ::2]
    C_ = g(c, 1.0)[::2, ::2]
    k = np.minimum(1, 1 / np.maximum(W, 1e-6)) * np.minimum(W * 4, 1)
    s = np.where(W > 1e-6, np.minimum(W * 4, 1) / np.maximum(W, 1e-6), 0)
    lo = pushpull(C_ * s[..., None], np.minimum(W * 4, 1))
    up = cv2.resize(lo, (c.shape[1], c.shape[0]), interpolation=cv2.INTER_CUBIC)
    return c + (1 - np.clip(w, 0, 1))[..., None] * up


def quilt(src, size, b=88, o=26, seed=3, tries=40):
    rng = np.random.default_rng(seed)
    st = b - o
    n = size // st + 2
    out = np.zeros((n * st + o, n * st + o, 3), np.float32)
    H, W = src.shape[:2]

    def cut(e):
        c = e.copy()
        for i in range(1, len(c)):
            p = np.pad(c[i - 1], 1, constant_values=1e9)
            c[i] += np.minimum(np.minimum(p[:-2], p[1:-1]), p[2:])
        m = np.zeros_like(e)
        j = int(c[-1].argmin())
        for i in range(len(c) - 1, -1, -1):
            m[i, j:] = 1
            if i:
                lo = max(0, j - 1)
                j = lo + int(c[i - 1][lo : j + 2].argmin())
        return m

    for y in range(n):
        for x in range(n):
            Y, X_ = y * st, x * st
            best = None
            for _ in range(tries if x or y else 1):
                a, q = rng.integers(0, H - b), rng.integers(0, W - b)
                p = src[a : a + b, q : q + b]
                p = p[:, ::-1] if rng.random() < 0.5 else p
                d = 0
                if x:
                    d += ((out[Y : Y + b, X_ : X_ + o] - p[:, :o]) ** 2).sum()
                if y:
                    d += ((out[Y : Y + o, X_ : X_ + b] - p[:o]) ** 2).sum()
                if best is None or d < best[0]:
                    best = (d, p)
            p = best[1]
            m = np.ones((b, b), np.float32)
            if x:
                m[:, :o] *= cut(((out[Y : Y + b, X_ : X_ + o] - p[:, :o]) ** 2).sum(2))
            if y:
                m[:o] *= cut(((out[Y : Y + o, X_ : X_ + b] - p[:o]) ** 2).sum(2).T).T
            m = g(m, 1.2)[..., None] if (x or y) else m[..., None]
            out[Y : Y + b, X_ : X_ + b] = out[Y : Y + b, X_ : X_ + b] * (1 - m) + p * m
    return out[:size, :size]


def matte(im):
    """White hairs against pink skin."""
    b, gr, r = [im[..., k] for k in range(3)]
    lum = im @ np.array([0.11, 0.59, 0.30], np.float32)
    white = smooth(0.70, 0.84, b / np.maximum(r, 1)) * smooth(118, 160, lum)
    reg = np.zeros(im.shape[:2], np.float32)
    cv2.fillPoly(
        reg,
        [
            np.array(
                [
                    (368, 1000),
                    (372, 955),
                    (395, 905),
                    (430, 868),
                    (470, 842),
                    (505, 822),
                    (530, 822),
                    (560, 834),
                    (600, 846),
                    (620, 858),
                    (655, 862),
                    (690, 858),
                    (712, 846),
                    (745, 828),
                    (775, 816),
                    (815, 818),
                    (850, 845),
                    (890, 885),
                    (925, 925),
                    (950, 965),
                    (950, 1005),
                    (905, 1012),
                    (840, 1000),
                    (760, 985),
                    (660, 968),
                    (560, 985),
                    (500, 1012),
                    (420, 1020),
                ],
                np.int32,
            )
        ],
        1.0,
    )
    reg = g(reg, 2.5)
    hair = white * reg
    dens = g(hair, 7.0)
    core = smooth(0.17, 0.34, dens) * reg
    return hair, core, reg


def clean(im, quil):
    """The same portrait shaved: skin and an upper lip where the moustache was."""
    hair, core, reg = matte(im)
    mask = np.clip(g((np.maximum(core, hair) > 0.10).astype(np.float32), 2.2) * 3.0, 0, 1)
    mask = np.maximum(mask, smooth(0.35, 0.75, reg))
    mask = cv2.dilate(mask, np.ones((7, 7)))
    lowlip = np.zeros(im.shape[:2], np.float32)
    cv2.fillPoly(
        lowlip,
        [
            np.array(
                [
                    (535, 972),
                    (600, 962),
                    (660, 962),
                    (740, 964),
                    (815, 972),
                    (790, 992),
                    (700, 1012),
                    (620, 1010),
                    (560, 995),
                ],
                np.int32,
            )
        ],
        1.0,
    )
    lowlip = g(lowlip, 4.0)
    wisps = cv2.dilate((g(hair, 0.8) > 0.05).astype(np.float32), np.ones((5, 5)))
    mask = np.clip(g(mask, 2.0) * (1 - lowlip) + wisps * lowlip, 0, 1)
    lo = g(im, 9.0)
    w = (1 - np.clip(mask * 1.05, 0, 1)) ** 2
    num = g(im * w[..., None], 5.0) / np.maximum(g(w, 5.0), 1e-4)[..., None]
    fill = pushpull(num * np.minimum(w * 1.0, 1)[..., None], np.minimum(w, 1))
    fill = g(fill, 12)
    fill = fill * np.array([0.97, 0.99, 1.02], np.float32)
    H_, W_ = im.shape[:2]
    skin = fill + quil[300 : 300 + H_, 200 : 200 + W_] * 0.9
    out = im * (1 - mask[..., None]) + skin * mask[..., None]
    # red of the upper lip from the photo's lower lip
    up = [61, 185, 40, 39, 37, 0, 267, 269, 270, 409, 291]
    inn = [308, 415, 310, 311, 312, 13, 82, 81, 80, 191, 78]
    from scipy.interpolate import splprep, splev

    def cur(i):
        p = lm[i, :2]
        t, _ = splprep(p.T, s=0)
        return np.stack(splev(np.linspace(0, 1, 80), t), 1)

    poly = np.vstack([cur(up), cur(inn)])
    lip = np.zeros(im.shape[:2], np.float32)
    cv2.fillPoly(lip, [np.round(poly * 16).astype(np.int32)], 1.0, shift=4)
    lip = g(lip, 2.6)
    red = np.array([118, 124, 186], np.float32)
    tone = red * (0.80 + 0.12 * np.clip((np.arange(H_) - 940) / 40, 0, 1))[:, None, None]
    out = (
        out * (1 - 0.72 * lip[..., None])
        + (tone + quil[100 : 100 + H_, 500 : 500 + W_] * 0.8) * 0.72 * lip[..., None]
    )
    return out, hair, core, reg, mask


def lids_clear(im, quil):
    """The painted lashes would stretch into a dark band when the lids close. Skin of the lid takes their place."""
    out = im.copy()
    H_, W_ = im.shape[:2]
    for l in [l for l in loops_of(F) if len(l) == 64]:
        q = UV[np.array(l)]
        i, j = np.argmin(q[:, 0]), np.argmax(q[:, 0])
        a = np.roll(q, -i, 0)
        j = (j - i) % 64
        up, lo = a[: j + 1], np.vstack([a[j:], a[:1]])
        if up[:, 1].mean() > lo[:, 1].mean():
            up = lo[::-1]
        t = np.linspace(0, 1, len(up))
        h = 3 + 10.5 * np.sin(np.pi * np.clip(t, 0.0, 1)) ** 0.6
        strip = np.zeros((H_, W_), np.float32)
        cv2.fillPoly(
            strip,
            [np.round(np.vstack([up + [0, 2.5], (up - np.stack([0 * h, h], 1))[::-1]]) * 16).astype(np.int32)],
            1.0,
            shift=4,
        )
        hole = np.zeros((H_, W_), np.uint8)
        cv2.fillPoly(hole, [np.round(q * 16).astype(np.int32)], 255, shift=4)
        m = np.maximum(hole, (strip > 0.02).astype(np.uint8) * 255)
        m = cv2.dilate(m, np.ones((3, 3)))
        fill = cv2.inpaint(np.clip(im, 0, 255).astype(np.uint8), m, 9, cv2.INPAINT_TELEA).astype(np.float32)
        above = np.zeros((H_, W_), np.float32)
        cv2.fillPoly(
            above,
            [
                np.round(
                    np.vstack([up - np.stack([0 * h, h + 3], 1), (up - np.stack([0 * h, h * 1.5 + 6], 1))[::-1]])
                ).astype(np.int32)
            ],
            1.0,
        )
        tone = (im * above[..., None]).sum((0, 1)) / above.sum()
        tone = tone * min(1.0, 128 / (tone @ np.array([0.11, 0.59, 0.30])))
        fill = g(fill, 1.6)
        fill = (fill * 0.42 + tone * 0.58) * np.array([0.96, 0.96, 0.99], np.float32) + quil[
            300 : 300 + H_, 200 : 200 + W_
        ] * 0.6
        w = np.clip(g(strip, 1.8) * 1.15, 0, 1)[..., None]
        out = out * (1 - w) + fill * w
    return out


def hairmask(p):
    """Where the head is covered with hair, in millimetres on the skull. Soft edge."""
    x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
    rim = np.interp(x, [0, 20, 35, 48, 58, 66, 72, 80], [66, 54, 36, 22, 10, -3, -12, -15])
    rim = np.where(z < 1652, np.interp(z, [1600, 1612, 1630, 1652], [9, 1, -9, -13]), rim)
    front = smooth(-3.5, 5.0, y - rim)
    low = np.interp(y, [-20, 8, 16, 46, 60, 80, 130], [1611, 1609, 1634, 1640, 1588, 1556, 1548])
    return front * smooth(-3, 7, z - low)


def wrap(quil, P3, Nr):
    """The same skin detail laid on in millimetres from three sides, so it never stretches with the texture layout."""
    k = PX
    w = np.abs(Nr) ** 5
    w /= w.sum(2, keepdims=True) + 1e-9
    out = 0
    sz = quil.shape[0] - 4
    for ax, (a, b, o) in enumerate(((1, 2, (900, 1500)), (0, 2, (1040, 1300)), (0, 1, (700, 500)))):
        u, v = (P3[..., a] * k + o[0]) % sz, (-P3[..., b] * k + o[1]) % sz
        out = (
            out + cv2.remap(quil, u.astype(np.float32), v.astype(np.float32), cv2.INTER_LINEAR) * w[..., ax : ax + 1]
        )
    return np.nan_to_num(out / np.sqrt((w * w).sum(2, keepdims=True) + 1e-9))


def skin(photo, quil, r, h):
    """Head texture: the photo in front, the same skin carried on around the skull and down the neck."""
    P3, Nr, U = r[..., :3], r[..., 3:6], r[..., 6:8]
    Nr = Nr / (np.linalg.norm(Nr, axis=2, keepdims=True) + 1e-9)
    mx, my = (U[..., 0] - 0.5).astype(np.float32), (U[..., 1] - 0.5).astype(np.float32)
    ph = cv2.remap(photo, mx, my, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REFLECT)
    pol = np.zeros(photo.shape[:2], np.float32)
    cv2.fillPoly(pol, [SKINPOLY], 1.0)
    pol = cv2.erode(pol, np.ones((9, 9)))
    pol[-14:] = 0
    pol = g(pol, 5.0)
    pw_ = cv2.remap(pol, mx, my, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT)
    w = pw_ * smooth(0.20, 0.50, -Nr[..., 1]) * (h > 0)
    mid = smooth(60, 46, np.abs(P3[..., 0]))
    w = np.maximum(w, pw_ * mid * smooth(-0.2, 0.2, -Nr[..., 1]) * (P3[..., 2] > 1529) * (h > 0))
    # the photo was lit from the front: lift its darker sides before the lamp of the lift shades them again
    lp = pushpull(g(ph * (w > 0.6)[..., None].astype(np.float32), 24.0), g((w > 0.6).astype(np.float32), 24.0))
    lp = g(lp, 40.0)
    Lm = lp @ np.array([0.11, 0.59, 0.30], np.float32)
    gain = np.clip((158.0 / np.maximum(Lm, 40)) ** 0.62, 0.92, 1.45)
    ph = ph * gain[..., None]
    hole = h == 0
    k = (w > 0.93).astype(np.float32)
    base = pushpull(g(ph * k[..., None], 6.0), g(k, 6.0))
    base = g(base, 10.0)
    lum = base.mean(2, keepdims=True)
    target = np.array([118, 146, 198], np.float32)
    base = base * 0.62 + target * (0.70 + 0.30 * lum / 150.0) * 0.38  # a warmer, more even tone behind the ears
    q = wrap(quil, P3, Nr) * (h > 0)[..., None]
    rng = np.random.default_rng(2)
    mott = g(rng.normal(0, 1, (N // 8, N // 8)).astype(np.float32), 2.0)
    mott = cv2.resize(mott / mott.std(), (N, N), interpolation=cv2.INTER_CUBIC)
    syn = base * (1 + 0.022 * mott[..., None] * np.array([1.3, 1.15, 0.6])) + q
    neck = smooth(1545, 1500, P3[..., 2])
    syn = syn * (1 - 0.05 * neck[..., None] * np.array([1.2, 1.2, 0.6], np.float32))
    col = ph * w[..., None] + syn * (1 - w[..., None])
    hm = hairmask(P3) * (h > 0)
    # short grey hair on the scalp under the long locks
    nz = rng.normal(0, 1, (N, N)).astype(np.float32)
    st = g(nz, 1.1)
    st = st / st.std()
    streak = cv2.blur(nz, (3, 17))
    streak /= streak.std()
    scalp = np.array([134, 142, 152], np.float32) * (1 + 0.16 * streak[..., None] + 0.08 * st[..., None])
    edge = smooth(0.25, 0.95, hm + 0.16 * st * hm * (1 - hm) * 4)
    col = col * (1 - 0.82 * edge[..., None]) + scalp * 0.82 * edge[..., None]
    return np.clip(col, 0, 255), w, hm, hole


def build():
    """Colour of the skin: the shaved portrait in front, the same skin carried on around the head."""
    im = cv2.imread(SRC).astype(np.float32)
    hp = im - g(im, 13.0)
    Q = quilt(np.concatenate([hp[60:270, 430:860]], 1), 2100)
    np.save(WORK / "skora_wzor.npy", Q)
    out, hair, core, reg, mask = clean(im, Q)
    out = lids_clear(out, Q)
    z = np.load(WORK / "uklad.npz")
    col, w, hm, hole = skin(out, Q, z["r"], z["h"])
    np.savez(WORK / "skora.npz", col=col, w=w, hm=hm)
