using System;

namespace Winda
{
    // One memory per night. ScareDirector decides when the spider may come, this class which scene
    // it is and how it goes. Does not borrow random numbers from the passenger schedule, and never
    // needs to know which camera rendered the last frame.
    public sealed class SpiderDirector
    {
        public static int Count => SpiderCatalog.Count;
        public static bool Supports(TestEvent id) => SpiderCatalog.Index(id) >= 0;
        public static bool Rooms(TestEvent id) => id == TestEvent.SpiderClimb ||
            id == TestEvent.SpiderCrossing || id == TestEvent.SpiderFingers || id == TestEvent.SpiderCharge;
        public static bool Mirror(TestEvent id) => id == TestEvent.SpiderReflection ||
            id == TestEvent.SpiderTouch || id == TestEvent.SpiderTooLate;
        public static bool SoundOnly(TestEvent id) => id == TestEvent.SpiderScratch ||
            id == TestEvent.SpiderRace || id == TestEvent.SpiderLastStep;
        public static bool Ride(TestEvent id) => id == TestEvent.SpiderCeiling || SoundOnly(id);
        public static bool Series(TestEvent id) => id == TestEvent.SpiderCloser || id == TestEvent.SpiderHunt;
        public static bool OnExit(TestEvent id) => id == TestEvent.SpiderTake || id == TestEvent.SpiderTrail;
        static bool Ambush(TestEvent id) => id == TestEvent.SpiderAttack ||
            id == TestEvent.SpiderCharge || id == TestEvent.SpiderTake || id == TestEvent.SpiderCorpse ||
            id == TestEvent.SpiderPull || id == TestEvent.SpiderLimp || id == TestEvent.SpiderHunt;
        static readonly string[] Stages = { "Obecność", "Obserwacja", "Ciekawość", "Oswajanie",
            "Naśladowanie", "Polowanie", "Wtargnięcie", "Atak" };
        readonly Random random;
        // Aggression, curiosity, caution, hunger, arousal, patience, focus on
        // operator, familiarity, confidence and frustration. Lab overrides are
        // read-only to the director. They do not overwrite learned behaviour.
        readonly float[] memory = { .20f,.52f,.78f,.24f,.21f,.66f,.50f,0f,.19f,0f };
        public readonly float[] Values = new float[10];
        ulong encountered;
        TestEvent pursuitKind;
        float lastTurn, lastTilt, habit, heard, cover;
        bool sampled;
        public float Noise => heard;
        public float Cover => cover;
        public float HuntSide { get; private set; }
        public float Pressure => Unit(.24f * Values[4] + .23f * Values[9] + .19f * Values[0] +
            .16f * Values[7] + .18f * heard + (Kind == TestEvent.SpiderHunt ? .15f * Pass : 0f));
        int encounters, trip = -1, priorFloor = -1, pursuit;
        bool departed, done, watched, facingGlass, learned, met;
        int origin;
        public int Origin => origin;
        float observed, ignored, hesitation, urgency, wait, clock, duration;
        float pitch, nodAge;
        int mirrorChecks, escapes;
        TestEvent previous, older;
        public TestEvent Kind { get; private set; }
        public bool Reserved => Kind != TestEvent.None;
        // The lift left before anything could be seen.
        public bool Missed => Reserved && done && !met;
        // A series follows the lift to the next stop.
        public bool Pursuing => pursuit > 0;
        public bool Violent => Ambush(Kind);
        public bool Active { get; private set; }
        public float Time { get; private set; }
        public float Progress { get; private set; }
        public int Stage { get; private set; }
        public string State => Stages[Stage];
        public int Pass { get; private set; }
        public float EchoYaw { get; private set; }
        public float EchoPitch { get; private set; }
        public bool Frozen { get; private set; }
        public bool Preview { get; private set; }
        public bool Departed => departed;
        public float Boarding { get; private set; }
        public float Leaving { get; private set; }
        public int Escapes => escapes;
        public int MirrorChecks => mirrorChecks;
        public int LastFloor => priorFloor;

        public SpiderDirector(Random random)
        {
            this.random = random;
            Array.Copy(memory,Values,Values.Length);
        }

        static float Unit(float value) => Math.Max(0f,Math.Min(1f,value));
        static float Follow(float old, float next, float speed) => old + (next - old) * Unit(speed);

        void Remember(float dt, bool looking, bool glass, float turn, float tilt)
        {
            // The input is the operator's physical turn, never movement of
            // the creature or a microphone. A jump across ±180° is a small turn.
            bool switched = sampled && glass != facingGlass;
            if (glass && !facingGlass) ++mirrorChecks;
            facingGlass = glass;
            float dx = Math.Abs(turn - lastTurn);
            float dy = Math.Abs(tilt - lastTilt);
            float speed = !sampled ? 0f : switched ? 85f : (Math.Min(dx,360f-dx)+dy) / dt;
            if (speed > 24f && dy > dt * 13f && Math.Abs(tilt) > 5f) nodAge = .8f;
            lastTurn = turn;
            lastTilt = tilt;
            sampled = true;
            heard = Math.Max(heard - dt * .84f,Unit((speed-11f)/85f));
            // Remember which side is usually checked. Choose the opposite
            // jamb at the next ambush, keeping it fixed for the entire shot.
            if (Math.Abs(turn) > 6f || glass)
                habit = Follow(habit,glass || turn > 0 ? 1f : -1f,dt * .55f);
            cover = Follow(cover,looking ? 1f : 0f,dt * (looking ? 3f + 2f*Values[2] : 2.4f));
            nodAge = Math.Max(0f,nodAge - dt);
            // After repeated nods the monster begins to anticipate the return.
            EchoYaw = Follow(EchoYaw,Math.Max(-45f,Math.Min(45f,turn)),dt * (3f + 6f * Values[7]));
            pitch = Follow(pitch,tilt,dt * 4f);
            EchoPitch = pitch + (nodAge > 0f && nodAge < .34f ? -pitch * Values[7] : 0f);
            if (!Active || Preview) return;
            if (looking) observed += dt; else ignored += dt;
            if (!looking && watched) memory[8] = Unit(memory[8] + .04f);
            watched = looking;
            memory[1] = Unit(memory[1] + (looking ? .037f : -.014f) * dt);
            memory[2] = Unit(memory[2] + (looking ? .035f : -.052f) * dt);
            memory[4] = Unit(memory[4] + (looking ? -.035f : .07f) * dt);
            memory[6] = Follow(memory[6],looking ? 1f : .16f,dt * .32f);
        }

        void Learn(int floor)
        {
            if (learned || Preview || (!Active && !done)) return;
            learned = true;
            ++encounters;
            encountered |= 1UL << SpiderCatalog.Index(Kind);
            if (!done && !departed && !Series(Kind)) ++escapes;
            float attention = observed / Math.Max(.1f,observed + ignored);
            memory[7] = Unit(.11f * encounters + .018f * mirrorChecks);
            memory[9] = Unit(.16f * escapes + .18f * (1f - attention));
            memory[0] = Unit(.16f + .44f * memory[9] + .25f * memory[7] + .15f * memory[3]);
            memory[5] = Unit(.85f - .42f * memory[9] - .2f * urgency);
            memory[8] = Unit(.14f + .42f * memory[7] + .29f * (1f - attention) + (floor == priorFloor ? .12f : 0f));
            priorFloor = floor;
            older = previous;
            previous = Kind;
        }

        TestEvent Pick(int floor, bool glass)
        {
            if (encountered == (ulong.MaxValue >> (64-Count))) encountered = 0;
            // Reservoir sampling gives a weighted choice without lists or retries.
            float total = 0f;
            TestEvent choice = TestEvent.None;
            for (int i = 0; i < Count; ++i)
            {
                var id = SpiderCatalog.Event(i);
                if (id == previous || id == older || Rooms(id) && floor != 2 || Mirror(id) && !glass) continue;
                if (Stage < 3 && (Ambush(id) || id == TestEvent.SpiderPassenger || id == TestEvent.SpiderTooLate)) continue;
                if (id == TestEvent.SpiderWatcher && floor != 0) continue;
                float weight = (encountered & (1UL << i)) != 0 ? .13f : 1f;
                if (Ambush(id)) weight *= .15f + 2.4f * Values[0] + Values[3] + Values[9];
                if (SoundOnly(id)) weight *= .36f + Values[2] + ignored * .06f;
                if (id == TestEvent.SpiderPeek || id == TestEvent.SpiderQueue || id == TestEvent.SpiderEyes)
                    weight *= .35f + 1.7f * Values[1];
                if (Mirror(id)) weight *= .55f + Math.Min(mirrorChecks,9) * .19f;
                if (Ride(id) || id == TestEvent.SpiderPry) weight *= .64f + urgency * 2f;
                if (id == TestEvent.SpiderMimic || id == TestEvent.SpiderCoat) weight *= .6f + Values[7] * 2f;
                if (Series(id) && floor == priorFloor) weight *= 2f;
                if (id == TestEvent.SpiderEavesdrop || id == TestEvent.SpiderEcho)
                    weight *= .65f + heard + Math.Abs(habit);
                if (id == TestEvent.SpiderHide) weight *= .5f + Values[2] + Values[1];
                if (id == TestEvent.SpiderHunt) weight *= .45f + 1.8f * Values[7] + urgency;
                total += weight;
                if (random.NextDouble() * total < weight) choice = id;
            }
            return choice;
        }

        void NewStop(NightShift night, TestEvent test, bool invited, bool glass, bool preview)
        {
            trip = night.Completed;
            learned = departed = done = watched = met = Frozen = Active = false;
            origin = night.Lift.Current;
            Time = Progress = Boarding = Leaving = clock = cover = 0f;
            Pass = 0;
            HuntSide = habit > -.06f ? -1f : 1f;
            Preview = preview;
            Kind = TestEvent.None;
            if (night.Marian?.Active != true) return;
            memory[3] = Unit(memory[3] + .085f);
            Stage = Math.Min(7, encounters + (int)(Values[0] * 2f));
            if (Supports(test)) Kind = test;
            else if (pursuit > 0) Kind = pursuitKind;
            else if (invited) Kind = Pick(night.Lift.Current,glass);
            if (Series(Kind))
            {
                if (pursuit == 0) { pursuitKind = Kind; pursuit = 4; }
                Pass = 4 - pursuit--;
            }
            if (!Reserved) return;
            observed = ignored = hesitation = 0;
            wait = preview ? 0f : Supports(test) ? .45f : .65f + Values[5] * 1.6f;
            duration = SpiderCatalog.Duration(Kind);
            if (!Supports(test))
            {
                duration *= 1.08f - .20f * Values[4];
                if (Series(Kind)) wait = Math.Max(.12f,.84f - .53f*urgency - .10f*Pass);
            }
        }

        // Called only for an accepted key. Failed guesses leave the armed
        // encounter intact until the passenger's actual destination is chosen.
        internal void Selected(NightShift night, int floor, float waited)
        {
            urgency = Follow(urgency,1f - Unit(waited / 6f),.45f);
            if (!Reserved) return;
            if (floor != night.Destination)
            {
                Boarding = Leaving = cover = hesitation = 0f;
                watched = Active = done = Frozen = false;
                clock = Time = Progress = 0f;
                wait = .45f;
                return;
            }
            if (Kind != TestEvent.SpiderPassenger) Learn(origin);
            departed = true;
            if (Kind == TestEvent.SpiderPry) night.Lift.CatchDoors();
            else if (Kind == TestEvent.SpiderPassenger)
                night.Lift.HoldDoors(Math.Max(0,2.7f - Time));
            else if (!Ride(Kind) && Kind != TestEvent.SpiderTooLate && !OnExit(Kind))
                Finish();
        }

        void Finish()
        {
            if (Active && departed) Learn(origin);
            done = true;
            Active = Frozen = false;
            Time = Progress = 0f;
        }

        void Set(float seconds, float p)
        {
            Active = met = true;
            Time = Math.Max(0f,seconds);
            Progress = Unit(p);
            if (Preview) return;
            if (Kind == TestEvent.SpiderHunt && Pass < 3) Stage = Pass == 0 ? 1 : 5;
            else if (Kind == TestEvent.SpiderEavesdrop || Kind == TestEvent.SpiderHide) Stage = 2;
            else if (Kind == TestEvent.SpiderEcho) Stage = 4;
            else if (Kind == TestEvent.SpiderBackwards || Kind == TestEvent.SpiderInverted ||
                     Kind == TestEvent.SpiderThreshold || Kind == TestEvent.SpiderScars) Stage = 6;
            else if (Ambush(Kind)) Stage = p < .55f ? 5 : 7;
            else if (Kind == TestEvent.SpiderPassenger || Kind == TestEvent.SpiderTooLate || Kind == TestEvent.SpiderCeiling) Stage = 6;
            else if (Kind == TestEvent.SpiderMimic || Kind == TestEvent.SpiderCoat) Stage = 4;
            else if (SoundOnly(Kind)) Stage = 0;
            else if (Kind == TestEvent.SpiderFreeze || Kind == TestEvent.SpiderCloser) Stage = 5;
            else Stage = p < .24f ? 1 : p < .63f ? 2 : 3;
        }

        // All inputs are sampled once per game tick. Camera renders and GUI
        // redraws never advance the clock. Durations tied to motion use its time.
        public void Tick(float dt, NightShift night, TestEvent test, bool invited, bool mirror, bool preview,
                         bool looking, bool glass, bool atDoor, float turn, float tilt, float[] overrides)
        {
            if (!(dt > 0f)) return;
            Remember(dt,looking,glass,turn,tilt);
            for (int i = 0; i < Values.Length; ++i)
                Values[i] = overrides != null && overrides[i] >= 0f ? Unit(overrides[i]) : memory[i];
            if (night.Requesting && night.Completed != trip) NewStop(night,test,invited,mirror,preview);
            if (night.WrongStop)
            {
                origin = night.Lift.Current;
                // The reception has no hotel doors. An unscripted room
                // encounter is cancelled on a mistaken return to the lobby.
                if (origin == 0 && Rooms(Kind)) { Finish(); return; }
            }
            if (!Reserved || done) return;
            if (night.Completed != trip || night.Marian?.Active != true) { Finish(); return; }
            var lift = night.Lift;
            if (!departed && !night.Requesting) return;
            if (Ride(Kind) || Kind == TestEvent.SpiderTooLate)
            {
                if (!departed) return;
                if (lift.State == LiftMotion.Phase.Closing)
                {
                    if (Kind == TestEvent.SpiderTooLate) Set(lift.DepartureSeconds,.24f * (1f-lift.DoorOpen));
                }
                else if (lift.State == LiftMotion.Phase.Moving)
                {
                    float p = lift.MovingSeconds / lift.TravelDuration;
                    bool behind = Kind == TestEvent.SpiderTooLate;
                    Set(lift.MovingSeconds + (behind ? 1f : 0f),behind ? .24f + .76f * p : p);
                }
                else Finish();
            }
            else if (Kind == TestEvent.SpiderPry)
            {
                if (!departed) return;
                if (lift.State != LiftMotion.Phase.Closing) { Finish(); return; }
                Set(lift.DepartureSeconds,lift.DepartureSeconds / LiftMotion.PryDuration);
            }
            else if (OnExit(Kind))
            {
                if (departed && night.Marian.State == GuestCue.Phase.Exiting)
                    Set(night.Marian.Time,night.Marian.Time / NightShift.MarianDuration);
            }
            else
            {
                if (!departed && (wait -= dt) > 0f) return;
                if (Preview) { clock += dt; Set(clock,clock % 4f * .25f); return; }
                if (Kind == TestEvent.SpiderPassenger)
                {
                    clock += dt;
                    Boarding = Unit(clock / 2.6f);
                    if (night.Marian.State == GuestCue.Phase.Exiting)
                        Leaving = Unit((night.SpiderHeadStart + night.Marian.Time) / 3.75f);
                    else Leaving = Unit(night.SpiderHeadStart / 3.75f);
                    Set(clock,Leaving > 0f ? .7f + .3f * Leaving : departed ? .5f : .35f * Boarding);
                    if (Leaving >= 1f) Finish();
                    return;
                }
                Frozen = Kind == TestEvent.SpiderFreeze && looking && clock > .12f;
                bool knocking = Kind == TestEvent.SpiderKnock && !atDoor && Progress > .38f && Progress < .56f;
                if (knocking && hesitation < 1.2f + 2.8f * Values[5]) hesitation += dt;
                else if (!Frozen)
                {
                    float rate = 1f;
                    if (Kind == TestEvent.SpiderEavesdrop && Progress > .30f && Progress < .69f)
                        rate = .86f + .94f*heard;
                    if (Kind == TestEvent.SpiderHunt && Progress > .24f && Progress < .82f)
                        rate = .89f + .82f*heard + .45f*(1f-cover)*Values[7] + .12f*Pass;
                    clock += dt * rate;
                }
                if (Kind == TestEvent.SpiderCloser && clock >= duration) clock = duration;
                else if (clock >= duration) { Finish(); return; }
                Set(clock,clock / duration);
            }
        }
    }
}
