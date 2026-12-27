"""Blender 4.3.2, from the repo root:
blender -b --factory-startup --python-exit-code 1 -P Modele/Animacje/zszyty.py
Optional: -- /absolute/path/to/standalone.fbx to embed the game texture.
"""
from pathlib import Path
import sys, tempfile, zipfile
import bpy
import numpy as np
from mathutils import Vector, Matrix
folder = Path(__file__).resolve().parent
sys.path.insert(0,str(folder))
sys.dont_write_bytecode = True
from przebieg import pose, SIDES

assets = folder.parents[1] / 'Horror/Assets/Resources/Monsters'
source = folder.parent / 'Meshy/Zszyty/Zszyty.zip'
scale = 1.885
FPS = 60
SPEED = 4.10
FRAMES = 96

def curve(lo,hi,value):
    a=max(0.,min(1.,(value-lo)/(hi-lo)))
    return a*a*(3-2*a)

def skeleton():
    # Landmarks measured on the T-pose, -Y faces the viewer, in metres.
    bind, parent = {}, {}
    def chain(names, points, ancestor, side=1):
        p=[Vector((side*x,y,z)) for x,y,z in points]
        for name, a, b in zip(names,p,p[1:]):
            bind[name]=(a,b)
            parent[name]=ancestor
            ancestor=name
    chain(('Pelvis','Spine','Chest','Neck','Head'),
        [(0,.031,.957),(0,.018,1.135),(0,.009,1.325),
         (0,.049,1.512),(0,.032,1.647),(0,.011,1.861)],None)
    for s,k in SIDES:
        chain((s+'Arm',s+'Forearm',s+'Hand'),[(.18,.064,1.483),
            (.405,.102,1.461),(.633,.083,1.458),(.792,.096,1.457)],'Chest',k)
        chain((s+'Thigh',s+'Shin',s+'Foot'),[(.093,.034,.952),
            (.099,.027,.548),(.095,.087,.103),(.126,-.152,.031)],'Pelvis',k)
    return bind,parent

def weights(p):
    # Piecewise skinning profiles. Around shoulders, wrists, knees and the
    # tattered waist, bands follow the anatomy rather than a global envelope.
    x,y,z = p
    s='L' if x>0 else 'R'
    x=abs(x)
    w={}
    def add(name,value):
        if value>0: w[name]=value
    arm=curve(.123,.218,x)*curve(1.38,1.441,z)
    hand=curve(.607,.666,x)
    elbow=curve(.366,.455,x)
    add(s+'Hand',arm*hand)
    add(s+'Forearm',arm*elbow*(1-hand))
    add(s+'Arm',arm*(1-elbow))
    split=curve(0,.086,x)
    waist=.852+.066*split-.018*curve(.05,.13,y)
    leg=1-curve(waist-.075,waist+.102,z)
    toe=1-curve(.076,.153,z)
    knee=1-curve(.485,.62,z+.16*(y-.025))
    # Blend the central seam of the shorts into both thighs.
    share=(1-curve(.002,.066,x))*.42*curve(.81,.914,z)
    add(s+'Foot',toe)
    add(s+'Shin',knee*(1-toe))
    add(s+'Thigh',leg*(1-knee)*(1-share))
    add(('R' if s=='L' else 'L')+'Thigh',leg*(1-knee)*share)
    body=(1-leg)*(1-arm)
    head=curve(1.60,1.695,z-.60*min(0,y+.004))
    neck=curve(1.497,1.60,z-.32*x)
    chest=curve(1.239,1.395,z)
    spine=curve(1.035,1.234,z)
    add('Head',body*head)
    add('Neck',body*neck*(1-head))
    add('Chest',body*chest*(1-neck)*(1-head))
    add('Spine',body*spine*(1-chest))
    add('Pelvis',body*(1-spine))
    return w

def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with zipfile.ZipFile(source) as archive, tempfile.TemporaryDirectory() as work:
        entry,=[f for f in archive.namelist() if f.lower().endswith('.fbx')]
        raw=Path(work)/'Zszyty.fbx'
        raw.write_bytes(archive.read(entry))
        bpy.ops.import_scene.fbx(filepath=str(raw),use_anim=False,use_image_search=False)
    m,=[o for o in bpy.context.scene.objects if o.type=='MESH']
    m.name='Zszyty'
    m.data.transform(m.matrix_world)
    m.matrix_world=Matrix.Identity(4)
    floor=min(v.co.z for v in m.data.vertices)
    height=max(v.co.z for v in m.data.vertices)-floor
    m.data.transform(Matrix.Scale(scale/height,4)@Matrix.Translation((0,0,-floor)))
    m.data.update()
    tex=bpy.data.images.load(str(assets/'Zszyty_Kolor.jpg'),check_existing=True)
    mat=bpy.data.materials.new('Skora')
    mat.use_nodes=True
    tree=mat.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.65
    node=tree.nodes.new('ShaderNodeTexImage')
    node.image=tex
    tree.links.new(node.outputs['Color'],bs.inputs['Base Color'])
    m.data.materials.clear()
    m.data.materials.append(mat)
    bind,parents=skeleton()
    a=bpy.data.objects.new('Bieg',bpy.data.armatures.new('Szkielet'))
    bpy.context.collection.objects.link(a)
    bpy.context.view_layer.objects.active=a
    a.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for name,(u,v) in bind.items():
        b=a.data.edit_bones.new(name)
        b.head,b.tail=u,v
        if parents[name]:b.parent=a.data.edit_bones[parents[name]]
    bpy.ops.object.mode_set(mode='OBJECT')
    # Smooth along the triangles only. Opposite legs can be millimetres apart.
    names=list(bind.keys())
    groups=[m.vertex_groups.new(name=n) for n in names]
    W=np.array([[w.get(n,0.) for n in names] for w in map(lambda v:weights(v.co), m.data.vertices)])
    E=np.array([e.vertices[:] for e in m.data.edges],dtype=int)
    i,j=np.vstack((E,E[:,::-1])).T
    degree=np.maximum(1,np.bincount(i,minlength=len(W)))[:,None]
    for _ in range(3):
        value=np.zeros_like(W)
        np.add.at(value,i,W[j])
        W=.64*W+.36*value/degree
    W[W<.003]=0
    for v,row in enumerate(W):
        row[np.argsort(row)[:-4]]=0
        assert row.sum()>.90
        row/=row.sum()
        for b in np.nonzero(row)[0]: groups[b].add([v],float(row[b]),'REPLACE')
    m.parent=a
    m.modifiers.new('Ruch','ARMATURE').object=a
    a.animation_data_create()
    scene=bpy.context.scene
    scene.render.fps=FPS
    scene.frame_start=0
    scene.frame_end=FRAMES
    rest={b.name:b.matrix_local.copy() for b in a.data.bones}
    for sign,label in [(1,'Do02'),(-1,'Do01')]:
        act=bpy.data.actions.new(label)
        act.use_fake_user=True
        a.animation_data.action=act
        previous={}
        for f in range(FRAMES+1):
            t=f/FPS
            d=t*SPEED
            look=curve(.41,.70,t)*(1-curve(.885,1.15,t))
            q=pose(d,sign*look,bind)
            for name,(u,v) in bind.items():
                bone=a.pose.bones[name]
                orient=q[name][2]
                if parents[name]:orient=q[parents[name]][2].inverted()@orient
                basis=rest[name].to_quaternion()
                rotation=basis.inverted()@orient@basis
                if name in previous: rotation.make_compatible(previous[name])
                previous[name]=rotation
                bone.rotation_mode='QUATERNION'
                bone.rotation_quaternion=rotation
                bone.keyframe_insert('rotation_quaternion',frame=f,group=name)
                if name=='Pelvis':
                    bone.location=basis.inverted()@(q[name][0]-u)
                    bone.keyframe_insert('location',frame=f,group=name)
        # Correct even the asymmetric toe tips of this mesh during toe-off.
        for f in range(FRAMES+1):
            scene.frame_set(f)
            deps=bpy.context.evaluated_depsgraph_get()
            mesh=m.evaluated_get(deps).data
            co=np.empty(3*len(mesh.vertices),dtype=np.float32)
            mesh.vertices.foreach_get('co',co)
            low=co[2::3].min()
            if low<.001:
                bp=a.pose.bones['Pelvis']
                bp.location+=rest['Pelvis'].to_quaternion().inverted()@Vector((0,0,.001-low))
                bp.keyframe_insert('location',frame=f,group='Pelvis')
        print(label,len(m.data.vertices),'vertices',len(m.data.polygons),'triangles')
    # Fixed FBX locators give the player the authored metre, floor and forward
    # direction regardless of the pose selected by the importer.
    for name,pos in [('Sole',(0,0,0)),('Forward',(0,-1,0)),('Vertical',(0,0,1))]:
        locator=bpy.data.objects.new(name,None)
        bpy.context.collection.objects.link(locator)
        locator.location=pos
    a.animation_data.action=None
    for bp in a.pose.bones: bp.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    return a,m

def portable(path):
    # Blender stores both a relative and an absolute texture path. Ship just
    # the portable filename in both slots for a clean import on other machines.
    from io_scene_fbx import parse_fbx, encode_bin
    root,version=parse_fbx.parse(str(path))
    kinds={'B':'bool','C':'char','Z':'int8','Y':'int16','I':'int32','L':'int64',
           'F':'float32','D':'float64','R':'bytes','S':'string','i':'int32_array',
           'l':'int64_array','f':'float32_array','d':'float64_array','b':'bool_array','c':'byte_array'}
    def clone(n):
        node=encode_bin.FBXElem(n.id)
        for t,v in zip(n.props_type,n.props):
            if chr(t)=='S' and v.replace(b'\\',b'/').endswith(b'/Zszyty_Kolor.jpg'):
                v=b'Zszyty_Kolor.jpg'
            getattr(node,'add_'+kinds[chr(t)])(v)
        node.elems.extend(clone(e) for e in n.elems)
        return node
    encode_bin.write(str(path),clone(root),version)

def export(path,embed):
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=False,
        axis_forward='-Z',axis_up='Y',object_types={'ARMATURE','MESH','EMPTY'},
        use_mesh_modifiers=False,add_leaf_bones=False,apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,bake_anim_step=1.,bake_anim_simplify_factor=0.,
        path_mode='COPY' if embed else 'RELATIVE',embed_textures=embed)
    portable(path)
    print(path,Path(path).stat().st_size)

if __name__=='__main__':
    build()
    export(assets/'Zszyty.fbx',False)
    if '--' in sys.argv:export(Path(sys.argv[sys.argv.index('--')+1]).resolve(),True)
