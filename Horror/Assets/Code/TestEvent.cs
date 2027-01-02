using System;
using System.Collections.Generic;

namespace Winda
{
    // Keep the familiar console numbers for the three passenger routes.
    public enum TestEvent
    {
        None = 0, MarianRide = 24, HelenaRide = 25, SuitRide = 26, MirrorFlicker = 27,
        HauntedPaintings = 28, DarkCorridor = 29, RoofSteps = 30, ExtraPassenger = 31,
        Basement = 32, GlassBreath = 33, Blackout = 34, BehindYou = 35, MirrorDelay = 36, RoguePanel = 37,
        SpiderClimb = 40, SpiderHang = 44, SpiderReflection = 45, SpiderPry = 46,
        SpiderCharge = 47, SpiderFreeze = 48, SpiderCrossing = 49, SpiderShoulder = 50,
        SpiderCorpse = 51, SpiderCeiling = 52, SpiderDark = 53, SpiderAttack = 54,
        SpiderFingers = 55, SpiderQueue = 56, SpiderPeek = 57, SpiderMimic = 58,
        SpiderPanel = 59, SpiderFeint = 60, SpiderScratch = 61, SpiderNeck = 62,
        SpiderCloser = 63, SpiderCoat = 64, SpiderRace = 65, SpiderLastStep = 66,
        SpiderKnock = 67, SpiderTouch = 68, SpiderEyes = 69, SpiderWatcher = 70,
        SpiderTooLate = 71, SpiderPassenger = 72, SpiderBow = 73, SpiderTake = 74,
        SpiderThreshold = 75, SpiderTrail = 76, SpiderEcho = 77,
        SpiderLimp = 78, SpiderHide = 79, SpiderEavesdrop = 80,
        SpiderScars = 81, SpiderInverted = 82, SpiderFlee = 83,
        SpiderBackwards = 84, SpiderPull = 85, SpiderHunt = 86,
        OdnozeCeiling = 87, OdnozeRush = 88, OdnozeBlind = 89,
        OdnozeDead = 90, OdnozePry = 91, OdnozeDrop = 92, OdnozeFlee = 93,
        OdnozeMirror = 94, OdnozeWatcher = 95
    }

    public static class TestPlan
    {
        // The night with Marian alone runs as test 24. The menu can add the other guests, see Cast.
        public static bool MarianOnly => Cast.Riding == Cast.MarianAlone;
        public static IReadOnlyList<PassengerProfile> Guests => Cast.Guests;

        public static TestEvent ForStation(TestEvent requested) =>
            MarianOnly && !WithMarian(requested) ? TestEvent.MarianRide : requested;

        // Events that need only Marian in the lift.
        static bool WithMarian(TestEvent id) =>
            OdnozeEvent.Supports(id) || SpiderDirector.Supports(id) || RideScares.Supports(id) || id == TestEvent.MirrorFlicker || id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor;

        // `comes` tells whether the guest has a model and can walk into the lift. `seed` changes the details
        // of the event, never the guests or their lines.
        public static NightShift Begin(TestEvent id, LiftMotion lift, Func<GuestId, bool> comes = null, int seed = 0)
        {
            bool Comes(GuestId who) => comes == null || comes(who);
            // K24 runs the full schedule with Marian as its sole occupant. The others ride once.
            foreach (var guest in PassengerRoster.Sorted)
                if (guest.Test == id)
                    return !Comes(guest.Id) ? null :
                        new NightShift(lift, new Random((int)id), guest.Id == GuestId.Marian ? TestEvent.None : id, new[] { guest.Id }, seed);
            if (!WithMarian(id) || !Comes(GuestId.Marian)) return null;
            // The wall and room scenes use the landing on the second floor.
            if ((SpiderDirector.Rooms(id) || OdnozeEvent.Supports(id)) && lift.Count > 2 && lift.Current != 2) lift.StartAt(2);
            // The landing events need open doors and a series needs several stops, so Marian rides his whole schedule.
            bool whole = SpiderDirector.Series(id) || id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor;
            return new NightShift(lift, new Random((int)id), whole ? TestEvent.None : id, new[] { GuestId.Marian }, seed);
        }
    }
}
