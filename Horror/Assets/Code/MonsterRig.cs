using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // One instance per character. Only the renderer layer changes when they swap roles.
    sealed class MonsterRig
    {
        readonly Transform root, head;
        readonly Quaternion headRest;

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
            head = bones["Head"];
            Vector3 across = bones["RightUpperArm"].position - bones["LeftUpperArm"].position;
            var facing = Quaternion.LookRotation(Vector3.Cross(across, root.up), root.up);
            model.transform.rotation = root.rotation * Quaternion.Inverse(facing) * model.transform.rotation;
            model.transform.localScale *= headHeight / Vector3.Dot(head.position - root.position, root.up);
            headRest = head.localRotation;
            if (name == "Pielegniarka")
            {
                LowerArm("Left", -1f);
                LowerArm("Right", 1f);
            }

            void LowerArm(string side, float sign)
            {
                var arm = bones[side + "UpperArm"];
                var elbow = bones[side + "LowerArm"];
                Vector3 down = root.TransformDirection(new Vector3(sign * .27f, -1f, 0f));
                arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, down) * arm.rotation;
                var hand = bones[side + "Hand"];
                down = root.TransformDirection(new Vector3(sign * .08f, -1f, .14f));
                elbow.rotation = Quaternion.FromToRotation(hand.position - elbow.position, down) * elbow.rotation;
            }
        }

        public void SetLayer(int layer) => MirrorActor.SetVisualLayer(root, layer);
        public void Hide() => root.gameObject.SetActive(false);

        public void Show(Vector3 point, Vector3 viewer, float tilt)
        {
            Vector3 look = Vector3.ProjectOnPlane(viewer - point, root.parent.up);
            root.SetPositionAndRotation(point, Quaternion.LookRotation(look, root.parent.up));
            head.localRotation = headRest;
            head.rotation = Quaternion.AngleAxis(tilt, root.forward) * head.rotation;
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }
    }
}
