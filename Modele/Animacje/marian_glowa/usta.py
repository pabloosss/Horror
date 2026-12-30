"""Lips, the lining of the mouth, teeth, gums and tongue."""

from ucho import *


class Mouth:
    def __init__(s, X):
        L = [l for l in loops_of(F) if len(l) == 80][0]
        p = X[L]
        i = np.argmin(p[:, 0])
        L = np.roll(L, -i)
        q = X[L]
        if q[len(q) // 4, 2] + q[len(q) // 4 + 1, 2] < q[3 * len(q) // 4, 2] + q[3 * len(q) // 4 - 1, 2]:
            L = np.roll(L[::-1], 1)
        s.loop = np.array(L)
        s.right = int(np.argmax(X[s.loop][:, 0]))
        s.up = np.arange(0, s.right + 1)
        s.lo = np.r_[np.arange(s.right, len(L)), 0]
        a, b = X[s.loop[s.up]], X[s.loop[s.lo]][::-1]
        xs = np.linspace(max(a[0, 0], b[0, 0]), min(a[-1, 0], b[-1, 0]), 81)
        z = 0.5 * (np.interp(xs, a[:, 0], a[:, 2]) + np.interp(xs, b[:, 0], b[:, 2]))
        y = 0.5 * (np.interp(xs, a[:, 0], a[:, 1]) + np.interp(xs, b[:, 0], b[:, 1]))
        s.xs, s.zs, s.ys = xs, z, y
        s.top = np.zeros(len(L), bool)
        s.top[s.up[1:-1]] = True

    def line(s, x):
        return np.interp(x, s.xs, s.zs)

    def front(s, x):
        return np.interp(np.clip(x, -22, 22), s.xs, s.ys)


def seal(X, m):
    """The lips of the photo are closed. Close the last half millimetre."""
    X = X.copy()
    n = len(V)
    d = np.zeros((n, 3))
    l = m.loop
    t = X[l].copy()
    t[:, 2] = m.line(t[:, 0]) + np.where(m.top, 0.04, -0.04)
    t[:, 1] = 0.5 * t[:, 1] + 0.5 * m.front(t[:, 0])
    d[l] = t - X[l]
    e, _, _ = edges_of(F)
    A = coo_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(n, n)).tocsr()
    dg = np.asarray(A.sum(1)).ravel()[:, None]
    hold = np.zeros(n, bool)
    hold[l] = True
    for _ in range(14):
        d = np.where(hold[:, None], d, (A @ d) / dg * 0.93)
    X[:n] += d
    return X


def lining(X, m, ids0):
    """From the red of the lips back to the throat. Every ring keeps the order of the lip contour."""
    p = X[m.loop]
    x = p[:, 0]
    xc = 0.5 * (x.min() + x.max())
    w = 0.5 * (x.max() - x.min())
    u = np.clip((x - xc) / w, -1, 1)
    arc = np.sqrt(np.clip(1 - u * u, 0, 1))
    sg = np.where(m.top, 1.0, -1.0)
    z0 = m.line(x)
    f = m.front(x)
    out = []
    for back, h, wide in (
        (1.6, 0.05, 1.0),
        (3.6, 0.25, 1.01),
        (5.6, 2.6, 1.04),
        (7.4, 7.0, 1.10),
        (9.6, 12.5, 1.16),
        (20.0, 15.5, 1.06),
        (34.0, 14.0, 0.92),
        (46.0, 9.0, 0.62),
    ):
        q = np.column_stack([xc + u * w * wide, f + back + 0.35 * back * (1 - arc) * 0.4, z0 + sg * h * arc])
        out.append(q)
    n = len(p)
    ids = [m.loop] + [ids0 + k * n + np.arange(n) for k in range(len(out))]
    fc = []
    for a, b in zip(ids, ids[1:]):
        fc += [np.stack([a, b, np.roll(b, -1)], 1), np.stack([a, np.roll(b, -1), np.roll(a, -1)], 1)]
    c = len(out) * n + ids0
    out.append(np.array([[xc, f.min() + 58, z0.mean()]]))
    a = ids[-1]
    fc.append(np.stack([a, np.full(n, c), np.roll(a, -1)], 1))
    return np.concatenate(out), np.concatenate(fc), ids


WU = (8.4, 6.5, 7.5, 6.9, 6.8, 9.0)
WL = (5.4, 5.9, 6.8, 6.9, 7.0, 9.5)


def teeth(m, upper):
    """Worn, slightly uneven teeth on a parabola."""
    rng = np.random.default_rng(5 if upper else 9)
    W = WU if upper else WL
    sg = 1.0 if upper else -1.0
    V_ = []
    F_ = []
    T_ = []
    n0 = 0
    r0 = -61.6 if upper else -59.4
    k = 0.030 if upper else 0.034
    for side in (1, -1):
        s = 0.15
        for i, w in enumerate(W):
            c = s + w / 2
            s += w + 0.12
            x = c
            for _ in range(20):
                x -= (np.hypot(x, k * x * x * 0.9) - c) / 1.3
            y = r0 + k * x * x
            t = np.arctan(2 * k * x)
            H = (10.2, 9.0, 10.4, 8.6, 8.2, 7.4)[i] if upper else (8.6, 8.8, 9.8, 8.4, 8.0, 7.4)[i]
            d = (3.4, 3.2, 3.9, 4.4, 4.6, 5.0)[i]
            edge = (
                m.line(0)
                + (1.4 + (0, 0.55, -0.35, 0.2, 0.7, 1.0)[i] if upper else 0.1 - (0, 0.0, -0.5, 0.4, 0.7, 1.0)[i])
                + rng.normal(0, 0.12)
            )
            yaw = t + rng.normal(0, 0.035)
            ns = 14
            a = np.linspace(0, 2 * np.pi, ns, endpoint=False)
            q = []
            for h, sc, ds in (
                (-0.02, 0.80, 0.35),
                (0.0, 0.90, 0.55),
                (0.05, 0.96, 0.72),
                (0.18, 1.0, 0.88),
                (0.5, 0.985, 1.0),
                (0.8, 0.93, 1.0),
                (1.0, 0.84, 0.94),
                (1.12, 0.72, 0.85),
            ):
                ca, sa = np.cos(a), np.sin(a)
                e_ = 0.55
                px = np.sign(ca) * np.abs(ca) ** e_ * w / 2 * sc
                py = np.sign(sa) * np.abs(sa) ** 0.8 * d * ds * 0.62 + (h - 0.4) * (-0.9)
                q.append(np.column_stack([px, py, np.full(ns, edge + sg * h * H)]))
            q = np.stack(q)
            R_ = np.array([[np.cos(yaw), -np.sin(yaw)], [np.sin(yaw), np.cos(yaw)]])
            q[..., :2] = q[..., :2] @ R_.T + [x, y]
            q[..., 0] *= side
            nr = len(q)
            f = []
            for r in range(nr - 1):
                A_, B_ = r * ns + np.arange(ns), (r + 1) * ns + np.arange(ns)
                f += [np.stack([A_, np.roll(A_, -1), np.roll(B_, -1)], 1), np.stack([A_, np.roll(B_, -1), B_], 1)]
            q = q.reshape(-1, 3)
            q = np.vstack([q, q[:ns].mean(0) + [0, 0, -sg * 0.12]])
            f.append(np.stack([np.full(ns, len(q) - 1), np.roll(np.arange(ns), -1), np.arange(ns)], 1))
            f = np.concatenate(f)
            if (side * sg) < 0:
                f = f[:, ::-1]
            lev = np.r_[np.repeat(np.array([0.02, 0.03, 0.06, 0.18, 0.5, 0.8, 0.94, 1.0]), ns), 0.0]
            V_.append(q)
            F_.append(f + n0)
            T_.append(
                np.column_stack(
                    [
                        lev,
                        np.full(len(q), rng.uniform(0.88, 1.04)),
                        np.full(len(q), i),
                        np.r_[np.tile(np.cos(a), nr), 0.0],
                    ]
                )
            )
            n0 += len(q)
    # gum: a tube behind and above the necks
    x = np.linspace(-31, 31, 45)
    y = r0 + k * x * x + 1.2
    a = np.linspace(0, 2 * np.pi, 10, endpoint=False)
    g = []
    for xx, yy in zip(x, y):
        g.append(
            np.column_stack(
                [np.full(10, xx), yy + 4.4 * np.cos(a), m.line(0) + sg * (13.8 + 0.004 * xx * xx + 6.2 * np.sin(a))]
            )
        )
    g = np.concatenate(g)
    f = []
    for r in range(44):
        A_, B_ = r * 10 + np.arange(10), (r + 1) * 10 + np.arange(10)
        f += [np.stack([A_, B_, np.roll(B_, -1)], 1), np.stack([A_, np.roll(B_, -1), np.roll(A_, -1)], 1)]
    V_.append(g)
    F_.append(np.concatenate(f) + n0)
    T_.append(
        np.column_stack([np.full(len(g), 2.0), np.ones(len(g)), np.full(len(g), 9), np.tile(np.arange(10) / 9.0, 45)])
    )
    return np.concatenate(V_), np.concatenate(F_), np.concatenate(T_)


def tongue(m):
    a = np.linspace(0, 2 * np.pi, 24, endpoint=False)
    q = []
    for t in np.linspace(0, 1, 14):
        r = np.sin(np.pi * min(1, 0.06 + t * 0.62)) ** 0.55
        y = -54.5 + 46 * t
        q.append(
            np.column_stack(
                [
                    15.5 * r * np.cos(a),
                    np.full(24, y),
                    m.line(0)
                    - 11.2
                    + 6.0 * np.sin(np.pi * t * 0.8) * 0.45
                    + r * np.where(np.sin(a) > 0, 4.6, 6.0) * np.sin(a)
                    - 1.1 * np.exp(-((np.cos(a) / 0.22) ** 2)) * (np.sin(a) > 0) * r,
                ]
            )
        )
    q = np.stack(q)
    f = []
    for r in range(13):
        A_, B_ = r * 24 + np.arange(24), (r + 1) * 24 + np.arange(24)
        f += [np.stack([A_, np.roll(A_, -1), np.roll(B_, -1)], 1), np.stack([A_, np.roll(B_, -1), B_], 1)]
    q = q.reshape(-1, 3)
    q = np.vstack([q, q[:24].mean(0) - [0, 1.0, 0]])
    f.append(np.stack([np.full(24, len(q) - 1), np.roll(np.arange(24), -1), np.arange(24)], 1))
    return q, np.concatenate(f)[:, ::-1]
