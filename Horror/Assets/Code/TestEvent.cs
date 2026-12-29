namespace Winda
{
    // Keep the familiar console numbers for the three passenger routes.
    public enum TestEvent { None = 0, MarianRide = 24, HelenaRide = 25, SuitRide = 26 }

    public static class TestPlan
    {
        public static NightShift Begin(TestEvent id, LiftMotion lift, BusinessCue man, HelenaCue woman, bool hasMan,
                                       bool hasMarian = true)
        {
            // K24 runs the full schedule with Marian as its sole occupant.
            if (id == TestEvent.MarianRide && hasMarian)
                return new NightShift(lift, null, null, new System.Random(24), hasMarian: true);
            if (id == TestEvent.HelenaRide && woman != null)
                return new NightShift(lift, null, woman, new System.Random(25), id);
            if (id == TestEvent.SuitRide && hasMan && man != null)
                return new NightShift(lift, man, null, new System.Random(26), id);
            return null;
        }
    }
}
