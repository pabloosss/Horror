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
            public readonly string title, hint;
            public Entry(TestEvent id, string title, string hint)
            {
                this.id = id;
                this.title = title;
                this.hint = hint;
            }
        }

        static readonly Entry[] entries =
        {
            new Entry(TestEvent.Helena, "Pierwsze spojrzenie", "Po wejściu Heleny patrz w lustro przez 3,5 s. R przerywa przemianę. Wróć na 0."),
            new Entry(TestEvent.Knock, "Pukanie z drugiej strony", "Po zatrzymaniu naciśnij F. Gdy ucichnie pukanie, porównaj korytarz klawiszem R."),
            new Entry(TestEvent.Twins, "Dwie na raz", "F pokazuje obie postacie. E wpuszcza, Q odmawia. Po odmowie wybierz 0, potem 3."),
            new Entry(TestEvent.Remains, "Odbicie zostaje", "Wybierz 0. Po wyjściu kobiety spójrz w lustro i pojedź na dowolne inne piętro."),
            new Entry(TestEvent.Arm, "Nie ta ręka", "Gdy Helena wsiądzie, naciśnij F i obserwuj jej rękę przez 5 s. Wróć klawiszem R."),
            new Entry(TestEvent.Unblinking, "Nie mruga", "Patrz w lustro przez 3,5 s po naciśnięciu F. Naciśnij R i porównaj spojrzenia."),
            new Entry(TestEvent.Fingers, "Za dużo palców", "Naciśnij F i obserwuj dłoń. W kabinie ręka pasażera pozostaje zwyczajna."),
            new Entry(TestEvent.Watch, "Zegarek", "Naciśnij F. Gdy mężczyzna sprawdza godzinę, jego odbicie nawiązuje kontakt wzrokowy."),
            new Entry(TestEvent.BusinessRide, "Wsiadanie i wyjście", "Biznesmen prosi o czwarte piętro. Porównaj kroki przez F i R. Głos wymaga polskiej mowy w Windows."),
            new Entry(TestEvent.Passage, "Zszyty między pokojami", "Obserwuj drzwi na parterze. Po przebiegu naciśnij B, żeby sprawdzić drugi kierunek."),
            new Entry(TestEvent.Charge, "Szarża Zmiennika", "Po otwarciu drzwi patrz w głąb korytarza przez dwie sekundy."),
            new Entry(TestEvent.Spider, "Pajęczak w korytarzu", "Patrz w korytarz przez sekundę. F pokazuje pielęgniarkę. Po jej geście naciśnij R."),
            new Entry(TestEvent.Nurse, "Pielęgniarka w korytarzu", "Patrz w korytarz przez sekundę. F pokazuje pajęczaka. Po jego ruchu naciśnij R."),
            new Entry(TestEvent.Stalker, "Zmiennik podchodzi", "Dwa razy spójrz na postać, naciśnij F i po kroku R. Przy progu patrz dalej lub wybierz F."),
            new Entry(TestEvent.Porter, "Zjawa za ramieniem", "Po stuknięciach naciśnij F. Patrz dalej, aż dłoń dotknie lustra."),
            new Entry(TestEvent.Answer, "Trzy stuknięcia w taflę", "Po stuknięciach naciśnij F. Zaczekaj na powrót zjawy i odpowiedź dłonią."),
            new Entry(TestEvent.Listener, "Nasłuchujący", "Patrz w głąb korytarza. Gdy biznesmen poprosi o piętro, obserwuj głowę potwora. Wybierz 4, żeby odjechać."),
            new Entry(TestEvent.ButtonEcho, "Echo przycisków", "Gdy drzwi się uchylą, wystukaj rytm, np. 2, 2… 4. Patrz w szczelinę. Powtórz próbę i tym razem zachowaj ciszę."),
            new Entry(TestEvent.LateWatch, "Spóźniony zegarek", "Naciśnij F. Odbicie sprawdza godzinę chwilę po biznesmenie. Klawisz T powtarza gest."),
            new Entry(TestEvent.LateExit, "Jeszcze nie wysiadła", "Kiedy Helena wejdzie, wybierz 0. Obserwuj w lustrze, kiedy ruszy za nią jej odbicie."),
            new Entry(TestEvent.Uncalled, "Pusty przystanek", "Wybierz 4. Na drugim piętrze obserwuj drzwi i panel. Zaczekaj na odjazd."),
            new Entry(TestEvent.Occupied, "Ktoś tam jest", "Wybierz 4. Na drugim piętrze porównaj korytarz z lustrem. Naciśnij 4, żeby odjechać."),
            new Entry(TestEvent.None, "Nowa zwykła zmiana", "Zacznij na parterze. Pasażerowie sami wsiadają i proszą o piętro.")
        };

        static readonly Color Ink = new Color(.93f,.90f,.82f);
        static readonly Color Gold = new Color(.90f,.72f,.42f);
        static readonly Color Muted = new Color(.65f,.73f,.71f);
        static readonly Color Dark = new Color(.043f,.075f,.079f,.985f);
        const int Split = 9;
        public bool Open { get; private set; }
        float previousScale;
        bool previousAudio;
        int selected, active = -1;
        int pending = -1;
        GUIStyle large, normal, caption, instructions;
        Vector2 cursor;
        bool mouseMoved;

        public void Close()
        {
            pending = -1;
            if (!Open) return;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudio;
            Open = false;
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
                    cursor = Input.mousePosition;
                }
                return true;
            }
            if (!Open && active < 0) return false;
            if (!Open)
            {
                if (!Input.GetKeyDown(KeyCode.Backspace)) return false;
                pending = active;
            }
            else
            {
                Vector2 now = Input.mousePosition;
                mouseMoved = now != cursor;
                cursor = now;
                if (Input.GetKeyDown(KeyCode.UpArrow)) selected = (selected + entries.Length - 1) % entries.Length;
                if (Input.GetKeyDown(KeyCode.DownArrow)) selected = (selected + 1) % entries.Length;
                if (Input.GetKeyDown(KeyCode.LeftArrow) && selected >= Split) selected -= Split;
                if (Input.GetKeyDown(KeyCode.RightArrow) && selected < Split)
                    selected = Mathf.Min(selected + Split, entries.Length - 1);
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

        public void Draw()
        {
            if (!Open && active < 0) return;
            if (normal == null)
            {
                large = Text(28, Ink, true);
                normal = Text(18, Ink);
                normal.wordWrap = true;
                caption = Text(14, Gold, true);
                instructions = Text(16, Muted);
                instructions.wordWrap = true;
            }
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            const float width = 988, height = 672;
            float scale = Mathf.Min(Screen.width / (width+32), Screen.height / (height+32));
            if (Open) Fill(new Rect(0,0,Screen.width,Screen.height), new Color(0,0,0,.68f));
            var origin = Open ? new Vector3((Screen.width-width*scale)*.5f,(Screen.height-height*scale)*.5f,0)
                              : new Vector3(12,12,0);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale,scale,1));
            if (Open) DrawMenu();
            else
            {
                Fill(new Rect(0,0,465,78), new Color(.02f,.034f,.036f,.87f));
                GUI.Label(new Rect(12,3,452,23), "TEST    /    " + entries[active].title + "      ·      K  menu", caption);
                GUI.Label(new Rect(12,24,444,49), entries[active].hint, instructions);
            }
            GUI.matrix = matrix;
            GUI.depth = depth;
        }

        void DrawMenu()
        {
            Fill(new Rect(0,0,988,672), Dark);
            Fill(new Rect(0,0,988,3), Gold);
            GUI.Label(new Rect(32,19,580,40),"Konsola administratora",large);
            GUI.Label(new Rect(34,58,810,24),"PAUZA     /     Kliknij zdarzenie lub użyj strzałek i Enter. Uruchomienie testu resetuje kurs.",instructions);
            var resume = new Rect(810,24,146,40);
            Fill(resume, resume.Contains(Event.current.mousePosition) ? new Color(.25f,.31f,.30f) : new Color(.14f,.22f,.22f));
            GUI.Label(new Rect(826,24,132,40),"Wznów    [ K ]",normal);
            if (GUI.Button(resume, GUIContent.none, GUIStyle.none)) Close();
            GUI.Label(new Rect(34,96,440,24),"HELENA     /     PIĘTRO 3",caption);
            GUI.Label(new Rect(34,342,440,24),"BIZNESMEN     /     PARTER",caption);
            GUI.Label(new Rect(510,96,444,24),"KORYTARZE, LUSTRO I KURSY",caption);
            for (int i=0; i<entries.Length; ++i)
            {
                bool reset = i == entries.Length-1;
                float x = i<Split ? 32 : 508;
                float y = i<5 ? 127+41*i : i<Split ? 373+41*(i-5) : 127+30*(i-Split);
                float h = i<Split ? 37 : 27;
                Rect row = new Rect(x,y,448,h);
                if (mouseMoved && row.Contains(Event.current.mousePosition)) selected = i;
                bool focused = selected == i;
                Fill(row, focused ? new Color(.14f,.27f,.26f) : new Color(.085f,.13f,.136f));
                if (focused) Fill(new Rect(x,y,4,h), Gold);
                GUI.Label(new Rect(x+16,y,48,h),reset ? "00" : (i+1).ToString("00"),caption);
                GUI.Label(new Rect(x+59,y,366,h),entries[i].title,normal);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) pending = i;
            }
            GUI.Label(new Rect(510,567,440,30),"Backspace powtarza bieżący test.",instructions);
            Fill(new Rect(32,555,924,1),new Color(.23f,.31f,.29f));
            GUI.Label(new Rect(34,569,464,26), entries[selected].title, caption);
            GUI.Label(new Rect(34,596,912,52), entries[selected].hint, normal);
        }
    }
}
