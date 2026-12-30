using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // One instance per view. Mesh, textures and material are shared, weights
    // and material parameters are local to this renderer.
    sealed class MarianFace
    {
        public static bool Valid(Mesh mesh) =>
            PassengerFaceRig.Valid(mesh) && mesh.HasVertexAttribute(VertexAttribute.Color) &&
            mesh.HasVertexAttribute(VertexAttribute.TexCoord1);

        // One material dresses the whole figure. TexCoord1.x of the mesh tells
        // the shader which part it draws: clothes, skin, eyes with mouth, or hair.
        static readonly (string slot, string file)[] Textures =
        {
            ("_MainTex", "_Kolor"), ("_Skin", "_Twarz"), ("_SkinDark", "_Negatyw"),
            ("_Relief", "_Relief"), ("_Inserts", "_Wstawki"), ("_Hair", "_Wlosy")
        };

        public static bool Valid(string path)
        {
            foreach (var texture in Textures)
                if (!Resources.Load<Texture2D>(path + texture.file)) return false;
            return true;
        }

        public static Material Dress(Shader shader, string path)
        {
            var material = new Material(shader);
            foreach (var texture in Textures)
                material.SetTexture(texture.slot, Resources.Load<Texture2D>(path + texture.file));
            return material;
        }

        readonly PassengerFaceRig rig;
        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly bool reflection;
        readonly List<(Transform joint, Vector3 bind, int group)> stretch =
            new List<(Transform,Vector3,int)>();
        float monster;
        bool revealed, neutral, stretched, cleared;
        float applied = -1f, nextSample, lastSample;
        bool speaking;
        static readonly int Amount = Shader.PropertyToID("_Monster");

        public MarianFace(SkinnedMeshRenderer skin, Transform[] bones, bool reflection)
        {
            this.skin = skin;
            this.reflection = reflection;
            rig = new PassengerFaceRig(skin);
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
        public float Weight(string key) => rig.Weight(key);
#endif
        float Get(string name, float automatic) =>
            revealed ? automatic : MarianPanel.Get(name, automatic, reflection);
        void Drive(string key, float automatic) => rig.Set(key, Get(key, automatic));

        // Sample AFTER the walk or idle and BEFORE hand IK. Absolute segment
        // lengths keep the player, hands and reflection stable while K is paused.
        public void Proportions(bool reveal)
        {
            // The event never writes to the panel, its presets or the real body.
            revealed = reflection && reveal;
            neutral = !revealed && (MarianPanel.Neutral || !PerformanceHUD.FaceEnabled && !AudioListener.pause);
            monster = Get("Monster", revealed ? 1f : 0f);
            float neck = Get("Neck", monster) * .68f;
            float arms = Get("Arms", monster) * .33f;
            float fingers = Get("Fingers", monster) * .93f;
            bool changed = neck != 0f || arms != 0f || fingers != 0f;
            if (changed || stretched)
            {
                foreach (var part in stretch)
                {
                    float gain = part.group == 0 ? neck : part.group == 1 ? arms : fingers;
                    part.joint.localPosition = part.bind * (1f + gain);
                }
                stretched = changed;
            }
            float amount = neutral ? 0f : monster;
            if (applied == amount) return;
            applied = amount;
            block.SetFloat(Amount, amount);
            skin.SetPropertyBlock(block);
        }

        // Keep speech, rehearsals, scares and close-ups at render rate. A
        // silent face gets 30 Hz, or 20 Hz across the landing. Even a fresh
        // blink's 56 ms hold fits either interval.
        public bool Due(float t, float distanceSq, bool full, bool talking)
        {
            if (neutral)
            {
                Swallow = 0f;
                if (!cleared) rig.Neutral();
                cleared = true;
                return false;
            }
            if (full || talking || speaking || cleared || t < lastSample || distanceSq < .85f * .85f)
                nextSample = t;
            else
            {
                float interval = distanceSq > 2.4f * 2.4f ? .05f : 1f / 30f;
                if (t + .0001f < nextSample)
                {
                    rig.RestoreAfterClip();
                    return false;
                }
                nextSample = Mathf.Max(nextSample + interval, t + .5f * interval);
            }
            lastSample = t;
            speaking = talking;
            cleared = false;
            return true;
        }

        public float Swallow { get; private set; }

        static float Pulse(float t, float begin, float top, float release, float end)
        {
            if (t <= begin || t >= end) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(begin, top, t)) *
                   Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release, end, t));
        }

        static float Lids(float t, float tired, bool nervous)
        {
            float Blink(float age, float fatigue) => PassengerFaceRig.Blink(age, fatigue);
            float a = Mathf.Max(Blink(t - 1.15f, tired), Blink(t - 4.77f, .64f * tired));
            float b = Mathf.Max(Blink(t - 9.18f, tired), Blink(t - 13.42f, .84f * tired));
            float c = Mathf.Max(Blink(t - 16.3f, tired), Blink(t - 21.76f, .73f * tired));
            float extra = (nervous ? 1f : .76f) * Blink(t - 5.08f - .14f * tired, .32f * tired);
            if (nervous) extra = Mathf.Max(extra, Blink(t - 13.81f, .35f * tired));
            return Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, extra));
        }

        // Even a steady look jumps by about a degree, roughly once a second.
        static float Flick(float t, float seed)
        {
            float Mark(float n) => Mathf.Repeat(Mathf.Sin(12.9898f * n + seed) * 437.585f, 2f) - 1f;
            float beat = t / .94f + .3f * Mathf.Sin(1.7f * t + seed);
            float index = Mathf.Floor(beat);
            return Mathf.Lerp(Mark(index - 1f), Mark(index), Mathf.SmoothStep(0f, 1f, 22f * (beat - index)));
        }

        // All timing is absolute so the expression can be resampled on a frozen
        // frame or applied to two renderers with independent manual overrides.
        public void Sample(float t, int trip, float squint, float downward, float attention,
                           float concern, MarianIdle idle, MarianSpeech.Expression voice, MarianMood mood = MarianMood.Thoughtful,
                           float fatigue = 0f, float inhale = 0f, float rest = 0f,
                           float gazeX = 0f, float gazeY = 0f, bool stare = false,
                           Vector2 target = default, float hold = 0f, float wander = 0f, float blink = 0f, float fear = 0f)
        {
            var mouth = voice.Mouth;
            float time = Mathf.Repeat(t + .73f * (trip % 5), 23.2f);
            float human = 1f - monster;
            float tired = Mathf.Clamp01(fatigue + (mood == MarianMood.Tired ? .21f : 0f));
            float annoyed = mood == MarianMood.Irritated ? 1f : 0f;
            float sad = mood == MarianMood.Sad ? 1f : 0f;
            bool nervous = mood == MarianMood.Nervous;
            float pitch = voice.Pitch, energy = voice.Intensity;
            float stress = voice.Accent;
            float quiet = voice.Active ? 0f : human;
            float breath = quiet * Mathf.Clamp01(inhale);
            float still = quiet * Mathf.Clamp01(rest) * (1f - breath);
            fear *= human;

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
                + .10f * energy - .17f * pitch + .085f * downward + .12f * Swallow - .3f * fear);
            // A frightened man forgets to blink.
            float left = Mathf.Max(lid, (1f - fear) * Lids(time, tired, nervous));
            float right = Mathf.Max(lid, (1f - fear) * Lids(time - .011f, tired, nervous));
            left = Mathf.Max(Mathf.Max(left, blink) * human, idle.Blink);
            right = Mathf.Max(Mathf.Max(right, blink) * human, idle.Blink);

            // Small glances of the eyes alone, unless the head already looks around.
            float follow = (1f - .8f * Mathf.Max(attention, squint)) * (1f - wander);
            float glance = Pulse(Mathf.Repeat(time, 11.6f), 2.1f, 2.22f, 2.93f, 3.04f);
            float back = Pulse(Mathf.Repeat(time, 11.6f), 5.86f, 5.97f, 6.42f, 6.58f);
            float side = gazeX + idle.GazeX + follow * (.42f * glance - .26f * back);
            float height = gazeY + idle.GazeY - .86f * downward + follow * (.09f * glance - .13f * back);
            float jitter = Mathf.Lerp(wander, 1f, hold);
            // The head stops a few degrees short of the person it turns to. The
            // eyes cover the rest and stay on the target while the head sways.
            side = Mathf.Lerp(side, target.x, hold);
            height = Mathf.Lerp(height, target.y, hold);
            if (jitter > 0f)
            {
                side += .05f * jitter * Flick(t, 1.3f);
                height += .04f * jitter * Flick(t, 4.1f);
            }
            // Keep automatic diagonal glances inside the eye's useful range.
            // Panel sliders may still test the full travel on either axis.
            float scale = Mathf.Max(1f, Mathf.Sqrt(side * side + height * height));
            side = Get("GazeX", stare ? 0f : side / scale);
            height = Get("GazeY", stare ? 0f : height / scale);
            if (height > 0f) height *= 1f - Mathf.Min(left, right);
            rig.Gaze(side, height);
            // A downward look already lowers the upper lid. Subtract that part
            // of the way, or a blink would push the lid below the lower one.
            float way = 1f - .27f * Mathf.Clamp01(-height);
            rig.Set("BlinkL", way * Get("BlinkL", stare ? 0f : Mathf.Max(squint, left)));
            rig.Set("BlinkR", way * Get("BlinkR", stare ? 0f : right));
            float pupil = .25f + .035f * Mathf.Sin(time * (12f * Mathf.PI / 23.2f)) + .065f * energy;
            Drive("Pupil", stare ? .92f : pupil + .56f * monster + .22f * fear);

            // One corner leads a fleeting half-smile. Keep pressure on p/b/m
            // and preserve the lip silhouette of rounded vowels.
            float warmth = mood == MarianMood.Cheerful ? 1f :
                mood == MarianMood.Thoughtful ? .58f : nervous ? .36f : .15f;
            float smile = Mathf.Max(idle.Smile, attention * (.11f + .15f * warmth) * (1f - concern)) * (1f - fear);
            float hint = still * warmth * (1f - .46f * tired) * (1f - seal) * (1f - fear) * .32f;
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
            brow = Mathf.Max(brow, .78f * fear);
            Drive("BrowUp", Mathf.Max(idle.BrowUp, brow));
            Drive("Frown", Mathf.Max(Mathf.Max(idle.Frown, .34f * fear), .62f * concern +
                human * (.19f * annoyed + .085f * sad + .105f * energy * (1f - pitch))));
            Drive("Fear", revealed ? .56f : .5f * fear);
            rig.Set("Monster", monster);
            // Fade out a yawn or a cough as speech takes over. A held
            // consonant must close the mouth even as the voice fades.
            float idleOpen = idle.Open * (1f - Mathf.Max(mouth.Strength, mouth.Close));
            float open = Mathf.Max(Mathf.Max(idleOpen, mouth.Open), .18f * breath + .24f * wet + .13f * fear * quiet);
            float round = Mathf.Max(mouth.Round, .09f * breath + .075f * wet + .15f * fear * quiet);
            // Cross from lip contact to visible incisors through the rest pose.
            float contact = Mathf.Max(mouth.Close, .34f * seal) - mouth.Teeth;
            Drive("Open", stare ? .74f : open);
            Drive("Close", stare ? 0f : Mathf.Max(0f, contact));
            Drive("Round", stare ? 0f : round);
            Drive("Wide", stare ? 0f : mouth.Wide);
            Drive("Teeth", stare ? .86f : Mathf.Max(0f, -contact));
            Drive("Tongue", stare ? 0f : Mathf.Max(mouth.Tongue, .9f * tongue));
            Drive("JawForward", stare ? .34f : .18f * mouth.Round + .34f * monster + .12f * wet + .08f * Swallow);
        }
    }
}
