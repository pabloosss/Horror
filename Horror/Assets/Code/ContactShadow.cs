using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // One small floor quad for the active hallway actor. Each foot loosens
    // contact independently on lift-off, even mid-stride and at low frame rates.
    sealed class ContactShadow
    {
        readonly Transform plane;
        readonly Material material;
        readonly Mesh mesh;
        Vector3 lastLeft, lastRight, lastOffset;
        int lastLayer = -1;
        static readonly int Left = Shader.PropertyToID("_Left"), Right = Shader.PropertyToID("_Right");

        public ContactShadow(Transform cabin)
        {
            plane = new GameObject("Cień na posadzce").transform;
            plane.SetParent(cabin, false);
            plane.gameObject.SetActive(false);
            mesh = new Mesh { name = "Posadzka pod stopami" };
            mesh.vertices = new[] { new Vector3(-1,0,-1.55f), new Vector3(-1,0,1.55f),
                new Vector3(1,0,1.55f), new Vector3(1,0,-1.55f) };
            mesh.triangles = new[] { 0,1,2, 0,2,3 };
            mesh.RecalculateBounds();
            material = new Material(Resources.Load<Shader>("Monsters/Kontakt"));
            plane.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = plane.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        public void Track(Transform left, Transform right, int layer) =>
            Track(left,right,layer,new Vector3(0,0,.065f));

        public void Track(Transform left, Transform right, int layer, Vector3 offset)
        {
            var a = plane.parent.InverseTransformPoint(left.position);
            var b = plane.parent.InverseTransformPoint(right.position);
            // A held pose moves with the cabin. Nothing changed in local space.
            if (layer == lastLayer && a == lastLeft && b == lastRight && offset == lastOffset) return;
            lastLeft = a;
            lastRight = b;
            lastOffset = offset;
            if (lastLayer != layer) plane.gameObject.layer = layer;
            lastLayer = layer;
            var origin = new Vector3((a.x+b.x)*.5f, .003f, (a.z+b.z)*.5f);
            Vector4 Foot(Vector3 v) => new Vector4(v.x-origin.x+offset.x, v.z-origin.z+offset.z,
                Mathf.InverseLerp(.30f,.04f,v.y), 0);
            plane.localPosition = origin;
            material.SetVector(Left, Foot(a));
            material.SetVector(Right, Foot(b));
            if (!plane.gameObject.activeSelf) plane.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (lastLayer < 0) return;
            lastLayer = -1;
            plane.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            if (plane) Object.Destroy(plane.gameObject);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
