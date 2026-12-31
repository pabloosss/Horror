using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace UnityEngine
{
    // The part of Unity that runs the scripts. A test builds the scene under an inactive object,
    // fills the serialized fields, shows the object and then asks for frames.
    public static class Engine
    {
        sealed class Script
        {
            public MonoBehaviour body;
            public int order, number;
            public bool awake, on, started, always;
            public MethodInfo update, steady, late, gui;
        }

        static readonly List<Script> scripts = new List<Script>();
        static readonly List<AudioSource> sources = new List<AudioSource>();
        static readonly List<Object> doomed = new List<Object>();
        static readonly List<Coroutine> routines = new List<Coroutine>();
        internal static readonly List<BoxCollider> Boxes = new List<BoxCollider>();
        static int counter;
        static bool running;
        static float steady;
        // Without Play only the scripts with ExecuteAlways work, as in the editor.
        public static bool Playing { get; private set; } = true;

        // Living scripts, so that a test can tell whether repeating a scene leaves something behind.
        public static int Scripts => scripts.Count;
        public static int Sources => sources.Count;

        // Forgets the whole scene. The next test starts from nothing.
        public static void Clear(bool play = true)
        {
            Playing = Application.isPlaying = play;
            scripts.Clear();
            sources.Clear();
            doomed.Clear();
            routines.Clear();
            Boxes.Clear();
            Time.time = Time.unscaledTime = Time.deltaTime = Time.unscaledDeltaTime = steady = 0f;
            Time.timeScale = 1f;
            Time.frameCount = 0;
            AudioListener.pause = false;
            RenderTexture.Borrowed = Object.Made = 0;
            Input.Clear();
        }

        static MethodInfo Message(Type type, string name)
        {
            for (; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                var found = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                    null, Type.EmptyTypes, null);
                if (found != null) return found;
            }
            return null;
        }

        static void Call(MonoBehaviour body, MethodInfo message)
        {
            if (message == null) return;
            try { message.Invoke(body, null); }
            catch (TargetInvocationException error) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); }
        }

        static void Call(MonoBehaviour body, string name) => Call(body, Message(body.GetType(), name));

        internal static void Added(Component part)
        {
            if (part is AudioSource source) sources.Add(source);
            if (part is BoxCollider box) Boxes.Add(box);
            if (!(part is MonoBehaviour body)) return;
            var type = body.GetType();
            var script = new Script
            {
                body = body, number = ++counter,
                order = type.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0,
                always = type.GetCustomAttribute<ExecuteAlways>() != null,
                update = Message(type, "Update"), steady = Message(type, "FixedUpdate"), late = Message(type, "LateUpdate"), gui = Message(type, "OnGUI")
            };
            scripts.Add(script);
            scripts.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.number.CompareTo(b.number));
            if (body.gameObject.activeInHierarchy) Refresh(script);
        }

        // Awake runs once, OnEnable and OnDisable follow the state of the object.
        static void Refresh(Script script)
        {
            if (!Playing && !script.always) return;
            var body = script.body;
            bool shown = body.gameObject.activeInHierarchy;
            if (shown && !script.awake)
            {
                script.awake = true;
                Call(body, "Awake");
                shown = body.gameObject.activeInHierarchy;
            }
            bool on = shown && body.enabled && !body.destroyed;
            if (on == script.on) return;
            script.on = on;
            Call(body, on ? "OnEnable" : "OnDisable");
        }

        internal static void Switched(MonoBehaviour body)
        {
            var script = scripts.Find(s => ReferenceEquals(s.body, body));
            if (script != null && script.awake) Refresh(script);
        }

        internal static void Shown(GameObject changed, bool visible)
        {
            foreach (var script in scripts.ToArray())
                if (script.body.transform.IsChildOf(changed.transform)) Refresh(script);
        }

        // Living and visible parts of the scene. Only scripts, speakers and boxes are on the list.
        internal static List<T> Find<T>() where T : Object
        {
            if (!typeof(MonoBehaviour).IsAssignableFrom(typeof(T)) && typeof(T) != typeof(AudioSource) && typeof(T) != typeof(BoxCollider))
                throw new NotSupportedException($"Testy nie szukają w scenie obiektów typu {typeof(T).Name}. Dopisz to w Testy/Unity/Engine.cs.");
            var all = new List<Component>();
            foreach (var script in scripts) all.Add(script.body);
            all.AddRange(sources);
            all.AddRange(Boxes);
            var found = new List<T>();
            foreach (var part in all)
                if (part is T one && part.gameObject.activeInHierarchy) found.Add(one);
            return found;
        }

        // ---- coroutines -----------------------------------------------------------
        internal static Coroutine Begin(MonoBehaviour body, System.Collections.IEnumerator steps)
        {
            if (!body.gameObject.activeInHierarchy) throw new InvalidOperationException("Korutyna na ukrytym obiekcie " + body.name + ".");
            var routine = new Coroutine(body, steps);
            routine.Step();
            if (!routine.finished) routines.Add(routine);
            return routine;
        }

        internal static void Stop(MonoBehaviour body, Predicate<Coroutine> which)
        {
            foreach (var routine in routines)
                if (ReferenceEquals(routine.body, body) && which(routine)) routine.finished = true;
        }

        static void Routines()
        {
            foreach (var routine in routines.ToArray())
            {
                if (!routine.body || !routine.body.gameObject.activeInHierarchy) routine.finished = true;
                if (!routine.finished) routine.Step();
            }
            routines.RemoveAll(routine => routine.finished);
        }

        internal static void Destroy(Object target)
        {
            if (!target) return;
            if (running) doomed.Add(target);
            else DestroyNow(target);
        }

        internal static void DestroyNow(Object target)
        {
            if (!target) return;
            if (target is GameObject thing)
            {
                foreach (var child in thing.transform.children.ToArray()) DestroyNow(child.gameObject);
                foreach (var part in thing.parts.ToArray()) Remove(part);
                thing.transform.SetParent(null, false);
            }
            else if (target is Component one)
            {
                Remove(one);
                one.gameObject.parts.Remove(one);
            }
            else if (target.made) --Object.Made;
            target.destroyed = true;
        }

        static void Remove(Component part)
        {
            if (part is AudioSource source) sources.Remove(source);
            if (part is BoxCollider box) Boxes.Remove(box);
            var script = part is MonoBehaviour body ? scripts.Find(s => ReferenceEquals(s.body, body)) : null;
            if (script != null)
            {
                scripts.Remove(script);
                if (script.on) Call(script.body, "OnDisable");
                if (script.awake) Call(script.body, "OnDestroy");
            }
            part.destroyed = true;
        }

        // One frame: input, Update, sound, LateUpdate, interface and the objects destroyed on the way.
        public static void Frame(float seconds)
        {
            running = true;
            ++Time.frameCount;
            Time.unscaledDeltaTime = seconds;
            Time.unscaledTime += seconds;
            Time.deltaTime = Math.Min(seconds, 1f / 3f) * Time.timeScale;
            Time.time += Time.deltaTime;
            try
            {
                var all = scripts.ToArray();
                foreach (var script in all)
                    if (script.on && !script.started)
                    {
                        script.started = true;
                        Call(script.body, "Start");
                    }
                for (steady += Time.deltaTime; steady >= Time.fixedDeltaTime; steady -= Time.fixedDeltaTime)
                    foreach (var script in all) if (script.on && script.started) Call(script.body, script.steady);
                foreach (var script in all) if (script.on && script.started) Call(script.body, script.update);
                Routines();
                foreach (var source in sources) source.Advance(seconds);
                all = scripts.ToArray();
                foreach (var script in all) if (script.on && script.started) Call(script.body, script.late);
                Interface(all, EventType.Layout);
                if (Input.mouse.Contains(0)) Interface(all, EventType.MouseDown);
                if (Input.mouse.Contains(0)) Interface(all, EventType.MouseUp);
                Interface(all, EventType.Repaint);
            }
            finally { running = false; }
            foreach (var target in doomed.ToArray()) DestroyNow(target);
            doomed.Clear();
            Input.Next();
        }

        static void Interface(Script[] all, EventType type)
        {
            foreach (var script in all)
            {
                if (!script.on || !script.started || script.gui == null) continue;
                GUI.Begin(type);
                Call(script.body, script.gui);
                GUI.End();
            }
        }
    }
}
