using UnityEngine;

namespace Winda
{
    // One instance per station. The live preview is independent of the draft:
    // closing K or cancelling a queued click never changes the running trial.
    sealed class SpiderLab
    {
        public const int Width = 876, Height = 688;
        public enum Action { None, Back, Resume, Menu, Preview, Test, Performance }
        enum Tab { Events, Moves, Attacks, Place, Behaviour, Sounds, Status }
        static readonly string[] Tabs = { "Zdarzenia", "Animacje", "Ataki", "Pozycja", "Zachowanie", "Dźwięki", "Diagnostyka" };
        static readonly string[] Places = { "Korytarz", "Kabina", "Ściana", "Sufit", "Lustro" };
        static readonly string[] Look =
        {
            "Patrz w głąb korytarza. Naciśnij R, by wrócić do drzwi.",
            "Naciśnij R. Przytrzymaj PPM, aby rozejrzeć się w kabinie.",
            "Przytrzymaj PPM i spójrz na ścianę korytarza.",
            "Naciśnij R, przytrzymaj PPM i spójrz w górę.",
            "Naciśnij F i obserwuj ruch w lustrze."
        };
        static readonly string[] Traits =
        {
            "Agresja", "Ciekawość", "Ostrożność", "Głód", "Pobudzenie",
            "Cierpliwość", "Zainteresowanie", "Znajomość gracza", "Pewność siebie", "Frustracja"
        };
        static readonly string[] Moves =
        {
            "Spoczynek", "Chód", "Skradanie", "Na czworakach", "Pełzanie", "Sprint",
            "Bieg na czworakach", "Krok w bok", "Wycofanie", "Wspinaczka", "Chód po suficie", "Zeskok",
            "Przeciskanie się", "Potknięcie", "Podnoszenie się", "Oddech", "Drżenie", "Zaciskanie dłoni",
            "Ruch palców", "Zmiana podparcia", "Szarpnięcie", "Nasłuchiwanie", "Prostowanie", "Skręt karku",
            "Zastygnięcie", "Kołysanie", "Węszenie", "Drapanie", "Oparcie o ścianę", "Chwyt za framugę",
            "Pazury na metalu", "Rozpychanie drzwi", "Dotyk lustra", "Uderzenie głową", "Naciśnięcie piętra", "Wychylanie się",
            "Twarz przy szybie", "Przykucnięcie", "Wypad", "Chwyt", "Pazury", "Skok na ofiarę",
            "Zwód", "Uderzenie", "Odrzut", "Pozorna śmierć", "Ukłon", "Zakrywanie oczu",
            "Wąs Mariana", "Zdjęcie", "Wskazywanie", "Kaszel", "Poprawianie marynarki", "Skinienie"
        };
        static readonly SpiderMove[] Attacks =
        {
            SpiderMove.Crouch, SpiderMove.Lunge, SpiderMove.Grab, SpiderMove.Claw, SpiderMove.Pounce,
            SpiderMove.Feint, SpiderMove.Slam, SpiderMove.Recoil, SpiderMove.Headbutt, SpiderMove.Pry,
            SpiderMove.Drop, SpiderMove.SnapNeck
        };

        // The station reads these fields without touching IMGUI. Only the sound
        // counter changes on audition, so repeated Repaints cannot replay it.
        public bool Open;
        public bool Preview { get; private set; }
        public SpiderMove Move { get; private set; }
        public int Location { get; private set; }
        public int Sound { get; private set; } = -1;
        public uint SoundId { get; private set; }
        public readonly float[] Overrides = new float[Traits.Length], Values = new float[Traits.Length];
        public SpiderDirector Director;
        public string State;
        public float Distance = -1f;
        public bool Seen;
        public string Heading { get; private set; }
        public string Hint { get; private set; }

        Tab tab;
        int test, movePage, soundPage, place;
        SpiderMove selected;
        const int PerPage = 16, PerMoves = 18;
        GUIStyle button, accent;
        static readonly Color Tile = new Color(.084f,.144f,.15f);
        static readonly Color Hot = new Color(.16f,.31f,.29f);
        static readonly Color Brass = new Color(.92f,.74f,.43f);
        static readonly Color Line = new Color(.20f,.30f,.29f);

        public SpiderLab() => ResetTraits();

        void ResetTraits()
        {
            for (int i = 0; i < Overrides.Length; ++i) Overrides[i] = -1f;
        }

        public void Begin(TestEvent id)
        {
            Open = true;
            hover = false;
            place = Location;
            selected = Move;
            if (Director?.Active == true && !Director.Preview) id = Director.Kind;
            int index = SpiderCatalog.Index(id);
            if (index >= 0 && !Preview) test = index;
        }

        public void Commit(bool preview)
        {
            Preview = preview;
            if (!preview) return;
            Move = selected;
            Location = place;
            Heading = $"Pająk / {Moves[(int)Move]}  ·  {Places[Location]}  ·  K menu";
            Hint = (Location == 4 ? "Naciśnij F, by zobaczyć ruch w lustrze." :
                Location == 3 ? "Przytrzymaj PPM i spójrz w górę." :
                Location == 2 ? "Przytrzymaj PPM i spójrz na ścianę." :
                "Poczekaj na prośbę Mariana. PPM obraca widok.") +
                "\nWybierz 0, by zakończyć podgląd.";
        }

        public bool Handle(bool moved, out TestEvent? requested)
        {
            requested = null;
            bool next = Input.GetKeyDown(KeyCode.RightArrow), prev = Input.GetKeyDown(KeyCode.LeftArrow);
            if (tab == Tab.Events)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow)) ChangeTest(-1);
                if (Input.GetKeyDown(KeyCode.DownArrow)) ChangeTest(1);
                if (prev || next) ChangePage(next ? 1 : -1);
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    requested = SpiderCatalog.Event(test);
                hover = moved;
            }
            else if (tab == Tab.Moves && (prev || next)) ChangeMoves(next ? 1 : -1);
            else if (tab == Tab.Sounds && (prev || next)) ChangeSounds(next ? 1 : -1);
            return requested.HasValue;
        }

        bool hover;
        void ChangeTest(int delta) => test = (test + delta + SpiderCatalog.Count) % SpiderCatalog.Count;
        static int Pages => (SpiderCatalog.Count + PerPage - 1) / PerPage;
        void ChangePage(int delta) => test = AdminConsole.PageIndex(test,SpiderCatalog.Count,PerPage,delta);
        static int SoundPages => (SpiderAudio.Names.Length + PerPage - 1) / PerPage;
        void ChangeSounds(int delta) => soundPage = (soundPage + delta + SoundPages) % SoundPages;
        static int MovePages => (Moves.Length + PerMoves - 1) / PerMoves;
        void ChangeMoves(int delta) => movePage = (movePage + delta + MovePages) % MovePages;

        bool Press(float x, float y, float width, float height, string label, bool active = false)
        {
            var box = new Rect(x,y,width,height);
            bool highlight = active || box.Contains(Event.current.mousePosition);
            AdminConsole.Fill(box, highlight ? Hot : Tile);
            if (active) AdminConsole.Fill(new Rect(x,y+height-2,width,2),Brass);
            GUI.Label(box,label,highlight ? accent : button);
            return GUI.Button(box,GUIContent.none,GUIStyle.none);
        }

        public Action Draw(GUIStyle large, GUIStyle text, GUIStyle small, GUIStyle caption, out TestEvent? requested)
        {
            requested = null;
            if (button == null)
            {
                button = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };
                accent = new GUIStyle(button) { fontStyle = FontStyle.Bold };
                accent.normal.textColor = Brass;
            }
            GUI.Label(new Rect(30,18,155,40),"Pająk",large);
            GUI.Label(new Rect(132,21,250,40),"NAŚLADOWCA",caption);
            if (Press(400,19,162,40,"Wszystkie próby")) return Action.Menu;
            if (Press(570,19,132,40,"Wydajność")) return Action.Performance;
            if (Press(710,19,136,40,"Wznów    [ K ]")) return Action.Resume;
            for (int i = 0; i < Tabs.Length; ++i)
                if (Press(30+117*i,79,114,42,Tabs[i],(int)tab == i)) tab = (Tab)i;
            Action action = Action.None;
            switch (tab)
            {
                case Tab.Events: action = Events(text,small,caption,out requested); break;
                case Tab.Moves: action = Motion(caption,small,false); break;
                case Tab.Attacks: action = Motion(caption,small,true); break;
                case Tab.Place: action = Position(text,small,caption); break;
                case Tab.Behaviour: Parameters(text,small,caption,false); break;
                case Tab.Sounds: Sounds(small,caption); break;
                case Tab.Status: Parameters(text,small,caption,true); break;
            }
            AdminConsole.Fill(new Rect(30,604,816,1),Line);
            GUI.Label(new Rect(32,617,650,44),"K wraca do gry. Backspace powtarza próbę w trakcie gry.",small);
            if (Press(710,620,136,40,"Wróć")) return Action.Back;
            return action;
        }

        int Pager(int page,int pages,GUIStyle caption)
        {
            if (pages <= 1) return 0;
            GUI.Label(new Rect(490,130,125,43),$"STRONA  {1+page} / {pages}",caption);
            if (Press(621,136,106,32,"‹  Wstecz")) return -1;
            return Press(733,136,113,32,"Dalej  ›") ? 1 : 0;
        }

        Action Events(GUIStyle text, GUIStyle small, GUIStyle caption, out TestEvent? requested)
        {
            requested = null;
            GUI.Label(new Rect(31,130,445,43),"Kliknij zdarzenie lub wybierz je strzałkami i Enterem.",small);
            ChangePage(Pager(test/PerPage,Pages,caption));
            int start = test / PerPage * PerPage;
            for (int slot = 0; slot < PerPage && start+slot < SpiderCatalog.Count; ++slot)
            {
                int index = start + slot;
                var id = SpiderCatalog.Event(index);
                float x = 30 + slot / 8 * 412, y = 179 + slot % 8 * 43;
                var row = new Rect(x,y,404,39);
                if (hover && row.Contains(Event.current.mousePosition)) test = index;
                AdminConsole.Fill(row,test == index ? Hot : Tile);
                if (test == index) AdminConsole.Fill(new Rect(x,y,4,39),Brass);
                GUI.Label(new Rect(x+16,y,40,39),((int)id).ToString("00"),caption);
                GUI.Label(new Rect(x+68,y,320,39),SpiderCatalog.Title(id),text);
                if (GUI.Button(row,GUIContent.none,GUIStyle.none))
                {
                    test = index;
                    requested = id;
                }
            }
            GUI.Label(new Rect(32,531,814,59),SpiderCatalog.Hint(SpiderCatalog.Event(test)),text);
            return requested.HasValue ? Action.Test : Action.None;
        }

        Action Motion(GUIStyle caption, GUIStyle small, bool attack)
        {
            if (!attack) ChangeMoves(Pager(movePage,MovePages,caption));
            int start = attack ? 0 : movePage * PerMoves;
            int count = attack ? Attacks.Length : System.Math.Min(PerMoves, Moves.Length - start);
            GUI.Label(new Rect(32,130,400,44),"WYBIERZ RUCH DO POWTARZANIA",caption);
            for (int i = 0; i < count; ++i)
            {
                var move = attack ? Attacks[i] : (SpiderMove)(i+start);
                if (Press(30 + i%3*274,182 + i/3*53,268,46,Moves[(int)move],selected == move))
                {
                    selected = move;
                    return Action.Preview;
                }
            }
            if (Press(30,530,250,45,"Pozycja   ·   " + Places[place])) tab = Tab.Place;
            GUI.Label(new Rect(305,519,535,67),Look[place]+"\nPodgląd zacznie się, gdy Marian poprosi o piętro.",small);
            return Action.None;
        }

        Action Position(GUIStyle text, GUIStyle small, GUIStyle caption)
        {
            GUI.Label(new Rect(32,143,812,36),"MIEJSCE PODGLĄDU RUCHU",caption);
            for (int i = 0; i < Places.Length; ++i)
                if (Press(30+i*165,201,156,56,Places[i],place==i)) place = i;
            GUI.Label(new Rect(32,276,804,46),Look[place],text);
            GUI.Label(new Rect(32,352,804,46),"Pozycja dotyczy podglądu animacji i ataków. Zdarzenia mają własne trasy.",small);
            if (Press(30,438,392,55,"Pokaż ruch   ·   " + Moves[(int)selected])) return Action.Preview;
            if (Press(434,438,196,55,"Wybierz animację")) tab = Tab.Moves;
            if (Press(642,438,204,55,"Wybierz atak")) tab = Tab.Attacks;
            return Action.None;
        }

        void Parameters(GUIStyle text, GUIStyle small, GUIStyle caption, bool readings)
        {
            if (readings)
            {
                GUI.Label(new Rect(32,133,385,46),"Stan   ·   " + (State ?? "Brak aktywnej próby"),text);
                GUI.Label(new Rect(429,133,185,46),Distance < 0f ? "Odległość   —" : $"Odległość   {Distance:F1} m",text);
                GUI.Label(new Rect(625,133,224,46),Seen ? "W polu widzenia" : "Poza polem widzenia",text);
            }
            else GUI.Label(new Rect(32,133,805,46),"Przesuń suwak, aby zastąpić wartość z gry. Auto przywraca zachowanie Pająka.",small);
            for (int i = 0; i < Traits.Length; ++i)
            {
                float x = 30 + i/5*414, y = 192 + i%5*61;
                bool manual = Overrides[i] >= 0f;
                float value = manual ? Overrides[i] : Values[i];
                GUI.Label(new Rect(x,y,235,26),Traits[i],text);
                GUI.Label(new Rect(x+234,y,70,26),Mathf.RoundToInt(100f * value)+"%",caption);
                if (readings)
                {
                    GUI.Label(new Rect(x+313,y,84,26),manual ? "Ręcznie" : "Auto",small);
                    AdminConsole.Fill(new Rect(x,y+31,391,6),Line);
                    AdminConsole.Fill(new Rect(x,y+31,391*Mathf.Clamp01(value),6),manual ? Brass : Hot);
                }
                else
                {
                    float next = GUI.HorizontalSlider(new Rect(x,y+32,300,18),value,0f,1f);
                    if (!Mathf.Approximately(next,value)) Overrides[i] = next;
                    if (Press(x+313,y+6,84,38,"Auto",!manual)) Overrides[i] = -1f;
                }
            }
            if (readings)
            {
                string now = Director?.Active == true && !Director.Preview
                    ? $"{(int)Director.Kind:00}  ·  {SpiderCatalog.Title(Director.Kind)}" : State ?? "Brak aktywnej próby";
                GUI.Label(new Rect(32,507,556,33),now,text);
                string history = Director == null ? "Rozpocznij zmianę, żeby zobaczyć pamięć Pająka." :
                    $"Spojrzenia w lustro  {Director.MirrorChecks}     Ucieczki  {Director.Escapes}     " +
                    "Ostatnie piętro  " + (Director.LastFloor < 0 ? "—" : Director.LastFloor.ToString());
                GUI.Label(new Rect(32,543,556,45),history,small);
                if (Press(615,526,231,42,"Zmień zachowanie")) tab = Tab.Behaviour;
            }
            else
            {
                GUI.Label(new Rect(32,516,495,65),"Ręczne ustawienia pozostają aktywne przy powtarzaniu prób. Zdarzenia wymuszone omijają losowanie.",small);
                if (Press(553,526,293,42,"Auto dla całej postaci")) ResetTraits();
            }
        }

        void Sounds(GUIStyle small, GUIStyle caption)
        {
            GUI.Label(new Rect(32,130,405,44),"ODSŁUCH NA PAUZIE",caption);
            ChangeSounds(Pager(soundPage,SoundPages,caption));
            int start = soundPage*PerPage;
            for (int i = 0; i < PerPage && start+i < SpiderAudio.Names.Length; ++i)
                if (Press(30+i/8*412,179+i%8*43,404,38,SpiderAudio.Names[start+i],Sound == start+i))
                {
                    Sound = start+i;
                    ++SoundId;
                }
            GUI.Label(new Rect(32,530,788,54),"Kliknij nazwę, aby odsłuchać efekt. Pozostałe dźwięki gry są wstrzymane.",small);
        }
    }
}
