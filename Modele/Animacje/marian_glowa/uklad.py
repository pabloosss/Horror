"""Texture layout of the head, 2048 x 2048."""

from usta import *
import cv2
import numba as nb

N = 2048
SH = np.array([386.0, 284.0])
DMAX = 480.0
SKINPOLY = np.array(
    [
        (480, 3),
        (420, 30),
        (350, 78),
        (302, 112),
        (265, 152),
        (236, 192),
        (217, 238),
        (208, 292),
        (208, 360),
        (209, 440),
        (208, 560),
        (210, 640),
        (206, 700),
        (199, 760),
        (197, 830),
        (199, 900),
        (206, 960),
        (217, 1005),
        (236, 1060),
        (256, 1112),
        (265, 1180),
        (277, 1253),
        (1018, 1253),
        (1033, 1200),
        (1043, 1122),
        (1063, 1060),
        (1083, 1000),
        (1096, 940),
        (1101, 880),
        (1102, 800),
        (1096, 720),
        (1079, 640),
        (1071, 560),
        (1068, 480),
        (1056, 385),
        (1041, 315),
        (1025, 255),
        (1003, 205),
        (970, 155),
        (926, 98),
        (876, 58),
        (818, 24),
        (760, 3),
    ],
    np.int32,
)


def unroll(X, rounds=40):
    """The cheeks and temples turn away from the photo. Lay them out in true size, so that skin detail never stretches."""
    from scipy.sparse.linalg import splu

    n = len(V)
    Q = X[:n]
    nr = np.zeros((n, 3))
    a, b, c = (Q[F[:, k]] for k in range(3))
    fn = np.cross(b - a, c - a)
    [np.add.at(nr, F[:, k], fn) for k in range(3)]
    nr /= np.linalg.norm(nr, axis=1, keepdims=True)
    free = (np.abs(Q[:, 0]) > 26) & (-nr[:, 1] < 0.86) & (
        (Q[:, 2] > 1668) | (Q[:, 2] < 1540) | (np.abs(Q[:, 0]) > 44)
    ) | (np.abs(Q[:, 0]) > 56)
    fu = fn / np.linalg.norm(fn, axis=1, keepdims=True)
    e1 = (b - a) / np.linalg.norm(b - a, axis=1, keepdims=True)
    e2 = np.cross(fu, e1)
    loc = np.stack([np.stack([((q - a) * e1).sum(1), -((q - a) * e2).sum(1)], 1) for q in (a, b, c)], 1) * PX
    I = []
    J = []
    W_ = []
    ed = []
    for k in range(3):
        i, j, o = k, (k + 1) % 3, (k + 2) % 3
        u, v = loc[:, i] - loc[:, o], loc[:, j] - loc[:, o]
        cot = np.clip((u * v).sum(1) / np.maximum(np.abs(u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]), 1e-6), 0.05, 8.0)
        ed.append((F[:, i], F[:, j], cot, loc[:, i] - loc[:, j]))
        I += [F[:, i], F[:, j]]
        J += [F[:, j], F[:, i]]
        W_ += [cot, cot]
    A_ = coo_matrix((np.concatenate(W_), (np.concatenate(I), np.concatenate(J))), shape=(n, n)).tocsr()
    L = (coo_matrix((np.asarray(A_.sum(1)).ravel(), (range(n), range(n))), shape=(n, n)) - A_).tocsc()
    lu = splu(L[free][:, free].tocsc())
    u = UV.copy()
    for _ in range(rounds):
        M_ = sum(w[:, None, None] * (u[i] - u[j])[:, :, None] * d[:, None, :] for i, j, w, d in ed)
        th = np.arctan2(M_[:, 1, 0] - M_[:, 0, 1], M_[:, 0, 0] + M_[:, 1, 1])
        cs, sn = np.cos(th), np.sin(th)
        r = np.zeros((n, 2))
        for i, j, w, d in ed:
            q = w[:, None] * np.stack([cs * d[:, 0] - sn * d[:, 1], sn * d[:, 0] + cs * d[:, 1]], 1)
            np.add.at(r, i, q)
            np.add.at(r, j, -q)
        u[free] = lu.solve(r[free] - L[free][:, ~free] @ u[~free])
    return u


def room(o, d):
    """How far a strip may run before it meets the edge of the sheet or the squares with the ears."""
    out = np.zeros(len(o))
    for t in np.arange(2, 700, 2.0):
        q = o + d * t
        ok = (q > 8).all(1) & (q < N - 8).all(1) & ~((q[:, 1] > N - 244) & ((q[:, 0] < 244) | (q[:, 0] > N - 244)))
        out = np.where(ok & (out >= t - 2.01), t, out)
    for _ in range(3):
        out = np.minimum(out, np.minimum(np.roll(out, 1), np.roll(out, -1)) + 14)
    k = np.array([1, 2, 3, 2, 1]) / 9
    return np.minimum(out, sum(w * np.roll(out, j - 2) for j, w in enumerate(k)))


def layout(X, ids):
    """Atlas pixels: the photo sits in the middle untouched, the rest of the head unrolls around it."""
    n = len(V)
    A = np.zeros((len(X), 2))
    PXV = to_px(X)
    PXV[:n] = UV
    flat = unroll(X)
    A[:n] = flat + SH
    o = flat[OVAL]
    t = np.roll(o, -1, 0) - np.roll(o, 1, 0)
    k = np.array([1, 4, 6, 4, 1]) / 16
    nrm = np.stack([t[:, 1], -t[:, 0]], 1)
    c = o.mean(0)
    nrm *= np.sign((nrm * (o - c)).sum(1))[:, None]
    for _ in range(30):
        nrm = sum(w * np.roll(nrm, j - 2, 0) for j, w in enumerate(k))
    nrm /= np.linalg.norm(nrm, axis=1, keepdims=True)
    G = X[ids]
    ds = np.linalg.norm(np.diff(G, axis=0), axis=2)
    s = np.vstack([np.zeros(M), np.cumsum(ds, 0)])
    lim = np.minimum(DMAX, room(o + SH, nrm))[None]
    D = lim * (1 - np.exp(-PX * s / lim))
    of = UV[OVAL] - to_px(X[OVAL])
    for r in range(1, len(ids)):
        A[ids[r]] = o + SH + nrm * D[r][:, None]
        PXV[ids[r]] = to_px(X[ids[r]]) + of * np.exp(-s[r] / 18.0)[:, None]
    return A, PXV, s


@nb.njit
def raster(P, F, vals, n, pad):
    out = np.zeros((n, n, vals.shape[1]), np.float32)
    hit = np.zeros((n, n), np.uint8)
    for t in range(len(F)):
        a, b, c = P[F[t, 0]], P[F[t, 1]], P[F[t, 2]]
        d = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(d) < 1e-9:
            continue
        x0 = max(0, int(np.floor(min(a[0], b[0], c[0]) - 0.5)))
        x1 = min(n - 1, int(np.ceil(max(a[0], b[0], c[0]))))
        y0 = max(0, int(np.floor(min(a[1], b[1], c[1]) - 0.5)))
        y1 = min(n - 1, int(np.ceil(max(a[1], b[1], c[1]))))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                px, py = x + 0.5, y + 0.5
                u = ((px - a[0]) * (c[1] - a[1]) - (py - a[1]) * (c[0] - a[0])) / d
                v = ((b[0] - a[0]) * (py - a[1]) - (b[1] - a[1]) * (px - a[0])) / d
                w = 1 - u - v
                if u >= -pad and v >= -pad and w >= -pad:
                    inside = u >= 0 and v >= 0 and w >= 0
                    if inside or not hit[y, x]:
                        for k in range(vals.shape[1]):
                            out[y, x, k] = w * vals[F[t, 0], k] + u * vals[F[t, 1], k] + v * vals[F[t, 2], k]
                        hit[y, x] = 1 if inside else 2 if hit[y, x] == 0 else hit[y, x]
    return out, hit


def normals(X, Fc):
    fn = np.cross(X[Fc[:, 1]] - X[Fc[:, 0]], X[Fc[:, 2]] - X[Fc[:, 0]])
    n = np.zeros_like(X)
    [np.add.at(n, Fc[:, k], fn) for k in range(3)]
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)


def head():
    """The bare head: surface, rings of the skull, eyes, mouth and texture coordinates."""
    X, FF, ids, ee = make()
    m = Mouth(X)
    X = seal(X, m)
    A, PXV, s = layout(X, ids)
    uv = np.column_stack([A[:, 0] / N, 1 - A[:, 1] / N])
    return X, FF, ids, ee, m, uv


def build():
    """Position, normal and photo pixel of every texel of the skin."""
    X, FF, ids, ee = make()
    m = Mouth(X)
    X = seal(X, m)
    A, PXV, s = layout(X, ids)
    nr = normals(X, FF)
    r, h = raster(A, FF, np.column_stack([X, nr, PXV]).astype(np.float64), N, 0.02)
    np.savez(WORK / "uklad.npz", r=r, h=h)
