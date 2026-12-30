"""Portrait landmarks in millimetres. Front = -Y, up = Z, his left = +X.
Punkty.json holds the 478 points that MediaPipe Face Landmarker found on Portret.png, and its triangles.
"""

import json
import tempfile
from pathlib import Path
import numpy as np
from podzial import *

SOURCE = Path(__file__).resolve().parents[2] / "Meshy" / "MarianV2"
OUT = Path(__file__).resolve().parents[3] / "Horror" / "Assets" / "Resources" / "Marian"
WORK = Path(tempfile.gettempdir()) / "marian_glowa"
PX = 6.3
EYE_Z = 1631.0
ROLL = np.radians(1.95)
T = json.loads((SOURCE / "Punkty.json").read_text())
lm = np.array(T["punkty"], float)
tri = np.array(T["trojkaty"])


def orient(tri, ref):
    from collections import defaultdict

    ed = defaultdict(list)
    for t, (a, b, c) in enumerate(tri):
        for x, y in ((a, b), (b, c), (c, a)):
            ed[min(x, y), max(x, y)].append((t, x < y))
    s = np.zeros(len(tri), int)
    s[0] = 1
    todo = [0]
    adj = defaultdict(list)
    for v in ed.values():
        if len(v) == 2:
            (t, p), (u, q) = v
            adj[t].append((u, p == q))
            adj[u].append((t, p == q))
    while todo:
        t = todo.pop()
        for u, flip in adj[t]:
            if not s[u]:
                s[u] = -s[t] if flip else s[t]
                todo.append(u)
    assert (s != 0).all()
    out = tri.copy()
    out[s < 0] = out[s < 0][:, ::-1]
    p = ref[out]
    n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]).sum(0)
    return out if n[1] < 0 else out[:, ::-1]


c = np.array([(lm[468, 0] + lm[473, 0]) / 2, (lm[468, 1] + lm[473, 1]) / 2])
R = np.array([[np.cos(ROLL), -np.sin(ROLL)], [np.sin(ROLL), np.cos(ROLL)]])


def to_mm(px, depth=0.0):
    q = (np.asarray(px)[..., :2] - c) @ R.T / PX
    return np.stack([q[..., 0], np.broadcast_to(depth, q[..., 0].shape), EYE_Z - q[..., 1]], -1)


def to_px(p):
    q = np.stack([p[..., 0], EYE_Z - p[..., 2]], -1) * PX
    return q @ R + c


P = to_mm(lm, lm[:, 2] / PX)
mid = [10, 151, 9, 8, 168, 6, 197, 195, 5, 4, 1, 2, 164, 0, 17, 18, 200, 199, 175, 152]
P[:, 0] -= P[mid, 0].mean()
X0 = P[mid, 0]
tri = orient(tri, P[:468])
