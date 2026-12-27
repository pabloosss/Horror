using System;
using UnityEditor;
using UnityEngine;
using Phase = Winda.LiftMotion.Phase;

namespace Winda
{
    public static class LiftChecks
    {
        const int Count = 5;
        const float Spacing = 3.2f, Epsilon = .0001f;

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
