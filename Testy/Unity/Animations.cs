using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace UnityEngine
{
    // Places and turns of the bones at 30 frames per second, each in the space of its parent.
    public class AnimationClip : Object
    {
        const int Rate = 30, Values = 7;
        readonly ConditionalWeakTable<GameObject, Transform[]> found = new ConditionalWeakTable<GameObject, Transform[]>();
        public string[] bones = new string[0];
        public float[][] frames = new float[0][];
        public bool legacy = true;
        public bool empty => frames.Length == 0;
        public float frameRate => Rate;
        public float length = 1f;

        public void SampleAnimation(GameObject target, float time)
        {
            var joints = found.GetValue(target, Find);
            float at = Mathf.Clamp01(length > 0f ? time / length : 0f) * (frames.Length - 1);
            int first = Mathf.Min((int)at, frames.Length - 1), second = Mathf.Min(first + 1, frames.Length - 1);
            float[] a = frames[first], b = frames[second];
            at -= first;
            for (int i = 0; i < joints.Length; ++i)
            {
                int o = i * Values;
                joints[i].localPosition = Vector3.Lerp(new Vector3(a[o], a[o + 1], a[o + 2]), new Vector3(b[o], b[o + 1], b[o + 2]), at);
                joints[i].localRotation = Quaternion.Slerp(new Quaternion(a[o + 3], a[o + 4], a[o + 5], a[o + 6]),
                    new Quaternion(b[o + 3], b[o + 4], b[o + 5], b[o + 6]), at);
            }
        }

        Transform[] Find(GameObject target)
        {
            var all = new Dictionary<string, Transform>();
            foreach (var place in target.GetComponentsInChildren<Transform>(true)) all[place.name] = place;
            var joints = new Transform[bones.Length];
            for (int i = 0; i < joints.Length; ++i) joints[i] = all[bones[i]];
            return joints;
        }
    }

    public class Animation : Behaviour { public bool playAutomatically; }

    public class Animator : Behaviour { public bool applyRootMotion; }
}
