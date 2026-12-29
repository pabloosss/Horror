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
        bool revealed;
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
        float Get(string name, float automatic) =>
            revealed ? automatic : MarianPanel.Get(name, automatic, reflection);
        void Set(string key, float value) => skin.SetBlendShapeWeight(keys[key], 100f * Mathf.Clamp01(value));
        void Drive(string key, float automatic) => Set(key, Get(key, automatic));

        // Sample AFTER the walk or idle and BEFORE hand IK. Absolute segment
        // lengths keep the player, hands and reflection stable while K is paused.
        public void Proportions(bool reveal)
        {
            // The event never writes to the panel, its presets or the real body.
            revealed = reflection && reveal;
            monster = Get("Monster", revealed ? 1f : 0f);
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

        public float Swallow { get; private set; }

        static float Pulse(float t, float begin, float top, float release, float end)
        {
            if (t <= begin || t >= end) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(begin, top, t)) *
                   Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release, end, t));
        }

        static float Blink(float t, float tired)
        {
            // The lid closes quickly. Fatigue lengthens the hold and the reopening.
            return Pulse(t, 0f, .061f + .035f * tired, .092f + .106f * tired, .203f + .203f * tired);
        }

        static float Lids(float t, float tired, bool nervous)
        {
            float a = Mathf.Max(Blink(t - 1.15f, tired), Blink(t - 4.77f, .64f * tired));
            float b = Mathf.Max(Blink(t - 9.18f, tired), Blink(t - 13.42f, .84f * tired));
            float c = Mathf.Max(Blink(t - 16.3f, tired), Blink(t - 21.76f, .73f * tired));
            float extra = (nervous ? 1f : .76f) * Blink(t - 5.08f - .14f * tired, .32f * tired);
            if (nervous) extra = Mathf.Max(extra, Blink(t - 13.81f, .35f * tired));
            return Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, extra));
        }

        // All timing is absolute so the expression can be resampled on a frozen
        // frame or applied to two renderers with independent manual overrides.
        public void Sample(float t, int trip, float squint, float downward, float attention,
                           float concern, MarianIdle idle, MarianMood mood = MarianMood.Thoughtful,
                           float fatigue = 0f, float inhale = 0f, float rest = 0f,
                           float gazeX = 0f, float gazeY = 0f, bool stare = false)
        {
            var mouth = MarianSpeech.Current;
            float time = Mathf.Repeat(t + .73f * (trip % 5), 23.2f);
            float human = 1f - monster;
            float tired = Mathf.Clamp01(fatigue + (mood == MarianMood.Tired ? .21f : 0f));
            float annoyed = mood == MarianMood.Irritated ? 1f : 0f;
            float sad = mood == MarianMood.Sad ? 1f : 0f;
            bool nervous = mood == MarianMood.Nervous;
            float pitch = MarianSpeech.Pitch, energy = MarianSpeech.Intensity;
            float stress = MarianSpeech.Accent;
            float quiet = MarianSpeech.Active ? 0f : human;
            float breath = quiet * Mathf.Clamp01(inhale);
            float still = quiet * Mathf.Clamp01(rest) * (1f - breath);

            // Very small mouth movements in the gaps between large gestures.
            // Part lips before the tongue, withdraw it before closing them.
            float cycle = Mathf.Repeat(t + 2.71f * (trip % 9), 26.4f);
            float wet = still * Pulse(cycle, 8.87f, 9.05f, 9.29f, 9.52f);
            float tongue = still * Pulse(cycle, 8.99f, 9.12f, 9.17f, 9.35f);
            float seal = still * Pulse(cycle, 11.97f, 12.21f, 12.57f, 12.89f);
            Swallow = still * Pulse(cycle, 12.14f, 12.35f, 12.4f, 12.76f);

            // A raised pitch lifts the upper lids. Firm, lower notes narrow them.
            // Offset the sides slightly without preventing a full bilateral blink.
            float lid = Mathf.Clamp01(.052f + .175f * tired + .077f * sad + .074f * annoyed
                + .10f * energy - .17f * pitch + .085f * downward + .12f * Swallow);
            float left = Mathf.Max(lid, Lids(time, tired, nervous));
            float right = Mathf.Max(lid, Lids(time - .011f, tired, nervous));
            Drive("BlinkL", stare ? 0f : Mathf.Max(squint, Mathf.Max(left * human, idle.Blink)));
            Drive("BlinkR", stare ? 0f : Mathf.Max(right * human, idle.Blink));

            float follow = 1f - .8f * Mathf.Max(attention, squint);
            float glance = Pulse(Mathf.Repeat(time, 11.6f), 2.1f, 2.22f, 2.93f, 3.04f);
            float side = gazeX + idle.GazeX + follow * (.42f * glance + .067f * Mathf.Sin(3.2f * time));
            float height = gazeY + idle.GazeY - .86f * downward + follow * .07f * Mathf.Cos(4.2f * time);
            float x = Get("GazeX", stare ? 0f : Mathf.Clamp(side, -1f, 1f));
            float y = Get("GazeY", stare ? 0f : Mathf.Clamp(height, -1f, 1f));
            Set("LookLeft", x);
            Set("LookRight", -x);
            Set("LookUp", y);
            Set("LookDown", -y);
            Drive("Pupil", .24f + .07f * Mathf.Sin(time * 1.6f) + .62f * monster);

            // One corner leads a fleeting half-smile. Keep pressure on p/b/m
            // and preserve the lip silhouette of rounded vowels.
            float warmth = mood == MarianMood.Cheerful ? 1f :
                mood == MarianMood.Thoughtful ? .58f : nervous ? .36f : .15f;
            float smile = Mathf.Max(idle.Smile, attention * (.11f + .15f * warmth) * (1f - concern));
            float hint = still * warmth * (1f - .46f * tired) * (1f - seal) * .32f;
            float lead = Pulse(time, 7.07f, 7.55f, 7.94f, 8.67f);
            float trail = Pulse(time, 7.21f, 7.71f, 7.97f, 8.42f);
            float space = (1f - .93f * mouth.Close) * (1f - .74f * mouth.Round);
            float first = space * Mathf.Max(smile, hint * lead);
            float second = space * Mathf.Max(.73f * smile, .56f * hint * trail);
            Drive("SmileL", trip % 2 == 0 ? first : second);
            Drive("SmileR", trip % 2 == 0 ? second : first);
            Drive("Cheek", .56f * first + human * (.13f * energy + .16f * stress));
            float brow = .30f * attention + human * (.33f * pitch + .14f * stress + .12f * breath
                + (nervous ? .13f : .08f * sad));
            Drive("BrowUp", Mathf.Max(idle.BrowUp, brow));
            Drive("Frown", Mathf.Max(idle.Frown, .62f * concern +
                human * (.19f * annoyed + .085f * sad + .105f * energy * (1f - pitch))));
            Drive("Fear", revealed ? .56f : 0f);
            Set("Monster", monster);
            Drive("Open", stare ? .74f : Mathf.Max(Mathf.Max(idle.Open, mouth.Open), .18f * breath + .24f * wet));
            Drive("Close", stare ? 0f : Mathf.Max(mouth.Close, .34f * seal));
            Drive("Round", Mathf.Max(mouth.Round, .09f * breath + .075f * wet));
            Drive("Wide", mouth.Wide);
            Drive("Teeth", stare ? .86f : mouth.Teeth);
            Drive("Tongue", Mathf.Max(mouth.Tongue, .9f * tongue));
            Drive("JawForward", .18f * mouth.Round + .34f * monster + .12f * wet + .08f * Swallow);
        }
    }
}
