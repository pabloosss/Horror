using UnityEngine;

namespace Winda
{
    // The passenger page of the menu. One guest at a time stands in the open lift on the floor
    // of his room. The lamp goes out for a moment when somebody else takes his place.
    sealed class GuestStage
    {
        const float OutTime = .15f, HoldTime = .08f, InTime = .55f;
        enum Lamp { On, Out, Hold, In }
        Lamp lamp;
        float clock;

        public PassengerProfile Guest { get; private set; }
        // Darkness over the picture of the lift, 0 to 1.
        public float Dark { get; private set; }

        public void Clear()
        {
            Guest = null;
            lamp = Lamp.On;
            Dark = clock = 0f;
        }

        // Returns true once, in full darkness, when the scene has to change.
        public bool Tick(PassengerProfile next, float dt)
        {
            // Loading a model takes one long frame. The lamp still starts from darkness after it.
            clock += Mathf.Min(dt, .05f);
            switch (lamp)
            {
                case Lamp.On:
                    if (next == Guest) return false;
                    Enter(Lamp.Out);
                    break;
                case Lamp.Out:
                    Dark = Mathf.Max(Dark, Mathf.Clamp01(clock / OutTime));
                    if (Dark < 1f) break;
                    Enter(Lamp.Hold);
                    if (next == Guest) break;
                    Guest = next;
                    return true;
                case Lamp.Hold:
                    if (clock >= HoldTime) Enter(next == Guest ? Lamp.In : Lamp.Out);
                    break;
                case Lamp.In:
                    Dark = Shade(clock / InTime);
                    if (next != Guest) Enter(Lamp.Out);
                    else if (clock >= InTime) { Dark = 0f; lamp = Lamp.On; }
                    break;
            }
            return false;
        }

        // The tube catches at the third attempt.
        internal static float Shade(float t)
        {
            t = Mathf.Clamp01(t);
            if (GameSettings.CalmFlicker) return 1f - Mathf.SmoothStep(0f, 1f, t);
            if (t < .10f) return .28f;
            if (t < .27f) return .96f;
            if (t < .36f) return .40f;
            if (t < .52f) return .88f;
            return .45f * (1f - Mathf.SmoothStep(0f, 1f, (t - .52f) / .48f));
        }

        void Enter(Lamp value)
        {
            lamp = value;
            clock = 0f;
        }

        // Rides ahead to the moment when the guest stands in the lift at home and asks for the
        // floor he usually visits. The menu then shows an ordinary shift, only without a driver.
        internal static NightShift Ahead(LiftMotion lift, GuestId id, BusinessCue man, HelenaCue woman)
        {
            var shift = new NightShift(lift, id == GuestId.Businessman ? man : null, id == GuestId.Helena ? woman : null,
                new System.Random(Seeds[(int)id]), hasMarian: id == GuestId.Marian);
            for (int i = 0; i < 4000 && !(shift.Completed == 1 && shift.Requesting); ++i)
            {
                if (shift.Requesting) shift.Select(shift.Destination);
                lift.Tick(.05f);
                shift.Tick(.05f);
            }
            shift.MarianState.Override((int)MarianMood.Cheerful, .12f);
            return shift;
        }

        // With these numbers the second request is the sentence from the guest's profile.
        static readonly int[] Seeds = { 1, 1, 1 };
    }
}
