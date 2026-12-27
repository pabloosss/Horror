using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Take = Winda.SkeletalMotion.Take;

namespace Winda
{
    sealed class MonsterRig
    {
        readonly Transform root;
        readonly SkeletalMotion motion;
        readonly SpiderLimbs limbs;
        public readonly Transform LeftToe, RightToe;
        public bool IsSpider => limbs != null;
        public float Travel { get; private set; }

        public static bool Ready(string name)
        {
            string path = "Monsters/" + name;
            var prefab = Resources.Load<GameObject>(path);
            var skin = prefab ? prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (!skin || !skin.sharedMesh || !Resources.Load<Texture2D>(path + "_Kolor") ||
                !Resources.Load<TextAsset>(path + "Ruch")) return false;
            return name != "Pajeczak" || SpiderLimbs.Ready(skin);
        }

        public MonsterRig(Transform parent, string name, Material material, float headHeight)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            Hide();
            string path = "Monsters/" + name;
            var model = Object.Instantiate(Resources.Load<GameObject>(path), root, false);
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = true;
            var color = Resources.Load<Texture2D>(path + "_Kolor");
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", color);
            block.SetTexture("_EmissionMap", color);
            skin.SetPropertyBlock(block);
            var bones = new Dictionary<string, Transform>();
            foreach (var bone in model.GetComponentsInChildren<Transform>(true))
                bones[bone.name] = bone;
            LeftToe = bones["LeftToes"];
            RightToe = bones["RightToes"];
            Vector3 across = bones["RightUpperArm"].position - bones["LeftUpperArm"].position;
            var facing = Quaternion.LookRotation(Vector3.Cross(across, root.up), root.up);
            model.transform.rotation = root.rotation * Quaternion.Inverse(facing) * model.transform.rotation;
            model.transform.localScale *= headHeight / Vector3.Dot(bones["Head"].position - root.position, root.up);
            motion = new SkeletalMotion(root, bones, Resources.Load<TextAsset>(path + "Ruch"));
            if (name == "Pajeczak") limbs = new SpiderLimbs(skin);
        }

        public void SetLayer(int layer) => MirrorActor.SetVisualLayer(root, layer);
        public void Hide() => root.gameObject.SetActive(false);
        public void Dispose() => limbs?.Dispose();

        public void Show(Vector3 origin, Vector3 forward, Take take, float seconds, float elapsed)
        {
            Vector3 direction = Vector3.ProjectOnPlane(forward, root.parent.up).normalized;
            Travel = motion.Sample(take, seconds, elapsed);
            root.SetPositionAndRotation(origin + direction * Travel,
                Quaternion.LookRotation(direction, root.parent.up));
            float alert = take == Take.Idle ? 0f : take == Take.Strike ? 1f :
                Mathf.SmoothStep(0f, 1f, seconds / (take == Take.Glass ? .92f : .45f));
            float attack = take == Take.Strike ? Mathf.SmoothStep(0f, 1f, (seconds - .17f) / .32f) :
                take == Take.Glass ? .42f * Mathf.SmoothStep(0f, 1f, (seconds - .75f) / .35f) : 0f;
            limbs?.Pose(elapsed, alert, attack);
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }
    }
}
