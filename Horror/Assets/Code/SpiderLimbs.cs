using System;
using UnityEngine;

namespace Winda
{
    // Additional joints only on the runtime mesh. Retain the 52 original bones
    // and all existing weight blends where a claw meets the skin or an elbow.
    sealed class SpiderLimbs : IDisposable
    {
        readonly struct Curve
        {
            public readonly Vector3 pivot, middle, bend, tip;

            public Curve(Vector3 start, Vector3 knee, Vector3 end, Vector3? guide = null)
            {
                pivot = start;
                middle = guide ?? (start + knee) * .5f;
                bend = knee;
                tip = end;
            }

            static float DistanceSquared(Vector3 p, Vector3 a, Vector3 b)
            {
                Vector3 edge = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, edge) / edge.sqrMagnitude);
                return (p - a - edge * t).sqrMagnitude;
            }

            public float DistanceSquared(Vector3 p) =>
                Mathf.Min(DistanceSquared(p, pivot, middle),
                    Mathf.Min(DistanceSquared(p, middle, bend), DistanceSquared(p, bend, tip)));
        }

        // Centrelines measured on Pajeczak.fbx in bind space (metres, +Z up,
        // +Y towards the back). The two sides have different joint locations.
        static readonly Curve[] Curves =
        {
            new Curve(new Vector3(-.335f,.150f,1.510f), new Vector3(-.495f,.235f,1.321f), new Vector3(-.500f,.270f,.974f)),
            new Curve(new Vector3(-.323f,.220f,1.350f), new Vector3(-.393f,.278f,1.110f), new Vector3(-.363f,.297f,.930f)),
            new Curve(new Vector3(-.346f,.041f,1.363f), new Vector3(-.582f,-.014f,1.179f), new Vector3(-.652f,-.033f,.766f), new Vector3(-.435f,.016f,1.350f)),
            new Curve(new Vector3(-.343f,.017f,1.256f), new Vector3(-.519f,.023f,.970f), new Vector3(-.500f,.039f,.624f), new Vector3(-.430f,.006f,1.220f)),
            new Curve(new Vector3(-.300f,.079f,1.040f), new Vector3(-.378f,.083f,.900f), new Vector3(-.257f,.060f,.453f)),
            new Curve(new Vector3(-.472f,-.144f,.799f), new Vector3(-.465f,-.155f,.580f), new Vector3(-.390f,-.142f,.404f)),
            new Curve(new Vector3(.324f,.164f,1.526f), new Vector3(.456f,.239f,1.370f), new Vector3(.510f,.270f,1.226f), new Vector3(.407f,.218f,1.461f)),
            new Curve(new Vector3(.341f,.184f,1.377f), new Vector3(.445f,.244f,1.188f), new Vector3(.429f,.269f,.854f), new Vector3(.390f,.212f,1.374f)),
            new Curve(new Vector3(.344f,.054f,1.403f), new Vector3(.590f,.022f,1.215f), new Vector3(.659f,-.004f,.858f), new Vector3(.457f,.052f,1.400f)),
            new Curve(new Vector3(.348f,.020f,1.272f), new Vector3(.549f,-.018f,.988f), new Vector3(.561f,-.004f,.628f), new Vector3(.435f,0f,1.234f)),
            new Curve(new Vector3(.294f,.072f,1.018f), new Vector3(.356f,.078f,.902f), new Vector3(.238f,.059f,.465f)),
            new Curve(new Vector3(.451f,-.145f,.808f), new Vector3(.440f,-.155f,.600f), new Vector3(.366f,-.142f,.407f))
        };

        struct Limb
        {
            public Transform upper, lower;
            public Vector3 fanAxis, sweepAxis;
        }

        readonly Limb[] limbs = new Limb[Curves.Length];
        readonly Mesh mesh;
        public int ActiveCount { get; private set; }

        public static bool Ready(SkinnedMeshRenderer skin)
        {
            if (!skin || !skin.sharedMesh || !skin.sharedMesh.isReadable) return false;
            var bones = skin.bones;
            if (bones.Length != skin.sharedMesh.bindposes.Length) return false;
            bool Has(string name) => Array.Exists(bones, t => t && t.name == name);
            return Has("Chest") && Has("Spine") && Has("UpperChest") && Has("Hips") &&
                Has("Head") && Has("LeftUpperArm") && Has("RightUpperArm");
        }

        // Recover the source coordinate frame from bind matrices. The Unity
        // importer may change units, handedness, axis conventions and vertex order.
        static Matrix4x4 SourceFrame(Transform[] bones, Matrix4x4[] bind)
        {
            Vector3 Joint(string name) =>
                bind[Array.FindIndex(bones, t => t && t.name == name)].inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 hips = Joint("Hips");
            Vector3 up = Joint("UpperChest") - hips;
            float unit = up.magnitude / .42420f;
            up.Normalize();
            Vector3 left = Vector3.ProjectOnPlane(Joint("LeftUpperArm") - Joint("RightUpperArm"), up).normalized;
            Vector3 back = Vector3.Cross(up, left).normalized;
            if (Vector3.Dot(back, Joint("Head") - hips) > 0f) back = -back;
            Matrix4x4 frame = Matrix4x4.identity;
            frame.SetColumn(0, left * unit);
            frame.SetColumn(1, back * unit);
            frame.SetColumn(2, up * unit);
            Vector3 origin = hips - frame.MultiplyVector(new Vector3(-.00744f, -.10419f, 1.01956f));
            frame.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1f));
            return frame;
        }

        // Unity requires influences in descending order.
        static BoneWeight Weights(int parent, int joint, float root, float end)
        {
            static void Order(ref int a, ref float x, ref int b, ref float y)
            {
                if (y <= x) return;
                (a, b) = (b, a);
                (x, y) = (y, x);
            }
            int tip = joint + 1;
            float body = 1f - root, lower = root * end, upper = root - lower;
            Order(ref joint, ref upper, ref tip, ref lower);
            Order(ref parent, ref body, ref joint, ref upper);
            Order(ref joint, ref upper, ref tip, ref lower);
            return new BoneWeight {
                boneIndex0 = parent, weight0 = body,
                boneIndex1 = joint, weight1 = upper,
                boneIndex2 = tip, weight2 = lower
            };
        }

        public SpiderLimbs(SkinnedMeshRenderer skin)
        {
            if (!Ready(skin))
            {
                Debug.LogError("Sprawdź szkielet i włącz Read/Write w Pajeczak.fbx, aby poruszać odnóżami.", skin);
                return;
            }
            Mesh source = skin.sharedMesh;
            var bones = skin.bones;
            var bind = source.bindposes;
            int first = bones.Length;
            int chest = Array.FindIndex(bones, t => t && t.name == "Chest");
            int spine = Array.FindIndex(bones, t => t && t.name == "Spine");
            var frame = SourceFrame(bones, bind);
            var inverse = frame.inverse;
            var points = source.vertices;
            var weights = source.boneWeights;
            var hits = new int[limbs.Length];
            int Anchor(int i) => i % 6 < 4 ? chest : spine;

            // Only the rigid parts attached to Chest or Spine qualify. Assign
            // split vertices by position so texture seams stay welded in motion.
            for (int v = 0; v < points.Length; ++v)
            {
                int parent = weights[v].boneIndex0;
                if ((parent != chest && parent != spine) || weights[v].weight0 < .999f) continue;
                Vector3 p = inverse.MultiplyPoint3x4(points[v]);
                float nearest = .09f * .09f;
                int index = -1;
                for (int i = 0; i < Curves.Length; ++i)
                {
                    if (parent != Anchor(i) || (p.x < 0f) != (i < 6)) continue;
                    float distance = Curves[i].DistanceSquared(p);
                    if (distance >= nearest) continue;
                    nearest = distance;
                    index = i;
                }
                if (index < 0) continue;
                var curve = Curves[index];
                float along = Vector3.Dot(p - curve.pivot, (curve.bend - curve.pivot).normalized);
                float root = Mathf.SmoothStep(0f, 1f, (along - .02f) / .085f);
                if (root <= 0f) continue;
                float knuckle = Vector3.Dot(p - curve.bend, (curve.tip - curve.pivot).normalized);
                float end = Mathf.SmoothStep(0f, 1f, .5f + knuckle / .11f);
                weights[v] = Weights(parent, first + index * 2, root, end);
                if (++hits[index] == 1) ActiveCount++;
            }

            if (ActiveCount != limbs.Length)
            {
                Debug.LogError("Sprawdź dopasowanie odnóży do siatki Pajeczak.fbx.", skin);
                return;
            }
            Array.Resize(ref bones, first + limbs.Length * 2);
            Array.Resize(ref bind, bones.Length);

            Transform AddJoint(int index, int parent, Vector3 point)
            {
                var joint = new GameObject("Pazur " + (index - first)).transform;
                joint.SetParent(bones[parent], false);
                joint.localPosition = bind[parent].MultiplyPoint3x4(frame.MultiplyPoint3x4(point));
                bind[index] = Matrix4x4.Translate(-joint.localPosition) * bind[parent];
                return bones[index] = joint;
            }

            for (int i = 0; i < limbs.Length; ++i)
            {
                int parent = Anchor(i), joint = first + i * 2;
                var axes = bind[parent] * frame;
                Vector3 down = axes.MultiplyVector(Vector3.back).normalized;
                Vector3 outer = axes.MultiplyVector(i < 6 ? Vector3.left : Vector3.right).normalized;
                Vector3 forward = axes.MultiplyVector(Vector3.down).normalized;
                limbs[i] = new Limb {
                    upper = AddJoint(joint, parent, Curves[i].pivot),
                    lower = AddJoint(joint + 1, joint, Curves[i].bend),
                    fanAxis = Vector3.Cross(down, outer).normalized,
                    sweepAxis = Vector3.Cross(down, forward).normalized
                };
            }
            mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = "Pajęczak — ruchome odnóża";
            mesh.bindposes = bind;
            mesh.boneWeights = weights;
            skin.bones = bones;
            skin.sharedMesh = mesh;
        }

        public void Pose(float time, float alert, float attack)
        {
            if (!mesh) return;
            float spread = Mathf.SmoothStep(0f, 1f, attack);
            for (int i = 0; i < limbs.Length; ++i)
            {
                Limb limb = limbs[i];
                int row = i % 6;
                float phase = time * (2.47f + .105f * row) - row * 1.09f + (i < 6 ? .82f : 0f);
                float wave = Mathf.Sin(phase), follow = Mathf.Sin(phase - .82f);
                float recoil = Mathf.Sin(phase * 2.73f) * (.8f + 1.2f * alert);
                float open = row < 2 ? 19f : row < 4 ? 10f : 14f;
                float lift = open * (.42f * alert + .74f * attack);
                // Fold the wide middle pair at the door jamb while the
                // lower hooks swing forward into the opening.
                if (row == 2 || row == 3) lift -= 15f * attack;
                float strike = attack * (row < 2 ? 14f : row < 4 ? 9f : 38f);
                limb.upper.localRotation =
                    Quaternion.AngleAxis(strike + follow * 4f + recoil, limb.sweepAxis) *
                    Quaternion.AngleAxis(lift + (2.7f + alert) * wave, limb.fanAxis);
                limb.lower.localRotation =
                    Quaternion.AngleAxis((row < 4 ? 9f : 24f) * spread + 6f * wave, limb.sweepAxis) *
                    Quaternion.AngleAxis(5.5f * follow + lift * .55f - recoil, limb.fanAxis);
            }
        }

        public void Dispose()
        {
            if (!mesh) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
            else UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
}
