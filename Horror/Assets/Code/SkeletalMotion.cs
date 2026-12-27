using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Winda
{
    // Baked FK + two-bone IK tracks from Modele/Animacje/bake.py.
    // Bones can have different imported local axes. Convert the authored
    // character-space rotations to each bone's local frame once at load.
    sealed class SkeletalMotion
    {
        public enum Take { Idle, Glass, Approach, Strike }
        const int Fps = 30;

        sealed class Clip
        {
            public Vector3[] Pelvis;
            public float[] Metres;
            public Quaternion[] Keys;
        }

        readonly Clip[] clips = new Clip[4];
        readonly Transform[] bones;
        readonly Transform pelvis;
        readonly Vector3 neutral;
        readonly Matrix4x4 toPelvis;

        public SkeletalMotion(Transform root, Dictionary<string, Transform> map, TextAsset data)
        {
            using var reader = new BinaryReader(new MemoryStream(data.bytes, false));
            if (reader.ReadUInt32() != 0x314b4d5a || reader.ReadByte() != Fps)
                throw new InvalidDataException(data.name);
            int count = reader.ReadByte();
            if (count < 52 || reader.ReadByte() != clips.Length) throw new InvalidDataException(data.name);
            bones = new Transform[count];
            var bind = new Quaternion[count];
            pelvis = map["Hips"];
            neutral = pelvis.localPosition;
            toPelvis = pelvis.parent.worldToLocalMatrix * root.localToWorldMatrix;
            for (int i = 0; i < count; ++i)
            {
                string key = reader.ReadString();
                if (!map.TryGetValue(key, out bones[i]))
                {
                    if (key == "Bone_035") continue; // Unweighted terminal hem joint.
                    throw new InvalidDataException(data.name + " / " + key);
                }
                bind[i] = Quaternion.Inverse(root.rotation) * bones[i].rotation;
            }
            float Channel() => reader.ReadInt16() / 32767f;
            for (int c = 0; c < clips.Length; ++c)
            {
                if (reader.ReadString() != ((Take)c).ToString()) throw new InvalidDataException(data.name);
                int frames = reader.ReadUInt16();
                if (frames < 2 || frames > 300) throw new InvalidDataException(data.name);
                var clip = clips[c] = new Clip {
                    Pelvis = new Vector3[frames], Metres = new float[frames], Keys = new Quaternion[count * frames]
                };
                for (int f = 0; f < frames; ++f)
                {
                    clip.Metres[f] = reader.ReadSingle();
                    var offset = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    clip.Pelvis[f] = neutral + toPelvis.MultiplyVector(offset);
                    for (int i = 0; i < count; ++i)
                    {
                        var q = new Quaternion(Channel(), Channel(), Channel(), Channel()).normalized;
                        if (bones[i])
                            clip.Keys[f * count + i] = bones[i].localRotation * Quaternion.Inverse(bind[i]) * q * bind[i];
                    }
                }
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException(data.name);
        }

        public float Sample(Take take, float seconds, float idleTime)
        {
            Clip clip = clips[(int)take];
            int last = clip.Metres.Length - 1;
            float f = take == Take.Idle ? Mathf.Repeat(idleTime * Fps, last) :
                Mathf.Clamp(seconds * Fps, 0f, last);
            int a = Mathf.Min((int)f, last - 1);
            float t = f - a;
            float distance = Mathf.Lerp(clip.Metres[a], clip.Metres[a + 1], t);
            Vector3 p = Vector3.Lerp(clip.Pelvis[a], clip.Pelvis[a + 1], t);
            var idle = clips[0];
            float cross = take == Take.Glass || take == Take.Approach ?
                Mathf.SmoothStep(0f, 1f, 1f - seconds / .165f) : 0f;
            float g = Mathf.Repeat(idleTime * Fps, idle.Metres.Length - 1);
            int b = (int)g;
            if (cross > 0) p = Vector3.Lerp(p, Vector3.Lerp(idle.Pelvis[b], idle.Pelvis[b+1], g-b), cross);
            pelvis.localPosition = p;
            int n = bones.Length;
            for (int i = 0; i < n; ++i)
            {
                if (!bones[i]) continue;
                var q = Quaternion.Slerp(clip.Keys[a*n+i], clip.Keys[(a+1)*n+i], t);
                if (cross > 0)
                    q = Quaternion.Slerp(q, Quaternion.Slerp(idle.Keys[b*n+i], idle.Keys[(b+1)*n+i], g-b), cross);
                bones[i].localRotation = q;
            }
            return distance;
        }
    }
}
