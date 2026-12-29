using UnityEngine;

namespace Winda
{
    // One room, one physical pane. Only actors with divergent behaviour need an extra visual.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class CabinMirror : MonoBehaviour
    {
        public const int GlassLayer = 8, ReflectionOnly = 9, CabinOnly = 10;
        [SerializeField] Camera eyes;
        [SerializeField, Range(512, 2560)] int resolution = 1920;

        Camera reflection;
        MeshRenderer glass;
        RenderTexture target, image;
        MaterialPropertyBlock properties;
        readonly Plane[] planes = new Plane[6];
        bool originallyVisible;
        int previousAA;
        AnisotropicFiltering previousFiltering;
        public Camera Viewer => eyes;
        public Vector3 VirtualEye => Reflect(eyes.transform.position);

        public Vector3 Reflect(Vector3 point)
        {
            Vector3 axis = transform.forward;
            return point - 2f * Vector3.Dot(point - transform.position, axis) * axis;
        }

        public bool Ready()
        {
            return eyes && gameObject.layer == GlassLayer && transform.lossyScale.x > 0 &&
                transform.lossyScale.y > 0 && GetComponent<MeshRenderer>().sharedMaterial;
        }

        void OnEnable()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź taflę lustra, jej warstwę i kamerę operatora.", this);
                enabled = false;
                return;
            }

            glass = GetComponent<MeshRenderer>();
            originallyVisible = (eyes.cullingMask & (1 << ReflectionOnly)) != 0;
            eyes.cullingMask &= ~(1 << ReflectionOnly);
            // The operator's camera renders straight to the display. Its MSAA
            // level comes from the current quality preset, not the mirror RT.
            previousAA = QualitySettings.antiAliasing;
            previousFiltering = QualitySettings.anisotropicFiltering;
            if (previousAA < 4) QualitySettings.antiAliasing = 4;
            if (previousFiltering == AnisotropicFiltering.Disable)
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;

            // Keep the multisample surface separate from the filtered texture
            // the glass samples at grazing angles. Reuse both through zooms.
            Vector3 size = transform.lossyScale;
            int width = Mathf.Clamp(eyes.pixelWidth, resolution, 2560);
            int height = Mathf.Max(1, Mathf.RoundToInt(width * size.y / size.x));
            var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = width > 1920 ? 2 : 4
            };
            descriptor.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            target = new RenderTexture(descriptor) { name = "Kamera lustra" };
            target.Create();
            image = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
            {
                name = "Odbicie kabiny",
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = true,
                autoGenerateMips = true,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            image.Create();
            properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", image);

            reflection = new GameObject("Widok zza lustra").AddComponent<Camera>();
            reflection.enabled = false;
            reflection.clearFlags = CameraClearFlags.SolidColor;
            reflection.backgroundColor = new Color(.034f, .039f, .046f);
            reflection.allowHDR = false;
            reflection.renderingPath = RenderingPath.Forward;
            reflection.allowMSAA = descriptor.msaaSamples > 1;
            reflection.useOcclusionCulling = false;
            reflection.cullingMask = (eyes.cullingMask | (1 << ReflectionOnly)) &
                                     ~((1 << GlassLayer) | (1 << CabinOnly));
            reflection.targetTexture = target;
        }

        // The narrow portrait view may see only a small fraction of the pane.
        // Use the entire target for that region. A ray parallel to or behind
        // the glass means the viewport crosses the horizon, so keep full UVs.
        Rect VisiblePane()
        {
            var full = new Rect(0, 0, 1, 1);
            var pane = new Plane(transform.forward, transform.position);
            Vector2 min = Vector2.one, max = Vector2.zero;
            for (int i = 0; i < 4; ++i)
            {
                Ray ray = eyes.ViewportPointToRay(new Vector3(i & 1, i >> 1, 0));
                if (!pane.Raycast(ray, out float distance)) return full;
                Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
                Vector2 uv = new Vector2(.5f - local.x, .5f + local.y);
                min = Vector2.Min(min, uv);
                max = Vector2.Max(max, uv);
            }
            if (max.x - min.x < .001f || max.y - min.y < .001f) return full;
            // A guard band keeps the filtering footprint inside the crop.
            Vector2 pad = (max - min) * .015f;
            min = Vector2.Max(Vector2.zero, min - pad);
            max = Vector2.Min(Vector2.one, max + pad);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        void LateUpdate()
        {
            if (!eyes || !eyes.isActiveAndEnabled || !glass.enabled || !reflection) return;
            GeometryUtility.CalculateFrustumPlanes(eyes, planes);
            if (!GeometryUtility.TestPlanesAABB(planes, glass.bounds)) return;

            // Project the four edges of the pane onto a near plane through the glass.
            // A changing eye position shifts this window without rotating the room.
            Vector3 normal = -transform.forward;
            Vector3 eye = VirtualEye;
            Vector3 offset = transform.position - eye;
            float distance = Vector3.Dot(offset, normal);
            if (distance < .02f) return;
            Rect uv = VisiblePane();
            Vector3 size = transform.lossyScale;
            float left = Vector3.Dot(offset, -transform.right) + (uv.xMin - .5f) * size.x;
            float bottom = Vector3.Dot(offset, transform.up) + (uv.yMin - .5f) * size.y;
            float far = distance + eyes.farClipPlane;
            reflection.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(normal, transform.up));
            reflection.nearClipPlane = distance;
            reflection.farClipPlane = far;
            reflection.projectionMatrix = Matrix4x4.Frustum(left, left + uv.width * size.x,
                bottom, bottom + uv.height * size.y, distance, far);
            reflection.Render();
            var active = RenderTexture.active;
            try { Graphics.Blit(target, image); }
            finally { RenderTexture.active = active; }
            properties.SetVector("_PaneUV", new Vector4(1f / uv.width, 1f / uv.height,
                -uv.xMin / uv.width, -uv.yMin / uv.height));
            glass.SetPropertyBlock(properties);
        }

        void OnDisable()
        {
            if (glass)
            {
                glass.SetPropertyBlock(null);
                if (eyes && originallyVisible) eyes.cullingMask |= 1 << ReflectionOnly;
                if (previousAA < 4 && QualitySettings.antiAliasing == 4)
                    QualitySettings.antiAliasing = previousAA;
                if (previousFiltering == AnisotropicFiltering.Disable &&
                    QualitySettings.anisotropicFiltering == AnisotropicFiltering.Enable)
                    QualitySettings.anisotropicFiltering = previousFiltering;
            }
            if (reflection)
            {
                reflection.targetTexture = null;
                Destroy(reflection.gameObject);
            }
            if (image)
            {
                image.Release();
                Destroy(image);
            }
            if (target)
            {
                target.Release();
                Destroy(target);
            }
        }
    }
}
