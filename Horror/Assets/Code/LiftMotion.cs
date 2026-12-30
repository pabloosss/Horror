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
        double hold, downSeconds, downRamp, turn;
        const double BasementPause = 1.48;
        bool snag;
        internal const float PryDuration = 2.6f;
        internal void StartAt(int floor)
        {
            if (State != Phase.Open || floor < 0 || floor >= count) throw new ArgumentOutOfRangeException(nameof(floor));
            origin = Target = Current = floor;
            Height = (float)(floor * spacing);
        }
        internal float DepartureSeconds => (float)elapsed;
        double RideTime => elapsed - hold - doorSeconds;
        bool Descending => downSeconds > 0 && RideTime < downSeconds;
        bool InPause => downSeconds > 0 && RideTime >= downSeconds && RideTime < turn;
        double LegTime => Descending ? RideTime : RideTime - turn;
        double Remaining => (Descending ? downSeconds : travelSeconds) - LegTime;
        double Acceleration => Descending ? downRamp : ramp;
        int StartFloor => downSeconds > 0 && !Descending ? -1 : origin;
        public int Direction => State != Phase.Moving || InPause ? 0 :
            Descending ? -1 : Math.Sign(Target - StartFloor);
        // Current always indexes a real landing. Only the display can show -1.
        public int DisplayFloor => Height < -.5 * spacing ? -1 : Current;
        // The same height counted in floors, for the arrow on the ride card.
        internal float Storey => (float)(Height / spacing);

        public int Count => count;
        public int Current { get; private set; }
        public int Target { get; private set; }
        public float Height { get; private set; }
        public float DoorOpen { get; private set; } = 1f;
        internal float TravelDuration => (float)(turn + travelSeconds);
        internal float MovingSeconds => (float)RideTime;
        // Read the same eased travel clock that sets Height. This is a signed
        // animation impulse, never fed back into the physical motion.
        public float CabinImpulse
        {
            get
            {
                if (State != Phase.Moving || InPause || Acceleration <= 0) return 0f;
                double t = LegTime, remaining = Remaining, ramp = Acceleration;
                double impulse = t < ramp ? Math.Sin(Math.PI * t / ramp) :
                    remaining < ramp ? -Math.Sin(Math.PI * remaining / ramp) : 0;
                return Direction * (float)impulse;
            }
        }

        // Hands go to a grip this long before the lift starts to slow down.
        const double Foresight = .65;
        // Seconds left before BrakeGrip begins to rise.
        internal float BeforeBrakes => State == Phase.Moving && !InPause ?
            (float)Math.Max(0, Remaining - Acceleration - Foresight) : 0f;

        public float BrakeGrip
        {
            get
            {
                if (distance <= 0 || travelSeconds <= 0 || origin == Target) return 0f;
                if (InPause) return Ease(Math.Max(0, 1 + (downSeconds - RideTime) / .56));
                double remaining = Remaining;
                if (State == Phase.Moving)
                    return Ease(Math.Max(0, Math.Min(1, (Acceleration + Foresight - remaining) / .77)) *
                                Math.Min(1, LegTime / .52));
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
            snag = false;
            turn = downSeconds = hold = 0;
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
            SetLeg(origin);
            elapsed = State == Phase.Closed ? doorSeconds : 0;
            State = State == Phase.Closed ? Phase.Moving : Phase.Closing;
            return true;
        }

        void SetLeg(int from)
        {
            distance = Math.Abs(Target - from) * spacing;
            ramp = Math.Min(.45, distance / speed);
            travelSeconds = distance / speed + ramp;
        }

        // Applied only at the instant a correct destination is accepted.
        // Doors stay interlocked throughout the excursion beneath the lobby.
        internal void ViaBasement()
        {
            double down = (origin + 1) * spacing;
            downRamp = Math.Min(.45, down / speed);
            downSeconds = down / speed + downRamp;
            turn = downSeconds + BasementPause;
            SetLeg(-1);
        }

        internal void HoldDoors(float seconds) => hold = seconds;

        // Both cabin and shaft leaves meet the hands, spring back and close.
        // The extra time belongs to Closing, never to the motion of the car.
        internal void CatchDoors()
        {
            snag = true;
            hold = Math.Max(0, PryDuration - doorSeconds);
        }

        public bool CloseAtStop()
        {
            if (State != Phase.Open) return false;
            snag = false;
            origin = Target = Current;
            elapsed = travelSeconds = turn = downSeconds = hold = 0;
            State = Phase.Closing;
            return true;
        }

        static float Ease(double u) => (float)(u * u * (3 - 2 * u));

        public void Tick(float dt)
        {
            if (State == Phase.Open || State == Phase.Closed || !(dt > 0)) return;
            // One clock for the whole trip preserves time across phase boundaries.
            elapsed += dt;
            if (snag && elapsed < hold + doorSeconds)
            {
                double p = elapsed / (hold + doorSeconds);
                DoorOpen = p < .33 ? 1f - .84f * Ease(p / .33) :
                    p < .63 ? .16f + .32f * Ease((p - .33) / .30) :
                    p < .74 ? .48f : .48f * Ease((1 - p) / .26);
                return;
            }
            if (elapsed < hold) return;
            if (elapsed < hold + doorSeconds)
            {
                DoorOpen = Ease(1 - (elapsed - hold) / doorSeconds);
                return;
            }

            if (State == Phase.Closing && origin == Target)
            {
                State = Phase.Closed;
                DoorOpen = 0f;
                return;
            }
            if (RideTime < turn + travelSeconds)
            {
                State = Phase.Moving;
                DoorOpen = 0f;
                // Constant speed between symmetric acceleration and braking ramps.
                if (InPause)
                {
                    Height = (float)-spacing;
                    Current = 0;
                    return;
                }
                double t = LegTime, remaining = Remaining, ramp = Acceleration;
                double length = Descending ? (origin + 1) * spacing : distance;
                double moved = t < ramp ? speed * t * t / (2 * ramp)
                    : remaining < ramp ? length - speed * remaining * remaining / (2 * ramp)
                    : speed * (t - ramp / 2);
                double position = StartFloor * spacing + Direction * moved;
                Height = (float)position;
                Current = Math.Max(0, (int)Math.Floor(position / spacing + 0.5));
                return;
            }

            Current = Target;
            Height = (float)(Target * spacing);
            double opening = (RideTime - turn - travelSeconds) / doorSeconds;
            State = opening < 1 ? Phase.Opening : Phase.Open;
            DoorOpen = opening < 1 ? Ease(opening) : 1f;
        }
    }
}
