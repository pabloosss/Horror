"""Generate Marian V2. Blender 4.3.2, metres. Front = -Y, up = Z.
blender -b --factory-startup --python-exit-code 1 -t 6 -P Modele/Animacje/marian_v2.py
Run on the unmodified Meshy source. Shape keys and facial landmarks are in mm.
"""
from pathlib import Path
import math
import shutil
import sys
import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix
from math import sin, cos, pi

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
sys.dont_write_bytecode = True
from marian_ruch import animate
from fbx_paths import portable

SOURCE = HERE.parent/'Meshy'/'MarianV2'
OUT = HERE.parents[1]/'Horror'/'Assets'/'Resources'/'Marian'
NAME = 'MarianV2'
EYES = (0, -.057, 1.631)
def smooth(a,b,t):
    f=np.clip((t-a)/(b-a),0,1)
    return (3-2*f)*f*f

def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE/'Zrodlo.fbx'),use_image_search=False,use_anim=False)
    m,rig=(next(o for o in bpy.context.scene.objects if o.type==t) for t in ('MESH','ARMATURE'))
    assert len(rig.data.bones)==52 and len(m.data.polygons)==28437
    mat,arm=m.matrix_world.copy(),rig.matrix_world.copy()
    m.parent=None
    m.matrix_parent_inverse=Matrix.Identity(4)
    for obj,world in [(m,mat),(rig,arm)]:
        obj.data.transform(world)
        obj.matrix_world=Matrix.Identity(4)
    m.parent=rig
    m.name=m.data.name=NAME
    rig.name=rig.data.name='Szkielet'
    bpy.context.view_layer.update()
    tex=next(n.image for n in m.active_material.node_tree.nodes if n.type=='TEX_IMAGE')
    (OUT/(NAME+'_Kolor.png')).write_bytes(tex.packed_file.data)
    shutil.copyfile(OUT/(NAME+'_Kolor.png'), SOURCE/(NAME+'_Kolor.png'))
    shutil.copyfile(SOURCE/'Portret.png', OUT/(NAME+'_Twarz.png'))
    bpy.context.view_layer.objects.active=rig
    bpy.ops.object.mode_set(mode='EDIT')
    for s,off in [('EyeCentre',(0,0,0)),('EyeAxis',(0,-.045,0)),('EyeUp',(0,0,.045))]:
        b=rig.data.edit_bones.new(s)
        b.head=Vector(EYES)+Vector(off)
        b.tail=b.head+Vector((0,0,.015))
        b.parent=rig.data.edit_bones['Head']
        b.use_deform=False
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=m
    m.select_set(True)
    if m.data.has_custom_normals:bpy.ops.mesh.customdata_custom_splitnormals_clear()
    return m,rig

def build_surface(m):
    bm=bmesh.new()
    bm.from_mesh(m.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1.e-6)
    edges=[e for e in bm.edges if all(v.co.z>1.514 and v.co.y<-.028 and abs(v.co.x)<.083 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm,edges=edges,cuts=1,use_grid_fill=True)
    vs=[v for v in bm.verts if v.co.z>1.515 and v.co.y<-.022 and abs(v.co.x)<.09]
    for _ in range(2):
        bmesh.ops.smooth_vert(bm,verts=vs,factor=.31,use_axis_x=True,use_axis_y=True,use_axis_z=True)
    # Part the two lip surfaces. Keep the corners connected to the cheeks.
    def near(v):
        return abs(v.co.x)<.035 and 1.548<v.co.z<1.582 and v.co.y<-.036
    geom=[v for v in vs if near(v)]+[e for e in bm.edges if all(near(v) for v in e.verts)]
    geom+=[f for f in bm.faces if all(near(v) for v in f.verts)]
    cut=bmesh.ops.bisect_plane(bm,geom=geom,dist=1e-6,plane_co=(0,0,1.56595),plane_no=(0,0,1))
    seam=[e for e in cut['geom_cut'] if isinstance(e,bmesh.types.BMEdge) and abs((e.verts[0].co.x+e.verts[1].co.x)*.5)<.024]
    assert len(seam)>4
    bmesh.ops.split_edges(bm,edges=seam)
    for v in bm.verts:
        if near(v) and abs(v.co.z-1.56595)<2e-6:
            side=np.mean([f.calc_center_median().z for f in v.link_faces])
            v.co.z+=.00016*(1 if side>1.56595 else -1)
    # Recess the baked eyeballs. Two independent curved eyes with their own
    # pupils and lids are built inside the sockets below.
    for v in bm.verts:
        x,y,z=v.co*1000
        r=((abs(x)-31)/18.5)**2+((z-1631)/8.5)**2
        if r<1.25 and y<-44:
            v.co.y+=.007*smooth(1.25,.25,r)
    parts={}
    def point(p,kind,shade=(0.,0.,0.),**extra):
        v=bm.verts.new(Vector(p)*.001)
        parts[v]=(kind,shade,extra)
        return v
    def grid(rows):
        for a,b in zip(rows,rows[1:]):
            for x1,x2,x3,x4 in zip(a,a[1:],b[1:],b):
                f=bm.faces.new((x1,x2,x3,x4))
                f.normal_update()
                if f.normal.y>0:f.normal_flip()
    def ellipsoid(c,r,kind,col,res=18,**extra):
        verts=bmesh.ops.create_uvsphere(bm,u_segments=res,v_segments=12,radius=1.)['verts']
        for v in verts:
            u=v.co.copy()
            v.co=Vector([c[i]+r[i]*u[i] for i in range(3)])*.001
            parts[v]=(kind,col,extra)
    for sign in (-1,1):
        cx=31.*sign
        # The white surface and concentric iris are separate shells. Their
        # insertion is slightly curved so the lids lie on top at every gaze.
        def eyey(dx,dz):
            return -59.15 + .017*dx**2 + .028*dz**2 + sign*.097*dx
        ellipsoid((cx,-48.9,1631),(15.5,10.45,10.5),'eye',(.47,.415,.375),res=32,sign=sign)
        rings=[]
        for rad,shade in [(0.01,(.004,.003,.003)),(1.6,(.004,.003,.003)),(1.88,(.053,.022,.007)),(4.4,(.104,.050,.014)),(5.04,(.032,.016,.009)),(5.36,(.016,.009,.006))]:
            ring=[]
            for j in range(40):
                t=2*pi*j/40
                dx=rad*cos(t);dz=rad*sin(t)
                grain=1+(.25*sin(j*36)+.18*cos(j*61))*(rad>1.8)
                ring.append(point((cx+dx,min(eyey(dx,dz),-59.6+.02*dx*dx+.030*dz*dz)-.35,1631+dz),
                          'iris',tuple(p*grain for p in shade),dx=dx,dz=dz,r=rad,sign=sign))
            rings.append(ring+[ring[0]])
        grid(rings)
        ellipsoid((cx-1.22,-60.25,1632.25),(.55,.21,.56),'spark',(.94,.91,.85),res=10,sign=sign)
        for upper in (True,False):
            rows=[]
            for q in np.linspace(0,1,7):
                row=[]
                for dx in np.linspace(-18,18,31):
                    arc=max(0.,1-(dx/15.75)**2)**.78
                    # Meet at the outer corner and wrap behind the white of the
                    # eye, including in profile when the lids are fully closed.
                    outer=sign*dx
                    gap=1.-smooth(13,15.75,outer)
                    z0=1631+(.4 if upper else -.25)*gap+arc*(3.92 if upper else -3.60)
                    z1=1631+(12.1 if upper else -11.8)
                    z=z0+q*(z1-z0)
                    depth=eyey(dx,z-1631)-2.40
                    # At both corners blend smoothly into the surrounding skin.
                    depth=min(depth,-61.9+.019*dx**2+.005*(z-1631)**2)
                    depth+=9.1*q*q+6.6*smooth(13,18,abs(dx))
                    depth+=9.*smooth(15.72,18,outer)
                    close=(1630.45+(.0 if upper else .24)-z0)*(1-q)
                    row.append(point((cx+dx,depth,z),'lid',sign=sign,upper=upper,q=q,dx=dx,
                                     close=close,uvz=z,arc=arc))
                rows.append(row)
            grid(rows)
    ellipsoid((0,-47,1564),(33,11,26),'cavity',(.006,.001,.001))
    ellipsoid((0,-60,1554),(18,6,6),'tongue',(.145,.033,.036))
    for sign in (-1,1):
        for level in (1,-1):
            for i,dx in enumerate([3.9,11.3,17.9,23.5]):
                # Rounded incisors. A separate lower row travels with the jaw.
                x=dx*sign
                y=-71.5+.019*x*x+(level<0)*2.7
                z=1566+(2.65 if level>0 else -5.8)+level*.003*x*x
                kind='upper' if level>0 else 'lower'
                color=(.46,.395,.32) if level>0 else (.225,.186,.155)
                ellipsoid((x,y,z),([4.3,3.8,3.4,3.1][i],2.65,5.75),kind,color,res=12,fang=i==2)
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3])
    deform=bm.verts.layers.deform.verify()
    for v in bm.verts:
        if v.co.z>1.520:
            v[deform].clear()
            v[deform][m.vertex_groups['Head'].index]=1.
    bm.verts.index_update()
    pa={v.index:props for v,props in parts.items()}
    for f in bm.faces:f.smooth=True
    bm.to_mesh(m.data)
    bm.free()
    m.data.update()
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL',limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    return pa

def project(m,parts):
    mesh=m.data
    xyz=np.array([v.co[:] for v in mesh.vertices])*1000
    x,y,z=xyz.T
    zc=(1499,1518,1537,1555,1562,1565.95,1568,1578,1589,1594,1601,1616,1631,1650,1672,1692,1716,1730)
    row=(1303,1225,1155,1040,993,969,953,905,848,815,780,677,574,469,343,234,98,36)
    x0=np.interp(z,(1518,1567,1593,1614,1632,1694),(653,653,653,641,639,624))
    scale=np.interp(z,(1518,1555,1576,1594,1615,1631,1690),(6,6.6,6.9,6.58,6.29,6.24,6.28))
    u=(x0+scale*x)/1254
    v=1-(np.interp(z,zc,row)+x*np.interp(z,(1550,1570,1610,1632,1660),(-.035,-.035,-.18,-.247,-.12)))/1254
    mask=smooth(1510,1537,z)*smooth(1722,1687,z)*smooth(79,56,np.abs(x))*smooth(-7,-47,y)
    socket=np.exp(-((abs(x)-31)/17)**2-((z-1631)/10)**2)
    face=smooth(1460,1530,z)*smooth(115,79,np.abs(x))
    # Keep bright moustache tips on the upper side when the jaw drops.
    v-=.008*smooth(1554,1565.7,z)*(z<1565.95)*smooth(34,22,abs(x))
    uv=np.column_stack((u,v))
    # Separate tear tracks and split corners of the mouth. The fourth mask
    # lives on the vertices, so it travels with the skin in both renderers.
    track=abs(x)-32-1.6*np.sin((z-1620)*.24)-.9*np.sin((z-1620)*.54)
    drop=np.maximum(np.exp(-((track+4)/3.2)**2),np.exp(-((track-2)/2.3)**2))
    drops=drop*smooth(1633,1625,z)*smooth(1560+12*np.sign(x),1580+12*np.sign(x),z)
    split=np.exp(-((abs(x)-25+.28*(z-1565))/5)**2-((z-1554)/16)**2)
    rim=np.exp(-((z-1566)/4)**2-(x/30)**4)
    tears=np.minimum(1.,drops+split+.82*rim)*smooth(-28,-53,y)
    rgb=np.column_stack((mask,socket*face,face,tears))
    custom={}
    for i,(kind,col,info) in parts.items():
        if kind=='lid':
            # Don't project the photographed pupil onto a lowering eyelid.
            q=info['q']
            up=info['upper']
            px=(639+6.24*x[i])
            gap=info["arc"]**.5*(1.-q)
            py=574-.247*x[i]+((-28*gap-66*q) if up else (27*gap+70*q))
            uv[i]=(px/1254,1.-py/1254)
            rgb[i]=(1.,socket[i],1.,0.)
        else:
            custom[i]=col[:2]
            uv[i]=(col[2],-1.)
            rgb[i]=(0.,float(kind in ('iris','eye')),1.,0.)
    # Use two UV channels, not a second low-resolution bake of the portrait.
    detail=mesh.uv_layers.new(name='Portret')
    main=mesh.uv_layers[0]
    for loop in mesh.loops:
        i=loop.vertex_index
        detail.data[loop.index].uv=uv[i]
        if i in custom:main.data[loop.index].uv=custom[i]
    attr=mesh.color_attributes.new('Maska','FLOAT_COLOR','POINT')
    attr.data.foreach_set('color',rgb.astype(np.float32).ravel())
    mesh.color_attributes.active_color=attr
    return xyz

def face_keys(m,parts,xyz):
    m.shape_key_add(name='Basis',from_mix=False)
    x,y,z=xyz.T
    d=abs(x)
    front=smooth(-4,-58,y)*smooth(86,57,d)*smooth(1470,1527,z)
    lip=z-1565.95
    fall=smooth(19,40,d)
    lower=front*smooth(.10+17*fall,-.10-17*fall,lip)
    lower*=1-.80*smooth(1554,1566,z)*smooth(14,32,d)
    jaw=lower*(.63+.37*np.exp(-(d/22)**2))
    lips=np.exp(-(d/25)**2-(lip/11)**2)*front
    def feature(w,h,cx,cz):
        return np.exp(-((d-cx)/w)**2-((z-cz)/h)**2)*front
    brow=feature(24,10,31,1650)
    cheeks=feature(24,20,43,1599)
    corners=feature(14,10,23,1565)
    socket=feature(19,12,31,1631)
    chin=feature(44,23,0,1537)
    def delta(dx=0.,dy=0.,dz=0.):
        return np.column_stack([np.broadcast_to(k,x.shape) for k in (dx,dy,dz)])
    changes={
        'Open':delta(.045*x*lips,.16*jaw*10,-10*jaw+1.4*lips*smooth(-.1,.1,lip)),
        'Close':delta(0,-.8*lips,-.48*lips*np.sign(lip)),
        'Round':delta(-.55*x*lips,-5.7*lips, -8*jaw+1.1*lips*np.sign(lip)),
        'Wide':delta(6*np.sign(x)*corners,.3*lips,-2.4*jaw),
        'Teeth':delta(0,1.3*lips,2.1*lips*np.sign(lip)),
        'JawForward':delta(0,-6*lower,-.6*lower),
        'Frown':delta(-np.sign(x)*3.2*brow,-1.6*brow,-3.3*brow),
        'BrowUp':delta(0,-.6*brow,5.2*brow),
        'Cheek':delta(np.sign(x)*1.8*cheeks,-3.1*cheeks,3.8*cheeks),
        'Fear':delta(0,1.2*cheeks,5*brow-4*corners-4*jaw),
        'Monster':delta(np.sign(x)*(8*corners-8*cheeks-3*chin),
                        8.5*cheeks-2.8*brow-2.1*chin+3*socket, -12*chin-17*jaw+6*corners-5*brow),
    }
    for s,k in ((1,'L'),(-1,'R')):
        side=smooth(-5,9,x*s)
        changes['Smile'+k]=delta(3.2*s*corners*side,-.7*cheeks*side,(5.6*corners+2.6*cheeks)*side)
        changes['Blink'+k]=delta(0,0,-.7*socket*side)
    for k in ('Pupil','LookLeft','LookRight','LookUp','LookDown','Tongue'):
        changes[k]=delta()
    for i,(kind,_,a) in parts.items():
        for value in changes.values():value[i]=0
        if kind=='lid':
            dz=a['close']
            blink='BlinkL' if a['sign']==1 else 'BlinkR'
            changes[blink][i]=(0,-.9*(1-a['q']),dz)
            rel=(1-a['q'])*a['arc']*(1 if a['upper'] else -1)
            changes['Fear'][i]=(0,0,1.2*rel)
            changes['Monster'][i]=(0,0,2.1*rel)
        if kind in ('iris','spark'):
            xx,zz=x[i]-a['sign']*31,z[i]-1631
            for key,dx,dz in [('LookLeft',3.2,0),('LookRight',-3.2,0),('LookUp',0,1.65),('LookDown',0,-2)]:
                changes[key][i]=(dx, .021*(dx*dx+2*xx*dx)+.027*(dz*dz+2*zz*dz)-.31,dz)
            if kind=='iris' and a['r']<2.1:
                changes['Pupil'][i]=(.82*xx,0,.82*zz)
        if kind in ('lower','tongue'):
            changes['Open'][i]=(0,1.7,-10)
            changes['Round'][i]=(0,1,-8)
            changes['JawForward'][i]=(0,-4,0)
            changes['Fear'][i]=(0,0,-4)
            changes['Monster'][i]=(0,.6,-18.)
            if kind=='tongue':changes['Tongue'][i]=(0,-12,4)
        if kind in ('upper','lower'):
            changes['Teeth'][i]=(0,-.9,-1 if kind=='upper' else 1)
            if a['fang']:
                anchor=1574 if kind=='upper' else 1556
                sharpen=smooth(2,9,abs(z[i]-anchor))
                changes['Monster'][i]=((np.sign(x[i])*17.9-x[i])*.82*sharpen,-1.2,
                                        (z[i]-anchor)*.96-(18 if kind=='lower' else 0))
    for name,val in changes.items():
        key=m.shape_key_add(name=name,from_mix=False)
        key.data.foreach_set('co',((xyz+val)*.001).astype(np.float32).ravel())
        key.value=0.
    m.data.update()

def material(m):
    mat=m.active_material
    mat.name=NAME
    nt=mat.node_tree
    nt.nodes.clear()
    def node(t,x,y):
        n=nt.nodes.new("ShaderNode"+t)
        n.location=(x,y)
        return n
    def link(a,b):nt.links.new(a,b)
    def mix(f,a,b,x,y):
        n=node('MixRGB',x,y)
        link(f,n.inputs[0]);link(a,n.inputs[1]);link(b,n.inputs[2])
        return n.outputs[0]
    uv=node('UVMap',-950,340)
    uv.uv_map='UVMap'
    sec=node('UVMap',-950,-50)
    sec.uv_map='Portret'
    mask=node('VertexColor',-560,-410)
    mask.layer_name='Maska'
    sep=node('SeparateXYZ',-330,-410)
    link(mask.outputs[0],sep.inputs[0])
    def texture(name,uv,y):
        t=node('TexImage',-660,y)
        filename='Portret.png' if name=='Twarz' else NAME+'_Kolor.png'
        t.image=bpy.data.images.load(str(SOURCE/filename),check_existing=False)
        link(uv.outputs[0],t.inputs[0])
        return t.outputs[0]
    base=texture('Kolor',uv,600)
    photo=texture('Twarz',sec,290)
    col=mix(sep.outputs[0],base,photo,-100,440)
    a=node('SeparateXYZ',-600,-90)
    b=node('SeparateXYZ',-600,-245)
    link(uv.outputs[0],a.inputs[0]);link(sec.outputs[0],b.inputs[0])
    solid=node('CombineXYZ',-315,-60)
    link(a.outputs[0],solid.inputs[0]);link(a.outputs[1],solid.inputs[1]);link(b.outputs[0],solid.inputs[2])
    which=node('Math',-120,-130)
    which.operation='LESS_THAN'
    link(b.outputs[1],which.inputs[0]);which.inputs[1].default_value=-.5
    main=mix(which.outputs[0],col,solid.outputs[0],130,290)
    # Editable preview of the same four masks used by MarianSkin.shader.
    # The driver is restricted to this material. It never writes to the rig.
    def rgb(color,x,y):
        n=node('RGB',x,y)
        n.outputs[0].default_value=(*color,1)
        return n.outputs[0]
    def multiply(left,right,x,y):
        n=node('MixRGB',x,y)
        n.blend_type='MULTIPLY'
        n.inputs[0].default_value=1
        link(left,n.inputs[1]);link(right,n.inputs[2])
        return n.outputs[0]
    gray=node('RGBToBW',360,550)
    link(main,gray.inputs[0])
    cool=mix(sep.outputs[2],rgb((.28,.31,.34),140,-200),rgb((.95,1.14,1.19),140,-440),375,-125)
    under=multiply(gray.outputs[0],cool,570,340)
    deep=node('Math',590,40)
    deep.operation='MULTIPLY'
    deep.use_clamp=True
    link(sep.outputs[1],deep.inputs[0]);deep.inputs[1].default_value=1.6
    pale=mix(deep.outputs[0],under,rgb((.004,.003,.004),580,-210),805,310)
    stained=mix(mask.outputs[1],pale,rgb((.022,.001,.002),795,20),1020,310)
    eyes=mix(sep.outputs[1],solid.outputs[0],rgb((.002,.002,.003),830,-260),1030,-130)
    horror=mix(which.outputs[0],stained,eyes,1255,300)
    amount=node('Value',1230,510)
    amount.label='Monster'
    driver=amount.outputs[0].driver_add("default_value").driver
    driver.type='AVERAGE'
    var=driver.variables.new()
    var.type='SINGLE_PROP'
    var.targets[0].id_type='KEY'
    var.targets[0].id=m.data.shape_keys
    var.targets[0].data_path='key_blocks["Monster"].value'
    finish=mix(amount.outputs[0],main,horror,1460,310)
    bs=node('BsdfPrincipled',1680,290)
    bs.inputs['Roughness'].default_value=.79
    bs.inputs['Specular IOR Level'].default_value=.15
    link(finish,bs.inputs[0])
    dest=node('OutputMaterial',1980,290)
    link(bs.outputs[0],dest.inputs[0])
    return main,bs,nt

def editing_groups(m,parts,xyz):
    # Blender-only selection sets. They are never used as skin weights.
    labels={'cavity':'Jama ustna','tongue':'Jezyk','upper':'Gorne zeby','lower':'Dolne zeby',
            'iris':'Teczowka','eye':'Galka','spark':'Odblask','lid':'Powieka'}
    indices={}
    for i,(kind,_,data) in parts.items():
        name=labels[kind]
        if kind=='lid':name+=' gorna' if data['upper'] else ' dolna'
        if 'sign' in data:name+='.L' if data['sign']>0 else '.R'
        indices.setdefault(name,[]).append(i)
        if data.get('fang'):indices.setdefault('Kly',[]).append(i)
    for i,(x,y,z) in enumerate(xyz):
        if i in parts or y>-47:continue
        if abs(x)<32 and 1559<z<1571:
            indices.setdefault('Warga gorna' if z>1565.95 else 'Warga dolna',[]).append(i)
        if abs(x)<41 and 1566<z<1589 and y<-65:indices.setdefault('Wasy',[]).append(i)
        if 9<abs(x)<54 and 1640<z<1659:indices.setdefault('Brwi',[]).append(i)
    for name,ids in indices.items():
        m.vertex_groups.new(name="Edytuj - "+name).add(ids,1.,'REPLACE')
    m.vertex_groups.active_index=m.vertex_groups['Edytuj - Warga dolna'].index
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=m
    m.select_set(True)
    m.active_shape_key_index=1
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.overlay.show_overlays=False
            space.shading.type='MATERIAL'
            space.region_3d.view_distance=.36
            space.region_3d.view_rotation=(.70710678,.70710678,0,0)
            space.region_3d.view_perspective='ORTHO'
            space.region_3d.view_location=(0,-.045,1.61)
        if area.type=='PROPERTIES':area.spaces.active.context='DATA'


def build():
    m,rig=load()
    parts=build_surface(m)
    xyz=project(m,parts)
    face_keys(m,parts,xyz)
    material(m)
    print('Mesh',len(m.data.vertices),len(m.data.polygons),'keys',list(m.data.shape_keys.key_blocks.keys()),flush=True)
    for tag,pos in [('Sole',(0,0,0)),('Vertical',(0,0,1)),('Forward',(0,-1,0))]:
        marker=bpy.data.objects.new(tag,None)
        bpy.context.collection.objects.link(marker)
        marker.location=pos
    if '--draft' not in sys.argv:
        animate(rig,m)
    bpy.context.scene.render.fps=30
    bpy.context.scene.frame_set(0)
    bpy.context.scene.frame_end=180
    bpy.context.preferences.filepaths.save_version=0
    # Blender stores relative references to both editable PNGs beside the project.
    if '--draft' in sys.argv:
        bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'proba.blend'),compress=True)
        return
    editing_groups(m,parts,xyz)
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/(NAME+'.blend')),compress=True)
    for group in list(m.vertex_groups)[::-1]:
        if group.name.startswith('Edytuj - '):m.vertex_groups.remove(group)
    m.active_shape_key_index=0
    # Only the single diffuse texture is needed by stock FBX viewers.
    # The Unity material restores the second UV layer and the packed vertex masks.
    mat=m.active_material
    nt=mat.node_tree
    bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    tex=next(n for n in nt.nodes if n.type=='TEX_IMAGE' and 'Kolor' in n.image.name)
    nt.links.new(tex.outputs[0],bs.inputs[0])
    dest=OUT/(NAME+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(dest),axis_forward='-Z',axis_up='Y',
        object_types={'ARMATURE','MESH','EMPTY'}, use_mesh_modifiers=False,
        add_leaf_bones=False,apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,
        bake_anim_step=1.,bake_anim_simplify_factor=0.,colors_type='LINEAR',
        path_mode='STRIP',embed_textures=False)
    portable(dest,(NAME+'_Kolor.png').encode())
    print('Saved',dest)

if __name__=='__main__':build()
