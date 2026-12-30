using UnityEngine;

namespace Winda
{
    // The console pauses the current run. Only "start" replaces its clocks.
    // Unity can deliver several GUI events per frame. Consume a choice once, in Update.
    sealed class AdminConsole
    {
        readonly struct Entry
        {
            public readonly TestEvent id;
            public readonly string title, hint, floor, heading, number;
            public Entry(TestEvent id, string title, string hint, string floor = null)
            {
                this.id = id;
                number = ((int)id).ToString("00");
                this.title = title;
                heading = $"{(int)id:00} / {title}  ·  K menu  ·  Backspace powtórz";
                this.hint = hint;
                this.floor = floor;
            }
        }

        static Entry[] BuildEntries()
        {
            var list = new System.Collections.Generic.List<Entry>();
            foreach (var guest in TestPlan.Guests)
            {
                string hint = guest.Id == GuestId.Marian
                    ? "Po prośbie poczekaj 10 s lub pomyl piętro.\nK → Przemiana → Migotanie światła"
                    : $"Poczekaj na prośbę o piętro {guest.Home}. Po pomyłce pasażer przypomni cel.";
                list.Add(new Entry(guest.Test, guest.Name, hint, guest.Id == GuestId.Marian ? "0  /  2  /  7" : $"PARTER   →   {guest.Home}"));
            }
            list.Add(new Entry(TestEvent.MirrorFlicker, "Migotanie światła",
                "Gdy Marian poprosi o piętro, naciśnij 2, a potem F.\nPodczas jazdy obserwuj jego odbicie.", "MARIAN  ·  0 → 2"));
            list.Add(new Entry(TestEvent.HauntedPaintings, "Żywe obrazy",
                "Poczekaj przy otwartych drzwiach i patrz na obrazy.\nZerkaj też w lustro, tam wiszą inne.", "KAŻDE PIĘTRO"));
            list.Add(new Entry(TestEvent.DarkCorridor, "Gasnący korytarz",
                "Poczekaj przy otwartych drzwiach i patrz w głąb.\nMożesz też uciec: wybierz piętro, gdy zgasną lampy.", "KAŻDE PIĘTRO"));
            const string ride = "MARIAN  ·  0 → 2";
            list.Add(new Entry(TestEvent.RoofSteps, "Coś na dachu",
                "Wybierz 2 i spójrz na sufit.\nSłuchaj, dokąd idą kroki.", ride));
            list.Add(new Entry(TestEvent.ExtraPassenger, "Dodatkowy pasażer",
                "Wybierz 2 i od razu naciśnij F.\nPolicz osoby w lustrze. Wróć do kabiny przez R.", ride));
            list.Add(new Entry(TestEvent.Basement, "Piętro −1",
                "Wybierz 2 i obserwuj strzałkę nad drzwiami.\nPoczekaj, aż winda sama ruszy.", ride));
            list.Add(new Entry(TestEvent.GlassBreath, "Oddech na szkle",
                "Wybierz 2 i od razu naciśnij F.\nObserwuj zaparowaną taflę.", ride));
            list.Add(new Entry(TestEvent.Blackout, "Zgasło światło",
                "Wybierz 2 i naciśnij R.\nZapamiętaj, gdzie stoi Marian.", ride));
            list.Add(new Entry(TestEvent.BehindYou, "Nie patrz za siebie",
                "Wybierz 2. Posłuchaj Mariana i śledź jego wzrok.\nGdy urwie zdanie, obróć się, trzymając PPM.", ride));
            list.Add(new Entry(TestEvent.MirrorDelay, "Usterka odbicia",
                "Po wybraniu 2 naciśnij F.\nSprawdź, kiedy odbicie powtórzy gest Mariana.", ride));
            list.Add(new Entry(TestEvent.RoguePanel, "Nieproszone piętro",
                "Wybierz 2 i obserwuj przyciski przed zamknięciem drzwi.\nWinda powinna dojechać na wybrane piętro.", ride));
            if (!TestPlan.MarianOnly)
                list.Add(new Entry(TestEvent.None, "Nowa nocna zmiana",
                    "Zacznij od parteru. Pasażerowie wracają do swoich codziennych zajęć."));
            return list.ToArray();
        }

        static readonly Entry[] entries = BuildEntries();
        static int IndexOf(TestEvent id) => System.Array.FindIndex(entries, entry => entry.id == id);
        static readonly Color Ink = new Color(.93f,.90f,.82f);
        static readonly Color Gold = new Color(.90f,.72f,.42f);
        static readonly Color Muted = new Color(.65f,.73f,.71f);
        static readonly Color Dark = new Color(.043f,.075f,.079f,.985f);
        const float Width = 654;
        static readonly float Height = 226 + 40 * entries.Length;
        const float PerformanceHeight = 550f;
        public readonly PerformanceHUD Performance = new PerformanceHUD();
        bool performanceOpen, fromMarian;
        public bool Open { get; private set; }
        public bool MarianOpen { get; private set; }
        float previousScale;
        bool previousAudio;
        static readonly int Usual = TestPlan.MarianOnly ? IndexOf(TestEvent.MarianRide) : -1;
        int selected, active = Usual;
        int pending = -1;
        GUIStyle large, normal, caption, instructions;
        Vector2 cursor;
        bool mouseMoved;

        // A shift started from the menu is not a repeated test.
        public void Default() => active = Usual;

        public void Close()
        {
            pending = -1;
            if (!Open) return;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudio;
            performanceOpen = MarianOpen = Open = false;
        }

        public bool Handle(out TestEvent? chosen)
        {
            chosen = null;
            if (Input.GetKeyDown(KeyCode.K) || (Open && Input.GetKeyDown(KeyCode.Escape)))
            {
                if (Open) Close();
                else
                {
                    previousScale = Time.timeScale;
                    previousAudio = AudioListener.pause;
                    Time.timeScale = 0f;
                    AudioListener.pause = true;
                    Open = true;
                    MarianOpen = MarianPanel.Enabled;
                    cursor = Input.mousePosition;
                }
                return true;
            }
            if (performanceOpen) return true;
            if (MarianOpen && pending < 0)
            {
                if (Input.GetKeyDown(KeyCode.F)) MarianPanel.ViewMirror = true;
                if (Input.GetKeyDown(KeyCode.R)) MarianPanel.ViewMirror = false;
                return true;
            }
            if (!Open && active < 0) return false;
            if (!Open)
            {
                if (!Input.GetKeyDown(KeyCode.Backspace)) return false;
                pending = active;
            }
            else if (pending < 0)
            {
                Vector2 now = Input.mousePosition;
                mouseMoved = now != cursor;
                cursor = now;
                if (Input.GetKeyDown(KeyCode.UpArrow)) selected = (selected + entries.Length - 1) % entries.Length;
                if (Input.GetKeyDown(KeyCode.DownArrow)) selected = (selected + 1) % entries.Length;
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) pending = selected;
            }
            if (pending >= 0)
            {
                selected = pending;
                chosen = entries[selected].id;
                active = chosen == TestEvent.None ? -1 : selected;
                Close();
            }
            return true;
        }

        static void Fill(Rect area, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static GUIStyle Text(int size, Color color, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft, fontSize = size, padding = new RectOffset(),
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = false
            };
            style.normal.textColor = color;
            return style;
        }

        public void Draw(bool canPose)
        {
            if (MarianOpen)
            {
                switch (MarianPanel.Draw(canPose, out var requested))
                {
                    case MarianPanel.Action.Performance: OpenPerformance(); break;
                    case MarianPanel.Action.Menu: MarianOpen = false; break;
                    case MarianPanel.Action.Resume: Close(); break;
                }
                if (requested.HasValue) pending = IndexOf(requested.Value);
                return;
            }
            if (!Open && Event.current.type != EventType.Repaint) return;
            if (normal == null)
            {
                large = Text(28, Ink, true);
                normal = Text(18, Ink);
                normal.wordWrap = true;
                caption = Text(14, Gold, true);
                instructions = Text(16, Muted);
                instructions.wordWrap = true;
            }
            if (!Open)
            {
                Performance.DrawOverlay(caption, instructions);
                if (active < 0) return;
            }
            float height = performanceOpen ? PerformanceHeight : Height;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            float scale = Mathf.Min(Screen.width / (Width+32), Screen.height / (height+32));
            if (Open) Fill(new Rect(0,0,Screen.width,Screen.height), new Color(0,0,0,.68f));
            else scale = Mathf.Min(scale, Mathf.Max(1f, Screen.height / 900f));
            var origin = Open ? new Vector3((Screen.width-Width*scale)*.5f,(Screen.height-height*scale)*.5f,0)
                              : new Vector3(12,12,0);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale,scale,1));
            if (performanceOpen)
            {
                Fill(new Rect(0,0,Width,height), Dark);
                Fill(new Rect(0,0,Width,3), Gold);
                if (Performance.DrawMenu(large,normal,instructions,caption))
                {
                    performanceOpen = false;
                    MarianOpen = fromMarian;
                }
            }
            else if (Open) DrawMenu();
            else
            {
                Fill(new Rect(0,0,465,78), new Color(.02f,.034f,.036f,.87f));
                var entry = entries[active];
                GUI.Label(new Rect(12,3,452,23), entry.heading, caption);
                GUI.Label(new Rect(12,24,444,49), entry.hint, instructions);
            }
            GUI.matrix = matrix;
            GUI.depth = depth;
        }

        void OpenPerformance()
        {
            fromMarian = MarianOpen;
            MarianOpen = false;
            performanceOpen = true;
        }

        void DrawMenu()
        {
            Fill(new Rect(0,0,Width,Height), Dark);
            Fill(new Rect(0,0,Width,3), Gold);
            GUI.Label(new Rect(32,19,425,40),"Wszystkie próby",large);
            GUI.Label(new Rect(34,61,Width-68,30),"Kliknij próbę lub użyj strzałek i klawisza Enter.",instructions);
            if (GUI.Button(new Rect(321,24,142,40),"Wydajność")) OpenPerformance();
            if (MarianPanel.Enabled)
            {
                var panel = new Rect(Width-178,70,146,32);
                Fill(panel, new Color(.14f,.22f,.22f));
                GUI.Label(new Rect(panel.x+9,panel.y,136,32),"Panel Mariana",caption);
                if (GUI.Button(panel,GUIContent.none,GUIStyle.none)) MarianOpen = true;
            }
            var resume = new Rect(Width-178,24,146,40);
            Fill(resume, resume.Contains(Event.current.mousePosition) ? new Color(.25f,.31f,.30f) : new Color(.14f,.22f,.22f));
            GUI.Label(new Rect(resume.x+16,24,130,40),"Wznów    [ K ]",normal);
            if (GUI.Button(resume, GUIContent.none, GUIStyle.none)) Close();
            for (int i=0; i<entries.Length; ++i)
            {
                var entry = entries[i];
                bool reset = entry.id == TestEvent.None;
                float y = 110 + 40*i;
                var row = new Rect(32,y,Width-64,36);
                if (mouseMoved && row.Contains(Event.current.mousePosition)) selected = i;
                bool focused = selected == i;
                Fill(row, focused ? new Color(.14f,.27f,.26f) :
                    reset ? new Color(.14f,.16f,.16f) : new Color(.085f,.13f,.136f));
                if (focused) Fill(new Rect(row.x,y,4,row.height), Gold);
                GUI.Label(new Rect(50,y,44,36),entry.number,caption);
                GUI.Label(new Rect(106,y,324,36),entry.title,normal);
                if (!reset) GUI.Label(new Rect(Width-176,y,134,36),entry.floor,caption);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) pending = i;
            }
            Fill(new Rect(32,Height-112,Width-64,1),new Color(.23f,.31f,.29f));
            GUI.Label(new Rect(34,Height-105,Width-68,61),entries[selected].hint,normal);
            GUI.Label(new Rect(34,Height-44,Width-68,24),"Backspace zaczyna próbę od nowa.    ·    K wraca do gry.",instructions);
        }
    }
}
