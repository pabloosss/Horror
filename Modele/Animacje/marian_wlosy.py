"""Marian's combed-back silver hair. Loft coordinates are millimetres."""
from math import floor
import bmesh
import numpy as np


# Half profiles from the parting to the ear, then behind it to the nape.
# The first row and lower edge sit underneath the skin. The two sides
# share vertices at the crown and along the full seam at the back.
_PROFILES = np.array([
    [(0,-19,1712),(19,-14,1710),(35,-14,1700),(49,-21,1684),(59,-14,1667),(63,-13,1645),(64,-8,1623),(65,0,1603),(64,4,1591)],
    [(0,-24,1724),(21,-17,1720),(40,-18,1709),(55,-19,1692),(67,-14,1674),(71,-11,1651),(74,-9,1625),(76,1,1604),(68,9,1590)],
    [(0,-19,1734),(23,-15,1730),(47,-11,1720),(64,-12,1702),(77,-6,1681),(81,-4,1656),(84,-2,1628),(83,8,1605),(70,13,1588)],
    [(0,1,1743),(29,2,1740),(54,7,1728),(72,13,1708),(84,13,1684),(90,13,1659),(90,15,1632),(88,19,1604),(71,23,1589)],
    [(0,26,1744),(31,28,1739),(57,30,1728),(76,34,1708),(90,34,1687),(95,34,1664),(96,35,1638),(94,36,1606),(69,36,1591)],
    [(0,55,1736),(30,55,1731),(57,56,1719),(77,57,1702),(90,56,1680),(97,56,1658),(98,56,1635),(93,57,1606),(67,57,1590)],
    [(0,82,1722),(28,83,1718),(54,83,1706),(73,83,1687),(86,83,1662),(92,81,1637),(91,77,1605),(82,73,1570),(50,66,1539)],
    [(0,106,1700),(27,106,1695),(47,107,1681),(65,107,1660),(76,106,1634),(78,105,1607),(78,100,1571),(67,98,1547),(35,85,1531)],
    [(0,125,1672),(21,126,1665),(38,127,1650),(49,128,1630),(52,129,1605),(52,126,1582),(45,118,1556),(36,114,1534),(17,93,1526)],
    [(0,135,1652),(0,139,1641),(0,144,1623),(0,146,1602),(0,145,1580),(0,139,1561),(0,127,1546),(0,120,1530),(0,95,1525)]
], dtype=float)


def _sample(line, t):
    """Catmull-Rom interpolation along one dimension of the control net."""
    k = min(floor(t), len(line)-2)
    a, b, c, d = (line[max(0,min(i,len(line)-1))] for i in range(k-1,k+3))
    u = t-k
    return b+.5*u*(c-a+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a)))


def _retire_cards(bm):
    # The source contains both disconnected paper strips and some fused to
    # the main skull. Leave the ears, forehead and neck attached to the body.
    remove = [v for v in bm.verts if (v.co.y>.005 and v.co.z>1.609) or
                  (v.co.y>.078 and v.co.z>1.543) or
                  (v.co.y>.096 and v.co.z>1.535) or
                  (abs(v.co.x)>.089 and v.co.z>1.605) or v.co.z>1.724]
    bmesh.ops.delete(bm, geom=remove, context='VERTS')
    # Both loose strands and small pieces left behind by the trim are
    # disconnected from the skin. Do this before adding eyes and mouth.
    root = min(bm.verts, key=lambda v: v.co.x**2+(v.co.y+.088)**2+(v.co.z-1.594)**2)
    connected = {root}
    todo = [root]
    while todo:
        v = todo.pop()
        for e in v.link_edges:
            w = e.other_vert(v)
            if w not in connected:
                connected.add(w)
                todo.append(w)
    assert any(v.co.z<1.4 for v in connected)
    scraps = [v for v in bm.verts if v.co.z>1.515 and v not in connected]
    bmesh.ops.delete(bm, geom=scraps, context='VERTS')


def build_hair(bm, point):
    """Build one closed shell. point() handles colour packing and weighting."""
    _retire_cards(bm)
    # s follows the contour of a section. t runs from the roots to the back.
    width = 80
    s = np.linspace(-8,8,2*width+1)
    t = np.linspace(0,9,40)
    net = np.concatenate((_PROFILES[:, :0:-1]*[-1,1,1], _PROFILES), axis=1)
    # Continue the tangent through the central seam at the back.
    net = np.concatenate((net, net[-2:-1]*[-1,1,1]),axis=0)
    curves = np.array([_sample(net.transpose(1,0,2), i+8) for i in s])
    pos = np.array([_sample(curves.transpose(1,0,2), i) for i in t])
    t,s = np.meshgrid(t,s,indexing='ij')
    a = np.abs(s)
    root = np.clip(t*.48,0,1)*np.clip(8-a,0,1)
    rear = np.clip((9-t)*.62,0,1)**2
    # A wave leans across the forehead, turning into backward-facing locks
    # above the temples. Vary crest widths, depth and silver between locks.
    wave = np.sin(t*.84+.6)*np.exp(-.075*a*a)
    side = np.sin(s*.37)*np.sin(.88*t + .23*s)
    u = s + 1.25*wave + .53*side + .14*np.sin(3*s+.91*t) + .12*np.cos(1.7*t+2*s)
    # Long locks overlap diagonally. Shorter waves change direction and
    # taper underneath them instead of spiralling all the way to the nape.
    u += .18*np.sin(1.43*s-2.27*t) + .15*np.sin(1.81*s+2.35*t)
    phase = u*10.65
    lock = .5+.5*np.cos(phase+.34*np.sin(1.73*u+.31*t))
    lock = 1.-(1.-lock)**1.68
    wisps = 14.2*s + 3.8*t + 1.8*np.sin(1.8*t+.75*s) + 1.33*np.cos(1.85*s-.82*t)
    streak = np.cos(wisps)
    weight = .62+.27*np.sin(1.85*t+1.54*s)+.11*np.cos(2.5*s-1.6*t)
    light = (.29 + .27*lock*weight + .085*np.cos(3.55*u)
             + .135*streak + .087*np.cos(26.5*s+.8*t+2.65*np.cos(3.6*t+1.2*s)))
    light *= (.34+.66*root) * (1.-.12*np.clip((a-4)*.5,0,1))
    light = np.clip(.35 + (light-.35)*rear, .063, .81)
    normal = np.cross(np.gradient(pos,axis=1),np.gradient(pos,axis=0))
    normal /= np.maximum(1e-8,np.linalg.norm(normal,axis=2,keepdims=True))
    relief = ((2.75 + .82*np.sin(1.83*u+.72*t))*lock*weight
              + (.45 + 1.13*(1-weight))*streak
              + 1.46*np.sin(u*3.3) + 1.05*np.cos(t*2.7+.9*s))
    pos += normal*(relief*root*rear)[:,:,None]
    # The strands turn down the back near the nape, where both sides meet.
    x,y,z = pos.transpose(2,0,1)
    bend = (z-1600)*.35 - .097*x + 1.7*np.sin(.07*x+.02*z) - .0025*x*x
    strand = .95*np.cos(bend) + .48*np.sin(1.62*bend+.14*x)
    nape = np.clip((y-112)/20,0,1)*(1-rear)*np.clip(8-a,0,1)
    pos[:,:,1] += strand*nape
    light += .10*strand*nape
    # Break the hairline into small, uneven, combed tufts.
    edge = np.exp(-.6*(t-1.6)**2)
    pos[:,:,1] += edge*(1.8*np.sin(4.44*u)+1.35*np.cos(phase)+1.1*np.sin(2.92*s))
    pos[:,:,0] += 5.2*np.sin(t*.89)*np.exp(-.07*s*s)*rear**2
    rows = []
    for i,coords in enumerate(pos):
        row = []
        for j,co in enumerate(coords):
            if i==len(pos)-1 and j>width:
                row.append(row[2*width-j])
            else:
                tone = light[i,j]
                row.append(point(co,'hair',(tone*1.025,tone*.992,tone*.945)))
        rows.append(row)
    for r1,r2 in zip(rows,rows[1:]):
        for a,b,c,d in zip(r1,r1[1:],r2[1:],r2):
            bm.faces.new((a,b,c,d))
    rim = rows[0]+[r[-1] for r in rows[1:]]+[r[0] for r in rows[-2:0:-1]]
    centre = point((0,35,1620),'hair',(.09,.08,.07))
    for a,b in zip(rim,rim[1:]+rim[:1]):
        bm.faces.new((b,a,centre))
