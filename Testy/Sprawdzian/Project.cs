using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Winda.Testy
{
    // The Assets folder without Unity. Every asset is known by its .meta file, because GitHub does not
    // download the heavy models and pictures for the tests.
    sealed class Project
    {
        public readonly string Root;
        readonly Dictionary<string, string> paths = new Dictionary<string, string>();
        readonly Dictionary<string, string> resources = new Dictionary<string, string>();
        readonly Dictionary<(string, Type), Object> loaded = new Dictionary<(string, Type), Object>();
        readonly Dictionary<string, Skeleton> skeletons = new Dictionary<string, Skeleton>();
        // What the game asked for and did not get.
        public readonly HashSet<string> Missing = new HashSet<string>();
        public IEnumerable<Skeleton> Skeletons => skeletons.Values;

        static readonly Dictionary<Type, string[]> Endings = new Dictionary<Type, string[]>
        {
            [typeof(Texture2D)] = new[] { ".png", ".jpg" }, [typeof(Font)] = new[] { ".ttf", ".otf" }, [typeof(Shader)] = new[] { ".shader" },
            [typeof(Material)] = new[] { ".mat" }, [typeof(AudioClip)] = new[] { ".ogg", ".mp3", ".wav" }, [typeof(TextAsset)] = new[] { ".bytes", ".txt" },
            [typeof(GameObject)] = new[] { ".fbx", ".prefab" }
        };

        public Project(string root, string data)
        {
            Root = root;
            string assets = Path.Combine(root, "Assets"), prefix = "Assets/Resources/";
            foreach (var meta in Directory.EnumerateFiles(assets, "*.meta", SearchOption.AllDirectories))
            {
                string path = Path.GetRelativePath(root, meta).Replace('\\', '/');
                path = path.Substring(0, path.Length - 5);
                paths[Guid(meta)] = path;
                if (path.StartsWith(prefix)) resources[path.Substring(prefix.Length)] = path;
            }
            foreach (var file in Directory.EnumerateFiles(data, "*.szkielet"))
            {
                var skeleton = new Skeleton(file);
                skeletons[skeleton.Model] = skeleton;
            }
        }

        public static string Guid(string meta)
        {
            foreach (var line in File.ReadLines(meta))
                if (line.StartsWith("guid: ")) return line.Substring(6).Trim();
            throw new InvalidDataException("Brak numeru guid w pliku " + meta);
        }

        public string PathOf(string guid) => paths.TryGetValue(guid, out var path) ? path : null;

        // Unity saves the fields of an object and never its properties.
        static readonly JsonSerializerOptions Fields = new JsonSerializerOptions
        {
            IncludeFields = true, TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { Strip } }
        };
        static void Strip(JsonTypeInfo type)
        {
            for (int i = type.Properties.Count - 1; i >= 0; --i)
                if (!(type.Properties[i].AttributeProvider is FieldInfo)) type.Properties.RemoveAt(i);
        }

        // Points the stand-in of Resources at this project.
        public void Connect()
        {
            JsonUtility.writer = value => JsonSerializer.Serialize(value, value.GetType(), Fields);
            JsonUtility.reader = (text, type) => JsonSerializer.Deserialize(text, type, Fields);
            Resources.loader = (path, type) =>
            {
                if (!Endings.TryGetValue(type, out var endings)) return null;
                foreach (var ending in endings)
                    if (resources.TryGetValue(path + ending, out var file)) return Load(file, type);
                Missing.Add(path);
                return null;
            };
            Resources.all = (path, type) =>
                type == typeof(AnimationClip) && skeletons.TryGetValue(path, out var skeleton) ? skeleton.Clips : new Object[0];
        }

        public Object Load(string path, Type type)
        {
            if (loaded.TryGetValue((path, type), out var asset)) return asset;
            Object.Loading = true;
            try { return loaded[(path, type)] = Make(path, type); }
            finally { Object.Loading = false; }
        }

        Object Make(string path, Type type)
        {
            string file = Path.Combine(Root, path), name = Path.GetFileNameWithoutExtension(path);
            bool here = File.Exists(file);
            if (type == typeof(Material)) return here ? ReadMaterial(file, name) : throw new FileNotFoundException(path);
            if (type == typeof(Shader))
            {
                var first = File.ReadLines(file).First(line => line.TrimStart('\uFEFF').StartsWith("Shader"));
                return new Shader { name = first.Split('"')[1] };
            }
            if (type == typeof(TextAsset)) return new TextAsset { name = name, bytes = File.ReadAllBytes(file) };
            if (type == typeof(Texture2D) || type == typeof(Texture))
            {
                // The size after import. A picture that was not downloaded is as big as its import settings allow.
                var import = (Dictionary<string, object>)UnityFile.Meta(file + ".meta")["TextureImporter"];
                var look = (Dictionary<string, object>)import["textureSettings"];
                int limit = int.Parse((string)import["maxTextureSize"]);
                var (width, height) = here ? Size(file) : (limit, limit);
                float shrink = Math.Min(1f, (float)limit / Math.Max(width, height));
                width = (int)(width * shrink);
                height = (int)(height * shrink);
                bool mips = (string)((Dictionary<string, object>)import["mipmaps"])["enableMipMap"] == "1";
                return new Texture2D(width, height)
                {
                    name = name, mipmapCount = mips ? 1 + (int)Math.Log(Math.Max(width, height), 2) : 1,
                    filterMode = (FilterMode)int.Parse((string)look["filterMode"]), anisoLevel = int.Parse((string)look["aniso"])
                };
            }
            if (type == typeof(Font)) return new Font { name = name };
            if (type == typeof(Mesh)) return new Mesh { name = name };
            if (type == typeof(AudioClip)) return AudioClip.Create(name, 96000, 1, 44100, false);
            if (type == typeof(GameObject))
            {
                string model = path.Substring("Assets/Resources/".Length, path.Length - "Assets/Resources/".Length - Path.GetExtension(path).Length);
                return skeletons.TryGetValue(model, out var skeleton) ? skeleton.Prefab : null;
            }
            throw new NotSupportedException($"Testy nie znają zasobu typu {type.Name}: {path}");
        }

        Material ReadMaterial(string file, string name)
        {
            var fields = new UnityFile(file).Documents.First(document => document.Type == "Material").Fields;
            var (id, guid) = UnityFile.Link(fields["m_Shader"]);
            string shader = guid == null ? null : PathOf(guid);
            var material = new Material(shader != null ? (Shader)Load(shader, typeof(Shader)) : new Shader { name = id == 46 ? "Standard" : "Wbudowany " + id }) { name = name };
            var saved = (Dictionary<string, object>)fields["m_SavedProperties"];
            foreach (Dictionary<string, object> entry in (List<object>)saved["m_TexEnvs"])
                foreach (var pair in entry)
                {
                    var (_, texture) = UnityFile.Link(((Dictionary<string, object>)pair.Value)["m_Texture"]);
                    string picture = texture == null ? null : PathOf(texture);
                    if (picture == null) continue;
                    var loadedPicture = (Texture)Load(picture, typeof(Texture2D));
                    material.SetTexture(pair.Key, loadedPicture);
                    if (pair.Key == "_MainTex") material.mainTexture = loadedPicture;
                }
            return material;
        }

        // Width and height from the header of a PNG or JPG.
        static (int, int) Size(string path)
        {
            byte[] b = File.ReadAllBytes(path);
            if (b[0] == 0x89) return (b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]);
            for (int i = 2; i + 9 < b.Length;)
            {
                int marker = b[i + 1], length = b[i + 2] << 8 | b[i + 3];
                if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
                    return (b[i + 7] << 8 | b[i + 8], b[i + 5] << 8 | b[i + 6]);
                i += 2 + length;
            }
            throw new InvalidDataException("Nieznany obraz " + path);
        }
    }
}
