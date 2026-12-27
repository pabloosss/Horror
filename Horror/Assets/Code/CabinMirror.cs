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
        [SerializeField, Range(512, 2048)] int resolution = 1440;

        Camera reflection;
        MeshRenderer glass;
        RenderTexture image;
        readonly Plane[] planes = new Plane[6];
        bool originallyVisible;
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
            Vector3 size = transform.lossyScale;
            int height = Mathf.Max(1, Mathf.RoundToInt(resolution * size.y / size.x));
            image = new RenderTexture(resolution, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "Odbicie kabiny",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            image.Create();
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", image);
            glass.SetPropertyBlock(properties);

            reflection = new GameObject("Widok zza lustra").AddComponent<Camera>();
            reflection.enabled = false;
            reflection.clearFlags = CameraClearFlags.SolidColor;
            reflection.backgroundColor = new Color(.034f, .039f, .046f);
            reflection.allowHDR = false;
            reflection.allowMSAA = false;
            reflection.useOcclusionCulling = false;
            reflection.cullingMask = (eyes.cullingMask | (1 << ReflectionOnly)) &
                                     ~((1 << GlassLayer) | (1 << CabinOnly));
            reflection.targetTexture = image;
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
            Vector3 half = transform.lossyScale * .5f;
            float x = Vector3.Dot(offset, -transform.right);
            float y = Vector3.Dot(offset, transform.up);
            float far = distance + eyes.farClipPlane;
            reflection.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(normal, transform.up));
            reflection.nearClipPlane = distance;
            reflection.farClipPlane = far;
            reflection.projectionMatrix = Matrix4x4.Frustum(x - half.x, x + half.x,
                y - half.y, y + half.y, distance, far);
            reflection.Render();
        }

        void OnDisable()
        {
            if (glass)
            {
                glass.SetPropertyBlock(null);
                if (eyes && originallyVisible) eyes.cullingMask |= 1 << ReflectionOnly;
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
        }
    }
}
