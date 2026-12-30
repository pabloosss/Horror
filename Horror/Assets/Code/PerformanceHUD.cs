using UnityEngine;

namespace Winda
{
    // One fixed buffer for recent gameplay frames. Menu and resume frames are
    // excluded. A new measurement starts after changing either rendering path.
    sealed class PerformanceHUD
    {
        public static bool FaceEnabled { get; private set; } = true;
        public static bool MirrorEnabled { get; private set; } = true;
        readonly float[] samples = new float[1024];
        int count, rendered, lastFrame = -2;
        float seconds;
        string result, details, reference, mode;
        bool overlay;
        public bool Overlay => overlay;
        static readonly string[] modes = { "oba wył.", "mimika", "lustro", "mimika + lustro" };

        public void Reset()
        {
            FaceEnabled = MirrorEnabled = true;
            GameSettings.Measure(false);
            overlay = false;
            reference = null;
            Restart();
        }

        public void EnsureMirror()
        {
            if (MirrorEnabled) return;
            MirrorEnabled = true;
            Restart();
        }

        public void Restart()
        {
            count = rendered = 0;
            seconds = 0f;
            lastFrame = -2;
            result = details = null;
            mode = modes[(FaceEnabled ? 1 : 0) | (MirrorEnabled ? 2 : 0)] + (GameSettings.Measuring ? "   ·   bez limitu klatek" : "   ·   limit klatek");
        }

        // Called once after the mirror's LateUpdate, only in a live shift.
        public void Sample(CabinMirror mirror)
        {
            int frame = Time.frameCount;
            if (frame == lastFrame || Time.timeScale <= 0f) return;
            bool resumed = frame != lastFrame + 1;
            lastFrame = frame;
            float dt = Time.unscaledDeltaTime;
            if (resumed || !(dt > 0f)) return;
            samples[count++] = dt;
            seconds += dt;
            if (mirror && mirror.RenderedThisFrame) ++rendered;
            if (seconds < 1f && count < samples.Length) return;
            System.Array.Sort(samples, 0, count);
            float p95 = 1000f * samples[Mathf.CeilToInt(.95f * count) - 1];
            result = $"{count / seconds:F0} FPS   ·   {1000f * seconds / count:F2} ms   ·   P95 {p95:F2} ms";
            details = !MirrorEnabled ? "Lustro wyłączone" : !mirror || rendered == 0 ? "Lustro poza kadrem" :
                $"Lustro   {mirror.RenderWidth} × {mirror.RenderHeight}    ·    {rendered}/{count} klatek";
            count = rendered = 0;
            seconds = 0f;
        }

        static bool Button(float x, float y, float w, string text) => GUI.Button(new Rect(x,y,w,42),text);

        public bool DrawMenu(GUIStyle large, GUIStyle normal, GUIStyle small, GUIStyle caption)
        {
            GUI.Label(new Rect(32,19,435,40),"Wydajność",large);
            if (Button(476,22,146,"Wróć")) return true;
            GUI.Label(new Rect(34,77,590,26),"OSTATNIA SEKUNDA GRY    /    " + mode,caption);
            GUI.Label(new Rect(34,105,590,40),result ?? "Wznów grę na co najmniej sekundę.",normal);
            GUI.Label(new Rect(34,147,590,34),details ?? "",small);
            if (Button(32,195,186,FaceEnabled ? "Mimika   ·   wł." : "Mimika   ·   wył."))
            {
                FaceEnabled = !FaceEnabled;
                Restart();
            }
            if (Button(233,195,186,MirrorEnabled ? "Lustro   ·   wł." : "Lustro   ·   wył."))
            {
                MirrorEnabled = !MirrorEnabled;
                Restart();
            }
            if (Button(434,195,188,overlay ? "Ukryj licznik" : "Pokaż licznik")) overlay = !overlay;
            GUI.Label(new Rect(34,259,590,26),"PORÓWNANIE    /    60 FPS = 16,67 ms    ·    144 FPS = 6,94 ms",caption);
            GUI.Label(new Rect(34,291,590,48),reference ?? "Zapisz wynik i powtórz ten sam kurs z innym ustawieniem.",normal);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && result != null;
            if (Button(32,355,186,"Zapamiętaj wynik")) reference = mode + "   ·   " + result;
            GUI.enabled = enabled;
            if (Button(233,355,186,GameSettings.Measuring ? "Limit klatek   ·   wył." : "Limit klatek   ·   wł."))
            {
                GameSettings.Measure(!GameSettings.Measuring);
                Restart();
            }
            if (Button(434,355,188,"Przywróć wszystko"))
            {
                FaceEnabled = MirrorEnabled = true;
                GameSettings.Measure(false);
                Restart();
            }
            GUI.Label(new Rect(34,411,590,68),
                "Na czas pomiaru wyłącz limit klatek. P95 to czas, w którym mieści się 95% klatek. Mierz ten sam kadr po rozgrzaniu gry. Pauza i menu nie wchodzą do pomiaru.",small);
            GUI.Label(new Rect(34,485,590,54),MirrorEnabled ? "K wraca do gry. Backspace powtarza próbę." :
                "Lustro jest wyłączone. Włącz je przed próbą z odbiciem.",caption);
            return false;
        }

        public void DrawOverlay(GUIStyle caption, GUIStyle small)
        {
            if (!overlay || Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Min(1.5f, Mathf.Min(Screen.width / 910f, Screen.height / 540f));
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width - 388*scale - 12,12,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            GUI.Box(new Rect(0,0,388,78),GUIContent.none);
            GUI.Label(new Rect(12,3,368,23),result ?? "Pomiar…",caption);
            GUI.Label(new Rect(12,27,368,22),details ?? "",small);
            GUI.Label(new Rect(12,49,368,22),mode,small);
            GUI.matrix = matrix;
        }
    }
}
