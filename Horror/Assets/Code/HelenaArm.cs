using UnityEngine;

namespace Winda
{
    // Apply after the baked pose, exclusively to the reflected skeleton.
    sealed class HelenaArm
    {
        readonly Transform cabin, upper, elbow, wrist, knuckle;
        readonly Transform[] fingers = new Transform[4];
        Vector3 elbowOffset, wristOffset;
        bool stretched;

        public HelenaArm(Transform cabin, GameObject model)
        {
            this.cabin = cabin;
            var joints = model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name) => System.Array.Find(joints, t => t.name == "Right" + name);
            upper = Find("UpperArm");
            elbow = Find("LowerArm");
            wrist = Find("Hand");
            knuckle = Find("MiddleProximal");
            int i = 0;
            foreach (var finger in new[] { "Index", "Middle", "Ring", "Little" })
                fingers[i++] = Find(finger + "Proximal");
        }

        public void ResetLength()
        {
            if (!stretched) return;
            elbow.localPosition = elbowOffset;
            wrist.localPosition = wristOffset;
            stretched = false;
        }

        static void Aim(Transform a, Transform b, Vector3 target, float weight)
        {
            var rotation = Quaternion.FromToRotation(b.position-a.position, target);
            a.rotation = Quaternion.Slerp(Quaternion.identity, rotation, weight) * a.rotation;
        }

        public void Reach(Vector3 viewer, float presence, float lift)
        {
            elbowOffset = elbow.localPosition;
            wristOffset = wrist.localPosition;
            stretched = true;
            elbow.localPosition *= 1f + presence * (.12f + .12f * lift);
            wrist.localPosition *= 1f + presence * (.36f + .56f * lift);
            float extension = presence * lift;
            var direction = (viewer - upper.position).normalized;
            // Lead with the elbow. The wrist uncurls late and fingers separate.
            Aim(upper, elbow, direction - cabin.up * .26f - cabin.forward * .24f, Mathf.Min(1, extension*1.17f));
            Aim(elbow, wrist, direction + cabin.up * .28f, extension);
            Aim(wrist, knuckle, direction + cabin.up * .85f, extension * extension);
            for (int i = 0; i < fingers.Length; i++)
            {
                var joint = fingers[i];
                if (!joint || joint.childCount == 0) continue;
                Aim(joint, joint.GetChild(0), cabin.up + cabin.forward * (.39f - .26f*i),
                    extension * extension);
            }
        }

        public void Knock(float strike)
        {
            // The hand stops at the outer leaf. Solve the elbow so the knuckle
            // always reaches the same spot despite breathing and head motion.
            Vector3 mark = cabin.TransformPoint(-.84f,1.49f,1.51f + .105f*(1f-strike));
            Vector3 forward = (-cabin.forward + .2f*cabin.up).normalized;
            Vector3 toWrist = mark - forward * (knuckle.position-wrist.position).magnitude - upper.position;
            float a = (elbow.position-upper.position).magnitude, b = (wrist.position-elbow.position).magnitude;
            float d = Mathf.Clamp(toWrist.magnitude, Mathf.Abs(a-b)+.001f, a+b-.001f);
            float x = (a*a+d*d-b*b)/(2f*d);
            Vector3 axis = toWrist.normalized;
            Vector3 pole = Vector3.ProjectOnPlane(-cabin.up - cabin.right*.4f, axis).normalized;
            Vector3 lower = axis*x + pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Aim(upper, elbow, lower, 1);
            Aim(elbow, wrist, axis*d-lower, 1);
            Aim(wrist, knuckle, forward, 1);
            foreach (var finger in fingers)
            {
                if (!finger || finger.childCount == 0) continue;
                Aim(finger, finger.GetChild(0), -cabin.up + cabin.forward * .50f, 1);
            }
        }
    }
}
