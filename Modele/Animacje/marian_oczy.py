"""Marian's orbital loops. Units in mm, -Y points out of the face."""
from math import atan2, cos, exp, pi, sin, tau

import bmesh
import numpy as np

CX, CZ = 31., 1631.
WIDTH, HEIGHT = 23., 18.
STEPS = 64


def socket(bm, cx):
    """Cut out the folded scan and return one ordered boundary plus its angles."""
    def inside(f):
        x, y, z = f.calc_center_median() * 1000
        return y < -27 and ((x-cx)/WIDTH)**2 + ((z-CZ)/HEIGHT)**2 < 1

    faces = {f for f in bm.faces if inside(f)}
    border = {e for f in faces for e in f.edges if any(g not in faces for g in e.link_faces)}
    bmesh.ops.delete(bm, geom=list(faces), context='FACES')
    adjacent = {v: [] for e in border for v in e.verts}
    for e in border:
        for v in e.verts:
            adjacent[v].append(e.other_vert(v))
    assert len(adjacent) > 40 and all(len(n) == 2 for n in adjacent.values())
    start = max(adjacent, key=lambda v: v.co.x)
    ring = [start]
    v = adjacent[start][0]
    while v != start:
        vnext, = (w for w in adjacent[v] if w != ring[-1])
        ring.append(v)
        v = vnext
    assert len(ring) == len(adjacent)
    # Ease the sawtooth left by the triangles of the scan, including UV seams.
    for _ in range(3):
        data = [.54*v.co + .23*(a.co+b.co) for v, (a, b) in adjacent.items()]
        for v, co in zip(adjacent, data):
            v.co = co

    def angle(v):
        x, _, z = v.co * 1000
        return atan2((z-CZ)/HEIGHT, (x-cx)/WIDTH) % tau

    if np.unwrap([angle(v) for v in ring])[-1] < angle(start):
        ring.reverse()
    first = min(range(len(ring)), key=lambda j: angle(ring[j]))
    ring = ring[first:] + ring[:first]
    angles = np.array([angle(v) for v in ring])
    assert np.all(np.diff(angles) > 0)
    return ring, angles


def stitch(bm, ring, angles, inner):
    # Both loops run counterclockwise in the x,z plane. Keep all original
    # boundary vertices even when the two sides have different counts.
    i = j = 0
    n = len(ring)
    midpoints = .5*(angles + np.r_[angles[1:], angles[0]+tau])
    while i < n or j < STEPS:
        a, b = ring[i % n], inner[j % STEPS]
        if i < n and (j >= STEPS or midpoints[i] < tau*(j+.5)/STEPS):
            i += 1
            bm.faces.new((a, ring[i % n], b))
        else:
            j += 1
            bm.faces.new((a, inner[j % STEPS], b))


def depth(x, z, sign):
    return -60.7 + .027*x*x + .030*z*z + .186*sign*x


def globe(bm, point, grid, sign):
    """One curved surface. No floating glints, decals or intersecting spheres."""
    cx = CX*sign
    centre = point((cx, depth(0, 0, sign), CZ), 'iris', (.006,.004,.004), sign=sign, r=0.)
    rings = []
    for r, color in (
        (.8, (.006,.004,.004)), (1.25, (.006,.004,.004)), (1.68, (.006,.004,.004)),
        (1.90, (.055,.025,.009)), (2.5, (.133,.072,.036)), (3.4, (.102,.057,.032)),
        (4.4, (.085,.049,.027)), (5.0, (.043,.024,.016)), (5.38, (.026,.015,.013)),
        (5.62, (.23,.18,.16)), (6.6, (.39,.32,.29)), (9., (.36,.29,.26)),
        (12., (.28,.21,.19)), (14., (.18,.097,.083)), (16., (.14,.062,.047)),
    ):
        ring = []
        for j in range(STEPS):
            a = tau*j/STEPS
            dx, dz = r*cos(a), r*sin(a)
            brightness = (1 - .37*max(0., dz/5)) * (1 - .12*max(0., -dz/5))
            if 1.8 < r < 5:
                brightness *= 1 + .26*sin(j*36) + .17*cos(j*61)
            glint = min(1., 1.28*exp(-((dx+1.06)**2+(dz-.97)**2)/.22))
            shade = tuple(v*brightness*(1-glint) + glint for v in color)
            y = depth(dx, dz, sign) + .55*max(0, r-13)**2
            ring.append(point((cx+dx, y, CZ+dz), 'iris' if r < 5.6 else 'eye',
                              shade, sign=sign, r=r))
        rings.append(ring+[ring[0]])
    for a, b in zip(rings[0], rings[0][1:]):
        bm.faces.new((centre, a, b))
    grid(rings)


def build_eyes(bm, point, grid):
    for sign in (-1, 1):
        cx = CX*sign
        outer, angles = socket(bm, cx)
        contour = np.array([v.co[:] for v in outer])*1000
        rings = []
        # The first two loops roll the inner edge under the visible lid.
        for q, inset in ((0., 2.2), (0., .45), (.025, .04), (.06, 0.), (.13, 0.),
                         (.22, 0.), (.31, 0.), (.41, 0.), (.52, 0.), (.64, 0.), (.76, 0.), (.86, 0.)):
            ring = []
            for j in range(STEPS):
                a = tau*j/STEPS
                c, s = cos(a), sin(a)
                top = j <= STEPS//2
                arc = s*(1-.27*c*c)
                dx = 13.85*c
                line = -.63 - .38*sign*c
                dz = line + (4.23 if top else 3.47)*arc
                # A shallow lid fold and a softer bag below it.
                border = [np.interp(a, angles, v, period=tau) for v in contour.T]
                x = (cx+dx)*(1-q) + border[0]*q
                z = (CZ+dz)*(1-q) + border[2]*q
                y0 = depth(dx, dz, sign)-1.12
                y = y0 + (border[1]-y0)*q
                y += abs(s)*sin(pi*q)*((2.8*sin(1.33*pi*q)) if top else
                                       (1.4*cos(2*pi*q)))
                y = min(y, depth(x-cx, z-CZ, sign)-1.20)
                # Paired edges follow the same curve as they meet.
                close = (-(4.23 if top else 3.47)*arc + (-1.07 if top else -.83)*abs(s))*(1-q)
                ring.append(point((x, y+inset, z), 'lid', sign=sign, upper=top, q=q,
                                  close=close, arc=arc, c=c))
            rings.append(ring+[ring[0]])
        for inner, border in zip(rings, rings[1:]):
            for j in range(STEPS):
                bm.faces.new((border[j], border[j+1], inner[j+1], inner[j]))
        stitch(bm, outer, angles, rings[-1][:-1])
        # Relax the transition through the next row of the old triangles.
        # This removes folds where a concave scan edge meets a convex ring.
        seam = set(outer)
        seam.update(e.other_vert(v) for v in outer for e in v.link_edges)
        for _ in range(4):
            bmesh.ops.smooth_vert(bm, verts=list(seam), factor=.47,
                                  use_axis_x=True, use_axis_y=True, use_axis_z=True)
        globe(bm, point, grid, sign)


def eyelid_uv(info, uv):
    # Pick the skin just outside the original photographed eye, then blend
    # back to the full portrait before the orbital loop meets the old skin.
    c, q = info['c'], info['q']
    arc = (1-c*c)**.54
    shift = 1-11*arc if info['upper'] else 2+6*arc
    return uv[0], uv[1] - shift*max(0., 1-q/.72)**1.55/1254


def eye_keys(changes, i, kind, a, x, z):
    sign = a['sign']
    dx, dz = x-sign*CX, z-CZ
    if kind == 'lid':
        q, arc = a['q'], a['arc']
        blink = 'BlinkL' if sign == 1 else 'BlinkR'
        # A lowered lid must continue to wrap the cornea. Moving only
        # vertically would leave the iris visible through its upper half.
        travel = a['close']
        wrap = depth(dx, dz+travel, sign) - depth(dx, dz, sign)
        changes[blink][i] = (0, min(wrap, 0.) - .28*(1-q)*abs(arc), travel)
        # Move the brow and cheek with the face but keep the opening seated.
        f = q*q*(3-2*q)
        for key in ('Fear', 'Monster', 'Frown', 'BrowUp', 'SmileL', 'SmileR', 'Cheek'):
            changes[key][i] *= f
            hx, hy, hz = changes[key][i]
            if q < .79:
                changes[key][i,1] = min(hy, depth(dx+hx, dz+hz, sign) - depth(dx,dz,sign))
        changes['Fear'][i, 2] += 1.15*(1-q)*arc
        changes['Monster'][i, 2] += 1.95*(1-q)*arc
        return
    r = a['r']
    # Fix the rim in the socket and taper travel across the hidden sclera.
    follow = min(1., max(0., (15-r)/9.))
    for key, xstep, zstep in (('LookLeft',3.2,0), ('LookRight',-3.2,0),
                              ('LookUp',0,1.65), ('LookDown',0,-2)):
        hx, hz = xstep*follow, zstep*follow
        changes[key][i] = (hx, depth(dx+hx, dz+hz, sign) - depth(dx, dz, sign), hz)
    if r < 5.:
        f = .67*min(1., (5.-r)/3.2)
        changes['Pupil'][i] = (f*dx, depth((1+f)*dx, (1+f)*dz, sign) - depth(dx, dz, sign), f*dz)
