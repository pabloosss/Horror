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
                Stances(fps);
                Replies(fps);
                Brakes(fps);
                Glances(fps);
                Fright(fps);
                Ride(fps);
            }
        }

        static void Actions(int fps)
        {
            var play = new MarianBehaviour();
            for (int id = MarianBehaviour.Yawn; id <= MarianBehaviour.Follow; id++)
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
                        Check(play.Action != previous && t - lastIdle > 6.2f, "odstęp i zmiana gestu");
                        previous = play.Action;
                        lastIdle = t;
                    }
                }
                last = play.Action;
            }
            Check(point == 1 && lastIdle > 150f, "długi postój");
        }

        // Between the gestures he changes his stance, each mood in its own way.
        static void Stances(int fps)
        {
            var play = new MarianBehaviour();
            for (int mood = 0; mood < 6; ++mood)
            {
                play.Begin(mood + 1);
                Check(play.Stance == MarianArms.Sides, "wejście z luźnymi rękami");
                int changes = 0, stance = play.Stance;
                float reached = 1f;
                for (int i = 0; i < fps * 120; ++i)
                {
                    float t = i / (float)fps;
                    play.Tick(new MarianBehaviour.Input { Time = t, Trip = mood + 1, Mood = (MarianMood)mood, Busy = t < 3f });
                    if (play.Stance != stance)
                    {
                        Check(reached > .99f && play.LastStance == stance && play.StanceOut > .99f, "przerwana zmiana postawy");
                        Check(play.Action == 0, "zmiana postawy w trakcie gestu");
                        stance = play.Stance;
                        ++changes;
                    }
                    reached = play.StanceIn;
                }
                Check(changes >= 4 && changes < 24, $"liczba zmian postawy w nastroju {mood}: {changes}");
            }
            play.Begin(1);
            for (int i = 0; i < fps * 18; ++i)
            {
                int wanted = i / (2 * fps);
                play.Tick(new MarianBehaviour.Input { Time = i / (float)fps,
                    Command = wanted < 7 && i % (2 * fps) == 0 ? MarianBehaviour.FirstStance + wanted : 0 });
                if (wanted < 7) Check(play.Stance == wanted, "postawa z panelu " + wanted);
            }
        }

        // One long stare gets three different answers, a stare at the wall a look at that wall.
        static void Replies(int fps)
        {
            var play = new MarianBehaviour();
            play.Begin(1);
            int[] expected = { MarianBehaviour.Look, MarianBehaviour.Collar, MarianBehaviour.Ask };
            int count = 0, last = 0;
            for (int i = 0; i < fps * 26; ++i)
            {
                play.Tick(new MarianBehaviour.Input { Time = i / (float)fps, Seen = true, Trip = 1 });
                if (play.Action != last && Array.IndexOf(expected, play.Action) >= 0)
                    Check(count < 3 && play.Action == expected[count++], "odpowiedzi na długi wzrok");
                last = play.Action;
            }
            Check(count == 3, "trzy odpowiedzi na długi wzrok");

            play.Begin(1);
            float before = -20f;
            count = last = 0;
            for (int i = 0; i < fps * 60; ++i)
            {
                float t = i / (float)fps;
                play.Tick(new MarianBehaviour.Input { Time = t, Fixed = Math.Min(5f, t), Trip = 1 });
                if (play.Action != last && play.Action == MarianBehaviour.Follow)
                {
                    Check(t - before >= 17f * count, "zbyt częste spojrzenia za operatorem");
                    before = t;
                    ++count;
                }
                last = play.Action;
            }
            Check(count >= 2, "spojrzenie za operatorem");
        }

        // No gesture of his own may last until the brakes, and none ends with a jump.
        static void Brakes(int fps)
        {
            var play = new MarianBehaviour();
            for (int trip = 1; trip < 9; ++trip)
                for (float ride = 1.2f; ride < 12f; ride += 1.3f)
                {
                    play.Begin(trip);
                    int last = 0;
                    bool riding = false;
                    for (int i = 0; i < fps * 30; ++i)
                    {
                        float t = i / (float)fps, left = 14f + ride - t;
                        bool moving = t > 14f && left > 0f;
                        play.Tick(new MarianBehaviour.Input { Time = t, Trip = trip, Mood = (MarianMood)(trip % 6), Fatigue = .4f,
                            Remaining = moving ? left : 0f, Busy = t > 14f && !moving, Fixed = t % 5f });
                        if (play.Action != last) riding = moving && play.Action != 0;
                        Check(moving || !riding, $"gest {play.Action} ucięty hamowaniem");
                        last = play.Action;
                    }
                }

            foreach (int id in new[] { MarianBehaviour.Yawn, MarianBehaviour.Key, MarianBehaviour.Point })
            {
                play.Begin(1);
                float weight = 1f;
                for (int i = 0; i < fps * 4; ++i)
                {
                    float t = i / (float)fps;
                    play.Tick(new MarianBehaviour.Input { Time = t, Trip = 1, Command = i == 0 ? id : 0, Busy = t > 1.5f });
                    if (t < 1.5f) continue;
                    Check(Math.Abs(play.Weight - weight) < 3.4f / fps, "płynne przerwanie gestu " + id);
                    weight = play.Weight;
                }
                Check(play.Action == 0, "koniec przerwanego gestu " + id);
            }
        }

        // Looking around: the head never jumps from one place to another.
        static void Glances(int fps)
        {
            for (int mood = 0; mood < 6; ++mood)
                for (int trip = 0; trip < 6; ++trip)
                {
                    var last = MarianGaze.At(0f, trip, (MarianMood)mood, .5f);
                    float shift = MarianGaze.Shift(0f, trip);
                    for (int i = 1; i < fps * 90; ++i)
                    {
                        float t = i / (float)fps;
                        var look = MarianGaze.At(t, trip, (MarianMood)mood, .5f);
                        Check(Math.Abs(look.yaw - last.yaw) + Math.Abs(look.pitch - last.pitch) < 230f / fps,
                            $"skok głowy w nastroju {mood}, przejazd {trip}, {t:0.00} s");
                        float next = MarianGaze.Shift(t, trip);
                        Check(Math.Abs(next - shift) < .06f / fps, "przenoszenie ciężaru ciała");
                        shift = next;
                        last = look;
                    }
                }
        }

        // The landing goes dark, something comes closer, the doors close and it knocks.
        static void Fright(int fps)
        {
            var alarm = new MarianAlarm();
            var quiet = new MirrorFlicker(new System.Random(7));
            for (int test = 0; test < 2; ++test)
            {
                alarm.Reset();
                int starts = 0, ends = 0;
                var last = alarm.At(0f);
                float peak = 0f;
                for (int i = 0; i < fps * 30; ++i)
                {
                    float t = i / (float)fps, d = t - 2f;
                    bool dark = d >= 0f && d < (test == 0 ? 9f : 10.4f);
                    var omen = new Omen { Dark = dark, LampsOut = dark ? Math.Min(5, 1 + (int)(d / .7f)) : 0,
                        Place = dark && d > 4.5f ? Math.Min(4, (int)((d - 4.5f) / .8f)) : -1, Blackout = test == 1 && dark && d > 8.4f };
                    var doors = test == 0 && d > 7.6f ? LiftMotion.Phase.Closing : LiftMotion.Phase.Open;
                    if (alarm.Tick(t, quiet, omen, doors)) ++starts;
                    if (alarm.Over(t)) ++ends;
                    var now = alarm.At(t);
                    if (dark) Check(alarm.Busy(t), "strach w ciemnym korytarzu");
                    Check(Math.Abs(now.back - last.back) < 3.6f / fps + .001f && Math.Abs(now.look - last.look) < 4.4f / fps + .001f &&
                          Math.Abs(now.fear - last.fear) < 8.6f / fps + .001f, $"skok pozy strachu, próba {test}, {t:0.00} s");
                    peak = Math.Max(peak, now.fear);
                    last = now;
                }
                Check(starts == 1 && ends == 1 && peak > .9f, "przebieg strachu");
                Check(last.jolt + last.lamp + last.back + last.look + last.fear + last.relief == 0f, "koniec strachu");
            }
        }

        static void Ride(int fps)
        {
            var lift = new LiftMotion(8, 3.2f, 1f, 2f);
            var shift = TestPlan.Begin(TestEvent.MarianRide, lift);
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
