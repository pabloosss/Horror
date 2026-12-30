using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Winda
{
    // One small double-sided, slightly bowed paper print per view. No collider.
    // The operator stays at the panel. Bring the image directly into their view.
    sealed class MarianHands
    {
        readonly Transform upper, hand, left, hip, neck;
        readonly Transform[] knuckle = new Transform[5], middle = new Transform[5], tip = new Transform[5];
        readonly Transform paper;
        readonly Material stock;
        readonly Mesh sheet;
        readonly Vector3 paperScale;
        int previous = -1;

        public MarianHands(Transform model, Transform[] bones)
        {
            Transform Bone(string name) => System.Array.Find(bones, x => x.name == name);
            upper = Bone("RightUpperArm");
            hand = Bone("RightHand");
            left = Bone("LeftHand");
            hip = Bone("Hips");
            neck = Bone("Neck");
            string[] names = { "Index", "Middle", "Ring", "Little", "Thumb" };
            for (int i = 0; i < names.Length; i++)
            {
                string root = "Right" + names[i];
                knuckle[i] = Bone(root + "Proximal");
                middle[i] = Bone(root + "Intermediate");
                tip[i] = Bone(root + "Distal");
            }

            var shader = Resources.Load<Shader>("Marian/Odbitka");
            var texture = Resources.Load<Texture2D>("Marian/Odbitki");
            if (!shader || !texture) return;
            stock = new Material(shader) { mainTexture = texture, name = "Odbitka • papier" };
            sheet = Page();
            paper = new GameObject("Odbitka Mariana").transform;
            paper.SetParent(model, false);
            var scale = model.lossyScale;
            paperScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            paper.gameObject.AddComponent<MeshFilter>().sharedMesh = sheet;
            var renderer = paper.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = stock;
            Hide();
        }

        static Mesh Page()
        {
            const int strips = 10;
            var v = new Vector3[2 * (strips + 1)];
            var uv = new Vector2[v.Length];
            var triangles = new int[strips * 6];
            for (int i = 0; i <= strips; i++)
            {
                float u = i / (float)strips, x = (u - .5f) * .172f;
                int a = 2 * i;
                v[a] = new Vector3(x, -.058f, x * x * .58f);
                v[a + 1] = v[a] + Vector3.up * .116f;
                uv[a] = new Vector2(u, 0);
                uv[a + 1] = new Vector2(u, 1);
                if (i == strips) continue;
                int b = 6 * i;
                triangles[b] = a; triangles[b+1] = a+1; triangles[b+2] = a+2;
                triangles[b+3] = a+2; triangles[b+4] = a+1; triangles[b+5] = a+3;
            }
            var mesh = new Mesh { name = "Odbitka • 17 × 12 cm", vertices = v, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

#if UNITY_EDITOR
        public Transform Paper => paper;
        public Vector3 IndexDirection => (middle[0].position - knuckle[0].position).normalized;
        public Vector3 IndexStart => knuckle[0].position;
#endif
        public void Hide() { if (paper && paper.gameObject.activeSelf) paper.gameObject.SetActive(false); }

        public void Dispose()
        {
            void Free(Object o)
            {
                if (!o) return;
                if (Application.isPlaying) Object.Destroy(o);
                else Object.DestroyImmediate(o);
            }
            if (paper) Free(paper.gameObject);
            Free(stock);
            Free(sheet);
        }

        public void Rest(float t, float tension, float weight, Vector3 up)
        {
            if (weight <= .001f) return;
            float flutter = .48f * Mathf.Sin(37f * t) + .36f * Mathf.Sin(48.4f * t) + .16f * Mathf.Sin(21f * t);
            float tremor = (.39f + .62f * tension) * flutter * weight;
            hand.rotation = Quaternion.AngleAxis(tremor, up) * hand.rotation;
            left.rotation = Quaternion.AngleAxis(-.73f * tremor, up) * left.rotation;
            float flick = Mathf.Max(0f, Mathf.Sin(t * 3.8f)) * tension * weight;
            for (int i = 0; i < 4; ++i)
                if (knuckle[i] && middle[i])
                    Aim(knuckle[i], middle[i], (middle[i].position - knuckle[i].position).normalized +
                        .12f * flick * (hip.position - hand.position).normalized, 1f);
        }

        static void Aim(Transform a, Transform b, Vector3 direction, float w)
        {
            if (!a || !b || direction.sqrMagnitude < 1e-8f) return;
            Quaternion delta = Quaternion.FromToRotation(b.position - a.position, direction);
            a.rotation = Quaternion.Slerp(Quaternion.identity, delta, w) * a.rotation;
        }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Beat(float t, float a, float b, float c, float d) => Ease(a,b,t) * (1f - Ease(c,d,t));

        // Where the right hand should be, in world space. MarianArms brings it there.
        public struct Aimed
        {
            public Vector3 wrist, knuckles, index, elbow;
            public float weight;
            public bool finger;
        }

        bool show;
        float weight, lift;
        Vector3 direction;
        Quaternion rotation;

        public Aimed Plan(int id, float t, float gain, Vector3 viewer, Vector3 button)
        {
            show = id == MarianBehaviour.Print;
            weight = 0f;
            if ((!show && id != MarianBehaviour.Point) || gain <= .001f || !knuckle[1] || !knuckle[3] ||
                !knuckle[0] || !middle[0] || (show && !paper)) return default;
            weight = gain * (show ? Beat(t,0,.65f,5.21f,5.9f) : Beat(t,.30f,1.26f,2.12f,3.28f));
            var up = (neck.position - hip.position).normalized;
            var side = Vector3.ProjectOnPlane(upper.position - neck.position, up).normalized;
            var front = Vector3.Cross(side, up).normalized;
            lift = Beat(t, .84f, 2.04f, 3.98f, 5.12f);
            Vector3 wrist;
            Quaternion desired;
            rotation = Quaternion.identity;
            if (show)
            {
                var outwards = (viewer - upper.position).normalized;
                var center = upper.position + .444f * outwards - .006f * up + .024f * side;
                var aim = Quaternion.LookRotation(center - viewer, up);
                rotation = Quaternion.Slerp(aim * Quaternion.Euler(-78, -15, -9), aim *
                    Quaternion.Euler(-3f, 3f * Mathf.Sin(t * 2.2f), -3f + .67f * Mathf.Sin(t * 4f)), lift);
                var edge = center + rotation * new Vector3(-.072f, -.044f, 0f);
                var pocket = hip.position + .255f * side + .183f * front + .069f * up;
                var pinch = Vector3.Lerp(pocket, edge, lift) + (.06f * front + .062f * side) * (4f * lift * (1f - lift));
                // Let the palm follow the forearm while the bent index supports
                // the back of the print. A vertical palm would overextend the arm.
                var path = Vector3.Lerp(.64f * front - .69f * up - .27f * side, .9f * outwards + .45f * up, lift);
                desired = Quaternion.LookRotation(path, rotation * Vector3.left);
                direction = rotation * new Vector3(-.12f, 1f, 0f).normalized;
                var palm = Quaternion.LookRotation(knuckle[1].position - hand.position, knuckle[0].position - knuckle[3].position);
                float indexPad = Vector3.Distance(knuckle[0].position, middle[0].position) - .005f;
                wrist = pinch + .010f * (rotation * Vector3.forward) - indexPad * direction
                      - desired * Quaternion.Inverse(palm) * (knuckle[0].position - hand.position);
            }
            else
            {
                // Indicate the actual key, never press it or move the player. The panel is
                // behind him, so the arm follows the body once he turns back.
                direction = (button - upper.position).normalized;
                float turn = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(direction, side), Vector3.Dot(direction, front)) * Mathf.Rad2Deg + 90f, 360f) - 90f;
                if (turn > 152f) direction = Quaternion.AngleAxis(152f - turn, up) * direction;
                wrist = upper.position + .389f * direction - .056f * up;
                if (turn <= 152f) direction = (button - wrist).normalized;
                desired = Quaternion.LookRotation(direction, up);
            }
            return new Aimed
            {
                wrist = wrist, knuckles = desired * Vector3.forward, index = desired * Vector3.up, weight = weight, finger = !show,
                elbow = show ? .86f * side - up - .17f * front : .85f * side - up + .74f * front
            };
        }

        // The fingers, the thumb and the print, once the arm is in its place.
        public void Finish(float t, float gain, int number, Vector3 button)
        {
            if (!show || gain <= .001f) Hide();
            if (weight <= 0f) return;
            float w = weight;
            var up = (neck.position - hip.position).normalized;

            // The index sits about 2 cm off the wrist axis on this skeleton. It aims at the
            // button only with the arm out, or it would turn back over the falling hand.
            if (!show)
            {
                var exact = (button - knuckle[0].position).normalized;
                if (Vector3.Dot(exact, direction) > .97f) direction = exact;
                w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, 1f, w));
            }
            var curl = show ? rotation * Vector3.forward : -up;
            for (int i = 0; i < 4; ++i)
            {
                float amount = i == 0 ? 0f : .91f + i * .084f;
                if (show && i > 0)
                {
                    Aim(knuckle[i], middle[i], direction + (.11f + .04f * i) * curl, w);
                    Aim(middle[i], tip[i], .55f * direction + amount * curl, w);
                }
                else
                {
                    Aim(knuckle[i], middle[i], direction + amount * curl, w);
                    Aim(middle[i], tip[i], (i == 0 ? 1f : -.6f) * direction + amount * curl, w);
                }
            }
            if (!show) return;
            float reveal = gain * Beat(t, .62f, 1.06f, 4.88f, 5.26f);
            if (reveal <= .001f) { Hide(); return; }
            if (number != previous) { stock.SetFloat("_Frame", number); previous = number; }
            var corner = middle[0].position - .005f * direction - .010f * curl;
            if (knuckle[4] && middle[4])
            {
                var thumb = corner - .012f * direction - .007f * curl;
                Aim(knuckle[4], middle[4], thumb - knuckle[4].position - .018f * direction, w);
                Aim(middle[4], tip[4], thumb - middle[4].position, w);
            }
            // The lower edge emerges from the jacket and returns to the same pocket.
            paper.localScale = Vector3.Scale(paperScale, new Vector3(Mathf.Min(1f, reveal * 2f), reveal, 1f));
            paper.SetPositionAndRotation(corner + rotation * new Vector3(.072f * Mathf.Min(1f, reveal * 2f),
                .044f * reveal, 0f), rotation);
            if (!paper.gameObject.activeSelf) paper.gameObject.SetActive(true);
        }
    }
}
