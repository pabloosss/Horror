using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.GuestCue.Phase;

namespace Winda
{
    // The businessman. His model waits in the scene and wakes up when he is invited for the first
    // time. LiftStation has to run its Awake before him, hence the order.
    [DefaultExecutionOrder(150), DisallowMultipleComponent]
    public sealed class BusinessPassenger : MonoBehaviour, IGuestView
    {
        [SerializeField] CabinMirror mirror;
        [SerializeField] Material suit;
        [SerializeField] Vector2 firstDelay = new Vector2(4f, 7f);
        [SerializeField] Vector2 interval = new Vector2(16f, 35f);

        const string Human = "Guests/BiznesmenRuch";
        // Length of the clips, the same as in his card.
        const float Duration = 4.4f;
        PassengerRig cabin;
        ContactShadow shadow;
        AudioSource steps;
        PassengerVoice voice;
        GuestCue cue;
        AudioClip heel;
        WatchGesture gesture;
        Phase previous;
        bool requesting;
        float wait, requestAt;
        int contacts;

        public static bool AssetsReady() =>
            PassengerRig.Valid() && Resources.Load<AudioClip>("Audio/heel") &&
            Resources.Load<Shader>("Monsters/Kontakt");

        public bool Ready() =>
            mirror && mirror.Ready() && suit && suit.mainTexture &&
            transform.parent && GetComponentInParent<LiftStation>() && mirror.transform.IsChildOf(transform.parent) &&
            mirror.Viewer.transform.parent == transform.parent && AssetsReady();

        static float Seconds(Vector2 range) => Random.Range(Mathf.Max(.1f, range.x),
            Mathf.Max(.1f, Mathf.Max(range.x, range.y)));

        void Awake()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź model biznesmena, klipy, materiał i powiązanie z windą.", this);
                enabled = false;
                return;
            }
            cabin = new PassengerRig(transform, suit);
            voice = new PassengerVoice(cabin.HeadBone, PassengerRoster.Profile(GuestId.Businessman));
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

        public void Hide()
        {
            voice?.Stop();
            cabin?.Hide();
            shadow?.Hide();
            if (steps) steps.Stop();
            previous = Phase.Quiet;
            contacts = 0;
            gesture = null;
        }

        // He always stands in front of the player.
        void IGuestView.Present() { }
        // The scene owns him.
        void IGuestView.Dispose() { }

        void OnDisable() => Hide();
        void OnDestroy()
        {
            shadow?.Dispose();
            cabin?.Blink.Dispose();
        }

        void IGuestView.Pose(NightShift shift)
        {
            cue = shift?.Cue(GuestId.Businessman);
            // Hold the first step until the doors finish opening.
            bool waiting = shift?.Waits(GuestId.Businessman) == true;
            if (cue == null || !cue.Active && !waiting)
            {
                if (previous != Phase.Quiet) Hide();
                return;
            }
            if (cue.Crossing || waiting)
            {
                bool exiting = cue.State == Phase.Exiting;
                float t = waiting ? 0f : cue.Time;
                // The exit clip already leads the turn towards the operator.
                // Add a small dip on the first step, over the freshly sampled pose.
                float nod = exiting ? 7f * Pulse(t, .07f, .32f, .4f, .76f) : 0f;
                cabin.Walk(exiting, t, nod);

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
            else Ride(shift, cue.ReservesHall(shift.Lift));
            voice.Tick(cue, shift);
            shadow.Track(cabin.Left, cabin.Right, 0, Vector3.zero);
            previous = waiting ? Phase.Boarding : cue.State;
        }

        static float Pulse(float t, float start, float peak, float release, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, t)) *
            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release, end, t));

        void Ride(NightShift shift, bool exitingSoon)
        {
            float weight = exitingSoon ? 1f - shift.Lift.DoorOpen : 1f;
            float t = cue.Time, dt = Time.deltaTime;
            int line = shift.Line;
            if (previous != Phase.Riding)
            {
                gesture = new WatchGesture();
                requesting = false;
                requestAt = -10f;
                // Let the player see the ordinary gesture even on a short ride.
                wait = line == 0 || line == 3 || line == 6 ? 1.25f + .1f * line : Seconds(firstDelay);
            }

            bool asking = shift.Requesting;
            if (asking && !requesting) requestAt = t;
            requesting = asking;
            if (!exitingSoon && !gesture.Playing && (Input.GetKeyDown(KeyCode.T) || t >= wait))
            {
                gesture.Start(.7f + .13f * (line % 4));
                wait = t + Seconds(interval);
            }
            gesture.Tick(dt, exitingSoon);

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

            var angles = Vector2.Lerp(look, new Vector2(-9f, 37f), gesture.Glance);
            cabin.Pose(weight * gesture.Arm, weight * angles.x, weight * angles.y, weight * breath, weight * lean);
            cabin.Blink.Pose(t + line * .14f);
        }

#if UNITY_EDITOR
        public static void Check(Transform stage, Material material)
        {
            if (!AssetsReady()) throw new System.InvalidOperationException("Brak modelu lub klipów biznesmena.");
            var mark = new GameObject("Miejsce biznesmena").transform;
            mark.SetParent(stage, false);
            mark.localPosition = new Vector3(.89f, 0, .19f);
            mark.localRotation = Quaternion.Euler(0, 173f, 0);
            var actor = new PassengerRig(mark, material);
            try { actor.Check(); }
            finally
            {
                actor.Hide();
                actor.Blink.Dispose();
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

            public static bool Valid()
            {
                var source = Resources.Load<GameObject>(Human);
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
                var clips = Resources.LoadAll<AnimationClip>(Human);
                return Clip(clips, "Wejscie", Duration) && Clip(clips, "Wyjscie", Duration) &&
                    Clip(clips, "Stoi", 1f) && Clip(clips, "Zegarek", 1f);
            }

            public PassengerRig(Transform mark, Material suit)
            {
                frame = mark;
                model = Instantiate(Resources.Load<GameObject>(Human), mark, false);
                model.name = "Pasażer";
                foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                {
                    animation.playAutomatically = false;
                    animation.enabled = false;
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                MirrorActor.SetVisualLayer(model.transform, 0);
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
                Blink = new BusinessBlink(mark.parent, skin);
                bones.TryGetValue("Chest", out chest);
                head = bones["Head"];
                neck = bones["Neck"];
                upper = bones["LeftUpperArm"];
                lower = bones["LeftLowerArm"];
                hand = bones["LeftHand"];
                Left = bones["LeftFoot"];
                Right = bones["RightFoot"];
                var clips = Resources.LoadAll<AnimationClip>(Human);
                enter = Clip(clips, "Wejscie", Duration);
                exit = Clip(clips, "Wyjscie", Duration);
                stand = Clip(clips, "Stoi", 1f);
                Clip(clips, "Zegarek", 1f).SampleAnimation(model, 0);
                watch = new ArmPose(this);
                stand.SampleAnimation(model, 0);
                idle = new ArmPose(this);
                if (chest) chestIdle = Quaternion.Inverse(frame.rotation) * chest.rotation;
                neckIdle = Quaternion.Inverse(frame.rotation) * neck.rotation;
                headIdle = Quaternion.Inverse(frame.rotation) * head.rotation;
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

            public void Hide()
            {
                Blink.Pose(0);
                standing = false;
                model.SetActive(false);
            }

            public void Walk(bool exiting, float seconds, float nod = 0f)
            {
                if (!model.activeSelf) model.SetActive(true);
                if (standing) Blink.Pose(0);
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

#if UNITY_EDITOR
            public void Check()
            {
                Vector3 Head() => frame.parent.InverseTransformPoint(head.position);
                Walk(false, 0);
                float start = Head().z;
                Walk(false, Duration);
                Vector3 stop = head.position;
                Pose(0, 0, 0);
                Vector3 rest = hand.position;
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                if (start - Head().z < 1.8f || Vector3.Distance(stop, head.position) > .035f ||
                    Vector3.Distance(head.position, frame.position + frame.up*1.49f) > .15f ||
                    skin.gameObject.layer != 0)
                    throw new System.InvalidOperationException("Sprawdź wejście i warstwy biznesmena.");
                if (skin.sharedMesh.GetBlendShapeIndex("Mrugnięcie") == 0)
                {
                    Blink.Pose(2.45f);
                    if (skin.GetBlendShapeWeight(0) < 99f)
                        throw new System.InvalidOperationException("Biznesmen nie zamknął oczu.");
                    Blink.Pose(2.75f);
                    if (skin.GetBlendShapeWeight(0) > .01f)
                        throw new System.InvalidOperationException("Biznesmen nie otworzył oczu.");
                }
                Pose(1, -9, 37);
                if (Vector3.Dot(hand.position-rest, frame.up) < .35f)
                    throw new System.InvalidOperationException("Brak gestu zegarka.");
                var left = Left.position;
                var right = Right.position;
                for (int i = 0; i < 10; ++i) Pose(.5f, 32, 6, .78f, -1.12f);
                if (Vector3.Distance(left, Left.position) + Vector3.Distance(right, Right.position) > .001f)
                    throw new System.InvalidOperationException("Stopy biznesmena przesunęły się przy zmianie pozy.");
                Pose(0, 0, 0);
                if (Vector3.Distance(rest, hand.position) > .001f)
                    throw new System.InvalidOperationException("Biznesmen nie wrócił do pozycji spoczynkowej.");
                Walk(true, 0);
                if (Vector3.Distance(stop, head.position) > .035f)
                    throw new System.InvalidOperationException("Skok pozycji przy wyjściu biznesmena.");
                Walk(true, Duration);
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
