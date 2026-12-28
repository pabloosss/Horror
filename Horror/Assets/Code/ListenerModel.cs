using UnityEngine;
using UnityEngine.Rendering;
using Phase = Winda.ListenerCue.Phase;

namespace Winda
{
    // All forward travel, including braking at the threshold, lives in the hips.
    // Choose the start mark once per encounter. The clip drives all travel.
    sealed class ListenerModel
    {
        const string Resource = "Monsters/Nasluchujacy";
        readonly GameObject model;
        public readonly SkinnedMeshRenderer Skin;
        readonly AnimationClip listen, turn, charge, creep;
        readonly Transform anchor, elbow;
        public readonly Transform Left, Right, Head, Hand;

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
                !Clip("Szarza",ListenerCue.Charge) || !Clip("Podejscie",ButtonEchoCue.Walk)) return false;
            var skin = obj.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!skin || !skin.sharedMesh || skin.bones.Length < 17) return false;
            foreach (var key in new[] {"LeftFoot","RightFoot","Head","Sole","Forward","Vertical","RightLowerArm","RightHand"})
                if (!Mark(obj,key)) return false;
            return true;
        }

        public ListenerModel(Transform frame, Material uniform)
        {
            listen = Clip("Nasluch",ListenerCue.Listen);
            turn = Clip("Reakcja",ListenerCue.Turn);
            charge = Clip("Szarza",ListenerCue.Charge);
            creep = Clip("Podejscie",ButtonEchoCue.Walk);
            anchor = new GameObject("Nasłuchujący").transform;
            anchor.SetParent(frame,false);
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
            elbow = Mark(model,"RightLowerArm");
            Hand = Mark(model,"RightHand");
            Left = Mark(model,"LeftFoot");
            Right = Mark(model,"RightFoot");
            Skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Skin.sharedMaterial = uniform;
            Skin.shadowCastingMode = ShadowCastingMode.Off;
            Skin.updateWhenOffscreen = true;
            var colour = Resources.Load<Texture2D>(Resource+"_Kolor");
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex",colour);
            block.SetTexture("_EmissionMap",colour);
            Skin.SetPropertyBlock(block);
            Hide();
        }

        public void Pose(Phase state, float seconds)
        {
            anchor.SetLocalPositionAndRotation(new Vector3(-.22f,0f,4.35f),Quaternion.Euler(0,180,0));
            if (!model.activeSelf) model.SetActive(true);
            var clip = state == Phase.Listening ? listen : state == Phase.Turning ? turn : charge;
            clip.SampleAnimation(model,Mathf.Clamp(seconds,0,clip.length-.0001f));
        }

        public void AtDoor(ButtonEchoCue echo)
        {
            // Sightline from the operator at x=0, z=-.82 through the centre
            // of both door tracks at x=-.22. A straight walk along world Z
            // would put the ear behind the right door at the start.
            anchor.SetLocalPositionAndRotation(new Vector3(-.465f,0f,3.949f),Quaternion.Euler(0,174.3f,0));
            if (!model.activeSelf) model.SetActive(true);
            float t = echo.Approach;
            creep.SampleAnimation(model, Mathf.Min(t,creep.length-.0001f));
            // Hold the feet still as the head scans the gap. A button interrupts
            // the scan, then the ear recoils with every blow on the steel.
            float scan = Mathf.Sin(2.2f*echo.Time)*9f*(1f-Mathf.SmoothStep(0f,1f,t/.18f));
            float hit = 1f-Mathf.SmoothStep(0f,1f,echo.SinceKnock/.13f);
            float windup = Mathf.Clamp01(1f-Mathf.Abs(echo.UntilKnock-.075f)/.075f);
            float sway = Mathf.Sin(4.1f*echo.Time)*3f*Mathf.Clamp01((t-2.2f)*5f);
            Head.rotation = Quaternion.AngleAxis(scan + sway - 5f*hit, anchor.forward) * Head.rotation;
            // Raise the curled hand for the next beat, then strike the back of
            // the outer door at z=1.405 m. SampleAnimation clears the offset.
            float strike = Mathf.Max(hit, 1f-Mathf.Clamp01(echo.UntilKnock/.055f));
            elbow.rotation = Quaternion.AngleAxis(7f*strike-12f*windup,anchor.right) * elbow.rotation;
        }

        public void Hide() => model.SetActive(false);
    }
}
