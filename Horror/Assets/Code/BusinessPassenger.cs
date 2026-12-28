using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.BusinessCue.Phase;

namespace Winda
{
    // Pose after the operator and other encounters, before CabinMirror renders.
    [DefaultExecutionOrder(150), DisallowMultipleComponent]
    public sealed class BusinessPassenger : MonoBehaviour
    {
        [SerializeField] CabinMirror mirror;
        [SerializeField] MirrorEncounter encounter;
        [SerializeField] CorridorEncounter corridor;
        [SerializeField] Material suit;
        [SerializeField] Vector2 firstDelay = new Vector2(4f, 7f);
        [SerializeField] Vector2 interval = new Vector2(16f, 35f);
        [SerializeField] Vector2 hold = new Vector2(2.6f, 3.5f);

        const string Human = "Guests/BiznesmenRuch", Demon = "Guests/BiznesmenDemon";
        LiftStation station;
        PassengerRig cabin, reflection, lateReflection;
        ContactShadow shadow;
        AudioSource steps;
        PassengerVoice voice;
        AudioClip heel;
        WatchGesture gesture, delayed;
        Phase previous;
        TestEvent variant;
        bool fingersNext, watchRequested, ordinary, requesting;
        float wait, gaze, requestAt, mirrorTime;
        int contacts;

        bool LateWatch => variant == TestEvent.LateWatch;
        bool Everyday => LateWatch || (ordinary && station.Shift != null);

        public static bool AssetsReady() =>
            PassengerRig.Valid(Human) && PassengerRig.Valid(Demon) &&
            Resources.Load<Texture2D>(Demon + "_Kolor") && Resources.Load<AudioClip>("Audio/heel") &&
            Resources.Load<Shader>("Monsters/Kontakt");

        public bool Ready() =>
            mirror && mirror.Ready() && encounter && suit && suit.mainTexture &&
            transform.parent && GetComponentInParent<LiftStation>() && mirror.transform.IsChildOf(transform.parent) &&
            mirror.Viewer.transform.parent == transform.parent && encounter.transform.parent == transform.parent &&
            AssetsReady();

        static float Seconds(Vector2 range) => Random.Range(Mathf.Max(.1f, range.x),
            Mathf.Max(.1f, Mathf.Max(range.x, range.y)));

        void Awake()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź oba modele biznesmena, klipy, materiały i powiązanie z windą.", this);
                enabled = false;
                return;
            }
            station = GetComponentInParent<LiftStation>();
            cabin = new PassengerRig(transform, Human, suit, CabinMirror.CabinOnly);
            voice = new PassengerVoice(cabin.HeadBone);
            reflection = new PassengerRig(transform, Demon, suit, CabinMirror.ReflectionOnly);
            shadow = new ContactShadow(transform);
            heel = Resources.Load<AudioClip>("Audio/heel");
            steps = new GameObject("Biznesmen — kroki").AddComponent<AudioSource>();
            steps.transform.SetParent(transform, false);
            steps.playOnAwake = false;
            steps.spatialBlend = .9f;
            steps.minDistance = 1.3f;
            steps.maxDistance = 7f;
            steps.dopplerLevel = 0f;
        }

        void Hide()
        {
            voice?.Stop();
            cabin?.Hide();
            reflection?.Hide();
            lateReflection?.Hide();
            shadow?.Hide();
            if (steps) steps.Stop();
            previous = Phase.Quiet;
        }

        void OnDisable() => Hide();
        void OnDestroy()
        {
            shadow?.Dispose();
            cabin?.Blink.Dispose();
            lateReflection?.Blink.Dispose();
            reflection?.Anomalies.Dispose();
        }

        internal void ResetForTest()
        {
            Hide();
            contacts = 0;
            gesture = delayed = null;
            variant = TestEvent.None;
            fingersNext = watchRequested = false;
            wait = gaze = 0;
        }

        void LateUpdate()
        {
            if (station.AdminOpen || !TestPlan.Business(station.TestEvent)) return;
            var cue = station.Business;
            // The guest is already visible as the doors part, but starts
            // walking only once the opening is wide enough.
            var motion = station.Motion;
            bool waiting = station.Shift?.WaitingMan ?? (!cue.Active && motion != null && motion.Current == 0 &&
                motion.State == LiftMotion.Phase.Opening && !station.HelenaActive);
            if (!cue.Active && !waiting)
            {
                if (previous != Phase.Quiet) Hide();
                return;
            }
            if (previous == Phase.Quiet)
            {
                // Keep one reflection for the entire walk, ride and exit.
                variant = station.Shift?.Variant ?? station.TestEvent;
                ordinary = station.Shift != null || LateWatch || variant == TestEvent.Listener;
                cabin.SetLayer(ordinary && !LateWatch ? 0 : CabinMirror.CabinOnly);
                if (ordinary) reflection.Hide();
                if (LateWatch && lateReflection == null)
                    lateReflection = new PassengerRig(transform, Human, suit, CabinMirror.ReflectionOnly);
            }
            if (cue.Crossing || waiting)
            {
                bool exiting = cue.State == Phase.Exiting;
                float t = waiting ? 0f : cue.Time;
                // The exit clip already leads the turn towards the operator.
                // Add a small dip on the first step, over the freshly sampled pose.
                float nod = exiting && Everyday ? 7f * Pulse(t, .07f, .32f, .4f, .76f) : 0f;
                cabin.Walk(exiting, t, nod);
                if (LateWatch) lateReflection.Walk(exiting, t, nod);
                else if (!ordinary) reflection.Walk(exiting, t);

                // One impact for both views. The ten plants are frames
                // 14, 27, ..., 131 at 30 Hz, with opposite leading feet.
                if (waiting || previous != cue.State) contacts = 0;
                int count = Mathf.Clamp(Mathf.FloorToInt((t*30f-1f)/13f), 0, 10);
                if (count > contacts)
                {
                    bool left = ((count & 1) == 1) == exiting;
                    steps.transform.position = (left ? cabin.Left : cabin.Right).position;
                    steps.pitch = left ? .93f : .98f;
                    steps.PlayOneShot(heel, .34f);
                    contacts = count;
                }
            }
            else Ride(cue.ReservesHall(motion));
            voice.Tick(cue, station.Shift, station.TestEvent);
            shadow.Track(cabin.Left, cabin.Right, 0, Vector3.zero);
            previous = waiting ? Phase.Boarding : cue.State;
        }

        void Ride(bool exitingSoon)
        {
            bool busy = exitingSoon || encounter.ReservesMirror || (corridor && corridor.Active);
            float weight = exitingSoon ? 1f - station.Motion.DoorOpen : 1f;
            if (Everyday)
            {
                EverydayRide(busy, weight);
                return;
            }
            if (previous != Phase.Riding)
            {
                gesture = new WatchGesture();
                wait = Seconds(firstDelay);
                gaze = 0;
                if (!ordinary && (variant == TestEvent.None || variant == TestEvent.BusinessRide))
                {
                    variant = fingersNext ? TestEvent.Fingers : TestEvent.Unblinking;
                    fingersNext = !fingersNext;
                }
                watchRequested = variant == TestEvent.Watch;
            }

            var anomaly = reflection.Anomalies;
            float dt = Time.deltaTime;
            if (!busy && !gesture.Playing && Input.GetKeyDown(KeyCode.T)) watchRequested = true;
            bool watching = !ordinary && !busy && !gesture.Playing && !watchRequested &&
                variant != TestEvent.Watch && station.MirrorFocused && anomaly.InView(mirror);
            gaze = Mathf.MoveTowards(gaze, watching ? 3.6f : 0f, dt * (watching ? 1f : 6f));

            // T lets the reflection lower its hand before the watch moves.
            // Automatic gestures wait for a break in the player's gaze.
            if (!busy && !gesture.Playing && !watching && gaze == 0)
            {
                var requested = station.Shift?.Variant ?? station.TestEvent;
                if (requested != TestEvent.Unblinking && requested != TestEvent.Fingers)
                    wait -= dt;
                if (watchRequested || wait <= 0f)
                {
                    gesture.Start(Seconds(hold));
                    watchRequested = false;
                    wait = Seconds(interval);
                }
            }
            gesture.Tick(dt, busy);
            float arm = weight * gesture.Arm;
            cabin.Pose(arm, -9f * weight * gesture.Glance, 37f * weight * gesture.Glance);
            cabin.Blink.Pose(station.Business.Time);
            if (ordinary) return;

            float Ramp(float a, float b) => weight * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a,b,gaze));
            bool stare = variant == TestEvent.Unblinking;
            float turn = stare ? Ramp(1.05f, 3.55f) : 0;
            reflection.LookAtViewer(arm, weight * gesture.Stare + turn, mirror.VirtualEye);
            anomaly.Apply(stare ? Ramp(.65f, 2.1f) : 0,
                          variant == TestEvent.Fingers ? Ramp(.42f, 3.45f) : 0, station.Business.Time);
        }

        static float Pulse(float t, float start, float peak, float release, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release, end, t));

        void EverydayRide(bool busy, float weight)
        {
            float t = station.Business.Time, dt = Time.deltaTime;
            int line = station.Shift?.Line ?? 0;
            if (previous != Phase.Riding)
            {
                gesture = new WatchGesture();
                delayed = LateWatch ? new WatchGesture() : null;
                requesting = false;
                requestAt = -10f;
                // Let the player see the ordinary gesture even on a short ride.
                // The console skips the request, so the watch starts immediately.
                wait = LateWatch ? (station.Shift == null ? 0f : .76f) :
                    line == 0 || line == 3 || line == 6 ? 1.25f + .1f * line : Seconds(firstDelay);
            }

            bool asking = station.Shift?.Requesting == true;
            if (asking && !requesting) requestAt = t;
            requesting = asking;
            if (!busy && !gesture.Playing && delayed?.Playing != true &&
                (Input.GetKeyDown(KeyCode.T) || t >= wait))
            {
                float duration = LateWatch ? .68f : .7f + .13f * (line % 4);
                gesture.Start(duration);
                delayed?.Start(duration);
                mirrorTime = -.88f;
                // One anomaly per fare. T can replay it without a new passenger.
                wait = LateWatch ? float.PositiveInfinity : t + Seconds(interval);
            }
            gesture.Tick(dt, busy);
            if (delayed?.Playing == true)
            {
                mirrorTime += dt;
                // Only advance the part of this frame past the delay boundary.
                delayed.Tick(busy ? dt : Mathf.Clamp(mirrorTime, 0f, dt), busy);
            }

            // Ask once per stop, even if the driver selects a floor mid-sentence.
            float speech = t - requestAt;
            float ask = Pulse(speech, 0f, .34f, .74f, 1.26f);
            float nod = Pulse(speech, .25f, .5f, .57f, .91f);
            float cycle = Mathf.Repeat(t, 6.7f + .42f * line);
            float glance = Pulse(cycle, 1.5f, 2.06f, 2.85f, 3.48f);
            float settle = Mathf.SmoothStep(0, 1, t / .5f);
            float breath = .78f * Mathf.Sin(t * (1.38f + .045f * line)) * settle;
            float lean = 1.12f * Mathf.Sin(.78f * t + line) * settle;
            var look = new Vector2((line % 2 == 0 ? 14f : -10f) * glance + lean,
                                   (line % 3 == 0 ? -7f : 5f) * glance + breath);
            look = Vector2.Lerp(look, cabin.Aim(mirror.Viewer.transform.position), .73f * ask);
            look.y += (5f + line % 3) * nod;

            PoseHuman(cabin, gesture, 0f);
            if (LateWatch)
            {
                float stare = Pulse(mirrorTime, .89f, 1.45f, 1.8f, 2.54f);
                PoseHuman(lateReflection, delayed, Mathf.Min(stare, delayed.Stare));
            }

            void PoseHuman(PassengerRig actor, WatchGesture watch, float stare)
            {
                var angles = Vector2.Lerp(look, new Vector2(-9f, 37f), watch.Glance);
                if (stare > 0) angles = Vector2.Lerp(angles, actor.Aim(mirror.VirtualEye), stare);
                actor.Pose(weight * watch.Arm, weight * angles.x, weight * angles.y, weight * breath, weight * lean);
                actor.Blink.Pose(t + (station.Shift == null ? .6f : line * .14f));
            }
        }

#if UNITY_EDITOR
        public static void Check(Transform stage, Material material)
        {
            if (!AssetsReady()) throw new System.InvalidOperationException("Brak modeli lub klipów biznesmena.");
            var mark = new GameObject("Miejsce biznesmena").transform;
            mark.SetParent(stage, false);
            mark.localPosition = new Vector3(.89f, 0, .19f);
            mark.localRotation = Quaternion.Euler(0, 173f, 0);
            foreach (string path in new[] { Human, Demon })
            {
                int layer = path == Human ? CabinMirror.CabinOnly : CabinMirror.ReflectionOnly;
                var actor = new PassengerRig(mark, path, material, layer);
                try { actor.Check(layer); }
                finally
                {
                    actor.Hide();
                    actor.Anomalies?.Dispose();
                    actor.Blink?.Dispose();
                }
            }
        }
#endif

        sealed class PassengerRig
        {
            readonly Transform frame, chest, neck, head, upper, lower, hand;
            public Transform HeadBone => head;
            readonly GameObject model;
            readonly AnimationClip enter, exit, stand;
            readonly Quaternion chestIdle, neckIdle, headIdle;
            readonly ArmPose idle, watch;
            bool standing;
            public readonly Transform Left, Right;
            public readonly BusinessAnomalies Anomalies;
            public readonly BusinessBlink Blink;

            static Dictionary<string, Transform> Bones(GameObject actor)
            {
                var result = new Dictionary<string, Transform>();
                foreach (var t in actor.GetComponentsInChildren<Transform>(true))
                    result[t.name] = t;
                return result;
            }

            static AnimationClip Clip(AnimationClip[] clips, string name, float length)
            {
                foreach (var clip in clips)
                    if (clip && clip.legacy && !clip.empty && !clip.name.StartsWith("__preview__") &&
                        clip.name.Contains(name) && Mathf.Abs(clip.length-length) < .035f) return clip;
                return null;
            }

            public static bool Valid(string path)
            {
                var source = Resources.Load<GameObject>(path);
                var skin = source ? source.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
                if (!skin || !skin.sharedMesh) return false;
                var bones = Bones(source);
                var weighted = skin.bones;
                foreach (string name in new[] { "Head", "Neck", "LeftUpperArm", "LeftLowerArm", "LeftHand",
                    "LeftMiddleProximal", "RightUpperArm", "RightLowerArm", "RightHand", "RightMiddleProximal",
                    "LeftFoot", "RightFoot" })
                    if (!bones.TryGetValue(name, out var joint) || System.Array.IndexOf(weighted, joint) < 0)
                        return false;
                if (!bones.ContainsKey("Sole") || !bones.ContainsKey("Forward") || !bones.ContainsKey("Vertical"))
                    return false;
                if (path == Demon && !BusinessAnomalies.Ready(bones)) return false;
                var clips = Resources.LoadAll<AnimationClip>(path);
                return Clip(clips, "Wejscie", BusinessCue.Duration) && Clip(clips, "Wyjscie", BusinessCue.Duration) &&
                    Clip(clips, "Stoi", 1f) && Clip(clips, "Zegarek", 1f);
            }

            public PassengerRig(Transform mark, string path, Material suit, int layer)
            {
                frame = mark;
                model = Instantiate(Resources.Load<GameObject>(path), mark, false);
                model.name = path == Human ? "Pasażer" : "Odbicie";
                foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                {
                    animation.playAutomatically = false;
                    animation.enabled = false;
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                SetLayer(layer);
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                skin.sharedMaterial = suit;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.updateWhenOffscreen = true;

                // The authored path includes the standing mark's position and yaw.
                // Calibrate the FBX to the cabin, keeping the mark as a gaze frame.
                var bones = Bones(model);
                var sole = bones["Sole"];
                var up = bones["Vertical"].position - sole.position;
                var front = bones["Forward"].position - sole.position;
                var body = model.transform;
                body.rotation = mark.parent.rotation * Quaternion.Inverse(Quaternion.LookRotation(front, up)) * body.rotation;
                body.localScale /= up.magnitude;
                body.position += mark.parent.position - sole.position;
                if (path == Human)
                {
                    Blink = new BusinessBlink(mark.parent, skin);
                    bones.TryGetValue("Chest", out chest);
                }
                head = bones["Head"];
                neck = bones["Neck"];
                upper = bones["LeftUpperArm"];
                lower = bones["LeftLowerArm"];
                hand = bones["LeftHand"];
                Left = bones["LeftFoot"];
                Right = bones["RightFoot"];
                var clips = Resources.LoadAll<AnimationClip>(path);
                enter = Clip(clips, "Wejscie", BusinessCue.Duration);
                exit = Clip(clips, "Wyjscie", BusinessCue.Duration);
                stand = Clip(clips, "Stoi", 1f);
                Clip(clips, "Zegarek", 1f).SampleAnimation(model, 0);
                watch = new ArmPose(this);
                stand.SampleAnimation(model, 0);
                idle = new ArmPose(this);
                if (chest) chestIdle = Quaternion.Inverse(frame.rotation) * chest.rotation;
                neckIdle = Quaternion.Inverse(frame.rotation) * neck.rotation;
                headIdle = Quaternion.Inverse(frame.rotation) * head.rotation;
                if (path == Demon)
                {
                    Anomalies = new BusinessAnomalies(mark, bones, skin, Resources.Load<Texture2D>(Demon + "_Kolor"));
                    stand.SampleAnimation(model, 0);
                }
                Hide();
            }

            readonly struct ArmPose
            {
                public readonly Quaternion upper, lower, hand;
                public ArmPose(PassengerRig actor)
                {
                    upper = actor.upper.localRotation;
                    lower = actor.lower.localRotation;
                    hand = actor.hand.localRotation;
                }
            }

            public void SetLayer(int layer) => MirrorActor.SetVisualLayer(model.transform, layer);

            public void Hide()
            {
                Anomalies?.Apply(0, 0, 0);
                Blink?.Pose(0);
                standing = false;
                model.SetActive(false);
            }

            public void Walk(bool exiting, float seconds, float nod = 0f)
            {
                if (!model.activeSelf) model.SetActive(true);
                if (standing)
                {
                    Anomalies?.Apply(0, 0, 0);
                    Blink?.Pose(0);
                }
                var clip = exiting ? exit : enter;
                clip.SampleAnimation(model, Mathf.Clamp(seconds, 0, clip.length-.0001f));
                if (nod > 0) head.rotation *= Quaternion.AngleAxis(nod, Quaternion.Inverse(headIdle) * Vector3.right);
                standing = false;
            }

            // Both static references are poses of this exact rig. Stoi already
            // has the relaxed fingers and four degrees of downward head pitch.
            public void Pose(float arm, float yaw, float pitchDelta, float breath = 0, float lean = 0)
            {
                if (!model.activeSelf) model.SetActive(true);
                if (!standing)
                {
                    stand.SampleAnimation(model, 0);
                    standing = true;
                }
                // Rebuild from Stoi every frame. Leave the hips and planted feet untouched.
                if (chest) chest.rotation = frame.rotation * Quaternion.Euler(breath, 0, lean) * chestIdle;
                upper.localRotation = Quaternion.Slerp(idle.upper, watch.upper, arm);
                lower.localRotation = Quaternion.Slerp(idle.lower, watch.lower, arm);
                hand.localRotation = Quaternion.Slerp(idle.hand, watch.hand, arm);
                neck.rotation = frame.rotation * Quaternion.Euler(pitchDelta * .35f, yaw * .37f, 0f) * neckIdle;
                head.rotation = frame.rotation * Quaternion.Euler(pitchDelta, yaw, 0f) * headIdle;
            }

            public Vector2 Aim(Vector3 eye)
            {
                Vector3 delta = frame.InverseTransformDirection(eye - neck.position) - Vector3.up * .19f;
                float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg;
                return new Vector2(Mathf.Clamp(yaw, -78f, 78f), pitch - 4f);
            }

            public void LookAtViewer(float arm, float stare, Vector3 virtualEye)
            {
                var target = Aim(virtualEye);
                Pose(arm, stare * target.x, target.y * stare);
            }

#if UNITY_EDITOR
            public void Check(int layer)
            {
                Vector3 Head() => frame.parent.InverseTransformPoint(head.position);
                Walk(false, 0);
                float start = Head().z;
                Walk(false, BusinessCue.Duration);
                Vector3 stop = head.position;
                Pose(0, 0, 0);
                Vector3 rest = hand.position;
                if (start - Head().z < 1.8f || Vector3.Distance(stop, head.position) > .035f ||
                    Vector3.Distance(head.position, frame.position + frame.up*1.49f) > .15f ||
                    model.GetComponentInChildren<SkinnedMeshRenderer>().gameObject.layer != layer)
                    throw new System.InvalidOperationException("Sprawdź wejście i warstwy biznesmena.");
                Pose(1, -9, 37);
                if (Vector3.Dot(hand.position-rest, frame.up) < .35f)
                    throw new System.InvalidOperationException("Brak gestu zegarka.");
                if (Blink != null)
                {
                    var left = Left.position;
                    var right = Right.position;
                    for (int i = 0; i < 10; ++i) Pose(.5f, 32, 6, .78f, -1.12f);
                    if (Vector3.Distance(left, Left.position) + Vector3.Distance(right, Right.position) > .001f)
                        throw new System.InvalidOperationException("Stopy biznesmena przesunęły się przy zmianie pozy.");
                    Pose(0, 0, 0);
                    if (Vector3.Distance(rest, hand.position) > .001f)
                        throw new System.InvalidOperationException("Biznesmen nie wrócił do pozycji spoczynkowej.");
                }
                if (Anomalies != null)
                {
                    Pose(0, 0, 0);
                    var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                    var block = new MaterialPropertyBlock();
                    var finger = Bones(model)["LeftMiddleDistal"];
                    Vector3 joint = finger.localPosition;
                    Quaternion neutral = head.rotation;
                    LookAtViewer(0, 1, frame.parent.TransformPoint(2.53f,1.55f,-.52f));
                    Anomalies.Apply(1, 0, 0);
                    skin.GetPropertyBlock(block);
                    if (Quaternion.Angle(neutral, head.rotation) < 45 || block.GetFloat("_Gaze") < .99f ||
                        Vector3.Distance(rest,hand.position) > .001f)
                        throw new System.InvalidOperationException("Sprawdź oczy i obrót głowy w lustrze.");
                    Pose(0, 0, 0);
                    Anomalies.Apply(0, 1, 2);
                    skin.GetPropertyBlock(block);
                    if (block.GetFloat("_Gaze") != 0 || finger.localPosition.magnitude < 1.9f*joint.magnitude ||
                        Vector3.Dot(hand.position-rest, frame.up) < .45f)
                        throw new System.InvalidOperationException("Sprawdź wyciągniętą dłoń w lustrze.");
                    Anomalies.Apply(0, 0, 0);
                    if (Vector3.Distance(finger.localPosition,joint) > .0001f ||
                        Vector3.Distance(rest,hand.position) > .001f)
                        throw new System.InvalidOperationException("Dłoń nie wróciła do pozycji wyjściowej.");
                }
                Walk(true, 0);
                if (Vector3.Distance(stop, head.position) > .035f)
                    throw new System.InvalidOperationException("Skok pozycji przy wyjściu biznesmena.");
                Walk(true, BusinessCue.Duration);
                // He must pass behind the right jamb (x=.51, z=1.30)
                // as seen from the operator's seat (x=0, z=-.82).
                Vector3 end = Head();
                if (end.z < 1.75f || end.x < .51f * (end.z + .82f) / 2.12f)
                    throw new System.InvalidOperationException("Biznesmen zniknął na widoku.");
            }
#endif
        }
    }
}
