using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // Each part owns its runtime mesh. Materials and source assets belong to the scene.
    public sealed class PorterModel : MonoBehaviour
    {
        Mesh model;

        internal static Transform CreatePart(Transform parent, int layer, Material material,
                                             TextAsset data, string partName)
        {
            Mesh mesh = ReadMesh(data);
            mesh.UploadMeshData(true);
            var go = new GameObject(partName) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<PorterModel>().model = mesh;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            SetSurface(go.AddComponent<MeshRenderer>(), material);
            return go.transform;
        }

        static void SetSurface(Renderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
        }

        // Little endian. Two uint32 counts, XYZUV floats per vertex and three uint16 indices per triangle.
        static Mesh ReadMesh(TextAsset data)
        {
            using var reader = new BinaryReader(new MemoryStream(data.bytes, false));
            int count = reader.ReadInt32();
            int triangles = reader.ReadInt32();
            if (count < 3 || count > 65535 || triangles <= 0 ||
                8L + count * 20L + triangles * 6L != reader.BaseStream.Length)
                throw new InvalidDataException("Nieprawidłowy rozmiar siatki " + data.name);

            var positions = new Vector3[count];
            var uv = new Vector2[count];
            var indices = new int[triangles * 3];
            for (int i = 0; i < count; ++i)
            {
                positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }
            for (int i = 0; i < indices.Length; ++i)
            {
                indices[i] = reader.ReadUInt16();
                if (indices[i] >= count)
                    throw new InvalidDataException("Nieprawidłowy indeks siatki " + data.name);
            }

            var mesh = new Mesh { name = data.name, vertices = positions, uv = uv, triangles = indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        void OnDestroy()
        {
            if (model) Destroy(model);
        }
    }
}
