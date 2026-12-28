using System;

namespace Winda
{
    // One encounter per request, even if the lift stops at a wrong floor later.
    public sealed class ListenerCue
    {
        public enum Phase { Quiet, Listening, Turning, Rushing, Fading }
        public const float Listen = BusinessCue.Duration, Turn = 1f, Charge = 1.8f, Recovery = .48f;
        public Phase State { get; private set; }
        public float Time { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Reaching => State == Phase.Rushing && Time >= 1.36f;
        // Shoe contacts in the baked charge, sampled at 30 Hz.
        public int Contacts => State != Phase.Rushing ? 0 :
            Time < 8/30f ? 0 : Time < 15/30f ? 1 : Time < 22/30f ? 2 : Time < 30/30f ? 3 : Time < 39/30f ? 4 : 5;

        public void Reset()
        {
            State = Phase.Quiet;
            Time = 0f;
        }

        public void Tick(float dt, bool wanted, bool waiting, BusinessCue man, LiftMotion lift)
        {
            // The player can close the doors on the figure. Keep it on the landing
            // until the doors actually meet. It never follows the car up the shaft.
            if (!wanted || lift.State == LiftMotion.Phase.Moving || lift.State == LiftMotion.Phase.Closed)
            {
                Reset();
                return;
            }
            if (!Active)
            {
                if (!waiting && man.State != BusinessCue.Phase.Boarding) return;
                State = Phase.Listening;
            }
            if (State == Phase.Listening)
            {
                Time = waiting ? 0f : Math.Min(Listen, man.Time);
                if (!man.Asked) return;
                State = Phase.Turning;
                Time = 0;
            }
            Time += Math.Max(0f,dt);
            if (State == Phase.Turning && Time >= Turn)
            {
                Time -= Turn;
                State = Phase.Rushing;
            }
            if (State == Phase.Rushing && Time >= Charge)
            {
                Time -= Charge;
                State = Phase.Fading;
            }
            if (State == Phase.Fading && Time >= Recovery) Reset();
        }
    }
}
