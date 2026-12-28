using UnityEngine;
using UnityEngine.Rendering;
using Door = Winda.LiftMotion.Phase;
using Phase = Winda.HelenaCue.Phase;
using Object = UnityEngine.Object;

namespace Winda
{
    // One physical passenger. The glass shares her clock but can change her
    // posture and eventually let the other skeleton take over.
    sealed class HelenaPassenger
    {
        const string Human = "Helena/Helena", Smile = "Helena/Usmiech";
        const float TestRequestAt = .65f;
        static readonly Vector3 Mark = new Vector3(-.37f, 0, .02f);
        static readonly Vector3 LastMark = new Vector3(.01f, 0, 1.062f);
        readonly CabinMirror mirror;
        readonly Figure real, image, demon;
        readonly AnimationClip boarding, idle, exit, step, stare, first, second;
        readonly HelenaWindow window;
        float echoAge;
        int knocks;
        readonly Material material;
        readonly AudioClip heel, knock, breath;
        readonly AudioSource sound;
        readonly ContactShadow shadow;
        Phase previous;
        Door doors;
        bool requesting;
        float askedAt, movingAt;
        int contacts;
        GUIStyle hint;
        public Transform VoiceAnchor => real.Eye;

        static AnimationClip Clip(string path, string name, float duration)
        {
            foreach (var clip in Resources.LoadAll<AnimationClip>(path))
                if (clip && clip.legacy && !clip.empty && !clip.name.StartsWith("__preview__") &&
                    clip.name.Contains(name) && Mathf.Abs(clip.length - duration) < .035f) return clip;
            return null;
        }

        public static bool Ready()
        {
            return Figure.Valid(Human) && Figure.Valid(Smile) && Resources.Load<Shader>("Helena/Odbicie") &&
                Resources.Load<Shader>("Monsters/Kontakt") && Resources.Load<AudioClip>("Audio/heel") &&
                Resources.Load<Shader>("Helena/Wizjer") && Resources.Load<AudioClip>("Audio/knock") &&
                Resources.Load<AudioClip>("Audio/breath") &&
                Clip(Human, "Razem", HelenaCue.BoardingSeconds) && Clip(Smile, "Razem", HelenaCue.BoardingSeconds) &&
                Clip(Human, "Wejscie", HelenaCue.BoardingSeconds) && Clip(Human, "Postoj", 6f) &&
                Clip(Human, "Wyjscie", HelenaCue.ExitSeconds + 1f) &&
                Clip(Smile, "Krok", HelenaCue.Threshold + 1f) && Clip(Smile, "Spojrzenie", 6f);
        }

        public HelenaPassenger(Transform cabin, CabinMirror mirror)
        {
            this.mirror = mirror;
            material = new Material(Resources.Load<Shader>("Helena/Odbicie"));
            real = new Figure(cabin, Human, material, CabinMirror.CabinOnly);
            image = new Figure(cabin, Human, material, CabinMirror.ReflectionOnly);
            demon = new Figure(cabin, Smile, material, CabinMirror.ReflectionOnly);
            boarding = Clip(Human, "Wejscie", HelenaCue.BoardingSeconds);
            idle = Clip(Human, "Postoj", 6f);
            exit = Clip(Human, "Wyjscie", HelenaCue.ExitSeconds + 1f);
            step = Clip(Smile, "Krok", HelenaCue.Threshold + 1f);
            stare = Clip(Smile, "Spojrzenie", 6f);
            first = Clip(Human, "Razem", HelenaCue.BoardingSeconds);
            second = Clip(Smile, "Razem", HelenaCue.BoardingSeconds);
            shadow = new ContactShadow(cabin);
            window = new HelenaWindow(cabin, material);
            knock = Resources.Load<AudioClip>("Audio/knock");
            breath = Resources.Load<AudioClip>("Audio/breath");
            heel = Resources.Load<AudioClip>("Audio/heel");
            sound = new GameObject("Helena — obcasy").AddComponent<AudioSource>();
            sound.transform.SetParent(cabin, false);
            sound.playOnAwake = false;
            sound.spatialBlend = .89f;
            sound.minDistance = 1.2f;
            sound.maxDistance = 6f;
            sound.dopplerLevel = 0f;
        }

        public bool Watching
        {
            get
            {
                if (!mirror.isActiveAndEnabled || !mirror.Viewer.isActiveAndEnabled) return false;
                // F remains toggled during free look. Count only a face still in
                // view, not time spent turning towards the opposite wall.
                var head = mirror.Reflect(real.Eye.position);
                Vector3 p = mirror.Viewer.WorldToViewportPoint(head);
                return p.z > 0 && p.x > .14f && p.x < .86f && p.y > .14f && p.y < .86f;
            }
        }

        static float Ramp(float a, float b, float t) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

        static float Pulse(float t, float begin, float peak, float relax, float end) =>
            Ramp(begin, peak, t) * (1f - Ramp(relax, end, t));

        public void Pose(HelenaCue cue, LiftMotion ride, NightShift shift = null)
        {
            Phase phase = cue.State;
            if (phase == Phase.Quiet || phase == Phase.Reserved && ride.State != LiftMotion.Phase.Opening)
            {
                if (previous != Phase.Quiet) Hide();
                return;
            }

            bool changed = previous != phase;
            if (changed)
            {
                if (previous == Phase.Knocking) window.Hide();
                if (phase != Phase.Farewell) contacts = 0;
                if (phase == Phase.Knocking) knocks = 0;
                if (phase == Phase.Riding || phase == Phase.Exiting && cue.Variant == TestEvent.Remains)
                    echoAge = 0;
            }
            previous = phase;
            if (phase == Phase.Knocking)
            {
                Knocking(cue.Time);
                return;
            }
            if (phase == Phase.Remnant)
            {
                real.Hide();
                image.Hide();
                shadow.Hide();
                Remains();
                if (changed) Breath(demon.Eye);
                return;
            }

            bool twins = cue.Variant == TestEvent.Twins;
            bool finale = phase == Phase.Farewell;
            bool walkingOut = phase == Phase.Exiting || finale;
            bool waiting = phase == Phase.Riding;
            bool walkingIn = phase == Phase.Boarding;
            float t = finale ? HelenaCue.ExitSeconds + cue.Time :
                walkingIn || waiting || walkingOut ? cue.Time : 0f;
            var clip = walkingOut ? exit : waiting ? idle : twins ? first : boarding;
            float sample = waiting ? Mathf.Repeat(t, clip.length) : Mathf.Min(t, clip.length);
            bool pairAtDoor = twins && !waiting && !walkingOut;
            if (cue.Solo)
            {
                real.Hide();
                image.Hide();
                shadow.Hide();
                demon.Sample(second, 0, Vector3.zero, 0);
                demon.Look(mirror.VirtualEye, 1, 1, 1);
                if (changed && phase == Phase.Echo) Breath(demon.Eye);
                return;
            }
            var origin = pairAtDoor ? Vector3.zero : Mark;
            // Both exit anomalies share the physical actor until she leaves.
            // The original Remains rehearsal keeps its earlier mirror cues.
            bool late = cue.Variant == TestEvent.LateExit;
            bool ordinary = cue.Variant == TestEvent.None || cue.Variant == TestEvent.Uncalled ||
                cue.Variant == TestEvent.Occupied;
            bool delayed = late || cue.Dispatched && cue.Variant == TestEvent.Remains;
            bool shared = ordinary || delayed && !walkingOut;
            int layer = shared ? 0 : CabinMirror.CabinOnly;
            if (changed) real.SetLayer(layer);
            real.Sample(clip, sample, origin, 0);
            if (ordinary || delayed)
            {
                int line = shift?.Line ?? 0;
                if (waiting)
                {
                    bool ask = shift?.Requesting ?? (ride.State == Door.Open && t >= TestRequestAt);
                    Ride(ride, t, line, changed, ask);
                }
                else if (walkingOut && t < .52f)
                {
                    float thanks = Pulse(t, 0f, .16f, .21f, .52f);
                    real.Gesture(mirror.Viewer.transform.position, .16f * thanks,
                        (6f + line % 3) * thanks, 1.4f * thanks);
                }
            }
            shadow.Track(real.Left, real.Right, layer, Vector3.zero);

            if (shared)
            {
                if (changed)
                {
                    image.Hide();
                    demon.Hide();
                }
            }
            else if (late)
                DelayedExit(image, exit, t, mirror.VirtualEye);
            else if (twins)
            {
                image.Sample(clip, sample, origin, 0);
                image.Look(mirror.VirtualEye, 0, 0, 0);
                if (pairAtDoor) demon.Sample(second, sample, Vector3.zero, 0);
                else
                {
                    echoAge += Time.deltaTime;
                    demon.Sample(step, Mathf.PingPong(.64f * echoAge, 2.8f), new Vector3(.27f,0,.86f), 37);
                }
                demon.Look(mirror.VirtualEye, 1, 1, finale ? 1f - Ramp(.12f,.9f,cue.Time) : 1f);
                if (changed && waiting) Breath(demon.Eye);
            }
            else if (cue.Variant == TestEvent.Arm)
            {
                demon.Hide();
                image.Sample(clip, sample);
                image.Look(mirror.VirtualEye, 0, 0, 0);
                if (waiting)
                {
                    float entering = Ramp(0,.6f,t);
                    float leaving = ride.Target == cue.Destination && ride.State == LiftMotion.Phase.Opening ? ride.DoorOpen : 0;
                    image.Arm.Reach(mirror.VirtualEye, entering * (1f - leaving), Ramp(.45f,4.7f,cue.Gaze));
                    if (cue.Gaze > 1.55f && contacts == 0)
                    {
                        Breath(image.Eye);
                        contacts = 1;
                    }
                    if (cue.Gaze <= 0f && contacts != 0)
                    {
                        sound.Stop();
                        contacts = 0;
                    }
                }
            }
            else if (cue.Variant == TestEvent.Remains && walkingOut) Remains();
            else Original(cue, ride, clip, sample, finale);

            if (walkingIn || walkingOut)
                StepSound(t, walkingOut, pairAtDoor ? 6 : 10);
        }

        void Ride(LiftMotion ride, float time, int line, bool boarded, bool asking)
        {
            // Only a spoken request or a correction starts the nod. At the
            // uncalled stop she just glances at the opening as usual.
            if (boarded)
            {
                requesting = false;
                askedAt = -2f;
            }
            if (asking && !requesting) askedAt = time;
            requesting = asking;
            if (ride.State == Door.Moving && doors != Door.Moving) movingAt = time;
            doors = ride.State;
            float request = time - askedAt;
            float nod = Pulse(request, .26f, .44f, .48f, .74f);
            float ask = Pulse(request, 0f, .31f + .025f * (line % 4), .71f, 1.18f);
            if (ask > 0)
                real.Gesture(mirror.Viewer.transform.position, (.36f + .035f * (line % 3)) * ask,
                    (5f + line % 4) * nod, 1.2f * nod);

            if (doors == Door.Moving)
            {
                float travel = time - movingAt;
                float settle = Pulse(travel, 0, .18f, .22f, .64f);
                float glance = Pulse(travel - .12f * (line % 4), .31f, .72f, 1.02f, 1.59f);
                if (settle == 0f && glance == 0f) return;
                // The illuminated number above the doors, or the keypad.
                Vector3 target = line % 2 == 0 ? new Vector3(0, 2.32f, 1.087f) :
                    new Vector3(.886f, 1.308f, 1.135f);
                real.Glance(target, .55f * glance, -1.65f * settle);
            }
            else if (doors == Door.Opening)
            {
                float gap = ride.DoorOpen;
                real.Glance(new Vector3(0, 1.52f, 1.8f), .46f * Pulse(gap, 0, .32f, .61f, 1f),
                    2.1f * Pulse(gap, 0, .09f, .14f, .54f));
            }
        }

        static void DelayedExit(Figure reflection, AnimationClip walk, float time, Vector3 viewer)
        {
            // Keep both shoes planted, then follow the unmodified footsteps.
            // By the time the doors close the figure is well past the sill.
            reflection.Sample(walk, Mathf.Max(0, time - .95f));
            reflection.Look(viewer, Pulse(time, .08f, .5f, .79f, 1.24f), 0, 0);
        }

        void Breath(Transform face)
        {
            sound.transform.position = face.position;
            sound.pitch = .89f;
            sound.PlayOneShot(breath, .32f);
        }

        void StepSound(float time, bool walkingOut, int length)
        {
            int count = Mathf.Clamp(Mathf.FloorToInt((time-.015f)/.44f), 0, length);
            if (count > contacts)
            {
                var foot = ((count & 1) == 1) == walkingOut ? real.Left : real.Right;
                sound.transform.position = foot.position;
                sound.pitch = (count & 1) == 0 ? 1.12f : 1.04f;
                sound.PlayOneShot(heel, .28f);
            }
            contacts = count;
        }

        void Knocking(float time)
        {
            real.Hide();
            image.Hide();
            shadow.Hide();
            // The second series starts after the silence in knock.ogg.
            if (knocks == 0 || knocks == 1 && time >= 2.45f)
            {
                sound.transform.localPosition = new Vector3(-.84f,1.49f,1.48f);
                sound.pitch = 1;
                sound.clip = knock;
                sound.Play();
                knocks++;
            }
            float strike = sound.isPlaying ? HelenaWindow.Pressure(sound.time) : 0;
            window.Show(strike);
            demon.Sample(step, Mathf.Min(2.8f, time * .6f), new Vector3(-.95f,0,1.91f), 72);
            demon.Knock(window.Portrait, strike);
            demon.Look(mirror.VirtualEye, 1, 1, 1);
        }

        void Remains()
        {
            // Let the human walk away while the reflection plants her feet.
            // Keep a single continuous clock across the closing doors.
            echoAge += Time.deltaTime;
            float change = Ramp(.03f, .84f, echoAge);
            if (change < 1)
            {
                image.Sample(idle, 0);
                image.Look(mirror.VirtualEye, change, change, change);
            }
            else image.Hide();
            float t = echoAge * 1.35f;
            if (t < step.length) demon.Sample(step, t);
            else demon.Sample(stare, Mathf.Repeat(t-step.length, stare.length));
            demon.Look(mirror.VirtualEye, change, 1, change);
        }

        void Original(HelenaCue cue, LiftMotion ride, AnimationClip clip, float sample, bool finale)
        {
            // The real passenger walks on while the doors close. Fade back to
            // the shared posture as she prepares to leave at her destination.
            float attention = cue.Gaze;
            float release = ride.Target == cue.Destination && ride.State == LiftMotion.Phase.Opening
                ? 1f - Ramp(.04f, .97f, ride.DoorOpen) : 1f;
            float pallor = attention > 0 ? (.21f + .79f * Ramp(0, 2.7f, attention))*release : 0f;
            float turn = Ramp(.28f, 2.25f, attention);
            float blend = Ramp(1.86f, 2.98f, attention) * release;
            if (!finale && blend < 1f)
            {
                image.Sample(clip, sample);
                image.Look(mirror.VirtualEye, turn * release, pallor, blend);
            }
            else image.Hide();

            if (finale || blend > 0f)
            {
                bool holding = finale || attention >= step.length;
                float age = finale ? cue.Time : attention - step.length;
                demon.Sample(holding ? stare : step, holding ? Mathf.Repeat(age, stare.length) : attention, finale);
                demon.Look(mirror.VirtualEye, finale ? 1f : turn, finale ? 1f : pallor, finale ? 1f : blend);
            }
            else demon.Hide();

            if (cue.State != Phase.Riding) return;
            bool stepped = attention >= HelenaCue.Threshold + .57f;
            if (stepped && contacts == 0 && release > .55f)
            {
                sound.transform.position = demon.Left.position;
                sound.pitch = .69f;
                sound.PlayOneShot(heel, .55f);
            }
            if (!stepped && contacts > 0) sound.Stop();
            contacts = stepped ? 1 : 0;
        }

        public void Hint(HelenaCue cue, LiftMotion ride)
        {
            if (cue == null) return;
            string text;
            switch (cue.State)
            {
                case Phase.Knocking:
                    text = "[ F ]   Spójrz w lustro";
                    break;
                case Phase.Choice:
                    text = "[ F ]   Lustro        [ E ]   Wpuść pasażerkę        [ Q ]   Zamknij drzwi";
                    break;
                case Phase.Echo:
                    if (ride.State != LiftMotion.Phase.Open) return;
                    text = "[ F ]   Spójrz w lustro        [ 0–4 ]   Wybierz piętro";
                    break;
                case Phase.Remnant:
                    if (ride.State != LiftMotion.Phase.Closed) return;
                    text = "[ F ]   Lustro        [ 1–4 ]   Wybierz piętro";
                    break;
                case Phase.Riding:
                    if (ride.State != LiftMotion.Phase.Open || cue.Time < TestRequestAt) return;
                    text = cue.Gaze > 0 ? "[ R ]   Odwróć wzrok" : "„Na parter, proszę.”    [ 0 ]     [ F ]   Lustro";
                    break;
                default: return;
            }
            if (hint == null)
                hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            hint.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height*.023f),14,28);
            var box = new Rect(0, Screen.height*.87f, Screen.width, hint.fontSize*2f);
            hint.normal.textColor = Color.black;
            GUI.Label(box, text, hint);
            box.y -= 2f;
            hint.normal.textColor = new Color(1f, .91f, .76f);
            GUI.Label(box, text, hint);
        }

        public void Hide()
        {
            real.Hide();
            image.Hide();
            demon.Hide();
            shadow.Hide();
            window.Hide();
            sound.Stop();
            previous = Phase.Quiet;
            contacts = 0;
        }

        public void Dispose()
        {
            shadow.Dispose();
            window.Dispose();
            Object.Destroy(material);
        }

#if UNITY_EDITOR
        // Runs from the preview scene. Detect dropped clips, wrong orientation
        // and a lost eye hierarchy even if a model still opens in the Inspector.
        public static void Check(Transform stage, Material material)
        {
            if (!Ready()) throw new System.InvalidOperationException("Sprawdź import obu modeli i siedmiu klipów Heleny.");
            var guest = new Figure(stage, Human, material, CabinMirror.CabinOnly);
            var echo = new Figure(stage, Smile, material, CabinMirror.ReflectionOnly);
            Vector3 Eyes(Figure actor) => stage.InverseTransformPoint(actor.Eye.position);
            guest.Sample(Clip(Human, "Wejscie", HelenaCue.BoardingSeconds), 0);
            float start = Eyes(guest).z;
            guest.Sample(Clip(Human, "Wejscie", HelenaCue.BoardingSeconds), HelenaCue.BoardingSeconds-.01f);
            var stop = Eyes(guest);
            var stand = Clip(Human, "Postoj", 6f);
            guest.Sample(stand, 0f);
            if (start - stop.z < 2.3f || stop.y < 1.4f || stop.y > 1.62f ||
                (Eyes(guest)-stop).magnitude > .025f)
                throw new System.InvalidOperationException("Sprawdź wejście, wzrost i kierunek Heleny.");
            var still = guest.Eye.rotation;
            var shoe = guest.Right.position;
            guest.Gesture(stage.TransformPoint(0, 1.54f, -.82f), .4f, 6f, 1.2f);
            if ((guest.Right.position - shoe).magnitude > .001f ||
                Quaternion.Angle(guest.Eye.rotation, still) < 10f)
                throw new System.InvalidOperationException("Sprawdź zwrot głowy Heleny podczas prośby.");
            guest.Sample(stand, 0f);
            if (Quaternion.Angle(guest.Eye.rotation, still) > .1f)
                throw new System.InvalidOperationException("Gest Heleny zmienia pozycję spoczynkową.");
            var walk = Clip(Human, "Wyjscie", HelenaCue.ExitSeconds+1f);
            guest.Sample(walk, HelenaCue.ExitSeconds);
            if (Eyes(guest).z < 2f)
                throw new System.InvalidOperationException("Helena pozostała w drzwiach.");
            var viewer = stage.TransformPoint(2.53f, 1.55f, -.52f);
            DelayedExit(guest, walk, 0, viewer);
            var left = guest.Left.position;
            var right = guest.Right.position;
            var gaze = guest.Eye.rotation;
            DelayedExit(guest, walk, .72f, viewer);
            if ((guest.Left.position - left).magnitude > .001f ||
                (guest.Right.position - right).magnitude > .001f ||
                Quaternion.Angle(guest.Eye.rotation, gaze) < 10f)
                throw new System.InvalidOperationException("Sprawdź spojrzenie i stopy opóźnionego odbicia.");
            DelayedExit(guest, walk, HelenaCue.ExitSeconds, viewer);
            if (Mathf.Min(stage.InverseTransformPoint(guest.Left.position).z,
                          stage.InverseTransformPoint(guest.Right.position).z) < 1.6f)
                throw new System.InvalidOperationException("Odbicie Heleny nie zdążyło opuścić kabiny.");
            guest.Hide();
            var step = Clip(Smile, "Krok", HelenaCue.Threshold+1f);
            echo.Sample(step, HelenaCue.Threshold);
            var before = Eyes(echo);
            Vector3 foot = echo.Right.position;
            echo.Sample(step, step.length-.01f);
            var after = Eyes(echo);
            echo.Sample(Clip(Smile, "Spojrzenie", 6f), 0);
            if (after.x-before.x < .3f || (echo.Right.position-foot).magnitude > .015f ||
                (Eyes(echo)-after).magnitude > .012f)
                throw new System.InvalidOperationException("Sprawdź krok i zatrzymanie odbicia Heleny.");
            echo.Hide();

            // The interval between these faces is also the gap left by the
            // businessman in the mirror. Both paths use cabin coordinates.
            var pair = Clip(Human, "Razem", HelenaCue.BoardingSeconds);
            var twin = Clip(Smile, "Razem", HelenaCue.BoardingSeconds);
            guest.Sample(pair, 0, Vector3.zero, 0);
            echo.Sample(twin, 0, Vector3.zero, 0);
            if (Eyes(guest).z < 1.5f || Eyes(echo).z < 1.5f || Eyes(guest).x - Eyes(echo).x < .6f)
                throw new System.InvalidOperationException("Sprawdź położenie obu postaci przed wejściem.");
            guest.Sample(pair, pair.length-.01f, Vector3.zero, 0);
            echo.Sample(twin, twin.length-.01f, Vector3.zero, 0);
            if ((Eyes(guest)-stop).magnitude > .025f || Eyes(echo).x < .15f || Eyes(echo).z > .9f)
                throw new System.InvalidOperationException("Sprawdź dwa osobne miejsca w kabinie.");
            guest.Hide();
            echo.Hide();
        }
#endif

        sealed class Figure
        {
            readonly Transform root, axis, up, chest, neck, head;
            readonly GameObject model;
            readonly SkinnedMeshRenderer skin;
            readonly Material shared;
            public readonly HelenaArm Arm;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            public readonly Transform Eye, Left, Right;
            static readonly int WorldToEyes = Shader.PropertyToID("_WorldToEyes");
            static readonly int Gaze = Shader.PropertyToID("_Gaze");
            static readonly int Blend = Shader.PropertyToID("_Blend");

            static Transform Joint(GameObject obj, string name)
            {
                foreach (Transform t in obj.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
                return null;
            }

            public static bool Valid(string path)
            {
                var obj = Resources.Load<GameObject>(path);
                if (!obj || !Resources.Load<Texture2D>(path + "_Kolor")) return false;
                var skin = obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (!skin || !skin.sharedMesh || skin.bones.Length < 20) return false;
                foreach (string mark in new[] { "Sole", "Forward", "Vertical", "LeftFoot", "RightFoot",
                                                "Chest", "Neck", "Head", "EyeCentre", "EyeAxis", "EyeUp",
                                                "RightUpperArm", "RightLowerArm", "RightHand", "RightMiddleProximal" })
                    if (!Joint(obj, mark)) return false;
                return true;
            }

            public Figure(Transform cabin, string path, Material material, int layer)
            {
                root = new GameObject(layer == CabinMirror.CabinOnly ? "Helena" :
                    path == Smile ? "Uśmiech w lustrze" : "Odbicie Heleny").transform;
                root.SetParent(cabin, false);
                Hide();
                model = Object.Instantiate(Resources.Load<GameObject>(path), root, false);
                foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                {
                    animation.playAutomatically = false;
                    animation.enabled = false;
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                SetLayer(layer);
                Transform sole = Joint(model,"Sole");
                var vertical = Joint(model,"Vertical").position - sole.position;
                var front = Joint(model,"Forward").position - sole.position;
                var body = model.transform;
                body.rotation = root.rotation * Quaternion.Inverse(Quaternion.LookRotation(front, vertical)) * body.rotation;
                body.localScale /= vertical.magnitude;
                body.position += root.position - sole.position;
                Left = Joint(model,"LeftFoot");
                Right = Joint(model,"RightFoot");
                chest = Joint(model,"Chest");
                neck = Joint(model,"Neck");
                head = Joint(model,"Head");
                Eye = Joint(model,"EyeCentre");
                axis = Joint(model,"EyeAxis");
                up = Joint(model,"EyeUp");
                skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Arm = new HelenaArm(cabin, model);
                skin.sharedMaterial = shared = material;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.updateWhenOffscreen = true;
                block.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "_Kolor"));
                block.SetFloat("_Demon", path == Smile ? 1f : 0f);
                block.SetFloat("_EyeSpacing", path == Smile ? .057f : .064f);
                skin.SetPropertyBlock(block);
            }

            public void SetLayer(int layer) => MirrorActor.SetVisualLayer(model.transform, layer);

            public void Knock(Material portrait, float strike)
            {
                skin.sharedMaterial = portrait;
                Arm.Knock(strike);
            }

            public void Sample(AnimationClip clip, float seconds, bool last = false) =>
                Sample(clip, seconds, last ? LastMark : Mark, last ? 23 : 0);

            public void Sample(AnimationClip clip, float seconds, Vector3 origin, float yaw)
            {
                if (skin.sharedMaterial != shared) skin.sharedMaterial = shared;
                Arm.ResetLength();
                root.localPosition = origin;
                root.localRotation = Quaternion.Euler(0,yaw,0);
                if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
                clip.SampleAnimation(model, seconds);
            }

            public void Glance(Vector3 cabinPoint, float weight, float lean) =>
                Gesture(root.parent.TransformPoint(cabinPoint), weight, 0f, lean);

            public void Gesture(Vector3 target, float weight, float nod, float lean)
            {
                // These three joints are freshly keyed in each clip. The
                // animated hips, planted feet and cabin transform are untouched.
                Vector3 side = Vector3.Cross(up.position - Eye.position, axis.position - Eye.position);
                if (lean != 0f) chest.rotation = Quaternion.AngleAxis(lean, side) * chest.rotation;
                if (weight > 0f)
                {
                    var aim = Quaternion.FromToRotation(axis.position - Eye.position, target - Eye.position);
                    neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .4f * weight) * neck.rotation;
                    head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .6f * weight) * head.rotation;
                }
                if (nod != 0f)
                {
                    side = Vector3.Cross(up.position - Eye.position, axis.position - Eye.position);
                    head.rotation = Quaternion.AngleAxis(nod, side) * head.rotation;
                }
            }

            public void Look(Vector3 target, float weight, float pallor, float blend)
            {
                // Add only the shortest corrective rotation after sampling the
                // authored motion, retaining the roll of the skull.
                if (weight > 0f)
                {
                    var aim = Quaternion.FromToRotation(axis.position - Eye.position, target - Eye.position);
                    head.rotation = Quaternion.Slerp(Quaternion.identity, aim, weight) * head.rotation;
                }
                var facing = Quaternion.LookRotation(axis.position-Eye.position, up.position-Eye.position);
                block.SetMatrix(WorldToEyes, Matrix4x4.TRS(Eye.position, facing, Vector3.one).inverse);
                block.SetFloat(Gaze, pallor);
                block.SetFloat(Blend, blend);
                skin.SetPropertyBlock(block);
            }

            public void Hide() => root.gameObject.SetActive(false);
        }
    }
}
