using System;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace UnityEngine
{
    public class Shader : Object
    {
        static readonly Dictionary<string, int> ids = new Dictionary<string, int>();
        // Values set for every shader, so that a test can check whether the light came back.
        public static readonly Dictionary<int, object> Global = new Dictionary<int, object>();
        public bool isSupported => true;
        public static int PropertyToID(string name)
        {
            if (!ids.TryGetValue(name, out int id)) ids[name] = id = ids.Count + 1;
            return id;
        }
        public static Shader Find(string name) => new Shader { name = name };
        public static void SetGlobalFloat(int id, float value) => Global[id] = value;
        public static void SetGlobalFloat(string name, float value) => Global[PropertyToID(name)] = value;
        public static void SetGlobalVector(int id, Vector4 value) => Global[id] = value;
        public static void SetGlobalVector(string name, Vector4 value) => Global[PropertyToID(name)] = value;
    }

    // Materials and blocks of properties keep what the game writes into them.
    public class Properties
    {
        internal Dictionary<int, object> values = new Dictionary<int, object>();
        internal T Get<T>(int id, T other) => values.TryGetValue(id, out var value) && value is T found ? found : other;
    }

    public class Material : Object
    {
        readonly Properties own = new Properties();
        public Shader shader;
        public Color color = Color.white;
        public Texture mainTexture;
        public int renderQueue;
        public Material(Shader shader) => this.shader = shader;
        public Material(Material other)
        {
            shader = other.shader;
            CopyPropertiesFromMaterial(other);
        }
        public void CopyPropertiesFromMaterial(Material other)
        {
            color = other.color;
            mainTexture = other.mainTexture;
            own.values = new Dictionary<int, object>(other.own.values);
        }
        public bool HasProperty(int id) => true;
        public bool HasProperty(string name) => true;
        public void SetFloat(int id, float value) => own.values[id] = value;
        public void SetFloat(string name, float value) => SetFloat(Shader.PropertyToID(name), value);
        public void SetInt(string name, int value) => own.values[Shader.PropertyToID(name)] = value;
        public void SetColor(int id, Color value) => own.values[id] = value;
        public void SetColor(string name, Color value) => SetColor(Shader.PropertyToID(name), value);
        public void SetVector(int id, Vector4 value) => own.values[id] = value;
        public void SetVector(string name, Vector4 value) => SetVector(Shader.PropertyToID(name), value);
        public void SetTexture(int id, Texture value) => own.values[id] = value;
        public void SetTexture(string name, Texture value) => SetTexture(Shader.PropertyToID(name), value);
        public float GetFloat(int id) => own.Get(id, 0f);
        public Color GetColor(int id) => own.Get(id, Color.white);
        public Texture GetTexture(int id) => own.Get<Texture>(id, null);
        public Texture GetTexture(string name) => GetTexture(Shader.PropertyToID(name));
        public void EnableKeyword(string name) { }
        public void DisableKeyword(string name) { }
        public void SetOverrideTag(string tag, string value) { }
        public void SetPass(int pass) { }
    }

    public class MaterialPropertyBlock : Properties
    {
        public bool isEmpty => values.Count == 0;
        public void Clear() => values.Clear();
        public void SetFloat(int id, float value) => values[id] = value;
        public void SetFloat(string name, float value) => SetFloat(Shader.PropertyToID(name), value);
        public void SetVector(int id, Vector4 value) => values[id] = value;
        public void SetVector(string name, Vector4 value) => SetVector(Shader.PropertyToID(name), value);
        public void SetColor(int id, Color value) => values[id] = value;
        public void SetColor(string name, Color value) => SetColor(Shader.PropertyToID(name), value);
        public void SetTexture(int id, Texture value)
        {
            // Unity throws here as well.
            if (!value) throw new ArgumentNullException(nameof(value));
            values[id] = value;
        }
        public void SetTexture(string name, Texture value) => SetTexture(Shader.PropertyToID(name), value);
        public bool HasColor(int id) => values.ContainsKey(id);
        public Color GetColor(int id) => Get(id, Color.clear);
        public float GetFloat(int id) => Get(id, 0f);
        public Vector4 GetVector(int id) => Get(id, Vector4.zero);
    }

    public class Renderer : Component
    {
        Dictionary<int, object> own = new Dictionary<int, object>();
        Material[] list = new Material[1];
        public bool enabled = true, receiveShadows = true, allowOcclusionWhenDynamic = true, forceRenderingOff;
        public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On;
        public LightProbeUsage lightProbeUsage;
        public ReflectionProbeUsage reflectionProbeUsage;
        public Transform probeAnchor;
        public Bounds bounds, localBounds;
        public int sortingOrder;
        public bool isVisible => true;
        public Material sharedMaterial { get => list.Length > 0 ? list[0] : null; set => list = new[] { value }; }
        public Material[] sharedMaterials { get => (Material[])list.Clone(); set => list = (Material[])value.Clone(); }
        public Material material { get => sharedMaterial; set => sharedMaterial = value; }
        public Material[] materials { get => sharedMaterials; set => sharedMaterials = value; }
        public void SetPropertyBlock(MaterialPropertyBlock block) =>
            own = block == null ? new Dictionary<int, object>() : new Dictionary<int, object>(block.values);
        public void GetPropertyBlock(MaterialPropertyBlock block) => block.values = new Dictionary<int, object>(own);
    }

    public class MeshRenderer : Renderer { }

    public enum SkinQuality { Auto, Bone1, Bone2, Bone4 = 4 }

    public class SkinnedMeshRenderer : Renderer
    {
        float[] weights = new float[64];
        public Mesh sharedMesh;
        public Transform[] bones = new Transform[0];
        public Transform rootBone;
        public bool updateWhenOffscreen;
        public SkinQuality quality;
        public float GetBlendShapeWeight(int shape) => weights[shape];
        public void SetBlendShapeWeight(int shape, float weight)
        {
            if (shape < 0 || shape >= sharedMesh.blendShapeCount) throw new ArgumentOutOfRangeException(nameof(shape));
            if (float.IsNaN(weight)) throw new ArgumentException("Waga kształtu twarzy nie jest liczbą.");
            weights = (float[])weights.Clone();
            weights[shape] = weight;
        }
        public void BakeMesh(Mesh mesh) { }
    }

    public class MeshFilter : Component { public Mesh sharedMesh, mesh; }

    public struct BoneWeight
    {
        public int boneIndex0, boneIndex1, boneIndex2, boneIndex3;
        public float weight0, weight1, weight2, weight3;
    }

    public class Mesh : Object
    {
        // Names of the shapes of the face. A test fills them together with the skeleton.
        public string[] shapes = new string[0];
        public Vector3[] vertices = new Vector3[0], normals = new Vector3[0];
        public Vector2[] uv = new Vector2[0], uv2 = new Vector2[0];
        public Color[] colors = new Color[0];
        public Color32[] colors32 = new Color32[0];
        public int[] triangles = new int[0];
        public Vector4[] tangents = new Vector4[0];
        public BoneWeight[] boneWeights = new BoneWeight[0];
        public Matrix4x4[] bindposes = new Matrix4x4[0];
        public Bounds bounds;
        public int subMeshCount = 1;
        public IndexFormat indexFormat;
        public int vertexCount => vertices.Length;
        public bool isReadable => true;
        public int blendShapeCount => shapes.Length;
        public string GetBlendShapeName(int shape) => shapes[shape];
        public int GetBlendShapeIndex(string name) => Array.IndexOf(shapes, name);
        public int[] GetTriangles(int part) => triangles;
        public bool HasVertexAttribute(VertexAttribute attribute) => true;
        public void SetVertices(List<Vector3> list) => vertices = list.ToArray();
        public void SetVertices(Vector3[] list) => vertices = (Vector3[])list.Clone();
        public void SetVertices(Vector3[] list, int start, int length, MeshUpdateFlags flags = MeshUpdateFlags.Default) => vertices = Part(list, start, length);
        public void SetNormals(List<Vector3> list) => normals = list.ToArray();
        public void SetNormals(Vector3[] list) => normals = (Vector3[])list.Clone();
        public void SetNormals(Vector3[] list, int start, int length, MeshUpdateFlags flags = MeshUpdateFlags.Default) => normals = Part(list, start, length);
        public void SetUVs(int channel, List<Vector2> list) => uv = list.ToArray();
        public void SetUVs(int channel, Vector2[] list) => uv = (Vector2[])list.Clone();
        public void SetTriangles(List<int> list, int part) => triangles = list.ToArray();
        public void SetTriangles(int[] list, int part, bool bounds = true) => triangles = (int[])list.Clone();
        public void AddBlendShapeFrame(string name, float weight, Vector3[] moves, Vector3[] normals, Vector3[] tangents) { }
        public void Clear() { }
        public void MarkDynamic() { }
        public void RecalculateBounds() { }
        public void RecalculateNormals() { }
        public void RecalculateTangents() { }
        public void UploadMeshData(bool final) { }
        static Vector3[] Part(Vector3[] list, int start, int length)
        {
            var part = new Vector3[length];
            Array.Copy(list, start, part, 0, length);
            return part;
        }
    }

    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public enum LightRenderMode { Auto, ForcePixel, ForceVertex }

    public class Light : Behaviour
    {
        public float intensity = 1f, range = 10f, spotAngle = 30f, innerSpotAngle = 21.8f, shadowStrength = 1f, bounceIntensity = 1f;
        public Color color = Color.white;
        public LightType type = LightType.Point;
        public LightShadows shadows;
        public LightRenderMode renderMode;
        public int cullingMask = -1;
    }

    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureFormat { RGBA32, RGB24, Alpha8 }

    public class Texture : Object
    {
        public const int GenerateAllMips = -1;
        public int width, height, anisoLevel, mipmapCount;
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
    }

    public class Texture2D : Texture
    {
        public static readonly Texture2D whiteTexture = new Texture2D(1, 1) { name = "white" }, blackTexture = new Texture2D(1, 1) { name = "black" };
        public bool ignoreMipmapLimit;
        public Texture2D(int width, int height) : this(width, height, TextureFormat.RGBA32, true) { }
        public Texture2D(int width, int height, TextureFormat format, bool mips)
        {
            this.width = width;
            this.height = height;
        }
        public void SetPixel(int x, int y, Color color) { }
        public void SetPixels(Color[] colors) => Check(colors.Length);
        public void SetPixels32(Color32[] colors) => Check(colors.Length);
        void Check(int count)
        {
            if (count != width * height) throw new ArgumentException("Zła liczba pikseli obrazu.");
        }
        public void Apply() { }
        public void Apply(bool mips, bool final = false) { }
    }

    public enum RenderTextureFormat { ARGB32, Default, ARGBHalf }

    public struct RenderTextureDescriptor
    {
        public int msaaSamples, width, height, depthBufferBits, mipCount;
        public bool useMipMap, autoGenerateMips, sRGB;
        public RenderTextureDescriptor(int width, int height, RenderTextureFormat format, int depth) : this()
        {
            this.width = width;
            this.height = height;
            depthBufferBits = depth;
            msaaSamples = 1;
        }
    }

    public class RenderTexture : Texture
    {
        // Borrowed and not given back yet.
        public static int Borrowed { get; internal set; }
        public static RenderTexture active;
        public bool useMipMap, autoGenerateMips;
        public int antiAliasing;
        bool created = true;
        public RenderTexture(RenderTextureDescriptor like)
        {
            width = like.width;
            height = like.height;
        }
        public static RenderTexture GetTemporary(RenderTextureDescriptor like)
        {
            if (like.width <= 0 || like.height <= 0) throw new ArgumentException("Obraz bez pikseli.");
            ++Borrowed;
            Loading = true;
            var texture = new RenderTexture(like);
            Loading = false;
            return texture;
        }
        public static void ReleaseTemporary(RenderTexture texture)
        {
            if (!texture.created) throw new InvalidOperationException("Obraz lustra oddano dwa razy.");
            texture.created = false;
            --Borrowed;
        }
        public bool Create() => created = true;
        public void Release() => created = false;
        public bool IsCreated() => created;
        public void GenerateMips() { }
        public void DiscardContents() { }
    }

    [Flags] public enum DepthTextureMode { None, Depth }
    public enum RenderingPath { UsePlayerSettings = -1, Forward = 1 }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3 }

    public class Camera : Behaviour
    {
        Matrix4x4? projection;
        public float fieldOfView = 60f, nearClipPlane = .3f, farClipPlane = 1000f;
        public int cullingMask = -1;
        public bool allowHDR = true, allowMSAA = true, useOcclusionCulling = true;
        public RenderingPath renderingPath;
        public CameraClearFlags clearFlags = CameraClearFlags.Skybox;
        public DepthTextureMode depthTextureMode;
        public Color backgroundColor;
        public RenderTexture targetTexture;
        // How many times a disabled camera was told to draw.
        public int renders;
        public int pixelWidth => targetTexture ? targetTexture.width : Screen.width;
        public int pixelHeight => targetTexture ? targetTexture.height : Screen.height;
        public float aspect => (float)pixelWidth / pixelHeight;
        // Cameras look along -Z in their own space, as in OpenGL.
        public Matrix4x4 worldToCameraMatrix =>
            Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
        public Matrix4x4 projectionMatrix
        {
            get => projection ?? Matrix4x4.Perspective(fieldOfView, aspect, nearClipPlane, farClipPlane);
            set => projection = value;
        }
        public void ResetProjectionMatrix() => projection = null;
        public void Render() => ++renders;
        // x and y from 0 to 1 inside the picture, z in metres in front of the camera.
        public Vector3 WorldToViewportPoint(Vector3 point)
        {
            Vector3 place = transform.InverseTransformPoint(point);
            float half = Mathf.Tan(.5f * fieldOfView * Mathf.Deg2Rad), depth = place.z == 0f ? 1e-6f : place.z;
            return new Vector3(.5f + .5f * place.x / (depth * half * aspect), .5f + .5f * place.y / (depth * half), place.z);
        }
        public Vector3 WorldToScreenPoint(Vector3 point)
        {
            var view = WorldToViewportPoint(point);
            return new Vector3(view.x * pixelWidth, view.y * pixelHeight, view.z);
        }
        public Ray ViewportPointToRay(Vector3 point)
        {
            float half = Mathf.Tan(.5f * fieldOfView * Mathf.Deg2Rad);
            var way = new Vector3((2f * point.x - 1f) * half * aspect, (2f * point.y - 1f) * half, 1f).normalized;
            return new Ray(transform.position + transform.rotation * way * nearClipPlane, transform.rotation * way);
        }
        public Ray ScreenPointToRay(Vector3 point) => ViewportPointToRay(new Vector3(point.x / pixelWidth, point.y / pixelHeight));
    }

    public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
    public enum ColorSpace { Gamma, Linear }

    public static class QualitySettings
    {
        public static int vSyncCount = 1, antiAliasing;
        public static AnisotropicFiltering anisotropicFiltering;
        public static ColorSpace activeColorSpace => ColorSpace.Gamma;
    }

    public static class SystemInfo
    {
        public static int GetRenderTextureSupportedMSAASampleCount(RenderTextureDescriptor like) => like.msaaSamples;
    }

    public static class RenderSettings { public static Color ambientLight, ambientSkyColor; }

    public static class Graphics
    {
        public static void Blit(Texture from, RenderTexture to) { }
        public static void Blit(Texture from, RenderTexture to, Material material) { }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum LightProbeUsage { Off, BlendProbes }
    public enum ReflectionProbeUsage { Off, BlendProbes }
    public enum IndexFormat { UInt16, UInt32 }
    public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0, TexCoord1, TexCoord2, TexCoord3 }
    public enum AmbientMode { Flat }
    [Flags]
    public enum MeshUpdateFlags
    {
        Default = 0, DontValidateIndices = 1, DontResetBoneBounds = 2, DontNotifyMeshUsers = 4, DontRecalculateBounds = 8
    }
}
