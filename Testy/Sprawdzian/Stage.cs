using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Winda.Testy
{
    // Opens the real Winda.unity in the stand-in engine, with every reference that Unity would fill.
    sealed class Stage
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        readonly Project project;
        readonly Dictionary<long, Object> objects = new Dictionary<long, Object>();
        // Fields of our scripts that lead nowhere, for example „LiftStation.indicator”.
        public readonly List<string> Empty = new List<string>();
        public readonly LiftStation Station;
        public readonly Transform Cabin;
        public readonly Camera Eyes;

        // The root objects of the scene, for the checks that run in the editor.
        public readonly List<GameObject> Roots = new List<GameObject>();

        // play: false opens the scene like the editor, before Play is pressed.
        public Stage(Project project, bool play = true)
        {
            this.project = project;
            Engine.Clear(play);
            project.Connect();
            var scene = new UnityFile(Path.Combine(project.Root, "Assets/Scenes/Winda.unity"));
            var curtain = new GameObject("Scena");
            curtain.SetActive(false);

            foreach (var document in scene.Documents)
                if (document.Type == "GameObject")
                {
                    var thing = new GameObject((string)document.Fields["m_Name"]) { layer = int.Parse((string)document.Fields["m_Layer"]) };
                    objects[document.Id] = thing;
                }
            foreach (var document in scene.Documents)
                if (document.Type == "Transform" || document.Type == "RectTransform") objects[document.Id] = Owner(document).transform;
            foreach (var document in scene.Documents)
            {
                if (document.Type != "Transform") continue;
                var place = (Transform)objects[document.Id];
                long parent = UnityFile.Link(document.Fields["m_Father"]).id;
                if (parent == 0) Roots.Add(place.gameObject);
                place.SetParent(parent == 0 ? curtain.transform : (Transform)objects[parent], false);
                place.localPosition = UnityFile.Point(document.Fields["m_LocalPosition"]);
                place.localRotation = UnityFile.Turn(document.Fields["m_LocalRotation"]);
                place.localScale = UnityFile.Point(document.Fields["m_LocalScale"]);
            }
            foreach (var document in scene.Documents)
                if (document.Type == "GameObject") Active(document);
            // The components come in the order of the inspector, so every reference has a target before it is needed.
            foreach (var document in scene.Documents)
                if (document.Fields != null && document.Fields.ContainsKey("m_GameObject") && document.Type != "Transform")
                    objects[document.Id] = Create(document, Owner(document));
            foreach (var document in scene.Documents)
                if (document.Type == "MonoBehaviour" && objects[document.Id] is MonoBehaviour script) Fill(script, script.GetType(), document.Fields, script.GetType().Name);

            curtain.SetActive(true);
            Station = curtain.GetComponentInChildren<LiftStation>(true) ?? throw new InvalidDataException("Brak komponentu LiftStation w scenie.");
            Eyes = Station.GetComponentInChildren<Camera>(true);
            Cabin = Eyes.transform.parent;
        }

        GameObject Owner(UnityFile.Document document) => (GameObject)objects[UnityFile.Link(document.Fields["m_GameObject"]).id];

        void Active(UnityFile.Document document)
        {
            if ((string)document.Fields["m_IsActive"] == "0") ((GameObject)objects[document.Id]).SetActive(false);
        }

        static bool On(UnityFile.Document document) => !document.Fields.TryGetValue("m_Enabled", out var value) || (string)value == "1";

        Object Create(UnityFile.Document document, GameObject owner)
        {
            var fields = document.Fields;
            switch (document.Type)
            {
                case "MeshFilter":
                    var filter = owner.AddComponent<MeshFilter>();
                    filter.sharedMesh = (Mesh)Asset(fields["m_Mesh"], typeof(Mesh));
                    return filter;
                case "MeshRenderer":
                    var surface = Have<MeshRenderer>(owner);
                    surface.enabled = On(document);
                    surface.sharedMaterials = ((List<object>)fields["m_Materials"]).ConvertAll(link => (Material)Asset(link, typeof(Material))).ToArray();
                    return surface;
                case "BoxCollider":
                    var box = owner.AddComponent<BoxCollider>();
                    box.enabled = On(document);
                    box.center = UnityFile.Point(fields["m_Center"]);
                    box.size = UnityFile.Point(fields["m_Size"]);
                    return box;
                case "Light":
                    var lamp = owner.AddComponent<Light>();
                    lamp.enabled = On(document);
                    lamp.type = (LightType)int.Parse((string)fields["m_Type"]);
                    lamp.color = UnityFile.Tint(fields["m_Color"]);
                    lamp.intensity = UnityFile.Number(fields["m_Intensity"]);
                    lamp.range = UnityFile.Number(fields["m_Range"]);
                    return lamp;
                case "Camera":
                    var camera = owner.AddComponent<Camera>();
                    camera.fieldOfView = UnityFile.Number(fields["field of view"]);
                    camera.nearClipPlane = UnityFile.Number(fields["near clip plane"]);
                    camera.farClipPlane = UnityFile.Number(fields["far clip plane"]);
                    camera.cullingMask = (int)uint.Parse((string)((Dictionary<string, object>)fields["m_CullingMask"])["m_Bits"]);
                    camera.renderingPath = (RenderingPath)int.Parse((string)fields["m_RenderingPath"]);
                    return camera;
                case "AudioListener":
                    return owner.AddComponent<AudioListener>();
                case "MonoBehaviour":
                    string path = project.PathOf(UnityFile.Link(fields["m_Script"]).guid) ??
                        throw new InvalidDataException($"Obiekt „{owner.name}” ma skrypt, którego nie ma w projekcie.");
                    var type = typeof(LiftStation).Assembly.GetType("Winda." + Path.GetFileNameWithoutExtension(path)) ??
                        throw new InvalidDataException("Nazwa klasy różni się od nazwy pliku " + path + ".");
                    var add = typeof(GameObject).GetMethod("AddComponent", Type.EmptyTypes).MakeGenericMethod(type);
                    var script = (MonoBehaviour)(owner.Existing(type) ?? add.Invoke(owner, null));
                    script.enabled = On(document);
                    return script;
                default:
                    return null;
            }
        }

        static T Have<T>(GameObject owner) where T : Component => owner.TryGetComponent<T>(out var found) ? found : owner.AddComponent<T>();

        // ---- serialized fields ----------------------------------------------------
        void Fill(object target, Type type, Dictionary<string, object> fields, string where)
        {
            for (; type != null && type != typeof(MonoBehaviour) && type != typeof(object) && type != typeof(ValueType); type = type.BaseType)
                foreach (var field in type.GetFields(Own))
                {
                    if (field.IsStatic || field.IsInitOnly || !field.IsPublic && field.GetCustomAttribute<SerializeField>() == null) continue;
                    if (fields.TryGetValue(field.Name, out var value)) field.SetValue(target, Convert(value, field.FieldType, where + "." + field.Name));
                }
        }

        object Convert(object value, Type type, string where)
        {
            if (typeof(Object).IsAssignableFrom(type))
            {
                var found = Asset(value, type);
                if (!found) Empty.Add(where);
                return found;
            }
            if (type.IsArray || type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var kind = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
                var source = value as List<object> ?? new List<object>();
                var array = Array.CreateInstance(kind, source.Count);
                for (int i = 0; i < array.Length; ++i) array.SetValue(Convert(source[i], kind, $"{where}[{i}]"), i);
                return type.IsArray ? array : Activator.CreateInstance(type, array);
            }
            if (type == typeof(float)) return UnityFile.Number(value);
            if (type == typeof(int)) return int.Parse((string)value);
            if (type == typeof(bool)) return (string)value == "1";
            if (type == typeof(string)) return value;
            if (type.IsEnum) return Enum.ToObject(type, int.Parse((string)value));
            if (type == typeof(Vector2)) return UnityFile.Pair(value);
            if (type == typeof(Vector3)) return UnityFile.Point(value);
            if (type == typeof(Vector4)) return UnityFile.Four(value);
            if (type == typeof(Quaternion)) return UnityFile.Turn(value);
            if (type == typeof(Color)) return UnityFile.Tint(value);
            if (type.GetCustomAttribute<SerializableAttribute>() == null) throw new NotSupportedException($"Testy nie znają pola {where} typu {type.Name}.");
            object part = Activator.CreateInstance(type);
            Fill(part, type, (Dictionary<string, object>)value, where);
            return part;
        }

        Object Asset(object value, Type type)
        {
            var (id, guid) = UnityFile.Link(value);
            if (id == 0) return null;
            if (guid != null)
            {
                string path = project.PathOf(guid);
                // Cubes and other shapes built into Unity have a guid of zeros and no file.
                if (path == null) return type == typeof(Mesh) || type == typeof(Material) ? Builtin(type) : null;
                return project.Load(path, type);
            }
            if (!objects.TryGetValue(id, out var found) || found is null) return null;
            if (type.IsInstanceOfType(found)) return found;
            return null;
        }

        static Object Builtin(Type type) =>
            type == typeof(Mesh) ? new Mesh { name = "Wbudowana siatka" } : (Object)new Material(new Shader { name = "Standard" }) { name = "Wbudowany materiał" };
    }
}
