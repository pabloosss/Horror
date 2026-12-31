using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace UnityEngine
{
    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSave = 52, HideAndDontSave = 61 }
    public enum FindObjectsSortMode { None, InstanceID }

    public class Object
    {
        public string name;
        public HideFlags hideFlags;
        internal bool destroyed;

        // Pictures, sounds, meshes and materials made by the running game. Unity keeps each of them until Destroy.
        internal static int Made;
        internal static bool Loading;
        internal readonly bool made;
        public Object()
        {
            made = !Loading && !(this is Component) && !(this is GameObject);
            if (made) ++Made;
        }

        // A destroyed object counts as null, just like in Unity.
        static bool Gone(Object o) => o is null || o.destroyed;
        public static implicit operator bool(Object o) => !Gone(o);
        public static bool operator ==(Object a, Object b) => Gone(a) || Gone(b) ? Gone(a) && Gone(b) : ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
        public int GetInstanceID() => GetHashCode();
        public override string ToString() => $"{(this is Component part ? part.name : name)} ({GetType().Name})";

        public static void Destroy(Object o) => Engine.Destroy(o);
        public static void Destroy(Object o, float t) => Engine.Destroy(o);
        public static void DestroyImmediate(Object o) => Engine.DestroyNow(o);

        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object => Engine.Find<T>().Find(o => true);
        public static T FindAnyObjectByType<T>() where T : Object => FindFirstObjectByType<T>();
        public static T[] FindObjectsByType<T>(FindObjectsSortMode order) where T : Object => Engine.Find<T>().ToArray();

        public static T Instantiate<T>(T original, Vector3 place, Quaternion turn, Transform parent = null) where T : Object
        {
            var copy = Instantiate(original, parent, false);
            var at = copy is GameObject thing ? thing.transform : copy is Component part ? part.transform : null;
            if (at != null) at.SetPositionAndRotation(place, turn);
            return copy;
        }
        public static T Instantiate<T>(T original) where T : Object => Instantiate(original, null, true);
        public static T Instantiate<T>(T original, Transform parent) where T : Object => Instantiate(original, parent, false);
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object =>
            original is GameObject source ? (T)(Object)source.Clone(parent) :
            original is Component part ? (T)(Object)part.gameObject.Clone(parent).Existing(part.GetType()) : Copy(original);

        static T Copy<T>(T original) where T : Object
        {
            if (original.made) ++Made;
            return (T)original.MemberwiseClone();
        }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public new string name { get => gameObject.name; set => gameObject.name = value; }
        public Transform transform => gameObject.transform;
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
        public bool CompareTag(string other) => gameObject.CompareTag(other);
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T[] GetComponents<T>() => gameObject.GetComponents<T>();
        public bool TryGetComponent<T>(out T found) => gameObject.TryGetComponent(out found);
        public T GetComponentInChildren<T>(bool hidden = false) => gameObject.GetComponentInChildren<T>(hidden);
        public T[] GetComponentsInChildren<T>(bool hidden = false) => gameObject.GetComponentsInChildren<T>(hidden);
        public void GetComponentsInChildren<T>(bool hidden, List<T> list)
        {
            list.Clear();
            gameObject.Collect(hidden, list);
        }
        public T GetComponentInParent<T>() => gameObject.GetComponentInParent<T>();
        internal Component Copy() => (Component)MemberwiseClone();
    }

    public class Behaviour : Component
    {
        bool on = true;
        public bool enabled
        {
            get => on;
            set
            {
                if (on == value) return;
                on = value;
                if (this is MonoBehaviour script) Engine.Switched(script);
            }
        }
        public bool isActiveAndEnabled => on && !destroyed && gameObject.activeInHierarchy;
    }

    public class MonoBehaviour : Behaviour
    {
        public Coroutine StartCoroutine(IEnumerator steps) => Engine.Begin(this, steps);
        public void StopCoroutine(Coroutine routine) => Engine.Stop(this, one => one == routine);
        public void StopCoroutine(IEnumerator steps) => Engine.Stop(this, one => one.Runs(steps));
        public void StopAllCoroutines() => Engine.Stop(this, one => true);
    }

    public class YieldInstruction { internal virtual bool Done() => true; }

    public class WaitForSeconds : YieldInstruction
    {
        readonly float seconds;
        float end = float.NaN;
        public WaitForSeconds(float seconds) => this.seconds = seconds;
        internal override bool Done()
        {
            if (float.IsNaN(end)) end = Time.time + seconds;
            if (Time.time < end) return false;
            // The same object may be used again.
            end = float.NaN;
            return true;
        }
    }

    public class WaitForEndOfFrame : YieldInstruction { }
    public class WaitForFixedUpdate : YieldInstruction { }

    public abstract class CustomYieldInstruction : IEnumerator
    {
        public abstract bool keepWaiting { get; }
        public object Current => null;
        public bool MoveNext() => keepWaiting;
        public void Reset() { }
    }

    public class WaitForSecondsRealtime : CustomYieldInstruction
    {
        readonly float end;
        public WaitForSecondsRealtime(float seconds) => end = Time.realtimeSinceStartup + seconds;
        public override bool keepWaiting => Time.realtimeSinceStartup < end;
    }

    public class WaitUntil : CustomYieldInstruction
    {
        readonly Func<bool> ready;
        public WaitUntil(Func<bool> ready) => this.ready = ready;
        public override bool keepWaiting => !ready();
    }

    public class WaitWhile : CustomYieldInstruction
    {
        readonly Func<bool> busy;
        public WaitWhile(Func<bool> busy) => this.busy = busy;
        public override bool keepWaiting => busy();
    }

    // Steps that call other steps wait for them on a pile.
    public class Coroutine : YieldInstruction
    {
        readonly Stack<IEnumerator> pile = new Stack<IEnumerator>();
        internal readonly MonoBehaviour body;
        YieldInstruction wait;
        internal bool finished;

        internal Coroutine(MonoBehaviour body, IEnumerator steps)
        {
            this.body = body;
            pile.Push(steps);
        }
        internal bool Runs(IEnumerator steps) => pile.Contains(steps);
        internal override bool Done() => finished;

        internal void Step()
        {
            if (wait != null && !wait.Done()) return;
            wait = null;
            while (pile.Count > 0)
            {
                var steps = pile.Peek();
                if (!steps.MoveNext())
                {
                    pile.Pop();
                    continue;
                }
                if (steps.Current is IEnumerator more)
                {
                    pile.Push(more);
                    continue;
                }
                wait = steps.Current as YieldInstruction;
                if (wait is WaitForSeconds) wait.Done();
                return;
            }
            finished = true;
        }
    }

    public class ScriptableObject : Object { }

    public class GameObject : Object
    {
        public Transform transform;
        public GameObject gameObject => this;
        public int layer;
        public string tag = "Untagged";
        public bool CompareTag(string other) => tag == other;
        internal List<Component> parts = new List<Component>();
        public bool activeSelf { get; private set; } = true;
        public bool activeInHierarchy => activeSelf && !destroyed && (transform.parent == null || transform.parent.gameObject.activeInHierarchy);

        public GameObject() : this("GameObject") { }
        public GameObject(string name, params Type[] components)
        {
            this.name = name;
            transform = new Transform { gameObject = this };
            parts.Add(transform);
            foreach (var type in components) Add(type);
        }

        Component Add(Type type)
        {
            foreach (RequireComponent needed in type.GetCustomAttributes(typeof(RequireComponent), true))
                if (!parts.Exists(part => needed.type.IsInstanceOfType(part))) Add(needed.type);
            var component = (Component)Activator.CreateInstance(type, true);
            component.gameObject = this;
            parts.Add(component);
            Engine.Added(component);
            return component;
        }

        public T AddComponent<T>() where T : Component => (T)Add(typeof(T));
        public Component AddComponent(Type type) => Add(type);
        public T[] GetComponents<T>()
        {
            var list = new List<T>();
            foreach (var part in parts)
                if (part is T found) list.Add(found);
            return list.ToArray();
        }
        public T GetComponentInParent<T>()
        {
            for (var place = transform; place != null; place = place.parent)
                if (place.gameObject.TryGetComponent<T>(out var found)) return found;
            return default;
        }
        public T GetComponent<T>()
        {
            foreach (var part in parts)
                if (part is T found) return found;
            return default;
        }
        public bool TryGetComponent<T>(out T found)
        {
            found = GetComponent<T>();
            return found != null;
        }
        public T GetComponentInChildren<T>(bool hidden = false)
        {
            var list = new List<T>();
            Collect(hidden, list);
            return list.Count > 0 ? list[0] : default;
        }
        public T[] GetComponentsInChildren<T>(bool hidden = false)
        {
            var list = new List<T>();
            Collect(hidden, list);
            return list.ToArray();
        }
        // A component that somebody has already added, for example because of RequireComponent.
        internal Component Existing(Type type) => parts.Find(type.IsInstanceOfType);
        internal void Collect<T>(bool hidden, List<T> list)
        {
            if (!hidden && !activeInHierarchy) return;
            foreach (var part in parts)
                if (part is T found) list.Add(found);
            foreach (var child in transform.children) child.gameObject.Collect(hidden, list);
        }

        public void SetActive(bool value)
        {
            if (activeSelf == value) return;
            bool before = activeInHierarchy;
            activeSelf = value;
            if (before != activeInHierarchy) Engine.Shown(this, value);
        }

        // Copies the objects below this one. References between them lead to the copies.
        internal GameObject Clone(Transform parent)
        {
            var map = new Dictionary<Object, Object>();
            var clone = Twin(parent, map);
            foreach (var copy in map.Values)
                if (copy is Component part && !(copy is Transform)) Redirect(part, map);
            foreach (var copy in map.Values)
                if (copy is Component part && !(copy is Transform)) Engine.Added(part);
            return clone;
        }

        GameObject Twin(Transform parent, Dictionary<Object, Object> map)
        {
            var copy = new GameObject(name) { layer = layer, tag = tag, activeSelf = activeSelf };
            var place = copy.transform;
            place.SetParent(parent, false);
            place.localPosition = transform.localPosition;
            place.localRotation = transform.localRotation;
            place.localScale = transform.localScale;
            map[this] = copy;
            map[transform] = place;
            foreach (var part in parts)
            {
                if (part is Transform) continue;
                var twin = part.Copy();
                twin.gameObject = copy;
                copy.parts.Add(twin);
                map[part] = twin;
            }
            foreach (var child in transform.children) child.gameObject.Twin(place, map);
            return copy;
        }

        static void Redirect(Component part, Dictionary<Object, Object> map)
        {
            for (var type = part.GetType(); type != typeof(Component); type = type.BaseType)
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    var value = field.GetValue(part);
                    if (value is Object one && map.TryGetValue(one, out var other)) field.SetValue(part, other);
                    else if (value is Array list && list.Length > 0)
                    {
                        var copy = (Array)list.Clone();
                        for (int i = 0; i < copy.Length; ++i)
                            if (copy.GetValue(i) is Object item && map.TryGetValue(item, out other)) copy.SetValue(other, i);
                        field.SetValue(part, copy);
                    }
                }
        }
    }

    public enum Space { World, Self }

    public class Transform : Component, IEnumerable
    {
        internal readonly List<Transform> children = new List<Transform>();
        Transform above;
        Quaternion turn = Quaternion.identity;
        public Vector3 localPosition;
        public Vector3 localScale = Vector3.one;
        public Quaternion localRotation { get => turn; set => turn = value.normalized; }
        public new Transform transform => this;

        public Transform parent { get => above; set => SetParent(value); }
        public Transform root => above == null ? this : above.root;
        public int childCount => children.Count;
        public Transform GetChild(int i) => children[i];
        public IEnumerator GetEnumerator() => children.GetEnumerator();

        public void SetParent(Transform next, bool worldPositionStays = true)
        {
            if (above == next) return;
            Vector3 place = position;
            Quaternion facing = rotation;
            bool before = gameObject.activeInHierarchy;
            above?.children.Remove(this);
            above = next;
            above?.children.Add(this);
            if (worldPositionStays && (above != null || place != localPosition)) SetPositionAndRotation(place, facing);
            if (before != gameObject.activeInHierarchy) Engine.Shown(gameObject, !before);
        }

        public Vector3 position
        {
            get => above == null ? localPosition : above.TransformPoint(localPosition);
            set => localPosition = above == null ? value : above.InverseTransformPoint(value);
        }
        public Quaternion rotation
        {
            get => above == null ? localRotation : above.rotation * localRotation;
            set => localRotation = above == null ? value : Quaternion.Inverse(above.rotation) * value;
        }
        public Vector3 lossyScale => above == null ? localScale : Vector3.Scale(above.lossyScale, localScale);
        public Vector3 forward { get => rotation * Vector3.forward; set => rotation = Quaternion.LookRotation(value); }
        public Vector3 up { get => rotation * Vector3.up; set => rotation = Quaternion.FromToRotation(Vector3.up, value); }
        public Vector3 right { get => rotation * Vector3.right; set => rotation = Quaternion.FromToRotation(Vector3.right, value); }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); }
        public Vector3 localEulerAngles { get => localRotation.eulerAngles; set => localRotation = Quaternion.Euler(value); }

        public void Translate(Vector3 way, Space space = Space.Self) => position += space == Space.Self ? TransformDirection(way) : way;
        public void Rotate(Vector3 angles, Space space = Space.Self)
        {
            var more = Quaternion.Euler(angles);
            if (space == Space.Self) localRotation *= more;
            else rotation = more * rotation;
        }
        public void Rotate(float x, float y, float z, Space space = Space.Self) => Rotate(new Vector3(x, y, z), space);
        public void Rotate(Vector3 axis, float angle, Space space = Space.Self) =>
            rotation = Quaternion.AngleAxis(angle, space == Space.Self ? TransformDirection(axis) : axis) * rotation;
        public void RotateAround(Vector3 point, Vector3 axis, float angle)
        {
            var more = Quaternion.AngleAxis(angle, axis);
            position = point + more * (position - point);
            rotation = more * rotation;
        }
        public void LookAt(Vector3 point) => LookAt(point, Vector3.up);
        public void LookAt(Vector3 point, Vector3 up) => rotation = Quaternion.LookRotation(point - position, up);
        public void LookAt(Transform other) => LookAt(other.position);

        public void SetPositionAndRotation(Vector3 place, Quaternion turn)
        {
            position = place;
            rotation = turn;
        }
        public void SetLocalPositionAndRotation(Vector3 place, Quaternion turn)
        {
            localPosition = place;
            localRotation = turn;
        }

        public Vector3 TransformPoint(Vector3 v)
        {
            v = localRotation * Vector3.Scale(v, localScale) + localPosition;
            return above == null ? v : above.TransformPoint(v);
        }
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public Vector3 InverseTransformPoint(Vector3 v)
        {
            if (above != null) v = above.InverseTransformPoint(v);
            v = Quaternion.Inverse(localRotation) * (v - localPosition);
            return new Vector3(v.x / localScale.x, v.y / localScale.y, v.z / localScale.z);
        }
        public Vector3 TransformDirection(Vector3 v) => rotation * v;
        public Vector3 TransformDirection(float x, float y, float z) => rotation * new Vector3(x, y, z);
        public Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inverse(rotation) * v;
        public Vector3 TransformVector(Vector3 v)
        {
            v = localRotation * Vector3.Scale(v, localScale);
            return above == null ? v : above.TransformVector(v);
        }
        public Vector3 InverseTransformVector(Vector3 v)
        {
            if (above != null) v = above.InverseTransformVector(v);
            v = Quaternion.Inverse(localRotation) * v;
            return new Vector3(v.x / localScale.x, v.y / localScale.y, v.z / localScale.z);
        }

        public Matrix4x4 localToWorldMatrix
        {
            get
            {
                var own = Matrix4x4.TRS(localPosition, localRotation, localScale);
                return above == null ? own : above.localToWorldMatrix * own;
            }
        }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;

        public Transform Find(string path)
        {
            var place = this;
            foreach (var step in path.Split('/'))
            {
                place = place.children.Find(child => child.gameObject.name == step);
                if (place == null) return null;
            }
            return place;
        }
        public bool IsChildOf(Transform other)
        {
            for (var place = this; place != null; place = place.above)
                if (place == other) return true;
            return false;
        }
    }

    public class Collider : Component
    {
        public bool enabled = true, isTrigger;
        public virtual Bounds bounds => new Bounds(transform.position, Vector3.one);
    }

    public class BoxCollider : Collider
    {
        public Vector3 center, size = Vector3.one;
        public override Bounds bounds => new Bounds(transform.TransformPoint(center), Vector3.Scale(size, transform.lossyScale));

        // Distance along the ray to this box, or infinity.
        internal float Hit(Ray ray)
        {
            Vector3 from = transform.InverseTransformPoint(ray.origin) - center;
            Vector3 way = transform.InverseTransformPoint(ray.origin + ray.direction) - center - from;
            float near = 0f, far = float.PositiveInfinity;
            for (int i = 0; i < 3; ++i)
            {
                float half = .5f * size[i];
                if (Mathf.Abs(way[i]) < 1e-9f)
                {
                    if (Mathf.Abs(from[i]) > half) return float.PositiveInfinity;
                    continue;
                }
                float a = (-half - from[i]) / way[i], b = (half - from[i]) / way[i];
                near = Mathf.Max(near, Mathf.Min(a, b));
                far = Mathf.Min(far, Mathf.Max(a, b));
            }
            return near <= far ? near : float.PositiveInfinity;
        }
    }

    public struct RaycastHit
    {
        public Collider collider;
        public float distance;
        public Vector3 point;
    }

    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hit, float distance)
        {
            hit = default;
            hit.distance = distance;
            foreach (var box in Engine.Boxes)
            {
                if (!box.enabled || !box.gameObject.activeInHierarchy) continue;
                float along = box.Hit(ray);
                if (along > hit.distance) continue;
                hit = new RaycastHit { collider = box, distance = along, point = ray.GetPoint(along) };
            }
            return hit.collider;
        }
        public static void SyncTransforms() { }
    }
}
