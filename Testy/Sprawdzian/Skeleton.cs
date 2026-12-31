using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Winda.Testy
{
    // One model from Testy/Dane: bones, names of the face shapes and clips, without the skin.
    sealed class Skeleton
    {
        const float Place = 1f / 8000f, Turn = 1f / 32000f;
        public readonly string Model, Source;
        public readonly GameObject Prefab;
        public readonly AnimationClip[] Clips;

        public Skeleton(string path)
        {
            using var file = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
            var data = new MemoryStream();
            file.CopyTo(data);
            data.Position = 0;
            using var reader = new BinaryReader(data);
            string Text() => Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadUInt16()));

            Model = Text();
            Source = Text();
            var bones = new string[reader.ReadUInt16()];
            var parents = new string[bones.Length];
            for (int i = 0; i < bones.Length; ++i)
            {
                bones[i] = Text();
                parents[i] = Text();
            }
            var shapes = new string[reader.ReadUInt16()];
            for (int i = 0; i < shapes.Length; ++i) shapes[i] = Text();

            Prefab = new GameObject(Path.GetFileName(Model));
            var frame = Child("Szkielet", Prefab.transform);
            var joints = new Dictionary<string, Transform>();
            foreach (var name in bones) joints[name] = new GameObject(name).transform;
            for (int i = 0; i < bones.Length; ++i)
                joints[bones[i]].SetParent(parents[i] == "" ? frame : joints[parents[i]], false);
            for (int marks = reader.ReadUInt16(); marks > 0; --marks)
                Child(Text(), Prefab.transform).localPosition =
                    new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

            Clips = new AnimationClip[reader.ReadUInt16()];
            for (int i = 0; i < Clips.Length; ++i)
            {
                string name = "Szkielet|" + Text();
                var frames = Frames(reader, reader.ReadUInt16(), bones.Length);
                Clips[i] = new AnimationClip { name = name, bones = bones, frames = frames, length = (frames.Length - 1) / 30f };
            }
            var skin = Child("Skóra", Prefab.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = new Mesh { name = Model, shapes = shapes, vertices = new Vector3[1] };
            skin.bones = Array.ConvertAll(bones, name => joints[name]);
            skin.sharedMaterials = new Material[4];
            // The model waits in its standing pose.
            (Array.Find(Clips, clip => clip.name.EndsWith("Postoj") || clip.name.EndsWith("Stoi")) ?? Clips[0]).SampleAnimation(Prefab, 0f);
        }

        static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        // See pack() in eksport.py.
        static float[][] Frames(BinaryReader reader, int count, int bones)
        {
            int size = count * bones * 7;
            byte[] low = reader.ReadBytes(size), high = reader.ReadBytes(size);
            var frames = new float[count][];
            for (int f = 0; f < count; ++f) frames[f] = new float[bones * 7];
            for (int value = 0, at = 0; value < bones * 7; ++value)
            {
                int sum = 0;
                for (int f = 0; f < count; ++f, ++at)
                {
                    sum += (short)(low[at] | high[at] << 8);
                    frames[f][value] = sum * (value % 7 < 3 ? Place : Turn);
                }
            }
            return frames;
        }
    }
}
