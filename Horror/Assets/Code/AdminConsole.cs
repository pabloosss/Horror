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
            for (int i = 0; i < SpiderCatalog.Count; ++i)
            {
                TestEvent id = SpiderCatalog.Event(i);
                list.Add(new Entry(id, SpiderCatalog.Title(id), SpiderCatalog.Hint(id), "PAJĄK"));
            }
            if (!TestPlan.MarianOnly)
                list.Add(new Entry(TestEvent.None, "Nowa nocna zmiana",
                    "Zacznij od parteru. Pasażerowie wracają do swoich codziennych zajęć."));
            return list.ToArray();
        }

        Entry[] entries = BuildEntries();
        int riding = Cast.Riding;
        int IndexOf(TestEvent id) => System.Array.FindIndex(entries, entry => entry.id == id);

        // The list follows the choice of passengers in the menu.
        void Refresh()
        {
            if (riding == Cast.Riding) return;
            riding = Cast.Riding;
            TestEvent chosen = entries[selected].id, repeated = active < 0 ? TestEvent.None : entries[active].id;
            entries = BuildEntries();
            selected = Mathf.Max(0, IndexOf(chosen));
            active = repeated == TestEvent.None ? -1 : IndexOf(repeated);
        }
        static readonly Color Ink = new Color(.93f,.90f,.82f);
        static readonly Color Gold = new Color(.90f,.72f,.42f);
        static readonly Color Muted = new Color(.65f,.73f,.71f);
        static readonly Color Dark = new Color(.043f,.075f,.079f,.985f);
        const int PerPage = 12;
        const float Width = 720f, Height = 754f;
        const float PerformanceWidth = 654f, PerformanceHeight = 550f;
        int Pages => (entries.Length + PerPage - 1) / PerPage;
        public readonly SpiderLab Spider = new SpiderLab();
        public readonly PerformanceHUD Performance = new PerformanceHUD();
        bool performanceOpen, fromMarian, fromSpider, labFromMarian, queuedPreview;
        public bool Open { get; private set; }
        public bool MarianOpen { get; private set; }
        float previousScale;
        bool previousAudio;
        // Backspace repeats this entry. An ordinary shift also has one, but no label on the screen.
        int selected, active = -1;
        bool announced;
        int pending = -1;
        GUIStyle large, normal, caption, instructions;
        Vector2 cursor;
        bool mouseMoved;

        // A shift started from the menu is not a repeated test.
        public void Default()
        {
            Refresh();
            active = TestPlan.MarianOnly ? IndexOf(TestEvent.MarianRide) : -1;
            selected = System.Math.Max(active,0);
            announced = false;
            Spider.Commit(false);
        }

        public void Close()
        {
            pending = -1;
            queuedPreview = false;
            Spider.Open = false;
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
                    Refresh();
                    previousScale = Time.timeScale;
                    previousAudio = AudioListener.pause;
                    Time.timeScale = 0f;
                    AudioListener.pause = true;
                    Open = true;
                    MarianOpen = MarianPanel.Enabled;
                    cursor = Input.mousePosition;
                    mouseMoved = false;
                    if (Spider.Preview) OpenSpider();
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
                // Replay the committed pose and position, not an unconfirmed draft.
                chosen = entries[active].id;
                selected = active;
                return true;
            }
            else if (pending < 0)
            {
                Vector2 now = Input.mousePosition;
                mouseMoved = now != cursor;
                cursor = now;
                if (Spider.Open)
                {
                    if (Spider.Handle(mouseMoved,out var requested)) pending = IndexOf(requested.Value);
                }
                else
                {
                    if (Input.GetKeyDown(KeyCode.UpArrow)) selected = (selected + entries.Length - 1) % entries.Length;
                    if (Input.GetKeyDown(KeyCode.DownArrow)) selected = (selected + 1) % entries.Length;
                    if (Input.GetKeyDown(KeyCode.LeftArrow)) ChangePage(-1);
                    if (Input.GetKeyDown(KeyCode.RightArrow)) ChangePage(1);
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) pending = selected;
                }
            }
            if (pending >= 0)
            {
                selected = pending;
                chosen = entries[selected].id;
                active = chosen == TestEvent.None ? -1 : selected;
                announced = true;
                Spider.Commit(queuedPreview);
                Close();
            }
            return true;
        }

        internal static void Fill(Rect area, Color color)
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
                    case MarianPanel.Action.Spider: OpenSpider(); break;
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
                if (active < 0 || !announced) return;
            }
            float width = performanceOpen ? PerformanceWidth : Spider.Open ? SpiderLab.Width : Width;
            float height = performanceOpen ? PerformanceHeight : Spider.Open ? SpiderLab.Height : Height;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            float scale = Mathf.Min(Screen.width / (width+32), Screen.height / (height+32));
            if (Open) Fill(new Rect(0,0,Screen.width,Screen.height), new Color(0,0,0,.68f));
            else scale = Mathf.Min(scale, Mathf.Max(1f, Screen.height / 900f));
            var origin = Open ? new Vector3((Screen.width-width*scale)*.5f,(Screen.height-height*scale)*.5f,0)
                              : new Vector3(12,12,0);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale,scale,1));
            if (Open)
            {
                Fill(new Rect(0,0,width,height), Dark);
                Fill(new Rect(0,0,width,3), Gold);
            }
            if (performanceOpen)
            {
                if (Performance.DrawMenu(large,normal,instructions,caption))
                {
                    performanceOpen = false;
                    MarianOpen = fromMarian;
                    Spider.Open = fromSpider;
                }
            }
            else if (Spider.Open)
            {
                switch (Spider.Draw(large,normal,instructions,caption,out var requested))
                {
                    case SpiderLab.Action.Back: Spider.Open = false; MarianOpen = labFromMarian; break;
                    case SpiderLab.Action.Resume: Close(); break;
                    case SpiderLab.Action.Menu: Spider.Open = false; break;
                    case SpiderLab.Action.Performance: OpenPerformance(); break;
                    case SpiderLab.Action.Preview:
                        pending = IndexOf(SpiderCatalog.Event(0));
                        queuedPreview = true;
                        break;
                    case SpiderLab.Action.Test: pending = IndexOf(requested.Value); break;
                }
            }
            else if (Open) DrawMenu();
            else
            {
                Fill(new Rect(0,0,465,78), new Color(.02f,.034f,.036f,.87f));
                var entry = entries[active];
                GUI.Label(new Rect(12,3,452,23), Spider.Preview ? Spider.Heading : entry.heading, caption);
                GUI.Label(new Rect(12,24,444,49), Spider.Preview ? Spider.Hint : entry.hint, instructions);
            }
            GUI.matrix = matrix;
            GUI.depth = depth;
        }

        void OpenPerformance()
        {
            fromMarian = MarianOpen;
            fromSpider = Spider.Open;
            MarianOpen = Spider.Open = false;
            performanceOpen = true;
        }

        void OpenSpider()
        {
            labFromMarian = MarianOpen;
            MarianOpen = false;
            Spider.Begin(active < 0 ? TestEvent.None : entries[active].id);
        }

        void ChangePage(int step)
        {
            int page = (selected / PerPage + step + Pages) % Pages;
            selected = System.Math.Min(page * PerPage + selected % PerPage,entries.Length - 1);
            mouseMoved = false;
        }

        bool Button(float x, float y, float w, float h, string label)
        {
            var box = new Rect(x,y,w,h);
            Fill(box,box.Contains(Event.current.mousePosition) ? new Color(.22f,.33f,.31f) : new Color(.12f,.20f,.20f));
            GUI.Label(new Rect(x+14,y,w-14,h),label,caption);
            return GUI.Button(box,GUIContent.none,GUIStyle.none);
        }

        void DrawMenu()
        {
            GUI.Label(new Rect(32,19,285,40),"Wszystkie próby",large);
            if (Button(310,23,99,39,"Pająk")) OpenSpider();
            if (Button(417,23,132,39,"Wydajność")) OpenPerformance();
            if (Button(557,23,131,39,"Wznów    [ K ]")) Close();
            GUI.Label(new Rect(34,66,508,32),"Wybierz próbę myszą lub strzałkami i Enterem.",instructions);
            if (MarianPanel.Enabled && Button(557,69,131,31,"Panel Mariana")) MarianOpen = true;
            int first = selected / PerPage * PerPage;
            int stop = System.Math.Min(first + PerPage,entries.Length);
            for (int i = first; i < stop; ++i)
            {
                var entry = entries[i];
                bool reset = entry.id == TestEvent.None;
                float y = 110 + 39 * (i - first);
                var row = new Rect(32,y,Width-64,35);
                if (mouseMoved && row.Contains(Event.current.mousePosition)) selected = i;
                bool focused = selected == i;
                Fill(row, focused ? new Color(.14f,.27f,.26f) :
                    reset ? new Color(.14f,.16f,.16f) : new Color(.085f,.13f,.136f));
                if (focused) Fill(new Rect(row.x,y,4,row.height), Gold);
                GUI.Label(new Rect(50,y,44,35),entry.number,caption);
                GUI.Label(new Rect(106,y,388,35),entry.title,normal);
                if (!reset) GUI.Label(new Rect(Width-192,y,156,35),entry.floor,caption);
                if (GUI.Button(row,GUIContent.none,GUIStyle.none)) pending = i;
            }
            if (Button(32,585,150,34,"‹   Poprzednia")) ChangePage(-1);
            if (Button(538,585,150,34,"Następna   ›")) ChangePage(1);
            GUI.Label(new Rect(233,585,281,34),$"STRONA  {1+first/PerPage} / {Pages}     ·     ←  →  ZMIEŃ",caption);
            Fill(new Rect(32,634,Width-64,1),new Color(.23f,.31f,.29f));
            GUI.Label(new Rect(34,641,Width-68,60),entries[selected].hint,normal);
            GUI.Label(new Rect(34,709,Width-68,24),"Backspace zaczyna próbę od nowa.    ·    K wraca do gry.",instructions);
        }
    }
}
