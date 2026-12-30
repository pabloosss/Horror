using System;

namespace Winda
{
    public sealed class LiftMotion
    {
        public enum Phase { Open, Closing, Moving, Opening, Closed }

        readonly int count;
        readonly double spacing, doorSeconds, speed;
        int origin;
        double elapsed, distance, ramp, travelSeconds;

        public int Count => count;
        public int Current { get; private set; }
        public int Target { get; private set; }
        public float Height { get; private set; }
        public float DoorOpen { get; private set; } = 1f;
        internal float TravelDuration => (float)travelSeconds;
        internal float MovingSeconds => (float)(elapsed - doorSeconds);
        // Read the same eased travel clock that sets Height. This is a signed
        // animation impulse, never fed back into the physical motion.
        public float CabinImpulse
        {
            get
            {
                if (State != Phase.Moving || ramp <= 0) return 0f;
                double t = elapsed - doorSeconds;
                double remaining = travelSeconds - t;
                double impulse = t < ramp ? Math.Sin(Math.PI * t / ramp) :
                    remaining < ramp ? -Math.Sin(Math.PI * remaining / ramp) : 0;
                return Math.Sign(Target - origin) * (float)impulse;
            }
        }

        // Hands go to a grip this long before the lift starts to slow down.
        const double Foresight = .65;
        // Seconds left before BrakeGrip begins to rise.
        internal float BeforeBrakes => State == Phase.Moving ?
            (float)Math.Max(0, travelSeconds - (elapsed - doorSeconds) - ramp - Foresight) : 0f;

        public float BrakeGrip
        {
            get
            {
                if (distance <= 0 || travelSeconds <= 0 || origin == Target) return 0f;
                double remaining = travelSeconds - (elapsed - doorSeconds);
                if (State == Phase.Moving)
                    return Ease(Math.Max(0, Math.Min(1, (ramp + Foresight - remaining) / .77)) *
                                Math.Min(1, (elapsed - doorSeconds) / .52));
                if (State == Phase.Opening) return Ease(Math.Max(0, 1 + remaining / .56));
                return 0f;
            }
        }

        public Phase State { get; private set; } = Phase.Open;

        public LiftMotion(int count, float spacing, float doorSeconds, float speed)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (!(spacing > 0) || float.IsInfinity(spacing)) throw new ArgumentOutOfRangeException(nameof(spacing));
            if (!(doorSeconds > 0) || float.IsInfinity(doorSeconds)) throw new ArgumentOutOfRangeException(nameof(doorSeconds));
            if (!(speed > 0) || float.IsInfinity(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
            this.count = count;
            this.spacing = spacing;
            this.doorSeconds = doorSeconds;
            this.speed = speed;
        }

        public bool Select(int floor)
        {
            if ((State != Phase.Open && State != Phase.Closed) || floor < 0 || floor >= count) return false;
            if (floor == Current)
            {
                if (State == Phase.Open) return false;
                // The lobby button reopens the doors after the passenger leaves.
                elapsed = doorSeconds;
                State = Phase.Opening;
                return true;
            }
            origin = Current;
            Target = floor;
            distance = Math.Abs(Target - origin) * spacing;
            ramp = Math.Min(0.45, distance / speed);
            travelSeconds = distance / speed + ramp;
            elapsed = State == Phase.Closed ? doorSeconds : 0;
            State = State == Phase.Closed ? Phase.Moving : Phase.Closing;
            return true;
        }

        public bool CloseAtStop()
        {
            if (State != Phase.Open) return false;
            origin = Target = Current;
            elapsed = travelSeconds = 0;
            State = Phase.Closing;
            return true;
        }

        static float Ease(double u) => (float)(u * u * (3 - 2 * u));

        public void Tick(float dt)
        {
            if (State == Phase.Open || State == Phase.Closed || !(dt > 0)) return;
            // One clock for the whole trip preserves time across phase boundaries.
            elapsed += dt;
            if (elapsed < doorSeconds)
            {
                DoorOpen = Ease(1 - elapsed / doorSeconds);
                return;
            }

            if (State == Phase.Closing && origin == Target)
            {
                State = Phase.Closed;
                DoorOpen = 0f;
                return;
            }
            double t = elapsed - doorSeconds;
            if (t < travelSeconds)
            {
                State = Phase.Moving;
                DoorOpen = 0f;
                // Constant speed between symmetric acceleration and braking ramps.
                double remaining = travelSeconds - t;
                double moved = t < ramp ? speed * t * t / (2 * ramp)
                    : remaining < ramp ? distance - speed * remaining * remaining / (2 * ramp)
                    : speed * (t - ramp / 2);
                double position = origin * spacing + Math.Sign(Target - origin) * moved;
                Height = (float)position;
                Current = (int)Math.Floor(position / spacing + 0.5);
                return;
            }

            Current = Target;
            Height = (float)(Target * spacing);
            double opening = (t - travelSeconds) / doorSeconds;
            State = opening < 1 ? Phase.Opening : Phase.Open;
            DoorOpen = opening < 1 ? Ease(opening) : 1f;
        }
    }
}
