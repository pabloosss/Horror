namespace Winda
{
    // One setup per button. The same clocks drive a regular shift and tests.
    public enum TestEvent
    {
        None, Helena, Knock, Twins, Remains, Arm,
        Watch, Unblinking, Fingers, BusinessRide,
        Passage, Charge, Spider, Nurse, Stalker, Porter, Answer, Listener, ButtonEcho,
        LateWatch, LateExit, Uncalled, Occupied,
        Negative, MarianRide, HelenaRide, SuitRide
    }

    public static class TestPlan
    {
        public static bool Business(TestEvent id) => id == TestEvent.None || id == TestEvent.Watch || id == TestEvent.LateWatch ||
            id == TestEvent.Uncalled || id == TestEvent.Occupied || id == TestEvent.SuitRide ||
            id == TestEvent.Unblinking || id == TestEvent.Fingers || SpokenRide(id);
        public static bool SpokenRide(TestEvent id) => id == TestEvent.BusinessRide || id == TestEvent.Listener;
        public static bool Corridor(TestEvent id) => id == TestEvent.None || id == TestEvent.Passage ||
            id == TestEvent.Charge || id == TestEvent.Spider || id == TestEvent.Nurse || id == TestEvent.Stalker;
        public static bool Porter(TestEvent id) =>
            id == TestEvent.None || id == TestEvent.Porter || id == TestEvent.Answer;

        public static NightShift Begin(TestEvent id, LiftMotion lift, BusinessCue man, HelenaCue woman, bool hasMan,
                                       bool hasMarian = true)
        {
            if (id == TestEvent.None) return null; // Normal gameplay is owned by NightShift.
            if (id == TestEvent.Negative || id == TestEvent.MarianRide)
                return hasMarian ? new NightShift(lift, null, null, 0, new System.Random(23),
                    rehearsal: id, hasMarian: true) : null;
            if (id == TestEvent.HelenaRide)
                return woman == null ? null : new NightShift(lift, null, woman, 0, new System.Random(25), rehearsal: id);
            if (id == TestEvent.Uncalled || id == TestEvent.Occupied || id == TestEvent.SuitRide)
                return hasMan ? new NightShift(lift, man, null, 0, new System.Random(21), rehearsal: id) : null;
            if (id == TestEvent.ButtonEcho)
            {
                lift.StartEcho(1);
                return null;
            }
            if (Business(id))
            {
                if (!hasMan) return null;
                man.Tick(0f, lift, woman);
                if (id == TestEvent.BusinessRide) man.Select(lift, woman, 4);
                else if (id != TestEvent.Listener) man.Tick(BusinessCue.Duration, lift, woman);
                return null;
            }
            if (id == TestEvent.Passage) return null;
            if (Porter(id))
            {
                // Departure activates the porter. Bypass the 0 → 3 reservation.
                lift.Select(3);
                return null;
            }
            if (Corridor(id)) lift.Select(id == TestEvent.Charge ? 1 : id == TestEvent.Stalker ? 4 : 2);
            else if (woman == null || !woman.Select(lift, 3)) return null;
            // Keep the genuine arrival edge, including the delay before the knock.
            lift.ApproachStop();
            return null;
        }
    }
}
