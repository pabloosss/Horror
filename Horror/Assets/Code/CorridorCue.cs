using System;

namespace Winda
{
    // One encounter per actual stop. Travel, gait, sound and light share one clock.
    public sealed class CorridorCue
    {
        public enum Phase { Quiet, Waiting, Running, Reach, Stalking, Pair, Approach, Fading }
        public Phase State { get; private set; }
        public float TimeInState { get; private set; }
        public float Elapsed { get; private set; }
        public int Steps { get; private set; }
        public bool Active => State != Phase.Quiet;
        public bool Visible => Active && State != Phase.Fading;
        public bool MirrorTurn => State == Phase.Pair && Steps == 1;
        public bool Reflected { get; private set; }
        public bool SpiderInHall { get; private set; } = true;
        public bool Paired { get; private set; }
        public float GlassTime { get; private set; }
        public float ApproachDuration => SpiderInHall ? 1.8f : 2.4f;
        public bool NeedsAttention => away > 3.25f && !Reflected &&
            (State == Phase.Waiting || State == Phase.Stalking || State == Phase.Pair && !MirrorTurn);
        public bool SuggestTurn => State == Phase.Stalking && Steps < 2 && watching > 4f ||
            MirrorTurn && GlassTime == 0f && TimeInState > 2.4f;

        public const float Threshold = 1.65f;
        public const float PairStart = 4.60f;
        public const float FadeSeconds = .82f;
        public const float StrideSpeed = 6.23f * (2.14f / 1.90f);
        readonly int chargeFloor, stalkFloor, pairFloor;
        bool atStop = true, seen, quickReturn, alternate;
        float start, watching, away, lifetime, mirrorAway, finalGaze, preparation;
        static readonly float[] SpiderPlants = { .29f, .53f, .95f, 1.17f, 1.40f, 1.61f, 1.80f };
        static readonly float[] NursePlants = { .51f, 1.05f, 1.35f, 1.61f, 1.86f, 2.12f, 2.4f };

        public CorridorCue(int chargeFloor, int stalkFloor, int pairFloor = 2, bool nurseFirst = false)
        {
            this.chargeFloor = chargeFloor;
            this.stalkFloor = stalkFloor;
            this.pairFloor = pairFloor;
            alternate = nurseFirst;
        }

        static float Ease(float x)
        {
            x = Math.Min(1f, Math.Max(0f, x));
            return x*x*(3f - 2f*x);
        }

        public float Depth
        {
            get
            {
                if (Paired) return PairStart;
                if (State == Phase.Running)
                    return Math.Max(Threshold, start - (2.65f + 1.55f * TimeInState) * TimeInState);
                if (State == Phase.Reach || Steps == 2) return Threshold;
                return Steps == 1 && State == Phase.Stalking ? 3.55f : start;
            }
        }

        public float Windup => State == Phase.Waiting ? Ease(preparation / .83f) : 0f;
        public float Strike => State == Phase.Reach ? Ease(TimeInState / .32f) :
            State == Phase.Stalking && Steps == 2 ? Ease((finalGaze - .36f) / .70f) : 0f;
        public float RunSeconds => 19f / 60f - (Depth - Threshold) / StrideSpeed;
        public int PlantCount
        {
            get
            {
                int count = 0;
                foreach (float t in SpiderInHall ? SpiderPlants : NursePlants)
                    if (TimeInState >= t) ++count;
                return count;
            }
        }

        void Enter(Phase phase)
        {
            State = phase;
            TimeInState = watching = away = 0f;
            seen = false;
        }

        public void Tick(float dt, LiftMotion.Phase ride, int floor, bool looking, bool preview,
                         bool inMirror = false)
        {
            if (ride != LiftMotion.Phase.Open && ride != LiftMotion.Phase.Opening)
            {
                atStop = false;
                Enter(Phase.Quiet);
                return;
            }
            bool arrived = !atStop;
            atStop = true;
            if (State == Phase.Quiet && (preview || arrived &&
                (floor == chargeFloor || floor == stalkFloor || floor == pairFloor)))
            {
                start = floor == 0 ? 4.35f : 6.05f;
                Steps = 0;
                lifetime = Elapsed = GlassTime = mirrorAway = finalGaze = preparation = 0f;
                Reflected = false;
                Paired = !preview && floor == pairFloor;
                if (Paired)
                {
                    SpiderInHall = !alternate;
                    alternate = !alternate;
                }
                Enter(preview || floor == chargeFloor ? Phase.Waiting :
                    Paired ? Phase.Pair : Phase.Stalking);
                return;
            }
            if (!Active || dt <= 0f) return;
            Elapsed += dt;
            // Actors already breathe behind opening doors. Gaze timers begin once open.
            if (ride == LiftMotion.Phase.Opening) return;
            lifetime += dt;
            TimeInState += dt;
            watching = looking ? watching + dt : 0f;
            away = looking ? 0f : away + dt;
            switch (State)
            {
                case Phase.Waiting:
                    // Release the crouch over several frames if the viewer turns away.
                    preparation = Math.Max(preparation - 2.5f * dt,
                        Math.Max(0f, watching - (quickReturn ? .37f : .82f)));
                    if (watching >= (quickReturn ? 1.20f : 1.65f))
                    {
                        quickReturn = !quickReturn;
                        Enter(Phase.Running);
                    }
                    else if (lifetime >= 25f) Enter(Phase.Fading);
                    break;
                case Phase.Running:
                    if (Depth <= Threshold) Enter(Phase.Reach);
                    break;
                case Phase.Reach:
                    if (TimeInState >= (Paired ? .96f : .42f)) Enter(Phase.Fading);
                    break;
                case Phase.Pair:
                    if (lifetime >= 32f) Enter(Phase.Fading);
                    else if (Steps == 0 && watching >= .73f)
                    {
                        Steps = 1;
                        Enter(Phase.Pair);
                    }
                    else if (Steps == 1)
                    {
                        // Looking away cannot rewind the gesture. Holding the corridor
                        // instead produces a second route through the same encounter.
                        if (inMirror || GlassTime > 0) GlassTime += dt;
                        mirrorAway = inMirror ? 0f : mirrorAway + dt;
                        if (GlassTime >= 1.94f || GlassTime >= .60f && mirrorAway >= .19f ||
                            GlassTime == 0f && watching >= 5.2f)
                        {
                            Steps = 2;
                            Enter(Phase.Pair);
                        }
                    }
                    else if (Steps == 2 && watching >= .23f) Enter(Phase.Approach);
                    break;
                case Phase.Approach:
                    if (TimeInState >= ApproachDuration) Enter(Phase.Reach);
                    break;
                case Phase.Stalking:
                    if (lifetime >= 35f) { Enter(Phase.Fading); break; }
                    if (Reflected)
                    {
                        finalGaze += dt;
                        if (TimeInState >= 1.52f || !inMirror && TimeInState > .38f)
                            Enter(Phase.Fading);
                        break;
                    }
                    if (watching >= .28f) seen = true;
                    if (Steps == 2 && seen)
                    {
                        // Hold eye contact to face the outstretched hand. Turning to
                        // the mirror now reveals the first reflection of this visitor.
                        if (looking) finalGaze += dt;
                        if (inMirror && away >= .15f)
                        {
                            Reflected = true;
                            finalGaze = .28f;
                            Enter(Phase.Stalking);
                        }
                        else if (finalGaze >= 1.3f || away > 2f) Enter(Phase.Fading);
                    }
                    else if (Steps < 2 && seen && away >= .20f)
                    {
                        ++Steps;
                        Enter(Phase.Stalking);
                    }
                    break;
                case Phase.Fading:
                    if (TimeInState >= FadeSeconds) Enter(Phase.Quiet);
                    break;
            }
        }
    }
}
