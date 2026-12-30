"""All parts of the head with their 21 movements."""

from wlosy import *
from wstawki import *
from scipy.sparse import diags
from scipy.sparse.linalg import splu

NAMES = [
    "Open",
    "Close",
    "Round",
    "Wide",
    "Teeth",
    "JawForward",
    "Frown",
    "BrowUp",
    "Cheek",
    "Fear",
    "Monster",
    "SmileL",
    "BlinkL",
    "SmileR",
    "BlinkR",
    "Pupil",
    "LookLeft",
    "LookRight",
    "LookUp",
    "LookDown",
    "Tongue",
]
JAW = np.array([0, 8.0, 1604.0])


def swing(p, deg):
    """Rotation of the jaw around the joints in front of the ears."""
    a = np.radians(deg)
    q = p - JAW
    y = q[..., 1] * np.cos(a) - q[..., 2] * np.sin(a)
    z = q[..., 1] * np.sin(a) + q[..., 2] * np.cos(a)
    return np.stack([q[..., 0], y, z], -1) + JAW - p


def rbf(p, c, s):
    return np.exp(-(((p - np.asarray(c)) / np.asarray(s)) ** 2).sum(-1))


class Face:
    def __init__(s, X, FF, ids, ee, m):
        s.X, s.FF, s.ids, s.ee, s.m = X, FF, ids, ee, m
        n = len(X)
        e, _, _ = edges_of(FF)
        l = 1 / np.maximum(np.linalg.norm(X[e[:, 0]] - X[e[:, 1]], axis=1), 0.25)
        A = coo_matrix((np.r_[l, l], (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(n, n)).tocsr()
        s.Lp = diags(np.asarray(A.sum(1)).ravel()) - A
        s.dg = np.asarray(A.sum(1)).ravel()
        s.A = A
        s.up, s.lo = m.loop[m.up], m.loop[m.lo]
        x = X[m.loop][:, 0]
        s.xc = 0.5 * (x.min() + x.max())
        s.hw = 0.5 * (x.max() - x.min())
        s.n = n
        below = X[:, 2] < m.line(X[:, 0])
        s.below = below
        s.w = s.jaw()

    def spread(s, ix, val, hold, stiff=None):
        """Harmonic interpolation: given values on some points, nothing on the held ones."""
        n = s.n
        v = np.zeros((n,) + np.shape(val)[1:])
        v[ix] = val
        fix = hold.copy()
        fix[ix] = True
        free = ~fix
        L = s.Lp.tocsc()
        M_ = L[free][:, free]
        b = -(L[free][:, fix] @ v[fix])
        out = v
        out[free] = splu(M_.tocsc()).solve(b.reshape(free.sum(), -1)).reshape((free.sum(),) + v.shape[1:])
        return out

    def smooth(s, v, k, mask=None):
        for _ in range(k):
            q = (s.A @ v) / (s.dg[:, None] if v.ndim > 1 else s.dg)
            v = (
                0.5 * v + 0.5 * q
                if mask is None
                else np.where(mask[:, None] if v.ndim > 1 else mask, 0.5 * v + 0.5 * q, v)
            )
        return v

    def arc(s, x):
        return np.sqrt(np.clip(1 - ((x - s.xc) / s.hw) ** 2, 0, 1))

    def jaw(s):
        X = s.X
        x, y, z = X.T
        a = s.arc(X[s.m.loop][:, 0])
        val = np.where(s.m.top, 0.46 * (1 - a) ** 1.2, 0.46 + 0.54 * np.minimum(1, a * 1.12) ** 0.8)
        hold = (z > 1592) & (y < 30) | (y > 18) | (z < 1497)
        one = (z < 1549) & (z > 1522) & (np.abs(x) < 30) & (y < -45)
        ix = np.r_[s.m.loop, np.nonzero(one & ~np.isin(np.arange(s.n), s.m.loop))[0]]
        v = np.r_[val, np.ones(len(ix) - len(val))]
        w = s.spread(ix, v, hold)
        free = ~np.isin(np.arange(s.n), s.m.loop)
        return s.smooth(w, 14, free)

    def feat(s, c, sd, side=0):
        X = s.X
        p = X.copy()
        q = np.zeros(s.n)
        for k in ((1, -1) if not side else (side,)):
            q = np.maximum(q, rbf(p, (c[0] * k, c[1], c[2]), sd))
        return q * (X[:, 1] < 5)

    def lips(s, up, lo, reach=17.0, extra=None):
        """Moves of the lip contour spread over the skin around the mouth."""
        X = s.X
        l = s.m.loop
        d = np.where(s.m.top[:, None], up, lo)
        c = X[l]
        near = cKDTree(c).query(X)[0]
        hold = near > reach
        v = s.spread(l, d, hold)
        fall = np.clip(1 - near / reach, 0, 1)[:, None] ** 0.35
        v = v * fall
        free = ~np.isin(np.arange(s.n), l)
        return s.smooth(v, 4, free)

    def make(s):
        X, m = s.X, s.m
        n = s.n
        l = m.loop
        cx = X[l][:, 0]
        a = s.arc(cx)[:, None]
        sg = np.sign(cx - s.xc)[:, None]
        corner = (1 - a) ** 1.0
        D = {k: np.zeros((n, 3)) for k in NAMES}
        ex, ey, ez = np.eye(3)
        w = s.w[:, None]
        x = X[:, 0]
        sx = np.tanh(x / 8.0)[:, None]
        D["Open"] = swing(X, 8.4) * w + s.lips(
            ez * 1.0 * a - sg * ex * 1.5 * corner, -sg * ex * 1.5 * corner + ey * 0.0, 20.0
        )
        D["Close"] = (
            s.lips(ey * 1.5 - ez * 0.55 * a, ey * 1.7 + ez * 0.55 * a, 11.0)
            + ez * 0.9 * s.feat((0, -66, 1541), (24, 30, 12))[:, None]
        )
        D["Round"] = swing(X, 3.6) * w + s.lips(
            -ex * 0.26 * (cx - s.xc)[:, None] - ey * (4.6 * a + 1.2) + ez * 1.5 * a,
            -ex * 0.26 * (cx - s.xc)[:, None] - ey * (5.0 * a + 1.2) - ez * 1.0 * a,
            24.0,
        )
        D["Wide"] = swing(X, 1.3) * w + s.lips(
            sg * ex * (4.2 * corner + 0.8) + ey * 1.6 * corner + ez * (0.9 * a + 0.6 * corner),
            sg * ex * (4.2 * corner + 0.8) + ey * 1.6 * corner + ez * (-1.2 * a + 0.6 * corner),
            26.0,
        )
        D["Teeth"] = (
            s.lips(ez * 2.0 * a - ey * 0.5 * a, -ez * 2.4 * a - ey * 0.6 * a + ez * 0.3 * corner, 16.0)
            + swing(X, 0.7) * w
        )
        D["JawForward"] = (-ey * 4.6 - ez * 0.5) * w
        br = lambda c, sd: s.feat(c, sd)[:, None]
        inner, outer = br((17, -66, 1651), (12, 30, 11)), br((40, -58, 1656), (15, 30, 11))
        mid = br((0, -68, 1660), (26, 34, 17))
        fore = br((0, -60, 1682), (60, 40, 17))
        D["Frown"] = (
            inner * (-ez * 4.4 - ey * 1.5 - sx * ex * 3.4)
            + outer * (-ez * 2.2 - ey * 0.6)
            + br((0, -68, 1642), (12, 30, 12)) * (-ey * 0.6 - ez * 1.2)
        )
        D["BrowUp"] = (
            (np.maximum(inner, outer) * 5.6 + mid * 2.2 + fore * 2.6) * ez
            + np.maximum(inner, outer) * ey * 0.4
            + br((30, -52, 1640), (17, 30, 7)) * ez * 1.3
        )
        chk = br((41, -50, 1602), (19, 30, 15))
        D["Cheek"] = chk * (ez * 3.6 - ey * 2.6 + sx * ex * 1.2) + br((31, -52, 1619), (18, 30, 7)) * ez * 1.7
        for sd, k in ((1, "L"), (-1, "R")):
            half = smooth(-7, 9, (x - s.xc) * sd)[:, None]
            mine = np.clip((cx - s.xc) * sd / s.hw, -0.25, 1)[:, None]
            q = np.clip(mine, 0, 1) ** 1.35
            pull = sd * ex * 5.2 * q + ez * (5.6 * q - 0.5 * (1 - np.abs(mine))) + ey * 2.2 * q
            D["Smile" + k] = (
                s.lips(pull, pull, 27.0)
                + s.feat((41, -50, 1604), (18, 30, 15), sd)[:, None] * (ez * 3.4 - ey * 3.1 + sd * ex * 1.8)
                + s.feat((36, -56, 1580), (8, 30, 13), sd)[:, None] * (ey * 0.8 + sd * ex * 1.4)
                + s.feat((31, -52, 1619), (18, 30, 7), sd)[:, None] * ez * 1.1
            ) * half
        D["Fear"] = (
            (inner * 7.0 + outer * 3.6 + fore * 2.2 + mid * 3.0) * ez
            + s.lips(
                sg * ex * 2.4 * corner - ez * 2.6 * corner + ez * 0.5 * a,
                sg * ex * 2.4 * corner - ez * 2.6 * corner,
                24.0,
            )
            + swing(X, 2.4) * w
        )
        hollow = br((47, -44, 1586), (17, 34, 20))
        temple = br((62, -34, 1652), (14, 34, 20))
        sock = br((31, -52, 1631), (21, 30, 15))
        chin = br((0, -64, 1531), (27, 32, 17))
        ridge = np.maximum(inner, outer)
        D["Monster"] = (
            swing(X, 11.0) * w
            + (-ey * 5.0 - ez * 6.0) * w
            + hollow * (ey * 9.0 - sx * ex * 6.0)
            + temple * (-sx * ex * 6.0 + ey * 2.0)
            + ridge * (-ey * 3.4 - ez * 2.6 - sx * ex * 1.4)
            + chin * (-ez * 7 - ey * 2.5 - ex * 0.24 * x[:, None])
            + br((30, -60, 1612), (12, 30, 8)) * (-ey * 2.2 + ez * 1.0)
            + s.lips(
                sg * ex * 7.0 * corner + ez * (5.0 * corner + 1.5 * a) + ey * 2.0 * corner,
                sg * ex * 7.0 * corner + ez * 5.0 * corner,
                30.0,
            )
        )
        for E in s.ee:
            s.eye(E, D)
        s.D = D
        return D

    def lid(s, E, travel_up, travel_lo, reach_up=15.5, reach_lo=9.0):
        """Lid motion on the ball. Travel is a height change for every point of the contour."""
        X = s.X
        l = E.loop
        p = X[l]
        f = E.line(X)
        up = np.zeros(len(l), bool)
        up[E.upper[1:-1]] = True
        dz = np.where(up, travel_up(p, f), travel_lo(p, f))
        near = np.full(s.n, 99.0)
        d_, i_ = cKDTree(p[:, [0, 2]]).query(X[:, [0, 2]])
        face = (X[:, 1] < -20) & (np.arange(s.n) < len(V))
        near[face] = d_[face]
        above = X[:, 2] > f(X[:, 0])[0]
        reach = np.where(above, reach_up, reach_lo)
        hold = near > reach
        hold[l] = False
        z = s.spread(l, dz, hold)
        z = s.smooth(z, 3, ~hold & ~np.isin(np.arange(s.n), l))
        return z, near

    def press(s, E, dz, near, lift):
        """New depth: the moving skin stays wrapped around the ball."""
        X = s.X
        z = X[:, 2] + dz
        y0 = X[:, 1]
        g = near < 14
        dy = np.zeros(s.n)
        lay = E.y(X[:, 0], z) - lift - 0.10 * np.minimum(near, 9)
        own = y0 + 0.12 * np.abs(dz)
        k = np.clip(1 - near / 8.0, 0, 1)
        k = k * k * (3 - 2 * k)
        y = np.minimum(own, lay) * (1 - k) + lay * k
        act = np.abs(dz) > 1e-4
        dy[g & act] = (y - y0)[g & act]
        q = np.clip(np.abs(dz) / 1.2, 0, 1)
        return s.smooth(dy * q, 2, g & ~np.isin(np.arange(s.n), E.loop))

    def eye(s, E, D):
        f = E.line(s.X)
        L = "L" if E.sign > 0 else "R"
        ez = np.array([0, 0, 1.0])

        def add(key, tu, tl, lift=1.45, **k):
            dz, near = s.lid(E, tu, tl, **k)
            dy = s.press(E, dz, near, lift)
            D[key][:, 2] += dz
            D[key][:, 1] += dy

        add("Blink" + L, lambda p, f: f(p[:, 0])[0] - 0.10 - p[:, 2], lambda p, f: f(p[:, 0])[0] - 0.02 - p[:, 2])
        bump = lambda p: np.clip(1 - ((p[:, 0] - E.cx) / 13.5) ** 2, 0, 1)
        add("LookDown", lambda p, f: -2.5 * bump(p), lambda p, f: -0.7 * bump(p), lift=1.35, reach_up=11.0)
        add("LookUp", lambda p, f: 1.35 * bump(p), lambda p, f: 0.35 * bump(p), lift=1.35, reach_up=9.0)
        add("Fear", lambda p, f: 1.9 * bump(p), lambda p, f: -0.5 * bump(p), lift=1.35, reach_up=10.0)
        add(
            "Monster",
            lambda p, f: 2.6 * bump(p),
            lambda p, f: -3.0 * bump(p),
            lift=1.35,
            reach_up=12.0,
            reach_lo=12.0,
        )


def eye_shapes(E, b, pol):
    """The iris slides over the ball. Its rim and the hidden white stay put."""
    r = np.hypot(*pol.T)
    D = {}
    fol = np.clip((16.2 - r) / 7.5, 0, 1)
    fol = fol * fol * (3 - 2 * fol)
    dip = 0.55 * np.clip(1 - (r / 6.2) ** 2, 0, 1)
    for k, (hx, hz) in dict(LookLeft=(5.2, 0), LookRight=(-5.2, 0), LookUp=(0, 3.6), LookDown=(0, -3.9)).items():
        x, z = b[:, 0] + hx * fol, b[:, 2] + hz * fol
        D[k] = np.stack([x - b[:, 0], E.y(x, z) - dip - b[:, 1], z - b[:, 2]], 1)
    f = 0.72 * np.interp(r, [0, 1.9, 2.2, 5.2, 5.6], [1, 1, 0.95, 0.05, 0])
    x, z = b[:, 0] + (b[:, 0] - E.cx) * f, b[:, 2] + (b[:, 2] - E.cz) * f
    D["Pupil"] = np.stack([x - b[:, 0], E.y(x, z) - dip - b[:, 1], z - b[:, 2]], 1)
    return D


def follow(D, idx):
    return {k: v[idx] for k, v in D.items()}


def build_all(seed=7):
    """Every piece with positions, normals, uv, colour, material and its 21 movements."""
    X, FF, ids, ee, m, uv = head()
    fc = Face(X, FF, ids, ee, m)
    D = fc.make()
    P_ = []
    zero = lambda k: {n: np.zeros((k, 3)) for n in NAMES}

    def add(name, mat, X_, F_, UV_, D_, N_=None, C_=None, tag=None):
        P_.append(
            dict(
                name=name,
                mat=mat,
                X=X_,
                F=F_,
                UV=UV_,
                D={**zero(len(X_)), **D_},
                N=N_,
                C=np.ones(len(X_)) if C_ is None else C_,
                tag=tag,
            )
        )

    # skin with the rims of the lids welded to it
    XX, UU, DD, FFs = [X], [uv], [D], [FF]
    o = len(X)
    for E in ee:
        q, f, rid = rims(X, E, o)
        d = follow(D, np.tile(E.loop, 4))
        base = X[E.loop]
        for k in ("BlinkL", "BlinkR", "LookUp", "LookDown", "Fear", "Monster"):
            t = np.tile(base, (4, 1))
            dz = d[k][:, 2]
            z = q[:, 2] + dz
            lift = E.y(q[:, 0], q[:, 2]) - q[:, 1]
            ny = E.y(q[:, 0], z) - lift
            d[k] = np.where((np.abs(dz) > 1e-6)[:, None], np.stack([d[k][:, 0], ny - q[:, 1], dz], 1), d[k])
        c_ = uv[E.loop].mean(0)
        w_ = uv[E.loop] - c_
        w_ /= np.linalg.norm(w_, axis=1, keepdims=True)
        XX.append(q)
        UU.append(np.concatenate([uv[E.loop] + w_ * k_ / N for k_ in (1.0, 2.2, 3.6, 5.2)]))
        DD.append(d)
        FFs.append(f)
        o += len(q)
    add(
        "skora",
        "skin",
        np.concatenate(XX),
        np.concatenate(FFs),
        np.concatenate(UU),
        {k: np.concatenate([d[k] for d in DD]) for k in NAMES},
    )
    for E in ee:
        # the upper lid shades the ball under it, the corners are darker than the middle
        b, bf, pol = ball(E)
        _, up_, lo_ = E.line(X)(b[:, 0])
        sh = (
            (0.50 + 0.50 * smooth(-0.4, 4.2, up_ - b[:, 2]))
            * (0.82 + 0.18 * smooth(-0.2, 1.6, b[:, 2] - lo_))
            * (1 - 0.22 * smooth(7.0, 13.0, np.abs(pol[:, 0])))
        )
        add("oko" + ("L" if E.sign > 0 else "R"), "ins", b, bf, uv_eye(E, pol), eye_shapes(E, b, pol), C_=sh, tag=E)
    q, f, rid = lining(X, m, 0)
    n = len(m.loop)
    k = len(rid) - 1
    f = np.where(f >= 0, f, f)
    base = X[m.loop]
    Xl = np.vstack([base, q])
    f2 = lining(X, m, n)[1]
    mp = np.full(len(X) + len(q) + n, -1)
    f2 = f2.copy()
    inv = {v: i for i, v in enumerate(m.loop)}
    mask = ~((f2 >= n) & (f2 < n + len(q)))
    # contour ids came as skin ids: rebuild the faces from the ring order instead
    R = [np.arange(n) + r * n for r in range(k + 1)]
    f3 = []
    for a, b_ in zip(R, R[1:]):
        f3 += [np.stack([a, b_, np.roll(b_, -1)], 1), np.stack([a, np.roll(b_, -1), np.roll(a, -1)], 1)]
    c = n * (k + 1)
    a = R[-1]
    f3.append(np.stack([a, np.full(n, c), np.roll(a, -1)], 1))
    f3 = np.concatenate(f3)
    t = np.r_[np.repeat(np.arange(k + 1) / (k + 0.3), n), 1.0]
    low = np.r_[np.tile(~m.top, k + 1), False]
    ang = np.r_[np.tile(np.arange(n) / n, k + 1), 0.5]
    w = np.r_[np.repeat(np.minimum(1, np.arange(k + 1) / 3.0), n), 1.0]
    wj = np.where(low, 1.0, 0.0) * np.r_[np.tile(np.sqrt(fc.arc(base[:, 0])), k + 1), 0]
    back = np.r_[np.repeat(np.interp(np.arange(k + 1), [0, 4, k], [1, 1, 0.35]), n), 0.3]
    dl = {}
    rigid = dict(
        Open=swing(Xl, 8.4),
        Round=swing(Xl, 3.6),
        Wide=swing(Xl, 1.3),
        Teeth=swing(Xl, 0.7),
        Fear=swing(Xl, 2.4),
        JawForward=np.tile([0, -4.6, -0.5], (len(Xl), 1)),
        Monster=swing(Xl, 11.0) + [0, -5.0, -6.0],
    )
    for s in NAMES:
        cd = np.vstack([np.tile(D[s][m.loop], (k + 1, 1)), [[0, 0, 0]]])
        r = rigid.get(s, np.zeros((len(Xl), 3))) * (wj * back)[:, None]
        dl[s] = cd * (1 - w)[:, None] + r * w[:, None]
    add("jama", "ins", Xl, f3, uv_box(ang, t, 0, 256), dl)
    for up in (True, False):
        tv, tf, tt = teeth(m, up)
        gum = tt[:, 2] > 8
        u = (tt[:, 1] - 0.88) / 0.16
        UVt = np.where(
            gum[:, None],
            uv_box(np.clip((tv[:, 0] + 31) / 62, 0, 1), tt[:, 3], 256, 0),
            uv_box(
                np.clip(u * 0.76 + 0.08 + 0.02 * tt[:, 2] + 0.045 * tt[:, 3], 0, 1), np.clip(tt[:, 0], 0, 1), 0, 0
            ),
        )
        d = {}
        rg = lambda p, a: swing(p, a)
        if not up:
            d = dict(
                Open=rg(tv, 8.4),
                Round=rg(tv, 3.6),
                Wide=rg(tv, 1.3),
                Teeth=rg(tv, 0.7),
                Fear=rg(tv, 2.4),
                JawForward=np.tile([0, -4.6, -0.5], (len(tv), 1)),
                Monster=rg(tv, 11.0) + [0, -5.0, -6.0],
            )
        else:
            d = dict(Monster=np.tile([0, -1.5, -1.0], (len(tv), 1)))
        can = tt[:, 2] == 2
        sg = 1 if up else -1
        tip = np.clip(1 - tt[:, 0] / 0.55, 0, 1) * can  # canines grow into fangs
        ctr = tv.copy()
        for sd in (1, -1):
            z_ = can & (np.sign(tv[:, 0]) == sd)
            ctr[z_] = tv[z_].mean(0)
        fang = np.zeros_like(tv)
        fang[:, :2] = (ctr - tv)[:, :2] * 0.86 * tip[:, None] ** 1.0
        fang[:, 2] = -sg * (9.5 if up else 7.5) * tip**1.4
        d["Monster"] = d["Monster"] + fang
        add(
            "zebyG" if up else "zebyD",
            "ins",
            tv,
            tf,
            UVt,
            d,
            C_=np.where(gum, 0.8, 1.0) * np.interp(np.abs(tv[:, 0]), [0, 12, 26], [1, 0.88, 0.5]),
        )
    tv, tf = tongue(m)
    tw = smooth(-20, -52, tv[:, 1])[:, None]
    d = dict(
        Open=swing(tv, 8.4) * 0.86,
        Round=swing(tv, 3.6) * 0.8,
        Wide=swing(tv, 1.3),
        Teeth=swing(tv, 0.7),
        Fear=swing(tv, 2.4) * 0.8,
        JawForward=np.tile([0, -4.0, 0], (len(tv), 1)),
        Monster=swing(tv, 11.0) * 0.95 + [0, -4.0, -6.0],
        Tongue=tw * np.array([0, -4.5, 6.5]),
    )
    an = np.arctan2(tv[:, 2] - (m.line(0) - 7.6), tv[:, 0])
    add(
        "jezyk",
        "ins",
        tv,
        tf,
        uv_box(np.clip((tv[:, 0] + 16) / 32, 0, 1), np.clip((tv[:, 1] + 56) / 48, 0, 1), 256, 256),
        d,
        C_=np.interp(tv[:, 1], [-55, -30, -8], [0.95, 0.7, 0.25]),
    )
    for s in (1, -1):
        q, f = ear(s)
        sq = N - 226 - 6 if s > 0 else 6
        a_, b_ = (q[:, 1] - 12) / 46.0, (q[:, 2] - 1568) / 72.0
        add(
            "ucho" + ("L" if s > 0 else "R"),
            "skin",
            q,
            f,
            np.column_stack(
                [
                    (sq + 226 * np.clip(0.06 + 0.88 * (a_ if s < 0 else a_), 0, 1)) / N,
                    1 - (N - 6 - 226 * np.clip(0.04 + 0.9 * b_, 0, 1)) / N,
                ]
            ),
            {},
        )
    h = scalp_hair(X, FF, seed)
    add("wlosy", "hair", h["X"], h["F"], h["UV"], {}, h["N"], h["C"])
    h = moustache(X, m)
    top = np.nonzero(~fc.below & (np.arange(len(X)) < len(V)) & (X[:, 1] < -30) & (X[:, 2] < 1592))[0]
    q = h["X"].copy()
    q[:, 2] = np.maximum(q[:, 2], m.line(q[:, 0]) + 2.0)
    idx = top[cKDTree(X[top][:, [0, 2]]).query(q[:, [0, 2]], k=5)[1]]
    dm = {k: D[k][idx].mean(1) for k in NAMES}
    add("wasy", "hair", h["X"], h["F"], h["UV"], dm, h["N"], h["C"])
    h = lashes(X, ee)
    d = {k: [] for k in NAMES}
    for E in ee:
        up = E.loop[E.upper]
        for k in NAMES:
            d[k].append(np.tile(D[k][up], (3, 1)))
    d = {k: np.concatenate(v) for k, v in d.items()}
    t = np.concatenate([np.repeat([0, 0.5, 1.0], len(E.upper)) for E in ee])
    for k in ("BlinkL", "BlinkR"):
        on = np.abs(d[k][:, 2]) > 0.4
        d[k][on, 2] -= 3.6 * t[on]
        d[k][on, 1] += 0.8 * t[on]
    add("rzesy", "hair", h["X"], h["F"], h["UV"], d, h["N"], h["C"])
    return P_, fc
