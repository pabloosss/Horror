using UnityEngine;

namespace Winda
{
    [RequireComponent(typeof(Camera))]
    public sealed class HotelCamera : MonoBehaviour
    {
        public float fade;
        public float clock;
        Material film;
        Camera lens;
        Material mirror;
        RenderTexture target;
        float refresh;
        public const int MirrorLayer = 8;
        public const float GlassX = 1.214f, GlassZ0 = -.579f, GlassZ1 = .88f, GlassBottom = 1.115f, GlassTop = 2.195f;

        public void Install(Material glass)
        {
            mirror = glass;
            var filmShader = Resources.Load<Shader>("Shaders/Film");
            if (filmShader && filmShader.isSupported) film = new Material(filmShader);
            // The eye on the other side of the glass sees the room through an off-axis window.
            lens = new GameObject("Odbicie").AddComponent<Camera>();
            lens.enabled = false;
            lens.cullingMask = ~(1 << MirrorLayer);
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.028f,.039f,.059f);
            lens.allowHDR = false;
            lens.useOcclusionCulling = false;
            target = new RenderTexture(768,584,24) { name = "Lustro" };
            lens.targetTexture = target;
            mirror.mainTexture = target;
        }

        public void DrawMirror(float delta)
        {
            if (!lens || mirror.GetFloat("_Power")>=1f) return;
            refresh -= delta;
            if (refresh>0) return;
            refresh = .04f;
            Vector3 eye = transform.position;
            float near = GlassX - eye.x;
            lens.transform.SetPositionAndRotation(new Vector3(GlassX+near,eye.y,eye.z),Quaternion.Euler(0,-90,0));
            lens.nearClipPlane = near;
            lens.farClipPlane = 25f;
            lens.projectionMatrix = Matrix4x4.Frustum(GlassZ0-eye.z,GlassZ1-eye.z,GlassBottom-eye.y,
                GlassTop-eye.y,near,25f);
            lens.Render();
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (film)
            {
                film.SetFloat("_Fade",fade);
                film.SetFloat("_Clock",clock);
                Graphics.Blit(src,dst,film);
            }
            else Graphics.Blit(src,dst);
        }
        void OnDestroy()
        {
            if (lens) { lens.targetTexture = null; Destroy(lens.gameObject); }
            if (target) { target.Release(); Destroy(target); }
            if (film) Destroy(film);
        }
    }
}
