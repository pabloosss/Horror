using UnityEngine;
using UnityEngine.Rendering;
using Parts = Winda.MarianCameraV2.Parts;

namespace Winda
{
    // What he keeps in his jacket: the key to room 212 on a brass hotel tag and a
    // handkerchief. One set per view, painted with the camera's palette.
    sealed class MarianPocket
    {
        readonly Transform key, cloth;
        readonly Mesh metal, linen;
        readonly AudioSource sound;
        readonly AudioClip jingle;
        readonly Vector3 scale;
        readonly Vector3[] points = new Vector3[Rows * Columns], normals = new Vector3[Rows * Columns];
        const int Rows = 9, Columns = 36;
        float heard = -1f;

        public MarianPocket(Transform model, Material paint, int layer, bool reflection)
        {
            if (!paint) return;
            metal = Tag();
            linen = Linen();
            var s = model.lossyScale;
            scale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            key = Piece(model, metal, paint, layer);
            cloth = Piece(model, linen, paint, layer);
            cloth.localScale = scale;
            if (reflection) return;
            sound = key.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = .9f;
            sound.dopplerLevel = 0f;
            sound.minDistance = .8f;
            sound.maxDistance = 5f;
            jingle = Jingle();
        }

        static Transform Piece(Transform model, Mesh mesh, Material paint, int layer)
        {
            var obj = new GameObject(mesh.name) { layer = layer };
            obj.transform.SetParent(model, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            obj.SetActive(false);
            return obj.transform;
        }

        static void Show(Transform thing, bool on)
        {
            if (thing && thing.gameObject.activeSelf != on) thing.gameObject.SetActive(on);
        }

        public void Hide()
        {
            Show(key, false);
            Show(cloth, false);
            heard = -1f;
        }

        public void Dispose()
        {
            foreach (var item in new Object[] { key ? key.gameObject : null, cloth ? cloth.gameObject : null, metal, linen, jingle })
                if (item)
                {
                    if (Application.isPlaying) Object.Destroy(item);
                    else Object.DestroyImmediate(item);
                }
        }

        // `up` is the vertical of the cabin. Both things hang from the hand of `arms`.
        public void Sample(int id, float u, MarianArms arms, Vector3 up)
        {
            float size = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .42f, arms.Taken));
            bool shown = size > .01f;
            Show(key, shown && id == MarianBehaviour.Key);
            Show(cloth, shown && id == MarianBehaviour.Cloth);
            if (!shown || !key) { heard = u; return; }
            if (id == MarianBehaviour.Key)
            {
                // The tag swings on its ring after each move of the hand.
                float calm = Mathf.Exp(-1.6f * Mathf.Max(0f, u - 1.9f)) + .8f * Mathf.Exp(-2.1f * Mathf.Abs(u - 2.7f));
                float swing = calm * Mathf.Sin(11.5f * u), turn = calm * Mathf.Sin(7.3f * u + .8f);
                // Both he and the operator can read it: the number is on either side.
                var front = Vector3.ProjectOnPlane(arms.Body * new Vector3(.74f, 0f, .67f), up).normalized;
                var hang = Quaternion.LookRotation(front, up) * Quaternion.Euler(4f * turn, 15f * turn, 13f * swing);
                key.SetPositionAndRotation(arms.PinchPoint, hang);
                key.localScale = scale * size;
                Ring(u, 1.62f, .30f);
                Ring(u, 2.12f, .42f);
                Ring(u, 2.55f, .36f);
                heard = u;
                return;
            }
            Drape(arms, up, size, u);
        }

        void Ring(float u, float mark, float volume)
        {
            if (sound && Application.isPlaying && !AudioListener.pause && u >= mark && heard < mark && u < mark + .2f)
                sound.PlayOneShot(jingle, volume);
        }

        // A crumpled cloth bunched under the palm. Its edge hangs out of the hand.
        // Rows run from the middle to the hem, columns around it.
        void Drape(MarianArms arms, Vector3 up, float size, float u)
        {
            var palm = arms.RightPalm;
            cloth.SetPositionAndRotation(arms.RightKnuckle, palm);
            var down = Quaternion.Inverse(palm) * -up;
            for (int i = 0; i < Rows; ++i)
                for (int j = 0; j < Columns; ++j)
                {
                    float r = Mathf.Pow((float)i / (Rows - 1), .8f), a = 2f * Mathf.PI * j / (Columns - 1);
                    float hem = 1f + .17f * Mathf.Sin(3f * a + 1f) + .09f * Mathf.Sin(5f * a + 2.4f), loose = Mathf.Max(0f, r - .62f) / .38f;
                    float fold = r * (.0065f * Mathf.Sin(6f * a + 4f * r) + .0045f * Mathf.Sin(11f * a - 7f * r)) + .004f * Mathf.Sin(9f * r);
                    var p = new Vector3(.046f * r * hem * Mathf.Cos(a), -.019f + fold, .008f + .058f * r * hem * Mathf.Sin(a));
                    p += loose * loose * (.026f + .012f * Mathf.Sin(4f * a) + .004f * Mathf.Sin(6.5f * u + 3f * a)) * down;
                    points[i * Columns + j] = p * size;
                }
            for (int i = 0; i < Rows; ++i)
                for (int j = 0; j < Columns; ++j)
                {
                    int next = j == Columns - 1 ? 1 : j + 1, last = j == 0 ? Columns - 2 : j - 1;
                    var around = points[i * Columns + next] - points[i * Columns + last];
                    var outwards = points[Mathf.Min(i + 1, Rows - 1) * Columns + j] - points[Mathf.Max(i - 1, 0) * Columns + j];
                    normals[i * Columns + j] = i == 0 ? Vector3.down : Vector3.Cross(outwards, around).normalized;
                }
            linen.SetVertices(points);
            linen.SetNormals(normals);
        }

        static Mesh Linen()
        {
            var uv = new Vector2[Rows * Columns];
            var faces = new int[(Rows - 1) * (Columns - 1) * 12];
            int n = 0;
            for (int i = 0; i < Rows; ++i)
                for (int j = 0; j < Columns; ++j)
                {
                    int k = i * Columns + j;
                    uv[k] = Parts.Ink(i == Rows - 2 ? 12 : 11);
                    if (i == Rows - 1 || j == Columns - 1) continue;
                    foreach (int v in new[] { k, k + 1, k + Columns, k + 1, k + Columns + 1, k + Columns,
                                              k, k + Columns, k + 1, k + 1, k + Columns, k + Columns + 1 }) faces[n++] = v;
                }
            var mesh = new Mesh { name = "Chustka", vertices = new Vector3[Rows * Columns], uv = uv, triangles = faces };
            mesh.MarkDynamic();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * .5f);
            return mesh;
        }

        // Millimetres below the fingers: a ring, the tag with the number and the key itself.
        static Mesh Tag()
        {
            var p = new Parts();
            int face = p.Mark;
            p.Disc(0, -9, 0, 10, 1, Parts.Satin, Parts.Alloy, 7.6f, false, 20);
            p.Disc(0, -49, 0, 23, 1.8f, Parts.Edge, Parts.Gold, 0, false, 30);
            Digit(p, -10.6f, 2);
            Digit(p, 0f, 1);
            Digit(p, 10.6f, 2);
            p.Back(face, 0, 0);
            p.Box(0, -24, 0, 17, 14, 3.4f, Parts.Gold, 9);
            // The key hangs from the same ring, turned a little aside.
            int bow = p.Mark;
            p.Disc(15, -21, 6.2f, 8.5f, 1.2f, Parts.Satin, Parts.Alloy, 3.6f, false, 18);
            p.Back(bow, 15, 6.2f);
            p.Box(18.5f, -46, 6.2f, 4.2f, 38, 3.4f, Parts.Alloy, 4.2f);
            p.Box(23.5f, -60, 6.2f, 8, 4, 2.6f, Parts.Alloy);
            p.Box(22.5f, -54, 6.2f, 6, 3, 2.6f, Parts.Alloy);
            return p.Build("Klucz • 212");
        }

        // Seven strokes like on a calculator, stamped in the tag.
        static void Digit(Parts p, float x, int digit)
        {
            const float w = 6.4f, h = 13f, t = 1.9f;
            // The face looks along +Z, so its right side lies at negative X.
            void Bar(float a, float b, float c, float d) => p.Box(-x - a, -49 + b, 1.9f, c, d, .8f, Parts.Dark);
            if (digit == 1)
            {
                Bar(.6f, 0f, t, h);
                Bar(-1.1f, h * .5f - 1.6f, 2.4f, t);
                return;
            }
            Bar(0f, h * .5f - t * .5f, w, t);
            Bar(0f, 0f, w, t);
            Bar(0f, -h * .5f + t * .5f, w, t);
            Bar(w * .5f - t * .5f, h * .25f, t, h * .5f);
            Bar(-w * .5f + t * .5f, -h * .25f, t, h * .5f);
        }

        // A handful of short, slightly mistuned metal strokes.
        static AudioClip Jingle()
        {
            const int rate = 32000;
            var data = new float[14400];
            uint seed = 77;
            float Next() { seed = unchecked(seed * 1664525u + 1013904223u); return (seed >> 8) / 16777216f; }
            for (int hit = 0; hit < 7; ++hit)
            {
                int start = (int)((.045f * hit + .03f * Next()) * rate);
                float pitch = 2600f + 2900f * Next(), force = .13f * (1f - .09f * hit), decay = 26f + 30f * Next();
                for (int i = start; i < data.Length; ++i)
                {
                    float t = (float)(i - start) / rate;
                    data[i] += force * Mathf.Exp(-decay * t) * (Mathf.Sin(6.2832f * pitch * t) + .6f * Mathf.Sin(6.2832f * 1.47f * pitch * t) * Mathf.Exp(-20f * t));
                }
            }
            for (int i = 0; i < 1600; ++i) data[data.Length - 1 - i] *= i / 1600f;
            var clip = AudioClip.Create("Brzęk klucza", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
