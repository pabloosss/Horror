"""The face itself: a smooth surface through the landmarks. The photo keeps its place on it."""

from punkty import *

OFF = -58.0
TILT = 0.055


def shear(p):
    p = p.copy()
    p[..., 1] += OFF + TILT * (p[..., 2] - 1600)
    return p


L0 = shear(P[:468])
LV = 2
S, F = levels(tri, 468, LV)
C = fit(S, tri, L0, 0.03)
CUV = fit(S, tri, lm[:468, :2], 0.03)
V = S @ C
UV = S @ CUV
