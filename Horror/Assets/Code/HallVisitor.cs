using UnityEngine;

namespace Winda
{
    // The man with lift buttons for eyes from test 29. He is the porter model already
    // used in the haunted portrait, drawn with a shader made for darkness.
    sealed class HallVisitor
    {
        // Middle of the left eye in the model, which looks towards -z.
        static readonly Vector3 Eye = new Vector3(.053f, 1.84f, -.15f);
        const float Collar = 1.666f;
        static readonly int Eyes = Shader.PropertyToID("_Eyes"), Lean = Shader.PropertyToID("_Lean"),
            LampLight = Shader.PropertyToID("_LampLight"), CabinLight = Shader.PropertyToID("_CabinLight"),
            Power = Shader.PropertyToID("_Power"), Strength = Shader.PropertyToID("_Strength"), Exposure = Shader.PropertyToID("_Exposure");

        readonly GameObject root;
        readonly MeshRenderer body, glow;
        readonly Mesh quads;
        readonly Transform halo;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        bool inGlass;

        public HallVisitor()
        {
            var data = Resources.Load<TextAsset>("Porter/PorterMesh");
            var skin = Resources.Load<Material>("Korytarz/Zjawa");
            var light = Resources.Load<Material>("Korytarz/Oczy");
            if (!data || !skin || !light)
            {
                Debug.LogWarning("Brak postaci w próbach 29 i 31. Sprawdź Porter/PorterMesh i materiały w Resources/Korytarz.");
                return;
            }
            root = new GameObject("Gość z ciemności");
            body = PorterModel.CreatePart(root.transform, 0, skin, data, "Postać").GetComponent<MeshRenderer>();
            quads = Quads();
            var eyes = new GameObject("Blask oczu");
            halo = eyes.transform;
            halo.SetParent(root.transform, false);
            eyes.AddComponent<MeshFilter>().sharedMesh = quads;
            glow = eyes.AddComponent<MeshRenderer>();
            glow.sharedMaterial = light;
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.receiveShadows = false;
            root.SetActive(false);
        }

        // Two squares for Hotel/Poswiata. The second channel holds their size.
        static Mesh Quads()
        {
            const float size = .20f;
            var corners = new Vector3[8];
            var uv = new Vector2[8];
            var sizes = new Vector2[8];
            var power = new Color[8];
            var triangles = new int[12];
            for (int e = 0; e < 2; ++e)
            {
                var middle = new Vector3(e == 0 ? -Eye.x : Eye.x, Eye.y - Collar, Eye.z);
                for (int i = 0; i < 4; ++i)
                {
                    int k = 4 * e + i;
                    uv[k] = new Vector2(i >> 1, (i + 1 >> 1) & 1);
                    corners[k] = middle + new Vector3(uv[k].x - .5f, uv[k].y - .5f, 0f) * size;
                    sizes[k] = new Vector2(size, 0f);
                    power[k] = new Color(0f, 0f, 1f);
                }
                var order = new[] { 0, 1, 2, 0, 2, 3 };
                for (int i = 0; i < 6; ++i) triangles[6 * e + i] = 4 * e + order[i];
            }
            var mesh = new Mesh { name = "Blask oczu", vertices = corners, uv = uv, uv2 = sizes, colors = power, triangles = triangles };
            // The squares turn to the camera, so leave room around them.
            mesh.bounds = new Bounds(new Vector3(0f, Eye.y - Collar, Eye.z), Vector3.one * .6f);
            return mesh;
        }

        public void Hide()
        {
            if (root && root.activeSelf) root.SetActive(false);
        }

        // Trial 31. The visitor straightens behind Marian, edges past his
        // shoulder, then tilts his head to meet the operator's reflected gaze.
        public void ReflectInCabin(Transform pane, Vector3 viewer, float t)
        {
            if (!root) return;
            if (t <= 0f || t >= .94f) { HideReflection(); return; }
            if (!inGlass)
            {
                inGlass = true;
                body.gameObject.layer = glow.gameObject.layer = CabinMirror.ReflectionOnly;
                root.transform.localScale = Vector3.one * 1.06f;
            }
            float Ease(float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a,b,t));
            float rise = Ease(0f,.27f) * (1f - Ease(.80f,.94f));
            float edge = Ease(.10f,.52f) * (1f - Ease(.79f,.91f));
            float tilt = (15f * edge - 32f * Ease(.59f,.69f)) * rise;
            float shine = Ease(.19f,.32f) * (1f - Ease(.75f,.84f));
            var floor = pane.position - 1.68f * pane.up;
            // The lower edge of the mirror hides his feet. Lift the whole
            // silhouette out of Marian's shadow without stretching the face.
            var feet = floor - pane.forward * (1.23f - .25f * edge) - pane.right * (.46f + .42f * edge)
                       - pane.up * (.55f * (1f - rise));
            var ceiling = floor - pane.forward * .9f + 2.34f * pane.up;
            var rim = feet - pane.right * .24f + 1.8f * pane.up;
            Place(feet, viewer, shine, tilt, new Vector4(rim.x, rim.y, rim.z, .14f * rise),
                  new Vector4(ceiling.x, ceiling.y, ceiling.z, .55f * rise));
        }

        public void HideReflection()
        {
            if (!inGlass || !root) return;
            Hide();
            body.gameObject.layer = glow.gameObject.layer = 0;
            root.transform.localScale = Vector3.one;
            inGlass = false;
        }

        // `lamp` is the light that comes back in a flash, `cabin` the one behind the operator.
        public void Pose(Vector3 feet, Vector3 viewer, float eyes, float lean, Vector4 lamp, Vector4 cabin)
        {
            HideReflection();
            Place(feet, viewer, eyes, lean, lamp, cabin);
        }

        void Place(Vector3 feet, Vector3 viewer, float eyes, float lean, Vector4 lamp, Vector4 cabin)
        {
            if (!root) return;
            if (!root.activeSelf) root.SetActive(true);
            Vector3 away = feet - viewer;
            away.y = 0f;
            var turned = away.sqrMagnitude > .01f ? Quaternion.LookRotation(away) : Quaternion.identity;
            root.transform.SetPositionAndRotation(feet, turned);

            block.Clear();
            block.SetFloat(Eyes, eyes);
            block.SetFloat(Lean, lean * Mathf.Deg2Rad);
            block.SetVector(LampLight, lamp);
            block.SetVector(CabinLight, cabin);
            body.SetPropertyBlock(block);

            halo.localPosition = new Vector3(0f, Collar, 0f);
            halo.localRotation = Quaternion.Euler(0f, 0f, lean);
            block.Clear();
            block.SetVector(Power, new Vector4(0f, eyes, 1000f, 1f));
            block.SetFloat(Exposure, 1.7f);
            glow.SetPropertyBlock(block);
        }

        public void Dispose()
        {
            // PorterModel releases its own body mesh when the hierarchy dies.
            if (root) Object.Destroy(root);
            if (quads) Object.Destroy(quads);
        }
    }
}
