using System.Collections.Generic;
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

    // Owned by the reflected FBX only. Positions are metres in the cabin,
    // measured on the businessman's Stoi pose, including its 4° head tilt.
    sealed class BusinessAnomalies
    {
        static readonly string[] Names = { "Index", "Middle", "Ring", "Little" };
        static readonly int Gaze = Shader.PropertyToID("_Gaze");
        static readonly int WorldToEyes = Shader.PropertyToID("_WorldToEyes");
        readonly Material material;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly SkinnedMeshRenderer skin;
        readonly Transform head;
        readonly Quaternion faceFromHead;
        readonly Joint upper, lower, palm;
        readonly Finger[] fingers = new Finger[4];
        bool darkened, raised;

        public static bool Ready(Dictionary<string, Transform> bones)
        {
            foreach (var name in Names)
                foreach (var joint in new[] { "Proximal", "Intermediate", "Distal" })
                    if (!bones.ContainsKey("Left" + name + joint)) return false;
            return Resources.Load<Shader>("Helena/Odbicie");
        }

        public BusinessAnomalies(Transform mark, Dictionary<string, Transform> bones,
            SkinnedMeshRenderer skin, Texture2D texture)
        {
            this.skin = skin;
            head = bones["Head"];
            faceFromHead = Quaternion.Inverse(head.rotation) * mark.rotation * Quaternion.Euler(4f, 0, 0);
            // Same Standard lighting as the suit. The shader's second model
            // blend remains at zero, so every pixel belongs to this one FBX.
            material = new Material(Resources.Load<Shader>("Helena/Odbicie"));
            skin.sharedMaterial = material;
            block.SetTexture("_MainTex", texture);
            block.SetFloat("_EyeSpacing", .0676f);
            skin.SetPropertyBlock(block);

            var cabin = mark.parent;
            var hand = bones["LeftHand"];
            var forearm = bones["LeftLowerArm"];
            // Share the twist between the forearm and wrist. The palm stops
            // short of the glass, with the thumb towards the operator.
            upper = new Joint(bones["LeftUpperArm"], forearm, cabin.TransformDirection(-.09f,-.38f,-1));
            lower = new Joint(forearm, hand, cabin.TransformDirection(.02f,.95f,-1), -88);
            var forward = bones["LeftMiddleProximal"].position - hand.position;
            var across = bones["LeftIndexProximal"].position - bones["LeftLittleProximal"].position;
            var basis = Quaternion.LookRotation(forward, Vector3.Cross(across, forward));
            var target = cabin.rotation * Quaternion.LookRotation(new Vector3(.08f,1,-.28f),
                                                                  new Vector3(1,-.14f,-.27f));
            palm = new Joint(hand, target * Quaternion.Inverse(basis) * hand.rotation);
            for (int i = 0; i < fingers.Length; ++i)
                fingers[i] = new Finger(bones, i, target);
            // Caller re-samples Stoi after capturing this pose.
        }

        // Bind-space eye centres from biznesmen.py, relative to the head joint.
        Quaternion Face => head.rotation * faceFromHead;
        Vector3 Eyes => head.position + Face * new Vector3(.002f, .119825f, .131649f);

        public bool InView(CabinMirror mirror)
        {
            var camera = mirror.Viewer;
            if (!mirror.isActiveAndEnabled || !camera.isActiveAndEnabled) return false;
            Vector3 face = mirror.Reflect(Eyes);
            var p = camera.WorldToViewportPoint(face);
            if (p.z <= 0 || p.x < .1f || p.x > .9f || p.y < .1f || p.y > .9f) return false;
            // A face in the camera frustum can still be beyond the pane itself.
            var glass = mirror.transform;
            var a = glass.InverseTransformPoint(camera.transform.position);
            var b = glass.InverseTransformPoint(face);
            if (a.z * b.z >= 0) return false;
            var hit = Vector3.Lerp(a, b, a.z / (a.z - b.z));
            return Mathf.Abs(hit.x) < .5f && Mathf.Abs(hit.y) < .5f;
        }

        public void Apply(float eyes, float reach, float time)
        {
            if (eyes > 0 || darkened)
            {
                darkened = eyes > 0;
                block.SetFloat(Gaze, eyes);
                block.SetMatrix(WorldToEyes, Matrix4x4.TRS(Eyes, Face, Vector3.one).inverse);
                skin.SetPropertyBlock(block);
            }
            if (reach <= 0 && !raised) return;
            raised = reach > 0;
            upper.Blend(reach);
            lower.Blend(reach);
            palm.Blend(reach);
            for (int i = 0; i < fingers.Length; ++i)
            {
                // A short beckoning motion travels from index to little finger.
                float beat = Mathf.Repeat(time - i*.14f, 2.8f);
                float curl = Mathf.SmoothStep(0, .64f, 1f - Mathf.Abs(beat-.43f)/.43f);
                fingers[i].Pose(reach, curl * Mathf.InverseLerp(.78f,1f,reach));
            }
        }

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(material);
            else Object.DestroyImmediate(material);
        }

        readonly struct Joint
        {
            readonly Transform bone;
            readonly Quaternion rest, lifted;

            public Joint(Transform bone, Transform child, Vector3 aim, float roll = 0f)
                : this(bone, Quaternion.AngleAxis(roll, aim) *
                    Quaternion.FromToRotation(child.position - bone.position, aim) * bone.rotation) { }

            public Joint(Transform bone, Quaternion rotation)
            {
                this.bone = bone;
                rest = bone.localRotation;
                bone.rotation = rotation;
                lifted = bone.localRotation;
            }

            public void Blend(float t) => bone.localRotation = Quaternion.Slerp(rest, lifted, t);
        }

        readonly struct Finger
        {
            readonly Transform middle, tip;
            readonly Joint knuckle, bend;
            readonly Vector3 first, second;
            readonly float stretch;

            public Finger(Dictionary<string, Transform> bones, int i, Quaternion palm)
            {
                string name = "Left" + Names[i];
                var root = bones[name + "Proximal"];
                middle = bones[name + "Intermediate"];
                tip = bones[name + "Distal"];
                first = middle.localPosition;
                second = tip.localPosition;
                stretch = i == 1 ? 1f : i == 3 ? .58f : .77f;
                float spread = .15f*i - .21f;
                knuckle = new Joint(root, middle, palm * new Vector3(spread,.04f,1));
                bend = new Joint(middle, tip, palm * new Vector3(spread,.11f,1));
            }

            public void Pose(float reach, float curl)
            {
                float open = reach*(1f-curl);
                knuckle.Blend(open);
                bend.Blend(open);
                // Lengthen the two phalanges without widening the hand or nails.
                middle.localPosition = first * (1f + reach*stretch);
                tip.localPosition = second * (1f + reach*stretch);
            }
        }
    }
}
