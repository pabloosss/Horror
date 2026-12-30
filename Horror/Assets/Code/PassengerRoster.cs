using System;
using System.Collections.Generic;

namespace Winda
{
    public enum GuestId { Marian, Helena, Businessman }

    public sealed class PassengerProfile
    {
        public readonly GuestId Id;
        public readonly int Home, Visit, Room;
        internal readonly int FirstCall, RoomMinutes, VisitMinutes;
        public readonly string Name, Description, Habit, Routine, VisitLine;
        public readonly TestEvent Test;

        internal PassengerProfile(GuestId id, int home, int visit, int room, string name, TestEvent test,
                                  int firstCall, int roomMinutes, int visitMinutes,
                                  string description, string habit, string routine, string visitLine)
        {
            Id = id;
            Home = home;
            Visit = visit;
            Room = room;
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
            new PassengerProfile(GuestId.Marian, 2, 7, 212, "Marian", TestEvent.MarianRide, 12, 31, 16,
                "Starszy pan z siwym wąsem. Nosi bordową kurtkę i aparat na szyi.",
                "Chodzi powoli. Sprawdza numer piętra, poprawia aparat. Gdy długo czeka, przypomina o sobie.",
                "Na parterze odbiera klucze. Z siódmego piętra fotografuje miasto.",
                "Na {0}, proszę. Z góry lepiej widać miasto."),
            new PassengerProfile(GuestId.Helena, 3, 5, 302, "Helena", TestEvent.HelenaRide, 25, 38, 22,
                "Ciemne włosy do ramion, sukienka w drobne kwiaty i wełniany sweter.",
                "Po wejściu zerka na przyciski. Kiedy winda rusza, lekko przenosi ciężar na drugą nogę.",
                "Schodzi do recepcji po listy. Na piątym piętrze odwiedza siostrę.",
                "Do siostry, na {0}. Dziękuję."),
            new PassengerProfile(GuestId.Businessman, 4, 6, 404, "Biznesmen", TestEvent.SuitRide, 0, 27, 19,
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

        // One guest starts the night in the lobby: the businessman or else the first in the book.
        internal static PassengerProfile First(Func<GuestId, bool> rides)
        {
            PassengerProfile first = null;
            foreach (var profile in Sorted)
                if (rides(profile.Id) && (first == null || profile.Id == GuestId.Businessman)) first = profile;
            return first;
        }

        internal PassengerRoster(bool businessman, bool helena, bool marian)
        {
            bool Rides(GuestId id) => id == GuestId.Businessman ? businessman : id == GuestId.Helena ? helena : marian;
            foreach (var profile in Sorted)
                if (Rides(profile.Id)) guests.Add(new Guest(profile));
            if (guests.Count == 0) throw new ArgumentException("Brak pasażerów.");
            Current = Find(First(Rides).Id);
            Current.Landing = Current.Due = 0;
        }

        // Somebody waits for the lift on this floor. The one on board does not call.
        internal bool Calls(int floor, bool aboard)
        {
            foreach (var guest in guests)
                if (guest.Landing == floor && guest.Due <= Minute && !(aboard && guest == Current)) return true;
            return false;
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

        internal void Next(Random random)
        {
            // Serve the earliest outstanding call. Keep delayed requests and
            // break ties randomly. No immediate reboarding in a staffed hotel.
            Guest next = null;
            int tied = 0;
            foreach (var guest in guests)
            {
                if (guest == Current && Count > 1) continue;
                if (next != null && guest.Due > next.Due) continue;
                if (next == null || guest.Due < next.Due) tied = 0;
                if (random.Next(++tied) == 0) next = guest;
            }
            Current = next;
        }
    }
}
