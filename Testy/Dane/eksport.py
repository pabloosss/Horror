"""Szkielety i ruchy z plików FBX dla testów uruchamianych poza Unity.

Potrzebny jest Blender 4.2 lub nowszy albo pakiet bpy:
    blender -b -P Testy/Dane/eksport.py
    python3 Testy/Dane/eksport.py

Skrypt zapisuje obok siebie plik .szkielet dla każdego modelu z listy MODELE. Uruchom go po
podmianie modelu lub klipu. Testy porównują zapisany skrót pliku FBX z aktualnym i przypominają
o eksporcie, gdy się różnią.
"""
import gzip, hashlib, struct
from pathlib import Path
import numpy as np
import bpy

HERE = Path(__file__).resolve().parent
RESOURCES = HERE.parents[1] / 'Horror/Assets/Resources'
MODELE = ('Marian/MarianV2', 'Helena/Helena', 'Guests/BiznesmenRuch', 'Monsters/Pajeczak')
# Blender's axes to Unity's.
U = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float)
PLACE, TURN = 8000, 32000


def quaternion(m):
    t = np.trace(m)
    if t > 0:
        s = np.sqrt(t + 1) * 2
        q = [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, s / 4]
    else:
        i = int(np.argmax(np.diag(m)))
        j, k = (i + 1) % 3, (i + 2) % 3
        s = np.sqrt(max(1e-12, 1 + m[i, i] - m[j, j] - m[k, k])) * 2
        q = [0.] * 4
        q[i], q[3], q[j], q[k] = s / 4, (m[k, j] - m[j, k]) / s, (m[j, i] + m[i, j]) / s, (m[k, i] + m[i, k]) / s
    return np.array(q) / np.linalg.norm(q)


def local(world, parents):
    """Place and turn of every bone in the space of its parent, in Unity axes and metres."""
    pose = {}
    for name, m in world.items():
        axes = m[:3, :3] / np.linalg.norm(m[:3, :3], axis=0)
        pose[name] = (U @ axes @ U.T, U @ m[:3, 3])
    out = []
    for name, (turn, place) in pose.items():
        if parents[name]:
            a, b = pose[parents[name]]
            turn, place = a.T @ turn, a.T @ (place - b)
        out.append(np.concatenate([place, quaternion(turn)]))
    return np.stack(out)


def pack(frames):
    """Differences between frames, one value after another, so that gzip can shrink them."""
    q = frames.copy()
    for f in range(1, len(q)):
        turned = (q[f, :, 3:] * q[f - 1, :, 3:]).sum(-1) < 0
        q[f, turned, 3:] *= -1
    whole = np.concatenate([np.round(q[:, :, :3] * PLACE), np.round(q[:, :, 3:] * TURN)], -1).astype(int)
    steps = np.diff(whole, axis=0, prepend=np.zeros((1,) + whole.shape[1:], int)).transpose(1, 2, 0).reshape(-1)
    if abs(steps).max() > 32767:
        raise ValueError('Zbyt duży skok kości między klatkami.')
    pair = steps.astype('<i2').view('u1').reshape(-1, 2)
    return pair[:, 0].tobytes() + pair[:, 1].tobytes()


def export(model):
    path = RESOURCES / (model + '.fbx')
    source = path.read_bytes()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_image_search=False)
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == 'ARMATURE')
    skin = max((o for o in scene.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    bones = [b.name for b in rig.data.bones]
    parents = {b.name: b.parent.name if b.parent else '' for b in rig.data.bones}
    shapes = [k.name for k in skin.data.shape_keys.key_blocks[1:]] if skin.data.shape_keys else []
    # Sole, Vertical and Forward: feet, height and front of the figure.
    marks = {o.name: U @ np.array(o.matrix_world.translation) for o in scene.objects if o.type == 'EMPTY'}
    clips = {}
    for action in bpy.data.actions:
        if action.name.startswith('Key|') or not rig.animation_data:
            continue
        rig.animation_data.action = action
        if getattr(rig.animation_data, 'action_slot', True) is None:
            rig.animation_data.action_slot = action.slots[0]
        first, last = (int(v) for v in action.frame_range)
        frames = []
        for f in range(first, last + 1):
            scene.frame_set(f)
            world = np.array(rig.matrix_world)
            frames.append(local({b: world @ np.array(rig.pose.bones[b].matrix) for b in bones}, parents))
        clips[action.name.split('|')[-1]] = np.stack(frames)
    if not clips:
        # A model moved only by code. Its rest pose is enough.
        world = np.array(rig.matrix_world)
        clips['Postoj'] = local({b.name: world @ np.array(b.matrix_local) for b in rig.data.bones}, parents)[None]

    data = bytearray()
    text = lambda s: data.extend(struct.pack('<H', len(s.encode())) + s.encode())
    count = lambda n: data.extend(struct.pack('<H', n))
    text(model)
    # The same name that git gives to the content of this file.
    text(hashlib.sha1(b'blob %d\0' % len(source) + source).hexdigest())
    count(len(bones))
    for b in bones:
        text(b), text(parents[b])
    count(len(shapes))
    for s in shapes:
        text(s)
    count(len(marks))
    for name, place in marks.items():
        text(name), data.extend(struct.pack('<3f', *place))
    count(len(clips))
    for name, frames in clips.items():
        text(name), count(len(frames))
        data.extend(pack(frames))
    out = HERE / (Path(model).name + '.szkielet')
    out.write_bytes(gzip.compress(bytes(data), 9, mtime=0))
    print(f'{out.name}: kości {len(bones)}, kształty twarzy {len(shapes)}, klipy ' +
          ', '.join(f'{k} {len(v)}' for k, v in clips.items()) + f', {out.stat().st_size // 1024} KB')


if __name__ == '__main__':
    for model in MODELE:
        export(model)
