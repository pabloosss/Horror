using UnityEngine;

namespace Winda
{
    // The human has separate eyeballs under the eyelid mesh, with no facial
    // joints. Add one local shape to his instance, preserving the original UVs.
    sealed class BusinessBlink
    {
        readonly SkinnedMeshRenderer skin;
        readonly Mesh copy;
        bool blinking;

        static float Ramp(float a, float b, float t) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

        public BusinessBlink(Transform cabin, SkinnedMeshRenderer skin)
        {
            this.skin = skin;
            var source = skin.sharedMesh;
            if (!source.isReadable || source.blendShapeCount != 0) return;
            var bind = cabin.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            var inverse = bind.inverse;
            var offsets = source.vertices;
            int left = 0, right = 0;
            for (int i = 0; i < offsets.Length; i++)
            {
                var p = bind.MultiplyPoint3x4(offsets[i]);
                offsets[i] = Vector3.zero;
                // Measured orbital rims on BiznesmenRuch, in metres. The
                // upper lid moves farther and rolls over the front of the eye.
                float x = Mathf.Abs(Mathf.Abs(p.x-.0015f)-.034f);
                if (x >= .021f || p.z <= .056f || Mathf.Abs(p.y-1.606f) > .018f) continue;
                float h = p.y - (1.6038f + .0025f*Ramp(.002f,.021f,x));
                float edge = h >= 0 ? .011f : .007f;
                float w = Ramp(.021f,.014f,x) * Ramp(edge+.0037f,edge,Mathf.Abs(h)) * Ramp(.056f,.064f,p.z);
                if (w <= 0) continue;
                float roll = .003f * Ramp(.0765f,.0755f,p.z) * Ramp(.071f,.074f,p.z) * Ramp(.004f,.006f,h);
                offsets[i] = inverse.MultiplyVector(new Vector3(0, -.91f*h*w, roll*w));
                if (p.x < 0) left++; else right++;
            }
            // A different mesh or import basis should simply skip the blink.
            if (left < 20 || right < 20 || left + right > 480) return;
            copy = Object.Instantiate(source);
            copy.AddBlendShapeFrame("Mrugnięcie", 100f, offsets, null, null);
            skin.sharedMesh = copy;
        }

        public void Pose(float seconds)
        {
            if (!copy) return;
            float t = Mathf.Repeat(seconds, 14.8f);
            t -= t < 4f ? 2.45f : t < 9f ? 6.27f : 11.84f;
            float weight = Ramp(-.08f,0,t) * Ramp(.16f,.025f,t);
            if (weight > 0 || blinking) skin.SetBlendShapeWeight(0, weight*100f);
            blinking = weight > 0;
        }

        public void Dispose()
        {
            if (!copy) return;
            if (Application.isPlaying) Object.Destroy(copy);
            else Object.DestroyImmediate(copy);
        }
    }
}
