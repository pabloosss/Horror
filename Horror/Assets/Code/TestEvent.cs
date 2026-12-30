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
        SpiderBackwards = 84, SpiderPull = 85, SpiderHunt = 86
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
            SpiderDirector.Supports(id) || RideScares.Supports(id) || id == TestEvent.MirrorFlicker || id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor;

        public static NightShift Begin(TestEvent id, LiftMotion lift, BusinessCue man, HelenaCue woman, bool hasMan,
                                       bool hasMarian = true)
        {
            // K24 runs the full schedule with Marian as its sole occupant.
            if (id == TestEvent.MarianRide && hasMarian)
                return new NightShift(lift, null, null, new System.Random(24), hasMarian: true);
            if (SpiderDirector.Supports(id) && hasMarian)
            {
                // The wall and room scenes use the landing on the second floor.
                if (SpiderDirector.Rooms(id) && lift.Count > 2 && lift.Current != 2)
                    lift.StartAt(2);
                return new NightShift(lift, null, null, new System.Random((int)id),
                    SpiderDirector.Series(id) ? TestEvent.None : id, hasMarian: true);
            }
            // The landing events need open doors, so Marian rides his whole schedule.
            if ((id == TestEvent.HauntedPaintings || id == TestEvent.DarkCorridor) && hasMarian)
                return new NightShift(lift, null, null, new System.Random((int)id), hasMarian: true);
            if ((id == TestEvent.MirrorFlicker || RideScares.Supports(id)) && hasMarian)
                return new NightShift(lift, null, null, new System.Random((int)id), id, hasMarian: true);
            if (id == TestEvent.HelenaRide && woman != null)
                return new NightShift(lift, null, woman, new System.Random(25), id);
            if (id == TestEvent.SuitRide && hasMan && man != null)
                return new NightShift(lift, man, null, new System.Random(26), id);
            return null;
        }
    }
}
