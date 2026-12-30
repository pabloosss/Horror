using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // One instance for both cameras. Use the actual imported joint axes, even
    // when the FBX importer changed units or moved a rotation to a parent.
    internal sealed partial class SpiderRig
    {
        const string Path = "Monsters/Pajeczak";
        readonly Transform root;
        readonly SkinnedMeshRenderer skin;
        readonly Material skinMaterial;
        readonly Transform[] bones = new Transform[Count];
        readonly Quaternion[] bind = new Quaternion[Count];
        readonly Quaternion[] previous = new Quaternion[Count];
        readonly Quaternion[] displayed = new Quaternion[Count];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int Skull = Shader.PropertyToID("_Skull");
        static readonly int Across = Shader.PropertyToID("_Across");
        static readonly int Forehead = Shader.PropertyToID("_Forehead");
        static readonly int Face = Shader.PropertyToID("_Face");
        static readonly int Jaw = Shader.PropertyToID("_Jaw");
        static readonly int Eyes = Shader.PropertyToID("_EyeResponse");

        static readonly int Opacity = Shader.PropertyToID("_Opacity");
        static readonly int HandsOnly = Shader.PropertyToID("_HandsOnly");
        static readonly int WristL = Shader.PropertyToID("_WristL");
        static readonly int WristR = Shader.PropertyToID("_WristR");
        float opacity = 1f;
        bool handsOnly;
        public void SetOpacity(float value) => opacity = Mathf.Clamp01(value);
        public void SetHandsOnly(bool value) => handsOnly = value;

        public bool Ready { get; private set; }
        public Vector3 Head => bones[5].position;
        public Vector3 LeftHand => bones[Left+3].position;
        public Vector3 RightHand => bones[Right+3].position;
        public Transform LeftAnkle => bones[Left+21];
        public Transform RightAnkle => bones[Right+21];
        public Vector3 LeftFoot => bones[Left+21].position;
        public Vector3 RightFoot => bones[Right+21].position;

        static readonly string[] Torso = { "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head" };
        static readonly string[] Limbs = {
            "Shoulder", "UpperArm", "LowerArm", "Hand",
            "IndexProximal", "IndexIntermediate", "IndexDistal",
            "MiddleProximal", "MiddleIntermediate", "MiddleDistal",
            "RingProximal", "RingIntermediate", "RingDistal",
            "LittleProximal", "LittleIntermediate", "LittleDistal",
            "ThumbProximal", "ThumbIntermediate", "ThumbDistal",
            "UpperLeg", "LowerLeg", "Foot", "Toes"
        };

        public SpiderRig(Transform parent)
        {
            var prefab = Resources.Load<GameObject>(Path);
            var shader = Resources.Load<Shader>("Monsters/PajeczakSkora");
            var color = Resources.Load<Texture2D>(Path+"_Kolor");
            if (!prefab || !shader || !color)
            {
                Debug.LogError("Sprawdź model, skórę i teksturę Pająka w Resources/Monsters.");
                return;
            }
            root = new GameObject("Pająk — Naśladowca").transform;
            root.SetParent(parent,false);
            root.gameObject.SetActive(false);
            var model = Object.Instantiate(prefab,root,false);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh) { Debug.LogError("Brak siatki Pająka."); return; }
            var found = new Dictionary<string,Transform>();
            foreach (var part in model.GetComponentsInChildren<Transform>(true)) found[part.name] = part;
            for (int i = 0; i < Count; ++i)
            {
                string name = i < Left ? Torso[i] : i < Right ? "Left"+Limbs[i-Left] : "Right"+Limbs[i-Right];
                if (!found.TryGetValue(name,out bones[i]))
                {
                    Debug.LogError("Brak kości Pająka " + name);
                    return;
                }
            }
            var up = bones[3].position - bones[0].position;
            var across = bones[Right+1].position - bones[Left+1].position;
            var facing = Quaternion.LookRotation(Vector3.Cross(across,up),up);
            model.transform.rotation = root.rotation * Quaternion.Inverse(facing) * model.transform.rotation;
            model.transform.localScale *= .4242f / up.magnitude;
            // Measured ankle centre at 119 mm above the contact plane. Keep
            // the FBX back appendages on their original chest and spine groups.
            model.transform.position += root.TransformPoint(new Vector3(0,1.0196f,0)) - bones[0].position;
            for (int i = 0; i < Count; ++i)
            {
                rest[i] = root.InverseTransformPoint(bones[i].position);
                bind[i] = Quaternion.Inverse(root.rotation) * bones[i].rotation;
            }
            skinMaterial = new Material(shader) { name = "Pająk — skóra", mainTexture = color };
            skin.sharedMaterial = skinMaterial;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = false;
            var bounds = skin.localBounds;
            var space = skin.rootBone ? skin.rootBone : skin.transform;
            bounds.Expand(space.InverseTransformVector(root.up * 2.2f).magnitude);
            skin.localBounds = bounds;
            Ready = true;
        }

        SpiderMove last;
        float start, clock, oldJaw, displayedJaw;
        Vector3 oldHips, displayedHips;
        bool shown, held;
        float lastIntensity;

        public void Sample(in SpiderPose pose)
        {
            if (!Ready) return;
            root.SetPositionAndRotation(pose.Position, pose.Rotation);
            if (skin.gameObject.layer != pose.Layer) skin.gameObject.layer = pose.Layer;
            if (shown && last != pose.Move)
            {
                start = pose.Time;
                oldHips = displayedHips;
                oldJaw = displayedJaw;
                System.Array.Copy(displayed, previous, Count);
            }
            if (!shown || pose.Time < clock && last == pose.Move) start = float.NegativeInfinity;
            clock = pose.Time;
            // A held pose still follows its parent and fades in/out. Once
            // settled, its bones and skin remain in the same local pose.
            bool fixedPose = pose.Move == SpiderMove.Freeze || pose.Move == SpiderMove.Dead;
            bool reuse = fixedPose && shown && held && last == pose.Move &&
                pose.Intensity == lastIntensity && pose.LeftReach == 0f && pose.RightReach == 0f;
            if (!reuse) Solve(pose);
            float blend = Ease(0, pose.Move == SpiderMove.Freeze ? .045f : .155f, pose.Time - start);
            held = fixedPose && blend >= 1f && pose.LeftReach == 0f && pose.RightReach == 0f;
            last = pose.Move;
            lastIntensity = pose.Intensity;
            if (!reuse)
            {
                displayedHips = Vector3.Lerp(oldHips, hips, blend);
                displayedJaw = Mathf.Lerp(oldJaw, jaw, blend);
                bones[0].position = root.TransformPoint(displayedHips);
                for (int i = 0; i < Count; ++i)
                {
                    displayed[i] = blend >= 1f ? turn[i] : Quaternion.Slerp(previous[i],turn[i],blend);
                    bones[i].rotation = pose.Rotation * displayed[i] * bind[i];
                }
            }

            Quaternion face = pose.Rotation * displayed[5];
            var head = Head;
            block.SetVector(Skull,head);
            block.SetVector(Across,face * Vector3.right);
            block.SetVector(Forehead,face * Vector3.up);
            block.SetVector(Face,face * Vector3.forward);
            // The dark eyes follow a target within the orbit. Reflections
            // use the same head-space direction as the primary camera.
            Vector3 gaze = fixedPose ? Vector3.zero : Quaternion.Inverse(face) * (pose.Gaze-head).normalized;
            block.SetVector(Eyes,new Vector4(gaze.x,gaze.y,fixedPose ? 0f : Mathf.Clamp01(pose.Tension),
                pose.Move == SpiderMove.Dead ? 0f : 1f));
            block.SetFloat(Jaw,displayedJaw);
            block.SetFloat(Opacity,opacity);
            block.SetFloat(HandsOnly,handsOnly ? 1f : 0f);
            if (handsOnly)
            {
                block.SetVector(WristL,LeftHand);
                block.SetVector(WristR,RightHand);
            }
            skin.SetPropertyBlock(block);
            if (!shown) root.gameObject.SetActive(true);
            shown = true;
        }

        public void Hide()
        {
            if (shown && root) root.gameObject.SetActive(false);
            shown = false;
        }

#if UNITY_EDITOR
        // MotionProbe passes a temporary preview stage. Exercise the real
        // imported rig and every move before testing the scene in Play.
        public static void Check(Transform stage)
        {
            var actor = new SpiderRig(stage);
            try
            {
                if (!actor.Ready) throw new System.InvalidOperationException("Brak szkieletu Pająka.");
                var pose = new SpiderPose { Rotation = stage.rotation, Gaze = stage.TransformPoint(0f,1.56f,4f) };
                foreach (SpiderMove move in System.Enum.GetValues(typeof(SpiderMove)))
                {
                    actor.Hide();
                    pose.Move = move;
                    for (int i = 0; i <= 24; ++i)
                    {
                        pose.Progress = i/24f;
                        pose.Time = pose.Progress*2f;
                        pose.Distance = pose.Progress*2f*Stride(move);
                        pose.Position = stage.TransformPoint(0f,0f,pose.Distance);
                        actor.Sample(pose);
                        foreach (var joint in actor.bones)
                            if (!((joint.position-pose.Position).sqrMagnitude < 6.25f))
                                throw new System.InvalidOperationException($"Pająk, {move}, sprawdź {joint.name}.");
                    }
                }
                // During double support the planted foot remains at its contact.
                foreach (SpiderMove move in new[] { SpiderMove.Walk, SpiderMove.Sprint, SpiderMove.Crawl,
                    SpiderMove.Climb, SpiderMove.Scuttle, SpiderMove.Belly, SpiderMove.Ceiling })
                {
                    actor.Hide();
                    pose.Move = move;
                    pose.Time = pose.Distance = pose.Progress = 0f;
                    pose.Position = stage.position;
                    actor.Sample(pose);
                    var foot = actor.LeftFoot;
                    var palm = actor.RightHand;
                    pose.Distance = Stride(move)*.56f;
                    pose.Time = .2f;
                    pose.Position = stage.position + stage.forward*pose.Distance;
                    actor.Sample(pose);
                    if (Crawling(move) && Vector3.Distance(actor.RightHand,palm) > .008f)
                        throw new System.InvalidOperationException($"Pająk, {move}, prawa dłoń traci kontakt.");
                    if (Vector3.Distance(actor.LeftFoot,foot) > .005f)
                        throw new System.InvalidOperationException($"Pająk, {move}, lewa stopa traci kontakt.");
                }
            }
            finally { actor.Dispose(); }
        }
#endif

        public void Dispose()
        {
            Ready = false;
            Hide();
            if (Application.isPlaying)
            {
                if (skinMaterial) Object.Destroy(skinMaterial);
                if (root) Object.Destroy(root.gameObject);
            }
            else
            {
                if (skinMaterial) Object.DestroyImmediate(skinMaterial);
                if (root) Object.DestroyImmediate(root.gameObject);
            }
        }
    }
}
