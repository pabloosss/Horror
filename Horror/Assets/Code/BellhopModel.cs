using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // FBX motion is in place. The corridor cue owns travel, not the animation root.
    sealed class BellhopModel
    {
        const string Resource = "Runner/Bellhop";
        readonly GameObject model;
        readonly Transform anchor, head;
        readonly Quaternion headRest;
        readonly AnimationClip run;
        readonly Transform[] joints;
        readonly Vector3[] positions;
        readonly Quaternion[] rotations;

        static Transform Joint(GameObject actor, string suffix)
        {
            foreach (var t in actor.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(suffix, System.StringComparison.Ordinal)) return t;
            return null;
        }

        static AnimationClip Clip()
        {
            bool Usable(AnimationClip candidate) => candidate && candidate.legacy &&
                !candidate.name.StartsWith("__preview__") && Mathf.Abs(candidate.length - 38f / 60f) < .05f;
            foreach (var clip in Resources.LoadAll<AnimationClip>(Resource))
                if (Usable(clip)) return clip;
            var model = Resources.Load<GameObject>(Resource);
            var player = model ? model.GetComponentInChildren<Animation>(true) : null;
            return player && Usable(player.clip) ? player.clip : null;
        }

        public static bool Ready()
        {
            GameObject actor = Resources.Load<GameObject>(Resource);
            return actor && actor.GetComponentInChildren<SkinnedMeshRenderer>(true) &&
                Joint(actor, "Head") && Joint(actor, "LeftFoot") && Joint(actor, "RightFoot") && Clip();
        }

        public BellhopModel(Transform parent, Material material)
        {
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
            head = Joint(model, "Head");
            Vector3 left = Joint(model, "LeftFoot").position;
            Vector3 right = Joint(model, "RightFoot").position;
            // Measured ankle separation, independent of the importer's FBX unit conversion.
            anchor.localScale = Vector3.one * (.296875f / Vector3.Distance(left, right));
            Vector3 facing = Vector3.Cross(right - left, parent.up);
            anchor.rotation = Quaternion.LookRotation(-parent.forward, parent.up) *
                Quaternion.Inverse(Quaternion.LookRotation(facing, parent.up)) * anchor.rotation;
            headRest = head.localRotation;
            joints = model.GetComponentsInChildren<Transform>(true);
            positions = new Vector3[joints.Length];
            rotations = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; ++i)
            {
                positions[i] = joints[i].localPosition;
                rotations[i] = joints[i].localRotation;
            }
        }

        public void Begin(bool stalk)
        {
            // The fourth-floor creature has no reflection.
            MirrorActor.SetVisualLayer(model.transform, stalk ? CabinMirror.CabinOnly : 0);
            for (int i = 0; i < joints.Length; ++i)
                joints[i].SetLocalPositionAndRotation(positions[i], rotations[i]);
            anchor.gameObject.SetActive(true);
        }

        public void Hide() => anchor.gameObject.SetActive(false);

        public void Pose(CorridorCue cue)
        {
            anchor.localPosition = new Vector3(-.22f, 0f, cue.Depth);
            if (cue.State == CorridorCue.Phase.Running || cue.State == CorridorCue.Phase.Reach)
            {
                run.SampleAnimation(model, Mathf.Repeat(cue.RunSeconds, run.length));
                return;
            }
            float tilt = cue.State == CorridorCue.Phase.Stalking ? 5f + cue.Steps * 10f : -7f;
            head.localRotation = headRest;
            head.rotation = Quaternion.AngleAxis(tilt * Mathf.SmoothStep(0f, 1f, cue.TimeInState / .8f),
                anchor.parent.forward) * head.rotation;
        }
    }
}
