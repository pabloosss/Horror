using System;
using UnityEditor;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;
using Cue = Winda.MirrorCue.Phase;
using Hall = Winda.CorridorCue.Phase;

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
                Hold(Phase.Open, 3, true, .5f);
                Hold(Phase.Open, 3, false, .2f);
                Expect(Cue.Fading);
                Hold(Phase.Open, 3, false, 1f);
                Expect(Cue.Quiet);
                Hold(Phase.Moving, 0, true, 4f);
                Hold(Phase.Closing, 3, true, 1f);
                Hold(Phase.Moving, 3, true, 3.2f);
                Expect(Cue.Close);
                Hold(Phase.Moving, 3, true, 4f);
                Expect(Cue.Quiet);
                Hold(Phase.Closing, 3, false, 1f);
                Hold(Phase.Moving, 3, false, 2f);
                Hold(Phase.Closing, 1, false, .1f);
                Expect(Cue.Quiet);
            }
            Debug.Log("Sprawdzono reakcję na spojrzenie, odwrócenie głowy i zmianę piętra.");
        }

        [MenuItem("Hotel/Sprawdź potwora w korytarzu")]
        public static void CheckCorridor()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            {
                var cue = new CorridorCue(1, 4);
                float dt = 1f / fps;
                void Hold(Phase ride, int floor, bool looking, float seconds)
                {
                    for (int i = 0; i < Mathf.CeilToInt(seconds * fps); i++)
                        cue.Tick(dt, ride, floor, looking, false);
                }
                void Expect(Hall state, int steps = -1)
                {
                    if (cue.State != state || (steps >= 0 && cue.Steps != steps))
                        throw new InvalidOperationException($"Korytarz przy {fps} FPS. Oczekiwano {state}, jest {cue.State}.");
                }
                Hold(Phase.Open, 0, true, 1f);
                Expect(Hall.Quiet);
                cue.Tick(dt, Phase.Open, 0, true, true);
                Expect(Hall.Waiting);
                Hold(Phase.Closing, 0, false, .1f);
                Expect(Hall.Quiet);
                Hold(Phase.Moving, 1, true, 2f);
                Expect(Hall.Quiet);
                Hold(Phase.Opening, 1, true, 1f);
                Hold(Phase.Open, 1, false, 4f);
                Expect(Hall.Waiting);
                Hold(Phase.Open, 1, true, 1.5f);
                Expect(Hall.Running);
                Hold(Phase.Open, 1, true, .82f);
                Expect(Hall.Reach);
                Hold(Phase.Open, 1, true, 4f);
                Expect(Hall.Quiet);
                Hold(Phase.Moving, 4, false, 1f);
                Hold(Phase.Open, 4, false, 2f);
                Expect(Hall.Stalking, 0);
                for (int step = 1; step <= 2; step++)
                {
                    Hold(Phase.Open, 4, true, .6f);
                    Hold(Phase.Open, 4, false, 2f);
                    Expect(Hall.Stalking, step);
                }
                Hold(Phase.Open, 4, true, 3f);
                Expect(Hall.Quiet);
            }
            Debug.Log("Sprawdzono bieg, dwa podejścia poza kadrem i przerwanie zdarzenia.");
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
