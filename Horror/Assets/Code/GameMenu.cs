using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // Main menu, options and pause, laid out like the button panel of the lift.
    // The real lift rides in the background. LiftStation carries out the chosen action.
    sealed class GameMenu
    {
        public enum Action { None, Start, Resume, Title, Quit }
        enum Page { Main, Pause, Options, Controls }
        enum Kind { Button, Slider, Switch }

        sealed class Row
        {
            public Kind kind;
            public string label, note;
            public int digit;               // number on the round button
            public System.Action pressed;
            public System.Func<float> read; // 0..1
            public System.Action<float> write;
            public System.Func<string> value;
            public Rect area;
            public float lit;               // 0..1, follows the selection
        }

        const float Height = 1080f, Left = 118f, PanelTop = 372f, PanelWidth = 770f, PanelHeight = 610f;
        const float ShutTime = .20f, OpenTime = .34f, FadeOut = .55f, FadeIn = 1.2f;
        // Middle of every letter in Tytul.png as a part of its width. Modele/Korytarze/menu.py prints these numbers.
        static readonly float[] Letters = { .1244f, .2487f, .3502f, .4325f, .5535f, .6923f, .7910f, .8795f };
        const float LetterCell = .2343f, TitleMargin = .088f;
        const int WeakLetter = 5;
        const string Title = "ZMIENNIK";

        static readonly Color Ink = new Color(.93f, .88f, .77f), Gold = new Color(1f, .77f, .42f),
            Muted = new Color(.72f, .66f, .56f), Brass = new Color(.72f, .53f, .28f);
        static readonly string[,] Keys =
        {
            { "Lewy przycisk", "naciśnij piętro, podejdź do lustra" }, { "Prawy przycisk", "przytrzymaj i rozejrzyj się" },
            { "0 – 7", "piętra z klawiatury" }, { "F", "lustro i z powrotem" }, { "R", "spójrz na drzwi" },
            { "G", "księga gości" }, { "Esc", "pauza" }, { "K", "próby zdarzeń" }, { "Backspace", "powtórz próbę" }
        };

        readonly Camera eyes;
        readonly GameObject speaker;
        readonly AudioSource sound;
        readonly AudioClip click, latch;
        readonly Dictionary<Page, List<Row>> pages = new Dictionary<Page, List<Row>>();
        Texture2D title, titleLight, buttons, door, veil;
        GUIStyle text;
        Page page = Page.Main, next = Page.Main;
        Action pending;
        int selected, opener, dragged = -1;
        float opened, shut = -1f, fade, fadeTarget;
        bool paused, previousAudio;
        float previousScale = 1f;
        Vector2 pointer;

        public bool Open { get; private set; }
        // True for the main menu, false for a pause during the shift.
        public bool Front { get; private set; }
        public bool Fading => fade > 0f;

        public GameMenu(Camera eyes)
        {
            this.eyes = eyes;
            speaker = new GameObject("Dźwięki menu");
            sound = speaker.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            sound.ignoreListenerPause = true;
            click = Resources.Load<AudioClip>("Audio/button");
            latch = Resources.Load<AudioClip>("Audio/latch");

            pages[Page.Main] = new List<Row>
            {
                Button(3, "Rozpocznij zmianę", "Zaczynasz o 22:00 na parterze", () => Leave(Action.Start)),
                Button(2, "Opcje", "Dźwięk, mysz i obraz", () => Turn(Page.Options)),
                Button(1, "Sterowanie", "Co robią klawisze", () => Turn(Page.Controls)),
                Button(0, "Wyjdź", "Winda pojedzie dalej bez ciebie", () => pending = Action.Quit)
            };
            pages[Page.Pause] = new List<Row>
            {
                Button(3, "Wróć do windy", "Pasażer czeka", () => pending = Action.Resume),
                Button(2, "Opcje", "Dźwięk, mysz i obraz", () => Turn(Page.Options)),
                Button(1, "Menu główne", "Ta zmiana zacznie się od nowa", () => Leave(Action.Title)),
                Button(0, "Wyjdź z gry", "Winda pojedzie dalej bez ciebie", () => pending = Action.Quit)
            };
            pages[Page.Options] = new List<Row>
            {
                Slider("Głośność", () => GameSettings.Volume, GameSettings.SetVolume, () => Percent(GameSettings.Volume)),
                Slider("Czułość myszy", () => Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.Sensitivity),
                    v => GameSettings.SetSensitivity(Mathf.Lerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, v)), () => Percent(GameSettings.Sensitivity)),
                Slider("Jasność", () => Mathf.InverseLerp(GameSettings.MinBrightness, GameSettings.MaxBrightness, GameSettings.Brightness),
                    v => GameSettings.SetBrightness(eyes, Mathf.Lerp(GameSettings.MinBrightness, GameSettings.MaxBrightness, v)), () => Percent(GameSettings.Brightness)),
                Switch("Pełny ekran", null, () => GameSettings.Fullscreen, v => GameSettings.Fullscreen = v),
                Switch("Ogranicz migotanie", "Powolne zmiany światła zamiast błysków", () => GameSettings.CalmFlicker, GameSettings.SetCalmFlicker),
                Button(0, "Wróć", null, Return)
            };
            pages[Page.Controls] = new List<Row> { Button(0, "Wróć", null, Return) };
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";

        static Row Button(int digit, string label, string note, System.Action pressed) =>
            new Row { kind = Kind.Button, digit = digit, label = label, note = note, pressed = pressed };

        static Row Slider(string label, System.Func<float> read, System.Action<float> write, System.Func<string> value) =>
            new Row { kind = Kind.Slider, label = label, read = read, write = write, value = value };

        static Row Switch(string label, string note, System.Func<bool> read, System.Action<bool> write) =>
            new Row
            {
                kind = Kind.Switch, label = label, note = note, read = () => read() ? 1f : 0f,
                write = v => write(v > .5f), value = () => read() ? "tak" : "nie"
            };

        // ---- opening and closing ------------------------------------------------
        public void OpenFront()
        {
            Restore();
            Open = Front = true;
            Show(Page.Main);
        }

        public void OpenPause()
        {
            previousScale = Time.timeScale;
            previousAudio = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            paused = true;
            Open = true;
            Front = false;
            Show(Page.Pause);
        }

        public void Close()
        {
            Restore();
            Open = Front = false;
            dragged = -1;
            GameSettings.Save();
        }

        void Restore()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudio;
        }

        void Show(Page value)
        {
            page = next = value;
            shut = -1f;
            selected = 0;
            opened = Time.unscaledTime;
            pending = Action.None;
            fadeTarget = 0f;
            pointer = Input.mousePosition;
            Layout();
        }

        // The panel closes like the doors of the lift and opens with another page.
        void Turn(Page value)
        {
            if (page == Page.Main || page == Page.Pause) opener = selected;
            next = value;
            shut = Time.unscaledTime;
        }

        void Return() => Turn(Front ? Page.Main : Page.Pause);

        // Black first, then the action, then the picture comes back.
        void Leave(Action action)
        {
            pending = action;
            fadeTarget = 1f;
        }

        // ---- input, once per frame ----------------------------------------------
        static float Scale => Mathf.Max(.2f, Screen.height / Height);

        void Layout()
        {
            var rows = pages[page];
            bool narrow = page == Page.Options;
            float step = narrow ? 92f : 118f, y = page == Page.Controls ? PanelHeight - 118f : narrow ? 6f : 16f;
            foreach (var row in rows)
            {
                if (page == Page.Options && row.kind == Kind.Button) y = PanelHeight - 108f;
                row.area = new Rect(0f, y, PanelWidth, step - 8f);
                y += step;
            }
        }

        public Action Handle()
        {
            float dt = Time.unscaledDeltaTime;
            fade = Mathf.MoveTowards(fade, fadeTarget, dt / (fadeTarget > 0f ? FadeOut : FadeIn));
            if (!Open) return Action.None;
            if (fadeTarget > 0f) return fade >= 1f ? Take() : Action.None;
            if (pending != Action.None) return Take();

            if (shut >= 0f)
            {
                float t = Time.unscaledTime - shut;
                if (page != next && t >= ShutTime)
                {
                    page = next;
                    selected = page == Page.Main || page == Page.Pause ? opener : 0;
                    Layout();
                }
                if (t >= ShutTime + OpenTime) shut = -1f;
                return Action.None;
            }

            var rows = pages[page];
            Vector2 mouse = Input.mousePosition;
            float scale = Scale;
            var point = new Vector2(mouse.x / scale - Left, (Screen.height - mouse.y) / scale - PanelTop);
            int over = rows.FindIndex(r => r.area.Contains(point));
            int before = selected;
            if (mouse != pointer && over >= 0) selected = over;
            pointer = mouse;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) selected = (selected + rows.Count - 1) % rows.Count;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) selected = (selected + 1) % rows.Count;
            if (selected != before && dragged < 0) Play(latch, .10f);
            for (int i = 0; i < rows.Count; ++i)
                rows[i].lit = Mathf.MoveTowards(rows[i].lit, i == selected ? 1f : 0f, dt / (i == selected ? .10f : .28f));

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Play(click, .5f);
                if (page == Page.Options || page == Page.Controls) Return();
                else if (!Front) pending = Action.Resume;
                return Action.None;
            }

            var row = rows[selected];
            float side = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1f : 0f) -
                         (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? 1f : 0f);
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
            bool down = Input.GetMouseButtonDown(0) && over == selected;
            if (page == Page.Main || page == Page.Pause)
                for (int i = 0; i < rows.Count; ++i)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + rows[i].digit)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + rows[i].digit)))
                    {
                        selected = i;
                        row = rows[i];
                        enter = true;
                    }

            if (row.kind == Kind.Button)
            {
                if (enter || down)
                {
                    Play(click, .7f);
                    row.pressed();
                }
            }
            else if (row.kind == Kind.Switch)
            {
                if (enter || down || side != 0f)
                {
                    Play(click, .6f);
                    row.write(row.read() > .5f ? 0f : 1f);
                }
            }
            else
            {
                if (side != 0f) { row.write(Mathf.Clamp01(row.read() + side * .05f)); Play(latch, .12f); }
                if (down) dragged = selected;
            }
            if (dragged >= 0)
            {
                var track = Track(rows[dragged].area);
                rows[dragged].write(Mathf.Clamp01((point.x - track.x) / track.width));
                selected = dragged;
                if (!Input.GetMouseButton(0)) { dragged = -1; Play(click, .4f); }
            }
            return Action.None;
        }

        Action Take()
        {
            var action = pending;
            pending = Action.None;
            fadeTarget = 0f;
            return action;
        }

        void Play(AudioClip clip, float volume)
        {
            if (clip) sound.PlayOneShot(clip, volume);
        }

        static Rect Track(Rect row) => new Rect(row.x + 330f, row.y + row.height * .5f - 4f, 320f, 8f);

        // ---- drawing --------------------------------------------------------------
        void Prepare()
        {
            title = Resources.Load<Texture2D>("Menu/Tytul");
            titleLight = Resources.Load<Texture2D>("Menu/Tytul_Swiatlo");
            buttons = Resources.Load<Texture2D>("Menu/Przyciski");
            door = Resources.Load<Texture2D>("Menu/Skrzydlo");
            text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(), wordWrap = false };
            var font = Resources.Load<Font>("Menu/Jost");
            if (font) text.font = font;
            // Darkness that lets the lift show on the right.
            veil = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int x = 0; x < 128; ++x)
            {
                float u = x / 127f;
                veil.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, u)));
            }
            veil.Apply(false, true);
        }

        static void Fill(Rect area, Color color, Texture texture = null)
        {
            GUI.color = color;
            GUI.DrawTexture(area, texture ? texture : Texture2D.whiteTexture);
        }

        void Write(Rect area, string content, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GUI.color = Color.white;
            text.fontSize = size;
            text.alignment = anchor;
            text.normal.textColor = new Color(0f, 0f, 0f, color.a * .55f);
            GUI.Label(new Rect(area.x + 1.5f, area.y + 2f, area.width, area.height), content, text);
            text.normal.textColor = color;
            GUI.Label(area, content, text);
        }

        static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        public void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (text == null) Prepare();
            var matrix = GUI.matrix;
            var color = GUI.color;
            int depth = GUI.depth;
            GUI.depth = -50;
            float scale = Scale, width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (Open)
            {
                float age = Time.unscaledTime - opened;
                Fill(new Rect(0f, 0f, width, Height), new Color(0f, 0f, 0f, Front ? .16f : .46f * Ease(age / .25f)));
                Fill(new Rect(0f, 0f, Mathf.Min(width, 1240f), Height), new Color(.018f, .012f, .010f, .95f * Ease(age / .4f)), veil);
                DrawTitle(age);
                DrawPanel(age);
                Write(new Rect(Left, 1000f, 900f, 40f), "Strzałki lub mysz wybierają, Enter zatwierdza", 21, Fade(Muted, .75f * Ease((age - .9f) / .5f)));
            }
            if (fade > 0f) Fill(new Rect(0f, 0f, width, Height), new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));
            GUI.matrix = matrix;
            GUI.color = color;
            GUI.depth = depth;
        }

        // Every letter is a lamp. They start one by one and one of them never quite works.
        static float Lamp(int letter, float age)
        {
            float t = age - .15f - .11f * letter;
            if (t < 0f) return 0f;
            if (GameSettings.CalmFlicker) return Ease(t / .8f);
            if (t < .32f) return Mathf.PerlinNoise(letter * 7.3f, t * 34f) > .47f ? .9f : .12f;
            float hum = .94f + .06f * Mathf.PerlinNoise(letter * 3.1f, age * 5f);
            if (letter != WeakLetter) return hum;
            // Short fits every few seconds.
            float fit = Mathf.PerlinNoise(11.7f, age * .55f);
            return fit > .60f ? (Mathf.PerlinNoise(2.9f, age * 23f) > .5f ? .95f : .10f) : hum;
        }

        void DrawTitle(float age)
        {
            const float top = 92f, width = 860f, height = width * 328f / 1400f;
            if (title && titleLight)
            {
                float x = Left - TitleMargin * width, cell = LetterCell * width;
                GUI.color = new Color(1f, 1f, 1f, Ease(age / .3f));
                GUI.DrawTexture(new Rect(x, top, width, height), title);
                for (int i = 0; i < Title.Length; ++i)
                {
                    float lit = Lamp(i, age);
                    if (lit <= 0f) continue;
                    // Eight letters with their own glow, four in a row.
                    GUI.color = new Color(1f, 1f, 1f, lit);
                    GUI.DrawTextureWithTexCoords(new Rect(x + Letters[i] * width - .5f * cell, top + .5f * (height - cell), cell, cell),
                        titleLight, new Rect(i % 4 * .25f, i < 4 ? .5f : 0f, .25f, .5f));
                }
            }
            else Write(new Rect(Left, top, width, height), Title, 130, Gold);
            float line = Ease((age - .5f) / .7f);
            Fill(new Rect(Left, 292f, 640f * line, 2f), Fade(Brass, .9f));
            Write(new Rect(Left, 302f, 640f, 40f), Front ? "Hotel Polonez, nocna zmiana" : "Pauza", 27, Fade(Muted, line));
        }

        void DrawPanel(float age)
        {
            var panel = new Rect(Left, PanelTop, PanelWidth, PanelHeight);
            GUI.BeginGroup(panel);
            var rows = pages[page];
            if (page == Page.Controls) DrawKeys();
            for (int i = 0; i < rows.Count; ++i)
            {
                float enter = shut >= 0f || page != Page.Main && page != Page.Pause ? 1f : Ease((age - .35f - .09f * i) / .45f);
                DrawRow(rows[i], enter);
            }
            if (shut >= 0f)
            {
                float t = Time.unscaledTime - shut;
                float closed = t < ShutTime ? Mathf.SmoothStep(0f, 1f, t / ShutTime) : 1f - Mathf.SmoothStep(0f, 1f, (t - ShutTime) / OpenTime);
                DrawDoors(closed);
            }
            GUI.EndGroup();
        }

        void DrawDoors(float closed)
        {
            float half = PanelWidth * .5f, x = half * (1f - closed);
            var tint = new Color(.62f, .58f, .54f);
            var left = new Rect(-x, 0f, half, PanelHeight);
            var right = new Rect(half + x, 0f, half, PanelHeight);
            if (door)
            {
                GUI.color = tint;
                GUI.DrawTextureWithTexCoords(left, door, new Rect(0f, 0f, 1f, 1f));
                GUI.DrawTextureWithTexCoords(right, door, new Rect(1f, 0f, -1f, 1f));
            }
            else
            {
                Fill(left, new Color(.22f, .17f, .13f));
                Fill(right, new Color(.22f, .17f, .13f));
            }
            Fill(new Rect(left.xMax - 4f, 0f, 4f, PanelHeight), new Color(.03f, .025f, .02f));
            Fill(new Rect(right.x, 0f, 4f, PanelHeight), new Color(.03f, .025f, .02f));
        }

        void DrawRow(Row row, float enter)
        {
            if (enter <= 0f) return;
            float slide = (1f - enter) * -70f;
            var a = row.area;
            var ink = Fade(Color.Lerp(Ink, Gold, row.lit), enter);
            // Light from the chosen button on the wall behind it.
            Fill(new Rect(a.x + slide, a.y, a.width * .9f, a.height), new Color(1f, .62f, .25f, .12f * row.lit * enter), veil);
            if (row.kind == Kind.Button)
            {
                float size = a.height * .94f, x = a.x + slide + 4f, y = a.y + (a.height - size) * .5f;
                if (buttons)
                {
                    // Four buttons, dark in the upper row and lit in the lower one.
                    var cell = new Rect(row.digit * .25f, .5f, .25f, .5f);
                    GUI.color = new Color(1f, 1f, 1f, enter);
                    GUI.DrawTextureWithTexCoords(new Rect(x, y, size, size), buttons, cell);
                    cell.y = 0f;
                    GUI.color = new Color(1f, 1f, 1f, enter * row.lit);
                    GUI.DrawTextureWithTexCoords(new Rect(x, y, size, size), buttons, cell);
                }
                else Write(new Rect(x, y, size, size), row.digit.ToString(), 44, ink, TextAnchor.MiddleCenter);
                float left = x + size + 26f + 10f * row.lit;
                bool noted = row.note != null;
                Write(new Rect(left, a.y + (noted ? -10f : 0f), 600f, a.height), row.label, 40, ink);
                if (noted) Write(new Rect(left + 1f, a.y + a.height * .5f + 10f, 600f, 30f), row.note, 20, Fade(Muted, enter * (.55f + .45f * row.lit)));
                return;
            }

            Write(new Rect(a.x + 12f, a.y + (row.note != null ? -9f : 0f), 330f, a.height), row.label, 32, ink);
            if (row.note != null) Write(new Rect(a.x + 13f, a.y + a.height * .5f + 11f, 520f, 26f), row.note, 18, Fade(Muted, .75f));
            var track = Track(a);
            float value = row.read();
            if (row.kind == Kind.Switch)
            {
                // A small toggle with a brass knob.
                var box = new Rect(track.xMax - 78f, track.center.y - 17f, 78f, 34f);
                Fill(box, new Color(.05f, .04f, .035f, .95f));
                Fill(new Rect(box.x + 2f, box.y + 2f, box.width - 4f, box.height - 4f), Color.Lerp(new Color(.16f, .13f, .11f), new Color(.62f, .38f, .13f), value));
                Fill(new Rect(box.x + 5f + 38f * value, box.y + 5f, 30f, 24f), Color.Lerp(Brass, Gold, row.lit));
            }
            else
            {
                Fill(new Rect(track.x - 2f, track.y - 2f, track.width + 4f, track.height + 4f), new Color(.05f, .04f, .035f, .95f));
                Fill(track, new Color(.20f, .16f, .13f));
                Fill(new Rect(track.x, track.y, track.width * value, track.height), Color.Lerp(Brass, Gold, row.lit));
                Fill(new Rect(track.x + track.width * value - 7f, track.center.y - 17f, 14f, 34f), Color.Lerp(new Color(.80f, .62f, .36f), new Color(1f, .86f, .56f), row.lit));
            }
            Write(new Rect(track.xMax + 22f, a.y, 100f, a.height), row.value(), 26, Fade(Muted, .6f + .4f * row.lit));
        }

        void DrawKeys()
        {
            for (int i = 0; i < Keys.GetLength(0); ++i)
            {
                float y = 53f * i;
                Write(new Rect(12f, y, 230f, 48f), Keys[i, 0], 25, Gold);
                Write(new Rect(256f, y, 520f, 48f), Keys[i, 1], 25, Ink);
                Fill(new Rect(12f, y + 50f, PanelWidth - 40f, 1f), Fade(Brass, .35f));
            }
        }

        public void Dispose()
        {
            Restore();
            if (veil) Object.Destroy(veil);
            if (speaker) Object.Destroy(speaker);
        }
    }
}
