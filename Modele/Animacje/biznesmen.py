"""Build both variants from the original Unity passenger (Blender 4.3).
blender -b -t 6 --python-exit-code 1 -P Modele/Animacje/biznesmen.py
The suit and both hands retain the original binding. World units are metres.
"""
from pathlib import Path
import sys
import random
from math import sin, cos, pi, exp
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
sys.dont_write_bytecode = True
OUT = HERE.parents[1]/'Horror/Assets/Resources/Guests'
DEMON = 'BiznesmenDemon'
COLOR = DEMON+'_Kolor.png'


def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(OUT/'Biznesmen.fbx'),use_image_search=False,use_anim=False)
    body = next(o for o in bpy.data.objects if o.type == 'MESH')
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    assert len(body.data.polygons) == 7823 and len(rig.data.bones) == 52
    return body,rig


def ease(a,b,x):
    t = min(1., max(0., (x-a)/(b-a)))
    return t*t*(3-2*t)


def profile(x, keys):
    return float(np.interp(x,*zip(*keys)))


def width(z):
    return profile(z, [(1.151,.005),(1.19,.023),(1.24,.043),(1.30,.059),
                       (1.365,.068),(1.407,.060),(1.44,.044),(1.465,.025),(1.481,.004)])


def depth(z):
    return profile(z,[(1.151,.149),(1.22,.147),(1.27,.144),(1.32,.132),(1.36,.117),
                      (1.40,.091),(1.43,.078),(1.462,.058),(1.481,.058)])


def chest(z):
    # Weights follow the original tie. Keep the fangs rigid at their roots.
    h = .60*ease(1.429,1.485,z)
    n = .28*ease(1.392,1.463,z)
    s = .25*ease(1.246,1.15,z)
    c = .73*ease(1.344,1.162,z)
    return {k:v for k,v in [('Spine',s),('Chest',c),('UpperChest',1-h-n-s-c),
                            ('Neck',n),('Head',h)] if v>0}


def col(hexcode):
    return V(tuple((v/255.)**2.2 for v in bytes.fromhex(hexcode)))


def shade(t,keys):
    for (a,c),(b,d) in zip(keys,keys[1:]):
        if t<=b: return col(c).lerp(col(d),max(0.,(t-a)/(b-a)))
    return col(keys[-1][1])


def claws(body, rig):
    """Yield bone, root, point, dorsal direction and half-width, in world space.

    The root sits 3 mm beneath the nail bed to avoid a seam when fingers curl.
    Bow the centreline ~6 mm towards 'up' at its midpoint, taper towards tip.
    Use weight 1 on the named distal phalanx for all points of a nail.
    """
    skin = BVHTree.FromPolygons([body.matrix_world @ v.co for v in body.data.vertices],
                                [p.vertices[:] for p in body.data.polygons])
    # Palm-down bind pose. Values locate each nail bed inside the terminal
    # phalanx on this particular mesh, irrespective of differing bone lengths.
    for side, sign in (('Left', 1), ('Right', -1)):
        for finger, x, y, z, width, length in (
                ('Index', 858., 42., 1344., 7.0, 34.),
                ('Middle', 866., 64., 1346., 7.4, 39.),
                ('Ring', 861., 89., 1345., 6.7, 35.),
                ('Little', 847. if sign > 0 else 844., 111., 1347., 5.3, 27.),
                ('Thumb', 763., 1., 1321., 7.8, 32.)):
            joint = side + finger + 'Distal'
            assert joint in rig.data.bones and joint in body.vertex_groups
            if finger == 'Thumb':
                axis = V((sign, -.46, -.19)).normalized()
                dorsal = V((-.31*sign, -.92, .48))
            else:
                axis = V((sign, -.04 if finger == 'Index' else 0., -.08)).normalized()
                dorsal = V((0., 0., 1.))
            up = (dorsal - axis * dorsal.dot(axis)).normalized()
            mid = V((x*sign, y, z)) * .001
            point, normal, face, dist = skin.ray_cast(mid + .022*up, -up, .022)
            if point is None or normal.dot(up) < .4:
                raise ValueError('Missing nail bed: ' + joint)
            base = point - .003*up
            tip = base + .001*length*axis - .006*up
            yield joint, base, tip, up, .001*width


class Details:
    """One UV island per surface. Top 14% of the atlas is for the new geometry."""
    def __init__(self):
        self.v, self.w, self.colors, self.faces, self.uv = [],[],[],[],[]
        self.slot = 0

    def patch(self,n,m,fn,tile=None,ring=False):
        if tile is None:
            i,j = self.slot%14,self.slot//14
            tile = (.595+.0287*i,.867+.0325*j,.024,.027)
            self.slot+=1
            assert j<4
        x,y,w,h = tile
        def add(i,j):
            a,b=i/n,j/m
            return (x+w*a,y+h*b) if w<=.23 else (x+w*b, y+h*a)
        length=n if ring else n+1
        start=len(self.v)
        for j in range(m+1):
            for i in range(length):
                p,color,weights=fn(i/n,j/m)
                self.v.append(p)
                self.colors.append((*color,1.))
                self.w.append(weights)
        for j in range(m):
            for i in range(n):
                a=start+j*length+i
                b=start+j*length+(i+1)%length
                self.faces.append((a,b,b+length,a+length))
                self.uv.extend((add(i,j),add(i+1,j),add(i+1,j+1),add(i,j+1)))

    def spike(self,base,tip,bow,r,flat,weights,colors):
        axis=(tip-base).normalized()
        up=bow.normalized()
        across=up.cross(axis).normalized()
        up=axis.cross(across)
        def contour(u,t):
            k=2*pi*u
            size=r*max(.014,(1-t**1.25)**.84)
            position=base.lerp(tip,t)+bow*(4*t*(1-t))
            position+=size*(cos(k)*across+flat*sin(k)*up)
            return position,shade(t,colors)*(.91+.09*sin(k)),weights
        self.patch(9,7,contour,ring=True)

    def build(self,body,rig):
        def throat(u,t):
            z=1.151+.330*t
            x=(u-.5)*2.34
            r=abs(x)
            w=width(z)
            ridge=exp(-((r-.882)/.158)**2)
            inner=ease(.03,.81,r)
            fold=.0019*cos(346*z+1.4*x)*ridge
            d=depth(z)+(.015*ridge-.025*(1-inner)-.044*ease(.98,1.17,r)+fold)*min(1,w/.025)
            colors=[(0,'0b0509'),(.53,'17090c'),(.66,'360f14'),(.78,'613138'),
                    (.88,'885756'),(1,'583536'),(1.17,'2b171b')]
            c=shade(r,colors)*(.82+.16*sin(z*340+4*x)+.07*sin(831*z+2*x))
            return V((x*w,-d,z)),c,chest(z)
        self.patch(38,63,throat,(.003,.867,.324,.129))
        rng=random.Random(243)
        ivory=[(0,'492325'),(.15,'835948'),(.34,'c0a485'),(.68,'dfc8a9'),(1,'dfcfb9')]
        for sign in (-1,1):
            for j in range(14):
                z=1.456-.0174*j+sign*.002+rng.uniform(-.0018,.0018)
                w=width(z)
                root=V((sign*.83*w,-depth(z)-.005,z))
                long=min(w*.76,rng.uniform(.023,.037))
                tip=root+V((-sign*long,-.002,rng.uniform(-.019,-.008)+.017*j/13))
                bow=V((sign*.003,-.008,-.002))
                self.spike(root,tip,bow,min(w*.2,rng.uniform(.0077,.0103)),.96,chest(z),ivory)
        # The tongue starts under the upper row and becomes the tie at the tip.
        def tongue(u,t):
            x=2*u-1
            z=1.125+.262*t
            w=profile(t,[(0,.0006),(.094,.021),(.29,.027),(.6,.026),(.86,.019),(1,.007)])
            d=depth(z)+profile(t,[(0,.006),(.4,.014),(.65,.018),(.83,.006),(1,-.036)])
            d+=.007*(1-x*x)-.0026*exp(-(x/.105)**2)*t
            c=shade(t,[(0,'481118'),(.32,'76202c'),(.65,'852f39'),(.87,'57202c'),(1,'190a11')])
            return V((x*w+.003*sin(7*t),-d,z)),c*(1-.63*x*x-.38*exp(-(x/.095)**2)),chest(z)
        self.patch(18,38,tongue,(.332,.867,.257,.129))
        for bone,base,tip,up,r in claws(body,rig):
            self.spike(base,base.lerp(tip,.68),up*.0048,r,.53,{bone:1.},
                       [(0,'67514e'),(.37,'392528'),(.76,'160f16'),(1,'110c0e')])
        # The visible sliver and gold catchlight remain fixed to the skull.
        for x in (-.0358,.0318):
            def eye(u,t):
                k=-2*pi*u
                p=V((x+.0148*t*cos(k),-.0835+.011*t*t,1.607+.0086*t*sin(k)))
                c=shade(t,[(0,'ffffc5'),(.065,'ffe299'),(.15,'a6692e'),(.27,'2b1d17'),(.44,'110b10'),(1,'09070a')])
                return p,c,{'Head':1.}
            self.patch(20,14,lambda u,t:eye(u,.002+.998*t),ring=True)

    def mesh(self,body,shader):
        data=bpy.data.meshes.new('Demon')
        inverse=body.matrix_world.inverted()
        data.from_pydata([inverse@v for v in self.v],[],self.faces)
        data.update()
        for p in data.polygons: p.use_smooth=True
        data.materials.append(shader)
        uv=data.uv_layers.new(name='Atlas')
        for a,b in zip(uv.data,self.uv): a.uv=b
        paint=data.color_attributes.new(name='Pigment',type='FLOAT_COLOR',domain='POINT')
        for i,c in enumerate(self.colors): paint.data[i].color=c
        obj=bpy.data.objects.new('Details',data)
        bpy.context.collection.objects.link(obj)
        obj.matrix_world=body.matrix_world.copy()
        for i,weights in enumerate(self.w):
            for k,w in weights.items():
                group=obj.vertex_groups.get(k) or obj.vertex_groups.new(name=k)
                group.add([i],w,'REPLACE')
        return obj


def surface(material,atlas,detail):
    """Bake the game albedo from a material in bind space, including the
    shadows around the eyes. UV islands under the cuffs keep the gold watch."""
    nt=material.node_tree
    def node(name):return nt.nodes.new('ShaderNode'+name)
    def link(n,i,v):
        if isinstance(v,bpy.types.NodeSocket): nt.links.new(v,n.inputs[i])
        else: n.inputs[i].default_value=v
    def math(op,x,y=0):
        n=node('Math'); n.operation=op
        link(n,0,x);link(n,1,y)
        return n.outputs[0]
    def blend(a,b,f=1.,mode='MIX'):
        n=node('MixRGB'); n.blend_type=mode
        link(n,0,f);link(n,1,a);link(n,2,b)
        return n.outputs[0]
    def product(a,b):return math('MULTIPLY',a,b)
    def plus(a,b):return math('ADD',a,b)
    def ramp(x,a,b):
        n=node('MapRange')
        n.clamp=True
        link(n,0,x);link(n,1,a);link(n,2,b)
        return n.outputs[0]
    def vec(op,a,b):
        n=node('VectorMath');n.operation=op
        link(n,0,a);link(n,1,b)
        return n.outputs['Value' if op=='DISTANCE' else 'Vector']
    def noise(p,scale):
        n=node('TexNoise'); link(n,'Vector',p); link(n,'Scale',scale)
        link(n,'Detail',4.);link(n,'Roughness',.67)
        return n
    p=node('NewGeometry').outputs['Position']
    rough=noise(p,180).outputs['Fac']
    if detail:
        att=node('VertexColor');att.layer_name='Pigment'
        color=blend(att.outputs['Color'],plus(.77,product(.46,rough)),1,'MULTIPLY')
    else:
        tex=next(n for n in nt.nodes if n.type=='TEX_IMAGE')
        uv=node('UVMap');uv.uv_map='Original'
        link(tex,0,uv.outputs[0])
        base=tex.outputs['Color']
        xyz=node('SeparateXYZ');link(xyz,0,p)
        x=math('ABSOLUTE',xyz.outputs[0])
        z=xyz.outputs[2]
        head=product(ramp(z,1.437,1.475),ramp(x,.135,.11))
        hand=ramp(x,.688,.712)
        skin=math('MAXIMUM',head,hand)
        # Eye sockets and branching veins, masked in physical units.
        r=vec('MULTIPLY',vec('SUBTRACT',p,(-.002,-.077,1.607)),(1,1.75,1.43))
        radius=vec('DISTANCE',vec('ABSOLUTE',r,(0,0,0)),(.0338,0,0))
        near=ramp(radius,.079,.023)
        orbit=ramp(radius,.035,.012)
        eye=ramp(radius,.019,.012)
        dist=vec('ADD',p,vec('MULTIPLY',noise(p,65).outputs['Color'],(.014,.014,.014)))
        cells=node('TexVoronoi');cells.feature='DISTANCE_TO_EDGE'
        link(cells,'Vector',dist);link(cells,'Scale',39.)
        veins=product(ramp(cells.outputs['Distance'],.048,.006),math('MAXIMUM',near,product(hand,.54)))
        value=node('RGBToBW');link(value,0,base)
        luma=value.outputs[0]
        gray=blend(luma,(.65,.71,.76,1),1,'MULTIPLY')
        cold=blend(base,gray,.79)
        cold=blend(cold,plus(.70,product(.49,rough)),1,'MULTIPLY')
        cold=blend(cold,(.045,.019,.029,1),product(.655,veins))
        cold=blend(cold,(.052,.014,.025,1),product(.76,orbit))
        cold=blend(cold,(.0015,.0009,.0025,1),eye)
        color=blend(base,cold,skin)
    emit=node('Emission');link(emit,'Color',color)
    out=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL')
    link(out,'Surface',emit.outputs[0])
    target=node('TexImage');target.image=atlas
    nt.nodes.active=target


def demon(body,rig):
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=2
    scene.cycles.use_denoising=False
    data=body.data
    original=data.uv_layers.active
    original.name='Original'
    layer=data.uv_layers.new(name='Atlas')
    for q in layer.data: q.uv.y*=.862
    data.uv_layers.active=layer
    layer.active_render=True
    # Push back only the front of the knot and the opening between the lapels.
    # Retain the collar, the entire head and every original weight.
    W=body.matrix_world.copy()
    inv=W.inverted()
    for vert in data.vertices:
        p=W@vert.co
        if p.y>-.005 or p.z>1.478 or p.z<1.17: continue
        r=abs(p.x)/width(p.z)
        if r>=1.08:continue
        hollow=.042*ease(1.08,.55,r)*ease(1.478,1.449,p.z)*ease(1.17,1.21,p.z)
        p.y+=hollow
        vert.co=inv@p
    data.update()
    art=Details()
    art.build(body,rig)
    atlas=bpy.data.images.new(COLOR,width=2048,height=2048,alpha=False)
    skin=body.active_material
    extra=bpy.data.materials.new('Fauces')
    extra.use_nodes=True
    details=art.mesh(body,extra)
    surface(skin,atlas,False)
    surface(extra,atlas,True)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=body
    body.select_set(True)
    details.select_set(True)
    bpy.ops.object.bake(type='EMIT',margin=3,margin_type='EXTEND',use_clear=True,use_selected_to_active=False)
    atlas.filepath_raw=str(OUT/COLOR)
    atlas.file_format='PNG'
    atlas.save()
    data.uv_layers.remove(data.uv_layers['Original'])
    bpy.ops.object.join()
    mesh=body.data
    assert len(mesh.uv_layers)==1
    mesh.materials.clear()
    final=bpy.data.materials.new(DEMON)
    final.use_nodes=True
    nodes=final.node_tree
    tex=nodes.nodes.new('ShaderNodeTexImage')
    tex.image=atlas
    bs=nodes.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.71
    nodes.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    mesh.materials.append(final)
    for p in mesh.polygons:p.material_index=0
    if mesh.color_attributes.get('Pigment'):mesh.color_attributes.remove(mesh.color_attributes['Pigment'])
    print('Demon mesh:',len(mesh.vertices),len(mesh.loop_triangles),'triangles')


def build():
    from biznesmen_ruch import export
    body,rig=load()
    export(body,rig,OUT/'BiznesmenRuch.fbx','Biznesmen_base_color.jpg')
    body,rig=load()
    demon(body,rig)
    export(body,rig,OUT/(DEMON+'.fbx'),COLOR)


if __name__ == '__main__':
    build()
