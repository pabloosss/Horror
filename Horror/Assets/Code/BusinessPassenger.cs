using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // Pose after the operator and the encounter, before CabinMirror renders its camera.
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

        const string Resource = "Guests/Biznesmen";
        readonly WatchGesture gesture = new WatchGesture();
        PassengerRig cabin, reflection;
        float wait;
        bool preview;

        public bool Ready()
        {
            if (!mirror || !mirror.Ready() || !encounter || !suit || !suit.mainTexture ||
                !transform.parent || !mirror.transform.IsChildOf(transform.parent) ||
                mirror.Viewer.transform.parent != transform.parent || encounter.transform.parent != transform.parent) return false;
            var model = Resources.Load<GameObject>(Resource);
            return model && PassengerRig.Valid(model);
        }

        static float Seconds(Vector2 range) => Random.Range(Mathf.Max(.1f, range.x),
            Mathf.Max(.1f, Mathf.Max(range.x, range.y)));

        void Awake()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź model, szkielet i materiał biznesmena oraz lustro.", this);
                enabled = false;
                return;
            }
            var source = Resources.Load<GameObject>(Resource);
            cabin = Create(source, "Pasażer", CabinMirror.CabinOnly);
            reflection = Create(source, "Odbicie", CabinMirror.ReflectionOnly);
            wait = Seconds(firstDelay);
        }

        PassengerRig Create(GameObject source, string label, int layer)
        {
            var model = Instantiate(source, transform, false);
            model.name = label;
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            MirrorActor.SetVisualLayer(model.transform, layer);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            skin.sharedMaterial = suit;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = true;
            return new PassengerRig(transform, model);
        }

        void OnEnable() => SetVisible(true);
        void OnDisable() => SetVisible(false);

        void SetVisible(bool visible)
        {
            cabin?.SetVisible(visible);
            reflection?.SetVisible(visible);
            preview = false;
        }

        void Update() => preview = Input.GetKeyDown(KeyCode.T);

        void LateUpdate()
        {
            bool busy = encounter.ReservesMirror || (corridor && corridor.Active);
            float dt = Time.deltaTime;
            if (!gesture.Playing && !busy)
            {
                wait -= dt;
                if (preview || wait <= 0f)
                {
                    gesture.Start(Seconds(hold));
                    wait = Seconds(interval);
                }
            }
            gesture.Tick(dt, busy);
            // No second physics body. Only the neck and head get a different target.
            cabin.Pose(gesture.Arm, -9f * gesture.Glance, Mathf.Lerp(4f, 41f, gesture.Glance));
            reflection.LookAtViewer(gesture.Arm, gesture.Stare, mirror.VirtualEye);
        }
    }

    // Work in the passenger's frame, not in FBX bone axes. Cache both local poses once.
    sealed class PassengerRig
    {
        readonly Transform root, model, neck, head, upper, lower, hand;
        readonly Quaternion neckBind, headBind;
        readonly ArmPose idle, watch;
        static readonly string[] Required = {
            "Neck", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftMiddleProximal",
            "RightUpperArm", "RightLowerArm", "RightHand", "RightMiddleProximal"
        };

        static Dictionary<string, Transform> Bones(GameObject actor)
        {
            var result = new Dictionary<string, Transform>();
            foreach (var joint in actor.GetComponentsInChildren<Transform>(true))
                result[joint.name] = joint;
            return result;
        }

        public static bool Valid(GameObject actor)
        {
            var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh) return false;
            var bones = Bones(actor);
            var weighted = skin.bones;
            foreach (string key in Required)
                if (!bones.TryGetValue(key, out var joint) || System.Array.IndexOf(weighted, joint) < 0)
                    return false;
            return Vector3.Distance(bones["LeftUpperArm"].position, bones["LeftLowerArm"].position) > .00001f;
        }

        public PassengerRig(Transform parent, GameObject actor)
        {
            root = parent;
            model = actor.transform;
            var bones = Bones(actor);
            neck = bones["Neck"];
            head = bones["Head"];
            upper = bones["LeftUpperArm"];
            lower = bones["LeftLowerArm"];
            hand = bones["LeftHand"];
            Transform middle = bones["LeftMiddleProximal"];
            Transform right = bones["RightUpperArm"];
            Transform elbow = bones["RightLowerArm"];
            Transform palm = bones["RightHand"];

            // The FBX is 1.75 m tall, with the origin between the soles.
            model.localPosition = Vector3.zero;
            model.localScale *= .220966f / Vector3.Distance(upper.position, lower.position);
            Vector3 forward = Vector3.Cross(right.position - upper.position, root.up);
            model.rotation = root.rotation * Quaternion.Inverse(Quaternion.LookRotation(forward, root.up)) * model.rotation;
            neckBind = Quaternion.Inverse(root.rotation) * neck.rotation;
            headBind = Quaternion.Inverse(root.rotation) * head.rotation;
            RelaxFingers(bones);

            Aim(right, elbow, new Vector3(.35f, -1f, -.04f), 10f);
            Aim(elbow, palm, new Vector3(.10f, -1f, .27f));
            Aim(palm, bones["RightMiddleProximal"], new Vector3(-.04f, -1f, .25f));

            var bind = new ArmPose(this);
            Aim(upper, lower, new Vector3(-.35f, -1f, -.04f), -10f);
            Aim(lower, hand, new Vector3(-.10f, -1f, .27f));
            Aim(hand, middle, new Vector3(.04f, -1f, .25f));
            idle = new ArmPose(this);

            ApplyArm(bind, bind, 0f);
            Aim(upper, lower, new Vector3(-.31f, -.22f, .92f), 8f);
            Aim(lower, hand, new Vector3(.80f, .42f, .59f), -50f);
            Aim(hand, middle, new Vector3(.91f, .15f, .40f), 5f);
            watch = new ArmPose(this);
            Pose(0f, 0f, 4f);
        }

        void RelaxFingers(Dictionary<string, Transform> joints)
        {
            // Compute curl axes in the original T pose before moving the parent joints.
            foreach (string side in new[] { "Left", "Right" })
            foreach (string finger in new[] { "Index", "Middle", "Ring", "Little" })
            foreach (string segment in new[] { "Distal", "Intermediate", "Proximal" })
            {
                if (!joints.TryGetValue(side + finger + segment, out var joint)) continue;
                float curl = segment == "Proximal" ? 21f : 26f;
                joint.rotation = Quaternion.AngleAxis(side == "Left" ? curl : -curl, root.forward) * joint.rotation;
            }
        }

        void Aim(Transform joint, Transform child, Vector3 target, float twist = 0f)
        {
            Vector3 axis = root.TransformDirection(target.normalized);
            Quaternion swing = Quaternion.FromToRotation(child.position - joint.position, axis);
            joint.rotation = Quaternion.AngleAxis(twist, axis) * swing * joint.rotation;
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

        void ApplyArm(ArmPose from, ArmPose to, float weight)
        {
            upper.localRotation = Quaternion.Slerp(from.upper, to.upper, weight);
            lower.localRotation = Quaternion.Slerp(from.lower, to.lower, weight);
            hand.localRotation = Quaternion.Slerp(from.hand, to.hand, weight);
        }

        public void SetVisible(bool visible) => model.gameObject.SetActive(visible);

        public void Pose(float arm, float yaw, float pitch)
        {
            ApplyArm(idle, watch, arm);
            neck.rotation = root.rotation * Quaternion.Euler(pitch * .35f, yaw * .37f, 0f) * neckBind;
            head.rotation = root.rotation * Quaternion.Euler(pitch, yaw, 0f) * headBind;
        }

        public void LookAtViewer(float arm, float stare, Vector3 virtualEye)
        {
            // Aim through the glass at the mirror image of the lens, not at the real lens.
            Vector3 delta = root.InverseTransformDirection(virtualEye - neck.position) - Vector3.up * .19f;
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg;
            Pose(arm, stare * Mathf.Clamp(yaw, -78f, 78f), Mathf.Lerp(4f, pitch, stare));
        }
    }
}
