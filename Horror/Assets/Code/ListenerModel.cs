using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.ListenerCue.Phase;

namespace Winda
{
    // All forward travel, including braking at the threshold, lives in the hips.
    // The parent stays fixed for all three clips.
    sealed class ListenerModel
    {
        const string Resource = "Monsters/Nasluchujacy";
        readonly GameObject model;
        readonly AnimationClip listen, turn, charge;
        public readonly Transform Left, Right, Head;

        static AnimationClip Clip(string label, float seconds)
        {
            foreach (var clip in Resources.LoadAll<AnimationClip>(Resource))
                if (clip && clip.legacy && !clip.empty && !clip.name.StartsWith("__preview__") &&
                    clip.name.Contains(label) && Mathf.Abs(clip.length - seconds) < .035f) return clip;
            return null;
        }

        static Transform Mark(GameObject obj, string name)
        {
            foreach (var t in obj.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        public static bool Ready()
        {
            var obj = Resources.Load<GameObject>(Resource);
            if (!obj || !Resources.Load<Texture2D>(Resource+"_Kolor") ||
                !Clip("Nasluch",ListenerCue.Listen) || !Clip("Reakcja",ListenerCue.Turn) ||
                !Clip("Szarza",ListenerCue.Charge)) return false;
            var skin = obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh || skin.bones.Length < 17) return false;
            foreach (var key in new[] {"LeftFoot","RightFoot","Head","Sole","Forward","Vertical"})
                if (!Mark(obj,key)) return false;
            return true;
        }

        public ListenerModel(Transform frame, Material uniform)
        {
            listen = Clip("Nasluch",ListenerCue.Listen);
            turn = Clip("Reakcja",ListenerCue.Turn);
            charge = Clip("Szarza",ListenerCue.Charge);
            var anchor = new GameObject("Nasłuchujący").transform;
            anchor.SetParent(frame,false);
            anchor.localPosition = new Vector3(-.22f,0f,4.35f);
            anchor.localRotation = Quaternion.Euler(0,180,0);
            model = Object.Instantiate(Resources.Load<GameObject>(Resource),anchor,false);
            foreach (var animation in model.GetComponentsInChildren<Animation>(true))
            {
                animation.playAutomatically = false;
                animation.enabled = false;
            }
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            var sole = Mark(model,"Sole");
            var up = Mark(model,"Vertical").position - sole.position;
            var front = Mark(model,"Forward").position - sole.position;
            var body = model.transform;
            body.rotation = anchor.rotation * Quaternion.Inverse(Quaternion.LookRotation(front,up)) * body.rotation;
            body.localScale /= up.magnitude;
            body.position += anchor.position - sole.position;
            Head = Mark(model,"Head");
            Left = Mark(model,"LeftFoot");
            Right = Mark(model,"RightFoot");
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            skin.sharedMaterial = uniform;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = true;
            var colour = Resources.Load<Texture2D>(Resource+"_Kolor");
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex",colour);
            block.SetTexture("_EmissionMap",colour);
            skin.SetPropertyBlock(block);
            Hide();
        }

        public void Pose(Phase state, float seconds)
        {
            if (!model.activeSelf) model.SetActive(true);
            var clip = state == Phase.Listening ? listen : state == Phase.Turning ? turn : charge;
            clip.SampleAnimation(model,Mathf.Clamp(seconds,0,clip.length-.0001f));
        }

        public void Hide() => model.SetActive(false);
    }
}
