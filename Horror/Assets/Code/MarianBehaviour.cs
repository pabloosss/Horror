using System;

namespace Winda
{
    // One decision per passenger, not per renderer. All times are seconds on
    // the ride clock. The camera, hands, reflection and face consume one pose.
    sealed class MarianBehaviour
    {
        public const int Yawn = 1, Throat = 2, Sigh = 3, Cough = 4, Moustache = 5, Stretch = 6,
            Look = 7, Wipe = 8, Counter = 9, Strap = 10, Cancel = 11, Print = 12, Point = 13,
            Nod = 14, Mirror = 15, Inspect = 16, Shrug = 17, Doors = 18, Key = 19, Rub = 20,
            Nape = 21, Spine = 22, Cloth = 23, Listen = 24, Rock = 25, Collar = 26, Ask = 27,
            Snap = 28, Follow = 29, Farewell = 30;

        static readonly float[] Seconds =
            { 0, 3.28f, 2.16f, 2.45f, 2.14f, 2.40f, 3.16f, 2.54f, 4.8f, 3.2f,
              3.4f, 3.8f, 5.9f, 3.35f, 1.28f, 2.48f, 2.81f, 2.78f, 2.61f, 5.2f,
              3.9f, 3.2f, 3.7f, 5.2f, 4.6f, 3.9f, 3f, 2.9f, MarianCameraV2.Duration, 4.2f };

        // Hands that MarianCameraV2 leads through a gesture: 1 the right one, 3 both.
        // MarianArms shares the others with the stance on its own.
        static int Led(int action) => action == Inspect ? 1 : action >= Wipe && action <= Cancel || action == Snap ? 3 : 0;

        // Panel commands from this number on choose a stance instead of a gesture.
        public const int FirstStance = 100, FreeStance = 199;

        public struct Input
        {
            public float Time, Waiting, Pitch, Fatigue;
            public int Trip, Command;
            public MarianMood Mood;
            public bool Seen, AtMirror, CanNod, Busy, Leaving, Wrong, Selected;
            // A photograph needs both hands, the brakes only the right one.
            public bool Shooting, Braking;
            // Seconds left before the lift brakes, 0 while it stands.
            public float Remaining;
            // How long the operator has been looking at one place that is not Marian,
            // at least Alive if something moves there.
            public float Fixed;
            // On the way back to his room.
            public bool Home;
        }

        public const float Alive = 9f;

        public int Action { get; private set; }
        public bool Awaiting => pending > 0 && pendingManual;
        public bool Manual { get; private set; }
        // The panel shows a gesture or a change of stance.
        public bool Showing => Manual || now - posedAt < 2.3f;
        public float Age { get; private set; }
        public float Weight { get; private set; }
        public int PrintNumber { get; private set; }

        // A stance leaves while the next one is already on its way.
        const float Lower = .9f, Overlap = .42f, Raise = 1.08f, Handover = .6f;
        public int Stance { get; private set; }
        public int LastStance { get; private set; }
        public float StanceIn => Smooth((now - stanceAt - Overlap) / Raise);
        public float StanceOut => 1f - Smooth((now - stanceAt) / Lower);
        // 1 when the hand belongs to the stance, 0 when something else needs it.
        public float RightFree => Smooth(right);
        public float LeftFree => Smooth(left);
        // 1 when nothing asks for his attention and he may look around.
        public float Calm => Smooth(calm);
        float now, stanceAt, stanceDue, right, left, calm, posedAt = -9f;
        int stanceCount;
        static float Smooth(float x) { x = Math.Max(0f, Math.Min(1f, x)); return x * x * (3f - 2f * x); }
        int pending, last, before, previous, order;
        // When he did each of them last, counted in gestures. 0 means never.
        readonly int[] used = new int[Farewell + 1];
        bool rolling;
        float ended;
        float start, due, clock, stopping, seen, away, mirror, nodAt, baseline, nodDue, followDue;
        // Answers to one long stare: he looks back, his collar gets tight, he asks.
        static readonly float[] Patience = { 3.1f, 10.5f, 18.5f };
        static readonly int[] Replies = { Look, Collar, Ask };
        int answers, follows;
        bool pointed, reflected, dipping, pendingManual, first;
        float nodPeak;
        int printCount;

        public void Begin(int trips)
        {
            if (trips == 0)
            {
                last = before = previous = order = printCount = stanceCount = follows = 0;
                Array.Clear(used, 0, used.Length);
            }
            CancelAction();
            seen = away = mirror = nodAt = -1;
            pointed = reflected = dipping = false;
            answers = 0;
            nodDue = 0f;
            followDue = 5f + 9f * follows;
            follows = 0;
            rolling = false;
            ended = -9f;
            // Usually he does something soon after his request. Every fourth ride stays
            // uneventful for longer. The first test ride still shows the characteristic
            // single-handed camera inspection.
            first = trips == 0;
            due = first ? 3.98f : Quiet(trips) ? 13f : 3.7f + trips * 7 % 5 * .6f;
            // He walks in with his arms down and settles after a moment.
            Stance = LastStance = MarianArms.Sides;
            now = 0f;
            stanceAt = posedAt = -9f;
            stanceDue = 1.9f + trips * 3 % 4 * .6f;
            right = left = 1f;
            calm = 0f;
        }

        static bool Quiet(int trips) => trips % 4 == 3;

        static readonly int[][] Habits =
        {
            new[] { MarianArms.Behind, MarianArms.Camera, MarianArms.Sides, MarianArms.Strap },     // Cheerful
            new[] { MarianArms.Camera, MarianArms.Clasp, MarianArms.Behind, MarianArms.Pocket },    // Thoughtful
            new[] { MarianArms.Rail, MarianArms.Sides, MarianArms.Clasp, MarianArms.Pocket },       // Tired
            new[] { MarianArms.Camera, MarianArms.Strap, MarianArms.Rail, MarianArms.Clasp },       // Nervous
            new[] { MarianArms.Behind, MarianArms.Pocket, MarianArms.Sides, MarianArms.Rail },      // Irritated
            new[] { MarianArms.Pocket, MarianArms.Clasp, MarianArms.Sides, MarianArms.Rail }        // Sad
        };

        // Something else than the clock suggests a gesture.
        public void Suggest(int action)
        {
            if (Action != 0 || pending > 0) return;
            pending = action;
            pendingManual = false;
        }

        // Frightened, he grabs what he has: the camera, or the rail if he holds it already.
        public void Clutch()
        {
            if (Stance != MarianArms.Rail && Stance != MarianArms.Camera && now - stanceAt > 1.5f) Take(MarianArms.Camera, now);
            stanceDue = Math.Max(stanceDue, now + 7f);
        }

        void Take(int stance, float t)
        {
            LastStance = Stance;
            Stance = stance;
            stanceAt = t;
        }

        // He changes his stance now and then, a nervous man twice as often.
        void Stand(Input x, float dt)
        {
            // The stance takes the hand back while the gesture is still leaving.
            int busy = (x.Shooting ? 3 : 0) | (x.Braking ? 1 : 0) |
                (Action != 0 && stopping < 0 && now - start < Seconds[Action] - Handover ? Led(Action) : 0);
            // Hands on the camera stay there. Only a cloth or the strap calls the left one away.
            if (Stance == MarianArms.Camera) busy = (Action == Wipe || Action == Strap) && busy != 0 ? 2 : 0;
            right = Toward(right, (busy & 1) == 0 ? 1f : 0f, dt / Handover);
            left = Toward(left, (busy & 2) == 0 ? 1f : 0f, dt / Handover);
            if (x.Leaving || x.Braking || x.Shooting || now < stanceDue || Action != 0 || now - stanceAt < 1.7f) return;
            // One after another, so every ride shows a different one.
            var habits = Habits[(int)x.Mood];
            int next = habits[stanceCount++ % habits.Length];
            if (next == Stance) next = habits[stanceCount++ % habits.Length];
            if (next != Stance) Take(next, now);
            stanceDue = now + (x.Mood == MarianMood.Nervous ? 6.3f : 12.6f) + (x.Trip + stanceCount) * 5 % 6;
        }

        static float Toward(float value, float goal, float step) =>
            value < goal ? Math.Min(goal, value + step) : Math.Max(goal, value - step);

        public void CancelAction()
        {
            pendingManual = false;
            pending = Action = 0;
            start = stopping = clock = -1;
            Manual = false;
            Age = Weight = 0;
        }

        void Start(int action, float t, bool manual)
        {
            Action = action;
            Manual = manual;
            stopping = -1;
            start = t;
            Age = 0;
            Weight = 1;
            if (action == Print) PrintNumber = printCount++ % 2;
            if (action == Look || action == Nod) answers = Math.Max(answers, 1);
            // The third stare at the same wall no longer interests him that much.
            if (action == Follow) followDue = t + 17f * ++follows;
            if (action == Point) pointed = true;
            if (action == Mirror) reflected = true;
            previous = before;
            before = last;
            last = action;
            used[action] = ++order;
            first = false;
        }

        int Choose(Input x)
        {
            if (first) return Fits(Inspect, x) ? Inspect : 0;
            // What he has not done for the longest time, habits of his mood twice as often. A little
            // disorder comes from the numbers of the ride, not from the random stream of the lift.
            var favourite = Favourites[(int)x.Mood];
            int best = 0, most = -1;
            foreach (int id in Options)
            {
                if (id == last || id == before || id == previous || !Suits(id, x) || !Fits(id, x)) continue;
                int rest = used[id] == 0 ? 24 : Math.Min(24, order - used[id]);
                int value = (Array.IndexOf(favourite, id) < 0 ? 4 : 8) * rest + (37 * id + 11 * x.Trip + 7 * order) % 17;
                if (value <= most) continue;
                most = value;
                best = id;
            }
            return best;
        }

        static readonly int[] Options =
        {
            Moustache, Counter, Yawn, Rub, Wipe, Nape, Stretch, Listen, Inspect, Sigh, Key, Strap,
            Throat, Rock, Print, Cloth, Cough, Snap, Doors, Cancel, Spine, Shrug
        };

        static readonly int[][] Favourites =
        {
            new[] { Print, Rock, Snap, Moustache, Key },          // Cheerful
            new[] { Wipe, Counter, Print, Inspect, Nape },        // Thoughtful
            new[] { Yawn, Spine, Cloth, Stretch, Nape },          // Tired
            new[] { Rub, Listen, Doors, Cloth, Counter },         // Nervous
            new[] { Throat, Shrug, Strap, Doors, Stretch },       // Irritated
            new[] { Sigh, Cancel, Key, Shrug, Inspect }           // Sad
        };

        // Nothing starts that the brakes or his own reminder would cut in half.
        static bool Fits(int id, Input x) => (x.Remaining <= 0f || x.Remaining >= Seconds[id]) &&
            (x.Wrong || x.Waiting <= 0f || x.Waiting >= 10f || x.Waiting + Seconds[id] <= 9.6f);

        static bool Suits(int id, Input x)
        {
            bool warm = x.Mood == MarianMood.Cheerful || x.Mood == MarianMood.Thoughtful;
            switch (id)
            {
                case Print: return x.Trip >= 2 && x.Mood != MarianMood.Irritated && x.Mood != MarianMood.Sad;
                case Yawn: return x.Fatigue >= .32f;
                case Spine: case Cloth: return x.Fatigue >= .2f || x.Mood == MarianMood.Tired;
                case Key: return x.Home;
                case Rock: return warm;
                // The flash goes off in the operator's eyes, so not too often.
                case Snap: return warm && x.Trip % 3 == 1;
                case Listen: return x.Trip % 2 == 1 || x.Mood == MarianMood.Nervous;
                default: return true;
            }
        }

        // A brief downward mouse movement and return, not a held pitch, a
        // horizontal glance or an automatic F/R camera interpolation.
        bool Nodded(Input x, float dt)
        {
            float t = x.Time;
            if (!x.CanNod || x.AtMirror || dt > .18f || t < nodDue || (!dipping && !x.Seen))
            {
                dipping = false;
                baseline = x.Pitch;
                return false;
            }
            float delta = x.Pitch - baseline;
            if (!dipping)
            {
                if (delta < 2.4f)
                {
                    baseline += (x.Pitch - baseline) * Math.Min(1f, 6f * dt);
                    return false;
                }
                dipping = true;
                nodAt = t;
                nodPeak = 0;
            }
            nodPeak = Math.Max(nodPeak, delta);
            if (nodPeak > 19f || t - nodAt > .90f || delta < -5f)
            {
                dipping = false;
                baseline = x.Pitch;
            }
            else if (nodPeak >= 5f && delta <= 1.8f && x.Seen && t - nodAt >= .09f)
            {
                dipping = false;
                nodDue = t + 5.8f;
                return true;
            }
            return false;
        }

        public void Tick(Input x)
        {
            float t = x.Time;
            if (clock == t && x.Command == 0) return;
            float dt = clock < 0 ? 1f : Math.Max(0f, t - clock);
            clock = now = t;
            if (x.Command == FreeStance) stanceDue = t;
            else if (x.Command >= FirstStance)
            {
                Take(x.Command - FirstStance, t);
                posedAt = t;
                stanceDue = t + 25f;
            }
            else if (x.Command > 0) { pending = x.Command; pendingManual = true; }
            if (x.Selected || x.Leaving) pending = 0;
            bool nod = Nodded(x, dt);
            if (x.AtMirror)
            {
                if (mirror < 0f) mirror = t;
            }
            else { mirror = -1f; reflected = false; }
            if (x.Seen && !x.AtMirror)
            {
                if (seen < 0) seen = t;
                away = -1;
            }
            else
            {
                if (away < 0) away = t;
                if (t - away > .35f) answers = 0;
                seen = -1;
            }
            if (x.Waiting <= 0f) pointed = false;
            Stand(x, dt);
            calm = Toward(calm, Action != 0 || pending > 0 || x.Busy || x.Selected || x.Leaving ? 0f : 1f, dt / .7f);

            if (Action != 0)
            {
                Age = t - start;
                bool interrupted = x.Leaving || x.Selected || pending > 0 || x.Busy ||
                    (!Manual && ((Action == Look && away >= 0f) || (Action == Mirror && !x.AtMirror) || nod));
                if (interrupted && stopping < 0) stopping = t;
                if (stopping >= 0)
                {
                    // An arm stretched behind him takes longer to come back.
                    Weight = 1f - Smooth((t - stopping) / (Action == Point ? 1.05f : .75f));
                }
                if (Age >= Seconds[Action] || Weight <= 0f)
                {
                    Action = 0;
                    Manual = false;
                    Weight = 0;
                    ended = t;
                    due = t + 6.2f + (x.Trip + last + order) % 5;
                }
            }

            // A longer way between two floors is a good moment, unless he has just finished something.
            if (x.Remaining > 0f && !rolling && !Quiet(x.Trip)) due = Math.Min(due, Math.Max(t + 2f, ended + 3.4f));
            rolling = x.Remaining > 0f;

            if (nod && !Manual && pending == 0 && !x.Busy) { pending = Nod; pendingManual = false; }
            if (x.Busy || x.Leaving || x.Selected || Action != 0) return;
            if (pending > 0)
            {
                Start(pending, t, pendingManual);
                pending = 0;
            }
            else if (!pointed && x.Waiting > (x.Wrong ? 6.7f : 13.4f)) Start(Point, t, false);
            else if (!reflected && mirror >= 0f && t - mirror > .72f &&
                     (x.Trip + (int)x.Mood) % 3 != 2) Start(Mirror, t, false);
            else if (answers < Replies.Length && seen >= 0f && t - seen > Patience[answers] && Fits(Replies[answers], x))
                Start(Replies[answers++], t, false);
            else if (x.Fixed > 2.3f && (t >= followDue || x.Fixed >= Alive) && Fits(Follow, x)) Start(Follow, t, false);
            else if (t >= due && t - stanceAt > 1.2f && !(x.Waiting >= 10f && x.Waiting < 13.5f && !x.Wrong))
            {
                int next = Choose(x);
                // Too little time on this ride. He tries again after the next stop.
                if (next == 0) due = t + 2.5f;
                else Start(next, t, false);
            }
        }
    }
}
