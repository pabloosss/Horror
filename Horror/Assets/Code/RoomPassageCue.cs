using System;

namespace Winda
{
    // One crossing per return to the lobby. Both runs share the same clock
    // and foot contacts, but turn the head in opposite directions.
    public sealed class RoomPassageCue
    {
        public const float Start = .80f, Duration = 1.60f, Speed = 4.10f;
        public const float Depth = 4.40f, Midpoint = -.20f;
        public const float SecondLatch = .91f, Slam = 2.64f, End = 3.84f;
        bool atLobby = true, armed, nextLeft;
        float attention, waiting;
        public bool Active { get; private set; }
        public bool ToRight { get; private set; }
        public float Time { get; private set; }
        public float RunTime => Math.Min(Duration, Math.Max(0, Time - Start));
        public bool Visible => Active && Time >= Start && Time < Start + Duration;
        public float X => Midpoint + (ToRight ? 1f : -1f) * Speed * (RunTime - Duration * .5f);
        public int Contacts => Time < Start ? 0 : 1 + (int)(RunTime / .30f);

        static float Ease(float a, float b, float t)
        {
            float u = Math.Max(0f, Math.Min(1f, (t-a)/(b-a)));
            return u*u*(3f-2f*u);
        }

        public float Opening(bool right)
        {
            if (!Active) return 0f;
            float t = Time;
            if (right != ToRight)
            {
                // The first leaf drifts shut on its closer.
                return Ease(.16f,.74f,t) * (1f - Ease(1.70f,3.55f,t));
            }
            // The opposite door swings in just ahead of the runner, strikes
            // the jamb and rebounds very slightly.
            float closing = Math.Min(1f, Math.Max(0f, (t-2.31f)/(Slam-2.31f)));
            return Ease(SecondLatch+.10f,1.58f,t) * (1f-closing*closing)
                + .045f * Ease(Slam,Slam+.046f,t) * (1f-Ease(Slam+.046f,Slam+.142f,t));
        }

        public void Tick(float dt, LiftMotion.Phase ride, int floor, bool watching, bool preview,
                         bool busy)
        {
            if (ride != LiftMotion.Phase.Open || floor != 0)
            {
                atLobby = armed = Active = false;
                attention = waiting = Time = 0f;
                return;
            }
            if (!atLobby) { atLobby = true; armed = true; }
            if (busy) { armed = Active = false; Time = 0f; return; }
            if (Active)
            {
                Time += Math.Max(0f,dt);
                if (Time >= End) Active = false;
                return;
            }
            if (!armed && !preview) return;
            if (armed)
            {
                waiting += dt;
                attention = watching ? attention + dt : 0f;
                if (waiting >= 18f) armed = false;
            }
            if (preview || armed && attention >= .58f)
            {
                Time = attention = waiting = 0f;
                armed = false;
                Active = true;
                ToRight = !nextLeft;
                nextLeft = !nextLeft;
            }
        }
    }
}
