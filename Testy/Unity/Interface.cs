using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        Quote = 39, Comma = 44, Minus, Period, Slash, Semicolon = 59, Equals = 61, LeftBracket = 91, Backslash, RightBracket, BackQuote = 96,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, Delete = 127,
        Keypad0 = 256, Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, KeypadEnter = 271,
        UpArrow = 273, DownArrow, RightArrow, LeftArrow, Insert, Home, End, PageUp, PageDown,
        F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12,
        KeypadPeriod = 266, KeypadDivide, KeypadMultiply, KeypadMinus, KeypadPlus,
        CapsLock = 301, RightShift = 303, LeftShift, RightControl, LeftControl, RightAlt, LeftAlt, Mouse0 = 323, Mouse1, Mouse2
    }

    public static class Input
    {
        internal static readonly HashSet<KeyCode> down = new HashSet<KeyCode>();
        internal static readonly HashSet<int> mouse = new HashSet<int>(), held = new HashSet<int>(), left = new HashSet<int>();
        public static Vector3 mousePosition;
        public static Vector2 mouseScrollDelta;
        public static bool anyKeyDown => down.Count + mouse.Count > 0;
        public static bool anyKey => anyKeyDown || held.Count > 0;
        public static bool GetKeyDown(KeyCode key) => down.Contains(key);
        public static bool GetKey(KeyCode key) => down.Contains(key);
        // A key is released in the frame in which it was pressed.
        public static bool GetKeyUp(KeyCode key) => down.Contains(key);
        public static bool GetMouseButtonUp(int button) => mouse.Contains(button) || left.Contains(button);
        public static bool GetMouseButton(int button) => held.Contains(button) || mouse.Contains(button);
        public static bool GetMouseButtonDown(int button) => mouse.Contains(button);

        // For the tests. A key or a click lasts one frame, Hold lasts until Let.
        public static void Press(KeyCode key) => down.Add(key);
        public static void Click(int button = 0) => mouse.Add(button);
        public static void Hold(int button) => held.Add(button);
        public static void Let(int button)
        {
            if (held.Remove(button)) left.Add(button);
        }
        internal static void Next()
        {
            down.Clear();
            mouse.Clear();
            left.Clear();
            mouseScrollDelta = Vector2.zero;
        }
        internal static void Clear()
        {
            Next();
            held.Clear();
            mousePosition = Vector3.zero;
        }
    }

    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextClipping { Overflow, Clip }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public enum EventType { MouseDown, MouseUp, MouseMove, MouseDrag, KeyDown, KeyUp, ScrollWheel, Repaint, Layout, Used }

    public class RectOffset
    {
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { }
    }

    public class GUIStyleState
    {
        public Color textColor;
        public Texture2D background;
    }

    public class GUIContent
    {
        public string text = "";
        public static GUIContent none = new GUIContent();
        public GUIContent() { }
        public GUIContent(string text) => this.text = text;
    }

    public class GUIStyle
    {
        public int fontSize;
        public TextAnchor alignment;
        public FontStyle fontStyle;
        public RectOffset padding, margin, border;
        public bool wordWrap, richText;
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState();
        public Font font;
        public TextClipping clipping;
        public static GUIStyle none = new GUIStyle();

        public GUIStyle() { }
        public GUIStyle(GUIStyle other)
        {
            fontSize = other.fontSize;
            alignment = other.alignment;
            fontStyle = other.fontStyle;
            wordWrap = other.wordWrap;
            font = other.font;
            clipping = other.clipping;
            normal.textColor = other.normal.textColor;
        }
        public static implicit operator GUIStyle(string name) => new GUIStyle();

        // An average letter is half as wide as it is tall.
        static float Wide(string text, int size) => .5f * size * text.Length;
        public Vector2 CalcSize(GUIContent content) => new Vector2(Wide(content.text, fontSize), 1.2f * fontSize);
        public float CalcHeight(GUIContent content, float width)
        {
            int lines = 1;
            float used = 0f;
            foreach (var word in content.text.Split(' '))
            {
                float next = Wide(word + " ", fontSize);
                if (wordWrap && used > 0f && used + next > width) { ++lines; used = 0f; }
                used += next;
            }
            return 1.2f * fontSize * lines;
        }
    }

    public class GUISkin : Object
    {
        public GUIStyle label = new GUIStyle { fontSize = 13 }, button = new GUIStyle(), box = new GUIStyle(),
            horizontalSlider = new GUIStyle(), horizontalSliderThumb = new GUIStyle();
    }

    public class Event
    {
        public static Event current = new Event();
        public EventType type = EventType.Repaint;
        public int button;
        public KeyCode keyCode;
        // The place of the mouse in the space of the matrix and the group that are in use now.
        public Vector2 mousePosition
        {
            get
            {
                var place = new Vector3(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                return (Vector2)GUI.matrix.inverse.MultiplyPoint3x4(place) - GUI.Corner;
            }
        }
        public void Use() => type = EventType.Used;
    }

    public static class GUI
    {
        public static Matrix4x4 matrix = Matrix4x4.identity;
        public static Color color = Color.white, backgroundColor = Color.white, contentColor = Color.white;
        public static int depth;
        public static bool enabled = true, changed;
        public static GUISkin skin = new GUISkin();
        static readonly Stack<Vector2> groups = new Stack<Vector2>();
        internal static Vector2 Corner => groups.Count == 0 ? Vector2.zero : groups.Peek();

        // Every text drawn in the last frame, with ordinary spaces.
        public static readonly List<string> Texts = new List<string>();

        internal static void Begin(EventType type)
        {
            Event.current.type = type;
            matrix = Matrix4x4.identity;
            color = backgroundColor = contentColor = Color.white;
            depth = 0;
            groups.Clear();
            if (type == EventType.Repaint) Texts.Clear();
        }
        internal static void End()
        {
            if (groups.Count != 0) throw new InvalidOperationException("Interfejs nie zamknął grupy GUI.");
            if (matrix != Matrix4x4.identity) throw new InvalidOperationException("Interfejs nie przywrócił GUI.matrix.");
            if (color != Color.white) throw new InvalidOperationException("Interfejs nie przywrócił GUI.color.");
        }

        static void Check(Rect area)
        {
            float sum = area.x + area.y + area.width + area.height;
            if (float.IsNaN(sum) || float.IsInfinity(sum)) throw new InvalidOperationException("Interfejs rysuje poza liczbami: " + area);
        }
        static bool Clicked(Rect area) => enabled && Event.current.type == EventType.MouseUp && area.Contains(Event.current.mousePosition);

        public static void DrawTexture(Rect area, Texture picture) => DrawTextureWithTexCoords(area, picture, new Rect(0f, 0f, 1f, 1f));
        public static void DrawTexture(Rect area, Texture picture, ScaleMode mode, bool blend = true, float aspect = 0f) => DrawTexture(area, picture);
        public static void DrawTextureWithTexCoords(Rect area, Texture picture, Rect part, bool blend = true)
        {
            Check(area);
            if (!picture) throw new InvalidOperationException("Interfejs rysuje obraz, którego nie ma.");
        }
        public static void Label(Rect area, string text, GUIStyle style)
        {
            Check(area);
            if (Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(text) && color.a > .01f && style.normal.textColor.a > .01f)
                Texts.Add(text.Replace('\u00A0', ' '));
        }
        public static void Label(Rect area, GUIContent text, GUIStyle style) => Label(area, text.text, style);
        public static void Label(Rect area, string text) => Label(area, text, skin.label);
        public static bool Button(Rect area, string text) => Button(area, text, skin.button);
        public static bool Button(Rect area, GUIContent text, GUIStyle style) => Button(area, text.text, style);
        public static bool Button(Rect area, string text, GUIStyle style)
        {
            Label(area, text, style);
            return Clicked(area);
        }
        public static bool Toggle(Rect area, bool value, string text) => Button(area, text) ? !value : value;
        public static void Box(Rect area, string text) => Label(area, text);
        public static void Box(Rect area, GUIContent text) => Label(area, text.text);
        public static string TextField(Rect area, string text) => text;
        public static float HorizontalSlider(Rect area, float value, float left, float right) => HorizontalSlider(area, value, left, right, null, null);
        public static float HorizontalSlider(Rect area, float value, float left, float right, GUIStyle slider, GUIStyle thumb)
        {
            Check(area);
            return Clicked(area) ? Mathf.Lerp(left, right, Mathf.InverseLerp(area.x, area.xMax, Event.current.mousePosition.x)) : value;
        }
        public static void BeginGroup(Rect area)
        {
            Check(area);
            groups.Push(Corner + new Vector2(area.x, area.y));
        }
        public static void EndGroup() => groups.Pop();
        public static Vector2 BeginScrollView(Rect area, Vector2 scroll, Rect inside)
        {
            BeginGroup(area);
            return scroll;
        }
        public static void EndScrollView() => EndGroup();
    }

    public static class GUIUtility
    {
        public static string systemCopyBuffer;
        public static int hotControl;
        public static void RotateAroundPivot(float angle, Vector2 pivot)
        {
            Vector3 point = GUI.matrix.MultiplyPoint3x4(pivot + GUI.Corner);
            GUI.matrix = Matrix4x4.TRS(point, Quaternion.Euler(0f, 0f, angle), Vector3.one) *
                Matrix4x4.TRS(-point, Quaternion.identity, Vector3.one) * GUI.matrix;
        }
        public static void ScaleAroundPivot(Vector2 scale, Vector2 pivot)
        {
            Vector3 point = GUI.matrix.MultiplyPoint3x4(pivot + GUI.Corner);
            GUI.matrix = Matrix4x4.TRS(point, Quaternion.identity, new Vector3(scale.x, scale.y, 1f)) *
                Matrix4x4.TRS(-point, Quaternion.identity, Vector3.one) * GUI.matrix;
        }
    }
}
