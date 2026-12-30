using System;
using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // Test 24 owns these overrides. A paused panel can pose the two figures
    // independently without changing the route, camera clocks or passengers.
    static class MarianPanel
    {
        public enum Action { None, Menu, Resume, Performance, Spider }
        const float Automatic = -2f;
        const float Width = 432, Height = 744;
        const string SaveKey = "Winda.Marian.Pose.v2.";
        static readonly string[] Tabs = { "Twarz", "Usta", "Przemiana", "Gesty", "Nastrój" };
        static readonly float[] TabX = { 18, 87, 151, 261, 332, 418 };
        static readonly string[] Moods =
            { "Pogodny", "Zamyślony", "Zmęczony", "Nerwowy", "Rozdrażniony", "Smutny" };
        static int mood = -1;
        static float fatigue = -1;
        static MarianState state;

        public static void Apply(MarianState active)
        {
            // Includes closing the console by K or Escape, outside Draw().
            if (!AudioListener.pause) neutral = false;
            state = active;
            state.Override(mood, fatigue);
        }

        // Two pages of buttons with the commands of MarianBehaviour.
        static readonly (string label, int command)[][] Gestures =
        {
            new[]
            {
                ("Ziewnięcie", MarianBehaviour.Yawn), ("Chrząknięcie", MarianBehaviour.Throat),
                ("Westchnienie", MarianBehaviour.Sigh), ("Kaszel", MarianBehaviour.Cough),
                ("Poprawienie wąsa", MarianBehaviour.Moustache), ("Rozciągnięcie karku", MarianBehaviour.Stretch),
                ("Odwzajemnij wzrok", MarianBehaviour.Look), ("Odkiwnij", MarianBehaviour.Nod),
                ("Przetrzyj obiektyw", MarianBehaviour.Wipe), ("Licznik klatek", MarianBehaviour.Counter),
                ("Popraw pasek", MarianBehaviour.Strap), ("Rezygnacja ze zdjęcia", MarianBehaviour.Cancel),
                ("Zdjęcie operatora", MarianBehaviour.Snap), ("Pokaż odbitkę", MarianBehaviour.Print),
                ("Wskaż piętro", MarianBehaviour.Point), ("Spójrz w lustro", MarianBehaviour.Mirror)
            },
            new[]
            {
                ("Klucz do pokoju", MarianBehaviour.Key), ("Chustka na czoło", MarianBehaviour.Cloth),
                ("Zacieranie rąk", MarianBehaviour.Rub), ("Drapanie po karku", MarianBehaviour.Nape),
                ("Bolący krzyż", MarianBehaviour.Spine), ("Kołysanie na piętach", MarianBehaviour.Rock),
                ("Nasłuchiwanie", MarianBehaviour.Listen), ("Ciasny kołnierzyk", MarianBehaviour.Collar),
                ("Pytający gest", MarianBehaviour.Ask), ("Wzruszenie ramion", MarianBehaviour.Shrug)
            }
        };
        static readonly (string label, int command)[] Stances =
        {
            ("Ręce luźno", MarianBehaviour.FirstStance + MarianArms.Sides),
            ("Dłonie na aparacie", MarianBehaviour.FirstStance + MarianArms.Camera),
            ("Splecione dłonie", MarianBehaviour.FirstStance + MarianArms.Clasp),
            ("Ręce za plecami", MarianBehaviour.FirstStance + MarianArms.Behind),
            ("Dłoń w kieszeni", MarianBehaviour.FirstStance + MarianArms.Pocket),
            ("Dłoń na poręczy", MarianBehaviour.FirstStance + MarianArms.Rail),
            ("Dłoń na pasku", MarianBehaviour.FirstStance + MarianArms.Strap),
            ("Sam wybiera", MarianBehaviour.FreeStance)
        };
        static int page;
        static readonly (string key, string label, int tab)[] fields =
        {
            ("BlinkL", "Lewe oko", 0), ("BlinkR", "Prawe oko", 0),
            ("GazeX", "Wzrok w bok", 0), ("GazeY", "Wzrok góra–dół", 0),
            ("Pupil", "Źrenice", 0), ("BrowUp", "Uniesienie brwi", 0),
            ("Frown", "Zmarszczenie", 0), ("Cheek", "Policzki", 0),
            ("SmileL", "Uśmiech lewy", 0), ("SmileR", "Uśmiech prawy", 0),
            ("JawForward", "Żuchwa w przód", 1), ("Open", "Otwarcie", 1),
            ("Close", "Zwarcie", 1), ("Round", "Zaokrąglenie", 1),
            ("Wide", "Rozciągnięcie", 1), ("Teeth", "Zęby", 1), ("Tongue", "Język", 1),
            ("Monster", "Przemiana", 2), ("Fear", "Strach", 2),
            ("Fingers", "Palce", 2), ("Neck", "Szyja", 2), ("Arms", "Ramiona", 2)
        };

        static readonly Dictionary<string,int> index = new Dictionary<string,int>();
        static readonly float[] cabin = new float[fields.Length], mirror = new float[fields.Length];
        static readonly float[] cabinAuto = new float[fields.Length], mirrorAuto = new float[fields.Length];
        static readonly Color Ink = new Color(.95f,.93f,.87f);
        static readonly Color Gold = new Color(.96f,.78f,.48f);
        static readonly Color Muted = new Color(.72f,.81f,.79f);
        static readonly Color Button = new Color(.13f,.21f,.22f);
        static readonly Color Accent = new Color(.16f,.34f,.33f);
        static GUIStyle title, text, small, center, active, muted;
        static int tab, slot;
        static bool neutral;
        static string status;
        static float until;

        public static bool Enabled { get; private set; }
        public static bool Neutral => Enabled && neutral && AudioListener.pause;
        public static bool ViewMirror { get; set; }
        public static bool Zoom { get; private set; }
        public static bool PreviewMirror { get; private set; }
        public static bool CustomReflection => Enabled && (PreviewMirror ||
            cabin[index["Monster"]] > 0f || cabin[index["Neck"]] > 0f ||
            cabin[index["Arms"]] > 0f || cabin[index["Fingers"]] > 0f);
        public static int ShotId { get; private set; }
        public static int SpeechId { get; private set; }
        public static int GestureId { get; private set; }
        public static int GestureAction { get; private set; }
        public static float PanelScale => Mathf.Min(Screen.width / 1020f, Screen.height / (Height + 24));
        public static float SideWidth => (Width + 18) * PanelScale;

        static MarianPanel()
        {
            for (int i = 0; i < fields.Length; i++) index.Add(fields[i].key, i);
        }

        static float Min(int i) => fields[i].key == "GazeX" || fields[i].key == "GazeY" ? -1f : 0f;

        public static void Begin(bool enabled)
        {
            Enabled = enabled;
            state = null;
            ViewMirror = false;
            Zoom = true;
            tab = 0;
            ResetPose();
        }

        static void ResetPose()
        {
            neutral = false;
            PreviewMirror = false;
            mood = -1;
            fatigue = -1;
            until = 0;
            for (int i = 0; i < fields.Length; i++)
            {
                cabin[i] = mirror[i] = Automatic;
                cabinAuto[i] = mirrorAuto[i] = 0;
            }
        }

        public static float Get(string name, float fallback, bool mirror)
        {
            if (!Enabled || !index.TryGetValue(name, out int i)) return fallback;
            bool separate = mirror && PreviewMirror;
            var automatic = separate ? mirrorAuto : cabinAuto;
            automatic[i] = fallback;
            float value = (separate ? MarianPanel.mirror : cabin)[i];
            return value == Automatic ? fallback : value;
        }

        // Save both channels as a single preset. Auto controls retain their
        // live animation rather than the sample visible at the instant of saving.
        [Serializable]
        sealed class Preset
        {
            public float[] direct, reflection;
            public bool split;
        }

        static bool Valid(float[] values)
        {
            if (values == null || values.Length != fields.Length) return false;
            for (int i = 0; i < values.Length; ++i)
                if (values[i] != Automatic && !(values[i] >= Min(i) && values[i] <= 1f)) return false;
            return true;
        }

        static void Save()
        {
            var preset = new Preset { direct = cabin, reflection = mirror, split = PreviewMirror };
            PlayerPrefs.SetString(SaveKey + slot, JsonUtility.ToJson(preset));
            PlayerPrefs.Save();
            Message("Zapisano zestaw " + (slot + 1));
        }

        static void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey + slot, "");
            if (json.Length == 0) { Message("Puste miejsce"); return; }
            Preset preset = null;
            try { preset = JsonUtility.FromJson<Preset>(json); }
            catch (ArgumentException) { }
            if (preset == null || !Valid(preset.direct) || !Valid(preset.reflection))
            {
                Message("Nieprawidłowy zapis");
                return;
            }
            Array.Copy(preset.direct, cabin, fields.Length);
            Array.Copy(preset.reflection, mirror, fields.Length);
            neutral = false;
            PreviewMirror = preset.split;
            Message("Wczytano zestaw " + (slot + 1));
        }

        static void Message(string value)
        {
            status = value;
            until = Time.unscaledTime + 2f;
        }

        static GUIStyle Label(int size, Color ink, bool centered = false, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft,
                padding = new RectOffset(), fontSize = size, wordWrap = false,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal
            };
            style.normal.textColor = ink;
            return style;
        }

        static void Fill(Rect area, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static bool Press(float x, float y, float w, float h, string name, bool on = false)
        {
            var rect = new Rect(x, y, w, h);
            Fill(rect, on || rect.Contains(Event.current.mousePosition) && GUI.enabled ? Accent : Button);
            GUI.Label(rect, name, !GUI.enabled ? muted : on ? active : center);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        static void Sliders()
        {
            bool separate = PreviewMirror && ViewMirror;
            float[] values = separate ? mirror : cabin;
            float[] samples = separate ? mirrorAuto : cabinAuto;
            bool enabled = GUI.enabled;
            if (tab == 0)
            {
                if (Press(18,184,396,30,Neutral ? "Przywróć mimikę" : "Neutralna twarz",Neutral))
                    neutral = !neutral;
                GUI.enabled = enabled && !Neutral;
            }
            float y = tab == 0 ? 218 : 187;
            for (int i = 0; i < fields.Length; ++i)
            {
                if (fields[i].tab != tab) continue;
                float current = values[i] == Automatic ? Mathf.Clamp(samples[i], Min(i), 1f) : values[i];
                GUI.Label(new Rect(18,y,130,28), fields[i].label, text);
                float next = GUI.HorizontalSlider(new Rect(150,y+6,150,18), current, Min(i), 1f);
                if (!Mathf.Approximately(current, next)) values[i] = next;
                GUI.Label(new Rect(302,y,52,28), Mathf.RoundToInt(next*100) + "%", center);
                if (Press(358,y+1,56,26,"Auto",values[i] == Automatic)) values[i] = Automatic;
                y += tab == 0 ? 29 : 32;
            }
            GUI.enabled = enabled;
            if (tab == 1) GUI.Label(new Rect(18,y+12,392,30),"Włącz Auto dla ust, aby sprawdzić mowę.", small);
            if (tab == 2) GUI.Label(new Rect(18,y+12,392,30),"Wybierz osobne odbicie, aby zmienić tylko lustro.",small);
            if (Press(18,513,194,33,"Auto dla tej zakładki"))
            {
                neutral = false;
                for (int i=0; i<fields.Length; i++) if (fields[i].tab == tab) values[i] = Automatic;
            }
            if (Press(218,513,196,33,"Reset obu widoków")) ResetPose();
        }

        static Action DrawGestures(bool ready)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && ready;
            Action result = Action.None;
            void Grid((string label, int command)[] buttons, float top, float step)
            {
                for (int i = 0; i < buttons.Length; ++i)
                {
                    if (!Press(18 + i%2*200,top + i/2*step,196,step - 5,buttons[i].label)) continue;
                    GestureAction = buttons[i].command;
                    ++GestureId;
                    result = Action.Resume;
                }
            }
            Grid(Gestures[page], 187, page == 0 ? 40 : 31);
            if (page == 1)
            {
                GUI.Label(new Rect(18,345,396,26),"Jak stoi między gestami",small);
                Grid(Stances, 375, 31);
            }
            GUI.enabled = enabled;
            if (Press(18,513,194,33,page == 0 ? "Więcej gestów i postawy" : "Wróć do gestów")) page = 1 - page;
            if (Press(218,513,196,33,"Reset obu widoków")) ResetPose();
            return result;
        }

        static void DrawMood()
        {
            if (state == null) return;
            GUI.Label(new Rect(18,190,396,28),"Dzisiejszy nastrój   ·   " + state.MoodText,text);
            for (int i = 0; i < Moods.Length; ++i)
                if (Press(18 + i%2*200,226 + i/2*40,196,35,Moods[i],mood == i)) mood = i;
            if (Press(18,346,396,32,"Nastrój z początku zmiany",mood < 0)) mood = -1;
            GUI.Label(new Rect(18,386,396,26),"Zmęczenie   ·   " + state.FatigueText,text);
            float current = fatigue < 0 ? state.Fatigue : fatigue;
            float next = GUI.HorizontalSlider(new Rect(20,429,292,20), current, 0, 1);
            if (!Mathf.Approximately(current, next)) fatigue = next;
            if (Press(332,422,82,30,"Auto",fatigue < 0)) fatigue = -1;
            GUI.Label(new Rect(18,460,396,36),"Zmiany dotyczą obu widoków i trwają do końca próby.",small);
            if (Press(18,513,396,33,"Przywróć nastrój i zmęczenie z gry")) { mood = -1; fatigue = -1; }
            state.Override(mood, fatigue);
        }

        public static Action Draw(bool ready, out TestEvent? requested)
        {
            requested = null;
            if (text == null)
            {
                title = Label(20, Ink, false, true);
                text = Label(16, Ink);
                small = Label(15, Muted);
                center = Label(15, Ink, true);
                active = Label(15, Gold, true, true);
                muted = Label(15, Muted, true);
            }
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            float s = PanelScale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(12*s,(Screen.height-Height*s)*.5f,0),
                Quaternion.identity, new Vector3(s,s,1));
            Action result = Action.None;
            Fill(new Rect(0,0,Width,Height),new Color(.043f,.075f,.079f,.98f));
            Fill(new Rect(0,0,Width,3),Gold);
            GUI.Label(new Rect(18,9,79,38),"Marian",title);
            if (Press(99,12,60,32,"Pająk")) result = Action.Spider;
            if (Press(163,12,98,32,"Wydajność")) result = Action.Performance;
            if (Press(265,12,149,32,"Wszystkie próby")) result = Action.Menu;
            if (Press(18,57,128,34,"Kabina   R",!ViewMirror)) ViewMirror = false;
            if (Press(152,57,128,34,"Lustro   F",ViewMirror)) ViewMirror = true;
            if (Press(286,57,128,34,Zoom ? "Oddal" : "Przybliż")) Zoom = !Zoom;
            if (Press(18,98,396,32,PreviewMirror ? "Osobne odbicie   ·   Połącz" : "Wspólna mimika   ·   Rozdziel",PreviewMirror))
            {
                PreviewMirror = !PreviewMirror;
                if (PreviewMirror) Array.Copy(cabin, mirror, fields.Length);
            }
            for (int i=0; i<Tabs.Length; i++)
                if (Press(TabX[i],145,TabX[i+1]-TabX[i]-4,32,Tabs[i],i == tab)) tab = i;
            if (tab != 0) neutral = false;
            if (tab == 4) DrawMood();
            else if (tab != 3) Sliders();
            else if (DrawGestures(ready) == Action.Resume) result = Action.Resume;
            if (tab == 2)
            {
                if (Press(18,408,396,38,"Uruchom próbę 27   ·   Migotanie światła",true))
                    requested = TestEvent.MirrorFlicker;
                GUI.Label(new Rect(18,450,396,28),"Marian wsiądzie ponownie na parterze.",small);
            }
            Fill(new Rect(18,557,396,1),Button);
            for (int i=0; i<3; i++)
                if (Press(18+44*i,570,38,32,(i+1).ToString(),slot == i)) slot = i;
            if (Press(156,570,124,32,"Zapisz zestaw")) Save();
            if (Press(286,570,128,32,"Wczytaj zestaw")) Load();
            GUI.Label(new Rect(18,605,396,28), Time.unscaledTime < until ? status :
                Neutral ? "Podgląd bez mimiki   ·   R kabina   ·   F lustro" :
                ready ? "Głos odtworzy się w wybranym kadrze." : "Poczekaj, aż Marian poprosi o piętro.",small);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && ready;
            if (Press(18,638,194,36,"Zrób zdjęcie")) { ++ShotId; result = Action.Resume; }
            if (Press(218,638,196,36,"Sprawdź głos")) { ++SpeechId; result = Action.Resume; }
            GUI.enabled = enabled;
            if (Press(18,686,396,40,"Wznów    [ K ]",true)) result = Action.Resume;
            if (result != Action.None || requested.HasValue) neutral = false;
            GUI.matrix = matrix;
            GUI.depth = depth;
            return result;
        }
    }
}
