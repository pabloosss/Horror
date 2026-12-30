"""Eyes, teeth, tongue and the lining of the mouth on one 1024 x 512 sheet."""

from skora import *

ES = 15.0  # eye pixels per millimetre, centre (256,256)


def eyes_tex():
    n = 512
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    dx, dy = (x - 255.5) / ES, (y - 255.5) / ES
    r = np.hypot(dx, dy)
    a = np.arctan2(dy, dx)
    rng = np.random.default_rng(11)

    def fibres(k, seed, p=0):
        q = np.random.default_rng(seed)
        f = np.zeros_like(a)
        for m in range(18):
            w = int(q.integers(k // 2, k * 2))
            f += np.sin(a * w + q.uniform(0, 6.3) + p * r * q.uniform(-1, 1)) / np.sqrt(18)
        return f

    t = np.clip((r - 1.95) / (5.75 - 1.95), 0, 1)
    base = np.stack(
        [
            np.interp(t, [0, 0.16, 0.32, 0.6, 0.86, 1.0], c)
            for c in ([38, 62, 66, 50, 36, 22], [62, 96, 98, 76, 52, 30], [92, 140, 142, 112, 78, 44])
        ],
        -1,
    )
    f1, f2 = fibres(46, 1, 0.5), fibres(110, 2, 0.9)
    iris = (
        base
        * (1 + 0.20 * f1 + 0.15 * f2)[..., None]
        * (1 + 0.10 * g(rng.normal(0, 1, (n, n)).astype(np.float32), 5.0)[..., None] * 14 * 0.1)
    )
    crypt = smooth(0.55, 1.1, fibres(9, 5, 0.4) + 0.6 * np.sin(r * 3.1 + f1))
    iris *= (1 - 0.26 * crypt * (1 - t))[..., None]
    iris *= np.array([0.50, 0.50, 0.56])
    pupil = smooth(2.12, 1.86, r)
    iris = iris * (1 - pupil[..., None]) + np.array([7, 6, 7]) * pupil[..., None]
    scl = np.array([164, 182, 196], np.float32) * (1 - 0.10 * smooth(6, 15, r))[..., None]
    yellow = smooth(8.0, 14.0, np.abs(dx)) * smooth(5, 1, np.abs(dy))
    scl = scl * (1 - 0.10 * yellow[..., None] * np.array([1.6, 0.6, 0.2]))
    pink = smooth(9.5, 15.5, r)
    scl = scl * (1 - pink[..., None] * 0.42) + np.array([112, 122, 186]) * pink[..., None] * 0.42
    vein = np.zeros((n * 2, n * 2), np.float32)
    for _ in range(54):
        s = rng.uniform(0, 6.28)
        s = (
            s
            if abs(np.cos(s)) > 0.55 or rng.random() < 0.25
            else s * 0 + rng.choice([0, np.pi]) + rng.normal(0, 0.35)
        )
        R = 15.8
        th = s
        w = rng.uniform(0.8, 1.7)
        al = rng.uniform(0.25, 0.75)
        e = rng.uniform(7.2, 10.5)
        while R > e:
            q = (R - 0.35, th + rng.normal(0, 0.045))
            p1 = (int((R * np.cos(th) * ES + 256) * 2), int((R * np.sin(th) * ES + 256) * 2))
            p2 = (int((q[0] * np.cos(q[1]) * ES + 256) * 2), int((q[0] * np.sin(q[1]) * ES + 256) * 2))
            cv2.line(vein, p1, p2, float(al), max(1, int(round(w))), cv2.LINE_AA)
            R, th = q
            w *= 0.985
            al *= 0.985
    vein = g(cv2.resize(vein, (n, n), interpolation=cv2.INTER_AREA), 0.6)
    scl = scl * (1 - 0.62 * vein[..., None]) + np.array([58, 56, 168]) * 0.62 * vein[..., None]
    k = smooth(6.15, 5.45, r)[..., None]
    ring = np.exp(-(((r - 5.85) / 0.42) ** 2))[..., None]
    out = scl * (1 - k) + iris * k
    out = out * (1 - 0.34 * ring) + np.array([92, 84, 82]) * 0.34 * ring
    panel = smooth(1.25, 0.55, np.hypot(dx / 1.30, (dy + 2.45 + 0.10 * dx * dx) / 0.60))[..., None]
    out = out * (1 - 0.80 * panel) + np.array([206, 226, 236]) * 0.80 * panel  # the ceiling lamp in the cornea
    gloss = np.full((n, n), 232.0)
    return out, gloss


def mouth_tex():
    H, W = 512, 512
    out = np.zeros((H, W, 3), np.float32)
    gl = np.full((H, W), 170.0)
    rng = np.random.default_rng(4)
    nz = g(rng.normal(0, 1, (H, W)).astype(np.float32), 2.5)
    nz /= nz.std()
    fine = g(rng.normal(0, 1, (H, W)).astype(np.float32), 0.9)
    fine /= fine.std()
    # teeth: rows 0..255, u = tone, v = edge to root
    v = np.linspace(0, 1, 256)[:, None]
    u = np.linspace(0, 1, 256)[None]
    t = (
        np.stack(
            [
                np.interp(v[:, 0], [0, 0.12, 0.5, 0.8, 1.0], c)
                for c in ([142, 146, 134, 108, 72], [176, 184, 176, 156, 112], [190, 198, 196, 184, 142])
            ],
            -1,
        )[:, None]
        * (1 + 0.05 * (u - 0.5))[..., None]
    )
    stain = np.clip(cv2.blur(nz[:256, :256], (2, 24)) * 2.0, -1, 1)
    out[:256, :256] = t * (1 + 0.05 * stain[..., None]) * np.array([1 - 0, 1, 1])
    gl[:256, :256] = 205
    # gums, tongue
    out[:256, 256:] = np.array([104, 98, 170]) * (1 + 0.06 * nz[:256, 256:, None])
    gl[:256, 256:] = 196
    out[256:, 256:] = np.array([112, 108, 176]) * (1 + 0.05 * nz[256:, 256:, None] + 0.07 * fine[256:, 256:, None])
    gl[256:, 256:] = 172
    # lining: v from the lips to the throat
    v = np.linspace(0, 1, 256)
    L_ = np.stack(
        [
            np.interp(v, [0, 0.12, 0.26, 0.42, 0.6, 1.0], c)
            for c in ([112, 96, 66, 34, 14, 4], [118, 92, 60, 28, 11, 3], [180, 150, 112, 62, 28, 9])
        ],
        -1,
    )
    out[256:, :256] = L_[:, None] * (1 + 0.05 * nz[256:, :256, None])
    gl[256:, :256] = np.interp(v, [0, 0.15, 0.4, 1.0], [188, 170, 60, 10])[:, None]
    return out, gl


def sheet():
    a, ga = eyes_tex()
    b, gb = mouth_tex()
    im = np.hstack([a, b])
    return np.dstack([np.clip(im, 0, 255), np.hstack([ga, gb])]).astype(np.uint8)


def uv_eye(E, pol):
    return np.column_stack([(256 + pol[:, 0] * ES) / 1024, 1 - (256 - pol[:, 1] * ES) / 512])  # dx outwards, dz up


def uv_box(u, v, x0, y0, w=256, h=256, m=6):
    return np.column_stack(
        [(512 + x0 + m + np.clip(u, 0, 1) * (w - 2 * m)) / 1024, 1 - (y0 + m + np.clip(v, 0, 1) * (h - 2 * m)) / 512]
    )
