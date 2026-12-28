"""Blender 4.3.2. Run from repo root with -b -t 4 --python-exit-code 1 -P Modele/Animacje/nasluchujacy.py.
The original Meshy rig is retained. The actor faces -Y, +Z up. Distances in metres.
"""
from pathlib import Path
import sys
from math import sin, cos, pi, tau, radians
import bpy
import numpy as np
from mathutils import Vector as V, Quaternion as Q, Matrix as M

folder = Path(__file__).resolve().parent
sys.path.insert(0,str(folder))
sys.dont_write_bytecode = True
from helena import turn, ease, mix, SIDES, FPS, bake, UP
from biznesmen_ruch import legs
from fbx_paths import portable

SOURCE = folder.parent / 'Meshy/Nasluchujacy/Nasluchujacy.fbx'
OUT = folder.parents[1] / 'Horror/Assets/Resources/Monsters'
HEIGHT = 1.96
TAKES = (('Nasluch',132),('Reakcja',30),('Szarza',54))


def path(f):
    # Centre of gravity: wind up, accelerate, transfer weight onto the
    # right shoe at the sill, then recoil. Speed in metres per frame.
    marks = ((0,0.,0.), (3,.048,.036), (8,.34,.078), (15,.965,.105),
             (22,1.748,.114), (30,2.489,.054), (35,2.649,.011),
             (39,2.674,.002), (44,2.728,0.), (51,2.65,0.))
    for (a,x,dx),(b,y,dy) in zip(marks,marks[1:]):
        if f<=b:
            t=(f-a)/(b-a)
            return mix(x,y,ease(0,1,t)) + (b-a)*t*(1-t)*((1-t)*dx-t*dy)
    return 2.65


def foot(rest,side,k,f):
    # Contact frames are shared with ListenerCue. Lift the heel around
    # the sole, then bring the ankle forward with the toes trailing.
    marks = ([(0,8,.515,.14),(13,22,2.085,.325),(30,39,2.38,.098)] if k==1 else
             [(6,15,1.253,.269),(20,30,2.938,.305)])
    start = pitch = lift = out = 0.
    for a,b,target,high in marks:
        if f >= b:
            start = target
            continue
        if f < a: break
        t = (f-a)/(b-a)
        mid = sin(pi*t)**2
        push = ease(0,.27,t)*(1-ease(.34,.935,t))
        pitch = high*193*push - 6*sin(pi*ease(.73,1,t))
        lift = high * sin(pi*ease(.08,1,t)) * (.68+.32*push)
        start = mix(start,target,ease(.16,.98,t)) - high*.34*sin(pi*ease(.05,.46,t))
        out = .046*mid
        break
    ankle = rest[side+'Foot']
    pivot = rest[side+'Toes'].copy()
    pivot.z=0.
    pos = pivot + turn(0,pitch) @ (ankle-pivot)
    pos += V((k*out,-start,lift))
    return pos,0,pitch


def sample(rest,label,t):
    # Phases join at identical endpoints. The ear snaps first, then the
    # rib cage follows. Both shoes stay planted through the reaction.
    idle = label=='Nasluch'
    phase = tau*t/4.4 if idle else 0
    breath = sin(phase*2)*.7+sin(phase)*.3
    r = 0 if idle else t if label=='Reakcja' else 1.
    f = t*FPS if label=='Szarza' else 0.
    catch = ease(.09,.30,r)
    snap = catch - .22*ease(.30,.46,r) + .09*ease(.46,.61,r)
    coil = ease(.52,1,r)
    spring = ease(0,7,f)
    braking = ease(22,34,f)
    attack = ease(31,42,f) - .34*ease(44,53,f)
    wind = coil*(1-spring)
    stride = ease(0,6,f)*(1-ease(26,37,f))
    cycle = pi*(f-7.5)/7.35
    swing = stride*cos(cycle)
    settle = sin(pi*ease(29,40,f))
    hip = rest['Hips'] + V((.014*sin(phase)+.029*wind-.028*swing-.025*braking,
        -path(f)+.018*wind, -.027+.003*breath-.124*wind-.047*spring
        -.034*stride*sin(2*cycle)-.073*settle-.052*braking-.027*attack))
    yaw = 1.4*sin(phase) - 6*wind+10*swing-8*braking+17*attack
    lean = 7+1.15*breath+21*wind+20*stride+9*braking+14*attack
    p={'Hips':turn(-7*swing-3*wind,4*coil,2*swing)}
    feet = {k:foot(rest,side,k,f) for side,k in SIDES}
    legs(rest,p,hip,feet,1.)
    for name,w in [('Spine',.29),('Chest',.64),('UpperChest',1.)]:
        p[name]=turn(yaw*w,lean*w,2.2*sin(phase)-3.4*swing+4*wind)
    roll = 9+4*sin(phase)-49*snap+26*coil+9*spring+2*swing-10*attack
    nod = 12+1.7*breath-18*catch+11*coil+3*stride*sin(2*cycle)
    aim = -9+3*sin(phase)+24*snap-12*coil+4*swing
    p['Neck']=turn(.52*aim+.48*yaw,.48*lean+.52*nod,.53*roll)
    p['Head']=turn(aim,nod,roll)
    for side,k in SIDES:
        p[side+'Shoulder']=turn(yaw,lean,3*k*catch-3*swing)
        # Counter-rotate the shoulders. The right hand shoots out last,
        # missing the operator as the forward foot checks the momentum.
        reach = attack if k==-1 else .27*attack
        recoil = k*swing
        rear = 5+1.7*breath+13*wind+25*k*wind+20*stride+49*recoil+6*braking
        fore = -9+1.4*breath-18*coil+22*k*wind-34*stride+52*recoil-11*braking
        joints = [side+n for n in ('UpperArm','LowerArm','Hand','MiddleProximal')]
        for idx,(pitch,spread,twist) in enumerate((
            (mix(rear,-79,reach),.245+.15*coil-.23*reach,9),
            (mix(fore,-104,reach),.055+.065*coil-.26*reach,17),
            (mix(fore+7-12*stride*sin(cycle)*k,-94,reach),.055-.17*reach,20+44*reach))):
            a,b=joints[idx:idx+2]
            axis = rest[b]-rest[a] if b in rest else rest[side+'Hand']-rest[side+'LowerArm']
            rad = radians(pitch)
            direction = V((k*spread,sin(rad),-cos(rad))).normalized()
            rot = Q((1,0,0),rad) @ axis.rotation_difference(-UP)
            p[a] = Q(direction,radians(k*twist)) @ (rot@axis).rotation_difference(direction) @ rot
        for n,finger in enumerate(('Index','Middle','Ring','Little')):
            q=p[side+'Hand']
            for j,part in enumerate(('Proximal','Intermediate','Distal')):
                # The ring and little fingers share a narrow web of triangles.
                flex=11+2*min(n,2)+8*coil+4*stride+8*sin(pi*catch)-16*reach+7*attack*j
                if n >= 2: flex *= .72
                q=q @ Q((0,1,0),radians(k*flex))
                p[side+finger+part]=q
    return hip,p


def smooth_weights(m):
    # Soften the abrupt weight boundaries across the webbed fingertips
    # and under the sleeves. Do not mix weights between disjoint surfaces.
    verts=m.data.vertices
    weights=np.zeros((len(verts),len(m.vertex_groups)))
    for v in verts:
        for g in v.groups: weights[v.index,g.group]=g.weight
    x,y,z=np.array([v.co[:] for v in verts]).T
    hands=abs(x)>.705
    sleeve=(abs(x)>.13)&(abs(x)<.31)&(z>1.31)&(z<1.53)
    a,b=np.array([e.vertices[:] for e in m.data.edges]).T
    src,dst=np.r_[a,b],np.r_[b,a]
    take=(hands|sleeve)[dst]
    src,dst=src[take],dst[take]
    count=np.bincount(dst,minlength=len(verts))
    for i in range(5):
        ids=np.flatnonzero((count>0)&(hands|(sleeve&(i<2))))
        total=np.zeros_like(weights)
        np.add.at(total,dst,weights[src])
        weights[ids]=.48*weights[ids]+.52*total[ids]/count[ids,None]
    for idx in np.flatnonzero(count).tolist():
        ids=weights[idx].argsort()[-4:]
        ids=ids[weights[idx,ids]>.001]
        if not len(ids): continue
        norm=weights[idx,ids].sum()
        for j in [g.group for g in verts[idx].groups]:
            m.vertex_groups[j].remove([idx])
        for j in ids.tolist():
            m.vertex_groups[j].add([idx],float(weights[idx,j]/norm),'REPLACE')


def build(source, out):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene
    s.render.fps=FPS
    bpy.ops.import_scene.fbx(filepath=str(source),use_anim=False,use_image_search=False)
    m,=[o for o in s.objects if o.type=='MESH']
    rig,=[o for o in s.objects if o.type=='ARMATURE']
    assert rig.data.bones.get('Hips') and m.modifiers[0].object==rig
    corners=[m.matrix_world@V(v) for v in m.bound_box]
    floor=min(v.z for v in corners)
    scale=HEIGHT/(max(v.z for v in corners)-floor)
    basis=M.Scale(scale,4)@M.Translation((0,0,-floor))
    mesh,arm=m.matrix_world.copy(),rig.matrix_world.copy()
    m.parent=None
    m.matrix_parent_inverse=M.Identity(4)
    for o,mat in ((m,mesh),(rig,arm)):
        o.data.transform(basis@mat)
        o.matrix_world=M.Identity(4)
    m.parent=rig
    m.name='Nasluchujacy'
    rig.name='Szkielet'
    bpy.context.view_layer.update()
    smooth_weights(m)
    tex=next(n for n in m.active_material.node_tree.nodes if n.type=='TEX_IMAGE')
    path=out/('Nasluchujacy_Kolor.'+('png' if tex.image.file_format=='PNG' else 'jpg'))
    path.write_bytes(tex.image.packed_file.data)
    tex.image=bpy.data.images.load(str(path),check_existing=False)
    rig.animation_data_create()
    for label,frames in TAKES:
        bake(rig,m,label,frames,sample)
    # The walking baker plants the lowest sole on every frame. In Szarza
    # both shoes leave the floor briefly between toe-off and impact.
    # One free frame between two contacts, with a ballistic rise of g*dt²/2.
    assert rig.animation_data.action.name == 'Szarza'
    hips = rig.pose.bones['Hips']
    rise = hips.bone.matrix_local.to_quaternion().inverted() @ (UP * (4.905 / FPS**2))
    for frame in (7,14,21):
        s.frame_set(frame)
        hips.location += rise
        hips.keyframe_insert('location',frame=frame,group='Hips')
    for tag,pos in [('Sole',(0,0,0)),('Vertical',(0,0,1)),('Forward',(0,-1,0))]:
        marker=bpy.data.objects.new(tag,None)
        bpy.context.collection.objects.link(marker)
        marker.location=pos
    rig.animation_data.action=None
    for bp in rig.pose.bones: bp.matrix_basis=M.Identity(4)
    bpy.context.view_layer.update()
    dest=out/'Nasluchujacy.fbx'
    bpy.ops.export_scene.fbx(filepath=str(dest),axis_forward='-Z',axis_up='Y',
        object_types={'ARMATURE','MESH','EMPTY'},use_mesh_modifiers=False,
        add_leaf_bones=False,apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,bake_anim_step=1.,bake_anim_simplify_factor=0.,
        path_mode='STRIP',embed_textures=False)
    portable(dest,path.name.encode())
    print(dest,len(m.data.polygons),'triangles',len(rig.data.bones),'bones',HEIGHT,'metres')


if __name__=='__main__':
    build(SOURCE,OUT)
