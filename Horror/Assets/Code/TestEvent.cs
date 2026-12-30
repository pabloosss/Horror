using System.Collections.Generic;
using System.Linq;

namespace Winda
{
    // Keep the familiar console numbers for the three passenger routes.
    public enum TestEvent { None = 0, MarianRide = 24, HelenaRide = 25, SuitRide = 26, MirrorFlicker = 27, HauntedPaintings = 28, DarkCorridor = 29 }

    public static class TestPlan
    {
        // Set to false to restore the normal shift, all console entries and guest cards.
        public static readonly bool MarianOnly = true;
        public static readonly IReadOnlyList<PassengerProfile> Guests = MarianOnly
            ? new[] { PassengerRoster.Sorted.Single(p => p.Id == GuestId.Marian) }
            : PassengerRoster.Sorted;

        public static TestEvent ForStation(TestEvent requested) =>
            MarianOnly && !WithMarian(requested) ? TestEvent.MarianRide : requested;

        // Events that need only Marian in the lift.
        static bool WithMarian(TestEvent id) =>
            id == TestEvent.MirrorFlicker || id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor;

        public static NightShift Begin(TestEvent id, LiftMotion lift, BusinessCue man, HelenaCue woman, bool hasMan,
                                       bool hasMarian = true)
        {
            // K24 runs the full schedule with Marian as its sole occupant.
            if (id == TestEvent.MarianRide && hasMarian)
                return new NightShift(lift, null, null, new System.Random(24), hasMarian: true);
            // The landing events need open doors, so Marian rides his whole schedule.
            if ((id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor) && hasMarian)
                return new NightShift(lift, null, null, new System.Random((int)id), hasMarian: true);
            if (id == TestEvent.MirrorFlicker && hasMarian)
                return new NightShift(lift, null, null, new System.Random(27), id, hasMarian: true);
            if (id == TestEvent.HelenaRide && woman != null)
                return new NightShift(lift, null, woman, new System.Random(25), id);
            if (id == TestEvent.SuitRide && hasMan && man != null)
                return new NightShift(lift, man, null, new System.Random(26), id);
            return null;
        }
    }
}
