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

        static readonly int Main = Shader.PropertyToID("_MainTex");
        static readonly int Pane = Shader.PropertyToID("_PaneUV");
        static readonly int Condensation = Shader.PropertyToID("_Condensation");
        readonly MirrorFraming framing = new MirrorFraming();
        Camera reflection;
        MeshRenderer glass;
        RenderTexture target, image;
        MaterialPropertyBlock properties;
        bool originallyVisible, pausedImage, disabledImage;
        int previousAA, appliedAA, rendered = -1;
        AnisotropicFiltering previousFiltering;
        Matrix4x4 pausedView;
        float visitorTime, breathTime;
        HallVisitor fallback;
        internal HallVisitor Visitor { get; set; }
        public Camera Viewer => eyes;
        public Vector3 VirtualEye => Reflect(eyes.transform.position);
        public int RenderWidth => target ? target.width : 0;
        public int RenderHeight => target ? target.height : 0;
        public bool RenderedThisFrame => rendered == Time.frameCount;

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
            previousAA = QualitySettings.antiAliasing;
            appliedAA = Mathf.Max(previousAA, eyes.pixelWidth > 1920 ? 2 : 4);
            if (previousAA != appliedAA) QualitySettings.antiAliasing = appliedAA;
            previousFiltering = QualitySettings.anisotropicFiltering;
            if (previousFiltering == AnisotropicFiltering.Disable)
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;

            properties = new MaterialPropertyBlock();
            pausedImage = disabledImage = false;
            reflection = new GameObject("Widok zza lustra").AddComponent<Camera>();
            reflection.enabled = false;
            reflection.clearFlags = CameraClearFlags.SolidColor;
            reflection.backgroundColor = new Color(.034f, .039f, .046f);
            reflection.allowHDR = false;
            reflection.renderingPath = RenderingPath.Forward;
            reflection.useOcclusionCulling = false;
            reflection.cullingMask = (eyes.cullingMask | (1 << ReflectionOnly)) &
                                     ~((1 << GlassLayer) | (1 << CabinOnly));
        }

        // Three stable resolutions, from the render texture pool. Keep the
        // close-up budget for F and face previews. At the side of the screen
        // the pane is tall but narrow, so favour vertical detail.
        void PrepareTarget(Vector3 size)
        {
            int width = Mathf.Clamp(eyes.pixelWidth, resolution, 2560);
            int height = Mathf.Max(1, Mathf.RoundToInt(width * size.y / size.x));
            int samples = width > 1920 ? 2 : 4;
            if (framing.Quality == MirrorFraming.Detail.Side)
            {
                width = width * 9 / 16;
                height = Mathf.Max(1, height * 7 / 8);
                samples = 2;
            }
            else if (framing.Quality == MirrorFraming.Detail.Edge)
            {
                width /= 3;
                height = Mathf.Max(1, height / 2);
                samples = 1;
            }
            if (RenderWidth == width && RenderHeight == height && target.IsCreated() && image.IsCreated()) return;

            ReleaseTarget();
            var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24)
            {
                msaaSamples = samples
            };
            descriptor.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            reflection.allowMSAA = descriptor.msaaSamples > 1;
            if (reflection.allowMSAA)
            {
                target = RenderTexture.GetTemporary(descriptor);
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
            }
            // On the smallest tier render directly to the filtered texture.
            descriptor.useMipMap = descriptor.autoGenerateMips = true;
            descriptor.mipCount = Texture.GenerateAllMips;
            image = RenderTexture.GetTemporary(descriptor);
            image.wrapMode = TextureWrapMode.Clamp;
            image.filterMode = FilterMode.Trilinear;
            image.anisoLevel = 4;
            if (!target) target = image;
            reflection.targetTexture = target;
            properties.SetTexture(Main, image);
        }

        void ReleaseTarget()
        {
            if (reflection) reflection.targetTexture = null;
            if (target && target != image) RenderTexture.ReleaseTemporary(target);
            if (image) RenderTexture.ReleaseTemporary(image);
            target = image = null;
            pausedImage = false;
        }

        // 0..1 on the simulation clock. Zero in other tests and on reset.
        internal void SetHaunt(float visitor, float breath)
        {
            if (visitor == visitorTime && breath == breathTime) return;
            visitorTime = visitor;
            breathTime = breath;
            pausedImage = false;
            if (visitor <= 0f || visitor >= 1f) (Visitor ?? fallback)?.HideReflection();
        }

        void LateUpdate()
        {
            if (!PerformanceHUD.MirrorEnabled)
            {
                if (disabledImage) return;
                disabledImage = true;
                glass.SetPropertyBlock(null);
                (Visitor ?? fallback)?.HideReflection();
                ReleaseTarget();
                return;
            }
            disabledImage = false;
            if (!eyes || !reflection || !eyes.isActiveAndEnabled || !glass.enabled || glass.forceRenderingOff ||
                (eyes.cullingMask & (1 << GlassLayer)) == 0) return;
            Matrix4x4 view = eyes.projectionMatrix * eyes.worldToCameraMatrix * transform.localToWorldMatrix;
            // Pause menus freeze the scene. The face panel can still edit the
            // reflection and must stay live while a slider is dragged.
            bool frozen = Time.timeScale == 0f && !(MarianPanel.Enabled && MarianPanel.ViewMirror);
            if (frozen && pausedImage && pausedView == view && image && image.IsCreated()) return;
            if (!framing.Measure(view, eyes.fieldOfView < 50f)) return;

            Vector3 normal = -transform.forward;
            Vector3 eye = VirtualEye;
            Vector3 offset = transform.position - eye;
            float distance = Vector3.Dot(offset, normal);
            if (distance < .02f) return;
            Rect uv = framing.Crop;
            Vector3 size = transform.lossyScale;
            PrepareTarget(size);

            // The corridor and the cabin never use the visitor at the same
            // time. Borrow the existing mesh only when a reflection is drawn.
            if (visitorTime > 0f && visitorTime < 1f)
            {
                if (Visitor == null && fallback == null) fallback = new HallVisitor();
                (Visitor ?? fallback).ReflectInCabin(transform, eye, visitorTime);
            }
            float left = Vector3.Dot(offset, -transform.right) + (uv.xMin - .5f) * size.x;
            float bottom = Vector3.Dot(offset, transform.up) + (uv.yMin - .5f) * size.y;
            float far = distance + eyes.farClipPlane;
            reflection.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(normal, transform.up));
            reflection.nearClipPlane = distance;
            reflection.farClipPlane = far;
            reflection.projectionMatrix = Matrix4x4.Frustum(left, left + uv.width * size.x,
                bottom, bottom + uv.height * size.y, distance, far);
            reflection.Render();
            if (target != image)
            {
                var active = RenderTexture.active;
                try { Graphics.Blit(target, image); }
                finally { RenderTexture.active = active; }
            }
            properties.SetVector(Pane, new Vector4(1f / uv.width, 1f / uv.height,
                -uv.xMin / uv.width, -uv.yMin / uv.height));
            properties.SetFloat(Condensation, breathTime);
            glass.SetPropertyBlock(properties);
            rendered = Time.frameCount;
            pausedView = view;
            pausedImage = frozen;
        }

        void OnDisable()
        {
            SetHaunt(0f, 0f);
            fallback?.Dispose();
            fallback = null;
            ReleaseTarget();
            if (glass)
            {
                glass.SetPropertyBlock(null);
                if (eyes && originallyVisible) eyes.cullingMask |= 1 << ReflectionOnly;
                if (previousAA != appliedAA && QualitySettings.antiAliasing == appliedAA)
                    QualitySettings.antiAliasing = previousAA;
                if (previousFiltering == AnisotropicFiltering.Disable &&
                    QualitySettings.anisotropicFiltering == AnisotropicFiltering.Enable)
                    QualitySettings.anisotropicFiltering = previousFiltering;
            }
            if (reflection) Destroy(reflection.gameObject);
        }
    }
}
