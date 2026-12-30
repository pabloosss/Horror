"""One 2048 x 1024 sheet with real transparency: locks on the left, moustache, brows and lashes from the photo on the right."""

from skora import *


def strands(
    w, h, n, seed, clumps, spread, tone=(158, 240), dark=0.18, wave=5.0, thick=(0.85, 1.75), taper=0.75, edge=0.12
):
    """Locks drawn root to tip, twice as large and scaled down."""
    rng = np.random.default_rng(seed)
    W, H = w * 2, h * 2
    col = np.zeros((H, W, 3), np.float32)
    al = np.zeros((H, W), np.float32)
    cen = np.sort(rng.uniform(edge * W, (1 - edge) * W, clumps))
    t = np.linspace(0, 1, 26)
    o = rng.permutation(n)
    ph = rng.uniform(0, 6.28, (clumps, 3))
    am = rng.uniform(0.4, 1.0, (clumps, 3)) * wave * 2
    for i in range(n):
        c = rng.integers(0, clumps)
        r = cen[c] + rng.normal(0, spread * W * 0.62)
        tip = cen[c] + rng.normal(0, spread * W * 0.45) + am[c, 0] * 2.0
        L = rng.uniform(taper, 1.0) if rng.random() < 0.8 else rng.uniform(0.35, taper)
        x = (
            r
            + (tip - r) * t**1.2
            + am[c, 0] * np.sin(2.4 * t + ph[c, 0]) * t
            + am[c, 1] * np.sin(6.0 * t + ph[c, 1]) * t * 0.8
            + rng.normal(0, 1.0) * wave * 0.9 * np.sin(rng.uniform(4, 9) * t + rng.uniform(0, 6.3)) * t
        )
        y0 = rng.uniform(0, 0.075) ** 1.0
        y = (y0 + t * (L - y0)) * (H - 6) + 2
        x = np.clip(x, 3, W - 4)
        d = rng.random() < dark
        v = rng.uniform(86, 142) if d else rng.uniform(*tone)
        warm = rng.uniform(0.7, 1.5) * (1.5 if d else 1.0)
        c3 = v * np.array([1 - 0.105 * warm, 1 - 0.048 * warm, 1.0])
        k = rng.uniform(*thick) * 2
        p = np.stack([x, y], 1)
        m = np.zeros((H, W), np.uint8)
        for a in range(len(t) - 1):
            th = max(1, int(round(k * (1 - 0.62 * t[a] ** 2) * min(1.0, 0.45 + t[a] * 7))))
            cv2.line(
                m,
                tuple(np.round(p[a] * 8).astype(int)),
                tuple(np.round(p[a + 1] * 8).astype(int)),
                255,
                th,
                cv2.LINE_AA,
                shift=3,
            )
        q = m.astype(np.float32) / 255 * rng.uniform(0.82, 1.0)
        sh = 1 - 0.20 * np.linspace(1, 0, H)[:, None] ** 2
        col = col * (1 - q[..., None]) + c3 * sh[..., None] * q[..., None]
        al = al + (1 - al) * q
    col = cv2.resize(col, (w, h), interpolation=cv2.INTER_AREA)
    al = cv2.resize(al, (w, h), interpolation=cv2.INTER_AREA)
    return col / np.maximum(al, 1e-3)[..., None] * (al > 1e-3)[..., None], al


def bleed(col, al, mean):
    """Colour under the transparent pixels, so that smaller mips do not get dark rims."""
    f = pushpull(col * al[..., None], al)
    return np.where((al > 0.03)[..., None], col, f)


BOX = {
    "moustache": (1024, 0, 840, 330),
    "browR": (1024, 340, 460, 290),
    "browL": (1500, 340, 500, 290),
    "lash": (1024, 650, 512, 96),
}


def photo_box(im, mask, x0, y0, x1, y1, w, h):
    a = cv2.resize(im[y0:y1, x0:x1], (w, h), interpolation=cv2.INTER_CUBIC)
    b = cv2.resize(mask[y0:y1, x0:x1], (w, h), interpolation=cv2.INTER_CUBIC)
    return a, np.clip(b, 0, 1)


MB = (358, 806, 966, 1020)
RB = (246, 392, 566, 596)
LB = (684, 374, 1026, 576)


def sheet(im):
    W, H = 2048, 1024
    C_ = np.zeros((H, W, 3), np.float32)
    A_ = np.zeros((H, W), np.float32)
    kinds = [
        (210, 8, 0.10, 0.30, 8.0),
        (190, 7, 0.11, 0.30, 10.0),
        (170, 6, 0.11, 0.26, 12.0),
        (120, 6, 0.10, 0.26, 14.0),
        (104, 5, 0.11, 0.24, 16.0),
        (88, 5, 0.11, 0.22, 18.0),
        (42, 4, 0.11, 0.18, 22.0),
        (24, 4, 0.12, 0.20, 25.0),
    ]
    for i, (n, c, s, d, w) in enumerate(kinds):
        col, al = strands(128, 1024, n, 100 + i, c, s, dark=d, wave=w, taper=0.8 if i < 6 else 0.62)
        C_[:, i * 128 : (i + 1) * 128] = bleed(col, al, 170)
        A_[:, i * 128 : (i + 1) * 128] = al
    hair, core, reg = matte(im)
    core = core * smooth(0.26, 0.46, g(hair, 7.0))
    m = np.maximum(core * 0.97, np.clip(hair * 1.35, 0, 1))
    lum = (im @ np.array([0.11, 0.59, 0.30], np.float32))[..., None]
    beige = lum * np.array([0.80, 0.98, 1.12], np.float32)
    pinkish = (1 - np.clip(hair * 1.5, 0, 1))[..., None]
    rgb = im * (1 - 0.75 * pinkish) + beige * 0.75 * pinkish
    x, y, w, h = BOX["moustache"]
    a, b = photo_box(rgb, m, *MB, w, h)
    C_[y : y + h, x : x + w] = bleed(a, b, 190)
    A_[y : y + h, x : x + w] = b
    # brows: dark and light hairs against the local skin
    for name, bx in (("browR", RB), ("browL", LB)):
        x0, y0, x1, y1 = bx
        pad = 60
        reg_ = im[y0 - pad : y1 + pad, x0 - pad : x1 + pad]
        med = cv2.medianBlur(np.clip(reg_, 0, 255).astype(np.uint8), 5).astype(np.float32)
        bg = g(cv2.dilate(g(reg_, 2.0), np.ones((23, 23))), 14.0)
        lum = reg_ @ np.array([0.11, 0.59, 0.30], np.float32)
        lb = g(lum, 16.0)
        sat = reg_[..., 0] / np.maximum(reg_[..., 2], 1)
        dk = smooth(16, 46, bg @ np.array([0.11, 0.59, 0.30], np.float32) - lum)
        wh = smooth(0.72, 0.86, sat) * smooth(120, 170, lum)
        al = np.clip(np.maximum(dk * 0.9, wh), 0, 1)
        poly = np.array(
            (
                [
                    (256, 596),
                    (252, 540),
                    (280, 480),
                    (330, 432),
                    (400, 412),
                    (470, 420),
                    (540, 452),
                    (566, 498),
                    (520, 508),
                    (430, 498),
                    (380, 520),
                    (330, 560),
                    (300, 592),
                ]
                if name == "browR"
                else [
                    (684, 480),
                    (700, 440),
                    (760, 396),
                    (850, 376),
                    (930, 386),
                    (990, 430),
                    (1024, 500),
                    (1022, 556),
                    (985, 560),
                    (940, 520),
                    (880, 486),
                    (800, 482),
                    (730, 500),
                ]
            ),
            np.int32,
        ) - [x0 - pad, y0 - pad]
        pm = np.zeros(al.shape, np.float32)
        cv2.fillPoly(pm, [poly.astype(np.int32)], 1.0)
        al *= g(pm, 7.0)
        x, y, w, h = BOX[name]
        a, b = photo_box(reg_, al, pad, pad, pad + x1 - x0, pad + y1 - y0, w, h)
        C_[y : y + h, x : x + w] = bleed(a, np.clip(b, 0, 1), 120)
        A_[y : y + h, x : x + w] = b
    x, y, w, h = BOX["lash"]
    rng = np.random.default_rng(8)
    m = np.zeros((h * 3, w * 3), np.uint8)
    for i in range(74):
        s = (i + 0.5) / 74 + rng.normal(0, 0.004)
        L = (0.35 + 0.65 * np.sin(np.pi * np.clip(s * 0.9 + 0.08, 0, 1))) * rng.uniform(0.6, 1.0)
        t = np.linspace(0, 1, 12)
        px = (s + (s - 0.42) * 0.10 * t + rng.normal(0, 0.008) * t) * w * 3
        py = h * 3 * (1 - 0.03 - 0.9 * L * (t - 0.18 * t * t))
        for k in range(11):
            cv2.line(
                m,
                (int(px[k] * 8), int(py[k] * 8)),
                (int(px[k + 1] * 8), int(py[k + 1] * 8)),
                255,
                max(1, int(round(5 * (1 - t[k]) + 1))),
                cv2.LINE_AA,
                shift=3,
            )
    A_[y : y + h, x : x + w] = cv2.resize(m, (w, h), interpolation=cv2.INTER_AREA) / 255.0
    C_[y : y + h, x : x + w] = (38, 44, 58)
    return np.clip(np.dstack([C_, A_ * 255]), 0, 255).astype(np.uint8)


def box_uv(name, u, v):
    x, y, w, h = BOX[name]
    return np.column_stack([(x + u * w) / 2048, 1 - (y + v * h) / 1024])
