#if UNITY_EDITOR
using System;

namespace Winda
{
    // Deterministic simulation. No scene objects, player input or audio device.
    static class MarianChecks
    {
        static void Check(bool value, string what)
        {
            if (!value) throw new InvalidOperationException("Marian V3 — " + what);
        }

        public static void Run()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                Actions(fps);
                Observe(fps);
                Schedule(fps);
                Ride(fps);
            }
        }

        static void Actions(int fps)
        {
            var play = new MarianBehaviour();
            for (int id = 1; id <= 15; id++)
            {
                play.Begin(2);
                for (int frame = 0; frame < fps * 7; ++frame)
                {
                    float t = frame / (float)fps;
                    var x = new MarianBehaviour.Input { Time = t, Busy = t < .5f, Command = frame == 0 ? id : 0 };
                    play.Tick(x);
                    if (t < .5f) Check(play.Awaiting && play.Action == 0, "kolejka podczas wypowiedzi");
                    if (frame == fps / 2) Check(play.Manual && play.Action == id, "ręczne wywołanie " + id);
                    float age = play.Age;
                    x.Command = 0;
                    play.Tick(x);
                    Check(play.Age == age, "zegar na pauzie");
                }
                Check(!play.Manual && play.Action == 0 && !play.Awaiting, "koniec gestu " + id);
            }

            play.Begin(0);
            for (int i = 0; i < fps * 9; i++)
            {
                float t = i / (float)fps;
                play.Tick(new MarianBehaviour.Input { Time = t,
                    Command = i == 0 || i == fps * 2 ? MarianBehaviour.Print : 0 });
                if (i == fps) Check(play.PrintNumber == 0, "pierwsza odbitka");
                if (i == 3 * fps) Check(play.PrintNumber == 1 && play.Manual, "zmiana odbitki");
            }
        }

        static void Observe(int fps)
        {
            var play = new MarianBehaviour();
            for (int test = 0; test < 4; ++test)
            {
                play.Begin(0);
                int hits = 0, last = 0;
                for (int i = 0; i < fps * 8; ++i)
                {
                    float t = i / (float)fps;
                    float pitch = 8f * Math.Max(0f, 1f - Math.Abs(t - 1f) / .32f);
                    play.Tick(new MarianBehaviour.Input { Time = t, CanNod = test != 2,
                        Pitch = test == 0 ? 0f : pitch, Seen = test == 0 || (test != 2 && pitch < 6),
                        AtMirror = test == 2, Busy = test == 3 });
                    if (play.Action != last && play.Action != 0)
                    {
                        int expected = test == 0 ? MarianBehaviour.Look :
                            test == 1 ? MarianBehaviour.Nod : MarianBehaviour.Mirror;
                        Check(play.Action == expected, $"reakcja {test}, {fps} fps, {t} s, oczekiwano {expected}, wybrano {play.Action}");
                        ++hits;
                    }
                    last = play.Action;
                }
                Check(hits == (test == 3 ? 0 : 1), "jedna odpowiedź na spojrzenie");
            }
        }

        static void Schedule(int fps)
        {
            var play = new MarianBehaviour();
            play.Begin(0);
            int point = 0, last = 0, previous = 0;
            float lastIdle = -20f;
            for (int i = 0; i < fps * 180; ++i)
            {
                float t = i / (float)fps;
                play.Tick(new MarianBehaviour.Input { Time = t, Waiting = t, Busy = t < 3.32f ||
                    (t >= 10f && t < 12.8f), Mood = MarianMood.Thoughtful, Fatigue = .6f });
                if (last != play.Action && play.Action > 0)
                {
                    if (play.Action == MarianBehaviour.Point)
                    {
                        ++point;
                        Check(t >= 13.4f, "wskazanie po przypomnieniu");
                    }
                    else
                    {
                        Check(play.Action != previous && t - lastIdle > 12f, "odstęp i zmiana gestu");
                        previous = play.Action;
                        lastIdle = t;
                    }
                }
                last = play.Action;
            }
            Check(point == 1 && lastIdle > 150f, "długi postój");
        }

        static void Ride(int fps)
        {
            var lift = new LiftMotion(8, 3.2f, 1f, 2f);
            var shift = TestPlan.Begin(TestEvent.MarianRide, lift, null, null, false);
            float step = 1f / fps;
            void Tick(bool manual = false) { lift.Tick(step); shift.Tick(step, manual); }
            for (int i = 0; i < 12 * fps && !shift.Requesting; ++i) Tick();
            Check(shift.Requesting && shift.Destination == 2, "pierwsza prośba");
            for (int i = 0; i < 8 * fps; ++i) Tick();
            float wait = shift.WaitingSeconds;
            for (int i = 0; i < 6 * fps; ++i) Tick(true);
            Check(shift.WaitingSeconds == wait && !shift.WaitingReminder, "pokaz w panelu");
            Check(shift.Select(1), "wybór przycisku");
            float launch = 0, stop = 0, grip = 0;
            for (int i = 0; i < 9 * fps && !shift.Requesting; ++i)
            {
                Tick();
                launch = Math.Max(launch, lift.CabinImpulse);
                stop = Math.Max(stop, -lift.CabinImpulse);
                grip = Math.Max(grip, lift.BrakeGrip);
            }
            Check(launch > .94f && stop > .94f && grip > .94f && lift.CabinImpulse == 0 &&
                  lift.BrakeGrip == 0, "rozruch, hamowanie i spoczynek");
            Check(shift.WrongStop && shift.MarianState.Mistakes == 1, "zapamiętanie pomyłki");
            var state = shift.MarianState;
            var mood = state.Mood;
            state.Override((int)MarianMood.Sad, .9f);
            Check(state.Mood == MarianMood.Sad && state.Fatigue == .9f, "próba nastroju");
            state.Override(-1, -1);
            Check(state.Mood == mood && state.Mistakes == 1, "powrót z próby nastroju");
        }
    }
}
#endif
