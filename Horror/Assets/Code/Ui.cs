using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // One look for the menu, the ride card, the subtitles and the guest book. Sizes are given in
    // units of the current space and become whole pixels here, so letters stay sharp in 4K too.
    static class Ui
    {
        public const float Height = 1080f;
        public static readonly Color Ink = new Color(.93f, .88f, .77f), Gold = new Color(1f, .77f, .42f),
            Muted = new Color(.72f, .66f, .56f), Brass = new Color(.72f, .53f, .28f),
            Alarm = new Color(1f, .52f, .36f), Night = new Color(.018f, .012f, .010f);
        // Ink on paper.
        public static readonly Color Pen = new Color(.13f, .17f, .33f), Print = new Color(.15f, .13f, .10f),
            Red = new Color(.48f, .16f, .12f), Paper = new Color(.98f, .95f, .84f);

        static Vector2 origin;
        static float unit = 1f;
        static GUIStyle text;
        static readonly GUIContent content = new GUIContent();
        static readonly Dictionary<string, string> bound = new Dictionary<string, string>();
        static Font plain, serif, hand;
        static Texture2D veil, corner, band, spot, arrow, buttons;

        // ---- space --------------------------------------------------------------
        public static float Scale => Mathf.Max(.2f, Screen.height / Height);
        public static float Width => Screen.width / Scale;

        // The whole window, 1080 units high.
        public static void Space() => Space(Vector2.zero, Scale);

        public static void Space(Vector2 at, float scale)
        {
            origin = at;
            unit = scale;
        }

        public static Rect Px(Rect a) => new Rect(origin.x + a.x * unit, origin.y + a.y * unit, a.width * unit, a.height * unit);

        public static Vector2 Mouse => (Event.current.mousePosition - origin) / unit;

        public static bool Click(Rect area) => GUI.Button(Px(area), GUIContent.none, GUIStyle.none);

        // Turns everything drawn until GUI.matrix gets its previous value back.
        public static Matrix4x4 Tilt(float angle, Vector2 pivot)
        {
            var before = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, origin + pivot * unit);
            return before;
        }

        // ---- numbers ------------------------------------------------------------
        public static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        // ---- text ---------------------------------------------------------------
        public static Font Serif => serif ? serif : serif = Resources.Load<Font>("Ksiega/Cormorant");
        public static Font Hand => hand ? hand : hand = Resources.Load<Font>("Ksiega/Caveat");

        static GUIStyle Style(int size, TextAnchor anchor, bool wrap, Font font)
        {
            if (!plain) plain = Resources.Load<Font>("Menu/Jost");
            if (text == null)
                text = new GUIStyle(GUI.skin.label) { padding = new RectOffset(), clipping = TextClipping.Overflow };
            text.font = font ? font : plain;
            text.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * unit));
            text.alignment = anchor;
            text.wordWrap = wrap;
            return text;
        }

        // Ink on paper, without a shadow.
        public static void Label(Rect area, string line, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft,
                                 Font font = null, bool wrap = false)
        {
            if (string.IsNullOrEmpty(line) || color.a <= 0f) return;
            var style = Style(size, anchor, wrap, font);
            if (wrap) line = Bind(line);
            var tint = GUI.color;
            GUI.color = Color.white;
            style.normal.textColor = color;
            GUI.Label(Snap(Px(area)), line, style);
            GUI.color = tint;
        }

        // Light letters over the picture of the game.
        public static void Write(Rect area, string line, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft,
                                 bool wrap = false)
        {
            Label(new Rect(area.x + 1.5f, area.y + 2f, area.width, area.height), line, size, new Color(0f, 0f, 0f, color.a * .55f), anchor, null, wrap);
            Label(area, line, size, color, anchor, null, wrap);
        }

        // A lone „z” or „w” never stays at the end of a line. It goes down with the next word.
        static string Bind(string line)
        {
            if (bound.TryGetValue(line, out var done)) return done;
            var letters = line.ToCharArray();
            for (int i = 1; i < letters.Length; ++i)
                if (letters[i] == ' ' && char.IsLetter(letters[i - 1]) && (i == 1 || letters[i - 2] == ' ' || letters[i - 2] == '\u00a0'))
                    letters[i] = '\u00a0';
            if (bound.Count > 200) bound.Clear();
            return bound[line] = new string(letters);
        }

        static Rect Snap(Rect a) => new Rect(Mathf.Round(a.x), Mathf.Round(a.y), a.width, a.height);

        public static float Measure(string line, int size, Font font = null)
        {
            content.text = line;
            return Style(size, TextAnchor.MiddleLeft, false, font).CalcSize(content).x / unit;
        }

        // Height of a paragraph broken into lines of this width.
        public static float Tall(string line, int size, float width, Font font = null)
        {
            content.text = Bind(line);
            return Style(size, TextAnchor.UpperLeft, true, font).CalcHeight(content, width * unit) / unit;
        }

        // ---- shapes -------------------------------------------------------------
        public static void Fill(Rect area, Color color, Texture texture = null)
        {
            if (color.a <= 0f) return;
            var tint = GUI.color;
            GUI.color = color;
            var a = Px(area);
            // A thin rule never disappears in a small window.
            if (a.height > 0f && a.height < 1f) a.height = 1f;
            if (a.width > 0f && a.width < 1f) a.width = 1f;
            GUI.DrawTexture(a, texture ? texture : Texture2D.whiteTexture);
            GUI.color = tint;
        }

        public static void Part(Rect area, Texture texture, Rect part, float alpha = 1f) => Part(area, texture, part, new Color(1f, 1f, 1f, alpha));

        public static void Part(Rect area, Texture texture, Rect part, Color color)
        {
            if (!texture || color.a <= 0f) return;
            var tint = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(Px(area), texture, part);
            GUI.color = tint;
        }

        // The round button of the lift with the number of a floor.
        public static void Button(Rect area, int digit, float lit, float alpha = 1f)
        {
            if (!buttons) buttons = Resources.Load<Texture2D>("Menu/Przyciski");
            if (!buttons)
            {
                Write(area, digit.ToString(), Mathf.RoundToInt(area.height * .5f), Fade(Color.Lerp(Ink, Gold, lit), alpha), TextAnchor.MiddleCenter);
                return;
            }
            // Eight buttons, dark in the upper row and lit in the lower one.
            var cell = new Rect(digit * .125f, .5f, .125f, .5f);
            Part(area, buttons, cell, alpha);
            cell.y = 0f;
            Part(area, buttons, cell, alpha * lit);
        }

        public static Texture2D Portrait(string name) => Resources.Load<Texture2D>("Ksiega/" + name);

        // A photograph with a white margin and a shadow under it.
        public static void Photo(Rect frame, Texture2D photo, float alpha = 1f)
        {
            Fill(new Rect(frame.x + 2f, frame.y + 4f, frame.width, frame.height), new Color(0f, 0f, 0f, .30f * alpha));
            Fill(frame, Fade(Paper, alpha));
            float edge = Mathf.Max(3f, frame.width * .045f);
            if (photo) Fill(new Rect(frame.x + edge, frame.y + edge, frame.width - 2f * edge, frame.height - 2f * edge), new Color(1f, 1f, 1f, alpha), photo);
        }

        // Darkness that ends softly on the right.
        public static Texture2D Veil => veil ? veil : veil = Paint(128, 1, (u, v) => 1f - Smooth(u));
        // Darkness in the lower left corner of the window.
        public static Texture2D Corner => corner ? corner : corner = Paint(64, 64, (u, v) => Smooth(1.5f * (1f - Mathf.Sqrt(u * u + v * v))));
        // A strip behind the subtitles, soft on every side.
        public static Texture2D Band => band ? band : band = Paint(128, 32, (u, v) => Smooth(4.5f * Mathf.Min(u, 1f - u)) * Smooth(.12f + 4f * Mathf.Min(v, 1f - v)));
        public static Texture2D Spot => spot ? spot : spot = Paint(32, 32, (u, v) => Smooth(1f - 2f * Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f))));
        // A triangle that points up.
        public static Texture2D Arrow => arrow ? arrow : arrow = Paint(48, 32, (u, v) => Mathf.Clamp01((.5f - Mathf.Abs(u - .5f) - .5f * v) * 40f) * Mathf.Clamp01(v * 32f));

        static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, x);

        // u runs to the right and v up, both from 0 to 1.
        static Texture2D Paint(int width, int height, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < height; ++y)
                for (int x = 0; x < width; ++x)
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha((x + .5f) / width, (y + .5f) / height)));
            texture.Apply(false, true);
            return texture;
        }

        public static void Dispose()
        {
            foreach (var texture in new[] { veil, corner, band, spot, arrow })
                if (texture) Object.Destroy(texture);
            veil = corner = band = spot = arrow = null;
            text = null;
        }

#if UNITY_EDITOR
        public static void CheckResources()
        {
            foreach (string name in new[] { "Menu/Jost", "Ksiega/Cormorant", "Ksiega/Caveat" })
                if (!Resources.Load<Font>(name)) throw new System.InvalidOperationException("Brak kroju pisma w Resources/" + name + ".");
            var sheet = Resources.Load<Texture2D>("Menu/Przyciski");
            if (!sheet || sheet.width != 4 * sheet.height)
                throw new System.InvalidOperationException("Menu/Przyciski.png powinien mieć osiem przycisków w dwóch rzędach.");
        }
#endif
    }
}
