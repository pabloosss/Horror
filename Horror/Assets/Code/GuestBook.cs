using UnityEngine;

namespace Winda
{
    // A reference book, not a second source of passenger or schedule data.
    // The operator may consult it without advancing the ride, sound or gaze.
    // The last bookmark opens the notes he has made tonight.
    sealed class GuestBook
    {
        const int W = 1140, H = 668, PerPage = 3;
        static readonly Color Rule = new Color(.28f,.22f,.13f,.40f);
        static readonly Color Shade = new Color(0,0,0,.24f);
        public bool Open { get; private set; }
        bool previousAudio, closing;
        float previousScale;
        // After the guests comes one more row, the notes.
        int selected, page, notes;
        Texture2D paper;
        Texture2D[] photos;

        public void Close()
        {
            if (!Open) return;
            Open = closing = false;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudio;
        }

        public bool Handle(NightLog log)
        {
            bool g = Input.GetKeyDown(KeyCode.G);
            if (!Open)
            {
                if (!g || Input.GetKeyDown(KeyCode.K)) return false;
                // Open at the new notes. The first line only opens the shift.
                if (log.Count < notes) notes = 0;
                if (log.Count > Mathf.Max(1, notes)) selected = PassengerRoster.Sorted.Count;
                previousScale = Time.timeScale;
                previousAudio = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = Open = true;
                return true;
            }
            // Let the console take over only after restoring the old pause state.
            if (Input.GetKeyDown(KeyCode.K)) { Close(); return false; }
            if (g || closing || Input.GetKeyDown(KeyCode.Escape)) { Close(); return true; }
            int count = PassengerRoster.Sorted.Count + 1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow))
                Choose((selected + 1) % count);
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow))
                Choose((selected + count - 1) % count);
            return true;
        }

        void Choose(int index)
        {
            selected = index;
            if (index < PassengerRoster.Sorted.Count) page = index / PerPage;
        }

        public void Dispose()
        {
            Close();
            if (paper) Object.Destroy(paper);
        }

        void Prepare()
        {
            var profiles = PassengerRoster.Sorted;
            photos = new Texture2D[profiles.Count];
            for (int i = 0; i < photos.Length; ++i) photos[i] = Ui.Portrait(profiles[i].Name);
            paper = Pages();
        }

        // A single cached spread with a shaded fold and uneven paper edges.
        static Texture2D Pages()
        {
            var texture = new Texture2D(W,H,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[W*H];
            var random = new System.Random(1994);
            var fibres = new float[W];
            for (int x = 0; x < W; ++x)
            {
                float d = Mathf.Abs(x-W*.5f);
                fibres[x] = 1f - .26f*Mathf.Exp(-d/21f) - .18f*Mathf.Exp(-d/3f)
                    + .028f*Mathf.Cos((d-215)*.009f);
            }
            for (int y = 0; y < H; ++y)
            {
                float grain = (float)random.NextDouble()*.009f;
                for (int x = 0; x < W; ++x)
                {
                    float edge = Mathf.Min(Mathf.Min(x,W-1-x), Mathf.Min(y,H-1-y));
                    float tone = fibres[x] + grain + .049f*((float)random.NextDouble()-.5f);
                    tone -= .073f*Mathf.Clamp01(1f-edge/22);
                    pixels[y*W+x] = new Color(.91f*tone,.845f*tone,.70f*tone);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        static void Head(Rect area, string line, TextAnchor anchor = TextAnchor.MiddleLeft) => Ui.Label(area,line,15,Ui.Red,anchor);

        public void Draw(NightShift shift, NightLog log)
        {
            if (paper == null) Prepare();
            int depth = GUI.depth;
            GUI.depth = -110;
            Ui.Space();
            Ui.Fill(new Rect(0,0,Ui.Width,Ui.Height), new Color(.012f,.008f,.006f,.77f));
            float scale = Mathf.Min(Screen.width/(W+94f),Screen.height/(H+130f));
            Ui.Space(new Vector2((Screen.width-W*scale)/2f, (Screen.height-(H+42)*scale)/2f), scale);
            Ui.Fill(new Rect(-16,-9,W+40,H+44),Shade);
            Ui.Fill(new Rect(-18,-16,W+36,H+40),new Color(.23f,.077f,.065f));
            Ui.Fill(new Rect(-11,-9,W+22,H+25),new Color(.61f,.42f,.24f));
            Ui.Fill(new Rect(-9,-7,W+18,H+21),new Color(.27f,.10f,.076f));
            for (int j=4;j>0;--j)
                Ui.Fill(new Rect(-j,-1,W+2*j,H+1+j*2), j%2==1 ? Rule : new Color(.76f,.67f,.50f));
            Ui.Fill(new Rect(0,0,W,H),Color.white,paper);
            Ui.Fill(new Rect(482,-12,32,89),Shade);
            Ui.Fill(new Rect(480,-14,31,86),Ui.Red);
            Ui.Fill(new Rect(484,-14,1,86),new Color(.86f,.55f,.34f,.65f));

            Head(new Rect(50,40,418,26),"RECEPCJA     /     NOCNA ZMIANA");
            Ui.Label(new Rect(48,66,460,80),"Księga gości",58,Ui.Print,TextAnchor.MiddleLeft,Ui.Serif);
            Head(new Rect(53,158,320,22),"SPIS MIESZKAŃCÓW");
            Head(new Rect(419,158,98,22),"POKÓJ",TextAnchor.MiddleRight);
            Ui.Fill(new Rect(50,185,469,2),Ui.Red);
            List(shift);
            Notebook(log);
            Head(new Rect(51,565,193,39),"GODZINA ZMIANY");
            Ui.Label(new Rect(367,553,150,58),NightShift.Clock(shift.Minute),29,Ui.Print,TextAnchor.MiddleRight);
            Ui.Fill(new Rect(50,611,469,1),Rule);
            if (selected < PassengerRoster.Sorted.Count) Profile(PassengerRoster.Sorted[selected], shift);
            else Notes(shift, log);

            Ui.Label(new Rect(0,H+33,640,40),"Wybierz osobę z listy albo użyj strzałek.",17,Ui.Paper);
            var close = new Rect(W-320,H+33,310,40);
            Ui.Fill(close, close.Contains(Ui.Mouse) ? Ui.Red : Shade);
            Ui.Label(close,"Zamknij księgę    [ G / Esc ]",17,Ui.Paper,TextAnchor.MiddleCenter);
            if (Ui.Click(close)) closing = true;
            Ui.Space();
            GUI.depth = depth;
        }

        bool Row(Rect row, int index)
        {
            bool active = index == selected;
            if (active || row.Contains(Ui.Mouse))
                Ui.Fill(row, new Color(.45f,.23f,.13f,active ? .13f : .07f));
            if (active) Ui.Fill(new Rect(row.x,row.y+1,4,row.height-2),Ui.Red);
            Ui.Fill(new Rect(row.x,row.yMax,row.width,1),Rule);
            return Ui.Click(row);
        }

        void List(NightShift shift)
        {
            var profiles = PassengerRoster.Sorted;
            int first = page * PerPage;
            for (int i=first;i<Mathf.Min(first+PerPage,profiles.Count);++i)
            {
                var guest = profiles[i];
                float y = 189 + (i-first)*101;
                if (Row(new Rect(50,y,469,99),i)) selected = i;
                float ink = shift.Drives(guest.Id) ? 1f : .5f;
                Ui.Photo(new Rect(66,y+12,60,75),photos[i],ink);
                Ui.Label(new Rect(145,y+8,302,46),guest.Name,35,Ui.Fade(Ui.Print,ink),TextAnchor.MiddleLeft,Ui.Serif);
                Ui.Label(new Rect(146,y+53,307,31),shift.Note(guest.Id),17,Ui.Fade(Ui.Pen,shift.Drives(guest.Id) ? 1f : .65f));
                Ui.Label(new Rect(417,y+18,98,62),guest.Room.ToString(),29,Ui.Fade(Ui.Red,ink),TextAnchor.MiddleRight);
            }
        }

        void Notebook(NightLog log)
        {
            if (Row(new Rect(50,493,469,60),PassengerRoster.Sorted.Count)) selected = PassengerRoster.Sorted.Count;
            Ui.Label(new Rect(68,493,330,60),"Zapiski z tej nocy",30,Ui.Pen,TextAnchor.MiddleLeft,Ui.Hand);
            // A red number until the new lines are read.
            int fresh = log.Count - notes;
            Ui.Label(new Rect(367,493,148,60),fresh > 0 && notes > 0 ? "+" + fresh : log.Count.ToString(),32,
                fresh > 0 && notes > 0 ? Ui.Red : Ui.Pen,TextAnchor.MiddleRight,Ui.Hand);
        }

        void Notes(NightShift shift, NightLog log)
        {
            notes = log.Count;
            Head(new Rect(622,40,462,26),"OPERATOR WINDY     /     NOTATKI");
            Ui.Fill(new Rect(622,78,462,1),Rule);
            log.Draw(new Rect(626,98,458,506),27);
            Ui.Fill(new Rect(622,611,462,1),Rule);
            Ui.Label(new Rect(622,619,462,26),$"Kursy  ·  {shift.Completed}          Pomyłki  ·  {shift.Mistakes}",17,Ui.Pen);
        }

        void Profile(PassengerProfile profile, NightShift shift)
        {
            Head(new Rect(622,40,420,26),$"KARTA GOŚCIA     /     {(selected+1):00}");
            Ui.Fill(new Rect(622,78,462,1),Rule);
            var matrix = Ui.Tilt(-2.2f,new Vector2(711,220));
            Ui.Photo(new Rect(624,108,177,218),photos[selected]);
            GUI.matrix = matrix;
            Ui.Label(new Rect(824,102,267,59),profile.Name,36,Ui.Print,TextAnchor.MiddleLeft,Ui.Serif);
            Head(new Rect(826,164,258,23),$"POKÓJ {profile.Room}, PIĘTRO {profile.Home}");
            if (profile.Id == GuestId.Marian && shift.Marian != null)
            {
                var state = shift.MarianState;
                Paragraph(new Rect(825,197,262,60),"72 lata, emerytowany fotograf.");
                Ui.Label(new Rect(825,255,262,27),"Nastrój  ·  " + state.MoodText,17,Ui.Pen);
                Ui.Label(new Rect(825,284,262,27),"Zmęczenie  ·  " + state.FatigueText,17,Ui.Pen);
                Ui.Label(new Rect(825,313,262,27),"Wspólne kursy  ·  " + state.Trips,17,Ui.Pen);
            }
            else Paragraph(new Rect(825,201,262,134),profile.Description);
            Ui.Fill(new Rect(622,355,462,1),Rule);
            Head(new Rect(622,373,462,26),"W KABINIE");
            Paragraph(new Rect(622,407,462,83),profile.Habit);
            Head(new Rect(622,507,462,26),"ZWYKŁE TRASY");
            Paragraph(new Rect(622,541,462,80),profile.Routine);
        }

        static void Paragraph(Rect area, string line) => Ui.Label(area,line,20,Ui.Print,TextAnchor.UpperLeft,null,true);

#if UNITY_EDITOR
        public static void CheckResources()
        {
            Ui.CheckResources();
            foreach (string name in new[] { "Marian", "Helena", "Biznesmen", "Nieznany", "Kartka" })
            {
                var photo = Resources.Load<Texture2D>("Ksiega/" + name);
                if (!photo || photo.width < 240 || photo.height < 300)
                    throw new System.InvalidOperationException("Brak obrazu w Resources/Ksiega/" + name + ".");
            }
            foreach (var guest in PassengerRoster.Sorted)
                if (!Ui.Portrait(guest.Name)) throw new System.InvalidOperationException("Brak portretu gościa w księdze — " + guest.Name);
        }
#endif
    }
}
