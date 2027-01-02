using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.GuestCue.Phase;
using Object = UnityEngine.Object;

namespace Winda
{
    // Both views share one passenger clock, gesture selection and voice.
    sealed partial class MarianPassenger : IGuestView
    {
        const string Human = "Marian/MarianV2";
        const string ShaderPath = "Marian/MarianSkin";
        readonly CabinMirror mirror;
        readonly LiftStation station;
        readonly MarianBehaviour behaviour = new MarianBehaviour();
        readonly MarianAlarm alarm = new MarianAlarm();
        float selectedAt = float.NegativeInfinity;
        int selectedFloor;
        // What the operator is looking at and since when.
        Vector3 lookedAt, stared;
        float staredAt;
        bool overShoulder;
        float further;
        // The last place in the cabin that Marian has checked and on which ride.
        Vector3 known;
        int knownTrip = -9;
        public bool PreviewingGesture => MarianPanel.Enabled && !PreviewingVoice &&
            (behaviour.Showing || behaviour.Awaiting || shotAt > float.NegativeInfinity ||
             gestureId != MarianPanel.GestureId || shotId != MarianPanel.ShotId);

        public void Selected(int floor, float t)
        {
            selectedFloor = floor;
            selectedAt = t;
        }
        readonly Material material;
        readonly Figure real;
        readonly Transform cabin;
        Figure reflected;
        bool split;
        bool replay;
        float replayStart;
        public bool PreviewingVoice => MarianPanel.Enabled && (replay || speechId != MarianPanel.SpeechId);
        float shotAt = float.NegativeInfinity;
        int shotId, speechId, gestureId;
        // The flash of a photograph taken of the operator, 0 to 1.
        public float Dazzle { get; private set; }
        public Vector3 PreviewEyes => (split && MarianPanel.ViewMirror ? reflected : real).Eyes.position;
        readonly PassengerVoice voice;
        readonly AudioSource steps;
        readonly AudioClip heel;
        readonly ContactShadow shadow;
        Phase previous;
        int contacts;
        bool requesting, reminding, moving, wrong;
        float askedAt, movedAt, reminderAt;

        public static bool Ready() =>
            Figure.Valid(Human) && Resources.Load<Shader>(ShaderPath) &&
            Resources.Load<Shader>("Monsters/Kontakt") && Resources.Load<AudioClip>("Audio/heel");

        public MarianPassenger(Transform cabin, CabinMirror mirror, LiftStation station)
        {
            this.station = station;
            this.mirror = mirror;
            this.cabin = cabin;
            material = MarianFace.Dress(Resources.Load<Shader>(ShaderPath), Human);
            real = new Figure(cabin, Human, material);
            voice = new PassengerVoice(real.Head, PassengerRoster.Profile(GuestId.Marian));
            shadow = new ContactShadow(cabin);
            heel = Resources.Load<AudioClip>("Audio/heel");
            steps = new GameObject("Marian — kroki").AddComponent<AudioSource>();
            steps.transform.SetParent(cabin, false);
            steps.playOnAwake = false;
            steps.spatialBlend = .9f;
            steps.minDistance = 1.3f;
            steps.maxDistance = 7f;
            steps.dopplerLevel = 0f;
        }

        public void Hide()
        {
            real.Hide();
            reflected?.Hide();
            real.Layer = 0;
            split = replay = false;
            ResetScare();
            ForgetSpider();
            Dazzle = 0f;
            selectedAt = float.NegativeInfinity;
            behaviour.CancelAction();
            alarm.Reset();
            shotAt = float.NegativeInfinity;
            shotId = MarianPanel.ShotId;
            speechId = MarianPanel.SpeechId;
            gestureId = MarianPanel.GestureId;
            shadow.Hide();
            voice.Stop();
            steps.Stop();
            previous = Phase.Quiet;
            requesting = reminding = moving = wrong = false;
            contacts = 0;
        }

        // He always stands in front of the player.
        void IGuestView.Present() { }

        public void Dispose()
        {
            voice.Stop();
            real.Dispose();
            reflected?.Dispose();
            shadow.Dispose();
            Object.Destroy(material);
        }

        public void Pose(NightShift shift)
        {
            var cue = shift?.Marian;
            bool waiting = shift?.Waits(GuestId.Marian) == true;
            if (cue == null || !cue.Active && !waiting)
            {
                if (previous != Phase.Quiet) Hide();
                return;
            }

            // Hold the first entry frame as the doors open. The ten real
            // footfalls start at frame 16, then repeat every 15 frames at 30 Hz.
            var phase = waiting ? Phase.Boarding : cue.State;
            float t = waiting ? 0f : cue.Time;
            if (previous != phase) contacts = 0;
            var pose = default(Gesture);
            if (phase == Phase.Riding)
            {
                if (previous != phase)
                {
                    behaviour.Begin(shift.MarianState.Trips);
                    alarm.Reset();
                    staredAt = 0f;
                    selectedAt = float.NegativeInfinity;
                    askedAt = movedAt = reminderAt = float.NegativeInfinity;
                    requesting = reminding = moving = wrong = false;
                }
                // A quick button press must not cancel an ongoing acknowledgement.
                if (shift.Requesting && !requesting)
                {
                    askedAt = t;
                    wrong = shift.WrongStop;
                }
                requesting = shift.Requesting;
                if (shift.WaitingReminder && !reminding) reminderAt = t;
                reminding = shift.WaitingReminder;
                bool inMotion = shift.Lift.State == LiftMotion.Phase.Moving;
                if (inMotion && !moving) movedAt = t;
                moving = inMotion;
                pose = Gesture.At(t - askedAt, wrong,
                    t - reminderAt, t - movedAt);
            }
            bool paused = AudioListener.pause;
            if (!paused)
            {
                if (replay)
                {
                    MarianSpeech.Tick();
                    replay = voice.Playing || MarianSpeech.Active;
                }
                else
                {
                    Warn(shift,phase);
                    voice.Tick(cue,shift,SpiderLine);
                }
            }
            bool spider = !station.SpiderPreview && station.SpiderEvent != TestEvent.None;
            // Prewarm on door closure. Both cameras share the original rig
            // during the lit gaps. Each pose can be sampled at an absolute time.
            var flicker = shift.Flicker;
            var scare = shift.Scare;
            bool delay = scare.Is(TestEvent.MirrorDelay) && PerformanceHUD.MirrorEnabled;
            bool preview = MarianPanel.Enabled && MarianPanel.PreviewMirror;
            bool separate = preview || delay || flicker.Visible && PerformanceHUD.MirrorEnabled;
            if (reflected == null && (preview || PerformanceHUD.MirrorEnabled &&
                (flicker.Planned || scare.Kind == TestEvent.MirrorDelay)))
                reflected = new Figure(cabin, Human, material, true);
            if (split != separate)
            {
                split = separate;
                real.Layer = split ? CabinMirror.CabinOnly : 0;
                if (!split) reflected.Hide();
            }

            int command = 0;
            if (phase != Phase.Riding)
            {
                shotAt = float.NegativeInfinity;
                behaviour.CancelAction();
            }
            else if (!paused && MarianPanel.Enabled)
            {
                if (speechId != MarianPanel.SpeechId)
                {
                    speechId = MarianPanel.SpeechId;
                    voice.PreviewMarian();
                    replay = true;
                    replayStart = Time.time;
                    behaviour.CancelAction();
                    shotAt = float.NegativeInfinity;
                }
                // A new manual action supersedes a paused voice rehearsal.
                if (replay && (shotId != MarianPanel.ShotId || gestureId != MarianPanel.GestureId))
                {
                    voice.Stop();
                    replay = false;
                    behaviour.CancelAction();
                }
                if (shotId != MarianPanel.ShotId)
                {
                    shotId = MarianPanel.ShotId;
                    shotAt = t;
                    behaviour.CancelAction();
                }
                if (gestureId != MarianPanel.GestureId)
                {
                    gestureId = MarianPanel.GestureId;
                    shotAt = float.NegativeInfinity;
                    command = MarianPanel.GestureAction;
                }
            }

            // During a replay the lift clock stays put. Give the preview its
            // own idle time, so reminders cannot cut through the recorded line.
            if (replay)
            {
                t = Time.time - replayStart;
                pose = new Gesture { turn = .83f, nod = 3.5f * Pulse(t, .14f, .52f, .61f, 1.06f) };
            }
            if (t - shotAt >= MarianCameraV2.Duration) shotAt = float.NegativeInfinity;
            float shot = shotAt > float.NegativeInfinity ? t - shotAt : -1f;
            bool snap = false;
            var viewer = mirror.Viewer.transform;
            var state = shift.MarianState;
            pose.mood = state.Mood;
            pose.fatigue = state.Fatigue;
            pose.nerves = state.Mood == MarianMood.Nervous ? 1f : .07f + .19f * state.Fatigue;
            if (phase == Phase.Riding && !replay)
            {
                float sinceKey = t - selectedAt;
                bool selected = sinceKey < Gesture.GlanceSeconds, astray = selectedFloor != shift.Destination;
                bool talking = MarianSpeech.Active || shift.Speaking || shift.WaitingReminder || shift.SmallTalk != null;
                bool beforeReminder = !wrong && shift.WaitingSeconds >= 9.55f && shift.WaitingSeconds < 10f;
                var omen = station.Omen;
                // The brakes will need his hands.
                float remaining = moving ? Mathf.Max(.01f, shift.Lift.BeforeBrakes) : 0f;
                if (!paused)
                {
                    if (alarm.Tick(t, flicker, omen, shift.Lift.State)) behaviour.Clutch();
                    if (alarm.Over(t) && (!moving || remaining > 5.4f)) behaviour.Suggest(MarianBehaviour.Cloth);
                    int before = behaviour.Action;
                    float gazing = Gaze(viewer, omen, t, state.Trips);
                    bool seen = Vector3.Dot(viewer.forward, (real.Eyes.position - viewer.position).normalized) > .994f;
                    behaviour.Tick(new MarianBehaviour.Input
                    {
                        Time = t, Trip = state.Trips, Waiting = shift.WaitingSeconds,
                        Mood = state.Mood, Fatigue = state.Fatigue, Wrong = shift.WrongStop,
                        Seen = seen && station.CanAcknowledge, Pitch = station.ViewPitch,
                        CanNod = station.CanAcknowledge, AtMirror = station.MirrorFocused,
                        Selected = selected, Leaving = shift.ExitBlend > 0f,
                        Fixed = gazing, Home = shift.Destination == shift.Passenger.Home,
                        Busy = talking || spider || shift.Odnoze.Active || scare.Active || alarm.Busy(t) || (beforeReminder && !PreviewingGesture) || shot >= 0f || shift.Lift.BrakeGrip > 0f ||
                               shift.Lift.State == LiftMotion.Phase.Opening ||
                               shift.Lift.State == LiftMotion.Phase.Closing ||
                               (moving && t - movedAt < 1.96f) || (sinceKey < 3.5f && astray) ||
                               t - askedAt < Gesture.ReplySeconds,
                        Command = command,
                        Remaining = remaining,
                        Shooting = shot >= 0f, Braking = shift.Lift.BrakeGrip > .02f
                    });
                    if (behaviour.Action == MarianBehaviour.Follow)
                    {
                        if (before != MarianBehaviour.Follow)
                        {
                            stared = lookedAt;
                            known = cabin.InverseTransformPoint(stared);
                            // He decides once which way to turn. His front is 11° away from the back wall.
                            overShoulder = Vector3.Angle(new Vector3(known.x - .80f, 0f, known.z - .19f),
                                new Vector3(.184f, 0f, -.983f)) >= 62f;
                            further = Further(known);
                            knownTrip = state.Trips;
                        }
                        // He turns to see what the operator stares at. Too late.
                        if (omen.Painting > 0f && behaviour.Age > .5f) station.HushPainting();
                    }
                }
                snap = behaviour.Action == MarianBehaviour.Snap;
                pose.brake = shift.Lift.BrakeGrip;
                pose.Stand(behaviour);
                pose.impulse = shift.Lift.CabinImpulse;
                pose.inhale = Mathf.Max(Pulse(t, 0f, .22f, .62f, .87f) *
                    (askedAt < 0f ? 1f : 1f - Mathf.InverseLerp(0f, .28f, t - askedAt)),
                    !wrong && !PreviewingGesture ? Pulse(shift.WaitingSeconds, 9.5f, 9.9f, 9.96f, 10.1f) : 0f);
                if (shift.Lift.State == LiftMotion.Phase.Opening)
                    pose.inhale = Mathf.Max(pose.inhale, Pulse(shift.Lift.DoorOpen, .12f, .74f, .93f, 1f));
                if (shift.SmallTalk != null)
                    pose.turn = Mathf.Max(pose.turn, .63f * Pulse(t - movedAt, 3f, 3.64f, 5.94f, 6.96f));
                pose.concern = Mathf.Max(pose.concern, .095f * Mathf.Min(3, state.Mistakes) * pose.turn);
                pose.aim = pose.key = station.KeyPosition(shift.Destination);
                pose.glass = mirror.VirtualEye;
                pose.Action(behaviour, sinceKey, station.KeyPosition(selectedFloor));
                // Before the doors open he turns towards them, after a wrong button to the operator.
                float arriving = moving ? Ease(shift.Lift.MovingSeconds - shift.Lift.TravelDuration, -1.55f, -.6f) :
                    shift.Lift.State == LiftMotion.Phase.Opening ? 1f :
                    movedAt > float.NegativeInfinity ? 1f - Ease(t - askedAt, 0f, .75f) : 0f;
                if (astray) pose.Wonder(Pulse(sinceKey, 1.15f, 1.8f, 2.7f, 3.45f));
                pose.Await(arriving * (1f - pose.turn));
                if (behaviour.Action == MarianBehaviour.Follow) pose.Follow(stared, overShoulder, further);
                var fear = omen.Dark ? omen.Point : cabin.TransformPoint(-.22f, 1.5f, 1.3f);
                pose.Frighten(alarm.At(t), fear, Further(cabin.InverseTransformPoint(fear)), t);
                pose.Wander(behaviour, t, state.Trips);
                if (shot >= 0f)
                {
                    // Ordered from the panel, he photographs what is right in front of him.
                    float other = 1f - Pulse(shot, 0f, .5f, MarianCameraV2.Duration - .6f, MarianCameraV2.Duration);
                    pose.turn *= other;
                    pose.doors *= other;
                    pose.gazeX *= other;
                    pose.gazeY *= other;
                }
                if (snap) shot = behaviour.Age;
                pose.rest = !talking && !selected && shot < 0f && pose.id == 0 ?
                    Mathf.Clamp01(1f - pose.brake - pose.turn - pose.doors) : 0f;
            }
            if (phase != Phase.Riding) pose.Walk(phase == Phase.Exiting, t, state);
            if (!replay) SpiderReaction(phase,t,ref pose,ref shot);
            if (phase == Phase.Riding && shift.Odnoze.Active && !replay)
                WatchCeiling(shift.Odnoze, station.OdnozePoint, ref pose);
            Dazzle = snap ? pose.weight * MarianCameraV2.Glare(shot) * Mathf.InverseLerp(.3f, .8f,
                Vector3.Dot(viewer.forward, (real.Eyes.position - viewer.position).normalized)) : 0f;
            int trip = state.Trips;
            if (phase == Phase.Riding && scare.Active && !replay) React(shift, viewer, ref pose);
            else nearEyes = behind = default;
            bool precise = previous != phase || paused || PreviewingGesture || PreviewingVoice ||
                MarianPanel.CustomReflection || spider || taken || shift.Odnoze.Active || scare.Active || flicker.Visible || shot >= 0f || shift.ExitBlend > 0f;
            real.Sample(phase, t, shift.ExitBlend, viewer.position, pose, shot, trip, precise);
            if (delay) Delay(scare, t, viewer.position, pose, shot, trip, shift.ExitBlend);
            else historyCount = 0;
            if (split && !delay)
            {
                pose.monster = flicker.Visible;
                pose.stare = flicker.Staring;
                if (pose.monster)
                {
                    pose.glass = mirror.VirtualEye;
                    pose.mirrorLook = Mathf.Max(pose.mirrorLook, .72f);
                }
                reflected.Sample(phase, t, shift.ExitBlend, viewer.position, pose, shot, trip);
            }
            if (cue.Crossing && !paused && !taken)
            {
                int count = Mathf.Clamp(Mathf.FloorToInt((t * 30f - 1f) / 15f), 0, 10);
                if (count > contacts)
                {
                    bool left = ((count & 1) == 1) == (phase == Phase.Exiting);
                    steps.transform.position = (left ? real.Left : real.Right).position;
                    steps.pitch = left ? .86f : .91f;
                    steps.PlayOneShot(heel, .3f);
                    contacts = count;
                }
            }
            shadow.Track(real.Left, real.Right, 0, Vector3.zero);
            previous = phase;
        }

        // Seconds the operator has been looking at one place. Marian himself, the doors in
        // front of the seat and quick glances do not count.
        float Gaze(Transform viewer, Omen omen, float t, int trip)
        {
            var forward = viewer.forward;
            bool away = station.CanAcknowledge && !station.LooksAhead &&
                Vector3.Dot(forward, (real.Eyes.position - viewer.position).normalized) < .88f;
            bool painting = omen.Painting > 0f && Vector3.Dot(forward, (omen.Point - viewer.position).normalized) > .985f;
            if (!(away || painting && station.CanAcknowledge))
            {
                staredAt = t;
                return 0f;
            }
            var point = painting ? omen.Point : station.LookedAt(viewer.position, forward);
            bool same = Vector3.Dot(forward, (lookedAt - viewer.position).normalized) > .990f;
            if (!same)
            {
                lookedAt = point;
                staredAt = t;
            }
            // There was nothing there a moment ago. He is quicker to check a new landing.
            var place = cabin.InverseTransformPoint(point);
            bool landing = place.z > 1.3f;
            if (!painting && trip >= knownTrip && trip - knownTrip < (landing ? 2 : 4) &&
                landing == known.z > 1.3f && (landing || Vector3.Distance(place, known) < .7f)) return 0f;
            // Let the operator watch the painting for a while before Marian follows.
            return painting ? (omen.Painting > 1.9f && t - staredAt > 1.1f ? MarianBehaviour.Alive : 0f) : Mathf.Min(5f, t - staredAt);
        }

        // His body, neck and head turn 119° for a button right behind him. The doors need a bit
        // more of a turn and the left wall less. The eyes cover the last 15°.
        static float Further(Vector3 place)
        {
            var way = new Vector3(place.x - .80f, 0f, place.z - .19f).normalized;
            float angle = Mathf.Atan2(-.983f * way.x - .184f * way.z, .184f * way.x - .983f * way.z) * Mathf.Rad2Deg;
            float turn = Mathf.Min((angle < 0f ? angle + 360f : angle) - 15f, 122f);
            return Mathf.Clamp(turn / (119f + 32f * way.x) - 1f, -.5f, .3f);
        }

        static float Ease(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        static float Pulse(float t, float start, float peak, float hold, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(hold, end, t));

        // Independent of the six-second lower-body sway. A verbal interaction
        // takes priority over an idle glance, without interrupting the arm.
        struct Gesture
        {
            public const float GlanceSeconds = 2.02f, ReplySeconds = 3.25f;
            public float camera, lookDown, shoulders, doors, turn, nod, tilt, shake, concern;

            public int id, number;
            public float age, weight, brake, impulse, inhale, rest, nerves, fatigue;
            public float gazeX, gazeY, tip, twist, keyLook, further, mirrorLook;
            // What he looks at behind his right shoulder and the button he points at.
            public Vector3 key, aim, glass, close;
            public MarianMood mood;
            public bool monster, stare;

            // Where the arms rest, see MarianArms.
            public int stance, lastStance;
            public float stanceIn, stanceOut, rightFree, leftFree, rise;
            public Vector3 lean;

            // Looking around on his own, in degrees, and how much of it is left.
            public float yaw, pitch, wander, blink, fear, dragTime;
            public bool wave;

            public static Gesture At(float ask, bool wrong, float reminder, float move)
            {
                float wait = Pulse(reminder, 0f, .52f, 1.43f, 2.12f);
                float reply = Pulse(ask, 0f, .45f, 2.67f, ReplySeconds);
                float attention = Mathf.Max(wait, reply);
                var pose = new Gesture
                {
                    turn = .8f * attention,
                    concern = wrong ? attention : wait * .62f,
                    tilt = 6f * wait,
                    nod = wrong ? 0f : 5f * Pulse(ask, .36f, .63f, .68f, 1.03f),
                    shake = wrong && ask < 1.55f ? 8f * Mathf.Sin(8.5f * ask) *
                        Pulse(ask, .27f, .58f, 1.06f, 1.55f) : 0f
                };

                pose.doors = Pulse(move, .04f, .67f, 1.1f, 1.84f) * (1f - attention);
                pose.gazeX = -.5f * Pulse(move, 0f, .095f, .28f, .64f);
                return pose;
            }

            public void Stand(MarianBehaviour behaviour)
            {
                stance = behaviour.Stance;
                lastStance = behaviour.LastStance;
                stanceIn = behaviour.StanceIn;
                stanceOut = behaviour.StanceOut;
                rightFree = behaviour.RightFree;
                leftFree = behaviour.LeftFree;
            }

            // Nobody speaks and nothing happens: his eyes and his weight wander.
            public void Wander(MarianBehaviour behaviour, float t, int trip)
            {
                wander = behaviour.Calm * (1f - turn) * (1f - doors) * (1f - keyLook) * (1f - mirrorLook);
                var look = MarianGaze.At(t, trip, mood, fatigue);
                yaw += wander * look.yaw;
                pitch += wander * look.pitch;
                gazeX += wander * look.eyeX;
                gazeY += wander * look.eyeY;
                blink = wander * look.blink;
                twist += .24f * yaw;
                lean.x += MarianGaze.Shift(t, trip) * (1f - Mathf.Max(stanceIn, stanceOut) * .4f);
            }

            // The lift brakes, soon the doors will open behind his right shoulder.
            public void Await(float share)
            {
                doors = Mathf.Max(doors, share);
                twist = Mathf.Max(twist, 24f * share);
                gazeX = Mathf.Lerp(gazeX, -.7f, share);
            }

            // The operator pressed another button than he asked for.
            public void Wonder(float share)
            {
                doors *= 1f - share;
                turn = Mathf.Max(turn, .82f * share);
                concern = Mathf.Max(concern, .7f * share);
                tilt += 5f * share;
            }

            // The operator stares at something, so he has a look as well, then asks with his eyes.
            public void Follow(Vector3 point, bool overShoulder, float more)
            {
                float heed = weight * Pulse(age, .1f, .85f, 2.2f, 2.95f);
                if (overShoulder) Behind(point, heed, more);
                else
                {
                    glass = point;
                    mirrorLook = Mathf.Max(mirrorLook, heed);
                }
                turn = Mathf.Max(turn, weight * .85f * Pulse(age, 2.55f, 3.15f, 3.6f, 4.15f));
                concern = Mathf.Max(concern, .3f * weight * Pulse(age, 2.6f, 3.1f, 3.6f, 4.1f));
            }

            // Two things can call him at once, so his eyes travel from one to the other.
            void Heed(Vector3 point, float share, float more = 0f)
            {
                if (share <= 0f) return;
                float part = share / (share + keyLook);
                key = Vector3.Lerp(key, point, part);
                further = Mathf.Lerp(further, more, part);
                keyLook = Mathf.Max(keyLook, share);
            }

            // Over the right shoulder: the panel, the doors and the landing are behind him.
            void Behind(Vector3 point, float share, float more)
            {
                Heed(point, share, more);
                twist = Mathf.Max(twist, 46f * share * (1f + more));
                doors *= 1f - share;
                gazeX = Mathf.Lerp(gazeX, -.75f, share);
            }

            public void Frighten(MarianAlarm.Fright fright, Vector3 where, float more, float t)
            {
                float elsewhere = Mathf.Max(fright.back, Mathf.Max(fright.lamp, fright.look));
                turn = Mathf.Max(turn * (1f - Mathf.Max(fright.back, fright.lamp)), fright.look);
                doors *= 1f - elsewhere;
                Behind(where, fright.back, more);
                // The lamp hangs in the middle of the cabin, to the right of him.
                yaw += 50f * fright.lamp;
                pitch -= 25f * fright.lamp;
                gazeX -= .55f * fright.lamp;
                gazeY += .75f * fright.lamp;
                shoulders = Mathf.Max(shoulders, 1.25f * fright.jolt + .45f * fright.fear) - .5f * fright.relief;
                nod += 8f * fright.jolt + 7f * fright.relief;
                lean += new Vector3(0f, -1.6f * fright.fear, 3.2f * fright.jolt - 2.5f * fright.relief);
                fear = Mathf.Max(fright.fear, .8f * Mathf.Min(1f, fright.jolt));
                nerves = Mathf.Max(nerves, fright.fear);
                concern = Mathf.Max(concern, .4f * fright.look);
                inhale = Mathf.Max(inhale, fright.fear * (.42f + .38f * Mathf.Sin(5.4f * t)));
            }

            // He greets the operator on his way in and says goodbye on his way out.
            public void Walk(bool leaving, float t, MarianState state)
            {
                bool warm = mood != MarianMood.Irritated && mood != MarianMood.Sad;
                if (leaving)
                {
                    // He has already turned to the operator while the doors were opening.
                    turn = 1f - Ease(t, .95f, 1.55f);
                    wave = mood == MarianMood.Cheerful || mood == MarianMood.Thoughtful && state.Trips % 2 == 1;
                    // A nervous man checks once more what he leaves behind.
                    if (mood == MarianMood.Nervous) turn = Mathf.Max(turn, .9f * Pulse(t, 2.5f, 3.05f, 3.5f, 4.2f));
                    return;
                }
                turn = (warm ? 1f : .7f) * Pulse(t, .7f, 1.5f, warm ? 3.1f : 2.3f, warm ? 3.95f : 3f);
                nod = (warm ? 9f : 4f) * Pulse(t, 1.75f, 2.08f, 2.14f, 2.6f);
            }

            public void Action(MarianBehaviour behaviour, float sinceKey, Vector3 pressed)
            {
                id = behaviour.Action;
                weight = behaviour.Weight;
                number = behaviour.PrintNumber;
                age = behaviour.Age;
                float u = age, w = weight;
                float Beat(float a, float b, float c, float d) => w * Pulse(u, a, b, c, d);
                float point = id == MarianBehaviour.Point ? Beat(.08f,1.3f,2.1f,3.3f) : 0f;
                // Only a glance over the shoulder. A full turn in half
                // a second looked as if the neck had snapped.
                float chosen = .44f * Pulse(sinceKey,.12f,.92f,1.12f,GlanceSeconds);
                Heed(aim, point);
                Heed(pressed, chosen);
                doors *= 1f - keyLook;
                // The buttons are behind the right shoulder. Turn through the
                // spine first, then the neck. Eyes lead by roughly 120 ms.
                gazeX -= .85f * Mathf.Max(Pulse(sinceKey,0,.16f,.98f,1.72f),
                    id == MarianBehaviour.Point ? Beat(0,.15f,2.04f,2.8f) : 0);
                twist = Mathf.Max(57f * point, 39f * chosen);
                turn *= 1f - keyLook;
                switch (id)
                {
                    case MarianBehaviour.Wipe:
                        lookDown = Beat(.3f,1.12f,3.8f,4.4f);
                        gazeX += .44f * Beat(.19f,.86f,3.52f,4.37f);
                        tip = 5f * Beat(1.3f,1.55f,3.22f,3.65f);
                        break;
                    case MarianBehaviour.Counter:
                        lookDown = Beat(.35f,1.05f,2.08f,2.85f);
                        gazeX -= .49f * Beat(.19f,.73f,2.11f,2.68f);
                        break;
                    case MarianBehaviour.Strap:
                        tilt += 8f * Beat(.45f,1.05f,2.35f,2.85f);
                        gazeX += .57f * Beat(.29f,.51f,2.21f,2.72f);
                        lookDown = .37f * Beat(.43f,1.02f,2.34f,2.89f);
                        break;
                    case MarianBehaviour.Cancel:
                        turn = Mathf.Max(turn, .67f * Beat(.52f,1.07f,1.9f,2.55f));
                        lookDown = .71f * Beat(2.15f,2.65f,3.03f,3.5f);
                        concern = Mathf.Max(concern, .32f * Beat(1.75f,2.16f,2.69f,3.35f));
                        break;
                    case MarianBehaviour.Print:
                        twist += 14f * Beat(.5f,1.7f,4.16f,5.25f);
                        lookDown = .76f * (Beat(.06f,.55f,.89f,1.78f) + Beat(4.09f,4.58f,5.18f,5.82f));
                        turn = Mathf.Max(turn, .84f * Beat(1.5f,2.11f,3.86f,4.42f));
                        break;
                    case MarianBehaviour.Nod:
                        turn = Mathf.Max(turn, .74f * Beat(.04f,.35f,.86f,1.27f));
                        nod += 10.5f * Beat(.23f,.51f,.57f,1.05f);
                        break;
                    case MarianBehaviour.Mirror:
                        mirrorLook = Beat(.16f,.72f,1.59f,2.42f);
                        gazeX += .86f * Beat(.02f,.15f,.58f,1.1f);
                        break;
                    case MarianBehaviour.Inspect:
                        camera = Beat(.24f,1.06f,1.79f,2.81f);
                        lookDown = Beat(0,.68f,1.9f,2.6f);
                        break;
                    case MarianBehaviour.Shrug:
                        shoulders = Beat(.06f,1.06f,1.28f,2.78f);
                        break;
                    case MarianBehaviour.Doors:
                        doors = Mathf.Max(doors, Beat(.16f,.95f,1.71f,2.61f));
                        break;
                    case MarianBehaviour.Sigh:
                        inhale = Mathf.Max(inhale, Beat(0f,.65f,.79f,1.7f));
                        lean = new Vector3(0f, 0f, -3.5f * Beat(.8f,1.5f,1.75f,2.45f));
                        break;
                    case MarianBehaviour.Rub:
                        lean = new Vector3(0f, 0f, -2.5f * Beat(.1f,.9f,3f,3.8f));
                        break;
                    case MarianBehaviour.Spine:
                        lean = new Vector3(0f, 1.5f, 8.5f) * Beat(.4f,1.4f,2.1f,3.3f);
                        break;
                    case MarianBehaviour.Rock:
                        rise = .026f * (Beat(.25f,.75f,1f,1.5f) + .8f * Beat(1.75f,2.2f,2.45f,3f));
                        lean = new Vector3(0f, 0f, 2f * (Beat(1.2f,1.62f,1.68f,2.05f) + Beat(2.7f,3.1f,3.2f,3.8f)));
                        break;
                    case MarianBehaviour.Snap:
                        turn = Mathf.Max(turn, .94f * Beat(.55f,1.35f,2.8f,3.6f));
                        doors *= 1f - Beat(0f,.5f,3.6f,4.3f);
                        break;
                    case MarianBehaviour.Ask:
                        shoulders = .55f * Beat(.4f,.85f,1.4f,2.3f);
                        break;
                }
            }
        }

        sealed partial class Figure
        {
            readonly GameObject model;
            readonly AnimationClip enter, idle, exit;
            readonly Transform eyes, axis, crown, neck, cabin, chest;
            readonly Transform leftShoulder, rightShoulder, arm, hand, leftHand;
            readonly MarianFace face;
            readonly MarianCameraV2 camera;
            readonly MarianIdle gestures;
            readonly MarianBody posture;
            readonly MarianArms arms;
            readonly MarianHands hands;
            readonly MarianPocket pocket;
            readonly Vector3 neckPosition;
            public Transform Eyes => eyes;
            readonly Renderer[] renderers;
            int layer = -1;
            public int Layer
            {
                get => layer;
                set
                {
                    if (value == layer) return;
                    foreach (var renderer in renderers) renderer.gameObject.layer = value;
                    layer = value;
                }
            }
            readonly Quaternion neutralNeck, neutralHead;
            public readonly Transform Head, Left, Right;
            readonly Transform[] joints;
            readonly Vector3[] rest;
            readonly Quaternion[] rotations;

            static Transform Joint(Transform[] bones, string name)
            {
                foreach (var t in bones)
                    if (t.name == name) return t;
                return null;
            }

            static AnimationClip Clip(AnimationClip[] clips, string name, float duration)
            {
                foreach (var clip in clips)
                    if (clip && clip.legacy && !clip.empty && !clip.name.StartsWith("__preview__") &&
                        !clip.name.StartsWith("Key|") && clip.name.Contains(name) && Mathf.Abs(clip.length - duration) < .035f) return clip;
                return null;
            }

            public static bool Valid(string path)
            {
                var source = Resources.Load<GameObject>(path);
                if (!source || !MarianFace.Valid(path)) return false;
                var skin = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (!skin || !skin.sharedMesh || skin.bones.Length < 20 || !MarianFace.Valid(skin.sharedMesh)) return false;
                var bones = source.GetComponentsInChildren<Transform>(true);
                foreach (string mark in new[] { "Sole", "Forward", "Vertical", "LeftFoot", "RightFoot",
                                               "Head", "Neck", "EyeCentre", "EyeAxis", "Chest", "UpperChest",
                                               "LeftShoulder", "RightShoulder", "RightUpperArm", "EyeUp", "Hips",
                                               "LeftUpperArm", "LeftLowerArm", "LeftHand",
                                               "RightLowerArm", "RightHand", "RightMiddleProximal", "LeftMiddleProximal",
                                               "LeftToes", "RightToes" })
                    if (!Joint(bones, mark)) return false;
                var clips = Resources.LoadAll<AnimationClip>(path);
                return Clip(clips, "Wejscie", NightShift.MarianDuration) && Clip(clips, "Postoj", 6f) &&
                       Clip(clips, "Wyjscie", NightShift.MarianDuration);
            }

            public Figure(Transform cabin, string path, Material material, bool reflection = false)
            {
                model = Object.Instantiate(Resources.Load<GameObject>(path), cabin, false);
                this.cabin = cabin;
                model.name = reflection ? "Marian — odbicie" : "Marian";
                foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                {
                    animation.playAutomatically = false;
                    animation.enabled = false;
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                skin.sharedMaterial = material;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                joints = model.GetComponentsInChildren<Transform>(true);
                // All positions in the authored walks are already cabin-local.
                var sole = Joint(joints, "Sole");
                var up = Joint(joints, "Vertical").position - sole.position;
                var front = Joint(joints, "Forward").position - sole.position;
                var body = model.transform;
                body.rotation = cabin.rotation * Quaternion.Inverse(Quaternion.LookRotation(front, up)) * body.rotation;
                body.localScale /= up.magnitude;
                body.position += cabin.position - sole.position;
                // The imported bounds cover both walks. Allow another 45 cm
                // per side for the IK and stretched fingers instead of skinning
                // a hidden passenger to recompute the bounds on every frame.
                skin.updateWhenOffscreen = false;
                var origin = skin.rootBone ? skin.rootBone : skin.transform;
                var bounds = skin.localBounds;
                bounds.Expand(origin.InverseTransformVector(.9f * cabin.up).magnitude);
                skin.localBounds = bounds;
                Left = Joint(joints, "LeftFoot");
                Right = Joint(joints, "RightFoot");
                Head = Joint(joints, "Head");
                eyes = Joint(joints, "EyeCentre");
                axis = Joint(joints, "EyeAxis");
                crown = Joint(joints, "EyeUp");
                var clips = Resources.LoadAll<AnimationClip>(path);
                enter = Clip(clips, "Wejscie", NightShift.MarianDuration);
                idle = Clip(clips, "Postoj", 6f);
                exit = Clip(clips, "Wyjscie", NightShift.MarianDuration);
                exit.SampleAnimation(model, 0f);
                neck = Joint(joints, "Neck");
                chest = Joint(joints, "Chest");
                leftShoulder = Joint(joints, "LeftShoulder");
                rightShoulder = Joint(joints, "RightShoulder");
                arm = Joint(joints, "RightUpperArm");
                leftArm = Joint(joints, "LeftUpperArm");
                hand = Joint(joints, "RightHand");
                leftHand = Joint(joints, "LeftHand");
                neutralNeck = neck.localRotation;
                neutralHead = Head.localRotation;
                rest = new Vector3[joints.Length];
                rotations = new Quaternion[joints.Length];
                for (int i = 0; i < joints.Length; ++i)
                {
                    rest[i] = joints[i].localPosition;
                    rotations[i] = joints[i].localRotation;
                }
                face = new MarianFace(skin, joints, reflection);
                neckPosition = neck.localPosition;
                gestures = new MarianIdle(joints);
                posture = new MarianBody(joints, Left, Right);
                arms = new MarianArms(cabin, joints);
                hands = new MarianHands(body, joints);
                camera = new MarianCameraV2(body, joints, reflection);
                pocket = new MarianPocket(body, camera.Paint, skin.gameObject.layer, reflection);
                renderers = model.GetComponentsInChildren<Renderer>(true);
                Layer = reflection ? CabinMirror.ReflectionOnly : 0;
                Hide();
            }

            public void Hide()
            {
                RestorePosition();
                camera.Stop();
                hands.Hide();
                pocket.Hide();
                model.SetActive(false);
            }

            public void Dispose()
            {
                hands.Dispose();
                pocket.Dispose();
                camera.Dispose();
                if (Application.isPlaying) Object.Destroy(model);
                else Object.DestroyImmediate(model);
            }
#if UNITY_EDITOR
            public bool CameraReady => camera.Ready;
            public Transform Paper => hands.Paper;
            public Vector3 IndexDirection => hands.IndexDirection;
            public Vector3 IndexStart => hands.IndexStart;
            public float Weight(string key) => face.Weight(key);
            public Vector3 Wrist => hand.position;
            public Vector3 LeftWrist => leftHand.position;
            public Transform Chest => chest;
            public bool Shows(string thing) => Joint(model.GetComponentsInChildren<Transform>(true), thing) is Transform t && t.gameObject.activeSelf;
            public float ShoulderHeight => cabin.InverseTransformPoint(arm.position).y;
            public float GazeError(Vector3 point) =>
                Vector3.Angle(axis.position - eyes.position, point - eyes.position);
#endif

            void Dip(float angle)
            {
                var side = Vector3.Cross(cabin.up, axis.position - eyes.position);
                Head.rotation = Quaternion.AngleAxis(angle, side) * Head.rotation;
            }

            // How far the pupils must travel to meet a point, as a share of
            // their range: 25° to a side, 17.5° up and 19° down.
            Vector2 Toward(Vector3 point)
            {
                var ahead = (axis.position - eyes.position).normalized;
                var up = (crown.position - eyes.position).normalized;
                var way = (point - eyes.position).normalized;
                float side = Mathf.Atan2(Vector3.Dot(way, Vector3.Cross(ahead, up)), Vector3.Dot(way, ahead));
                float rise = Mathf.Asin(Mathf.Clamp(Vector3.Dot(way, up), -1f, 1f));
                return new Vector2(side / 25f, rise / (rise > 0f ? 17.5f : 19f)) * Mathf.Rad2Deg;
            }

            bool relocated, wasPrecise, faceEnabled;
            float nextPose, lastPose;
            void RestorePosition()
            {
                if (!relocated) return;
                model.transform.SetLocalPositionAndRotation(rest[0], rotations[0]);
                relocated = false;
            }

            // Preserve event boundaries, hand actions, speech and close-ups.
            // Else sample the absolute walk or idle clock at up to 60 Hz
            // (30 across the landing), without accumulating playback drift.
            bool Due(float t, float distanceSq, bool precise)
            {
                bool full = precise || wasPrecise || faceEnabled != PerformanceHUD.FaceEnabled || t < lastPose;
                faceEnabled = PerformanceHUD.FaceEnabled;
                wasPrecise = precise;
                if (full || distanceSq < .85f * .85f) nextPose = t;
                else
                {
                    float step = distanceSq > 2.4f * 2.4f ? 1f / 30f : 1f / 60f;
                    if (t <= lastPose || t + .0001f < nextPose) return false;
                    nextPose = Mathf.Max(nextPose + step, t + .5f * step);
                }
                lastPose = t;
                return true;
            }

            public void Sample(Phase phase, float t, float settle, Vector3 target, Gesture pose,
                               float shot = -1f, int trip = 0, bool precise = true,
                               MarianSpeech.Expression? speech = null)
            {
                var voice = speech ?? MarianSpeech.Capture();
                float distanceSq = (eyes.position - target).sqrMagnitude;
                if (!Due(t, distanceSq, precise || voice.Active || pose.id != 0 || relocated)) return;
                RestorePosition();
                if (!model.activeSelf) model.SetActive(true);
                neck.localPosition = neckPosition;
                if (phase != Phase.Riding)
                {
                    var walk = phase == Phase.Exiting ? exit : enter;
                    walk.SampleAnimation(model, Mathf.Min(t, walk.length));
                    // The first step out starts from the exact pose of the clip.
                    bool leaving = phase == Phase.Exiting;
                    posture.Sample(cabin, 0f, 0f, pose.fatigue, Slouch(pose.mood), 0f, 0f, 0f,
                        leaving ? Mathf.SmoothStep(0f, 1f, t / .9f) : 1f);
                    Face(target, .85f * pose.turn, 52f);
                    Dip(pose.nod + (leaving ? 9f * Pulse(t, .02f, .31f, .39f, .81f) : 0f));
                }
                else Ride(t, settle, target, pose, voice.Accent);

                face.Proportions(pose.monster);
                bool riding = phase == Phase.Riding;
                float fade = riding ? pose.weight * (1f - settle) : 0;
                gestures.Sample(pose.id, pose.age, target, fade);
                bool wave = pose.wave && phase == Phase.Exiting;
                // Long arms of the reflection hang down whatever the hands were doing.
                float stay = riding && !pose.monster ? 1f - settle : 0f;
                arms.Sample(new MarianArms.Input
                {
                    from = pose.lastStance, leaving = stay * pose.stanceOut, stance = pose.stance, coming = stay * pose.stanceIn,
                    rightFree = pose.rightFree, leftFree = pose.leftFree, gesture = wave ? MarianBehaviour.Farewell : pose.id, age = wave ? t - 2.2f : pose.age, weight = wave ? 1f : fade,
                    aimed = hands.Plan(pose.id, pose.age, fade, target, pose.aim)
                });
                camera.Sample(t, pose.camera, shot, settle, !riding, pose.id, pose.age,
                    pose.brake * (1f - arms.Busy), pose.impulse, pose.nerves, pose.weight, arms.CarryRight, arms.CarryLeft);
                pocket.Sample(pose.id, pose.age, arms, cabin.up);
                hands.Finish(pose.age, fade, pose.number, pose.aim);
                hands.Rest(t, pose.nerves, pose.rest * (1f - settle), cabin.up);
                if (pose.dragTime > 0f) Drag(pose.dragTime);
                if (pose.close != Vector3.zero)
                {
                    // The cut relocates the whole actor, including his camera
                    // and shadow. Keep the point in the cabin if the player turns.
                    var point = cabin.TransformPoint(pose.close);
                    var up = cabin.up;
                    float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(axis.position - eyes.position, up),
                        Vector3.ProjectOnPlane(target - point, up), up);
                    model.transform.rotation = Quaternion.AngleAxis(yaw, up) * model.transform.rotation;
                    model.transform.position += point - eyes.position;
                    MirrorActor.FaceViewer(neck, Head, eyes, axis, target);
                    relocated = true;
                }
                if (face.Due(t, distanceSq, precise, voice.Active))
                {
                    // The eyes arrive before the head and leave with it.
                    float person = Mathf.Clamp01(Mathf.Max(2.4f * Mathf.Lerp(pose.turn, 1f, settle), gestures.Contact));
                    float glass = Mathf.Clamp01(2.4f * pose.mirrorLook) * (1f - settle);
                    float hold = Mathf.Max(person, glass);
                    var contact = hold > 0f ? Toward(glass > person ? pose.glass : target) : Vector2.zero;
                    face.Sample(t, trip, camera.Squint, pose.lookDown, pose.turn, pose.concern, gestures, voice,
                        pose.mood, pose.fatigue, pose.inhale, pose.rest * (1f - settle), pose.gazeX, pose.gazeY, pose.stare,
                        contact, hold, pose.wander, pose.blink, pose.fear);
                }
                posture.Swallow(cabin.up, face.Swallow);
                if (pose.stare)
                    MirrorActor.FaceViewer(neck, Head, eyes, axis, pose.glass);
            }

            static float Slouch(MarianMood mood) => mood == MarianMood.Sad ? 1f : mood == MarianMood.Tired ? .62f : 0f;

            // The neck and the head turn towards a point, no further than `most` degrees.
            void Face(Vector3 point, float share, float most)
            {
                if (share <= 0f) return;
                var aim = Quaternion.FromToRotation(axis.position - eyes.position, point - eyes.position);
                aim = Quaternion.RotateTowards(Quaternion.identity, aim, most);
                neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .4f * share) * neck.rotation;
                Head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .6f * share) * Head.rotation;
            }

            void Ride(float t, float settle, Vector3 target, Gesture pose, float accent)
            {
                idle.SampleAnimation(model, Mathf.Repeat(t, idle.length));
                // Keep the clip's breathing, weight shifts and planted shoes.
                // Replace its repeated head turns with the current intention.
                neck.localRotation = neutralNeck;
                Head.localRotation = neutralHead;
                posture.Sample(cabin, pose.impulse, pose.inhale, pose.fatigue, Slouch(pose.mood),
                    accent, pose.twist, pose.tip, 1f,
                    pose.stanceOut * MarianArms.Lean(pose.lastStance) + pose.stanceIn * MarianArms.Lean(pose.stance) + pose.lean, pose.rise);
                chest.rotation = Quaternion.AngleAxis(14f * pose.doors, cabin.up) *
                    Quaternion.AngleAxis(4.5f * pose.lookDown - 2.2f * pose.shoulders, -cabin.right) * chest.rotation;
                leftShoulder.rotation = Quaternion.AngleAxis(8f * pose.shoulders, cabin.forward) * leftShoulder.rotation;
                rightShoulder.rotation = Quaternion.AngleAxis(-10f * pose.shoulders, cabin.forward) * rightShoulder.rotation;
                neck.rotation = Quaternion.AngleAxis(21f * pose.doors, cabin.up) *
                    Quaternion.AngleAxis(11f * pose.lookDown, -cabin.right) * neck.rotation;
                Head.rotation = Quaternion.AngleAxis(26f * pose.doors + pose.shake, cabin.up) * Head.rotation;
                neck.rotation = Quaternion.AngleAxis(.30f * pose.yaw, cabin.up) *
                    Quaternion.AngleAxis(.4f * pose.pitch, -cabin.right) * neck.rotation;
                Head.rotation = Quaternion.AngleAxis(.46f * pose.yaw, cabin.up) * Head.rotation;
                Dip(.6f * pose.pitch);
                Face(target, pose.turn, 180f);
                if (pose.keyLook > 0f)
                {
                    // A fixed turning side avoids a 180° flip between columns.
                    float y = Mathf.Clamp(Vector3.Dot((pose.key - eyes.position).normalized, cabin.up), -.65f, .65f);
                    float side = Vector3.Dot((pose.key - eyes.position).normalized, cabin.right);
                    float far = pose.keyLook * (1f + pose.further);
                    neck.rotation = Quaternion.AngleAxis(30f * far, cabin.up) * neck.rotation;
                    Head.rotation = Quaternion.AngleAxis((43f + 32f * side) * far, cabin.up) * Head.rotation;
                    Dip(-Mathf.Asin(y) * Mathf.Rad2Deg * pose.keyLook);
                }
                if (pose.mirrorLook > 0f)
                {
                    var aim = Quaternion.FromToRotation(axis.position - eyes.position, pose.glass - eyes.position);
                    aim = Quaternion.RotateTowards(Quaternion.identity, aim, 59f);
                    neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .42f * pose.mirrorLook) * neck.rotation;
                    Head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .58f * pose.mirrorLook) * Head.rotation;
                }
                Head.rotation = Quaternion.AngleAxis(pose.tilt, axis.position - eyes.position) * Head.rotation;
                Dip(22f * pose.lookDown - 9f * pose.doors + pose.nod);
                // The door can open in the middle of any idle gesture. Ease
                // back to the exact exit pose only at the requested landing.
                if (settle > 0f)
                {
                    for (int i = 0; i < joints.Length; ++i)
                    {
                        var joint = joints[i];
                        joint.localPosition = Vector3.Lerp(joint.localPosition, rest[i], settle);
                        joint.localRotation = Quaternion.Slerp(joint.localRotation, rotations[i], settle);
                    }
                    // He says goodbye to the operator, not to the wall.
                    Face(target, .85f * settle, 52f);
                }
            }
        }

#if UNITY_EDITOR
        public static void Check(Transform stage)
        {
            if (!Ready()) throw new System.InvalidOperationException("Sprawdź modele, tekstury i klipy Mariana.");
            var preview = MarianFace.Dress(Resources.Load<Shader>(ShaderPath), Human);
            Figure guest = null, reflection = null;
            try
            {
                guest = new Figure(stage, Human, preview);
                CheckMotion(stage, guest);
                reflection = new Figure(stage, Human, preview, true);
                CheckReflection(stage, guest, reflection);
            }
            finally
            {
                reflection?.Dispose();
                guest?.Dispose();
                Object.DestroyImmediate(preview);
            }
        }

        static void CheckReflection(Transform stage, Figure guest, Figure reflection)
        {
            var viewer = stage.TransformPoint(0f, 1.54f, -.82f);
            var eye = stage.TransformPoint(2.53f, 1.548f, -.52f);
            guest.Layer = CabinMirror.CabinOnly;
            guest.Sample(Phase.Riding, 3.4f, 0f, viewer, default);
            var head = guest.Head.rotation;
            var pose = new Gesture { monster = true, stare = true, glass = eye, gazeX = .65f };
            reflection.Sample(Phase.Riding, 3.4f, 0f, viewer, pose);
            if (guest.Layer != CabinMirror.CabinOnly || reflection.Layer != CabinMirror.ReflectionOnly ||
                guest.Weight("Monster") > 0f || reflection.Weight("Monster") < .99f ||
                reflection.Weight("LookLeft") > 0f || reflection.GazeError(eye) > 1f ||
                Quaternion.Angle(head, guest.Head.rotation) > .1f ||
                Vector3.Distance(guest.Left.position, reflection.Left.position) > .001f)
                throw new System.InvalidOperationException("Sprawdź warstwy, przemianę i spojrzenie w próbie 27.");
            reflection.Sample(Phase.Riding, 3.4f, 0f, viewer, default);
            if (reflection.Weight("Monster") > 0f ||
                Vector3.Distance(guest.Eyes.position, reflection.Eyes.position) > .001f ||
                Quaternion.Angle(head, reflection.Head.rotation) > .1f)
                throw new System.InvalidOperationException("Po mignięciu odbicie powinno wrócić do pozy Mariana.");
            guest.Layer = 0;

            // Both cuts in test 34 must move the entire actor exactly once.
            var close = new Vector3(.08f, 1.56f, -.44f);
            var shot = new Gesture { close = close, turn = 1f, fear = 1f };
            guest.Sample(Phase.Riding, 3.4f, 0f, viewer, shot);
            guest.Sample(Phase.Riding, 3.4f, 0f, viewer, shot);
            if (Vector3.Distance(guest.Eyes.position, stage.TransformPoint(close)) > .03f ||
                guest.GazeError(viewer) > 1f)
                throw new System.InvalidOperationException("Sprawdź zbliżenie i spojrzenie w próbie 34.");
            guest.Sample(Phase.Riding, 3.4f, 0f, viewer, default);
            if (Vector3.Distance(guest.Eyes.position, reflection.Eyes.position) > .001f ||
                Vector3.Distance(guest.Left.position, reflection.Left.position) > .001f)
                throw new System.InvalidOperationException("Marian nie wrócił na miejsce po próbie 34.");

            // A delayed mouth must not borrow a newer expression or affect the real face.
            var old = new MarianSpeech.Expression { Mouth = new MarianSpeech.Mouth(open: .8f), Active = true };
            reflection.Sample(Phase.Riding, 3.4f, 0f, viewer, default, speech: old);
            if (reflection.Weight("Open") < .79f || guest.Weight("Open") > .01f)
                throw new System.InvalidOperationException("Sprawdź niezależność ust odbicia w próbie 36.");
        }

        // Stances between the gestures and the things he takes out of his pocket.
        static void CheckHands(Transform stage, Figure guest, Vector3 viewer)
        {
            void Fail(string what) => throw new System.InvalidOperationException("Marian: " + what);
            // In metres from the chest: X to his right, Z ahead of him.
            Vector3 right = Vector3.zero, left = Vector3.zero;
            void Pose(Gesture pose)
            {
                guest.Sample(Phase.Riding, 3.4f, 0f, viewer, pose);
                var front = stage.TransformDirection(new Vector3(.184f, 0f, -.983f));
                var turn = Quaternion.Inverse(Quaternion.LookRotation(front, stage.up));
                right = turn * (guest.Wrist - guest.Chest.position);
                left = turn * (guest.LeftWrist - guest.Chest.position);
            }
            void Stand(int stance) => Pose(new Gesture { stance = stance, stanceIn = 1f, rightFree = 1f, leftFree = 1f });
            void Act(int id, float age) => Pose(new Gesture { id = id, weight = 1f, age = age });

            Stand(MarianArms.Sides);
            var shoe = guest.Left.position;
            if (right.y > -.12f || left.y > -.12f) Fail("luźne ręce nie zwisają.");
            Stand(MarianArms.Camera);
            if (right.z < .10f || left.z < .16f || right.x - left.x > .32f) Fail("dłonie nie trzymają aparatu.");
            Stand(MarianArms.Clasp);
            if (Vector3.Distance(right, left) > .23f || right.z < .12f || left.z < .12f) Fail("dłonie nie są splecione.");
            Stand(MarianArms.Behind);
            if (Vector3.Distance(right, left) > .20f || right.z > -.12f || left.z > -.12f) Fail("ręce nie są za plecami.");
            Stand(MarianArms.Pocket);
            if (right.x > .24f || right.y > 0f || right.z < .05f) Fail("dłoń nie sięga kieszeni.");
            Stand(MarianArms.Rail);
            var rail = stage.InverseTransformPoint(guest.LeftWrist);
            if (Mathf.Abs(rail.x - 1.24f) > .06f || Mathf.Abs(rail.y - .99f) > .05f) Fail("dłoń nie leży na poręczy.");
            Stand(MarianArms.Strap);
            if (right.y < .02f || right.z < .14f) Fail("dłoń nie trzyma paska.");

            foreach (var (id, age, reach) in new[] { (MarianBehaviour.Yawn, 1.6f, .23f), (MarianBehaviour.Throat, 1f, .24f),
                (MarianBehaviour.Moustache, 1.1f, .26f), (MarianBehaviour.Cloth, 2.4f, .14f), (MarianBehaviour.Nape, 1.5f, .30f) })
            {
                Act(id, age);
                float distance = Vector3.Distance(guest.Wrist, guest.Eyes.position);
                if (distance > reach) Fail($"dłoń {distance:0.00} m od oczu w geście {id}.");
                if (guest.Shows("Chustka") != (id == MarianBehaviour.Cloth)) Fail("chustka w niewłaściwym geście.");
            }
            Act(MarianBehaviour.Spine, 1.7f);
            if (right.z > -.10f) Fail("dłoń nie sięga krzyża.");
            Act(MarianBehaviour.Key, 2.5f);
            if (!guest.Shows("Klucz • 212") || guest.Shows("Chustka") || right.z < .12f) Fail("nie pokazuje klucza.");
            Act(MarianBehaviour.Key, 5.19f);
            if (guest.Shows("Klucz • 212")) Fail("klucz nie wrócił do kieszeni.");
            Act(MarianBehaviour.Rock, .9f);
            if (Vector3.Distance(shoe, guest.Left.position) > .06f) Fail("odrywa buty od podłogi.");
        }

        static void CheckMotion(Transform stage, Figure guest)
        {
            var line = Resources.Load<AudioClip>("Audio/Marian/marian_01");
            if (!guest.CameraReady || !line)
                throw new System.InvalidOperationException("Sprawdź aparat i pierwsze nagranie Mariana.");
            if (guest.Layer != 0)
                throw new System.InvalidOperationException("Marian musi być widoczny w obu kamerach.");
            var viewer = stage.TransformPoint(0f, 1.54f, -.82f);
            Vector3 Sample(Phase phase, float t, float settle = 0f, Gesture pose = default)
            {
                guest.Sample(phase, t, settle, viewer, pose);
                return stage.InverseTransformPoint(guest.Head.position);
            }
            var hall = Sample(Phase.Boarding, 0f);
            var mark = Sample(Phase.Boarding, NightShift.MarianDuration);
            var still = Sample(Phase.Riding, 0f);
            var watch = new Gesture { camera = 1f, lookDown = 1f };
            Sample(Phase.Riding, 3.4f);
            var wrist = guest.Wrist;
            var gaze = guest.Head.rotation;
            var left = guest.Left.position;
            var right = guest.Right.position;
            float shoulder = guest.ShoulderHeight;
            Sample(Phase.Riding, 3.4f, 0f, watch);
            var raised = guest.Wrist;
            if (Vector3.Distance(wrist, raised) < .24f || Quaternion.Angle(gaze, guest.Head.rotation) < 27f ||
                Vector3.Distance(left, guest.Left.position) > .001f ||
                Vector3.Distance(right, guest.Right.position) > .001f)
                throw new System.InvalidOperationException("Sprawdź gest przy aparacie i stopy Mariana.");
            Sample(Phase.Riding, 3.4f, 0f, new Gesture { shoulders = 1f });
            if (guest.ShoulderHeight - shoulder < .012f)
                throw new System.InvalidOperationException("Marian nie porusza ramionami.");
            Sample(Phase.Riding, 3.4f, 0f, Gesture.At(99f, false, 99f, .8f));
            if (Quaternion.Angle(gaze, guest.Head.rotation) < 40f)
                throw new System.InvalidOperationException("Sprawdź reakcję Mariana na ruszenie windy.");
            var shakeA = Gesture.At(.56f, true, 99f, 99f);
            var shakeB = Gesture.At(.92f, true, 99f, 99f);
            var wait = Gesture.At(10.6f, false, .6f, 99f);
            if (shakeA.shake > -6f || shakeB.shake < 6f || wait.tilt < 5f || wait.turn < .7f)
                throw new System.InvalidOperationException("Sprawdź reakcję Mariana na błąd lub czekanie.");
            Sample(Phase.Riding, 3.4f, 0f, watch);
            if (Vector3.Distance(raised, guest.Wrist) > .001f)
                throw new System.InvalidOperationException("Pozy Mariana nakładają się między klatkami.");
            var ready = Sample(Phase.Riding, 3.4f, 1f, watch);
            var start = Sample(Phase.Exiting, 0f, 0f, new Gesture { turn = 1f });
            var end = Sample(Phase.Exiting, NightShift.MarianDuration);
            if (hall.z < 2f || Mathf.Abs(mark.x - .80f) > .15f || Mathf.Abs(mark.z - .19f) > .25f ||
                Vector3.Distance(mark, still) > .02f || Vector3.Distance(ready, start) > .01f || end.z < 1.75f)
                throw new System.InvalidOperationException("Sprawdź trasę Mariana i przejścia między klipami.");
            guest.Sample(Phase.Riding, 4f, 0f, viewer, default, 2.22f);
            if (Vector3.Distance(guest.Wrist, guest.Eyes.position) > .31f)
                throw new System.InvalidOperationException("Marian nie podnosi aparatu do oka.");
            var demo = new Gesture { impulse = 1f, brake = 1f };
            Sample(Phase.Riding, 3.4f, 0f, demo);
            if (Vector3.Distance(left, guest.Left.position) > .001f ||
                Vector3.Distance(right, guest.Right.position) > .001f)
                throw new System.InvalidOperationException("Marian przesuwa stopy podczas hamowania.");
            var image = new Gesture { id = MarianBehaviour.Print, weight = 1f, age = 3f, twist = 14f };
            Sample(Phase.Riding, 3.4f, 0f, image);
            if (!guest.Paper || !guest.Paper.gameObject.activeSelf ||
                Vector3.Dot((viewer - guest.Paper.position).normalized, -guest.Paper.forward) < .96f)
                throw new System.InvalidOperationException("Sprawdź widoczność odbitki Mariana.");
            var button = stage.TransformPoint(.9f, 1.94f, 1.135f);
            var point = new Gesture { id = MarianBehaviour.Point, weight = 1f, age = 1.4f,
                twist = 57f, keyLook = 1f, key = button, aim = button };
            Sample(Phase.Riding, 3.4f, 0f, point);
            if (guest.Paper.gameObject.activeSelf ||
                Vector3.Dot(guest.IndexDirection, (point.key - guest.IndexStart).normalized) < .99f)
                throw new System.InvalidOperationException("Marian nie wskazuje wybranego piętra.");
            CheckHands(stage, guest, viewer);
            var source = guest.Head.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = line;
            MarianSpeech.CheckGreeting(source, (shape, threshold) =>
            {
                Sample(Phase.Riding, 1f);
                float value = guest.Weight(shape);
                if (threshold == 0f ? value > .001f : value < threshold)
                    throw new System.InvalidOperationException("Sprawdź ruch ust Mariana przy " + shape);
            });
        }
#endif
    }
}
