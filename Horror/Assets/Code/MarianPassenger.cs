using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.BusinessCue.Phase;
using Object = UnityEngine.Object;

namespace Winda
{
    // One clock and one set of footsteps. A normal trip needs only the real
    // passenger on layer 0. For a negative, split the two views for the full trip.
    sealed class MarianPassenger
    {
        const string Human = "Marian/Marian", Negative = "Marian/Negatyw";
        const string ShaderPath = "Helena/Odbicie";
        readonly CabinMirror mirror;
        readonly Material material;
        readonly Figure real, image;
        readonly PassengerVoice voice;
        readonly AudioSource steps;
        readonly AudioClip heel;
        readonly ContactShadow shadow;
        Phase previous;
        int contacts;
        bool split, requesting;
        float askedAt;

        public static bool Ready() =>
            Figure.Valid(Human) && Figure.Valid(Negative) && Resources.Load<Shader>(ShaderPath) &&
            Resources.Load<Shader>("Monsters/Kontakt") && Resources.Load<AudioClip>("Audio/heel");

        public MarianPassenger(Transform cabin, CabinMirror mirror)
        {
            this.mirror = mirror;
            // Keep the passenger shader's default, fully opaque texture settings.
            material = new Material(Resources.Load<Shader>(ShaderPath));
            real = new Figure(cabin, Human, material);
            image = new Figure(cabin, Negative, material);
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
            image.Hide();
            shadow.Hide();
            voice.Stop();
            steps.Stop();
            previous = Phase.Quiet;
            requesting = split = false;
            contacts = 0;
        }

        public void Dispose()
        {
            voice.Stop();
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
            if (previous == Phase.Quiet)
            {
                split = shift.Variant == TestEvent.Negative;
                real.SetLayer(split ? CabinMirror.CabinOnly : 0);
            }
            if (previous != phase) contacts = 0;
            if (phase == Phase.Riding && previous != phase) askedAt = float.NegativeInfinity;
            if (shift.Requesting && !requesting) askedAt = t;
            requesting = shift.Requesting;
            // Let the glance finish even when the operator immediately presses a button.
            float ask = t - askedAt;
            float turn = phase == Phase.Riding ? Mathf.SmoothStep(0f, .68f, ask / .36f) *
                (1f - Mathf.SmoothStep(0f, 1f, (ask - .85f) / .64f)) : 0f;
            var target = mirror.Viewer.transform.position;
            real.Sample(phase, t, shift.ExitBlend, target, turn);
            if (split) image.Sample(phase, t, shift.ExitBlend, target, turn);
            if (cue.Crossing)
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
            voice.Tick(cue, shift, TestEvent.None);
            shadow.Track(real.Left, real.Right, 0, Vector3.zero);
            previous = phase;
        }

        sealed class Figure
        {
            readonly GameObject model;
            readonly AnimationClip enter, idle, exit;
            readonly Transform eyes, axis, neck;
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
                        clip.name.Contains(name) && Mathf.Abs(clip.length - duration) < .035f) return clip;
                return null;
            }

            public static bool Valid(string path)
            {
                var source = Resources.Load<GameObject>(path);
                if (!source || !Resources.Load<Texture2D>(path + "_Kolor")) return false;
                var skin = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (!skin || !skin.sharedMesh || skin.bones.Length < 20) return false;
                foreach (string mark in new[] { "Sole", "Forward", "Vertical", "LeftFoot", "RightFoot",
                                               "Head", "Neck", "EyeCentre", "EyeAxis" })
                    if (!Joint(source, mark)) return false;
                var clips = Resources.LoadAll<AnimationClip>(path);
                return Clip(clips, "Wejscie", NightShift.MarianDuration) && Clip(clips, "Postoj", 6f) &&
                       Clip(clips, "Wyjscie", NightShift.MarianDuration);
            }

            public Figure(Transform cabin, string path, Material material)
            {
                model = Object.Instantiate(Resources.Load<GameObject>(path), cabin, false);
                model.name = path == Human ? "Marian" : "Negatyw Mariana";
                foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                {
                    animation.playAutomatically = false;
                    animation.enabled = false;
                }
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                SetLayer(path == Human ? 0 : CabinMirror.ReflectionOnly);
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
                skin.sharedMaterial = material;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.updateWhenOffscreen = true;
                var block = new MaterialPropertyBlock();
                block.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "_Kolor"));
                skin.SetPropertyBlock(block);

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
                neck = Joint(model, "Neck");
                eyes = Joint(model, "EyeCentre");
                axis = Joint(model, "EyeAxis");
                var clips = Resources.LoadAll<AnimationClip>(path);
                enter = Clip(clips, "Wejscie", NightShift.MarianDuration);
                idle = Clip(clips, "Postoj", 6f);
                exit = Clip(clips, "Wyjscie", NightShift.MarianDuration);
                exit.SampleAnimation(model, 0f);
                joints = model.GetComponentsInChildren<Transform>(true);
                rest = new Vector3[joints.Length];
                rotations = new Quaternion[joints.Length];
                for (int i = 0; i < joints.Length; ++i)
                {
                    rest[i] = joints[i].localPosition;
                    rotations[i] = joints[i].localRotation;
                }
                Hide();
            }

            public void SetLayer(int layer) => MirrorActor.SetVisualLayer(model.transform, layer);
            public void Hide() => model.SetActive(false);
#if UNITY_EDITOR
            public int Layer => model.GetComponentInChildren<SkinnedMeshRenderer>(true).gameObject.layer;
#endif

            public void Sample(Phase phase, float t, float settle, Vector3 target, float turn)
            {
                if (!model.activeSelf) model.SetActive(true);
                if (phase != Phase.Riding)
                {
                    var walk = phase == Phase.Exiting ? exit : enter;
                    walk.SampleAnimation(model, Mathf.Min(t, walk.length));
                    return;
                }
                idle.SampleAnimation(model, Mathf.Repeat(t, idle.length));
                if (turn > 0f)
                {
                    var aim = Quaternion.FromToRotation(axis.position - eyes.position, target - eyes.position);
                    neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .4f * turn) * neck.rotation;
                    Head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .6f * turn) * Head.rotation;
                }
                // The door can open in the middle of any idle gesture. Ease
                // back to the exact exit pose only at the requested landing.
                if (settle <= 0f) return;
                for (int i = 0; i < joints.Length; ++i)
                {
                    var joint = joints[i];
                    joint.localPosition = Vector3.Lerp(joint.localPosition, rest[i], settle);
                    joint.localRotation = Quaternion.Slerp(joint.localRotation, rotations[i], settle);
                }
            }
        }

#if UNITY_EDITOR
        public static void Check(Transform stage, Material material)
        {
            if (!Ready()) throw new System.InvalidOperationException("Sprawdź modele, tekstury i klipy Mariana.");
            var guest = new Figure(stage, Human, material);
            var echo = new Figure(stage, Negative, material);
            if (guest.Layer != 0 || echo.Layer != CabinMirror.ReflectionOnly)
                throw new System.InvalidOperationException("Sprawdź widoczność Mariana w zwykłym kursie.");
            guest.SetLayer(CabinMirror.CabinOnly);
            if (guest.Layer != CabinMirror.CabinOnly || echo.Layer != CabinMirror.ReflectionOnly)
                throw new System.InvalidOperationException("Sprawdź rozdzielenie kabiny i odbicia Mariana.");
            Vector3 Sample(Phase phase, float t, float settle = 0f)
            {
                guest.Sample(phase, t, settle, Vector3.zero, 0f);
                echo.Sample(phase, t, settle, Vector3.zero, 0f);
                if (Vector3.Distance(guest.Left.position, echo.Left.position) > .003f ||
                    Vector3.Distance(guest.Right.position, echo.Right.position) > .003f ||
                    Vector3.Distance(guest.Head.position, echo.Head.position) > .003f)
                    throw new System.InvalidOperationException("Odbicie Mariana gubi synchronizację.");
                return stage.InverseTransformPoint(guest.Head.position);
            }
            var hall = Sample(Phase.Boarding, 0f);
            var mark = Sample(Phase.Boarding, NightShift.MarianDuration);
            var still = Sample(Phase.Riding, 0f);
            var ready = Sample(Phase.Riding, 4.5f, 1f);
            var start = Sample(Phase.Exiting, 0f);
            var end = Sample(Phase.Exiting, NightShift.MarianDuration);
            if (hall.z < 2f || Mathf.Abs(mark.x - .80f) > .15f || Mathf.Abs(mark.z - .19f) > .25f ||
                Vector3.Distance(mark, still) > .02f || Vector3.Distance(ready, start) > .01f || end.z < 1.75f)
                throw new System.InvalidOperationException("Sprawdź trasę Mariana i przejścia między klipami.");
            guest.Hide();
            echo.Hide();
        }
#endif
    }
}
