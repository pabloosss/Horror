using UnityEngine;

namespace Winda
{
    // A reference book, not a second source of passenger or schedule data.
    // The operator may consult it without advancing the ride, sound or gaze.
    sealed class GuestBook
    {
        const int W = 1140, H = 668;
        const string FontPath = "Ksiega/Cormorant";
        static readonly Color Ink = new Color(.15f,.13f,.10f);
        static readonly Color Red = new Color(.48f,.16f,.12f);
        static readonly Color Blue = new Color(.13f,.24f,.27f);
        static readonly Color Rule = new Color(.28f,.22f,.13f,.40f);
        static readonly Color White = new Color(.98f,.95f,.84f);
        static readonly Color Shade = new Color(0,0,0,.24f);
        static string Portrait(PassengerProfile profile) => "Ksiega/" + profile.Name;
        public bool Open { get; private set; }
        bool previousAudio, closing;
        float previousScale;
        int selected;
        Texture2D paper;
        Texture2D[] photos;
        GUIStyle heading, name, number, print, tab, notes, small, hint;

        public void Close()
        {
            if (!Open) return;
            Open = closing = false;
            Time.timeScale = previousScale;
            AudioListener.pause = previousAudio;
        }

        public bool Handle()
        {
            bool g = Input.GetKeyDown(KeyCode.G);
            if (!Open)
            {
                if (!g || Input.GetKeyDown(KeyCode.K)) return false;
                previousScale = Time.timeScale;
                previousAudio = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = Open = true;
                return true;
            }
            // Let the console take over only after restoring the old pause state.
            if (Input.GetKeyDown(KeyCode.K)) { Close(); return false; }
            if (g || closing || Input.GetKeyDown(KeyCode.Escape)) { Close(); return true; }
            int count = TestPlan.Guests.Count;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow))
                selected = (selected + 1) % count;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow))
                selected = (selected + count - 1) % count;
            return true;
        }

        public void Dispose()
        {
            Close();
            if (paper) Object.Destroy(paper);
        }

        public void Hint(NightShift shift)
        {
            if (Event.current.type != EventType.Repaint || !shift.Requesting && shift.Completed > 0) return;
            if (hint == null) hint = Text(16, White, TextAnchor.MiddleCenter);
            float scale = Mathf.Clamp(Screen.height / 900f, .8f, 1.8f);
            hint.fontSize = Mathf.RoundToInt(16*scale);
            Rect r = new Rect(Screen.width - 191*scale, 20*scale, 171*scale, 34*scale);
            Fill(r, new Color(.04f,.035f,.023f,.74f));
            GUI.Label(r,"[ G ]   Księga gości",hint);
        }

        static GUIStyle Text(int size, Color ink, TextAnchor anchor = TextAnchor.MiddleLeft, Font font = null)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset()
            };
            if (font) s.font = font;
            s.normal.textColor = ink;
            return s;
        }

        void Prepare()
        {
            var serif = Resources.Load<Font>(FontPath);
            heading = Text(58, Ink, TextAnchor.MiddleLeft, serif);
            name = Text(36, Ink, TextAnchor.MiddleLeft, serif);
            number = Text(38, Red, TextAnchor.MiddleCenter, serif);
            print = Text(20, Ink, TextAnchor.UpperLeft);
            print.wordWrap = true;
            tab = Text(15, Red);
            tab.fontStyle = FontStyle.Bold;
            notes = Text(17, Blue);
            small = Text(17, White, TextAnchor.MiddleCenter);
            photos = new Texture2D[TestPlan.Guests.Count];
            for (int i = 0; i < photos.Length; ++i)
                photos[i] = Resources.Load<Texture2D>(Portrait(TestPlan.Guests[i]));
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

        static void Fill(Rect area, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Photo(Texture2D photo, Rect frame)
        {
            Fill(new Rect(frame.x+2,frame.y+4,frame.width,frame.height), Shade);
            Fill(frame, White);
            if (photo) GUI.DrawTexture(new Rect(frame.x+4,frame.y+4,frame.width-8,frame.height-8),
                photo,ScaleMode.ScaleAndCrop);
        }

        public void Draw(NightShift shift)
        {
            if (paper == null) Prepare();
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -110;
            Fill(new Rect(0,0,Screen.width,Screen.height), new Color(.012f,.008f,.006f,.77f));
            float scale = Mathf.Min(Screen.width/(W+94f),Screen.height/(H+130f));
            var pos = new Vector3((Screen.width-W*scale)/2f, (Screen.height-(H+42)*scale)/2f,0f);
            GUI.matrix = Matrix4x4.TRS(pos,Quaternion.identity,new Vector3(scale,scale,1));
            Fill(new Rect(-16,-9,W+40,H+44),Shade);
            Fill(new Rect(-18,-16,W+36,H+40),new Color(.23f,.077f,.065f));
            Fill(new Rect(-11,-9,W+22,H+25),new Color(.61f,.42f,.24f));
            Fill(new Rect(-9,-7,W+18,H+21),new Color(.27f,.10f,.076f));
            for (int j=4;j>0;--j)
                Fill(new Rect(-j,-1,W+2*j,H+1+j*2), j%2==1 ? Rule : new Color(.76f,.67f,.50f));
            GUI.DrawTexture(new Rect(0,0,W,H),paper);
            Fill(new Rect(482,-12,32,89),Shade);
            Fill(new Rect(480,-14,31,86),Red);
            Fill(new Rect(484,-14,1,86),new Color(.86f,.55f,.34f,.65f));

            GUI.Label(new Rect(50,40,418,26),"RECEPCJA     /     NOCNA ZMIANA",tab);
            GUI.Label(new Rect(48,70,460,80),"Księga gości",heading);
            GUI.Label(new Rect(53,166,320,22),"SPIS MIESZKAŃCÓW",tab);
            GUI.Label(new Rect(452,166,76,22),"PIĘTRO",tab);
            Fill(new Rect(50,195,469,2),Red);
            var profiles = TestPlan.Guests;
            const int perPage = 3;
            int first = selected / perPage * perPage;
            for (int i=first;i<Mathf.Min(first+perPage,profiles.Count);++i)
            {
                var guest = profiles[i];
                float y = 200 + (i-first)*111;
                var row = new Rect(50,y,469,109);
                bool active = i == selected;
                if (active || row.Contains(Event.current.mousePosition))
                    Fill(row, new Color(.45f,.23f,.13f,active ? .13f : .07f));
                if (active) Fill(new Rect(50,y+1,4,107),Red);
                Photo(photos[i],new Rect(66,y+15,66,79));
                GUI.Label(new Rect(149,y+8,302,51),guest.Name,name);
                GUI.Label(new Rect(150,y+58,307,31),shift.Note(guest.Id),notes);
                GUI.Label(new Rect(450,y+20,66,62),guest.Home.ToString("00"),number);
                Fill(new Rect(50,y+109,469,1),Rule);
                if (GUI.Button(row,GUIContent.none,GUIStyle.none)) selected=i;
            }
            GUI.Label(new Rect(51,565,193,39),"GODZINA ZMIANY",tab);
            GUI.Label(new Rect(407,550,110,62),NightShift.Clock(shift.Minute),name);
            Fill(new Rect(50,611,469,1),Rule);
            Profile(profiles[selected], shift);

            if (profiles.Count > 1)
                GUI.Label(new Rect(0,H+33,640,40),"Wybierz osobę z listy albo użyj strzałek.",small);
            var close = new Rect(W-320,H+33,310,40);
            Fill(close, close.Contains(Event.current.mousePosition) ? Red : Shade);
            GUI.Label(close,"Zamknij księgę    [ G / Esc ]",small);
            if (GUI.Button(close,GUIContent.none,GUIStyle.none)) closing = true;
            GUI.matrix = matrix;
            GUI.depth = depth;
        }

        void Profile(PassengerProfile profile, NightShift shift)
        {
            GUI.Label(new Rect(622,40,420,26),$"KARTA GOŚCIA     /     {(selected+1):00}",tab);
            Fill(new Rect(622,78,462,1),Rule);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(-2.2f,new Vector2(711,220));
            Photo(photos[selected],new Rect(624,108,177,218));
            GUI.matrix = matrix;
            GUI.Label(new Rect(824,102,267,59),profile.Name,name);
            GUI.Label(new Rect(826,164,258,23),$"MIESZKA NA PIĘTRZE  {profile.Home}",tab);
            if (profile.Id == GuestId.Marian && shift.Marian != null)
            {
                var state = shift.MarianState;
                GUI.Label(new Rect(825,199,262,67),"72 lata, emerytowany fotograf.",print);
                GUI.Label(new Rect(825,255,262,27),"Nastrój  ·  " + state.MoodText,notes);
                GUI.Label(new Rect(825,284,262,27),"Zmęczenie  ·  " + state.FatigueText,notes);
                GUI.Label(new Rect(825,313,262,27),"Wspólne kursy  ·  " + state.Trips,notes);
            }
            else GUI.Label(new Rect(825,203,262,134),profile.Description,print);
            Fill(new Rect(622,355,462,1),Rule);
            GUI.Label(new Rect(622,373,462,26),"W KABINIE",tab);
            GUI.Label(new Rect(622,411,462,83),profile.Habit,print);
            GUI.Label(new Rect(622,507,462,26),"ZWYKŁE TRASY",tab);
            GUI.Label(new Rect(622,545,462,80),profile.Routine,print);
        }

#if UNITY_EDITOR
        public static void CheckResources()
        {
            if (!Resources.Load<Font>(FontPath)) throw new System.InvalidOperationException("Brak kroju pisma księgi.");
            foreach (var guest in PassengerRoster.Sorted)
            {
                var photo = Resources.Load<Texture2D>(Portrait(guest));
                if (!photo || photo.width < 240 || photo.height < 300)
                    throw new System.InvalidOperationException("Brak portretu gościa w księdze — " + guest.Name);
            }
        }
#endif
    }
}
