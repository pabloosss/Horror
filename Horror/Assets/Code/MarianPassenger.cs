using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.BusinessCue.Phase;
using Object = UnityEngine.Object;

namespace Winda
{
    // Both views share one passenger clock, gesture selection and voice.
    sealed class MarianPassenger
    {
        const string Human = "Marian/MarianV2";
        const string ShaderPath = "Marian/MarianSkin";
        readonly CabinMirror mirror;
        readonly LiftStation station;
        readonly MarianBehaviour behaviour = new MarianBehaviour();
        float selectedAt = float.NegativeInfinity;
        int selectedFloor;
        public bool PreviewingGesture => MarianPanel.Enabled && !PreviewingVoice &&
            (behaviour.Manual || behaviour.Awaiting || shotAt > float.NegativeInfinity ||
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
            voice = new PassengerVoice(real.Head, marian: true);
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
            selectedAt = float.NegativeInfinity;
            behaviour.CancelAction();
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
            if (cue == null || !cue.Active && !shift.WaitingMarian)
            {
                if (previous != Phase.Quiet) Hide();
                return;
            }

            // Hold the first entry frame as the doors open. The ten real
            // footfalls start at frame 16, then repeat every 15 frames at 30 Hz.
            var phase = shift.WaitingMarian ? Phase.Boarding : cue.State;
            float t = shift.WaitingMarian ? 0f : cue.Time;
            if (previous != phase) contacts = 0;
            var pose = default(Gesture);
            if (phase == Phase.Riding)
            {
                if (previous != phase)
                {
                    behaviour.Begin(shift.MarianState.Trips);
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
                else voice.Tick(cue, shift);
            }
            // Prepare the second rig while the doors close. Sample it through
            // the lit gaps too so its hands and camera stay in step.
            var flicker = shift.Flicker;
            bool separate = flicker.Planned || (MarianPanel.Enabled && MarianPanel.PreviewMirror);
            if (split != separate)
            {
                split = separate;
                real.Layer = split ? CabinMirror.CabinOnly : 0;
                if (split)
                {
                    if (reflected == null) reflected = new Figure(cabin, Human, material, true);
                }
                else reflected.Hide();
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
            var viewer = mirror.Viewer.transform;
            var state = shift.MarianState;
            pose.mood = state.Mood;
            pose.fatigue = state.Fatigue;
            pose.nerves = state.Mood == MarianMood.Nervous ? 1f : .07f + .19f * state.Fatigue;
            if (phase == Phase.Riding && !replay)
            {
                float sinceKey = t - selectedAt;
                bool selected = sinceKey < Gesture.GlanceSeconds;
                bool talking = MarianSpeech.Active || shift.Speaking || shift.WaitingReminder || shift.SmallTalk != null;
                bool beforeReminder = !wrong && shift.WaitingSeconds >= 9.55f && shift.WaitingSeconds < 10f;
                if (!paused)
                {
                    bool seen = Vector3.Dot(viewer.forward, (real.Eyes.position - viewer.position).normalized) > .994f;
                    behaviour.Tick(new MarianBehaviour.Input
                    {
                        Time = t, Trip = state.Trips, Waiting = shift.WaitingSeconds,
                        Mood = state.Mood, Fatigue = state.Fatigue, Wrong = shift.WrongStop,
                        Seen = seen && station.CanAcknowledge, Pitch = station.ViewPitch,
                        CanNod = station.CanAcknowledge, AtMirror = station.MirrorFocused,
                        Selected = selected, Leaving = shift.ExitBlend > 0f,
                        Busy = talking || (beforeReminder && !PreviewingGesture) || shot >= 0f || shift.Lift.BrakeGrip > 0f ||
                               shift.Lift.State == LiftMotion.Phase.Opening ||
                               shift.Lift.State == LiftMotion.Phase.Closing ||
                               (moving && t - movedAt < 1.96f),
                        Command = command
                    });
                }
                pose.brake = shift.Lift.BrakeGrip;
                pose.impulse = shift.Lift.CabinImpulse;
                pose.inhale = Mathf.Max(Pulse(t, 0f, .22f, .62f, .87f) *
                    (askedAt < 0f ? 1f : 1f - Mathf.InverseLerp(0f, .28f, t - askedAt)),
                    !wrong && !PreviewingGesture ? Pulse(shift.WaitingSeconds, 9.5f, 9.9f, 9.96f, 10.1f) : 0f);
                if (shift.Lift.State == LiftMotion.Phase.Opening)
                    pose.inhale = Mathf.Max(pose.inhale, Pulse(shift.Lift.DoorOpen, .12f, .74f, .93f, 1f));
                if (shift.SmallTalk != null)
                    pose.turn = Mathf.Max(pose.turn, .63f * Pulse(t - movedAt, 3f, 3.64f, 5.94f, 6.96f));
                pose.concern = Mathf.Max(pose.concern, .095f * Mathf.Min(3, state.Mistakes) * pose.turn);
                pose.key = station.KeyPosition(selected ? selectedFloor : shift.Destination);
                pose.glass = mirror.VirtualEye;
                pose.Action(behaviour, sinceKey);
                if (shot >= 0f)
                {
                    pose.turn = pose.doors = pose.lookDown = 0f;
                    pose.gazeX = pose.gazeY = 0f;
                }
                pose.rest = !talking && !selected && shot < 0f && pose.id == 0 ?
                    Mathf.Clamp01(1f - pose.brake - pose.turn - pose.doors) : 0f;
            }
            int trip = state.Trips;
            real.Sample(phase, t, shift.ExitBlend, viewer.position, pose, shot, trip);
            if (split)
            {
                pose.monster = flicker.Visible;
                pose.stare = flicker.Staring;
                if (pose.monster) pose.mirrorLook = Mathf.Max(pose.mirrorLook, .72f);
                reflected.Sample(phase, t, shift.ExitBlend, viewer.position, pose, shot, trip);
            }
            if (cue.Crossing && !paused)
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

        static float Pulse(float t, float start, float peak, float hold, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(hold, end, t));

        // Independent of the six-second lower-body sway. A verbal interaction
        // takes priority over an idle glance, without interrupting the arm.
        struct Gesture
        {
            public const float GlanceSeconds = 2.02f;
            public float camera, lookDown, shoulders, doors, turn, nod, tilt, shake, concern;

            public int id, number;
            public float age, weight, brake, impulse, inhale, rest, nerves, fatigue;
            public float gazeX, gazeY, tip, twist, keyLook, mirrorLook;
            public Vector3 key, glass;
            public MarianMood mood;
            public bool monster, stare;

            public static Gesture At(float ask, bool wrong, float reminder, float move)
            {
                float wait = Pulse(reminder, 0f, .52f, 1.43f, 2.12f);
                float reply = Pulse(ask, 0f, .45f, 2.67f, 3.25f);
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

            public void Action(MarianBehaviour behaviour, float sinceKey)
            {
                id = behaviour.Action;
                weight = behaviour.Weight;
                number = behaviour.PrintNumber;
                age = behaviour.Age;
                float u = age, w = weight;
                float Beat(float a, float b, float c, float d) => w * Pulse(u, a, b, c, d);
                float point = id == MarianBehaviour.Point ? Beat(.08f,1.3f,1.9f,2.92f) : 0f;
                // Only a glance over the shoulder. A full turn in half
                // a second looked as if the neck had snapped.
                float chosen = .44f * Pulse(sinceKey,.12f,.92f,1.12f,GlanceSeconds);
                keyLook = Mathf.Max(point, chosen);
                doors *= 1f - keyLook;
                // The buttons are behind the right shoulder. Turn through the
                // spine first, then the neck. Eyes lead by roughly 120 ms.
                gazeX -= .85f * Mathf.Max(Pulse(sinceKey,0,.16f,.98f,1.72f),
                    id == MarianBehaviour.Point ? Beat(0,.15f,1.86f,2.48f) : 0);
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
                        turn = .67f * Beat(.52f,1.07f,1.9f,2.55f);
                        lookDown = .71f * Beat(2.15f,2.65f,3.03f,3.5f);
                        concern = .32f * Beat(1.75f,2.16f,2.69f,3.35f);
                        break;
                    case MarianBehaviour.Print:
                        twist += 14f * Beat(.5f,1.7f,4.16f,5.25f);
                        lookDown = .76f * (Beat(.06f,.55f,.89f,1.78f) + Beat(4.09f,4.58f,5.18f,5.82f));
                        turn = .84f * Beat(1.5f,2.11f,3.86f,4.42f);
                        break;
                    case MarianBehaviour.Nod:
                        turn = .74f * Beat(.04f,.35f,.86f,1.27f);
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
                }
            }
        }

        sealed class Figure
        {
            readonly GameObject model;
            readonly AnimationClip enter, idle, exit;
            readonly Transform eyes, axis, crown, neck, cabin, chest;
            readonly Transform leftShoulder, rightShoulder, arm, hand;
            readonly MarianFace face;
            readonly MarianCameraV2 camera;
            readonly MarianIdle gestures;
            readonly MarianBody posture;
            readonly MarianHands hands;
            readonly Vector3 neckPosition;
            public Transform Eyes => eyes;
            public int Layer
            {
                get => model.GetComponentInChildren<SkinnedMeshRenderer>(true).gameObject.layer;
                set => MirrorActor.SetVisualLayer(model.transform, value);
            }
            readonly Quaternion neutralNeck, neutralHead;
            public readonly Transform Head, Left, Right;
            readonly Transform[] joints;
            readonly Vector3[] rest;
            readonly Quaternion[] rotations;

            static Transform Joint(GameObject actor, string name)
            {
                foreach (var t in actor.GetComponentsInChildren<Transform>(true))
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
                foreach (string mark in new[] { "Sole", "Forward", "Vertical", "LeftFoot", "RightFoot",
                                               "Head", "Neck", "EyeCentre", "EyeAxis", "Chest", "UpperChest",
                                               "LeftShoulder", "RightShoulder", "RightUpperArm", "EyeUp", "Hips",
                                               "LeftUpperArm", "LeftLowerArm", "LeftHand",
                                               "RightLowerArm", "RightHand", "RightMiddleProximal" })
                    if (!Joint(source, mark)) return false;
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
                skin.updateWhenOffscreen = true;
                // All positions in the authored walks are already cabin-local.
                var sole = Joint(model, "Sole");
                var up = Joint(model, "Vertical").position - sole.position;
                var front = Joint(model, "Forward").position - sole.position;
                var body = model.transform;
                body.rotation = cabin.rotation * Quaternion.Inverse(Quaternion.LookRotation(front, up)) * body.rotation;
                body.localScale /= up.magnitude;
                body.position += cabin.position - sole.position;
                Left = Joint(model, "LeftFoot");
                Right = Joint(model, "RightFoot");
                Head = Joint(model, "Head");
                eyes = Joint(model, "EyeCentre");
                axis = Joint(model, "EyeAxis");
                crown = Joint(model, "EyeUp");
                var clips = Resources.LoadAll<AnimationClip>(path);
                enter = Clip(clips, "Wejscie", NightShift.MarianDuration);
                idle = Clip(clips, "Postoj", 6f);
                exit = Clip(clips, "Wyjscie", NightShift.MarianDuration);
                exit.SampleAnimation(model, 0f);
                neck = Joint(model, "Neck");
                chest = Joint(model, "Chest");
                leftShoulder = Joint(model, "LeftShoulder");
                rightShoulder = Joint(model, "RightShoulder");
                arm = Joint(model, "RightUpperArm");
                hand = Joint(model, "RightHand");
                neutralNeck = neck.localRotation;
                neutralHead = Head.localRotation;
                joints = model.GetComponentsInChildren<Transform>(true);
                rest = new Vector3[joints.Length];
                rotations = new Quaternion[joints.Length];
                for (int i = 0; i < joints.Length; ++i)
                {
                    rest[i] = joints[i].localPosition;
                    rotations[i] = joints[i].localRotation;
                }
                face = new MarianFace(skin, joints, reflection);
                neckPosition = neck.localPosition;
                gestures = new MarianIdle(body);
                posture = new MarianBody(joints, Left, Right);
                hands = new MarianHands(body, joints);
                camera = new MarianCameraV2(body, reflection);
                Layer = reflection ? CabinMirror.ReflectionOnly : 0;
                Hide();
            }

            public void Hide()
            {
                camera.Stop();
                hands.Hide();
                model.SetActive(false);
            }

            public void Dispose()
            {
                hands.Dispose();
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

            public void Sample(Phase phase, float t, float settle, Vector3 target, Gesture pose,
                               float shot = -1f, int trip = 0)
            {
                if (!model.activeSelf) model.SetActive(true);
                neck.localPosition = neckPosition;
                if (phase != Phase.Riding)
                {
                    var walk = phase == Phase.Exiting ? exit : enter;
                    walk.SampleAnimation(model, Mathf.Min(t, walk.length));
                    if (phase == Phase.Exiting) Dip(9f * Pulse(t, .02f, .31f, .39f, .81f));
                }
                else Ride(t, settle, target, pose);

                face.Proportions(pose.monster);
                bool riding = phase == Phase.Riding;
                float fade = riding ? pose.weight * (1f - settle) : 0;
                camera.Sample(t, pose.camera, shot, settle, !riding, pose.id, pose.age,
                    pose.brake * (1f - fade), pose.impulse, pose.nerves, pose.weight);
                gestures.Sample(pose.id, pose.age, target, fade);
                hands.Sample(pose.id, pose.age, fade, pose.number, target, pose.key);
                hands.Rest(t, pose.nerves, pose.rest * (1f - settle), cabin.up);
                // The eyes arrive before the head and leave with it.
                float person = Mathf.Clamp01(Mathf.Max(2.4f * pose.turn, gestures.Contact));
                float glass = Mathf.Clamp01(2.4f * pose.mirrorLook);
                float hold = riding && shot < 0f ? Mathf.Max(person, glass) * (1f - settle) : 0f;
                var contact = hold > 0f ? Toward(glass > person ? pose.glass : target) : Vector2.zero;
                face.Sample(t, trip, camera.Squint, pose.lookDown, pose.turn, pose.concern, gestures,
                    pose.mood, pose.fatigue, pose.inhale, pose.rest * (1f - settle), pose.gazeX, pose.gazeY, pose.stare,
                    contact, hold);
                posture.Swallow(cabin.up, face.Swallow);
                if (pose.stare)
                    MirrorActor.FaceViewer(neck, Head, eyes, axis, pose.glass);
            }

            void Ride(float t, float settle, Vector3 target, Gesture pose)
            {
                idle.SampleAnimation(model, Mathf.Repeat(t, idle.length));
                // Keep the clip's breathing, weight shifts and planted shoes.
                // Replace its repeated head turns with the current intention.
                neck.localRotation = neutralNeck;
                Head.localRotation = neutralHead;
                float slouch = pose.mood == MarianMood.Sad ? 1f : pose.mood == MarianMood.Tired ? .62f : 0f;
                posture.Sample(cabin, pose.impulse, pose.inhale, pose.fatigue, slouch,
                    MarianSpeech.Accent, pose.twist, pose.tip, 1f);
                chest.rotation = Quaternion.AngleAxis(14f * pose.doors, cabin.up) *
                    Quaternion.AngleAxis(4.5f * pose.lookDown - 2.2f * pose.shoulders, -cabin.right) * chest.rotation;
                leftShoulder.rotation = Quaternion.AngleAxis(8f * pose.shoulders, cabin.forward) * leftShoulder.rotation;
                rightShoulder.rotation = Quaternion.AngleAxis(-10f * pose.shoulders, cabin.forward) * rightShoulder.rotation;
                neck.rotation = Quaternion.AngleAxis(21f * pose.doors, cabin.up) *
                    Quaternion.AngleAxis(11f * pose.lookDown, -cabin.right) * neck.rotation;
                Head.rotation = Quaternion.AngleAxis(26f * pose.doors + pose.shake, cabin.up) * Head.rotation;
                if (pose.turn > 0f)
                {
                    var aim = Quaternion.FromToRotation(axis.position - eyes.position, target - eyes.position);
                    neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .4f * pose.turn) * neck.rotation;
                    Head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .6f * pose.turn) * Head.rotation;
                }
                if (pose.keyLook > 0f)
                {
                    // A fixed turning side avoids a 180° flip between columns.
                    float y = Mathf.Clamp(Vector3.Dot((pose.key - eyes.position).normalized, cabin.up), -.65f, .65f);
                    float side = Vector3.Dot((pose.key - eyes.position).normalized, cabin.right);
                    neck.rotation = Quaternion.AngleAxis(30f * pose.keyLook, cabin.up) * neck.rotation;
                    Head.rotation = Quaternion.AngleAxis((43f + 32f * side) * pose.keyLook, cabin.up) * Head.rotation;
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
            var start = Sample(Phase.Exiting, 0f);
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
            var point = new Gesture { id = MarianBehaviour.Point, weight = 1f, age = 1.4f,
                twist = 57f, keyLook = 1f, key = stage.TransformPoint(.9f, 1.94f, 1.135f) };
            Sample(Phase.Riding, 3.4f, 0f, point);
            if (guest.Paper.gameObject.activeSelf ||
                Vector3.Dot(guest.IndexDirection, (point.key - guest.IndexStart).normalized) < .99f)
                throw new System.InvalidOperationException("Marian nie wskazuje wybranego piętra.");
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
