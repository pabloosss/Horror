using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Winda
{
    // A small opening in the *reflected* door. The portrait uses the existing
    // mirror camera and real cabin coordinates, with no second render target.
    sealed class HelenaWindow
    {
        readonly GameObject window;
        readonly Material frame;
        readonly Mesh mesh;
        public readonly Material Portrait;
        static readonly int PressureId = Shader.PropertyToID("_Pressure");

        public HelenaWindow(Transform cabin, Material material)
        {
            window = new GameObject("Wizjer w odbiciu") { layer = CabinMirror.ReflectionOnly };
            window.SetActive(false);
            window.transform.SetParent(cabin, false);
            window.transform.localPosition = new Vector3(-.205f,1.48f,1.24f);
            mesh = new Mesh { name = "Okno w drzwiach" };
            mesh.vertices = new[] { new Vector3(-.556f,-.328f,0), new Vector3(-.556f,.328f,0),
                new Vector3(.556f,.328f,0), new Vector3(.556f,-.328f,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0,1,2, 0,2,3 };
            mesh.RecalculateBounds();
            window.AddComponent<MeshFilter>().sharedMesh = mesh;
            var panel = window.AddComponent<MeshRenderer>();
            panel.shadowCastingMode = ShadowCastingMode.Off;
            panel.receiveShadows = false;
            frame = new Material(Resources.Load<Shader>("Helena/Wizjer"));
            panel.sharedMaterial = frame;
            Portrait = new Material(material) { renderQueue = (int)RenderQueue.AlphaTest + 2 };
        }

        // Match the three distinct transients of Audio/knock.
        public static float Pressure(float time)
        {
            float Hit(float at) => Mathf.SmoothStep(1f, 0f, Mathf.Abs(time-at) / (time < at ? .096f : .155f));
            return Mathf.Max(Hit(.046f), Mathf.Max(Hit(.36f), Hit(.985f)));
        }

        public void Show(float pressure)
        {
            if (!window.activeSelf) window.SetActive(true);
            frame.SetFloat(PressureId, pressure);
        }

        public void Hide() => window.SetActive(false);

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(frame);
            Object.Destroy(Portrait);
            Object.Destroy(window);
        }
    }
}
