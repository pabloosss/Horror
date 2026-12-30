"""Skin of the other self: ash, sunken sockets, veins and black tears. Same layout as the living skin."""

from skora import *


def walk(im, x, y, a, L, w, rng, wob=0.22, fork=0.0, fade=True, pull=None):
    """One vein or streak that wanders, thins out and sometimes forks."""
    n = max(3, int(L / 7))
    for i in range(n):
        a += rng.normal(0, wob)
        if pull is not None:
            a += 0.18 * np.sin(pull - a)
        x2, y2 = x + 7 * np.cos(a), y + 7 * np.sin(a)
        k = 1 - i / n if fade else 1.0
        cv2.line(
            im,
            (int(x * 16), int(y * 16)),
            (int(x2 * 16), int(y2 * 16)),
            float(0.35 + 0.65 * k),
            max(1, int(round(w * (0.35 + 0.65 * k)))),
            cv2.LINE_AA,
            shift=4,
        )
        x, y = x2, y2
        if fork and rng.random() < fork:
            walk(
                im,
                x,
                y,
                a + rng.choice([-1, 1]) * rng.uniform(0.4, 0.9),
                L * (1 - i / n) * 0.6,
                w * 0.65,
                rng,
                wob,
                fork * 0.6,
            )


def dark(rgba, at, hm):
    col = rgba[..., :3].astype(np.float32)
    gl = rgba[..., 3].astype(np.float32)
    px, py = at[..., 0].astype(np.float32), at[..., 1].astype(np.float32)
    rng = np.random.default_rng(13)
    lum = col @ np.array([0.11, 0.59, 0.30], np.float32)
    lo = g(lum, 40.0)
    L = np.clip(lo * 0.86 + (lum - lo) * 1.45, 0, 255)
    spot = lambda cx, cy, rx, ry, p=1.0: np.exp(-((((px - cx) / rx) ** 2 + ((py - cy) / ry) ** 2) ** p))
    ash = L[..., None] * np.array([0.62, 0.64, 0.60], np.float32)
    mott = g(rng.normal(0, 1, (N // 8, N // 8)).astype(np.float32), 3.0)
    mott = cv2.resize(mott / mott.std(), (N, N), interpolation=cv2.INTER_CUBIC)
    ash = ash * (1 + 0.07 * mott[..., None] * np.array([0.9, 0.5, 0.2], np.float32))
    sock = np.maximum(spot(452, 592, 128, 98, 1.5), spot(842, 574, 128, 98, 1.5))
    ash = ash * (1 - 0.80 * sock[..., None]) + np.array([20, 14, 24], np.float32) * 0.80 * sock[..., None]
    hollow = np.maximum(spot(330, 850, 95, 150), spot(965, 850, 95, 150))
    ash *= (1 - 0.38 * hollow)[..., None]
    mouth = spot(660, 975, 190, 62, 1.4)
    ash = ash * (1 - 0.66 * mouth[..., None]) + np.array([14, 10, 16], np.float32) * 0.66 * mouth[..., None]
    nose = spot(650, 835, 95, 34)
    ash *= (1 - 0.4 * nose)[..., None]
    v = np.zeros((N, N), np.float32)
    X0, Y0 = SH
    for cx, cy in ((452, 592), (842, 574)):
        for _ in range(26):
            a = rng.uniform(0, 6.28)
            r = rng.uniform(66, 96)
            walk(
                v,
                cx + X0 + r * 1.15 * np.cos(a),
                cy + Y0 + r * 0.85 * np.sin(a),
                a,
                rng.uniform(70, 210),
                rng.uniform(1.6, 3.4),
                rng,
                0.30,
                0.10,
            )
    for x, y, a in (
        (250, 430, -1.2),
        (1040, 430, -1.9),
        (255, 620, 2.6),
        (1050, 620, 0.5),
        (560, 1150, 1.6),
        (760, 1150, 1.5),
        (660, 80, -1.5),
    ):
        for _ in range(5):
            walk(
                v,
                x + X0 + rng.normal(0, 26),
                y + Y0 + rng.normal(0, 26),
                a + rng.normal(0, 0.6),
                rng.uniform(120, 300),
                rng.uniform(1.8, 3.6),
                rng,
                0.26,
                0.09,
            )
    for _ in range(26):
        a = rng.uniform(0, 6.28)
        walk(
            v,
            660 + X0 + 165 * np.cos(a),
            985 + Y0 + 48 * np.sin(a),
            a,
            rng.uniform(40, 130),
            rng.uniform(1.4, 2.8),
            rng,
            0.34,
            0.10,
        )
    soft = g(v, 3.4)
    ash = (
        ash * (1 - 0.55 * np.clip(v * 0.75 + soft * 0.6, 0, 1)[..., None])
        + np.array([44, 22, 26], np.float32) * 0.55 * np.clip(v * 0.75 + soft * 0.6, 0, 1)[..., None]
    )
    tear = np.zeros((N, N), np.float32)
    for cx, cy, s in ((452, 628, 1), (842, 610, -1)):
        for dx, L_, w in ((-34, 250, 9), (-6, 330, 13), (22, 200, 8), (44, 150, 6)):
            walk(tear, cx + X0 + dx, cy + Y0 - 6, 1.57, L_ * rng.uniform(0.85, 1.15), w, rng, 0.10, 0.03, True, 1.57)
    tear = np.clip(g(tear, 1.3), 0, 1)
    ash = ash * (1 - 0.93 * tear[..., None]) + np.array([9, 6, 12], np.float32) * 0.93 * tear[..., None]
    hair = np.clip(hm, 0, 1)[..., None]
    ash = ash * (1 - 0.35 * hair)
    wet = np.clip(gl * 0.72 + 78 * tear + 50 * mouth + 34 * sock, 0, 150)
    return np.clip(np.dstack([ash, wet]), 0, 255).astype(np.uint8)
