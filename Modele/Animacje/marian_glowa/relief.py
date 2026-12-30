"""Normal map and smoothness for the skin, both read from the finished colour."""

from skora import *


def relief(col, w, hm, at):
    lum = col @ np.array([0.11, 0.59, 0.30], np.float32)
    fine = lum - g(lum, 3.2)
    mid = g(lum, 1.6) - g(lum, 11.0)
    H = 0.55 * np.clip(fine, -26, 26) + 0.95 * np.clip(mid, -30, 16)
    br = np.zeros((N, N), np.float32)
    px, py = at[..., 0].astype(np.float32), at[..., 1].astype(np.float32)
    for cx, cy, rx, ry in ((410, 470, 170, 95), (858, 455, 180, 95)):
        br = np.maximum(br, np.exp(-((((px - cx) / rx) ** 2 + ((py - cy) / ry) ** 2) ** 2)))
    amp = (1 - 0.80 * br) * (1 - 0.75 * hm) * (0.45 + 0.55 * w)
    H *= amp
    H = g(H, 0.7)
    dx = cv2.Sobel(H, cv2.CV_32F, 1, 0, ksize=3) / 8
    dy = cv2.Sobel(H, cv2.CV_32F, 0, 1, ksize=3) / 8
    k = 0.044
    n = np.stack([-dx * k, dy * k, np.ones_like(dx)], -1)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    nm = np.clip((n * 0.5 + 0.5) * 255 + 0.5, 0, 255).astype(np.uint8)
    # gloss: greasy nose and forehead, dull cheeks and scalp hair
    s = np.full((N, N), 0.33, np.float32)
    for cx, cy, rx, ry, a in (
        (640, 760, 95, 100, 0.15),
        (640, 190, 330, 190, 0.10),
        (640, 620, 60, 170, 0.09),
        (640, 985, 150, 26, 0.16),
        (640, 1110, 110, 60, 0.05),
    ):
        s += a * np.exp(-(((px - cx) / rx) ** 2) - ((py - cy) / ry) ** 2)
    s -= 0.10 * hm + 0.12 * br
    s -= np.clip(-fine, 0, 20) * 0.004
    s = np.clip(g(s, 0.8), 0.12, 0.62)
    return nm, (s * 255).astype(np.uint8)
