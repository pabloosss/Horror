using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Winda
{
    public enum GuestId { Marian, Helena, Businessman }

    // The body of a guest who needs no script of his own, see WalkingGuest.
    // The model has the clips Wejscie, Postoj and Wyjscie and a texture with the ending _Kolor.
    public sealed class GuestFigure
    {
        public string Model;
        // Where he stands in the cabin during the ride.
        public Vector3 Mark;
        // On the passenger page of the menu: next to the panel, turned towards the player.
        public Vector3 Stage = new Vector3(.84f, 0f, .18f);
        public float StageTurn = 116f;
        // Rhythm of the feet in the clips and the sound of the shoes.
        public float StepSeconds = .44f, StepPitch = 1.04f, StepVolume = .28f;
    }

    // The local voice for lines without a recording. Windows does not always have both voices.
    public readonly struct GuestVoice
    {
        public readonly bool Female;
        // Pitch of the right voice and of the only one that was found.
        public readonly float Pitch, SparePitch;
        public GuestVoice(bool female, float pitch, float sparePitch)
        {
            Female = female;
            Pitch = pitch;
            SparePitch = sparePitch;
        }
    }

    // Everything that makes one guest different from the others. The book, the menu, the console,
    // the shift and the tests read the same card.
    public sealed class PassengerProfile
    {
        public GuestId Id { get; internal set; }
        public string Name { get; internal set; }
        public int Room { get; internal set; }
        // The floor of the room and the floor he visits in the evening.
        public int Home { get; internal set; }
        public int Visit { get; internal set; }
        // Number of his ride in the console K.
        public TestEvent Test { get; internal set; }

        // Minutes after 22:00 and minutes spent behind the door. A guest with the first call at 0
        // waits in the lobby when the shift begins.
        internal int FirstCall { get; set; }
        internal int RoomMinutes { get; set; }
        internal int VisitMinutes { get; set; }

        public string Description { get; internal set; }
        public string Habit { get; internal set; }
        public string Routine { get; internal set; }

        // {0} is the number of the floor in words. VisitLine is said only on the way to Visit.
        public string VisitLine { get; internal set; }
        // His own sentences. Without them he shares the common ones from PassengerLines.
        internal (string request, string reminder, string thanks)[] Lines { get; set; }
        // Whole sentences that have been recorded and their files in Resources.
        internal (string line, string clip)[] Recordings { get; set; } = new (string, string)[0];
        public GuestVoice Voice { get; internal set; }

        public Walk Walk { get; internal set; }
        // Empty for Marian and the businessman, who have their own scripts.
        public GuestFigure Figure { get; internal set; }

        // The name inside a sentence.
        string mention;
        public string Mention { get => mention ?? Name; internal set => mention = value; }
        // Help in the console. Without it the player learns only where the guest is going.
        internal string TestHint { get; set; }
        internal string TestRoute { get; set; }

        // Each outing ends back in the same room. Alternate a visit upstairs
        // with a trip to reception. The first call from the lobby counts as a return.
        internal int DestinationFrom(int landing, int trips) =>
            landing != Home ? Home : (trips + 1) / 2 % 2 == 0 ? 0 : Visit;
    }

    // One register for the book, the console and the night shift. Only the
    // individual shift owns mutable information about each passenger.
    // „Nowy pasażer” in Postacie.md tells how to add somebody.
    public sealed class PassengerRoster
    {
        static readonly PassengerProfile[] Hotel =
        {
            new PassengerProfile
            {
                Id = GuestId.Marian, Name = "Marian", Room = 212, Home = 2, Visit = 7, Test = TestEvent.MarianRide,
                FirstCall = 12, RoomMinutes = 31, VisitMinutes = 16,
                Description = "Starszy pan z siwym wąsem. Nosi bordową kurtkę i aparat na szyi.",
                Habit = "Chodzi powoli. Sprawdza numer piętra, poprawia aparat. Gdy długo czeka, przypomina o sobie.",
                Routine = "Na parterze odbiera klucze. Z siódmego piętra fotografuje miasto.",
                VisitLine = "Na {0}, proszę. Z góry lepiej widać miasto.",
                Walk = new Walk(NightShift.MarianDuration, NightShift.MarianDuration), Voice = new GuestVoice(false, .93f, .83f),
                TestRoute = "0  /  2  /  7", TestHint = "Po prośbie poczekaj 10 s lub pomyl piętro.\nK → Przemiana → Migotanie światła"
            },
            new PassengerProfile
            {
                Id = GuestId.Helena, Name = "Helena", Room = 302, Home = 3, Visit = 5, Test = TestEvent.HelenaRide,
                FirstCall = 25, RoomMinutes = 38, VisitMinutes = 22,
                Description = "Ciemne włosy do ramion, sukienka w drobne kwiaty i wełniany sweter.",
                Habit = "Po wejściu zerka na przyciski. Kiedy winda rusza, lekko przenosi ciężar na drugą nogę.",
                Routine = "Schodzi do recepcji po listy. Na piątym piętrze odwiedza siostrę.",
                VisitLine = "Do siostry, na {0}. Dziękuję.",
                Walk = new Walk(3.6f, 3.6f, 1f), Voice = new GuestVoice(true, 1f, 1f),
                Figure = new GuestFigure { Model = "Helena/Helena", Mark = new Vector3(-.37f, 0f, .02f) }
            },
            new PassengerProfile
            {
                Id = GuestId.Businessman, Name = "Biznesmen", Mention = "biznesmen", Room = 404, Home = 4, Visit = 6, Test = TestEvent.SuitRide,
                FirstCall = 0, RoomMinutes = 27, VisitMinutes = 19,
                Description = "Elegancki gość w garniturze. Na nadgarstku nosi zegarek.",
                Habit = "Staje przy lustrze. W czasie jazdy rozgląda się po kabinie i sprawdza godzinę.",
                Routine = "Na szóstym piętrze ma spotkania. Na parter schodzi zadzwonić z recepcji.",
                VisitLine = "Na {0}. Mam tam spotkanie.",
                Recordings = new[] { ("Dobry wieczór. Na czwarte, proszę.", "Audio/biz_01") },
                Walk = new Walk(4.4f, 4.4f), Voice = new GuestVoice(false, .98f, .86f)
            }
        };

        public static IReadOnlyList<PassengerProfile> Sorted { get; private set; } = Array.AsReadOnly(Hotel);

#if UNITY_EDITOR
        // Checks invite somebody new for a moment, to be sure that a card is all he needs.
        internal static void Rehearse(PassengerProfile guest)
        {
            var list = new List<PassengerProfile>(Hotel);
            if (guest != null) list.Add(guest);
            Sorted = list.AsReadOnly();
        }
#endif

        internal static PassengerProfile Profile(GuestId id)
        {
            foreach (var profile in Sorted)
                if (profile.Id == id) return profile;
            throw new ArgumentException("Brak karty gościa " + id + ".");
        }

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

        // One guest starts the night in the lobby: the one who comes at 22:00 or else the first in the book.
        internal static PassengerProfile First(Func<GuestId, bool> rides)
        {
            PassengerProfile first = null;
            foreach (var profile in Sorted)
                if (rides(profile.Id) && (first == null || profile.FirstCall == 0 && first.FirstCall > 0)) first = profile;
            return first;
        }

        internal PassengerRoster(ICollection<GuestId> tonight)
        {
            foreach (var profile in Sorted)
                if (tonight.Contains(profile.Id)) guests.Add(new Guest(profile));
            if (guests.Count == 0) throw new ArgumentException("Brak pasażerów.");
            Current = Find(First(tonight.Contains).Id);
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
