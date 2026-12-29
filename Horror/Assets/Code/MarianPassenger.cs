using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.BusinessCue.Phase;
using Object = UnityEngine.Object;

namespace Winda
{
    // One clock, one voice. Only test 24 can separate the two views.
    sealed class MarianPassenger
    {
        const string Human = "Marian/MarianV2";
        const string ShaderPath = "Marian/MarianSkin";
        readonly CabinMirror mirror;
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

        public MarianPassenger(Transform cabin, CabinMirror mirror)
        {
            this.mirror = mirror;
            this.cabin = cabin;
            material = new Material(Resources.Load<Shader>(ShaderPath));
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
                pose = Gesture.At(t, shift.Completed + shift.Line, t - askedAt, wrong,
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
            bool separate = MarianPanel.Enabled && MarianPanel.PreviewMirror;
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

            if (phase != Phase.Riding) shotAt = float.NegativeInfinity;
            else if (!paused && MarianPanel.Enabled)
            {
                if (speechId != MarianPanel.SpeechId)
                {
                    speechId = MarianPanel.SpeechId;
                    voice.PreviewMarian();
                    replay = true;
                    replayStart = Time.time;
                    real.Gestures.Clear();
                    shotAt = float.NegativeInfinity;
                }
                // A new manual action supersedes a paused voice rehearsal.
                if (replay && (shotId != MarianPanel.ShotId || gestureId != MarianPanel.GestureId))
                {
                    voice.Stop();
                    replay = false;
                    real.Gestures.Clear();
                }
                if (shotId != MarianPanel.ShotId)
                {
                    shotId = MarianPanel.ShotId;
                    shotAt = t;
                    real.Gestures.Clear();
                    reflected?.Gestures.Clear();
                }
                if (gestureId != MarianPanel.GestureId)
                {
                    gestureId = MarianPanel.GestureId;
                    shotAt = float.NegativeInfinity;
                    real.Gestures.Trigger(MarianPanel.GestureAction, t);
                }
            }

            // During a replay the lift clock stays put. Give the preview its
            // own idle time, so reminders cannot cut through the recorded line.
            if (replay)
            {
                t = Time.time - replayStart;
                pose = new Gesture { turn = .83f, nod = 3.5f * Pulse(t, .14f, .52f, .61f, 1.06f) };
            }
            float shot = t - shotAt;
            if (shot > MarianCameraV2.Duration) shot = -1f;
            if (shot >= 0f || real.Gestures.Active)
                pose.camera = pose.doors = pose.shoulders = pose.lookDown = 0f;
            var viewer = mirror.Viewer.transform;
            int trip = shift.Completed + shift.Line;
            real.Sample(phase, t, shift.ExitBlend, viewer.position, pose, shot, trip, viewer.forward);
            if (split)
            {
                reflected.Gestures.CopyTiming(real.Gestures);
                reflected.Sample(phase, t, shift.ExitBlend, viewer.position, pose, shot, trip, viewer.forward);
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
            public float camera, lookDown, shoulders, doors, turn, nod, tilt, shake, concern;

            public static Gesture At(float t, int trip, float ask, bool wrong, float reminder, float move)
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

                // Vary the pauses and the order on different rides. The first
                // rehearsal shows the camera check even on a short lobby trip.
                float interval = 5.3f + .29f * (trip % 4);
                float time = Mathf.Max(0f, t - 3.16f);
                int beat = Mathf.FloorToInt(time / interval);
                float local = time - beat * interval;
                int action = (beat + trip) % 3;
                if (action == 0)
                {
                    pose.camera = Pulse(local, .24f, 1.06f, 1.79f, 2.81f);
                    pose.lookDown = Pulse(local, 0f, .68f, 1.9f, 2.6f) * (1f - attention);
                }
                if (action == 1)
                    pose.shoulders = Pulse(local, .06f, 1.06f, 1.28f, 2.78f) * (1f - attention);
                float glance = action == 2 ? Pulse(local, .16f, .95f, 1.71f, 2.61f) : 0f;
                pose.doors = Mathf.Max(glance, Pulse(move, .04f, .67f, 1.1f, 1.84f)) *
                    (1f - attention) * (1f - pose.lookDown);
                return pose;
            }
        }

        sealed class Figure
        {
            readonly GameObject model;
            readonly AnimationClip enter, idle, exit;
            readonly Transform eyes, axis, neck, cabin, chest;
            readonly Transform leftShoulder, rightShoulder, arm, hand;
            readonly MarianFace face;
            readonly MarianCameraV2 camera;
            public readonly MarianIdle Gestures;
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
                if (!source || !Resources.Load<Texture2D>(path + "_Kolor") ||
                    !Resources.Load<Texture2D>(path + "_Twarz")) return false;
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
                Layer = reflection ? CabinMirror.ReflectionOnly : 0;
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
                face = new MarianFace(skin, path, joints, reflection);
                Gestures = new MarianIdle(body);
                camera = new MarianCameraV2(body, reflection);
                Hide();
            }

            public void Hide()
            {
                camera.Stop();
                Gestures.Clear();
                model.SetActive(false);
            }

            public void Dispose()
            {
                camera.Dispose();
                if (Application.isPlaying) Object.Destroy(model);
                else Object.DestroyImmediate(model);
            }
#if UNITY_EDITOR
            public bool CameraReady => camera.Ready;
            public float Weight(string key) => face.Weight(key);
            public Vector3 Wrist => hand.position;
            public float ShoulderHeight => cabin.InverseTransformPoint(arm.position).y;
#endif

            void Dip(float angle)
            {
                var side = Vector3.Cross(cabin.up, axis.position - eyes.position);
                Head.rotation = Quaternion.AngleAxis(angle, side) * Head.rotation;
            }

            public void Sample(Phase phase, float t, float settle, Vector3 target, Gesture pose,
                               float shot = -1f, int trip = 0, Vector3 forward = default)
            {
                if (!model.activeSelf) model.SetActive(true);
                if (phase != Phase.Riding)
                {
                    var walk = phase == Phase.Exiting ? exit : enter;
                    walk.SampleAnimation(model, Mathf.Min(t, walk.length));
                    if (phase == Phase.Exiting) Dip(9f * Pulse(t, .02f, .31f, .39f, .81f));
                    Gestures.Clear();
                }
                else Ride(t, settle, target, pose);

                face.Proportions();
                camera.Sample(t, pose.camera, shot, settle, phase != Phase.Riding);
                if (phase == Phase.Riding)
                {
                    bool free = !MarianSpeech.Active && shot < 0f && settle <= 0f &&
                        (Gestures.Active || (pose.camera + pose.doors + pose.lookDown + pose.shoulders + pose.turn < .06f));
                    Gestures.Sample(t, trip, target, forward, free);
                }
                face.Sample(t, trip, camera.Squint, pose.lookDown, pose.turn, pose.concern, Gestures);
            }

            void Ride(float t, float settle, Vector3 target, Gesture pose)
            {
                idle.SampleAnimation(model, Mathf.Repeat(t, idle.length));
                // Keep the clip's breathing, weight shifts and planted shoes.
                // Replace its repeated head turns with the current intention.
                neck.localRotation = neutralNeck;
                Head.localRotation = neutralHead;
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
            var preview = new Material(Resources.Load<Shader>(ShaderPath));
            Figure guest = null;
            try
            {
                guest = new Figure(stage, Human, preview);
                CheckMotion(stage, guest);
            }
            finally
            {
                guest?.Dispose();
                Object.DestroyImmediate(preview);
            }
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
            var watch = Gesture.At(4.56f, 0, 4.16f, false, 99f, 99f);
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
            Sample(Phase.Riding, 3.4f, 0f, Gesture.At(4.26f, 1, 4.16f, false, 99f, 99f));
            if (guest.ShoulderHeight - shoulder < .012f)
                throw new System.InvalidOperationException("Marian nie porusza ramionami.");
            Sample(Phase.Riding, 3.4f, 0f, Gesture.At(1.9f, 0, 99f, false, 99f, .8f));
            if (Quaternion.Angle(gaze, guest.Head.rotation) < 40f)
                throw new System.InvalidOperationException("Sprawdź reakcję Mariana na ruszenie windy.");
            var shakeA = Gesture.At(6f, 0, .56f, true, 99f, 99f);
            var shakeB = Gesture.At(6f, 0, .92f, true, 99f, 99f);
            var wait = Gesture.At(11f, 0, 10.6f, false, .6f, 99f);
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
