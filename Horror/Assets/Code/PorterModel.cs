using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // Each part owns its runtime mesh. Materials and source assets belong to the scene.
    public sealed class PorterModel : MonoBehaviour
    {
        Mesh model;
        Transform chest, neck;
        readonly Transform[] upper = new Transform[2], elbow = new Transform[2], wrist = new Transform[2];

        public static Transform Create(Transform parent, int layer, Material material)
        {
            var data = Resources.Load<TextAsset>("Porter/PorterMesh");
            if (!data || !material)
            {
                Debug.LogError("Brakuje siatki lub materiału Zmiennika.", parent);
                return null;
            }

            var go = new GameObject("Zmiennik") { layer = layer };
            go.transform.SetParent(parent, false);
            var actor = go.AddComponent<PorterModel>();
            actor.model = ReadMesh(data);
            actor.BindPorter(material);
            return go.transform;
        }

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

        // The porter has a separate UV island for each sleeve. Its pivots, in metres,
        // are specific to PorterMesh. Never bind the operator's two rigid meshes here.
        void BindPorter(Material material)
        {
            Transform Bone(Transform parent, string label, Vector3 pivot)
            {
                var joint = new GameObject(label) { layer = gameObject.layer }.transform;
                joint.SetParent(parent, false);
                joint.position = transform.TransformPoint(pivot);
                return joint;
            }

            var bones = new Transform[9];
            bones[0] = transform;
            bones[1] = chest = Bone(transform, "Tułów", Vector3.up * 1.06f);
            bones[2] = neck = Bone(chest, "Szyja", Vector3.up * 1.666f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                int first = 3 + 3 * i;
                bones[first] = upper[i] = Bone(chest, "Ramię " + i, new Vector3(side * .21f, 1.55f, 0f));
                bones[first + 1] = elbow[i] = Bone(upper[i], "Łokieć", new Vector3(side * .249f, 1.284f, .008f));
                bones[first + 2] = wrist[i] = Bone(elbow[i], "Dłoń", new Vector3(side * .269f, 1.027f, -.03f));
            }
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; ++i)
                bind[i] = bones[i].worldToLocalMatrix * transform.localToWorldMatrix;
            var vertices = model.vertices;
            var uv = model.uv;
            var weights = new BoneWeight[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i];
                float sleeve = Mathf.Abs(uv[i].x - .493f);
                if (p.y > 1.61f)
                    weights[i] = Blend(1, 2, Ease(1.63f, 1.70f, p.y));
                else if (p.y > .81f && sleeve > (p.y >= 1.36f ? .126f : .155f))
                {
                    int arm = p.x < 0f ? 3 : 6;
                    if (p.y >= 1.36f)
                        weights[i] = Blend(1, arm, Ease(1.57f, 1.36f, p.y) * Ease(.126f, .148f, sleeve));
                    else if (p.y >= 1.15f)
                        weights[i] = Blend(arm, arm + 1, Ease(1.34f, 1.23f, p.y));
                    else
                        weights[i] = Blend(arm + 1, arm + 2, Ease(1.06f, 1.00f, p.y));
                }
                else weights[i] = Blend(0, 1, Ease(.97f, 1.2f, p.y));
            }
            model.bindposes = bind;
            model.boneWeights = weights;
            var skin = gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.bones = bones;
            skin.rootBone = transform;
            skin.sharedMesh = model;
            skin.quality = SkinQuality.Bone2;
            skin.localBounds = new Bounds(Vector3.up, new Vector3(1.1f, 2.3f, 1.1f));
            skin.updateWhenOffscreen = true;
            SetSurface(skin, material);
        }

        static BoneWeight Blend(int a, int b, float weight)
        {
            if (weight > .5f) return new BoneWeight { boneIndex0 = b, weight0 = weight, boneIndex1 = a, weight1 = 1f - weight };
            return new BoneWeight { boneIndex0 = a, weight0 = 1f - weight, boneIndex1 = b, weight1 = weight };
        }

        static float Ease(float a, float b, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, value));

        // The soles stay planted. At the glass the elbow is already folded, so the
        // hand can press forward without crossing the pane during a wide arm swing.
        internal void Pose(Vector3 viewer, bool answer, bool close, float t, float notice, float press)
        {
            float side = answer ? -1f : 1f;
            float inhale = Mathf.Sin(2.1f * t + .25f * Mathf.Sin(3.1f * t));
            float turn = Ease(.03f, .67f, notice);
            float lean = close ? 2f + 3.5f * press : 2f + 2.5f * turn + .85f * inhale;
            chest.localRotation = Quaternion.Euler(-lean, close ? 0f : side * (turn - 1f) * 11f,
                close ? 0f : 1.3f * inhale);
            float tilt = close ? 16f * Ease(.5f, 1.5f, t) : 11f * Ease(.54f, 1.22f, notice);
            float bow = close ? 4f * (1f - press) : 21f * (1f - turn);
            neck.rotation = Quaternion.LookRotation(neck.position - viewer, transform.up) *
                Quaternion.Euler(-bow - 4f + .8f * inhale, side * bow, side * tilt);
            for (int i = 0; i < 2; ++i)
            {
                bool raised = close && i == (answer ? 0 : 1);
                upper[i].localRotation = Quaternion.Euler(raised ? 13f + 18.6f * press : 2f + 1.6f * inhale, 0f, 0f);
                elbow[i].localRotation = Quaternion.Euler(raised ? 138f - 19.6f * press : 3f + 4f * turn, 0f, 0f);
                wrist[i].localRotation = Quaternion.Euler(raised ? 20f - 3f * press : 0f, 0f, 0f);
            }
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
