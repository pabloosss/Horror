using System;
using UnityEditor;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;
using Cue = Winda.MirrorCue.Phase;
using Hall = Winda.CorridorCue.Phase;
using Guest = Winda.HelenaCue.Phase;

namespace Winda
{
    public static class LiftChecks
    {
        const int Count = 5;
        const float Spacing = 3.2f, Epsilon = .0001f;

        [MenuItem("Hotel/Sprawdź model gracza")]
        public static void CheckAvatar()
        {
            foreach (int pitch in new[] { -62, -24, -5, 0, 4, 24, 60 })
            for (int yaw = -180; yaw <= 180; yaw += 2)
            {
                Quaternion aim = Quaternion.Euler(pitch, yaw, 0f);
                OperatorAvatar.Solve(aim, out var body, out var face, out var eye);
                Quaternion rotation = Quaternion.Inverse(body) * face;
                Vector3 pivot = OperatorAvatar.Neck - rotation * OperatorAvatar.Neck;
                Vector3 point = body * (pivot + rotation * OperatorAvatar.Eyes);
                Vector3 forward = Quaternion.Euler(Mathf.Clamp(pitch, -24, 24), yaw, 0f) * Vector3.forward;
                if ((point - eye).sqrMagnitude > 1e-8f ||
                    Vector3.Dot(face * Vector3.back, forward) < .9999f ||
                    Vector3.Angle(body * Vector3.back, face * Vector3.back) > 40.1f)
                    throw new InvalidOperationException($"Błędna pozycja operatora przy obrocie {yaw} i pochyleniu {pitch}.");
            }
            Debug.Log("Sprawdzono oś obrotu głowy, kierunek spojrzenia i pozycję oczu.");
        }

        [MenuItem("Hotel/Sprawdź gest biznesmena")]
        public static void CheckWatch()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var watch = new WatchGesture();
                float dt = 1f / fps;
                void Advance(float seconds)
                {
                    for (int i = 0; i < Mathf.RoundToInt(seconds * fps); i++)
                        watch.Tick(dt, false);
                }
                void AtRest()
                {
                    if (watch.Playing || watch.Arm != 0f || watch.Glance != 0f || watch.Stare != 0f)
                        throw new InvalidOperationException($"Biznesmen nie wrócił do pozycji spoczynkowej przy {fps} FPS.");
                }
                AtRest();
                watch.Start(3f);
                Advance(1.5f);
                if (watch.Arm < .99f || watch.Glance < .99f || watch.Stare < .99f)
                    throw new InvalidOperationException("Sprawdź synchronizację ręki i spojrzeń.");
                Advance(2.85f);
                if (watch.Stare <= watch.Glance || watch.Arm >= 1f)
                    throw new InvalidOperationException("Odbicie za wcześnie odwraca wzrok.");
                Advance(1f);
                AtRest();
                foreach (float phase in new[] { .2f, .8f, 2f, 4.6f })
                {
                    watch.Start(3f);
                    Advance(phase);
                    watch.Tick(dt, true);
                    Advance(.8f);
                    AtRest();
                }
            }
            Debug.Log("Sprawdzono gest, spojrzenie w lustrze i przerwanie gestu przez Zmiennika.");
        }

        [MenuItem("Hotel/Sprawdź zdarzenie w lustrze")]
        public static void CheckMirror()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new MirrorCue(3);
                void Expect(Cue wanted)
                {
                    if (cue.State != wanted)
                        throw new InvalidOperationException($"Lustro, {fps} FPS. Oczekiwano {wanted}, otrzymano {cue.State}.");
                }
                void Hold(Phase ride, int target, bool watching, float seconds)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds * fps); i++)
                        cue.Tick(1f / fps, ride, target, watching);
                }
                Hold(Phase.Moving, 4, true, 6f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, true, 1f);
                Expect(Cue.Quiet);
                Hold(Phase.Moving, 3, false, .6f);
                Expect(Cue.Knocking);
                Hold(Phase.Moving, 3, false, 1f);
                Hold(Phase.Open, 3, false, 2f);
                Expect(Cue.Distant);
                Hold(Phase.Open, 3, true, .1f);
                Hold(Phase.Open, 3, false, .5f);
                Expect(Cue.Distant);
                if (cue.Seen) throw new InvalidOperationException("Przelotne spojrzenie nie powinno wystarczyć.");
                Hold(Phase.Open, 3, true, .8f);
                Hold(Phase.Open, 3, false, .12f);
                Expect(Cue.Distant);
                Hold(Phase.Open, 3, false, 1.5f);
                Expect(Cue.Missing);
                Hold(Phase.Open, 3, true, .1f);
                Expect(Cue.Missing);
                Hold(Phase.Open, 3, true, .3f);
                Expect(Cue.Close);
                if (cue.AnswerKnocks) throw new InvalidOperationException("Pierwsze spotkanie ma pokazać dłoń na tafli.");
                Hold(Phase.Open, 3, false, .3f);
                Expect(Cue.Fading);
                Hold(Phase.Open, 3, false, 1f);
                Expect(Cue.Quiet);

                // A full second ride with uninterrupted eye contact has a longer empty beat.
                Hold(Phase.Moving, 0, true, 4f);
                Hold(Phase.Closing, 3, true, 1f);
                Hold(Phase.Moving, 3, true, 3.4f);
                Expect(Cue.Distant);
                Hold(Phase.Moving, 3, true, .8f);
                Expect(Cue.Missing);
                Hold(Phase.Opening, 3, true, 1f);
                Expect(Cue.Close);
                if (!cue.AnswerKnocks) throw new InvalidOperationException("Przy powrocie zjawa powinna odpowiedzieć pukaniem.");
                Hold(Phase.Open, 3, true, 4f);
                Expect(Cue.Quiet);

                // Ignore the knock entirely, then refuse to look back, then interrupt the close-up.
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, false, 2f);
                Hold(Phase.Open, 3, false, 20f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, true, 2f);
                Hold(Phase.Open, 3, false, 10f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, true, 2f);
                Hold(Phase.Open, 3, true, 2.2f);
                Expect(Cue.Close);
                Hold(Phase.Closing, 1, false, .1f);
                Expect(Cue.Quiet);
            }
            Debug.Log("Sprawdzono dwa warianty lustra, powrót spojrzenia, pominięcie i przerwanie przy 24, 60 i 144 FPS.");
        }

        [MenuItem("Hotel/Sprawdź kurs Heleny")]
        public static void CheckHelena()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var lift = new LiftMotion(Count, Spacing, 1f, 2f);
                var cue = new HelenaCue();
                float dt = 1f / fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException(
                        $"Helena, {fps} FPS, {lift.Current} → {lift.Target}, {lift.State}, {cue.State}, {cue.Time:F3} s.");
                }
                void Frame(bool watch = true)
                {
                    lift.Tick(dt);
                    cue.Tick(dt, lift, watch);
                    if (cue.State == Guest.Boarding || cue.State == Guest.Exiting)
                        Check(lift.State == Phase.Open && lift.DoorOpen == 1f);
                    if (cue.State == Guest.Farewell)
                        Check(lift.State == Phase.Closing && lift.Height == 0f);
                    if (cue.State != Guest.Riding) Check(cue.Gaze == 0f);
                }
                void Arrive(int floor, Guest state)
                {
                    for (int i = 0; i < fps * 12 && lift.State != Phase.Open; ++i) Frame();
                    Check(lift.State == Phase.Open && lift.Current == floor && cue.State == state);
                }
                void Wait(Guest phase, float seconds)
                {
                    int frames = 0;
                    while (cue.State == phase && frames < fps * 6) { Frame(); ++frames; }
                    Check(cue.State != phase && Math.Abs(frames * dt - seconds) <= dt + Epsilon);
                }

                // Passing floor 3 or arriving from upstairs must leave the porter available.
                foreach (int floor in new[] { 4, 3, 0 })
                {
                    Check(cue.Select(lift, floor) && !cue.Active);
                    Arrive(floor, Guest.Quiet);
                }
                Check(cue.Select(lift, 3) && cue.State == Guest.Reserved);
                Arrive(3, Guest.Boarding);
                Wait(Guest.Boarding, HelenaCue.BoardingSeconds);
                Check(cue.State == Guest.Riding && lift.State == Phase.Open);
                for (int i = 0; i < fps * 3; ++i) Frame();
                Check(cue.Gaze < HelenaCue.Threshold);
                Frame(false);
                Check(cue.Gaze == 0f && cue.Select(lift, 0));
                for (int i = 1; i < fps * HelenaCue.Threshold; ++i) Frame();
                Check(cue.Gaze < HelenaCue.Threshold);
                Frame();
                Check(cue.Gaze >= HelenaCue.Threshold && lift.State == Phase.Moving);
                Frame(false);
                Check(cue.Gaze == 0f);
                Arrive(0, Guest.Exiting);
                Wait(Guest.Exiting, HelenaCue.ExitSeconds);
                Wait(Guest.Farewell, 1f);
                Check(!cue.Active && lift.State == Phase.Closed && lift.DoorOpen == 0f);
                Check(cue.Select(lift, 0) && lift.State == Phase.Opening);
                Arrive(0, Guest.Quiet);

                // A quick selection waits for the passenger. The last valid request wins.
                Check(cue.Select(lift, 3) && cue.State == Guest.Reserved);
                Arrive(3, Guest.Boarding);
                Check(cue.Select(lift, 1) && cue.Select(lift, 2));
                Check(!cue.Select(lift, 3) && !cue.Select(lift, Count) && cue.Queued == 2);
                Wait(Guest.Boarding, HelenaCue.BoardingSeconds);
                Check(cue.Queued == -1 && lift.Target == 2 && lift.State == Phase.Closing);
                Arrive(2, Guest.Riding);
                Check(cue.Select(lift, 0));
                Arrive(0, Guest.Exiting);
                Check(cue.Select(lift, 4));
                Wait(Guest.Exiting, HelenaCue.ExitSeconds);
                Check(!cue.Select(lift, 0) && cue.Queued == 4 && cue.Select(lift, 3));
                Wait(Guest.Farewell, 1f);
                Check(cue.State == Guest.Reserved && lift.State == Phase.Moving &&
                    lift.DoorOpen == 0f && cue.Queued == -1);
                Arrive(3, Guest.Boarding);
            }
            Debug.Log("Sprawdzono wejście Heleny, próg spojrzenia, reset, przystanek pośredni, kolejkę i finał.");
        }

        [MenuItem("Hotel/Sprawdź przebieg na parterze")]
        public static void CheckPassage()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new RoomPassageCue();
                const Phase open = Phase.Open;
                float dt = 1f/fps;
                void Check(bool ok)
                {
                    if (!ok) throw new InvalidOperationException($"Przebieg 01–02, {fps} FPS, czas {cue.Time:F3} s.");
                }
                void Advance(float seconds, bool watch)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds*fps); ++i)
                        cue.Tick(dt,open,0,watch,false,false);
                }
                Advance(5f,true);
                Check(!cue.Active);
                foreach (bool right in new[] { true, false })
                {
                    cue.Tick(dt,Phase.Moving,0,true,false,false);
                    cue.Tick(dt,Phase.Opening,0,true,false,false);
                    Advance(2f,false);
                    Advance(.42f,true);
                    Check(!cue.Active);
                    Advance(.23f,true);
                    Check(cue.Active && cue.ToRight == right);
                    float last = cue.X;
                    int count = 0, contacts = 0;
                    while (cue.Active && count++ < fps*5)
                    {
                        cue.Tick(dt,open,0,false,false,false);
                        if (!cue.Visible) continue;
                        Check((cue.X-last)*(right ? 1f : -1f) > 0);
                        last = cue.X;
                        if (Math.Abs(cue.X + 1.57f) < .74f) Check(cue.Opening(false) > .99f);
                        if (Math.Abs(cue.X - 1.17f) < .74f) Check(cue.Opening(true) > .99f);
                        Check(cue.Contacts >= contacts && cue.Contacts <= contacts+1);
                        contacts = cue.Contacts;
                    }
                    Check(!cue.Active && contacts == 6 && (right ? last > 2.85f : last < -3.25f));
                    Advance(8f,true);
                    Check(!cue.Active && cue.Opening(false) == 0 && cue.Opening(true) == 0);
                }
                cue.Tick(dt,open,0,true,true,true);
                Check(!cue.Active);
                cue.Tick(dt,open,0,true,true,false);
                Advance(1.6f,true);
                Check(cue.Visible);
                cue.Tick(dt,Phase.Closing,0,true,false,false);
                Check(!cue.Active && !cue.Visible && cue.Opening(true) == 0 && cue.Opening(false) == 0);
                cue.Tick(dt,open,1,true,true,false);
                Check(!cue.Active);
                cue.Tick(dt,Phase.Moving,0,true,false,false);
                Advance(20f,false);
                Advance(2f,true);
                Check(!cue.Active);
            }
            Debug.Log("Sprawdzono obie strony przebiegu, otwieranie drzwi, sześć kroków, przerwanie i pominięcie.");
        }

        [MenuItem("Hotel/Sprawdź potwora w korytarzu")]
        public static void CheckCorridor()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new CorridorCue(1, 4);
                float dt = 1f / fps;
                void Hold(Phase ride, int floor, bool looking, float seconds, bool mirror = false)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds * fps); i++)
                        cue.Tick(dt, ride, floor, looking, false, mirror);
                }
                void Expect(Hall state, int steps = -1)
                {
                    if (cue.State != state || (steps >= 0 && cue.Steps != steps))
                        throw new InvalidOperationException($"Korytarz przy {fps} FPS. Oczekiwano {state}/{steps}, jest {cue.State}/{cue.Steps}.");
                }
                void Arrive(int floor)
                {
                    Hold(Phase.Closing, floor, false, .2f);
                    Hold(Phase.Moving, floor, true, 1f);
                    Expect(Hall.Quiet);
                    Hold(Phase.Opening, floor, true, 1f);
                }
                Hold(Phase.Open, 0, true, 1f);
                Expect(Hall.Quiet);
                cue.Tick(dt, Phase.Open, 0, true, true);
                Expect(Hall.Waiting);
                Arrive(1);
                Hold(Phase.Open, 1, false, 3f);
                Expect(Hall.Waiting);
                Hold(Phase.Open, 1, true, 1.8f);
                Expect(Hall.Running);
                float previous = cue.Depth;
                for (int frame = 0; frame < 2*fps && cue.State == Hall.Running; frame++)
                {
                    cue.Tick(dt, Phase.Open, 1, true, false);
                    if (cue.Depth > previous || cue.Depth < CorridorCue.Threshold)
                        throw new InvalidOperationException("Błędny kierunek szarży.");
                    previous = cue.Depth;
                }
                Expect(Hall.Reach);
                Hold(Phase.Open, 1, true, .34f);
                if (cue.Strike < .99f) throw new InvalidOperationException("Brak sięgnięcia nad progiem.");
                Hold(Phase.Open, 1, true, 2f);
                Expect(Hall.Quiet);

                foreach (bool spider in new[] { true, false })
                {
                    Arrive(2);
                    Expect(Hall.Pair, 0);
                    if (cue.SpiderInHall != spider) throw new InvalidOperationException("Brak zamiany ról.");
                    Hold(Phase.Open, 2, true, .9f);
                    Expect(Hall.Pair, 1);
                    Hold(Phase.Open, 2, false, 2.1f, true);
                    Expect(Hall.Pair, 2);
                    Hold(Phase.Open, 2, true, .31f);
                    Expect(Hall.Approach);
                    int contacts = 0;
                    for (int i = 0; i < 3*fps && cue.State == Hall.Approach; i++)
                    {
                        if (cue.PlantCount != contacts)
                        {
                            if (cue.PlantCount != contacts + 1) throw new InvalidOperationException("Pominięty krok.");
                            ++contacts;
                        }
                        cue.Tick(dt, Phase.Open, 2, true, false);
                    }
                    Expect(Hall.Reach);
                    if (contacts != 6) throw new InvalidOperationException("Niewłaściwa liczba kroków przed progiem.");
                    Hold(Phase.Open, 2, true, 2f);
                    Expect(Hall.Quiet);
                }
                Arrive(2);
                Hold(Phase.Open, 2, true, 6.5f);
                Expect(Hall.Approach);
                Arrive(2);
                Hold(Phase.Open, 2, true, 1f);
                Hold(Phase.Open, 2, false, .76f, true);
                Hold(Phase.Open, 2, true, .62f);
                Expect(Hall.Approach);

                foreach (bool turn in new[] { false, true })
                {
                    Arrive(4);
                    for (int step = 1; step <= 2; step++)
                    {
                        Hold(Phase.Open, 4, true, .6f);
                        Hold(Phase.Open, 4, false, 2f, true);
                        Expect(Hall.Stalking, step);
                    }
                    Hold(Phase.Open, 4, true, .55f);
                    Hold(Phase.Open, 4, !turn, .41f, turn);
                    if (cue.Reflected != turn) throw new InvalidOperationException("Nieprawidłowy finał przy lustrze.");
                    Hold(Phase.Open, 4, !turn, 3f, turn);
                    Expect(Hall.Quiet);
                }
            }
            Debug.Log("Sprawdzono szarżę, zamianę postaci, siedem kroków i oba finały na piętrze 4.");
        }

        [MenuItem("Hotel/Sprawdź ruch windy")]
        public static void CheckMotion()
        {
            for (int from = 0; from < Count; ++from)
            for (int to = 0; to < Count; ++to)
            {
                if (from == to) continue;
                float reference = Ride(from, to, 144);
                foreach (int fps in new[] { 24, 60 })
                    if (Math.Abs(Ride(from, to, fps) - reference) > 1f / fps + 1f / 144)
                        throw new InvalidOperationException($"Czas kursu {from} → {to} zależy od liczby klatek.");
            }
            Debug.Log("Winda przeszła test 20 tras przy 24, 60 i 144 FPS.");
        }

        static float Ride(int from, int to, int fps)
        {
            var lift = new LiftMotion(Count, Spacing, 1f, 2f);
            void Check(bool ok, string issue)
            {
                if (!ok) throw new InvalidOperationException($"Winda {from} → {to}, {fps} FPS, {lift.State}. {issue}");
            }
            void At(int floor) => Check(lift.State == Phase.Open && lift.Current == floor &&
                lift.Target == floor && Math.Abs(lift.Height - floor * Spacing) < Epsilon &&
                lift.DoorOpen == 1, "Nieprawidłowy postój.");

            At(0);
            if (from != 0)
            {
                Check(lift.Select(from), "Nie przyjęto wezwania.");
                lift.Tick(30f);
            }
            At(from);
            Check(!lift.Select(-1) && !lift.Select(Count) && !lift.Select(from), "Przyjęto błędny wybór.");
            Check(lift.Select(to) && lift.State == Phase.Closing, "Drzwi nie rozpoczęły zamykania.");

            int frames = 0;
            bool moved = false, opened = false;
            while (lift.State != Phase.Open)
            {
                Check(++frames <= 30 * fps, "Przekroczony czas jazdy.");
                Check(!lift.Select((to + 1) % Count) && lift.Target == to, "Zmieniono cel podczas kursu.");
                float y = lift.Height, door = lift.DoorOpen;
                lift.Tick(1f / fps);
                Check(lift.DoorOpen >= 0 && lift.DoorOpen <= 1, "Drzwi poza zakresem.");
                Check(Math.Abs(lift.Height - lift.Current * Spacing) <= Spacing / 2 + Epsilon,
                    "Wskaźnik nie odpowiada położeniu kabiny.");
                Check((lift.Height - y) * Math.Sign(to - from) >= -Epsilon, "Kabina zmieniła kierunek.");
                if (lift.State == Phase.Moving)
                {
                    moved = true;
                    Check(!opened && lift.DoorOpen == 0, "Ruch przy otwartych drzwiach.");
                }
                else
                {
                    bool closing = lift.State == Phase.Closing;
                    opened |= !closing;
                    Check(closing ? !moved && lift.DoorOpen <= door : moved && lift.DoorOpen >= door,
                        "Nieprawidłowy cykl drzwi.");
                    Check(Math.Abs(lift.Height - (closing ? from : to) * Spacing) < Epsilon,
                        "Drzwi pracują poza przystankiem.");
                }
            }
            At(to);
            return (float)frames / fps;
        }
    }
}
