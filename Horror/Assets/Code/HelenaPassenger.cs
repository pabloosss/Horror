using UnityEngine;
using UnityEngine.Rendering;
using Door = Winda.LiftMotion.Phase;
using Phase = Winda.HelenaCue.Phase;
using Object = UnityEngine.Object;

namespace Winda
{
    // A single walking guest is visible to both cameras.
    sealed class HelenaPassenger
    {
        const string Human = "Helena/Helena";
        static readonly Vector3 Mark = new Vector3(-.37f, 0, .02f);
        readonly CabinMirror mirror;
        readonly Figure real;
        readonly AnimationClip boarding, idle, exit;
        readonly Material material;
        readonly AudioClip heel;
        readonly AudioSource sound;
        readonly ContactShadow shadow;
        Phase previous;
        Door doors;
        bool requesting;
        float askedAt, movingAt;
        int contacts;
        bool presented;
        // The passenger page of the menu: next to the panel, turned towards the player.
        static readonly Vector3 Stage = new Vector3(.84f, 0f, .18f);
        const float StageTurn = 116f;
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
            return Figure.Valid(Human) && Resources.Load<Shader>("Helena/Odbicie") &&
                Resources.Load<Shader>("Monsters/Kontakt") && Resources.Load<AudioClip>("Audio/heel") &&
                Clip(Human, "Wejscie", HelenaCue.BoardingSeconds) && Clip(Human, "Postoj", 6f) &&
                Clip(Human, "Wyjscie", HelenaCue.ExitSeconds + 1f);
        }

        public HelenaPassenger(Transform cabin, CabinMirror mirror)
        {
            this.mirror = mirror;
            material = new Material(Resources.Load<Shader>("Helena/Odbicie"));
            real = new Figure(cabin, material);
            boarding = Clip(Human, "Wejscie", HelenaCue.BoardingSeconds);
            idle = Clip(Human, "Postoj", 6f);
            exit = Clip(Human, "Wyjscie", HelenaCue.ExitSeconds + 1f);
            shadow = new ContactShadow(cabin);
            heel = Resources.Load<AudioClip>("Audio/heel");
            sound = new GameObject("Helena — obcasy").AddComponent<AudioSource>();
            sound.transform.SetParent(cabin, false);
            sound.playOnAwake = false;
            sound.spatialBlend = .89f;
            sound.minDistance = 1.2f;
            sound.maxDistance = 6f;
            sound.dopplerLevel = 0f;
        }

        static float Ramp(float a, float b, float t) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));

        static float Pulse(float t, float begin, float peak, float relax, float end) =>
            Ramp(begin, peak, t) * (1f - Ramp(relax, end, t));

        public void Pose(HelenaCue cue, LiftMotion ride, NightShift shift)
        {
            Phase phase = cue.State;
            bool changed = previous != phase;
            if (changed && phase != Phase.Farewell) contacts = 0;
            previous = phase;
            bool riding = phase == Phase.Riding;
            bool leaving = phase == Phase.Exiting || phase == Phase.Farewell;
            float t = phase == Phase.Farewell ? HelenaCue.ExitSeconds + cue.Time :
                phase == Phase.Reserved ? 0f : cue.Time;
            var clip = leaving ? exit : riding ? idle : boarding;
            real.Sample(clip, riding ? Mathf.Repeat(t, clip.length) : Mathf.Min(t, clip.length));
            if (riding)
            {
                Ride(ride, t, shift.Line, changed, shift.Requesting);
                if (presented) real.Gesture(mirror.Viewer.transform.position, .78f + .12f * Mathf.Sin(.43f * t), 0f, 0f);
            }
            else if (leaving && t < .52f)
            {
                float thanks = Pulse(t, 0f, .16f, .21f, .52f);
                real.Gesture(mirror.Viewer.transform.position, .16f * thanks,
                    (6f + shift.Line % 3) * thanks, 1.4f * thanks);
            }
            shadow.Track(real.Left, real.Right, 0, Vector3.zero);
            if (phase == Phase.Boarding || leaving) StepSound(t, leaving, 10);
        }

        void Ride(LiftMotion ride, float time, int line, bool boarded, bool asking)
        {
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

        // On the passenger page of the menu she stands where the others do and looks at the player.
        public void Present()
        {
            presented = true;
            real.Place(Stage, StageTurn);
        }

        public void Hide()
        {
            if (presented) real.Place(Mark, 0f);
            presented = false;
            real.Hide();
            shadow.Hide();
            sound.Stop();
            previous = Phase.Quiet;
            contacts = 0;
        }

        public void Dispose()
        {
            shadow.Dispose();
            Object.Destroy(material);
        }

#if UNITY_EDITOR
        // Runs from the preview scene. Detect dropped clips, wrong orientation
        // and a lost eye hierarchy even if a model still opens in the Inspector.
        public static void Check(Transform stage, Material material)
        {
            if (!Ready()) throw new System.InvalidOperationException("Sprawdź model i trzy klipy Heleny.");
            var guest = new Figure(stage, material);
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
            guest.Hide();
        }
#endif

        sealed class Figure
        {
            readonly Transform root, axis, up, chest, neck, head;
            readonly GameObject model;
            public readonly Transform Eye, Left, Right;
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
                                                "Chest", "Neck", "Head", "EyeCentre", "EyeAxis", "EyeUp" })
                    if (!Joint(obj, mark)) return false;
                return true;
            }

            public Figure(Transform cabin, Material material)
            {
                root = new GameObject("Helena").transform;
                root.localPosition = Mark;
                root.SetParent(cabin, false);
                Hide();
                model = Object.Instantiate(Resources.Load<GameObject>(Human), root, false);
                foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                {
                    animation.playAutomatically = false;
                    animation.enabled = false;
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                MirrorActor.SetVisualLayer(model.transform, 0);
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
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                skin.sharedMaterial = material;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.updateWhenOffscreen = true;
                var block = new MaterialPropertyBlock();
                block.SetTexture("_MainTex", Resources.Load<Texture2D>(Human + "_Kolor"));
                skin.SetPropertyBlock(block);
            }

            public void Sample(AnimationClip clip, float seconds)
            {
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

            public void Place(Vector3 mark, float turn)
            {
                root.localPosition = mark;
                root.localRotation = Quaternion.Euler(0f, turn, 0f);
            }

            public void Hide() => root.gameObject.SetActive(false);
        }
    }
}
