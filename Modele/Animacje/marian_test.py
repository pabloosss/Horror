"""Compare final FBX imports, sole contact and Legacy animation joins. Blender 4.3."""
from pathlib import Path
import sys
import re
import bpy
import numpy as np

CLIPS = dict(Wejscie=152, Postoj=180, Wyjscie=152, Chod=30)
ROOT = Path(__file__).resolve().parents[2]/"Horror/Assets/Resources/Marian"
feet = ["LeftFoot","RightFoot"]

def check(cond, msg):
    if not cond:
        raise RuntimeError("FAIL "+msg)

def xyz(obj):
    co = np.empty(3*len(obj.data.vertices), dtype=np.float32)
    obj.data.vertices.foreach_get("co",co)
    m=np.asarray(obj.matrix_world)
    return co.reshape(-1,3) @ m[:3,:3].T + m[:3,3]

def scan(file, expected_bones=59):
    print("Inspecting",file.name,flush=True)
    metadata = Path(str(file)+".meta")
    check(metadata.is_file(), f"missing {metadata}")
    t=metadata.read_text()
    for key in ["animationType","importAnimation"]:
        check(re.search(r"^\s*"+key+r": 1\s*$",t,re.M),f"{file}: missing Legacy animation import")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file),use_anim=True,anim_offset=0.0,use_image_search=False,
                             colors_type='LINEAR')  # raw values, like Unity
    sc=bpy.context.scene
    fps=sc.render.fps/sc.render.fps_base
    check(abs(fps-30)<.001,f"{file} {fps} fps")
    rig,body=(next(o for o in sc.objects if o.type==kind) for kind in ("ARMATURE","MESH"))
    names=sorted(b.name for b in rig.data.bones)
    check(len(names) == expected_bones and {"EyeAxis","EyeUp","EyeCentre"} <= set(names), "head markers")
    check({"Sole","Forward","Vertical"} <= set(sc.objects.keys()), "orientation markers")
    images = [n.image for n in body.active_material.node_tree.nodes if n.type == 'TEX_IMAGE']
    check(len(images) == 1 and images[0] and tuple(images[0].size) == (2048,2048)
          and images[0].name == file.stem+"_Kolor.png", "missing or incorrect texture")
    check(all(0 < len(v.groups) <= 4 and abs(sum(g.weight for g in v.groups)-1) < .001
              for v in body.data.vertices), "skin weights")
    actions=[a for a in bpy.data.actions if any("pose.bones" in f.data_path for f in a.fcurves)]
    check(len(actions)==len(CLIPS),f"expected 4 skeletal actions, found {[a.name for a in actions]}")
    v=xyz(body)
    anchors=np.array([tuple(rig.matrix_world@rig.data.bones[n].head_local) for n in feet])
    groups=np.argmin(np.linalg.norm(v[:,None,:2]-anchors[None,:,:2],axis=2),axis=1)
    shoe=[(v[:,2]<.13)&(groups==i) for i in range(2)]
    check(all(np.sum(s)>20 for s in shoe),"shoe groups not found")
    joints={}; soles={}; first={}; last={}
    for label,frames in CLIPS.items():
        matches=[a for a in actions if label in a.name]
        check(len(matches)==1,f"missing {label} from {[a.name for a in actions]}")
        act=matches[0]
        a,b=act.frame_range
        check(abs(b-a-frames)<.002,f"{label} range {a}..{b}, expected {frames} intervals")
        check(any(len(f.keyframe_points)==frames+1 for f in act.fcurves),f"sampling density {label}")
        rig.animation_data.action=act
        track=[]; sole=[]
        for i in range(frames+1):
            sc.frame_set(round(a)+i)
            track.append(np.array([np.asarray(rig.matrix_world@rig.pose.bones[n].matrix) for n in names]))
            pts=xyz(body.evaluated_get(bpy.context.evaluated_depsgraph_get()))
            if i==0: first[label]=pts.copy()
            if i==frames: last[label]=pts.copy()
            sole.append([pts[mask,2].min() for mask in shoe])
        joints[label]=j=np.array(track)
        soles[label]=s=np.array(sole)
        check(np.isfinite(j).all() and np.isfinite(s).all(),label+" nonfinite motion")
        ankle=j[:,:,:3,3][:,[names.index(n) for n in feet],:].copy()
        floor=s.min(axis=1)
        if label=="Chod":
            ankle[:,:,1]-=np.arange(frames+1)[:,None]/30.
        if label=="Postoj":
            drifts=[np.linalg.norm(np.ptp(ankle[:,:,:2],axis=0),axis=1).max()]
            contact=s.max()
        else:
            drifts=[]; contact=0.
            for step in range(2 if label=="Chod" else 10):
                start=15*step+int(label!="Chod")
                support=(step+int(label=="Wyjscie"))%2
                segment=ankle[start:start+16,support,:]
                drifts.append(np.linalg.norm(np.ptp(segment[:,:2],axis=0)))
                contact=max(contact,s[start:start+16,support].max())
                check(s[start:start+16,1-support].max()>.014,label+" swing leg not raised")
        print(f" {label}: {frames} intervals @ {fps:g} fps, ground {floor.min()*1000:.3f}..{floor.max()*1000:.3f} mm, highest planting {1000*contact:.3f} mm, max XY slide {1000*max(drifts):.4f} mm")
        check(floor.min()>-.002 and floor.max()<.004 and contact<.007,label+" contact height")
        check(max(drifts)<.001,label+" sliding")
    for start,end in [("Wejscie","Postoj"),("Postoj","Wyjscie"),("Postoj","Postoj"),("Chod","Chod")]:
        d=np.linalg.norm(last[start]-first[end],axis=1).max()
        delta=np.abs(joints[start][-1]-joints[end][0]).max()
        print(f" {start}->{end} max vertex gap {1000*d:.4f} mm, matrix delta {delta:.3g}")
        check(d<.00015 and delta<.00015,"clip join "+start+"->"+end)
    return names,joints,soles

if __name__ == "__main__":
    files=[Path(p).resolve() for p in sys.argv[sys.argv.index("--")+1:]] if "--" in sys.argv else [ROOT/(n+".fbx") for n in ["Marian","Negatyw"]]
    check(len(files)==2,"need Marian.fbx and Negatyw.fbx")
    (n,a,x),(m,b,y)=map(scan,files)
    check(n==m,"bone names")
    diff=max(abs(a[k]-b[k]).max() for k in CLIPS)
    floor=max(abs(x[k]-y[k]).max() for k in CLIPS)
    offset=max(np.linalg.norm(a[k][:,:,:3,3]-b[k][:,:,:3,3],axis=2).max() for k in CLIPS)
    print(f"Comparison across {len(n)} bones x {sum(CLIPS.values())+len(CLIPS)} samples: matrix {diff:.4g}, joint offsets {offset*1000:.5f} mm, soles {floor*1000:.5f} mm")
    check(diff<.00002 and floor<.00005 and offset<.00002,"different rig motion")
    print("PASS: synchronized biped actions, contacts, transitions and loop seams")
