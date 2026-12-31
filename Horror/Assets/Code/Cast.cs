using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // Who uses the lift tonight. Chosen in the menu and kept between sessions. Only Marian at first.
    public static class Cast
    {
        const string Key = "Zmiennik.Pasazerowie";
        // One bit for every guest, in the order of GuestId.
        internal const int MarianAlone = 1 << (int)GuestId.Marian;
        internal static int Everyone
        {
            get
            {
                int all = 0;
                foreach (var profile in PassengerRoster.Sorted) all |= 1 << (int)profile.Id;
                return all;
            }
        }
        internal static int Riding { get; set; } = MarianAlone;

        public static bool Rides(GuestId id) => (Riding & 1 << (int)id) != 0;

        public static void Load()
        {
            int saved = PlayerPrefs.GetInt(Key, MarianAlone) & Everyone;
            Riding = saved != 0 ? saved : MarianAlone;
        }

        internal static int With(int riding, GuestId id, bool rides) =>
            rides ? riding | 1 << (int)id : riding & ~(1 << (int)id);

        // Returns false for the last guest, because an empty night has nobody to drive.
        public static bool Set(GuestId id, bool rides)
        {
            int changed = With(Riding, id, rides);
            if (changed == 0) return false;
            Riding = changed;
            PlayerPrefs.SetInt(Key, Riding);
            return true;
        }

        public static IReadOnlyList<PassengerProfile> Guests
        {
            get
            {
                var list = new List<PassengerProfile>();
                foreach (var profile in PassengerRoster.Sorted)
                    if (Rides(profile.Id)) list.Add(profile);
                return list;
            }
        }

        // „Marian”, „Marian i Helena”, „Marian, Helena i biznesmen”.
        public static string Names
        {
            get
            {
                var guests = Guests;
                string line = "";
                for (int i = 0; i < guests.Count; ++i)
                    line += (i == 0 ? "" : i == guests.Count - 1 ? " i " : ", ") + guests[i].Mention;
                return line;
            }
        }

        public static string Summary => "Od 22:00. Tej nocy " + (Guests.Count == 1 ? "jeździ " : "jeżdżą ") + Names;

        // What this guest does tonight, in one sentence.
        public static string Tonight(PassengerProfile guest) =>
            !Rides(guest.Id) ? $"Zostaje w pokoju {guest.Room}." :
            PassengerRoster.First(Rides) == guest ? "O 22:00 czeka na parterze." :
            $"Około {NightShift.Clock(guest.FirstCall)} wezwie windę na piętro {guest.Home}.";
    }
}
