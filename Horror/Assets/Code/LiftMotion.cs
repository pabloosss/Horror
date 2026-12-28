using System;

namespace Winda
{
    public sealed class LiftMotion
    {
        public enum Phase { Open, Closing, Moving, Opening, Closed, Held }

        readonly int count;
        readonly double spacing, doorSeconds, speed;
        int origin;
        bool holdOnArrival;
        double elapsed, distance, ramp, travelSeconds;

        public int Count => count;
        public int Current { get; private set; }
        public int Target { get; private set; }
        public float Height { get; private set; }
        public float DoorOpen { get; private set; } = 1f;
        public Phase State { get; private set; } = Phase.Open;
        public ButtonEchoCue Echo { get; } = new ButtonEchoCue();
        public bool EchoPlaying => State == Phase.Closed && Echo.Active;

        internal void StartEcho(int next)
        {
            if (Echo.Active || next < 0 || next >= count || next == Current ||
                (State != Phase.Closed && !CloseAtStop()))
                throw new InvalidOperationException("Echo wymaga pustej windy na postoju i innego piętra docelowego.");
            Echo.Begin(next);
        }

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

        public bool Select(int floor, bool holdDoors = false)
        {
            if ((State != Phase.Open && State != Phase.Closed) || floor < 0 || floor >= count) return false;
            if (EchoPlaying) return Echo.Press(floor, Current);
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
            holdOnArrival = holdDoors;
            distance = Math.Abs(Target - origin) * spacing;
            ramp = Math.Min(0.45, distance / speed);
            travelSeconds = distance / speed + ramp;
            elapsed = State == Phase.Closed ? doorSeconds : 0;
            State = State == Phase.Closed ? Phase.Moving : Phase.Closing;
            return true;
        }

        // The test console skips the uneventful part without teleporting the
        // cabin, skipping a landing, or clearing the requested door hold.
        internal void ApproachStop()
        {
            if (State == Phase.Closing && origin != Target)
                Tick((float)(doorSeconds + Math.Max(0, travelSeconds - .5)));
        }

        internal void OpenHeldDoors()
        {
            if (State != Phase.Held) return;
            holdOnArrival = false;
            elapsed = doorSeconds + travelSeconds;
            State = Phase.Opening;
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
            // Both door tracks share this opening. Only start the motor once
            // the gap has fully closed and the knocking has stopped.
            if (EchoPlaying)
            {
                Echo.Tick(dt);
                DoorOpen = Echo.Gap;
                if (!Echo.Active) Select(Echo.Destination);
                return;
            }
            if (State == Phase.Open || State == Phase.Closed || State == Phase.Held || !(dt > 0)) return;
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
            if (holdOnArrival)
            {
                State = Phase.Held;
                DoorOpen = 0f;
                return;
            }
            double opening = (t - travelSeconds) / doorSeconds;
            State = opening < 1 ? Phase.Opening : Phase.Open;
            DoorOpen = opening < 1 ? Ease(opening) : 1f;
        }
    }
}
