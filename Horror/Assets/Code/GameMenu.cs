using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // Main menu, passengers, options and pause, laid out like the button panel of the lift.
    // The real lift rides in the background. LiftStation carries out the chosen action and puts
    // the guest from the passenger page into the lift.
    sealed class GameMenu
    {
        public enum Action { None, Start, Resume, Title, Quit }
        enum Page { Main, Pause, Options, Controls, Guests }
        enum Kind { Button, Slider, Switch, Guest }

        sealed class Row
        {
            public Kind kind;
            public string label;
            public System.Func<string> note;
            public int digit;               // number on the round button
            public PassengerProfile guest;
            public System.Action pressed;
            public System.Func<float> read; // 0..1
            public System.Action<float> write;
            public System.Func<string> value;
            public Rect area;
            public float lit;               // 0..1, follows the selection
        }

        const float Height = Ui.Height, Left = 118f, PanelTop = 372f, PanelWidth = 770f, PanelHeight = 610f;
        // More guests than this are divided into pages.
        const int GuestsPerPage = 3;
        const float GuestStep = 102f;
        const float ShutTime = .20f, OpenTime = .34f, FadeOut = .55f, FadeIn = 1.2f, RefusalTime = 3.2f;
        // Middle of every letter in Tytul.png as a part of its width. Modele/Korytarze/menu.py prints these numbers.
        static readonly float[] Letters = { .1244f, .2487f, .3502f, .4325f, .5535f, .6923f, .7910f, .8795f };
        const float LetterCell = .2343f, TitleMargin = .088f;
        const int WeakLetter = 5;
        const string Title = "ZMIENNIK";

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
        readonly ShiftSheet sheet = new ShiftSheet();
        NightShift shift;
        NightLog log;
        Texture2D title, titleLight, door;
        bool prepared;
        Page page = Page.Main, next = Page.Main;
        Action pending;
        int selected, opener, dragged = -1;
        float opened, shut = -1f, fade, fadeTarget, refused = -9f;
        PassengerProfile chosen = PassengerRoster.Sorted[0];
        bool paused, previousAudio;
        float previousScale = 1f;
        Vector2 pointer;

        public bool Open { get; private set; }
        // True for the main menu, false for a pause during the shift.
        public bool Front { get; private set; }
        public bool Fading => fade > 0f;
        // Who should stand in the lift behind the page. Nobody outside the passenger page.
        public PassengerProfile Guest => Open && Front && next == Page.Guests ? chosen : null;
        // Darkness over the lift while the guests change, and the words of the one who stands there.
        public float Shade { private get; set; }
        public string Speech { private get; set; }
        // The middle of the free space next to the panel, as a part of the window.
        public static float StageCentre => .5f * (Left + PanelWidth + Ui.Width) / Ui.Width;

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
                Button(4, "Rozpocznij zmianę", () => Cast.Summary, () => Leave(Action.Start)),
                Button(3, "Pasażerowie", "Poznaj gości i zdecyduj, kto dziś jeździ", () => Turn(Page.Guests)),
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
                Slider("Wielkość napisów", () => Mathf.InverseLerp(GameSettings.MinSubtitles, GameSettings.MaxSubtitles, GameSettings.Subtitles),
                    v => GameSettings.SetSubtitles(Mathf.Lerp(GameSettings.MinSubtitles, GameSettings.MaxSubtitles, v)), () => Percent(GameSettings.Subtitles)),
                Slider("Czułość myszy", () => Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.Sensitivity),
                    v => GameSettings.SetSensitivity(Mathf.Lerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, v)), () => Percent(GameSettings.Sensitivity)),
                Slider("Jasność", () => Mathf.InverseLerp(GameSettings.MinBrightness, GameSettings.MaxBrightness, GameSettings.Brightness),
                    v => GameSettings.SetBrightness(eyes, Mathf.Lerp(GameSettings.MinBrightness, GameSettings.MaxBrightness, v)), () => Percent(GameSettings.Brightness)),
                Switch("Karta kursu", "Pasażer, cel i wezwania w rogu ekranu", () => GameSettings.RideCard, GameSettings.SetRideCard),
                Switch("Pełny ekran", null, () => GameSettings.Fullscreen, v => GameSettings.Fullscreen = v),
                Switch("Limit 60 klatek", "Karta graficzna pracuje lżej i ciszej", () => GameSettings.LimitFrames, GameSettings.SetLimitFrames),
                Switch("Ogranicz migotanie", "Powolne zmiany światła zamiast błysków", () => GameSettings.CalmFlicker, GameSettings.SetCalmFlicker),
                Back()
            };
            pages[Page.Controls] = new List<Row> { Back() };
            var guests = new List<Row>();
            foreach (var guest in PassengerRoster.Sorted)
                guests.Add(new Row
                {
                    kind = Kind.Guest, guest = guest, digit = guest.Home, label = guest.Name,
                    note = () => $"Pokój {guest.Room}, piętro {guest.Home}",
                    read = () => Cast.Rides(guest.Id) ? 1f : 0f, write = v => Invite(guest, v > .5f),
                    value = () => Cast.Rides(guest.Id) ? "dziś jeździ" : "w pokoju"
                });
            guests.Add(Back());
            pages[Page.Guests] = guests;
        }

        void Invite(PassengerProfile guest, bool rides)
        {
            bool done = Cast.Set(guest.Id, rides);
            refused = done ? -9f : Time.unscaledTime;
            Play(done ? click : latch, .6f);
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";

        static Row Button(int digit, string label, string note, System.Action pressed) =>
            Button(digit, label, note == null ? (System.Func<string>)null : () => note, pressed);

        static Row Button(int digit, string label, System.Func<string> note, System.Action pressed) =>
            new Row { kind = Kind.Button, digit = digit, label = label, note = note, pressed = pressed };

        Row Back() => Button(0, "Wróć", (string)null, Return);

        static Row Slider(string label, System.Func<float> read, System.Action<float> write, System.Func<string> value) =>
            new Row { kind = Kind.Slider, label = label, read = read, write = write, value = value };

        static Row Switch(string label, string note, System.Func<bool> read, System.Action<bool> write) =>
            new Row
            {
                kind = Kind.Switch, label = label, note = note == null ? (System.Func<string>)null : () => note, read = () => read() ? 1f : 0f,
                write = v => write(v > .5f), value = () => read() ? "tak" : "nie"
            };

        // ---- opening and closing ------------------------------------------------
        public void OpenFront()
        {
            Restore();
            Open = Front = true;
            Show(Page.Main);
        }

        public void OpenPause(NightShift shift, NightLog log)
        {
            this.shift = shift;
            this.log = log;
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
            shift = null;
            Shade = 0f;
            Speech = null;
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
        void Layout()
        {
            var rows = pages[page];
            bool main = page == Page.Main || page == Page.Pause;
            float step = main ? 118f : page == Page.Guests ? GuestStep : 62f, y = main ? 12f : 0f;
            for (int i = 0; i < rows.Count; ++i)
            {
                // A guest from another page has no place on the panel.
                if (rows[i].guest != null && i / GuestsPerPage != GuestPage)
                {
                    rows[i].area = default;
                    continue;
                }
                // The way back is always in the same place.
                bool back = !main && rows[i].kind == Kind.Button;
                rows[i].area = new Rect(0f, back ? PanelHeight - 108f : y, PanelWidth, back ? 90f : step - 8f);
                y += step;
            }
        }

        int GuestPage => Mathf.Max(0, pages[Page.Guests].FindIndex(r => r.guest == chosen)) / GuestsPerPage;

        void Choose(PassengerProfile guest)
        {
            if (guest == null || guest == chosen) return;
            chosen = guest;
            Layout();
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
                    selected = page == Page.Main || page == Page.Pause ? opener :
                        Mathf.Max(0, pages[page].FindIndex(r => r.guest != null && r.guest == chosen));
                    Layout();
                }
                if (t >= ShutTime + OpenTime) shut = -1f;
                return Action.None;
            }

            var rows = pages[page];
            Vector2 mouse = Input.mousePosition;
            float scale = Ui.Scale;
            var point = new Vector2(mouse.x / scale - Left, (Screen.height - mouse.y) / scale - PanelTop);
            int over = rows.FindIndex(r => r.area.Contains(point));
            int before = selected;
            if (mouse != pointer && over >= 0) selected = over;
            pointer = mouse;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) selected = (selected + rows.Count - 1) % rows.Count;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) selected = (selected + 1) % rows.Count;
            if (selected != before && dragged < 0) Play(latch, .10f);
            Choose(rows[selected].guest);
            for (int i = 0; i < rows.Count; ++i)
                rows[i].lit = Mathf.MoveTowards(rows[i].lit, i == selected ? 1f : 0f, dt / (i == selected ? .10f : .28f));

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Play(click, .5f);
                if (page != Page.Main && page != Page.Pause) Return();
                else if (!Front) pending = Action.Resume;
                return Action.None;
            }

            var row = rows[selected];
            float side = (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1f : 0f) -
                         (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? 1f : 0f);
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
            bool down = Input.GetMouseButtonDown(0) && over == selected;
            // Neighbours from one floor share a number. Every press calls the next of them.
            for (int k = 1; k <= rows.Count; ++k)
            {
                int i = (selected + k) % rows.Count;
                if (rows[i].kind != Kind.Button && rows[i].kind != Kind.Guest) continue;
                if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + rows[i].digit)) && !Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + rows[i].digit))) continue;
                selected = i;
                row = rows[i];
                // The number of a guest only calls him to the lift.
                if (row.guest != null) Choose(row.guest);
                else enter = true;
                break;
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
            else if (row.kind == Kind.Guest)
            {
                bool rides = side != 0f ? side > 0f : row.read() < .5f;
                if ((enter || down || side != 0f) && rides != row.read() > .5f) row.write(rides ? 1f : 0f);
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
            prepared = true;
            title = Resources.Load<Texture2D>("Menu/Tytul");
            titleLight = Resources.Load<Texture2D>("Menu/Tytul_Swiatlo");
            door = Resources.Load<Texture2D>("Menu/Skrzydlo");
        }

        string Heading => page == Page.Guests ? "Pasażerowie nocnej zmiany" : page == Page.Options ? "Opcje" :
            page == Page.Controls ? "Sterowanie" : Front ? "Hotel Polonez, nocna zmiana" : "Pauza";

        string Hint => page == Page.Guests ? "Strzałki wybierają gościa, Enter wpuszcza go do windy albo zostawia w pokoju" :
            "Strzałki lub mysz wybierają, Enter zatwierdza";

        public void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!prepared) Prepare();
            var color = GUI.color;
            int depth = GUI.depth;
            GUI.depth = -50;
            Ui.Space();
            var window = new Rect(0f, 0f, Ui.Width, Height);
            if (Open)
            {
                float age = Time.unscaledTime - opened;
                if (Shade > 0f) Ui.Fill(window, new Color(0f, 0f, 0f, Shade));
                Ui.Fill(window, new Color(0f, 0f, 0f, Front ? .16f : .46f * Ui.Ease(age / .25f)));
                // The passenger page has more to read, so its darkness reaches further.
                Ui.Fill(new Rect(0f, 0f, Mathf.Min(Ui.Width, page == Page.Guests ? 1420f : 1240f), Height), Ui.Fade(Ui.Night, .95f * Ui.Ease(age / .4f)), Ui.Veil);
                if (!Front) sheet.Draw(shift, log, StageCentre * Ui.Width, Ui.Width - Left - PanelWidth, age);
                if (page == Page.Guests && Shade < .1f) DrawSpeech();
                DrawTitle(age);
                DrawPanel(age);
                bool sorry = page == Page.Guests && Time.unscaledTime - refused < RefusalTime;
                Ui.Write(new Rect(Left, 1000f, 1100f, 40f), sorry ? "Ktoś musi dziś jeździć. Najpierw wpuść inną osobę." : Hint, 21,
                    Ui.Fade(sorry ? Ui.Alarm : Ui.Muted, sorry ? 1f : .75f * Ui.Ease((age - .9f) / .5f)));
            }
            if (fade > 0f) Ui.Fill(window, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, fade)));
            GUI.color = color;
            GUI.depth = depth;
        }

        void DrawSpeech()
        {
            if (string.IsNullOrEmpty(Speech)) return;
            float centre = StageCentre * Ui.Width, width = Ui.Width - Left - PanelWidth;
            Ui.Fill(new Rect(centre - .5f * width, 884f, width, 86f), Ui.Fade(Ui.Night, .72f), Ui.Band);
            Ui.Write(new Rect(centre - .5f * width, 888f, width, 30f), chosen.Name, 20, Ui.Gold, TextAnchor.MiddleCenter);
            Ui.Write(new Rect(centre - .5f * width, 916f, width, 44f), $"„{Speech}”", 29, Ui.Ink, TextAnchor.MiddleCenter);
        }

        // Every letter is a lamp. They start one by one and one of them never quite works.
        static float Lamp(int letter, float age)
        {
            float t = age - .15f - .11f * letter;
            if (t < 0f) return 0f;
            if (GameSettings.CalmFlicker) return Ui.Ease(t / .8f);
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
                Ui.Fill(new Rect(x, top, width, height), new Color(1f, 1f, 1f, Ui.Ease(age / .3f)), title);
                // Eight letters with their own glow, four in a row.
                for (int i = 0; i < Title.Length; ++i)
                    Ui.Part(new Rect(x + Letters[i] * width - .5f * cell, top + .5f * (height - cell), cell, cell),
                        titleLight, new Rect(i % 4 * .25f, i < 4 ? .5f : 0f, .25f, .5f), Lamp(i, age));
            }
            else Ui.Write(new Rect(Left, top, width, height), Title, 130, Ui.Gold);
            float line = Ui.Ease((age - .5f) / .7f);
            Ui.Fill(new Rect(Left, 292f, 640f * line, 2f), Ui.Fade(Ui.Brass, .9f));
            Ui.Write(new Rect(Left, 302f, 640f, 40f), Heading, 27, Ui.Fade(Ui.Muted, line));
        }

        void DrawPanel(float age)
        {
            GUI.BeginGroup(Ui.Px(new Rect(Left, PanelTop, PanelWidth, PanelHeight)));
            var rows = pages[page];
            if (page == Page.Controls) DrawKeys();
            if (page == Page.Guests) DrawGuest(chosen);
            for (int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].area.height <= 0f) continue;
                float enter = shut >= 0f || page != Page.Main && page != Page.Pause ? 1f : Ui.Ease((age - .35f - .09f * i) / .45f);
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
                Ui.Part(left, door, new Rect(0f, 0f, 1f, 1f), tint);
                Ui.Part(right, door, new Rect(1f, 0f, -1f, 1f), tint);
            }
            else
            {
                Ui.Fill(left, new Color(.22f, .17f, .13f));
                Ui.Fill(right, new Color(.22f, .17f, .13f));
            }
            Ui.Fill(new Rect(left.xMax - 4f, 0f, 4f, PanelHeight), new Color(.03f, .025f, .02f));
            Ui.Fill(new Rect(right.x, 0f, 4f, PanelHeight), new Color(.03f, .025f, .02f));
        }

        void DrawRow(Row row, float enter)
        {
            if (enter <= 0f) return;
            float slide = (1f - enter) * -70f;
            var a = row.area;
            var ink = Ui.Fade(Color.Lerp(Ui.Ink, Ui.Gold, row.lit), enter);
            string note = row.note?.Invoke();
            // Light from the chosen button on the wall behind it.
            Ui.Fill(new Rect(a.x + slide, a.y, a.width * .9f, a.height), new Color(1f, .62f, .25f, .12f * row.lit * enter), Ui.Veil);
            if (row.kind == Kind.Button || row.kind == Kind.Guest)
            {
                bool guest = row.kind == Kind.Guest;
                float size = a.height * (guest ? .92f : .94f), x = a.x + slide + (guest ? 9f : 4f), y = a.y + (a.height - size) * .5f;
                Ui.Button(new Rect(x, y, size, size), row.digit, row.lit, enter);
                float left = x + size + 26f + 10f * row.lit;
                Ui.Write(new Rect(left, a.y + (note != null ? -10f : 0f), 600f, a.height), row.label, guest ? 37 : 40, ink);
                if (note != null) Ui.Write(new Rect(left + 1f, a.y + a.height * .5f + (guest ? 8f : 10f), 600f, 30f), note, 20, Ui.Fade(Ui.Muted, enter * (.55f + .45f * row.lit)));
                if (guest)
                {
                    float on = row.read();
                    DrawToggle(new Rect(a.xMax - 252f, a.center.y - 17f, 78f, 34f), on, row.lit);
                    Ui.Write(new Rect(a.xMax - 156f, a.y, 156f, a.height), row.value(), 25, Color.Lerp(Ui.Fade(Ui.Muted, .8f), Ui.Gold, on));
                }
                return;
            }

            Ui.Write(new Rect(a.x + 12f, a.y + (note != null ? -11f : 0f), 330f, a.height), row.label, 30, ink);
            if (note != null) Ui.Write(new Rect(a.x + 13f, a.y + a.height * .5f + 6f, 520f, 24f), note, 17, Ui.Fade(Ui.Muted, .75f));
            var track = Track(a);
            float value = row.read();
            if (row.kind == Kind.Switch) DrawToggle(new Rect(track.xMax - 78f, track.center.y - 17f, 78f, 34f), value, row.lit);
            else
            {
                Ui.Fill(new Rect(track.x - 2f, track.y - 2f, track.width + 4f, track.height + 4f), new Color(.05f, .04f, .035f, .95f));
                Ui.Fill(track, new Color(.20f, .16f, .13f));
                Ui.Fill(new Rect(track.x, track.y, track.width * value, track.height), Color.Lerp(Ui.Brass, Ui.Gold, row.lit));
                Ui.Fill(new Rect(track.x + track.width * value - 7f, track.center.y - 17f, 14f, 34f), Color.Lerp(new Color(.80f, .62f, .36f), new Color(1f, .86f, .56f), row.lit));
            }
            Ui.Write(new Rect(track.xMax + 22f, a.y, 100f, a.height), row.value(), 26, Ui.Fade(Ui.Muted, .6f + .4f * row.lit));
        }

        // A small toggle with a brass knob.
        static void DrawToggle(Rect box, float value, float lit)
        {
            Ui.Fill(box, new Color(.05f, .04f, .035f, .95f));
            Ui.Fill(new Rect(box.x + 2f, box.y + 2f, box.width - 4f, box.height - 4f), Color.Lerp(new Color(.16f, .13f, .11f), new Color(.62f, .38f, .13f), value));
            Ui.Fill(new Rect(box.x + 5f + 38f * value, box.y + 5f, 30f, 24f), Color.Lerp(Ui.Brass, Ui.Gold, lit));
        }

        // What the operator knows about the guest who stands in the lift.
        void DrawGuest(PassengerProfile guest)
        {
            int count = PassengerRoster.Sorted.Count;
            if (count > GuestsPerPage)
                Ui.Write(new Rect(PanelWidth - 330f, PanelHeight - 108f, 310f, 90f), $"Strona {GuestPage + 1} z {(count + GuestsPerPage - 1) / GuestsPerPage}", 22, Ui.Muted, TextAnchor.MiddleRight);
            float y = GuestStep * Mathf.Min(GuestsPerPage, count);
            Ui.Fill(new Rect(12f, y, PanelWidth - 40f, 1f), Ui.Fade(Ui.Brass, .45f));
            y = Fact(y + 13f, "W kabinie", guest.Habit);
            y = Fact(y, "Trasy", guest.Routine);
            Fact(y, "Tej nocy", Cast.Tonight(guest));
        }

        static float Fact(float y, string name, string line)
        {
            const float left = 138f, width = PanelWidth - left - 16f;
            float height = Ui.Tall(line, 21, width);
            Ui.Write(new Rect(13f, y, left, 28f), name, 20, Ui.Gold, TextAnchor.UpperLeft);
            Ui.Write(new Rect(left, y - 1f, width, height), line, 21, Ui.Ink, TextAnchor.UpperLeft, true);
            return y + height + 6f;
        }

        void DrawKeys()
        {
            for (int i = 0; i < Keys.GetLength(0); ++i)
            {
                float y = 53f * i;
                Ui.Write(new Rect(12f, y, 230f, 48f), Keys[i, 0], 25, Ui.Gold);
                Ui.Write(new Rect(256f, y, 520f, 48f), Keys[i, 1], 25, Ui.Ink);
                Ui.Fill(new Rect(12f, y + 50f, PanelWidth - 40f, 1f), Ui.Fade(Ui.Brass, .35f));
            }
        }

        public void Dispose()
        {
            Restore();
            if (speaker) Object.Destroy(speaker);
        }
    }
}
