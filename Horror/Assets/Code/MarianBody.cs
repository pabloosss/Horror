using UnityEngine;

namespace Winda
{
    // Additive torso and leg motion on a sampled idle. Both planted feet keep
    // the original clip's world positions and rotations while the hips drop.
    sealed class MarianBody
    {
        readonly Transform hips, spine, chest, upper, neck, head, left, right, leftToes, rightToes;
        readonly Leg a, b;
        readonly struct Leg
        {
            readonly Transform thigh, shin, foot;
            public Vector3 Hip => thigh.position;
            public Leg(Transform ankle)
            {
                foot = ankle;
                shin = foot.parent;
                thigh = shin.parent;
            }

            public void Plant(Vector3 target, Quaternion rotation, Vector3 forward)
            {
                float top = Vector3.Distance(thigh.position, shin.position);
                float bottom = Vector3.Distance(foot.position, shin.position);
                var ray = target - thigh.position;
                float d = Mathf.Clamp(ray.magnitude, Mathf.Abs(top - bottom) + .00001f, top + bottom - .00001f);
                var dir = ray.normalized;
                var bend = Vector3.ProjectOnPlane(shin.position - thigh.position, dir);
                if (bend.sqrMagnitude < .00004f) bend = Vector3.ProjectOnPlane(forward, dir);
                float reach = (top * top - bottom * bottom + d * d) / (2f * d);
                var goal = dir * reach + bend.normalized * Mathf.Sqrt(Mathf.Max(0f, top * top - reach * reach));
                thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, goal) * thigh.rotation;
                shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, target - shin.position) * shin.rotation;
                foot.rotation = rotation;
            }
        }

        public MarianBody(Transform[] joints, Transform leftFoot, Transform rightFoot)
        {
            Transform Bone(string name) => System.Array.Find(joints, j => j.name == name);
            hips = Bone("Hips");
            spine = Bone("Spine");
            chest = Bone("Chest");
            upper = Bone("UpperChest");
            neck = Bone("Neck");
            head = Bone("Head");
            left = leftFoot;
            right = rightFoot;
            leftToes = Bone("LeftToes");
            rightToes = Bone("RightToes");
            a = new Leg(left);
            b = new Leg(right);
        }

        // `lean` puts his weight on one leg: X moves the hips in metres to his right,
        // Y tilts the body to that side and Z leans it back, both in degrees. `rise`
        // lifts the heels in metres while the toes stay on the floor.
        public void Sample(Transform cabin, float impulse, float breath, float fatigue, float slouch,
            float accent, float turn, float tip, float weight, Vector3 lean = default, float rise = 0f)
        {
            var up = cabin.up;
            var axis = Vector3.ProjectOnPlane(b.Hip - a.Hip, up).normalized;
            float amount = Mathf.Abs(impulse) * weight;
            if (amount > .001f || rise > 0f || lean != Vector3.zero)
            {
                var lp = left.position;
                var rp = right.position;
                var lr = left.rotation;
                var rr = right.rotation;
                var side = Vector3.ProjectOnPlane(rp - lp, up).normalized;
                var front = Vector3.Cross(side, up);
                Quaternion lt = leftToes.rotation, rt = rightToes.rotation;
                if (rise > 0f)
                {
                    Heel(leftToes.position, side, rise, ref lp, ref lr);
                    Heel(rightToes.position, side, rise, ref rp, ref rr);
                    hips.position += up * rise + front * (.6f * rise);
                }
                hips.position += side * lean.x - up * (amount * (impulse > 0 ? .013f : .0075f) + .16f * Mathf.Abs(lean.x));
                // The hip over the standing leg rises, the shoulders level out above it.
                hips.rotation = Quaternion.AngleAxis(70f * lean.x, front) * hips.rotation;
                a.Plant(lp, lr, -cabin.forward);
                b.Plant(rp, rr, -cabin.forward);
                leftToes.rotation = lt;
                rightToes.rotation = rt;
                var level = Quaternion.AngleAxis(.5f * (-70f * lean.x - lean.y), front) * Quaternion.AngleAxis(-.5f * lean.z, side);
                spine.rotation = level * spine.rotation;
                chest.rotation = level * chest.rotation;
                neck.rotation = Quaternion.AngleAxis(.7f * lean.y, front) * Quaternion.AngleAxis(.7f * lean.z, side) * neck.rotation;
            }
            float dip = weight * (2.2f * fatigue + 3.2f * slouch - 2.4f * breath + 2.5f * impulse);
            float twist = turn * weight;
            spine.rotation = Quaternion.AngleAxis(twist * .32f, up) * Quaternion.AngleAxis(.4f * dip, axis) * spine.rotation;
            chest.rotation = Quaternion.AngleAxis(twist * .45f, up) * Quaternion.AngleAxis(.6f * dip, axis) * chest.rotation;
            upper.rotation = Quaternion.AngleAxis(twist * .23f, up) * upper.rotation;
            neck.rotation = Quaternion.AngleAxis(.62f * dip, axis) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(weight * (tip + 2.45f * accent - 1.5f * impulse), axis) * head.rotation;
        }

        // The ankle turns around the ball of the foot.
        static void Heel(Vector3 toes, Vector3 side, float rise, ref Vector3 ankle, ref Quaternion foot)
        {
            var arm = ankle - toes;
            var turn = Quaternion.AngleAxis(Mathf.Rad2Deg * rise / Vector3.ProjectOnPlane(arm, side).magnitude, side);
            ankle = toes + turn * arm;
            foot = turn * foot;
        }

        public void Swallow(Vector3 up, float gain)
        {
            if (gain <= 0f) return;
            // Shift the neck by a few millimetres, partly compensating at the jaw.
            neck.position += up * (.0037f * gain);
            head.position -= up * (.0025f * gain);
        }
    }
}
