"""Marian's mouth. Front is -Y. Facial landmarks and deltas are in mm."""
from math import cos, exp, pi, sin, tanh
import bmesh
import numpy as np
from mathutils import Vector

LINE = 1565.95
WIDTH = 24.
STEPS = 80


def _smooth(a,b,t):
    f=np.clip((t-a)/(b-a),0.,1.)
    return (3.-2.*f)*f*f


def _curve(x):
    q=x/WIDTH
    return -2.35*q*q*np.exp(-.3*q**6)


def lip_height(x,z):
    return z-LINE-_curve(x)


def mouth_uv(x,z):
    """Shift the lower lip below the last white hairs in portrait space."""
    h=lip_height(x,z)
    return (.008+.011*_smooth(8,18,abs(x)))*_smooth(-12,-.2,h)*(h<0)*_smooth(34,22,abs(x))


def _rim(bm):
    # The source contains both a broken moustache shell and a second mouth
    # behind it. Remove the whole damaged patch, including detached remnants.
    patch={v for v in bm.verts if v.co.y<-.028 and
           (v.co.x/.043)**4+((v.co.z-1.567)/.021)**4<1.}
    seeds={e.other_vert(v) for v in patch for e in v.link_edges}-patch
    bmesh.ops.delete(bm,geom=list(patch),context='VERTS')
    while seeds:
        group={seeds.pop()}
        todo=list(group)
        while todo:
            v=todo.pop()
            for e in v.link_edges:
                w=e.other_vert(v)
                if w not in group:
                    todo.append(w)
                    group.add(w)
        seeds.difference_update(group)
        if len(group)<200:
            bmesh.ops.delete(bm,geom=list(group),context='VERTS')

    # Walk the *connected* border, since sorting angles skips concave sections.
    start=min((v for v in bm.verts if v.is_boundary),
              key=lambda v:(v.co-Vector((.043,-.057,LINE*.001))).length)
    rim=[start]
    while True:
        v=rim[-1]
        options=[e.other_vert(v) for e in v.link_edges if e.is_boundary]
        if len(options)!=2:
            raise ValueError('Expected one continuous mouth boundary')
        w=(max(options,key=lambda w:w.co.z) if len(rim)==1 else
           next(w for w in options if w!=rim[-2]))
        if w==start:
            break
        rim.append(w)
    if not (70<len(rim)<120 and all(v.co.y<-.045 for v in rim)):
        raise ValueError('Check mouth landmarks against the source mesh')
    return rim


def _bridge(bm,outer,inner):
    # Stitch the irregular scan border to the regular loops, shortest diagonal first.
    i=j=0
    n,m=len(outer),len(inner)
    while i<n or j<m:
        a,b=outer[i%n],inner[j%m]
        c,d=outer[(i+1)%n],inner[(j+1)%m]
        if i<n and (j==m or (c.co-b.co).length<(a.co-d.co).length):
            bm.faces.new((a,c,b))
            i+=1
        else:
            bm.faces.new((a,d,b))
            j+=1


def _depth(x,h):
    d=abs(x)
    skin=-72.7+.009*x*x
    roll=2.2*exp(-(h/.65)**2-(d/23.)**4)
    lip=5.7*exp(-((h+3.4)/6.7)**2-(d/22.)**2)
    lower=skin-lip+roll+2.6*exp(-((d-37)/10)**2)
    # The white moustache curls over the upper lip, falling towards both sides.
    curl=exp(-((h-6+.004*x*x)/11.)**2-(d/36.)**6)
    upper=skin-10.6*curl+roll+3.7*exp(-((h-19)/6)**2)-3.*exp(-(x/9)**2-((h-20)/5)**2)
    blend=.5+.5*tanh(h/(.8+1.5*(d/WIDTH)**2))
    return lower*(1.-blend)+upper*blend


def _strip(bm,outer,inner):
    for j in range(len(outer)):
        bm.faces.new((outer[j-1],outer[j],inner[j],inner[j-1]))


def _crown(bm,point,sign,level,i):
    cx=(3.9,11.1,17.4,22.95)[i]*sign
    cy=-65.6+.014*cx*cx+(2.6 if level<0 else 0.)
    cz=1570. if level>0 else 1556.
    kind='upper' if level>0 else 'lower'
    color=(.41,.349,.28) if level>0 else (.21,.17,.138)
    width=(3.85,3.35,2.95,2.6)[i]
    # Rounded shoulders and a shallow cutting edge, tapered towards the canines.
    rings=[]
    for h,scale in [(-1.,.51),(-.93,.79),(-.72,.94),(-.3,1.),(.55,.95),(1.,.74)]:
        row=[]
        for j in range(12):
            q=2*pi*j/12
            x=cx+width*scale*cos(q)
            y=cy+2.4*scale*sin(q)+.025*cx*(x-cx)
            z=cz+level*(6.55*h+.002*cx*cx)
            row.append(point((x,y,z),kind,color,fang=i==2,cx=cx,cy=cy))
        rings.append(row)
    if level<0:
        rings.reverse()
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    for a,b in zip(rings,rings[1:]):
        _strip(bm,a,b)


def build_mouth(bm,point,ellipsoid):
    """Replace the old generated mouth with continuous loops and an oral cavity."""
    rim=_rim(bm)
    angles=[2.*pi*i/STEPS for i in range(STEPS)]
    rows=[]
    for h in (.055,.42,.9,1.55,2.4,3.55,5.,6.8,8.8,11.,13.3,15.4,17.5):
        row=[]
        t=(h-.055)/(17.5-.055)
        for q in angles:
            c,s=cos(q),sin(q)
            x=(WIDTH+15.*t)*c*(1.+.4*t*s*s)
            dz=h*s*(1.+.4*t*c*c)
            p=Vector((x,_depth(x,dz),LINE+dz+_curve(x)*_smooth(17,9,abs(dz))))
            row.append(bm.verts.new(p*.001))
        rows.append(row)
    _bridge(bm,rim,rows[-1])
    for inner,outer in zip(rows,rows[1:]):
        _strip(bm,outer,inner)

    # Duplicate the edge for the separate oral lining material. Every morph
    # reuses the skin displacement exactly here, including asymmetric smiles.
    lining=[]
    contact=[]
    for src,q in zip(rows[0],angles):
        origin=tuple(k*1000. for k in src.co)
        dst=point(origin,'cavity',(.058,.013,.012),origin=origin)
        dst.co=src.co
        lining.append(dst)
        # A closed neutral lip seal behind the visible edge. The two sides
        # share a height but have distinct depths, so importers cannot weld them.
        x=origin[0]
        p=(x,_depth(x,0)+.9+.15*sin(q),LINE+_curve(x))
        contact.append(point(p,'cavity',(.03,.004,.004),origin=origin,contact=True))
    _strip(bm,lining,contact)
    lining=contact
    for r,h,y,col in [(28,10,-61,(.025,.004,.004)),(34,20,-49,(.009,.002,.001)),
                      (27,20,-33,(.006,.001,.001))]:
        ring=[point((r*cos(q),y+.009*(r*cos(q))**2,LINE+h*sin(q)),'cavity',col)
              for q in angles]
        _strip(bm,lining,ring)
        lining=ring
    back=point((0,-28,LINE),'cavity',(.004,.001,.001))
    for j in range(STEPS):
        bm.faces.new((lining[j-1],lining[j],back))
    ellipsoid((0,-51.,1556.),(17.,8.,6.5),'tongue',(.145,.033,.036))
    for sign in (-1,1):
        for level in (1,-1):
            for i in range(4):
                _crown(bm,point,sign,level,i)


def mouth_keys(changes,parts,xyz):
    """Drive the lower lip, jaw and tongue while sharing both mouth corners."""
    x,y,z=xyz.T
    d=abs(x)
    h=lip_height(x,z)
    front=_smooth(-4,-58,y)*_smooth(86,57,d)*_smooth(1470,1527,z)
    front[list(parts)]=0.
    # Fade the aperture to zero at both commissures. Away from the cut the
    # weight changes continuously across the cheek and into the chin.
    # On the seam this is sqrt(1 - (x/WIDTH)^2). The height term softens
    # the slope at the two ends of the slit when the jaw opens wide.
    u=1.-(x*x-h*h)/(WIDTH*WIDTH)
    arc=np.minimum(1.,np.sqrt((np.hypot(u,3*x*h/(WIDTH*WIDTH))+u)*.5))
    spread=_smooth(0.,14.,abs(h))
    low=_smooth(12.,-18.,h)
    lower=front*(low+(np.where(h<0,1.,0.)-low)*arc*(1.-spread))
    jaw=lower*(.63+.37*np.exp(-(d/22.)**2))
    lips=np.exp(-(d/25.)**2-(h/11.)**2)*front
    corners=np.exp(-((d-23.)/14.)**2-((h+.95)/10.)**2)*front
    part=np.sign(h)*arc*lips
    def move(name,dx,dy,dz):
        changes[name][:]=np.column_stack(np.broadcast_arrays(dx,dy,dz))
    move('Open',.045*x*lips,1.6*jaw,-10*jaw+1.4*np.maximum(0.,part))
    move('Close',0,-1.15*lips,-.055*part)
    move('Round',-.73*x*np.exp(-(d/35.)**2-(h/12.)**2)*front,-5.7*lips,-8*jaw+1.1*part)
    move('Wide',6*np.tanh(x/9.)*corners,.3*lips,-2.4*jaw)
    move('Teeth',0,1.3*lips,2.1*part)
    move('JawForward',0,-6*lower,-.6*lower)
    changes['Fear'][:,2]-=4*jaw
    changes['Monster'][:,2]-=17*jaw

    # Map the exact source positions after Blender reindexes the mesh.
    skin={tuple(p):i for i,p in enumerate(xyz)
          if i not in parts and abs(p[2]-LINE)<2. and abs(p[0])<25 and p[1]<-60}
    for i,(kind,_,a) in parts.items():
        if kind=='cavity' and 'origin' in a:
            j=skin[a['origin']]
            for val in changes.values():
                val[i]=val[j]
            if 'contact' in a:
                changes['Close'][i,2]=0.
            continue
        if kind in ('lower','tongue','cavity'):
            weight=_smooth(10.,-10.,h[i]) if kind=='cavity' else 1.
            changes['Open'][i]=(0,1.7*weight,-10*weight)
            changes['Round'][i]=(0,weight,-8*weight)
            changes['JawForward'][i]=(0,-4*weight,0)
            changes['Fear'][i]=(0,0,-4*weight)
            changes['Monster'][i]=(0,.6*weight,-13.*weight)
            if kind=='tongue':
                changes['Tongue'][i]=(0,-9,4)
        if kind in ('upper','lower'):
            changes['Teeth'][i]=(0,-.8,-1 if kind=='upper' else 1)
            if a['fang']:
                sign=1 if kind=='upper' else -1
                tip=(1572. if sign>0 else 1554.)-z[i]
                taper=_smooth(1.,9.,tip*sign)
                changes['Monster'][i]+=((a['cx']-x[i])*.94*taper,
                                        (a['cy']-y[i])*.94*taper-1.,-tip*1.25*taper)
