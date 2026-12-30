"""Lids and eyeballs. Every lid slides on a smooth ball fitted behind it."""

from czaszka import *

RX, RZ = 16.2, 13.2
IRIS = {1: P[473], -1: P[468]}  # +1 is his left eye


class Eye:
    """A smooth ball under one pair of lids. dx runs outwards on both sides of the face."""

    def __init__(s, sign, X, loop):
        s.sign = sign
        s.loop = np.array(loop)
        p = X[s.loop]
        s.cx = IRIS[sign][0]
        s.cz = IRIS[sign][2] - 0.1
        dx, dz = (p[:, 0] - s.cx) * sign, p[:, 2] - s.cz
        r = np.sqrt(np.clip(1 - (dx / RX) ** 2 - (dz / RZ) ** 2, 0.02, 1))
        w = 1 / (1 + (dx / 11.0) ** 4)
        A = np.column_stack([np.ones(len(p)), -r, dx])
        y = p[:, 1] + 1.35
        s.k = np.linalg.lstsq(A * w[:, None], y * w, rcond=None)[0]
        s.k[1] = np.clip(s.k[1], 9.5, 12.5)
        s.k[[0, 2]] = np.linalg.lstsq(A[:, [0, 2]] * w[:, None], (y + s.k[1] * r) * w, rcond=None)[0]
        # contour in order: from the inner corner over the top, then back below
        i = np.argmin(dx)
        l = np.roll(s.loop, -i)
        q = X[l]
        if q[len(q) // 4, 2] < q[3 * len(q) // 4, 2]:
            l = np.roll(l[::-1], 1)
        s.loop = l
        j = np.argmax((X[l][:, 0] - s.cx) * sign)
        s.outer = j
        s.upper = np.arange(0, j + 1)
        s.lower = np.r_[np.arange(j, len(l)), 0]

    def y(s, x, z):
        dx, dz = (np.asarray(x) - s.cx) * s.sign, np.asarray(z) - s.cz
        q = 1 - (dx / RX) ** 2 - (dz / RZ) ** 2
        return (
            s.k[0]
            - s.k[1]
            * np.where(q > 0.06, np.sqrt(np.maximum(q, 0.06)), np.sqrt(0.06) + (q - 0.06) / (2 * np.sqrt(0.06)))
            + s.k[2] * dx
        )

    def line(s, X):
        """Height of the closed eye for any x: a little above the lower lid."""
        a, b = X[s.loop[s.upper]], X[s.loop[s.lower]][::-1]
        u = lambda q: (q[:, 0] - s.cx) * s.sign

        def f(x):
            d = (np.asarray(x) - s.cx) * s.sign
            up = np.interp(d, u(a), a[:, 2])
            lo = np.interp(d, u(b), b[:, 2])
            return lo + 0.17 * (up - lo), up, lo

        return f


def seat(X, FF, eyes, reach=9.0):
    """Put the rims of the lids on the ball and let the skin around follow."""
    from scipy.spatial import cKDTree

    X = X.copy()
    n = len(V)
    e, _, _ = edges_of(F)
    A = coo_matrix((np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(n, n)).tocsr()
    dg = np.asarray(A.sum(1)).ravel()
    for E in eyes:
        d = np.zeros(n)
        fixed = np.zeros(n, bool)
        t = E.y(X[E.loop, 0], X[E.loop, 2]) - 1.35
        d[E.loop] = t - X[E.loop, 1]
        fixed[E.loop] = True
        near = cKDTree(X[E.loop]).query(X[:n])[0]
        fixed |= near > reach
        for _ in range(400):
            d = np.where(fixed, d, (A @ d) / dg)
        X[:n, 1] += d
        # skin close to the rim must stay in front of the ball
        g = near < 7
        lim = E.y(X[:n, 0], X[:n, 2]) - 1.15
        X[:n, 1] = np.where(g, np.minimum(X[:n, 1], lim), X[:n, 1])
    return X


def rims(X, E, ids0):
    """Thickness of the lid: outer edge, wet edge on the ball, and a hidden skirt behind."""
    p = X[E.loop]
    c = np.array([E.cx, 0, E.cz])
    d = p - c
    d[:, 1] = 0
    r = np.hypot(d[:, 0], d[:, 2])[:, None]
    u = d / r
    out = []
    for k, (grow, lift) in enumerate(((-0.12, 0.75), (-0.05, 0.16), (1.6, -0.25), (4.2, -0.9))):
        q = c + u * (r + grow)
        q[:, 1] = E.y(q[:, 0], q[:, 2]) - lift
        out.append(q)
    ids = [E.loop] + [ids0 + k * len(p) + np.arange(len(p)) for k in range(len(out))]
    f = []
    for a, b in zip(ids, ids[1:]):
        f += [np.stack([a, b, np.roll(b, -1)], 1), np.stack([a, np.roll(b, -1), np.roll(a, -1)], 1)]
    f = np.concatenate(f)
    return np.concatenate(out), f, ids


RINGS = (0, 0.7, 1.3, 1.75, 2.1, 2.9, 3.8, 4.7, 5.35, 5.8, 6.3, 7.4, 9.0, 11.0, 13.0, 15.0, 16.6)
NS = 48


def ball(E):
    a = np.linspace(0, 2 * np.pi, NS, endpoint=False)
    v = [[0, 0]] + [[r * np.cos(t), r * np.sin(t)] for r in RINGS[1:] for t in a]
    v = np.array(v)
    x = E.cx + v[:, 0] * E.sign
    z = E.cz + v[:, 1] * np.where(np.hypot(*v.T) > 9, 1 - (np.hypot(*v.T) - 9) * 0.022, 1)
    y = E.y(x, z) - 0.55 * np.clip(1 - (np.hypot(*v.T) / 6.2) ** 2, 0, 1)
    f = [[0, 1 + (j + 1) % NS, 1 + j] for j in range(NS)]
    for k in range(len(RINGS) - 2):
        a0, b0 = 1 + k * NS, 1 + (k + 1) * NS
        j = np.arange(NS)
        n = (j + 1) % NS
        f += np.stack([a0 + j, a0 + n, b0 + n], 1).tolist() + np.stack([a0 + j, b0 + n, b0 + j], 1).tolist()
    f = np.array(f)
    f = f if E.sign > 0 else f[:, ::-1]
    return np.column_stack([x, y, z]), f[:, ::-1], v


def make():
    X, FF, ids = assemble()
    X = fair(X, FF, ids)
    L = [l for l in loops_of(F) if len(l) == 64]
    ee = [Eye(1 if X[l][:, 0].mean() > 0 else -1, X, l) for l in L]
    X = seat(X, FF, ee)
    return X, FF, ids, ee
