using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // One instance per view. Mesh, textures and material are shared, weights
    // and material parameters are local to this renderer.
    sealed class MarianFace
    {
        static readonly string[] Names =
        {
            "Open", "Close", "Round", "Wide", "Teeth", "JawForward", "Frown", "BrowUp",
            "Cheek", "Fear", "Monster", "SmileL", "BlinkL", "SmileR", "BlinkR", "Pupil",
            "LookLeft", "LookRight", "LookUp", "LookDown", "Tongue"
        };

        static int Index(Mesh mesh, string name)
        {
            for (int i = 0; i < mesh.blendShapeCount; ++i)
            {
                string key = mesh.GetBlendShapeName(i);
                if (key == name || key.EndsWith("." + name, System.StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        public static bool Valid(Mesh mesh)
        {
            if (!mesh.HasVertexAttribute(VertexAttribute.Color) ||
                !mesh.HasVertexAttribute(VertexAttribute.TexCoord1)) return false;
            foreach (var name in Names) if (Index(mesh, name) < 0) return false;
            return true;
        }

        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Dictionary<string,int> keys = new Dictionary<string,int>();
        readonly bool reflection;
        readonly List<(Transform joint, Vector3 bind, int group)> stretch =
            new List<(Transform,Vector3,int)>();
        float monster;
        static readonly int Amount = Shader.PropertyToID("_Monster");

        public MarianFace(SkinnedMeshRenderer skin, string path, Transform[] bones, bool reflection)
        {
            this.skin = skin;
            this.reflection = reflection;
            foreach (var key in Names) keys.Add(key, Index(skin.sharedMesh, key));
            block.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "_Kolor"));
            block.SetTexture("_Portrait", Resources.Load<Texture2D>(path + "_Twarz"));
            skin.SetPropertyBlock(block);
            foreach (var bone in bones)
            {
                string name = bone.name;
                if (name == "Head") stretch.Add((bone, bone.localPosition, 0));
                else if (name.EndsWith("LowerArm") || name == "LeftHand" || name == "RightHand")
                    stretch.Add((bone, bone.localPosition, 1));
                else if (name.EndsWith("Intermediate") || name.EndsWith("Distal"))
                    stretch.Add((bone, bone.localPosition, 2));
            }
        }

#if UNITY_EDITOR
        public float Weight(string key) => skin.GetBlendShapeWeight(keys[key]) * .01f;
#endif
        float Get(string name, float automatic) => MarianPanel.Get(name, automatic, reflection);
        void Set(string key, float value) => skin.SetBlendShapeWeight(keys[key], 100f * Mathf.Clamp01(value));
        void Drive(string key, float automatic) => Set(key, Get(key, automatic));

        // Sample AFTER the walk or idle and BEFORE hand IK. Absolute segment
        // lengths keep the player, hands and reflection stable while K is paused.
        public void Proportions()
        {
            monster = Get("Monster", 0f);
            float neck = Get("Neck", monster) * .68f;
            float arms = Get("Arms", monster) * .33f;
            float fingers = Get("Fingers", monster) * .93f;
            foreach (var part in stretch)
            {
                float gain = part.group == 0 ? neck : part.group == 1 ? arms : fingers;
                part.joint.localPosition = part.bind * (1f + gain);
            }
            block.SetFloat(Amount, monster);
            skin.SetPropertyBlock(block);
        }

        static float Blink(float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .064f, time)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.088f, .205f, time));

        // No per-frame randomness. Resampling or changing view keeps the same blink.
        public void Sample(float t, int trip, float squint, float downward, float attention,
                           float concern, MarianIdle idle)
        {
            var mouth = MarianSpeech.Current;
            float time = Mathf.Repeat(t + .73f * (trip % 5), 11.6f);
            float blink = Mathf.Max(Blink(time - 1.15f), Blink(time - 4.77f));
            blink = Mathf.Max(blink, Mathf.Max(Blink(time - 5.08f), Blink(time - 9.18f)));
            blink = Mathf.Max(blink * (1f - monster), idle.Blink);
            Drive("BlinkL", Mathf.Max(squint, blink));
            Drive("BlinkR", blink);
            float follow = 1f - .8f * Mathf.Max(attention, squint);
            float glance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.1f, 2.22f, time)) -
                           Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.93f, 3.04f, time));
            float x = Get("GazeX", idle.GazeX + follow * (.42f * glance + .067f * Mathf.Sin(3.2f * time)));
            float y = Get("GazeY", idle.GazeY - .86f * downward + follow * .07f * Mathf.Cos(4.2f * time));
            Set("LookLeft", x);
            Set("LookRight", -x);
            Set("LookUp", y);
            Set("LookDown", -y);
            Drive("Pupil", .24f + .07f * Mathf.Sin(time * 1.6f) + .62f * monster);

            float smile = Mathf.Max(idle.Smile, .19f * attention * (1f - concern));
            Drive("SmileL", smile);
            Drive("SmileR", .73f * smile);
            Drive("Cheek", .56f * smile);
            Drive("BrowUp", Mathf.Max(idle.BrowUp, attention * .37f));
            Drive("Frown", Mathf.Max(idle.Frown, .62f * concern));
            Drive("Fear", 0f);
            Set("Monster", monster);
            Drive("Open", Mathf.Max(idle.Open, mouth.Open));
            Drive("Close", mouth.Close);
            Drive("Round", mouth.Round);
            Drive("Wide", mouth.Wide);
            Drive("Teeth", mouth.Teeth);
            Drive("Tongue", mouth.Tongue);
            Drive("JawForward", .18f * mouth.Round + .34f * monster);
        }
    }
}
