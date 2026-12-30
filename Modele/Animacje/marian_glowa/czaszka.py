"""Skull, temples and neck behind the photo face, wrapped around the scanned head."""

from twarz import *
from scipy.ndimage import gaussian_filter

ST = np.load(SOURCE / "Czaszka.npz")["skora"].astype(float)  # bald skin of the scan, found under its paper wig


def cast(o, d, tri=ST, far=True, skip=None):
    """Distance along each ray to the scanned skin. Returns distance and triangle."""
    a = tri[:, 0]
    e1 = tri[:, 1] - a
    e2 = tri[:, 2] - a
    T = np.full(len(o), np.nan)
    I = np.full(len(o), -1)
    B = np.zeros((len(o), 2))
    for s in range(0, len(o), 400):
        O = o[s : s + 400, None]
        D = d[s : s + 400, None]
        p = np.cross(D, e2[None])
        det = (e1 * p).sum(-1)
        inv = 1 / np.where(np.abs(det) < 1e-12, 1e-12, det)
        q = O - a
        u = (q * p).sum(-1) * inv
        r = np.cross(q, e1[None])
        v = (D * r).sum(-1) * inv
        t = (e2 * r).sum(-1) * inv
        ok = (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 1.0)
        if skip is not None:
            ok &= ~skip[None]
        t = np.where(ok, t, -np.inf if far else np.inf)
        k = t.argmax(1) if far else t.argmin(1)
        j = np.arange(len(k))
        g = np.isfinite(t[j, k])
        T[s : s + 400][g] = t[j, k][g]
        I[s : s + 400][g] = k[g]
        B[s : s + 400] = np.stack([u[j, k], v[j, k]], 1)
    return T, I, B


OVAL = max(loops_of(F), key=len)
pt = V[OVAL]
cen = pt.mean(0)
th = np.arctan2(pt[:, 0] - cen[0], pt[:, 2] - cen[2])
o0 = np.argmin(np.abs(th))
OVAL = np.roll(OVAL, -o0)
if V[OVAL[5], 0] < 0:
    OVAL = np.roll(OVAL[::-1], 1)
OVAL = np.array(OVAL)
M = len(OVAL)
K = 56
C0 = np.array([0, 14.0, 1624.0])
C1 = np.array([0, 43.0, 1462.0])


def rays():
    pt = V[OVAL]
    d0 = pt - C0
    d0 /= np.linalg.norm(d0, axis=1, keepdims=True)
    th = np.arctan2(pt[:, 0] - cen[0], pt[:, 2] - cen[2])
    phi = np.pi - np.abs(th)
    sg = np.sign(np.where(np.abs(pt[:, 0]) < 1e-3, 1e-3, pt[:, 0]))
    ep = np.radians(np.interp(np.degrees(phi), (0, 60, 110, 180), (-34, -8, 12, 26)))
    e = np.stack([np.sin(phi) * sg, -np.cos(phi), np.tan(ep)], 1)
    e /= np.linalg.norm(e, axis=1, keepdims=True)
    om = np.arccos(np.clip((d0 * e).sum(1), -1, 1))[:, None]
    g = np.linspace(0, 1, K + 1)
    D = np.stack([(np.sin((1 - t) * om) * d0 + np.sin(t * om) * e) / np.sin(om) for t in g], 1)
    C = np.stack([C0 + (C1 - C0) * (0.45 * t + 0.55 * t * t * (3 - 2 * t)) for t in g])
    return C, D


def build():
    C, D = rays()
    o = np.repeat(C[None], M, 0).reshape(-1, 3)
    d = D.reshape(-1, 3)
    ct = ST.mean(1)
    ear = (np.abs(ct[:, 0]) > 71) & (ct[:, 1] > 18) & (ct[:, 1] < 92) & (ct[:, 2] > 1560) & (ct[:, 2] < 1650)
    T, I, B = cast(o, d, far=True, skip=ear)
    T = T.reshape(M, K + 1)
    ok = np.isfinite(T)
    return C, D, T, ok


def fill(T, ok):
    """Smooth completion under the ears and below the collar."""
    M_, N = T.shape
    from scipy.sparse import diags
    from scipy.sparse.linalg import spsolve

    T = T.copy()
    for i in range(M_):  # the neck keeps its last radius under the shirt
        g = np.nonzero(ok[i])[0]
        last = g.max()
        T[i, last + 1 :] = np.nan
        if last < N - 1 and T[i, last] <= 200:
            T[i, -1] = np.clip(T[i, max(0, last - 1)], 46, 66)
    known = np.isfinite(T)
    known &= np.roll(known, 1, 0) & np.roll(known, -1, 0) | (np.arange(N) == N - 1)
    n = M_ * N
    ix = np.arange(n).reshape(M_, N)
    R = []
    C_ = []
    V_ = []

    def add(r, c, v):
        R.append(r.ravel())
        C_.append(c.ravel())
        V_.append(np.full(r.size, float(v)))

    c = ix
    add(c, c, -2)
    add(c, np.roll(ix, 1, 0), 1)
    add(c, np.roll(ix, -1, 0), 1)
    A1 = coo_matrix((np.concatenate(V_), (np.concatenate(R), np.concatenate(C_))), shape=(n, n)).tocsr()
    R, C_, V_ = [], [], []
    c = ix[:, 1:-1]
    for q, v in ((c, -2), (ix[:, :-2], 1), (ix[:, 2:], 1)):
        R.append(c.ravel())
        C_.append(q.ravel())
        V_.append(np.full(c.size, float(v)))
    A2 = coo_matrix((np.concatenate(V_), (np.concatenate(R), np.concatenate(C_))), shape=(n, n)).tocsr()
    w = np.where(known, 1.0, 0.0).ravel()
    W = diags(w)
    Q = A1.T @ A1 + A2.T @ A2
    return spsolve((W + 3.0 * Q + 1e-9 * identity(n)).tocsc(), w * np.nan_to_num(T).ravel()).reshape(M_, N)


def settle(V, reach=34.0):
    """The border of the photo face leans onto the scanned cheeks, temples and jaw."""
    from scipy.spatial import cKDTree

    near = cKDTree(V[OVAL]).query(V)[0]
    g = np.nonzero(near < reach)[0]
    d = V[g] - C0
    r = np.linalg.norm(d, axis=1)
    T, _, _ = cast(np.repeat(C0[None], len(g), 0), d / r[:, None])
    s = np.clip(1 - near[g] / reach, 0, 1)
    s = s * s * (3 - 2 * s)
    ok = np.isfinite(T) & (np.abs(T - r) < 16)
    e, _, _ = edges_of(F)
    val = np.zeros(len(V))
    val[g[ok]] = ((T - r) * s)[ok]
    known = np.ones(len(V), bool)
    known[g[~ok]] = False
    A = coo_matrix(
        (np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(len(V),) * 2
    ).tocsr()
    dg = np.asarray(A.sum(1)).ravel()
    for k in range(60):
        m = (A @ val) / dg
        val = np.where(known, val + 0.5 * (m - val) * (near < reach) * (k < 12), m)
    out = V.copy()
    u = V - C0
    u /= np.linalg.norm(u, axis=1, keepdims=True)
    return out + u * val[:, None]


def rings(V):
    C, D, T, ok = build()
    T = fill(T, ok)
    base = np.linalg.norm(V[OVAL] - C[0], axis=1)
    t = np.linspace(0, 1, K + 1)
    f = np.clip(1 - t / 0.25, 0, 1)
    f = f * f * (3 - 2 * f)
    T = T + (base - T[:, 0])[:, None] * f
    return C[None] + D * T[..., None]


def assemble():
    V = settle(globals()["V"])
    G = rings(V)
    n = len(V)
    X = np.concatenate([V, G[:, 1:].transpose(1, 0, 2).reshape(-1, 3)])
    ids = np.concatenate([OVAL[None], n + np.arange(K * M).reshape(K, M)])
    a = ids[:-1]
    b = ids[1:]
    q = np.stack([a, np.roll(a, -1, 1), np.roll(b, -1, 1), b], -1).reshape(-1, 4)
    FF = np.concatenate([F, q[:, [0, 1, 2]], q[:, [0, 2, 3]]])
    return X, FF, ids


def fair(X, FF, ids, rows=24, it=1, inside=17.0):
    """Take the crease out of the seam around the face."""
    from scipy.sparse import diags
    from scipy.sparse.linalg import spsolve

    n = len(X)
    e, _, _ = edges_of(FF)
    l = 1 / np.maximum(np.linalg.norm(X[e[:, 0]] - X[e[:, 1]], axis=1), 0.3)
    A = coo_matrix((np.r_[l, l], (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(n, n)).tocsr()
    d = np.asarray(A.sum(1)).ravel()
    L = identity(n) - diags(1 / d) @ A
    from scipy.spatial import cKDTree

    w = np.full(n, 1e3)
    near = cKDTree(X[ids[0]]).query(X[: len(V)])[0]
    g = near < inside
    w[: len(V)][g] = 0.002 + 0.9 * (near[g] / inside) ** 5
    for r in range(1, rows):
        w[ids[r]] = 0.0012 + 0.06 * (r / rows) ** 3
    Y = X
    for _ in range(it):
        Y = spsolve((diags(w) + 4.0 * (L.T @ L)).tocsc(), w[:, None] * X)
    return Y
