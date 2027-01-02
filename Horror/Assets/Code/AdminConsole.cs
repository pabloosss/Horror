using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // The console pauses the current run. Only "start" replaces its clocks.
    // Unity can deliver several GUI events per frame. Consume a choice once, in Update.
    sealed class AdminConsole
    {
        // Character tabs keep both monsters next to Marian, followed by the other guests.
        const int All = 0, Lead = 1, Spiders = 2, Ceiling = 3, Others = 4;
        static string[] Names()
        {
            var names = new List<string> { "Wszyscy" };
            foreach (var guest in PassengerRoster.Sorted)
            {
                names.Add(guest.Name);
                if (names.Count == Spiders)
                {
                    names.Add("Pająk");
                    names.Add("Odnóże");
                }
            }
            return names.ToArray();
        }

        static int ActorOf(TestEvent id)
        {
            if (id == TestEvent.None) return All;
            if (SpiderDirector.Supports(id)) return Spiders;
            if (OdnozeEvent.Supports(id)) return Ceiling;
            for (int i = 1; i < PassengerRoster.Sorted.Count; ++i)
                if (PassengerRoster.Sorted[i].Test == id) return Others + i - 1;
            return Lead;
        }

        enum Category { All, Guests, Cabin, Mirror, Hall, Sound, New }
        static readonly string[] Categories = { "Wszystkie", "Goście", "Kabina", "Lustro", "Korytarz", "Dźwięk", "Nowe 75–86" };
        static readonly int[] TabWidths = { 90,78,80,78,84,80,114 };

        static Category TypeOf(TestEvent id)
        {
            if (RideScares.MirrorOnly(id) || SpiderDirector.Mirror(id) || id == TestEvent.OdnozeMirror)
                return Category.Mirror;
            if (SpiderDirector.SoundOnly(id)) return Category.Sound;
            if (RideScares.Supports(id) || id == TestEvent.OdnozePry) return Category.Cabin;
            if (OdnozeEvent.Supports(id) || id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor) return Category.Hall;
            if (!SpiderDirector.Supports(id)) return Category.Guests;
            // Group mixed encounters by where the player needs to look first.
            return id switch
            {
                TestEvent.SpiderPry or TestEvent.SpiderShoulder or TestEvent.SpiderCeiling or
                TestEvent.SpiderPanel or TestEvent.SpiderKnock or TestEvent.SpiderPassenger or
                TestEvent.SpiderThreshold or TestEvent.SpiderHide or TestEvent.SpiderEavesdrop or
                TestEvent.SpiderScars or TestEvent.SpiderInverted or TestEvent.SpiderBackwards or
                TestEvent.SpiderPull => Category.Cabin,
                _ => Category.Hall
            };
        }

        readonly struct Entry
        {
            public readonly TestEvent id;
            public readonly int actor;
            public readonly Category category;
            public bool New => id >= TestEvent.SpiderThreshold && id <= TestEvent.SpiderHunt;
            public readonly string title, hint, floor, heading, number;
            public Entry(TestEvent id, string title, string hint, string floor = null)
            {
                this.id = id;
                category = TypeOf(id);
                actor = ActorOf(id);
                number = ((int)id).ToString("00");
                this.title = title;
                heading = $"{(int)id:00} / {title}  ·  K menu  ·  Backspace powtórz";
                this.hint = hint;
                this.floor = actor == Spiders ? $"PAJĄK  ·  {Categories[(int)category]}" : floor;
            }
        }

        static Entry[] BuildEntries()
        {
            var list = new List<Entry>();
            foreach (var guest in TestPlan.Guests)
                list.Add(new Entry(guest.Test, guest.Name,
                    guest.TestHint ?? $"Poczekaj na prośbę o piętro {guest.Home}. Po pomyłce pasażer przypomni cel.",
                    guest.TestRoute ?? $"PARTER   →   {guest.Home}"));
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
                list.Add(new Entry(id, SpiderCatalog.Title(id), SpiderCatalog.Hint(id)));
            }
            const string ceiling = "ODNÓŻE  ·  2 → 0";
            list.Add(new Entry(TestEvent.OdnozeCeiling, "Pod sufitem",
                "Poczekaj przy otwartych drzwiach. Patrz na sufit\nw głębi korytarza. Wybierz 0, żeby odjechać.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeRush, "Skok do drzwi",
                "Obserwuj pazury na ścianach i szczękę przy progu.\nOdjedź na 0 po skoku albo spróbuj uciec wcześniej.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeBlind, "Martwy punkt",
                "Gdy znieruchomieje, patrz w lustro (F) przez 4 s.\nWróć do drzwi (R). Wybierz 0, żeby odjechać.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeDead, "Udaje martwego",
                "Obserwuj głowę zwisającą w korytarzu. Nie odjeżdżaj,\npóki nie drgnie. Potem wybierz 0.", ceiling));
            list.Add(new Entry(TestEvent.OdnozePry, "Za późno",
                "Gdy Marian poprosi o parter, wybierz 0.\nObserwuj szczelinę między zamykającymi się drzwiami.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeDrop, "Nie patrz w górę",
                "Zostaw drzwi otwarte. Patrz nad próg windy.\nZaczekaj na czaszkę, potem wybierz 0.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeFlee, "Fałszywy odwrót",
                "Kiedy Odnóże ucieknie, patrz dalej na korytarz.\nZaczekaj na jego powrót i wybierz 0.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeMirror, "Pasażer",
                "Wybierz 0 i od razu naciśnij F. W czasie jazdy\nobejrzyj sufit w lustrze. Wróć przez R.", ceiling));
            list.Add(new Entry(TestEvent.OdnozeWatcher, "Obserwator",
                "Trzymaj PPM i powoli rozglądaj się na boki.\nObserwuj ruch głowy. Wybierz 0, żeby odjechać.", ceiling));
            if (!TestPlan.MarianOnly)
                list.Add(new Entry(TestEvent.None, "Nowa nocna zmiana",
                    "Zacznij od parteru. Pasażerowie wracają do swoich codziennych zajęć."));
            return list.ToArray();
        }

        Entry[] entries;
        int riding = -1;
        readonly string[] names = Names();
        // Names with the number of trials, null for a character without any.
        readonly string[] actors;
        int actorCount;

        int IndexOf(TestEvent id)
        {
            for (int i = 0; i < entries.Length; ++i)
                if (entries[i].id == id) return i;
            return -1;
        }

        // Guest routes follow the menu selection. Forced scenes with Marian
        // and both monsters stay available even if Marian was not selected.
        void Refresh()
        {
            if (riding == Cast.Riding) return;
            riding = Cast.Riding;
            TestEvent? chosen = count > 0 ? entries[rows[selected]].id : (TestEvent?)null;
            TestEvent repeated = active < 0 ? TestEvent.None : entries[active].id;
            entries = BuildEntries();
            rows = new int[entries.Length];
            active = repeated == TestEvent.None ? -1 : IndexOf(repeated);
            if (active < 0) announced = false;

            actorCount = 0;
            for (int i = 0; i < actors.Length; ++i)
            {
                int total = 0;
                foreach (var e in entries) if (i == All || e.actor == i) ++total;
                actors[i] = total > 0 ? $"{names[i]}  ·  {total}" : null;
                if (total > 0) ++actorCount;
            }
            Filter(actors[actor] == null ? All : actor,category);
            if (chosen.HasValue)
            {
                int index = IndexOf(chosen.Value);
                if (index >= 0) Focus(index);
            }
        }

        static readonly Color Ink = new Color(.93f,.90f,.82f);
        static readonly Color Gold = new Color(.90f,.72f,.42f);
        static readonly Color Muted = new Color(.65f,.73f,.71f);
        static readonly Color Dark = new Color(.043f,.075f,.079f,.985f);
        const int PerPage = 12;
        const float Width = 776f, Height = 778f;
        const float PerformanceWidth = 654f, PerformanceHeight = 550f;
        // Only selected is relative to the filtered list. Active and pending
        // always index entries, so browsing never changes what Backspace replays.
        int[] rows;
        readonly bool[] enabledTypes = new bool[Categories.Length];
        int actor;
        Category category;
        int count;
        int Pages => (count + PerPage - 1) / PerPage;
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
        GUIStyle large, title, normal, caption, instructions, tab, disabledTab;
        Vector2 cursor;
        bool mouseMoved;

        public AdminConsole()
        {
            actors = new string[names.Length];
            Refresh();
        }

        void Filter(int who, Category what)
        {
            actor = who;
            category = what;
            mouseMoved = false;
            selected = count = 0;
            System.Array.Clear(enabledTypes,0,enabledTypes.Length);
            enabledTypes[0] = true;
            for (int i = 0; i < entries.Length; ++i)
            {
                var e = entries[i];
                if (who != All && e.actor != who) continue;
                enabledTypes[(int)e.category] = true;
                if (e.New) enabledTypes[(int)Category.New] = true;
                if (what == Category.All || e.category == what || what == Category.New && e.New)
                    rows[count++] = i;
            }
            // Switching actors must not strand the cursor in an empty category.
            if (count == 0 && what != Category.All) Filter(who,Category.All);
        }

        void ShowAll()
        {
            Filter(All,Category.All);
            selected = System.Math.Max(active,0);
        }

        void Focus(int index)
        {
            int row = System.Array.IndexOf(rows,index,0,count);
            if (row < 0) ShowAll();
            else selected = row;
        }

        // A shift started from the menu is not a repeated test.
        public void Default()
        {
            Refresh();
            active = TestPlan.MarianOnly ? IndexOf(TestEvent.MarianRide) : -1;
            announced = false;
            ShowAll();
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
                Focus(active);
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
                    if (Input.GetKeyDown(KeyCode.Tab))
                    {
                        int next = actor;
                        do next = (next+1) % actors.Length; while (actors[next] == null);
                        Filter(next,category);
                    }
                    if (Input.GetKeyDown(KeyCode.Space))
                    {
                        int next = (int)category;
                        do next = (next+1) % Categories.Length; while (!enabledTypes[next]);
                        Filter(actor,(Category)next);
                    }
                    if (Input.GetKeyDown(KeyCode.UpArrow)) selected = (selected + count - 1) % count;
                    if (Input.GetKeyDown(KeyCode.DownArrow)) selected = (selected + 1) % count;
                    if (Input.GetKeyDown(KeyCode.LeftArrow)) ChangePage(-1);
                    if (Input.GetKeyDown(KeyCode.RightArrow)) ChangePage(1);
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) pending = rows[selected];
                }
            }
            if (pending >= 0)
            {
                chosen = entries[pending].id;
                active = chosen == TestEvent.None ? -1 : pending;
                announced = true;
                Focus(pending);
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
                    case MarianPanel.Action.Menu: MarianOpen = false; ShowAll(); break;
                    case MarianPanel.Action.Resume: Close(); break;
                }
                if (requested.HasValue) pending = IndexOf(requested.Value);
                return;
            }
            if (!Open && Event.current.type != EventType.Repaint) return;
            if (normal == null)
            {
                large = Text(28, Ink, true);
                title = Text(25, Ink, true);
                normal = Text(18, Ink);
                normal.wordWrap = true;
                caption = Text(14, Gold, true);
                instructions = Text(16, Muted);
                instructions.wordWrap = true;
                tab = new GUIStyle(caption) { alignment = TextAnchor.MiddleCenter };
                tab.normal.textColor = Ink;
                disabledTab = new GUIStyle(tab);
                disabledTab.normal.textColor = new Color(.49f,.57f,.55f);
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
                    case SpiderLab.Action.Menu: Spider.Open = false; ShowAll(); break;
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
                Fill(new Rect(0,0,520,78), new Color(.02f,.034f,.036f,.87f));
                var entry = entries[active];
                GUI.Label(new Rect(12,3,496,23), Spider.Preview ? Spider.Heading : entry.heading, caption);
                GUI.Label(new Rect(12,24,496,49), Spider.Preview ? Spider.Hint : entry.hint, instructions);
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

        // Preserve the row when possible and clamp it on a partial final page.
        internal static int PageIndex(int index,int total,int size,int step)
        {
            int pages = (total + size - 1) / size;
            int page = (index / size + step + pages) % pages;
            return System.Math.Min(page * size + index % size,total - 1);
        }

        void ChangePage(int step)
        {
            selected = PageIndex(selected,count,PerPage,step);
            mouseMoved = false;
        }

        bool Button(float x, float y, float w, float h, string label)
        {
            var box = new Rect(x,y,w,h);
            Fill(box,box.Contains(Event.current.mousePosition) ? new Color(.22f,.33f,.31f) : new Color(.12f,.20f,.20f));
            GUI.Label(box,label,tab);
            return GUI.Button(box,GUIContent.none,GUIStyle.none);
        }

        bool FilterTab(float x,float y,float width,string label,bool active,bool enabled = true)
        {
            var box = new Rect(x,y,width,34);
            bool hover = enabled && box.Contains(Event.current.mousePosition);
            Fill(box,active || hover ? new Color(.15f,.29f,.27f) : new Color(.084f,.144f,.15f));
            if (active) Fill(new Rect(x,y+32,width,2),Gold);
            GUI.Label(box,label,enabled ? tab : disabledTab);
            return enabled && GUI.Button(box,GUIContent.none,GUIStyle.none);
        }

        void DrawMenu()
        {
            GUI.Label(new Rect(32,19,241,40),"Wszystkie próby",title);
            if (MarianPanel.Enabled && Button(276,23,132,39,"Panel Mariana")) MarianOpen = true;
            if (Button(416,23,72,39,"Pająk")) OpenSpider();
            if (Button(496,23,121,39,"Wydajność")) OpenPerformance();
            if (Button(625,23,119,39,"Wznów    [ K ]")) Close();
            GUI.Label(new Rect(32,78,70,34),"POSTAĆ",caption);
            GUI.Label(new Rect(32,119,70,34),"TYP",caption);
            float step = (Width-32-104+6) / actorCount, x = 104;
            for (int i = 0; i < actors.Length; ++i)
            {
                if (actors[i] == null) continue;
                if (FilterTab(x,78,step-6,actors[i],i == actor)) Filter(i,category);
                x += step;
            }
            x = 104;
            for (int i = 0; i < Categories.Length; ++i)
            {
                if (FilterTab(x,119,TabWidths[i],Categories[i],i == (int)category,enabledTypes[i]))
                    Filter(actor,(Category)i);
                x += TabWidths[i]+6;
            }
            int first = selected / PerPage * PerPage;
            int stop = System.Math.Min(first + PerPage,count);
            for (int i = first; i < stop; ++i)
            {
                var entry = entries[rows[i]];
                bool reset = entry.id == TestEvent.None;
                float y = 170 + 36 * (i - first);
                var row = new Rect(32,y,Width-64,33);
                if (mouseMoved && row.Contains(Event.current.mousePosition)) selected = i;
                bool focused = selected == i;
                Fill(row, focused ? new Color(.14f,.27f,.26f) :
                    reset ? new Color(.14f,.16f,.16f) : new Color(.085f,.13f,.136f));
                if (focused) Fill(new Rect(row.x,y,4,row.height), Gold);
                GUI.Label(new Rect(50,y,44,33),entry.number,caption);
                GUI.Label(new Rect(106,y,418,33),entry.title,normal);
                if (!reset) GUI.Label(new Rect(Width-222,y,188,33),entry.floor,caption);
                if (GUI.Button(row,GUIContent.none,GUIStyle.none)) pending = rows[i];
            }
            if (Pages > 1)
            {
                if (Button(32,612,150,34,"‹   Poprzednia")) ChangePage(-1);
                if (Button(594,612,150,34,"Następna   ›")) ChangePage(1);
            }
            GUI.Label(new Rect(192,612,392,34),$"WYNIKI  {count}     ·     STRONA  {1+first/PerPage} / {Pages}",tab);
            Fill(new Rect(32,658,Width-64,1),new Color(.23f,.31f,.29f));
            GUI.Label(new Rect(34,663,Width-68,64),entries[rows[selected]].hint,normal);
            GUI.Label(new Rect(34,732,Width-68,32),
                "Tab  postać   Spacja  typ   ↑↓  wybór   ←→  strona   Enter  start   Backspace  powtórz",instructions);
        }
    }
}
