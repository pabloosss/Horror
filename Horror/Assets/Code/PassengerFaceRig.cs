using System;
using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // One instance per view. A passenger supplies the expression and clock.
    // The head asset supplies these shape names in any FBX order.
    public sealed class PassengerFaceRig
    {
        static readonly string[] Names =
        {
            "Open", "Close", "Round", "Wide", "Teeth", "JawForward", "Frown", "BrowUp",
            "Cheek", "Fear", "Monster", "SmileL", "BlinkL", "SmileR", "BlinkR", "Pupil",
            "LookLeft", "LookRight", "LookUp", "LookDown", "Tongue"
        };

        readonly SkinnedMeshRenderer skin;
        readonly float[] weights;
        readonly Dictionary<string,int> keys = new Dictionary<string,int>(Names.Length);

        static int Index(Mesh mesh, string name)
        {
            string suffix = "." + name;
            for (int i = 0; i < mesh.blendShapeCount; ++i)
            {
                string key = mesh.GetBlendShapeName(i);
                if (key == name || key.EndsWith(suffix, StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        public static bool Valid(Mesh mesh)
        {
            if (!mesh) return false;
            foreach (var name in Names) if (Index(mesh, name) < 0) return false;
            return true;
        }

        public PassengerFaceRig(SkinnedMeshRenderer skin)
        {
            this.skin = skin;
            var mesh = skin.sharedMesh;
            weights = new float[mesh.blendShapeCount];
            foreach (var name in Names)
            {
                int index = Index(mesh, name);
                if (index < 0) throw new ArgumentException("Brak kształtu twarzy " + name, nameof(skin));
                keys.Add(name, index);
                weights[index] = skin.GetBlendShapeWeight(index);
            }
        }

#if UNITY_EDITOR
        public float Weight(string name) => skin.GetBlendShapeWeight(keys[name]) * .01f;
#endif
        public void Set(string name, float value)
        {
            int index = keys[name];
            float next = 100f * Mathf.Clamp01(value);
            // The FBX clips contain zeroed facial tracks. Reassert active
            // weights after a body sample, but release a channel only once.
            if (next == 0f && weights[index] == 0f) return;
            weights[index] = next;
            skin.SetBlendShapeWeight(index, next);
        }

        internal void RestoreAfterClip()
        {
            for (int i = 0; i < weights.Length; ++i)
                if (weights[i] != 0f) skin.SetBlendShapeWeight(i, weights[i]);
        }

        // Signed controls always release the previous direction on both axes.
        public void Gaze(float horizontal, float vertical)
        {
            Set("LookLeft", horizontal);
            Set("LookRight", -horizontal);
            Set("LookUp", vertical);
            Set("LookDown", -vertical);
        }

        public void Neutral()
        {
            foreach (var name in Names) Set(name, 0f);
        }

        // Even with a small offset between eyes both lids seal for a full
        // frame at 24 FPS. Fatigue slows reopening more than closing.
        public static float Blink(float seconds, float fatigue)
        {
            float tired = Mathf.Clamp01(fatigue);
            float close = .061f + .035f * tired;
            float hold = .117f + .093f * tired;
            float end = .226f + .192f * tired;
            if (seconds <= 0f || seconds >= end) return 0f;
            return seconds < close ? Mathf.SmoothStep(0f, 1f, seconds / close)
                : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(hold, end, seconds));
        }
    }
}
