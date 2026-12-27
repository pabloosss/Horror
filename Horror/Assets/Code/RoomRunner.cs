using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // A skinned mesh and two in-place Legacy takes, sampled at the passage clock.
    sealed class RoomRunner
    {
        const string Resource = "Monsters/Zszyty";
        readonly Transform root;
        readonly GameObject model;
        readonly AnimationClip toLeft, toRight;
        public readonly Transform LeftFoot, RightFoot, Head;
        public readonly SkinnedMeshRenderer Skin;

        static Transform Mark(GameObject obj, string name)
        {
            foreach (Transform t in obj.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static AnimationClip Clip(string label)
        {
            foreach (var clip in Resources.LoadAll<AnimationClip>(Resource))
                if (clip && clip.legacy && !clip.empty && !clip.name.StartsWith("__preview__") &&
                    clip.name.Contains(label) && Mathf.Abs(clip.length - RoomPassageCue.Duration) < .035f)
                    return clip;
            return null;
        }

        public static bool Ready()
        {
            var obj = Resources.Load<GameObject>(Resource);
            if (!obj || !Resources.Load<Texture2D>(Resource + "_Kolor") || !Clip("Do01") || !Clip("Do02"))
                return false;
            var skin = obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh || skin.bones.Length < 17) return false;
            foreach (string mark in new[] { "Sole", "Forward", "Vertical", "LFoot", "RFoot", "Head" })
                if (!Mark(obj, mark)) return false;
            return true;
        }

        public RoomRunner(Transform hall, Material material)
        {
            root = new GameObject("Zszyty — parter").transform;
            root.SetParent(hall, false);
            root.gameObject.SetActive(false);
            model = Object.Instantiate(Resources.Load<GameObject>(Resource), root, false);
            foreach (var animation in model.GetComponentsInChildren<Animation>(true))
            {
                animation.playAutomatically = false;
                animation.enabled = false;
            }
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            toRight = Clip("Do02");
            toLeft = Clip("Do01");
            // FBX authoring markers are fixed. No heading or height measurement
            // depends on the distance between two moving feet.
            var sole = Mark(model,"Sole");
            var up = Mark(model,"Vertical").position - sole.position;
            var front = Mark(model,"Forward").position - sole.position;
            var body = model.transform;
            body.rotation = root.rotation * Quaternion.Inverse(Quaternion.LookRotation(front, up)) * body.rotation;
            body.localScale /= up.magnitude;
            body.position += root.position - sole.position;
            LeftFoot = Mark(model,"LFoot");
            RightFoot = Mark(model,"RFoot");
            Head = Mark(model,"Head");
            Skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Skin.sharedMaterial = material;
            Skin.shadowCastingMode = ShadowCastingMode.Off;
            Skin.updateWhenOffscreen = true;
            var color = Resources.Load<Texture2D>(Resource + "_Kolor");
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", color);
            block.SetTexture("_EmissionMap", color);
            Skin.SetPropertyBlock(block);
        }

        public void Pose(float x, float seconds, bool right)
        {
            root.localPosition = new Vector3(x,0f,RoomPassageCue.Depth);
            root.localRotation = Quaternion.Euler(0,right ? 90f : -90f,0);
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            (right ? toRight : toLeft).SampleAnimation(model, seconds);
        }

        public void Hide() => root.gameObject.SetActive(false);
    }
}
