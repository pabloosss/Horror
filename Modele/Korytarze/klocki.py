"""Small modelling kit for the hotel landings.

Everything is built in Unity axes: x right, y up, z away from the lift, metres.
A wall part faces -z, exactly like Unity's quad, and `Mesh.add` turns it onto a
wall. A face is outward when cross(b-a, c-a) points at the viewer.
"""
import math
import random
import numpy as np

UP = np.array([0., 1., 0.])
AXES = {"x": np.array([1., 0, 0]), "y": UP, "z": np.array([0, 0, 1.])}
# Direction a wall part looks at -> rotation from its local frame.
FACING = {
    "-z": np.eye(3),
    "+x": np.array([[0, 0, -1.], [0, 1, 0], [1, 0, 0]]),
    "-x": np.array([[0, 0, 1.], [0, 1, 0], [-1, 0, 0]]),
    "+z": np.array([[-1., 0, 0], [0, 1, 0], [0, 0, -1]]),
    "+y": np.array([[1., 0, 0], [0, 0, -1], [0, 1, 0]]),
    "-y": np.array([[1., 0, 0], [0, 0, 1], [0, -1, 0]]),
}


def turn(degrees, axis="y"):
    a = math.radians(degrees)
    c, s = math.cos(a), math.sin(a)
    if axis == "y":
        return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    if axis == "x":
        return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


class Mesh:
    """Polygon soup. One entry per face keeps materials and densities simple."""

    def __init__(self, seed=0):
        self.pts, self.uvs, self.mat, self.glow, self.dens, self.group = [], [], [], [], [], []
        self.rng = random.Random(seed)
        self.groups = 0

    def __len__(self):
        return len(self.pts)

    def new_group(self):
        self.groups += 1
        return self.groups

    def shift(self):
        """Each board starts at its own place in the texture."""
        return (self.rng.random() * 7, self.rng.random() * 7)

    def face(self, pts, mat, grain="y", off=(0., 0.), uv=None, glow=None, dens=1., group=0):
        p = np.asarray(pts, float)
        if uv is None:
            n = np.cross(p[1] - p[0], p[2] - p[0])
            if np.dot(n, n) < 1e-18 and len(p) > 3:
                n = np.cross(p[2] - p[0], p[3] - p[0])
            n = n / (np.linalg.norm(n) + 1e-12)
            t = AXES[grain] if isinstance(grain, str) else np.asarray(grain, float)
            t = t - n * np.dot(t, n)
            if np.linalg.norm(t) < .2:
                t = AXES["x"] if abs(n[0]) < .8 else AXES["z"]
                t = t - n * np.dot(t, n)
            t = t / np.linalg.norm(t)
            b = np.cross(n, t)
            uv = np.stack([p @ b + off[0], p @ t + off[1]], 1)
        self.pts.append(p)
        self.uvs.append(np.asarray(uv, float))
        self.mat.append(mat)
        self.glow.append(glow or (0, 0, 0))
        self.dens.append(dens)
        self.group.append(group)

    def add(self, other, at=(0, 0, 0), rot=None, scale=1., mirror=False, dens=1.):
        r = np.eye(3) if rot is None else (FACING[rot] if isinstance(rot, str) else np.asarray(rot))
        m = r * scale
        if mirror:
            m = m @ np.diag([-1., 1, 1])
        flip = np.linalg.det(m) < 0
        base = self.groups
        for p, uv, mat, g, d, k in zip(other.pts, other.uvs, other.mat, other.glow, other.dens, other.group):
            q = p @ m.T + np.asarray(at, float)
            self.pts.append(q[::-1] if flip else q)
            self.uvs.append(uv[::-1] if flip else uv)
            self.mat.append(mat); self.glow.append(g); self.dens.append(d * dens)
            self.group.append(k + base if k else 0)
        self.groups += other.groups
        return self

    # ---- flat parts -------------------------------------------------------
    def rect(self, x0, y0, x1, y1, z=0., mat="tynk", grain="y", off=None, dens=1., glow=None, uv=None):
        """Faces -z. `uv` = (u0, v0, u1, v1) for pictures, read left to right."""
        t = None if uv is None else [(uv[0], uv[1]), (uv[0], uv[3]), (uv[2], uv[3]), (uv[2], uv[1])]
        self.face([(x0, y0, z), (x0, y1, z), (x1, y1, z), (x1, y0, z)], mat, grain,
                  off if off is not None else (0, 0), t, glow, dens)

    def floor(self, x0, z0, x1, z1, y=0., mat="parkiet", spin=0., dens=1., off=(0, 0), uv=None):
        c, s = math.cos(math.radians(spin)), math.sin(math.radians(spin))
        p = [(x0, y, z0), (x0, y, z1), (x1, y, z1), (x1, y, z0)]
        if uv is None:
            uv = [((x * c - z * s) + off[0], (x * s + z * c) + off[1]) for x, _, z in p]
        else:
            uv = [(uv[0], uv[1]), (uv[0], uv[3]), (uv[2], uv[3]), (uv[2], uv[1])]
        self.face(p, mat, uv=uv, dens=dens)

    def ceiling(self, x0, z0, x1, z1, y, mat="tynk", dens=1.):
        p = [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)]
        self.face(p, mat, uv=[(q[0], q[2]) for q in p], dens=dens)

    def box(self, x0, x1, y0, y1, z0, z1, mat, grain="y", bevel=0., dens=1., skip="", glow=None, off=None):
        """`skip` names faces nobody can see: any of l r b t f k (f = front, -z)."""
        off = off or self.shift()
        lo, hi = np.array([x0, y0, z0], float), np.array([x1, y1, z1], float)
        b = min(bevel, .49 * float(np.min(hi - lo)))
        names = {(0, 0): "l", (0, 1): "r", (1, 0): "b", (1, 1): "t", (2, 0): "f", (2, 1): "k"}
        g = self.new_group() if b else 0

        def corner(axis, side, u, v):
            """Point on the face `axis,side`, inset by the bevel."""
            p = np.zeros(3)
            p[axis] = hi[axis] if side else lo[axis]
            a1, a2 = (axis + 1) % 3, (axis + 2) % 3
            p[a1] = hi[a1] - b if u else lo[a1] + b
            p[a2] = hi[a2] - b if v else lo[a2] + b
            return p

        for axis in range(3):
            for side in (0, 1):
                if names[axis, side] in skip:
                    continue
                q = [corner(axis, side, 0, 0), corner(axis, side, 1, 0), corner(axis, side, 1, 1), corner(axis, side, 0, 1)]
                self.face(q if side else q[::-1], mat, grain, off, dens=dens, glow=glow)
        if not b:
            return
        for axis in range(3):  # edges run along `axis`
            a1, a2 = (axis + 1) % 3, (axis + 2) % 3
            for s1 in (0, 1):
                for s2 in (0, 1):
                    if names[a1, s1] in skip or names[a2, s2] in skip:
                        continue
                    pts = []
                    for end in (0, 1):
                        p, q = np.zeros(3), np.zeros(3)
                        p[axis] = q[axis] = hi[axis] - b if end else lo[axis] + b
                        p[a1] = hi[a1] if s1 else lo[a1]
                        p[a2] = hi[a2] - b if s2 else lo[a2] + b
                        q[a1] = hi[a1] - b if s1 else lo[a1] + b
                        q[a2] = hi[a2] if s2 else lo[a2]
                        pts.append((p, q))
                    f = [pts[0][0], pts[1][0], pts[1][1], pts[0][1]]
                    out = np.zeros(3); out[a1] = 1 if s1 else -1; out[a2] = 1 if s2 else -1
                    if np.dot(np.cross(f[1] - f[0], f[2] - f[0]), out) < 0:
                        f = f[::-1]
                    self.face(f, mat, grain, off, dens=dens, glow=glow)

    # ---- swept and turned parts ------------------------------------------
    def sweep(self, path, normal, profile, mat, closed=False, side=1, dens=1., glow=None, smooth=True, caps=False):
        """Moulding along a planar path. Profile points are (across, off the plane)."""
        path = [np.asarray(p, float) for p in path]
        n = np.asarray(normal, float)
        prof = [np.asarray(p, float) for p in profile]
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(prof, prof[1:] + prof[:1]))
        keep = (area > 0) == (side > 0)
        count = len(path)
        segs = [(i, (i + 1) % count) for i in range(count if closed else count - 1)]
        tangent = [(path[j] - path[i]) / np.linalg.norm(path[j] - path[i]) for i, j in segs]
        across = [side * np.cross(n, t) for t in tangent]

        def mitre(k):
            before = across[k - 1] if closed or k > 0 else across[0]
            after = across[k % len(across)] if closed or k < count - 1 else across[-1]
            return (before + after) / (1 + np.dot(before, after))

        ms = [mitre(k) for k in range(count)]
        ring = [[path[k] + q[0] * ms[k] + q[1] * n for q in prof] for k in range(count)]
        run = np.concatenate([[0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(prof, prof[1:])])])
        off = self.shift()
        for s, (i, j) in enumerate(segs):
            t = tangent[s]
            g = self.new_group() if smooth else 0
            for k in range(len(prof) - 1):
                p = [ring[i][k], ring[i][k + 1], ring[j][k + 1], ring[j][k]]
                uv = [(run[k] + off[0], p[0] @ t + off[1]), (run[k + 1] + off[0], p[1] @ t + off[1]),
                      (run[k + 1] + off[0], p[2] @ t + off[1]), (run[k] + off[0], p[3] @ t + off[1])]
                if not keep:
                    p, uv = p[::-1], uv[::-1]
                self.face(p, mat, uv=uv, glow=glow, dens=dens, group=g)
        if caps and not closed:
            for k, t in ((0, -tangent[0]), (count - 1, tangent[-1])):
                q = ring[k]
                nn = np.cross(q[1] - q[0], q[2] - q[0])
                self.face(q if np.dot(nn, t) > 0 else q[::-1], mat, off=off, dens=dens)

    def lathe(self, profile, mat, seg=20, at=(0, 0, 0), rot=None, dens=1., glow=None, arc=360., start=0.):
        """Turned around y. List (radius, height) from the bottom up the outside."""
        part = Mesh()
        g = part.new_group()
        n = max(3, int(seg * arc / 360))
        ang = [math.radians(start + arc * i / n) for i in range(n + 1)]
        run = [0.]
        for a, b in zip(profile, profile[1:]):
            run.append(run[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        rmax = max(p[0] for p in profile)
        off = self.shift()
        for i in range(n):
            for k, ((r0, y0), (r1, y1)) in enumerate(zip(profile, profile[1:])):
                q = [(r0, y0, i, k), (r1, y1, i, k + 1), (r1, y1, i + 1, k + 1), (r0, y0, i + 1, k)]
                if r0 < 1e-6:
                    q = q[:3]
                elif r1 < 1e-6:
                    q = [q[0], q[1], q[3]]
                part.face([(r * math.cos(ang[j]), y, r * math.sin(ang[j])) for r, y, j, _ in q], mat,
                          uv=[(ang[j] * rmax + off[0], run[c] + off[1]) for _, _, j, c in q], glow=glow, dens=dens, group=g)
        self.add(part, at, rot)

    def ball(self, radius, mat, at=(0, 0, 0), seg=16, rings=9, dens=1., glow=None, squash=1.):
        p = [(radius * math.sin(math.pi * i / rings), -radius * squash * math.cos(math.pi * i / rings)) for i in range(rings + 1)]
        p[0], p[-1] = (0., p[0][1]), (0., p[-1][1])
        self.lathe(p, mat, seg, at, None, dens, glow)

    def tube(self, path, radius, mat, seg=8, dens=1., cap=True, glow=None):
        path = [np.asarray(p, float) for p in path]
        g = self.new_group()
        tan = [path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)] for i in range(len(path))]
        tan = [t / np.linalg.norm(t) for t in tan]
        a = np.cross(tan[0], UP if abs(tan[0][1]) < .9 else AXES["x"])
        a /= np.linalg.norm(a)
        rings, run = [], [0.]
        for i, (p, t) in enumerate(zip(path, tan)):
            a = a - t * np.dot(a, t)
            a /= np.linalg.norm(a)
            b = np.cross(t, a)
            r = radius[i] if isinstance(radius, (list, tuple)) else radius
            rings.append([p + r * (math.cos(2 * math.pi * k / seg) * a + math.sin(2 * math.pi * k / seg) * b) for k in range(seg)])
            if i:
                run.append(run[-1] + float(np.linalg.norm(p - path[i - 1])))
        rad = radius[0] if isinstance(radius, (list, tuple)) else radius
        for i in range(len(path) - 1):
            for k in range(seg):
                m = (k + 1) % seg
                p = [rings[i][k], rings[i][m], rings[i + 1][m], rings[i + 1][k]]
                u0, u1 = 2 * math.pi * rad * k / seg, 2 * math.pi * rad * (k + 1) / seg
                self.face(p, mat, uv=[(u0, run[i]), (u1, run[i]), (u1, run[i + 1]), (u0, run[i + 1])], dens=dens, group=g, glow=glow)
        if cap:
            self.face(rings[0][::-1], mat, dens=dens, glow=glow)
            self.face(rings[-1], mat, dens=dens, glow=glow)

    def panel(self, x0, y0, x1, y1, steps, mat, z=0., center=None, dens=1.):
        """Nested rectangles seen from -z. Steps are (inset, depth); depth goes into the wall."""
        off = self.shift()
        def ring(inset, depth):
            return [(x0 + inset, y0 + inset, z + depth), (x0 + inset, y1 - inset, z + depth), (x1 - inset, y1 - inset, z + depth), (x1 - inset, y0 + inset, z + depth)]
        rings = [ring(*s) for s in steps]
        for a, b in zip(rings, rings[1:]):
            for i in range(4):
                j = (i + 1) % 4
                self.face([a[i], a[j], b[j], b[i]], mat, "y" if i % 2 == 0 else "x", off, dens=dens)
        if center != "none":
            self.face(rings[-1], center or mat, "y", self.shift(), dens=dens)

    def cloth(self, fn, nu, nv, mat, dens=1., double=False, scale=(1, 1), glow=None):
        """Curved surface fn(u, v) -> point. Faces -z when x grows with u and y with v."""
        g = self.new_group()
        p = [[np.asarray(fn(i / nu, j / nv), float) for j in range(nv + 1)] for i in range(nu + 1)]
        for i in range(nu):
            for j in range(nv):
                q = [p[i][j], p[i][j + 1], p[i + 1][j + 1], p[i + 1][j]]
                uv = [(i / nu * scale[0], j / nv * scale[1]), (i / nu * scale[0], (j + 1) / nv * scale[1]), ((i + 1) / nu * scale[0], (j + 1) / nv * scale[1]), ((i + 1) / nu * scale[0], j / nv * scale[1])]
                self.face(q, mat, uv=uv, dens=dens, group=g, glow=glow)
                if double:
                    self.face(q[::-1], mat, uv=uv[::-1], dens=dens, group=g + 100000, glow=glow)

    # ---- result -----------------------------------------------------------
    def arrays(self, sharp=40.):
        """Triangles with split normals: positions, uv, normals (per corner), material, glow, density."""
        tri, uv, src = [], [], []
        for i, (p, t) in enumerate(zip(self.pts, self.uvs)):
            for k in range(1, len(p) - 1):
                a = np.cross(p[k] - p[0], p[k + 1] - p[0])
                if a @ a < 1e-16:
                    continue
                tri.append((p[0], p[k], p[k + 1])); uv.append((t[0], t[k], t[k + 1])); src.append(i)
        tri, uv, src = np.array(tri), np.array(uv), np.array(src)
        fn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
        area = np.linalg.norm(fn, axis=1)
        unit = fn / area[:, None]
        group = np.array(self.group)[src]
        normal = np.repeat(unit[:, None], 3, 1)
        limit = math.cos(math.radians(sharp))
        table = {}
        key = np.round(tri, 4)
        for f in np.nonzero(group)[0]:
            for c in range(3):
                table.setdefault((group[f], *key[f, c]), []).append((f, c))
        for corners in table.values():
            if len(corners) < 2:
                continue
            fs = np.array([f for f, _ in corners])
            near = unit[fs] @ unit[fs].T >= limit
            total = near @ (unit[fs] * area[fs, None])
            total /= np.linalg.norm(total, axis=1, keepdims=True) + 1e-12
            for (f, c), v in zip(corners, total):
                normal[f, c] = v
        return dict(pos=tri, uv=uv, normal=normal, mat=np.array(self.mat)[src], glow=np.array(self.glow, float)[src],
                    dens=np.array(self.dens, float)[src])
