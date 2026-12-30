"""Hair cards on the scalp, the moustache and the lashes."""

from wlosy_tekstura import *
from scipy.spatial import cKDTree


class Scalp:
    def __init__(s, X, FF):
        s.X = X
        s.N = normals(X, FF)
        s.F = FF
        use = np.unique(FF[:])
        s.ix = use
        s.t = cKDTree(X[use])
        c = X[FF].mean(1)
        s.w = (
            hairmask(c) * np.linalg.norm(np.cross(X[FF[:, 1]] - X[FF[:, 0]], X[FF[:, 2]] - X[FF[:, 0]]), axis=1) * 0.5
        )

    def out(s, p):
        d, i = s.t.query(p, k=4)
        w = 1 / (d + 0.5)
        w /= w.sum(-1, keepdims=True)
        i = s.ix[i]
        n = (s.N[i] * w[..., None]).sum(-2)
        n /= np.linalg.norm(n, axis=-1, keepdims=True)
        q = (s.X[i] * w[..., None]).sum(-2)
        return ((p - q) * n).sum(-1), n

    def roots(s, k, rng, bias=None):
        w = s.w * (1 if bias is None else bias(s.X[s.F].mean(1)))
        t = rng.choice(len(w), k, p=w / w.sum())
        a, b = rng.random((2, k))
        f = a + b > 1
        a[f], b[f] = 1 - a[f], 1 - b[f]
        X = s.X[s.F[t]]
        return X[:, 0] + (X[:, 1] - X[:, 0]) * a[:, None] + (X[:, 2] - X[:, 0]) * b[:, None]


unit = lambda v: v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-9)


def flow(p, n):
    """Combed back over the ears, falling at the nape."""
    sg = np.sign(p[:, 0])
    back = smooth(105, -5, p[:, 1])
    side = smooth(20, 62, np.abs(p[:, 0]))
    top = smooth(1668, 1712, p[:, 2])
    d = np.stack(
        [
            sg * (0.28 * side + 0.10),
            0.35 + 0.95 * back * (0.55 + 0.45 * side) + 0.5 * top,
            -(0.30 + 0.75 * (1 - back) + 0.42 * side * (1 - top)),
        ],
        1,
    )
    return unit(d - (d * n).sum(1, keepdims=True) * n)


def locks(sc, roots, L, lift, rng, gap, curl, width, steps=8, grav=0.055, strip=None, tint=None, hug=6.0):
    n = len(roots)
    _, N0 = sc.out(roots)
    d = flow(roots, N0)
    d = unit(d + rng.normal(0, 0.20, d.shape))
    d = unit(d * (1 - lift[:, None] * 0.5) + N0 * lift[:, None])
    P_ = [roots - N0 * 1.2]
    st = L[:, None] / steps
    ph = rng.uniform(0, 6.28, (n, 2))
    fr = rng.uniform(0.7, 1.5, n)
    D = [d]
    for k in range(steps):
        t = (k + 1) / steps
        _, nn = sc.out(P_[-1])
        b = np.cross(nn, d)
        sw = (
            curl * (np.sin(ph[:, 0] + fr * 4.2 * t) * t)[:, None] * b
            + curl * 0.7 * (np.sin(ph[:, 1] + fr * 5.0 * t) * t)[:, None] * nn
        )
        h0, _ = sc.out(P_[-1])
        over = np.clip((h0 - hug) / 6.0, 0, 1.2)[:, None]
        d = unit(
            d
            + [0, 0, -grav * (1 + 1.2 * t)]
            + sw * 0.42
            - nn * (np.maximum((d * nn).sum(1), 0)[:, None] * 0.55 + 0.13) * over
        )
        p = P_[-1] + d * st
        h, nn = sc.out(p)
        lim = gap * np.sin(np.pi * min(1.0, 0.25 + 0.6 * t)) + 0.8
        push = np.maximum(0, lim - h)
        p = p + nn * push[:, None]
        d = unit(d + nn * (push / (st[:, 0] + 1e-6))[:, None] * 0.6)
        P_.append(p)
        D.append(d)
    P_ = np.stack(P_, 1)
    T = unit(np.gradient(P_, axis=1))
    h, nn = sc.out(P_.reshape(-1, 3))
    nn = nn.reshape(P_.shape)
    side = unit(np.cross(T, nn))
    roll = np.radians(rng.normal(0, 24, n))[:, None, None]
    nr = unit(np.cross(side, T))
    side2 = side * np.cos(roll) + nr * np.sin(roll)
    t = np.linspace(0, 1, steps + 1)
    wd = width[:, None] * (0.62 + 0.55 * np.sin(np.pi * np.minimum(1, t * 0.9 + 0.05)) ** 0.8) * (1 - 0.25 * t**3)
    bow = 0.16
    rows = np.stack(
        [
            P_ - side2 * wd[..., None] * 0.5 - nr * wd[..., None] * bow * 0.5,
            P_ + nr * wd[..., None] * bow * 0.5,
            P_ + side2 * wd[..., None] * 0.5 - nr * wd[..., None] * bow * 0.5,
        ],
        2,
    )  # n, steps+1, 3, xyz
    strip = rng.integers(0, 8, n) if strip is None else strip
    flip = rng.random(n) < 0.5
    u = np.array([0, 0.5, 1.0])[None] * np.ones((n, 1))
    u = np.where(flip[:, None], 1 - u, u)
    U = (strip[:, None] + 0.03 + 0.94 * u) * 128 / 2048
    v = 1 - (0.012 + 0.975 * t)
    uv = np.stack(
        [np.broadcast_to(U[:, None], (n, steps + 1, 3)), np.broadcast_to(v[None, :, None], (n, steps + 1, 3))], -1
    )
    sm = (
        unit(0.55 * nn + 0.12 * nr + 0.55 * unit(P_ - np.array([0, 25, 1625])))[:, :, None]
        + np.array([-0.22, 0, 0.22])[None, None, :, None] * side2[:, :, None]
    )
    sm = unit(sm)
    a = np.arange(n)[:, None] * (steps + 1) * 3
    f = []
    for k in range(steps):
        for c in (0, 1):
            i = a[:, 0] + k * 3 + c
            f += [np.stack([i, i + 1, i + 4], 1), np.stack([i, i + 4, i + 3], 1)]
    dep = np.clip((h.reshape(n, -1) - 1) / 14.0, 0, 1)
    shade = (0.66 + 0.34 * dep) * (0.84 + 0.16 * np.minimum(1, t * 3))[None]
    shade = shade * (1 if tint is None else tint[:, None])
    return dict(
        X=rows.reshape(-1, 3),
        N=np.broadcast_to(sm, rows.shape).reshape(-1, 3),
        UV=uv.reshape(-1, 2),
        F=np.concatenate(f),
        C=np.repeat(shade.reshape(-1), 3),
        card=np.repeat(np.arange(n), (steps + 1) * 3),
    )


def merge(parts):
    o = 0
    out = {k: [] for k in ("X", "N", "UV", "F", "C")}
    for p in parts:
        for k in out:
            out[k].append(p[k] + o if k == "F" else p[k])
        o += len(p["X"])
    return {k: np.concatenate(v) for k, v in out.items()}


def scalp_hair(X, FF, seed=7):
    sc = Scalp(X, FF)
    rng = np.random.default_rng(seed)
    L = []
    front = lambda c: 1 + 1.6 * smooth(30, -5, c[:, 1])
    U_ = rng.uniform
    k = 230
    r = sc.roots(k, rng)
    L.append(
        locks(
            sc,
            r,
            U_(30, 46, k),
            U_(0.05, 0.18, k),
            rng,
            2.4,
            0.22,
            U_(15, 21, k),
            6,
            0.06,
            rng.integers(0, 3, k),
            U_(0.80, 0.98, k),
            2.5,
        )
    )
    k = 270
    r = sc.roots(k, rng, front)
    L.append(
        locks(
            sc,
            r,
            U_(36, 60, k),
            U_(0.12, 0.42, k),
            rng,
            5.0,
            0.55,
            U_(12, 18, k),
            8,
            0.10,
            rng.integers(1, 6, k),
            U_(0.88, 1.08, k),
            5.5,
        )
    )
    k = 150
    r = sc.roots(k, rng, front)
    L.append(
        locks(
            sc,
            r,
            U_(34, 62, k),
            U_(0.30, 0.68, k),
            rng,
            9.0,
            0.70,
            U_(10, 16, k),
            9,
            0.10,
            rng.integers(3, 8, k),
            U_(0.95, 1.12, k),
            11.0,
        )
    )
    k = 46
    r = sc.roots(k, rng, lambda c: smooth(36, 18, np.abs(c[:, 0])) * smooth(1690, 1712, c[:, 2]) + 0.01)
    L.append(
        locks(
            sc,
            r,
            U_(26, 44, k),
            U_(0.08, 0.35, k),
            rng,
            3.5,
            0.5,
            U_(10, 15, k),
            7,
            0.05,
            rng.integers(5, 8, k),
            U_(0.95, 1.1, k),
            4.0,
        )
    )
    k = 26
    r = sc.roots(k, rng, front)
    L.append(
        locks(
            sc,
            r,
            U_(40, 64, k),
            U_(0.55, 0.95, k),
            rng,
            15.0,
            0.62,
            U_(9, 13, k),
            9,
            0.07,
            rng.integers(6, 8, k),
            U_(1.0, 1.15, k),
            19.0,
        )
    )
    return merge(L)


def depth_at(X, tri, x, z):
    """Front-most depth of the face under a point of the photo."""
    a, b, c = X[tri[:, 0]], X[tri[:, 1]], X[tri[:, 2]]
    ar = (b[:, 0] - a[:, 0]) * (c[:, 2] - a[:, 2]) - (b[:, 2] - a[:, 2]) * (c[:, 0] - a[:, 0])
    out = np.full(np.shape(x), np.nan).ravel()
    x_, z_ = np.ravel(x), np.ravel(z)
    for i in range(len(x_)):
        w1 = ((x_[i] - a[:, 0]) * (c[:, 2] - a[:, 2]) - (z_[i] - a[:, 2]) * (c[:, 0] - a[:, 0])) / ar
        w2 = ((b[:, 0] - a[:, 0]) * (z_[i] - a[:, 2]) - (b[:, 2] - a[:, 2]) * (x_[i] - a[:, 0])) / ar
        m = (w1 >= -1e-6) & (w2 >= -1e-6) & (w1 + w2 <= 1 + 1e-6)
        if m.any():
            out[i] = (a[m, 1] + (b[m, 1] - a[m, 1]) * w1[m] + (c[m, 1] - a[m, 1]) * w2[m]).min()
    return out.reshape(np.shape(x))


def grid_faces(r, c, flip=False):
    i = np.arange(r - 1)[:, None] * c + np.arange(c - 1)[None]
    i = i.ravel()
    f = np.concatenate([np.stack([i, i + c, i + c + 1], 1), np.stack([i, i + c + 1, i + 1], 1)])
    return f[:, ::-1] if flip else f


def moustache(X, m):
    """The photographed moustache as three shells that bulge over the lip."""
    R_, C_ = 17, 49
    x0, y0, x1, y1 = MB
    u, v = np.meshgrid(np.linspace(0, 1, C_), np.linspace(0, 1, R_))
    px = np.stack([x0 + u * (x1 - x0), y0 + v * (y1 - y0)], -1)
    p = to_mm(px)
    tri = F
    x, z = p[..., 0], p[..., 2]
    line = m.line(x)
    zz = np.maximum(z, line + 1.2)
    lip = depth_at(X, tri, x, zz)
    lip = np.where(np.isfinite(lip), lip, -60)
    # the shell must not follow the nose: take the lip surface below it
    base = np.interp(
        x.ravel(),
        [-46, -36, -26, -14, 0, 14, 26, 36, 46],
        [-55, -62.0, -67.6, -71.8, -73.2, -71.8, -67.6, -62.0, -55],
    ).reshape(x.shape)
    y = np.where(np.abs(x) < 17, np.maximum(lip, base - 1.8), lip)
    y = cv2.GaussianBlur(y.astype(np.float32), (0, 0), 1.6)
    out = []
    env = np.sqrt(np.clip(1 - (x / 50) ** 2, 0, 1))
    prof = (
        np.interp(v, [0, 0.12, 0.35, 0.62, 0.85, 1.0], [0.3, 1.4, 3.6, 5.6, 5.8, 4.6])
        * (0.35 + 0.65 * env)
        * (1 - 0.16 * np.exp(-((x / 3.5) ** 2)))
    )
    for k, (a, lift, shade, sh) in enumerate(
        ((0.42, 0.5, 0.72, 0.0), (0.78, 0.8, 0.94, 0.35), (1.12, 1.0, 1.16, -0.45))
    ):
        q = np.stack([x + sh * (1 if k else 0), y - prof * a - lift, z + (0.6 if k == 2 else 0)], -1)
        n = np.stack([x / 38.0, np.full_like(x, -1.0), 0.35 - 0.9 * (v - 0.35)], -1)
        uv = box_uv("moustache", u.ravel(), v.ravel())
        out.append(
            dict(
                X=q.reshape(-1, 3),
                N=unit(n.reshape(-1, 3)),
                UV=uv,
                F=grid_faces(R_, C_),
                C=(shade * (1 - 0.18 * (1 - v) ** 2)).ravel(),
            )
        )
    return merge(out)


def brows(X):
    out = []
    for name, bx in (("browR", RB), ("browL", LB)):
        R_, C_ = 9, 21
        x0, y0, x1, y1 = bx
        u, v = np.meshgrid(np.linspace(0, 1, C_), np.linspace(0, 1, R_))
        p = to_mm(np.stack([x0 + u * (x1 - x0), y0 + v * (y1 - y0)], -1))
        y = depth_at(X, np.vstack([F]), p[..., 0], p[..., 2])
        y = np.where(np.isfinite(y), y, np.nanmedian(y))
        y = cv2.GaussianBlur(y.astype(np.float32), (0, 0), 0.8)
        for a, sd in ((1.1, 0.9), (2.3, 1.05)):
            q = np.stack([p[..., 0], y - a, p[..., 2] + (a - 1.1) * 0.3], -1)
            gx, gz = np.gradient(y, axis=1), np.gradient(y, axis=0)
            n = np.stack([gx * 2, np.full_like(gx, -6.0), np.full_like(gx, 2.0)], -1)
            out.append(
                dict(
                    X=q.reshape(-1, 3),
                    N=unit(n.reshape(-1, 3)),
                    UV=box_uv(name, u.ravel(), v.ravel()),
                    F=grid_faces(R_, C_),
                    C=np.full(R_ * C_, sd),
                )
            )
    return merge(out)


def lashes(X, ee):
    out = []
    for E in ee:
        p = X[E.loop[E.upper]]
        k = len(p)
        u = np.linspace(0, 1, k)
        u = u if E.sign > 0 else 1 - u
        rows = []
        for t in (0, 0.5, 1.0):
            rows.append(
                p
                + np.stack([np.zeros(k), np.full(k, -6.4 * t), np.full(k, -0.25 + 1.0 * t + 1.5 * t * t)], 1)
                * (0.55 + 0.45 * np.sin(np.pi * np.linspace(0, 1, k)))[:, None]
                * np.array([1, 1, 1])
            )
        q = np.concatenate(rows)
        uv = np.concatenate([box_uv("lash", u * 0.96 + 0.02, np.full(k, 1 - 0.02 - 0.9 * t)) for t in (0, 0.5, 1.0)])
        out.append(dict(X=q, N=np.tile([0, -0.8, 0.6], (len(q), 1)), UV=uv, F=grid_faces(3, k), C=np.ones(len(q))))
    return merge(out)
