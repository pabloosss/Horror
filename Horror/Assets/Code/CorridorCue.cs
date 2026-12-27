using System;

namespace Winda
{
    // One encounter per actual stop. Travelling past a floor never arms it.
    public sealed class CorridorCue
    {
        public enum Phase { Quiet, Waiting, Running, Reach, Stalking, Pair, Fading }
        public Phase State { get; private set; }
        public float TimeInState { get; private set; }
        public int Steps { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Visible => Active && State != Phase.Fading;
        public bool MirrorTurn => State == Phase.Pair && Steps == 1;
        public float Gaze => watching;
        public bool NeedsAttention => away > 1.8f &&
            (State == Phase.Waiting || State == Phase.Stalking || State == Phase.Pair);
        public bool SuggestTurn => (State == Phase.Stalking && Steps < 2 && watching > 3f) ||
            (MirrorTurn && away > .55f);
        public const float Threshold = 1.65f;
        const float Speed = 4.5f;
        readonly int chargeFloor, stalkFloor, pairFloor;
        bool atStop = true, seen;
        float start, watching, away, lifetime;

        public CorridorCue(int chargeFloor, int stalkFloor, int pairFloor = 2)
        {
            this.chargeFloor = chargeFloor;
            this.stalkFloor = stalkFloor;
            this.pairFloor = pairFloor;
        }

        public float Depth
        {
            get
            {
                if (State == Phase.Running) return Math.Max(Threshold, start - TimeInState * Speed);
                if (State == Phase.Reach || Steps == 2) return Threshold;
                return Steps == 1 && State == Phase.Stalking ? 3.55f : start;
            }
        }

        // Clip length is 38 intervals at 60 fps. Keep the planted feet still
        // in world space even when the run is slowed or starts in front of the desk.
        public const float StrideSpeed = 6.23f;
        public float RunSeconds => 19f / 60f - (Depth - Threshold) / StrideSpeed;

        void Enter(Phase phase)
        {
            State = phase;
            TimeInState = watching = away = 0f;
            seen = false;
        }

        public void Tick(float dt, LiftMotion.Phase ride, int floor, bool looking, bool preview)
        {
            if (ride != LiftMotion.Phase.Open && ride != LiftMotion.Phase.Opening)
            {
                atStop = false;
                Enter(Phase.Quiet);
                return;
            }
            bool arrived = !atStop;
            atStop = true;
            if (State == Phase.Quiet && (preview || (arrived && (floor == chargeFloor || floor == stalkFloor || floor == pairFloor))))
            {
                start = floor == 0 ? 4.35f : floor == pairFloor && !preview ? 4.75f : 6.05f;
                Steps = 0;
                lifetime = 0f;
                Enter(preview || floor == chargeFloor ? Phase.Waiting :
                    floor == pairFloor ? Phase.Pair : Phase.Stalking);
                return;
            }
            // Waiting behind the doors is visible through the widening opening.
            if (!Active || ride == LiftMotion.Phase.Opening || dt <= 0f) return;
            lifetime += dt;
            TimeInState += dt;
            watching = looking ? watching + dt : 0f;
            away = looking ? 0f : away + dt;
            switch (State)
            {
                case Phase.Waiting:
                    // Give a player looking into the mirror time to turn back.
                    if (watching >= 1.25f) Enter(Phase.Running);
                    else if (lifetime >= 25f) Enter(Phase.Fading);
                    break;
                case Phase.Running:
                    if (Depth <= Threshold) Enter(Phase.Reach);
                    break;
                case Phase.Reach:
                    if (TimeInState >= .19f) Enter(Phase.Fading);
                    break;
                case Phase.Pair:
                    // The gaze target switches from the hall to the glass and back.
                    if (lifetime >= 30f) Enter(Phase.Fading);
                    else if (Steps == 2)
                    {
                        if (watching >= .12f) Enter(Phase.Reach);
                    }
                    else if (watching >= (Steps == 0 ? .65f : 1.15f))
                    {
                        Steps++;
                        Enter(Phase.Pair);
                    }
                    break;
                case Phase.Stalking:
                    if (watching >= .28f) seen = true;
                    if (Steps == 2 && watching >= 1.45f) Enter(Phase.Fading);
                    else if (lifetime >= 35f) Enter(Phase.Fading);
                    else if (seen && away >= .18f)
                    {
                        // One advance per glance. Staying turned away cannot skip a stage.
                        if (Steps == 2) Enter(Phase.Fading);
                        else
                        {
                            Steps++;
                            Enter(Phase.Stalking);
                        }
                    }
                    break;
                case Phase.Fading:
                    if (TimeInState >= .62f) Enter(Phase.Quiet);
                    break;
            }
        }
    }
}
