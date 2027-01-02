using UnityEngine;
using static Winda.OdnozePose;

namespace Winda
{
    // One skin, a single material, and a flat set of control frames relative
    // to the door. No per-frame vertex writes, copies of the actor or colliders.
    sealed class OdnozeRig
    {
        static readonly int Opacity = Shader.PropertyToID("_Opacity");
        readonly GameObject root;
        readonly Transform[] bones = new Transform[Count];
        readonly Material skin;
        readonly Mesh mesh;
        public static readonly Bounds Envelope = new Bounds(new Vector3(0,1.58f,4f),new Vector3(3.55f,2.88f,8.82f));

        static string Label(int i)
        {
            if (i==Body) return "Żebra";
            if (i==Skull) return "Czaszka";
            if (i==LeftJaw || i==RightJaw) return i==LeftJaw ? "Szczęka L" : "Szczęka P";
            if (i<Arm) return "Kark " + (i-Neck+1);
            int limb=(i-Arm)/HandBones, k=(i-Arm)%HandBones;
            return (limb<2 ? "Przód " : "Tył ") + ((limb&1)==0 ? "L " : "P ") +
                (k==0 ? "ramię" : k==1 ? "łokieć" : k==2 ? "dłoń" : "palec " + (k-2));
        }

        public OdnozeRig(Transform cabin, OdnozePose bind)
        {
            var shader=Resources.Load<Shader>("Monsters/Odnoze");
            if (!shader || !shader.isSupported)
                throw new System.InvalidOperationException("Brak działającego shadera Monsters/Odnoze.");
            root=new GameObject("Odnóże");
            root.SetActive(false);
            root.transform.SetParent(cabin,false);
            root.transform.localPosition=OdnozeScene.Origin;
            for (int i=0;i<Count;++i)
            {
                bones[i]=new GameObject(Label(i)).transform;
                bones[i].SetParent(root.transform,false);
            }
            bind.Sample(TestEvent.OdnozeCeiling,.57f,4.9f,2,true);
            mesh=new OdnozeModel().Make(bind);
            skin=new Material(shader) {name="Odnóże — popiół i kość"};
            var renderer=root.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=mesh;
            renderer.sharedMaterial=skin;
            renderer.bones=bones;
            renderer.rootBone=root.transform;
            renderer.quality=SkinQuality.Bone2;
            renderer.localBounds=Envelope;
            renderer.updateWhenOffscreen=false;
            renderer.allowOcclusionWhenDynamic=false;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Show(OdnozePose pose)
        {
            for (int i=0;i<Count;++i)
            {
                var joint=bones[i];
                joint.localPosition=pose.Place[i];
                joint.localRotation=pose.Turn[i];
                joint.localScale=pose.Size[i];
            }
            skin.SetFloat(Opacity,pose.Opacity);
            if (!root.activeSelf) root.SetActive(true);
        }

        public void Hide() => root.SetActive(false);

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(root);
                Object.Destroy(skin);
                Object.Destroy(mesh);
            }
            else
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(skin);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
