"""Ears."""

from powieki import *


def pw(x, xs, ys):
    from scipy.interpolate import PchipInterpolator

    return PchipInterpolator(xs, ys)(x)


NA, NR = 72, 15


def ear(sign):
    """An old man's ear: a bowl, two ridges, a rolled rim and a heavy lobe. Local axes: a backwards, b up, c away from the head."""
    th = np.linspace(0, 2 * np.pi, NA, endpoint=False)  # 0 back, 90 top, 180 front, 270 lobe
    dg = np.degrees(th)
    per = lambda xs, ys: pw(np.where(dg > xs[-1], dg - 360, dg), xs, ys)
    X_ = np.array([-80, -55, -30, 0, 30, 60, 90, 120, 150, 180, 210, 240, 265, 280.0])
    R = np.interp(
        dg,
        [0, 20, 45, 70, 90, 110, 135, 160, 180, 200, 225, 245, 262, 278, 295, 315, 335, 360],
        [20.5, 22.5, 27, 32.5, 34.5, 32.5, 24, 17, 14.5, 14.5, 17.5, 24.5, 30.5, 31, 26.5, 21.5, 19.8, 20.5],
    )
    k = np.array([0.25, 0.5, 0.25])
    for _ in range(6):
        R = np.convolve(np.r_[R[-1], R, R[0]], k, "valid")
    c = np.cos(th)
    s_ = np.sin(th)
    w = lambda m, sd: np.exp(-((((dg - m + 180) % 360 - 180) / sd) ** 2))  # weight around one direction
    helix = np.clip(
        np.interp(dg, [0, 40, 100, 150, 172, 185, 300, 330, 360], [1, 1, 1, 1, 0.75, 0, 0, 0.75, 1]), 0, 1
    )
    lobe = w(272, 34)
    anti = np.interp(dg, [0, 50, 75, 95, 280, 300, 330, 360], [1, 0.95, 0.6, 0, 0, 0.45, 1, 1])
    tragus = w(190, 20)
    antitr = w(300, 16)
    S = np.array([0, 0.10, 0.2, 0.3, 0.4, 0.48, 0.56, 0.64, 0.71, 0.78, 0.85, 0.905, 0.95, 0.985, 1.0])
    front = np.interp(dg, [0, 95, 125, 150, 185, 215, 250, 275, 300, 360], [0, 0, 3.0, 7.5, 9.0, 8.8, 6.5, 2.5, 0, 0])
    V_ = []
    for q in S:
        bowl = -7.5 * np.exp(-((q / 0.30) ** 2)) - 3.2 * np.exp(-(((q - 0.32) / 0.16) ** 2)) * (1 - lobe)
        ridge = 6.4 * np.exp(-(((q - 0.56) / 0.095) ** 2)) * anti
        scap = -1.2 * np.exp(-(((q - 0.77) / 0.08) ** 2)) * helix
        rim = 6.8 * np.exp(-(((q - 0.93) / 0.072) ** 2)) * helix
        lob = 5.5 * np.exp(-(((q - 0.62) / 0.30) ** 2)) * lobe
        tr = 6.8 * np.exp(-(((q - 0.50) / 0.16) ** 2)) * tragus + 3.2 * np.exp(-(((q - 0.42) / 0.10) ** 2)) * antitr
        h = bowl + ridge + scap + rim + lob + tr + 1.8 * q
        h = h - front * np.clip((q - 0.45) / 0.55, 0, 1) ** 1.3  # the front edge melts into the cheek
        V_.append(np.stack([q * R * c, q * R * s_, h], 1))
    # the rim rolls over to the back of the ear
    for grow, drop in ((1.012, -3.2), (0.985, -6.6), (0.90, -9.6), (0.76, -12.0), (0.58, -15.0)):
        h = V_[len(S) - 1][:, 2] + drop * (1 - 0.25 * lobe)
        V_.append(np.stack([grow * R * c, grow * R * s_, h], 1))
    P_ = np.stack(V_)
    n = len(V_)
    f = []
    for i in range(1, n - 1):
        a = i * NA + np.arange(NA)
        b = (i + 1) * NA + np.arange(NA)
        f += [np.stack([a, b, np.roll(b, -1)], 1), np.stack([a, np.roll(b, -1), np.roll(a, -1)], 1)]
    a = NA + np.arange(NA)
    f.append(np.stack([np.zeros(NA, int), a, np.roll(a, -1)], 1))
    f = np.concatenate(f)
    P_ = P_.reshape(-1, 3)
    # place: lean back, flare out, follow the side of the head
    t = np.radians(9.0)
    a, b = P_[:, 0] * np.cos(t) + P_[:, 1] * np.sin(t), -P_[:, 0] * np.sin(t) + P_[:, 1] * np.cos(t)
    fl = np.radians(29.0)
    y = 33.0 + a * np.cos(fl) - P_[:, 2] * np.sin(fl) * 0.9
    x = 76.8 + (a + 14.0) * np.sin(fl) + P_[:, 2] * np.cos(fl) - 0.02 * np.maximum(0, -b) * 1.0
    z = 1603.0 + b
    f = f if sign > 0 else f[:, ::-1]
    return np.column_stack([x * sign, y, z]), f
