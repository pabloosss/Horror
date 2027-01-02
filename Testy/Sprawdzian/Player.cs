using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;

namespace Winda.Testy
{
    // Somebody who plays the game: presses keys, turns the head and waits. After every frame he
    // checks the rules that always hold, whatever is happening.
    sealed class Player
    {
        public readonly Stage Stage;
        public readonly List<string> Warnings = new List<string>();
        public float Step = 1f / 60f;
        public float Clock { get; private set; }
        public Action Watch = () => { };
        public LiftStation Lift => Stage.Station;
        public NightShift Shift => Lift.Shift;
        readonly SkinnedMeshRenderer[] none = new SkinnedMeshRenderer[0];
        readonly int night;
        static readonly int Dim = Shader.PropertyToID("_CabinDim");
        // Seconds since anything unusual has been happening.
        float quiet;

        // night: the game draws everything from this number, so every run of the tests is the same.
        // voices: whether Windows can speak Polish. Without it everybody uses subtitles.
        public Player(Project project, int night = 1, bool voices = true)
        {
            this.night = night;
            UnityEngine.Random.InitState(night);
            PolishSpeech.Installed = voices;
            Debug.logged = (type, text) =>
            {
                if (type == LogType.Error || type == LogType.Exception) throw new InvalidOperationException("Gra zgłosiła błąd: " + text);
                if (type == LogType.Warning && (voices || !text.Contains("korzysta z napisów"))) Warnings.Add(text);
            };
            PlayerPrefs.DeleteAll();
            Screen.width = 1920;
            Screen.height = 1080;
            Stage = new Stage(project);
        }

        public Exception Fail(string what) => new InvalidOperationException($"{what} {Where}");

        // For the messages: what was going on.
        public string Where
        {
            get
            {
                string text = $"[los {night}, {Clock:0.0} s, próba {(int)Lift.TestEvent:00}";
                if (Shift == null) return text + ", menu]";
                return text + $", kurs {Shift.Completed + 1}, {Shift.Passenger.Name}, piętro {Lift.Motion.Current}, cel {Shift.Destination}, drzwi {Lift.Motion.State}]";
            }
        }

        // ---- time and keys --------------------------------------------------------
        public void Frame()
        {
            try { Engine.Frame(Step); }
            catch (Exception error) { throw new InvalidOperationException($"{error.GetType().Name}: {error.Message} {Where}", error); }
            Clock += Step;
            Rules();
            Watch();
        }

        public void Wait(float seconds)
        {
            for (float left = seconds; left > .5f * Step; left -= Step) Frame();
        }

        public void Until(Func<bool> done, float limit, string what)
        {
            for (float left = limit; !done(); left -= Step)
            {
                if (left <= 0f) throw Fail($"Gra nie doczekała się: {what}.");
                Frame();
            }
        }

        public void Press(params KeyCode[] keys)
        {
            foreach (var key in keys) Input.Press(key);
            Frame();
        }

        public void Floor(int number) => Press(KeyCode.Alpha0 + number);

        // From the main menu to the lobby.
        public void Begin()
        {
            Wait(.5f);
            Press(KeyCode.Alpha4);
            Until(() => Shift != null && !Lift.AdminOpen, 10f, "początek zmiany po naciśnięciu 4");
        }

        // Waits for the request, stays a while and takes the passenger where he wants to go.
        public void Ride(float patience = 1.5f)
        {
            int trip = Shift.Completed;
            Until(() => Shift.Requesting, 90f, "prośba pasażera o piętro");
            for (float left = patience; left > 0f && Shift.Requesting; left -= Step) Frame();
            Floor(Shift.Destination);
            if (Lift.Motion.Target != Shift.Destination) throw Fail("Przycisk nie wybrał piętra.");
            Until(() => Shift.Completed > trip, 90f, "koniec kursu");
        }

        // ---- rules ----------------------------------------------------------------
        public SkinnedMeshRenderer[] Visible(Func<SkinnedMeshRenderer, bool> which) =>
            Stage.Cabin.GetComponentsInChildren<SkinnedMeshRenderer>().Where(which).ToArray();

        // Models of passengers that can be seen now. The spider has its own rules.
        public SkinnedMeshRenderer[] Passengers => Visible(skin => !skin.sharedMesh.name.StartsWith("Monsters/"));

        static bool Real(Vector3 v) => Mathf.Abs(v.x) < 60f && Mathf.Abs(v.y) < 60f && Mathf.Abs(v.z) < 60f;

        void Rules()
        {
            var eyes = Stage.Eyes.transform;
            if (!Real(eyes.position) || !(Stage.Eyes.fieldOfView > 5f && Stage.Eyes.fieldOfView < 120f)) throw Fail("Kamera uciekła.");
            var motion = Lift.Motion;
            if (motion.Current < 0 || motion.Current >= motion.Count) throw Fail("Winda jest na piętrze, którego nie ma.");
            if (!Lift.AdminOpen && (Time.timeScale != 1f || AudioListener.pause)) throw Fail("Gra stoi, a żadne menu nie jest otwarte.");
            var seen = Lift.isActiveAndEnabled ? Passengers : none;
            var models = seen.Select(skin => skin.sharedMesh.name).Distinct().ToArray();
            if (models.Length > 1) throw Fail("Widać dwóch pasażerów naraz: " + string.Join(", ", models) + ".");
            foreach (var skin in seen)
                foreach (var bone in skin.bones)
                {
                    Vector3 place = Stage.Cabin.InverseTransformPoint(bone.position);
                    if (!(place.magnitude < 9f)) throw Fail($"Kość {bone.name} modelu {skin.sharedMesh.name} uciekła na {place}.");
                }
            if (Shift != null && motion.State == Phase.Moving && motion.DoorOpen > 0f) throw Fail("Winda jedzie z otwartymi drzwiami.");
            // One image for the reflection and one for its smooth edges.
            if (RenderTexture.Borrowed > 2) throw Fail("Lustro nie oddaje obrazów.");
            bool busy = Shift == null || Lift.AdminOpen || Shift.Flicker.Visible || Shift.Scare.Active || Shift.Spider.Active || Shift.Odnoze.Active || Lift.Omen.Dark;
            quiet = busy ? 0f : quiet + Step;
            if (quiet > 1f && Shader.Global.TryGetValue(Dim, out var dim) && (float)dim > 0f) throw Fail("Światło w kabinie nie wróciło.");
        }
    }
}
