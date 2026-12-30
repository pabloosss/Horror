using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // What a passenger could notice on the landing.
    public struct Omen
    {
        // Seconds since the painting came to life, 0 for a calm one.
        public float Painting;
        // The dark corridor of test 29: lamps that are out and the place of the visitor.
        public bool Dark, Blackout;
        public int LampsOut, Place;
        // Where to look, in world space.
        public Vector3 Point;
    }

    // Decides what the landing does while the doors stand open: nothing, a painting
    // that comes alive (test 28) or the lamps that go out (test 29).
    sealed class HallEvents
    {
        enum Plan { Nothing, Painting, Dark }

        // Stops that have to pass before the lights may go out again.
        const int QuietStops = 3;

        readonly Corridor[] halls;
        readonly Transform cabin;
        readonly CabinFlicker fixture;
        readonly HallVisitor visitor = new HallVisitor();
        readonly PictureHaunt haunt = new PictureHaunt();
        readonly DarkHall dark = new DarkHall();
        readonly System.Random random = new System.Random();
        readonly List<int> choice = new List<int>();
        readonly GameObject speaker;
        readonly AudioSource sound;
        readonly AudioClip step, breath, slam, tap, latch;
        Corridor hall;
        Plan plan;
        TestEvent test;
        float wait, lean;
        int painting = -1, quiet = 1;
        bool dimmed;

        public bool Busy => haunt.Active || dark.Active;
        internal HallVisitor Visitor => visitor;

        public Omen Omen
        {
            get
            {
                if (hall && dark.Active)
                    return new Omen { Dark = true, Blackout = dark.Cabin < .5f, LampsOut = dark.LampsOut, Place = dark.Place,
                        Point = dark.Place >= 0 ? hall.Place(dark.Place) + Vector3.up * 1.6f : hall.LampPosition(Mathf.Max(0, dark.LampsOut - 1)) };
                if (hall && haunt.Active)
                    return new Omen { Place = -1, Painting = haunt.Lived, Point = hall.PaintingPosition(painting) };
                return new Omen { Place = -1 };
            }
        }

        public void Hush() => haunt.Leave();

        public HallEvents(Corridor[] halls, Transform cabin, CabinFlicker fixture)
        {
            this.halls = halls;
            this.cabin = cabin;
            this.fixture = fixture;
            speaker = new GameObject("Dźwięki korytarza");
            sound = speaker.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 1f;
            sound.minDistance = 2f;
            sound.maxDistance = 22f;
            sound.dopplerLevel = 0f;
            step = Resources.Load<AudioClip>("Audio/heel");
            breath = Resources.Load<AudioClip>("Audio/breath");
            slam = Resources.Load<AudioClip>("Audio/slam");
            tap = Resources.Load<AudioClip>("Audio/door_tap");
            latch = Resources.Load<AudioClip>("Audio/latch");
        }

        void Play(AudioClip clip, Vector3 at, float volume)
        {
            if (!clip) return;
            speaker.transform.position = at;
            sound.PlayOneShot(clip, volume);
        }

        void Arrive(int floor, TestEvent requested, int paintingChance, int darkChance)
        {
            hall = halls[floor];
            test = requested;
            ++quiet;
            if (requested == TestEvent.HauntedPaintings) plan = Plan.Painting;
            else if (requested == TestEvent.DarkCorridor) plan = Plan.Dark;
            else if (requested == TestEvent.MirrorFlicker || RideScares.Supports(requested) || SpiderDirector.Supports(requested)) plan = Plan.Nothing;
            else if (quiet > QuietStops && random.Next(100) < darkChance) plan = Plan.Dark;
            else plan = random.Next(100) < paintingChance ? Plan.Painting : Plan.Nothing;
            bool forced = requested == TestEvent.HauntedPaintings || requested == TestEvent.DarkCorridor;
            wait = forced ? .8f : 1.6f + 3.2f * (float)random.NextDouble();
        }

        // From the seat every painting can be seen, close to the mirror only those that hang behind the operator.
        // The same one does not change twice in a row unless it is alone.
        int Pick(bool mirror)
        {
            choice.Clear();
            for (int i = 0; i < hall.Paintings; ++i)
                if (!mirror || hall.InMirror(i)) choice.Add(i);
            if (choice.Count > 1) choice.Remove(painting);
            return choice.Count == 0 ? -1 : choice[random.Next(choice.Count)];
        }

        void Begin(bool mirror)
        {
            if (plan == Plan.Dark)
            {
                quiet = 0;
                lean = (random.Next(2) == 0 ? -1f : 1f) * (14f + 12f * (float)random.NextDouble());
                dark.Begin(hall.Lamps, GameSettings.CalmFlicker);
                return;
            }
            painting = Pick(mirror);
            if (painting < 0) plan = Plan.Nothing;
            else haunt.Begin(random);
        }

        // `waiting`: the doors are open and somebody in the lift looks at the landing.
        public void Tick(float dt, bool waiting, LiftMotion lift, bool mirror, TestEvent requested,
                         int paintingChance, int darkChance)
        {
            if (hall == null)
            {
                if (!waiting || lift.Current >= halls.Length || !halls[lift.Current]) return;
                Arrive(lift.Current, requested, paintingChance, darkChance);
            }
            if (waiting && !Busy && plan != Plan.Nothing && (wait -= dt) <= 0f) Begin(mirror);

            if (haunt.Active)
            {
                haunt.Tick(dt);
                hall.Pose(painting, haunt.Frame, haunt.Next, haunt.Alive, haunt.Swing);
                if (haunt.Jerk) Play(latch, hall.PaintingPosition(painting), .4f);
                if (!haunt.Active) Repeat(2.2f);
            }
            if (dark.Active) Darken(dt, lift);

            // The doors are shut. The next stop starts with an ordinary landing.
            if (lift.State == LiftMotion.Phase.Moving || lift.State == LiftMotion.Phase.Closed) Leave();
        }

        // A test shows its event again and again. In the game once per stop is enough.
        void Repeat(float pause)
        {
            wait = pause;
            if (test != TestEvent.HauntedPaintings && test != TestEvent.DarkCorridor) plan = Plan.Nothing;
        }

        void Darken(float dt, LiftMotion lift)
        {
            dark.Tick(dt, lift.State, lift.DoorOpen);
            hall.SetLamps(dark.Flash ? hall.LampsBehind(dark.Place) : dark.LampsOut, dark.Lamps);
            Vector3 door = cabin.TransformPoint(-.22f, 1.2f, 1.5f);
            Vector3 feet = dark.Place >= 0 ? hall.Place(dark.Place) : door;
            foreach (var cue in dark.Sounds)
            {
                Vector3 mouth = feet + Vector3.up * 1.7f;
                switch (cue)
                {
                    case DarkHall.Cue.Lamp: Play(fixture.Arc, hall.LampPosition(Mathf.Max(0, dark.LampsOut - 1)), .55f); break;
                    case DarkHall.Cue.Flash: Play(fixture.Arc, mouth, .4f); break;
                    case DarkHall.Cue.Step: Play(step, feet, .9f); break;
                    case DarkHall.Cue.Breath: Play(breath, mouth, .8f); break;
                    case DarkHall.Cue.Blackout: Play(slam, door, .8f); break;
                    case DarkHall.Cue.Tap: Play(tap, door, 1f); break;
                }
            }
            if (dark.Place >= 0)
            {
                float near = (float)dark.Place / (DarkHall.Places - 1);
                // The nearest lamp hangs between him and the lift.
                Vector3 lamp = Vector3.MoveTowards(feet, door, 1.3f);
                Vector3 ceiling = cabin.TransformPoint(0f, 2.2f, .2f);
                visitor.Pose(feet, cabin.TransformPoint(0f, 1.5f, -.8f), dark.Eyes, lean * near,
                    new Vector4(lamp.x, feet.y + 2.35f, lamp.z, dark.Lamps), new Vector4(ceiling.x, ceiling.y, ceiling.z, dark.Cabin));
            }
            else visitor.Hide();

            if (dark.Cabin < 1f || dimmed)
            {
                fixture.Apply(dark.Cabin, false);
                dimmed = dark.Cabin < 1f;
            }
            if (!dark.Active) Repeat(5f);
        }

        void Leave()
        {
            Calm();
            hall = null;
            plan = Plan.Nothing;
        }

        void Calm()
        {
            haunt.Reset();
            dark.Reset();
            visitor.Hide();
            if (hall) hall.Calm();
            if (dimmed) fixture.Apply(1f, false);
            dimmed = false;
        }

        // Backspace and every new test start from here.
        public void Reset()
        {
            Leave();
            painting = -1;
            quiet = 1;
            if (sound) sound.Stop();
        }

        public void Dispose()
        {
            Calm();
            visitor.Dispose();
            if (speaker) Object.Destroy(speaker);
        }
    }
}
