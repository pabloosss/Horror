using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.CorridorCue.Phase;

namespace Winda
{
    // CorridorCue owns all forward travel. The Legacy take is an in-place sprint.
    sealed class BellhopModel
    {
        const string Resource = "Runner/Bellhop";
        // Measured in Bellhop.fbx at bind. The frame of the door starts at 2.121 m.
        const float HeightScale = 2.14f / 1.90f;
        const float AnkleHeight = .11875f, HeadHeight = 1.66992f;
        readonly GameObject model;
        readonly Transform anchor, hall, spine, chest, neck, head;
        readonly AnimationClip run;
        readonly Transform[] joints;
        readonly LocalPose[] rest, transition;
        readonly Side left, right;
        public Transform LeftToe => left.toe;
        public Transform RightToe => right.toe;
        readonly float floorOffset;
        readonly Quaternion corridorRotation;
        bool reflected;

        static Transform Joint(Transform[] bones, string suffix)
        {
            foreach (var t in bones)
                if (t && t.name.EndsWith(suffix, System.StringComparison.Ordinal)) return t;
            return null;
        }

        static AnimationClip Clip()
        {
            bool Usable(AnimationClip candidate) => candidate && candidate.legacy && !candidate.empty &&
                !candidate.name.StartsWith("__preview__") && Mathf.Abs(candidate.length - 38f / 60f) < .05f;
            foreach (var clip in Resources.LoadAll<AnimationClip>(Resource))
                if (Usable(clip)) return clip;
            var model = Resources.Load<GameObject>(Resource);
            var player = model ? model.GetComponentInChildren<Animation>(true) : null;
            return player && Usable(player.clip) ? player.clip : null;
        }

        public static bool Ready()
        {
            var actor = Resources.Load<GameObject>(Resource);
            var skin = actor ? actor.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (!skin || !skin.sharedMesh || !Clip()) return false;
            var bones = skin.bones;
            var bind = skin.sharedMesh.bindposes;
            if (bones.Length != bind.Length) return false;
            foreach (string key in new[] { "Hips", "Spine", "Spine2", "Neck", "Head" })
                if (!Joint(bones, key)) return false;
            foreach (string side in new[] { "Left", "Right" })
            foreach (string key in new[] { "UpLeg", "Leg", "Foot", "ToeBase", "Arm", "ForeArm", "Hand", "HandMiddle1" })
                if (!Joint(bones, side + key)) return false;
            Vector3 Landmark(string name) =>
                bind[System.Array.IndexOf(bones, Joint(bones, name))].inverse.GetColumn(3);
            Vector3 feet = .5f * (Landmark("LeftFoot") + Landmark("RightFoot"));
            Vector3 toes = .5f * (Landmark("LeftToeBase") + Landmark("RightToeBase"));
            return Vector3.Cross(Landmark("Head") - feet, toes - feet).sqrMagnitude > 0f;
        }

        public BellhopModel(Transform parent, Material material)
        {
            hall = parent;
            run = Clip();
            anchor = new GameObject("Zmiennik na piętrze").transform;
            anchor.SetParent(parent, false);
            anchor.gameObject.SetActive(false);
            model = Object.Instantiate(Resources.Load<GameObject>(Resource), anchor, false);
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            foreach (var animation in model.GetComponentsInChildren<Animation>(true))
            {
                animation.playAutomatically = false;
                animation.enabled = false;
            }
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = true;
            joints = skin.bones;
            RestoreBind(skin);
            spine = Joint(joints, "Spine");
            chest = Joint(joints, "Spine2");
            neck = Joint(joints, "Neck");
            head = Joint(joints, "Head");
            left = new Side(joints, "Left");
            right = new Side(joints, "Right");

            // The very first running key already has a raised foot. Use only bind
            // landmarks for size, heading and sole height, never the active animation.
            Vector3 ankles = (left.foot.position + right.foot.position) * .5f;
            Vector3 toes = (left.toe.position + right.toe.position) * .5f;
            Vector3 forward = Vector3.ProjectOnPlane(toes - ankles, hall.up);
            float span = Vector3.Dot(head.position - ankles, hall.up);
            anchor.rotation = Quaternion.LookRotation(-hall.forward, hall.up) *
                Quaternion.Inverse(Quaternion.LookRotation(forward, hall.up)) * anchor.rotation;
            corridorRotation = anchor.localRotation;
            anchor.localScale = Vector3.one * ((HeadHeight - AnkleHeight) * HeightScale / span);
            floorOffset = AnkleHeight * HeightScale - hall.InverseTransformPoint(left.foot.position).y;
            left.MeasureToe(hall);
            right.MeasureToe(hall);
            rest = new LocalPose[joints.Length];
            transition = new LocalPose[joints.Length];
            Capture(rest);
        }

        void RestoreBind(SkinnedMeshRenderer skin)
        {
            // The bind matrices map mesh space to bone space. Composing with
            // the parent's matrix gives a local pose regardless of bone order.
            var bind = skin.sharedMesh.bindposes;
            for (int i = 0; i < joints.Length; i++)
            {
                Transform joint = joints[i];
                if (!joint) continue;
                int parent = System.Array.IndexOf(joints, joint.parent);
                Matrix4x4 toParent = parent >= 0 ? bind[parent] :
                    joint.parent.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                Matrix4x4 local = toParent * bind[i].inverse;
                joint.SetLocalPositionAndRotation(local.GetColumn(3), local.rotation);
                joint.localScale = local.lossyScale;
            }
        }

        readonly struct LocalPose
        {
            readonly Vector3 position, scale;
            readonly Quaternion rotation;

            public LocalPose(Transform t)
            {
                position = t.localPosition;
                rotation = t.localRotation;
                scale = t.localScale;
            }

            public void Apply(Transform t, float clipWeight)
            {
                if (clipWeight == 0f)
                {
                    t.SetLocalPositionAndRotation(position, rotation);
                    t.localScale = scale;
                    return;
                }
                t.SetLocalPositionAndRotation(Vector3.Lerp(position, t.localPosition, clipWeight),
                    Quaternion.Slerp(rotation, t.localRotation, clipWeight));
                t.localScale = Vector3.Lerp(scale, t.localScale, clipWeight);
            }
        }

        void Capture(LocalPose[] pose)
        {
            for (int i = 0; i < joints.Length; i++)
                if (joints[i]) pose[i] = new LocalPose(joints[i]);
        }

        void Apply(LocalPose[] pose, float clipWeight)
        {
            for (int i = 0; i < joints.Length; i++)
                if (joints[i]) pose[i].Apply(joints[i], clipWeight);
        }

        public void Begin(bool stalk)
        {
            reflected = false;
            anchor.localRotation = corridorRotation;
            MirrorActor.SetVisualLayer(model.transform, stalk ? CabinMirror.CabinOnly : 0);
            Apply(rest, 0f);
            anchor.gameObject.SetActive(true);
        }

        public void Hide() => anchor.gameObject.SetActive(false);

        // Called after Pose during the mirror-only finale. Keep the same bent
        // knees and sole correction at the new mark, facing the virtual camera.
        public void ReflectAt(Vector3 point, Vector3 viewer)
        {
            if (!reflected)
            {
                MirrorActor.SetVisualLayer(model.transform, CabinMirror.ReflectionOnly);
                reflected = true;
            }
            Vector3 look = Vector3.ProjectOnPlane(viewer - point, hall.up);
            float yaw = Vector3.SignedAngle(-hall.forward, look, hall.up);
            anchor.SetPositionAndRotation(point + hall.up * anchor.localPosition.y,
                Quaternion.AngleAxis(yaw, hall.up) * hall.rotation * corridorRotation);
        }

        public void Pose(CorridorCue cue)
        {
            if (reflected) anchor.localRotation = corridorRotation;
            anchor.localPosition = new Vector3(-.22f, floorOffset, cue.Depth);
            bool running = cue.State == Phase.Running;
            bool reaching = cue.State == Phase.Reach;
            float weight = running ? Mathf.SmoothStep(0f, 1f, cue.TimeInState / .145f) :
                reaching ? 1f - cue.Strike : 0f;
            if (weight < 1f)
            {
                Apply(rest, 0f);
                if (reaching) Lunge(cue.Elapsed);
                else Wait(cue, running ? 1f : cue.Windup);
                if (weight > 0f) Capture(transition);
            }
            if (weight > 0f)
            {
                run.SampleAnimation(model, Mathf.Repeat(cue.RunSeconds, run.length));
                if (weight < 1f) Apply(transition, weight);
            }

            // Keep the planted feet on the floor while bending the knees. Retain the
            // airborne part of the sprint and remove its measured 1 cm sole clearance.
            float lift = .011f * HeightScale;
            if (weight < 1f)
            {
                float sole = Mathf.Min(left.Sole(hall), right.Sole(hall));
                float release = Mathf.InverseLerp(reaching ? .8f : .4f, 1f, weight);
                lift = Mathf.SmoothStep(sole, lift, release);
            }
            anchor.localPosition -= Vector3.up * lift;
        }

        void Pitch(Transform joint, float degrees) =>
            joint.rotation = Quaternion.AngleAxis(degrees, hall.right) * joint.rotation;

        void Wait(CorridorCue cue, float windup)
        {
            bool stalk = cue.State == Phase.Stalking;
            float t = cue.Elapsed;
            float breath = Mathf.Sin(3.2f * t) + .23f * Mathf.Sin(5.3f * t);
            float sway = Mathf.Sin(1.95f * t);
            float crawl = stalk ? cue.Steps * .5f : 0f;
            float reach = stalk ? cue.Strike : 0f;
            float crouch = 4f + 1.8f * breath + 18f * windup + 5f * crawl + 7f * reach;
            left.Bend(this, crouch, -2f * crouch, crouch);
            right.Bend(this, crouch, -2f * crouch, crouch);

            float lean = 7f + 2.6f * breath + 17f * windup + 9f * crawl + 11f * reach;
            Pitch(spine, -.63f * lean);
            Pitch(chest, -.37f * lean);
            chest.rotation = Quaternion.AngleAxis(2.4f * sway + 4f * crawl, hall.forward) * chest.rotation;
            Pitch(neck, lean * .43f);
            Pitch(head, lean * .57f - 6f + 4f * windup + 3f * sway);
            float tilt = stalk ? 8f + 10f * cue.Steps : -9f;
            head.rotation = Quaternion.AngleAxis(tilt + 3f * breath - 15f * reach, hall.forward) * head.rotation;
            Pitch(left.arm, 5f * sway + 5f * crawl - 9f * windup);
            Pitch(right.arm, -6f * sway - 6f * windup);
            Pitch(left.elbow, 7f + 6f * breath + 19f * crawl);
            Pitch(right.elbow, 6f - 4f * breath + 14f * windup);
            if (reach > 0f) left.Reach(hall, 1f, reach, 0f);
        }

        void Lunge(float t)
        {
            // Catch the runner on the right foot. Fold under the lintel and
            // open the hands on either side of the player's line of sight.
            left.Bend(this, -24f, -12f, 12f);
            Pitch(left.toe, 24f);
            right.Bend(this, 41f, -48f, 10f); // Lift the toe over the 1 cm sill.
            Pitch(spine, -19f);
            Pitch(chest, -11f);
            Pitch(neck, 14f);
            Pitch(head, 19f);
            head.rotation = Quaternion.AngleAxis(-12f, hall.forward) * head.rotation;
            float claw = Mathf.Sin(17f * t) * .045f;
            left.Reach(hall, 1f, 1f, claw);
            right.Reach(hall, -1f, 1f, -claw);
        }

        sealed class Side
        {
            public readonly Transform foot, toe, arm, elbow;
            readonly Transform thigh, calf, hand, middle;
            Vector3 tip;

            public Side(Transform[] bones, string side)
            {
                thigh = Joint(bones, side + "UpLeg");
                calf = Joint(bones, side + "Leg");
                foot = Joint(bones, side + "Foot");
                toe = Joint(bones, side + "ToeBase");
                arm = Joint(bones, side + "Arm");
                elbow = Joint(bones, side + "ForeArm");
                hand = Joint(bones, side + "Hand");
                middle = Joint(bones, side + "HandMiddle1");
            }

            // Track the end of the shoe too, since the heel lifts on takeoff.
            public void MeasureToe(Transform hall) =>
                tip = toe.InverseTransformDirection((-.1f * hall.forward - .017f * hall.up) * HeightScale);

            public float Sole(Transform hall)
            {
                float ball = hall.InverseTransformPoint(toe.position).y - .0225f * HeightScale;
                float end = hall.InverseTransformPoint(toe.position + toe.TransformDirection(tip)).y;
                return Mathf.Min(ball, end);
            }

            public void Bend(BellhopModel actor, float hip, float knee, float ankle)
            {
                actor.Pitch(thigh, hip);
                actor.Pitch(calf, knee);
                actor.Pitch(foot, ankle);
            }

            public void Reach(Transform hall, float side, float weight, float claw)
            {
                void Aim(Transform joint, Transform child, float x, float y)
                {
                    Vector3 target = hall.TransformDirection(new Vector3(side * x, y, -1f));
                    var swing = Quaternion.FromToRotation(child.position - joint.position, target);
                    joint.rotation = Quaternion.Slerp(Quaternion.identity, swing, weight) * joint.rotation;
                }
                Aim(arm, elbow, .28f, -.23f + .12f * side);
                Aim(elbow, hand, -.15f, .29f + claw);
                Aim(hand, middle, -.20f, -.04f + claw);
            }
        }
    }
}
