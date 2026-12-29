using System;
using System.Collections.Generic;

namespace Winda
{
    public enum GuestId { Marian, Helena, Businessman }

    public sealed class PassengerProfile
    {
        public readonly GuestId Id;
        public readonly int Home, Visit;
        internal readonly int FirstCall, RoomMinutes, VisitMinutes;
        public readonly string Name, Description, Habit, Routine, VisitLine;
        public readonly TestEvent Test;

        internal PassengerProfile(GuestId id, int home, int visit, string name, TestEvent test,
                                  int firstCall, int roomMinutes, int visitMinutes,
                                  string description, string habit, string routine, string visitLine)
        {
            Id = id;
            Home = home;
            Visit = visit;
            FirstCall = firstCall;
            RoomMinutes = roomMinutes;
            VisitMinutes = visitMinutes;
            Routine = routine;
            VisitLine = visitLine;
            Name = name;
            Test = test;
            Description = description;
            Habit = habit;
        }

        // Each outing ends back in the same room. Alternate a visit upstairs
        // with a trip to reception. The first call from the lobby counts as a return.
        internal int DestinationFrom(int landing, int trips) =>
            landing != Home ? Home : (trips + 1) / 2 % 2 == 0 ? 0 : Visit;
    }

    // One register for the book, the console and the night shift. Only the
    // individual shift owns mutable information about each passenger.
    public sealed class PassengerRoster
    {
        public static readonly IReadOnlyList<PassengerProfile> Sorted = Array.AsReadOnly(new[]
        {
            new PassengerProfile(GuestId.Marian, 2, 7, "Marian", TestEvent.MarianRide, 12, 31, 16,
                "Starszy pan z siwym wąsem. Nosi bordową kurtkę i aparat na szyi.",
                "Chodzi powoli. W kabinie zerka na numer piętra, potem spuszcza wzrok na aparat.",
                "Na parterze odbiera klucze. Z siódmego piętra fotografuje miasto.",
                "Na {0}, proszę. Z góry lepiej widać miasto."),
            new PassengerProfile(GuestId.Helena, 3, 5, "Helena", TestEvent.HelenaRide, 25, 38, 22,
                "Ciemne włosy do ramion, sukienka w drobne kwiaty i wełniany sweter.",
                "Po wejściu zerka na przyciski. Kiedy winda rusza, lekko przenosi ciężar na drugą nogę.",
                "Schodzi do recepcji po listy. Na piątym piętrze odwiedza siostrę.",
                "Do siostry, na {0}. Dziękuję."),
            new PassengerProfile(GuestId.Businessman, 4, 6, "Biznesmen", TestEvent.SuitRide, 0, 27, 19,
                "Elegancki gość w garniturze. Na nadgarstku nosi zegarek.",
                "Staje przy lustrze. W czasie jazdy rozgląda się po kabinie i sprawdza godzinę.",
                "Na szóstym piętrze ma spotkania. Na parter schodzi zadzwonić z recepcji.",
                "Na {0}. Mam tam spotkanie.")
        });

        internal sealed class Guest
        {
            public readonly PassengerProfile Profile;
            public int Landing, Trips, Line = -1;
            public int Due;
            public Guest(PassengerProfile profile)
            {
                Profile = profile;
                Landing = profile.Home;
                Due = profile.FirstCall;
            }
        }

        readonly List<Guest> guests = new List<Guest>();
        internal Guest Current { get; private set; }
        internal int Count => guests.Count;
        double minutes;
        internal int Minute => (int)minutes;
        internal int Destination => Current.Profile.DestinationFrom(Current.Landing, Current.Trips);
        internal void Tick(float seconds) => minutes += Math.Max(0f, seconds) * .5;
        internal void SkipIdle() => minutes = Math.Max(minutes, Current.Due);

        internal Guest Find(GuestId id)
        {
            foreach (var guest in guests)
                if (guest.Profile.Id == id) return guest;
            return null;
        }

        internal PassengerRoster(bool businessman, bool helena, bool marian)
        {
            foreach (var profile in Sorted)
            {
                if (profile.Id == GuestId.Businessman ? !businessman :
                    profile.Id == GuestId.Helena ? !helena : !marian) continue;
                var guest = new Guest(profile);
                guests.Add(guest);
                if (Current == null || profile.Id == GuestId.Businessman) Current = guest;
            }
            if (Current == null) throw new ArgumentException("Brak pasażerów.");
            Current.Landing = Current.Due = 0;
        }

        internal int NewLine(Random random)
        {
            // Keep each guest’s most recent line out of the rotation.
            int line = random.Next(PassengerLines.Count);
            for (int i = 0; i < PassengerLines.Count; ++i)
            {
                bool used = false;
                foreach (Guest guest in guests) used |= guest.Line == line;
                if (!used) break;
                line = (line + 1) % PassengerLines.Count;
            }
            return line;
        }

        internal void Arrive(int floor)
        {
            Current.Landing = floor;
            ++Current.Trips;
            // Count time at the destination from the real drop-off, not from
            // the request. Delays never move the passenger without the lift.
            var profile = Current.Profile;
            int stay = floor == profile.Home ? profile.RoomMinutes :
                       floor == profile.Visit ? profile.VisitMinutes : 10;
            Current.Due = Minute + stay;
        }

        internal void Next(Random random, bool needGesture)
        {
            // Serve the earliest outstanding call. Keep delayed requests and
            // break ties randomly. No immediate reboarding in a staffed hotel.
            Guest next = null;
            int tied = 0;
            foreach (var guest in guests)
            {
                if (guest == Current && Count > 1) continue;
                // Only Helena and the businessman have a subtle mirror gesture.
                if (needGesture && Count >= 3 && guest.Profile.Id == GuestId.Marian) continue;
                if (next != null && guest.Due > next.Due) continue;
                if (next == null || guest.Due < next.Due) tied = 0;
                if (random.Next(++tied) == 0) next = guest;
            }
            Current = next;
        }
    }
}
