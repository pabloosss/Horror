"""Skin of the ears, in the two lower corners of the head texture."""

from skora import *


def paint_ears(col, quil):
    """Ear skin in the two lower corners: redder rims and lobes, a dark bowl."""
    for s in (1, -1):
        q, f = ear(s)
        sq = N - 232 if s > 0 else 6
        a_, b_ = (q[:, 1] - 12) / 46.0, (q[:, 2] - 1568) / 72.0
        P2 = np.column_stack(
            [sq + 226 * np.clip(0.06 + 0.88 * a_, 0, 1), N - 6 - 226 * np.clip(0.04 + 0.9 * b_, 0, 1)]
        )
        nr = normals(q, f)
        front = np.arange(15 * NA)
        keep = (f < 15 * NA).all(1)
        # depth below the rim and curvature from the shape itself
        h = np.abs(q[:, 0])
        e, _, _ = edges_of(f)
        A = coo_matrix(
            (np.ones(2 * len(e)), (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(len(q),) * 2
        ).tocsr()
        dg = np.maximum(np.asarray(A.sum(1)).ravel(), 1)
        m = h.copy()
        for _ in range(60):
            m = 0.4 * m + 0.6 * (A @ m) / dg
        cav = np.clip((m - h) / 4.0, -1, 1)
        vals = np.column_stack([cav, q[:, 1], q[:, 2], nr[:, 0] * s])
        r, hit = raster(P2, f[keep], vals.astype(np.float64), N, 0.05)
        k = hit > 0
        y0, x0 = N - 236, (N - 236 if s > 0 else 0)
        r, k = r[y0 : y0 + 236, x0 : x0 + 236], k[y0 : y0 + 236, x0 : x0 + 236]
        c = r[..., 0]
        low = smooth(1592, 1574, r[..., 2])
        up = smooth(1618, 1634, r[..., 2])
        base = np.array([118, 142, 192], np.float32)
        red = np.array([110, 120, 190], np.float32)
        t = np.clip(0.45 * low + 0.5 * np.clip(-c, 0, 1) + 0.35 * up, 0, 1)[..., None]
        im = base * (1 - t) + red * t
        im = im * (1 - 0.62 * np.clip(c, 0, 1) ** 0.8)[..., None] + quil[300:536, 300:536] * 0.8
        im = cv2.GaussianBlur(im.astype(np.float32), (0, 0), 0.7)
        w = k.astype(np.float32)
        fill = pushpull(im * w[..., None], w)
        reg = col[y0 : y0 + 236, x0 : x0 + 236]
        reg[:] = fill[: reg.shape[0], : reg.shape[1]]
    return col
