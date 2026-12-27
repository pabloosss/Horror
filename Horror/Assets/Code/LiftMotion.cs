using System;

namespace Winda
{
    public sealed class LiftMotion
    {
        public enum Phase { Open, Closing, Moving, Opening }

        readonly int count;
        readonly double spacing, doorSeconds, speed;
        int origin;
        double elapsed, distance, ramp, travelSeconds;

        public int Current { get; private set; }
        public int Target { get; private set; }
        public float Height { get; private set; }
        public float DoorOpen { get; private set; } = 1f;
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
            if (State != Phase.Open || floor < 0 || floor >= count || floor == Current) return false;
            origin = Current;
            Target = floor;
            distance = Math.Abs(Target - origin) * spacing;
            ramp = Math.Min(0.45, distance / speed);
            travelSeconds = distance / speed + ramp;
            elapsed = 0;
            State = Phase.Closing;
            return true;
        }

        static float Ease(double u) => (float)(u * u * (3 - 2 * u));

        public void Tick(float dt)
        {
            if (State == Phase.Open || !(dt > 0)) return;
            // One clock for the whole trip preserves time across phase boundaries.
            elapsed += dt;
            if (elapsed < doorSeconds)
            {
                DoorOpen = Ease(1 - elapsed / doorSeconds);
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
