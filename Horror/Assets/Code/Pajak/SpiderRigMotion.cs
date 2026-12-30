using UnityEngine;
using M = Winda.SpiderMove;

namespace Winda
{
    internal sealed partial class SpiderRig
    {
        const int Count = 52, Left = 6, Right = 29;
        readonly Vector3[] rest = new Vector3[Count];
        readonly Quaternion[] turn = new Quaternion[Count];
        Vector3 hips;
        float jaw;
        // The imported bind pose is immutable. Reuse its four link pairs in
        // both the ground-reach limit and the two-bone solve.
        readonly float[] lengths = new float[Count];
        void CacheLinks()
        {
            for (int i = Left; i <= Right; i += Right-Left)
            {
                lengths[i+1] = (rest[i+2]-rest[i+1]).magnitude;
                lengths[i+2] = (rest[i+3]-rest[i+2]).magnitude;
                lengths[i+19] = (rest[i+20]-rest[i+19]).magnitude;
                lengths[i+20] = (rest[i+21]-rest[i+20]).magnitude;
            }
        }

        static float Ease(float a, float b, float t) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));
        static float Pulse(float t, float a, float b, float c, float d) =>
            Ease(a,b,t) * (1f - Ease(c,d,t));

        public static bool Crawling(M m) => m == M.Crawl || m == M.Scuttle ||
            m == M.Climb || m == M.Ceiling || m == M.Belly;

        // Advance the stance by actual metres, not seconds. Each even contact
        // belongs to the left foot. The opposite hand lands at the same time.
        static float Stride(M m)
        {
            switch (m)
            {
                case M.Walk: return .53f;
                case M.Stalk: return .37f;
                case M.Sprint: return .79f;
                case M.Crawl: return .40f;
                case M.Scuttle: return .54f;
                case M.Belly: return .27f;
                case M.Climb: return .35f;
                case M.Ceiling: return .37f;
                case M.SideStep: return .34f;
                case M.Retreat: return .40f;
                default: return 0f;
            }
        }

        public static int StepIndex(M move, float distance)
        {
            float stride = Stride(move);
            return stride > 0f ? Mathf.FloorToInt(Mathf.Abs(distance) / stride) : 0;
        }

        struct Shape
        {
            public float height, lean, yaw, roll, side, drive;
            public float headPitch, headTurn, headTilt, watch, crawl, prone;
            public float tension, spread, jump, breath, beat, step, stride, speed;
            public float injury, listen, alert, tremor, swing;
            public Vector3 axis;
        }

        // World targets are converted once into the actor's support frame.
        // On a ceiling +Y is away from the ceiling and towards the floor.
        void Solve(in SpiderPose pose)
        {
            if (lengths[Left+1] == 0f) CacheLinks();
            M m = pose.Move;
            bool still = m == M.Freeze || m == M.Dead;
            float t = still ? 0f : pose.Time;
            float p = Mathf.Clamp01(pose.Progress);
            float alert = still ? 0f : Mathf.Clamp01(pose.Tension);
            float strength = Mathf.Clamp01(pose.Intensity);
            float braced = still ? 0f : Mathf.Clamp01(pose.Listen);
            float back = still ? 0f : Mathf.Clamp01(pose.BackLook);
            float stride = Stride(m);
            float step = stride > 0 ? Mathf.Abs(pose.Distance) / stride : 0f;
            float swing = stride > 0 ? Mathf.Cos(Mathf.PI * step) : 0f;
            float shift = stride > 0 ? Mathf.Sin(Mathf.PI * step) : 0f;
            float breath = Mathf.Sin(3.2f*t) + .21f*Mathf.Sin(6.4f*t - .6f);
            float slow = Mathf.Sin(1.37f*t + .4f);
            float speed = m == M.Sprint || m == M.Scuttle ? 1f : .45f;
            // Tension arrives in short contractions rather than a permanent
            // vibration. Gait stays tied to metres even on a slow frame.
            float tremor = alert > 0f ? alert * Mathf.Max(0f,Mathf.Sin(4.1f*t-.4f)) : 0f;
            if (tremor > 0f) tremor *= Mathf.Sin(37f*t) + .35f*Mathf.Sin(54f*t);
            breath *= 1f - .8f*braced;
            var a = new Shape {
                injury = m == M.Belly || m == M.Rise ? Mathf.Clamp01(pose.Injury) : 0f,
                listen = braced, alert = alert, tremor = tremor, swing = swing,
                height = .89f + .012f * breath, lean = 18f + 2.4f * breath,
                yaw = 3.8f * slow, roll = -3f + 1.8f * slow, side = .023f * slow,
                headPitch = 4f, headTilt = 6f + 3f * slow, watch = .83f,
                tension = .19f + .11f * breath + .16f * strength,
                breath = breath, beat = slow, step = step, stride = stride,
                axis = (pose.Distance < 0f ? -1f : 1f) * (m == M.SideStep ? Vector3.right :
                    m == M.Retreat ? Vector3.back : Vector3.forward), speed = speed
            };
            jaw = .16f + .10f * breath + .14f * strength;
            if (stride > 0f)
            {
                a.height += .026f - .059f * speed * swing * swing;
                a.side -= (.042f + .029f * speed) * shift;
                a.yaw += 12f * swing;
                a.roll += 5f * shift;
                a.lean += 5f * speed;
            }
            ShapeBody(ref a,m,p,t);
            if (alert > 0f)
            {
                a.tension += .21f*alert;
                a.headTilt += 2.8f*tremor;
                a.yaw += 1.8f*tremor;
                a.headPitch -= 5f*alert;
                a.roll -= 1.2f*tremor;
                jaw += .18f*alert + .09f*tremor;
            }
            // The operator turns on the spot. Mirror the turn in the neck
            // and upper spine while the feet remain planted in the corridor.
            if (pose.Echo > 0f)
            {
                float copy = pose.Echo;
                a.side *= 1f-.76f*copy;
                a.roll *= 1f-.83f*copy;
                a.watch *= 1f-copy;
                a.yaw = Mathf.Lerp(a.yaw,.42f*pose.EchoYaw,copy);
                a.lean = Mathf.Lerp(a.lean,15f+.19f*pose.EchoPitch,copy);
                a.headTurn = Mathf.Lerp(a.headTurn,pose.EchoYaw,copy);
                a.headPitch = Mathf.Lerp(a.headPitch,pose.EchoPitch,copy);
                a.headTilt = Mathf.Lerp(a.headTilt,.13f*pose.EchoYaw,copy);
            }
            if (braced > 0f)
            {
                // Place the right ear on the door, then hold the breath.
                a.watch *= 1f-braced;
                a.yaw = Mathf.Lerp(a.yaw,-23f,braced);
                a.lean = Mathf.Lerp(a.lean,24f,braced);
                a.side = Mathf.Lerp(a.side,.095f,braced);
                a.drive += .038f*braced;
                a.headTurn = Mathf.Lerp(a.headTurn,-85f,braced);
                a.headTilt = Mathf.Lerp(a.headTilt,-15f,braced);
                a.headPitch = Mathf.Lerp(a.headPitch,4f,braced);
                jaw *= 1f-.9f*braced;
            }
            if (back > 0f)
            {
                // Keep the steps facing out. Split the backwards glance
                // between the ribcage, neck and head in the support frame.
                // The neck snap and its aftershocks turn the other way.
                // Keep both keys on that side instead of crossing zero.
                float side = m == M.SnapNeck || m == M.Twitch ? 1f : -1f;
                a.watch *= 1f-back;
                a.yaw = Mathf.Lerp(a.yaw,51f*side+5f*swing,back);
                a.headTurn = Mathf.Lerp(a.headTurn,156f*side,back);
                a.headTilt -= 20f*back;
                a.headPitch -= 9f*back;
            }
            if (a.crawl > 0f)
            {
                float low = a.prone;
                float pull = shift*shift;
                // Weight over the supporting diagonal. The hips sink on
                // contact, then rise while the free hand passes the chest.
                a.height = Mathf.Lerp(a.height, .37f - .18f * low + .011f * breath +
                    .032f*pull, a.crawl);
                a.lean = Mathf.Lerp(a.lean, 88f + 4f * low + 1.7f * breath, a.crawl);
                a.yaw *= 1f-.58f*a.crawl;
                a.side *= 1f-.46f*a.crawl;
                if (m == M.Crawl) a.headPitch -= alert*19f;
                if (a.injury > 0f)
                {
                    float drag = a.injury*(.65f + .35f*pull);
                    a.roll += 19f*drag;
                    a.side -= .055f*drag;
                    a.headTilt -= 22f*drag;
                    a.headPitch -= 10f*drag;
                    jaw += .35f*drag;
                }
                a.spread += .13f * a.crawl;
            }
            hips = new Vector3(a.side,a.height,a.drive);
            float twist = stride > 0f ? -9f*swing : -a.yaw*.2f;
            turn[0] = Quaternion.Euler(12f*a.crawl,twist,a.roll*.35f);

            var left = Foot(Left,-1,a);
            var right = Foot(Right,1,a);
            // Lower the pelvis before solving either knee. This keeps both
            // soles on the ground through long strides and high torso leans.
            Lower(Left,left);
            Lower(Right,right);
            Leg(Left,-1,left,a);
            Leg(Right,1,right,a);
            Vector3 at = hips;
            for (int i = 1; i <= 3; ++i)
            {
                at += turn[i-1] * (rest[i] - rest[i-1]);
                float bend = i == 1 ? .43f + .40f*a.crawl : i == 2 ? .78f + .17f*a.crawl : 1f;
                turn[i] = Quaternion.Euler(a.lean*bend,a.yaw*bend,a.roll*bend);
            }
            Vector3 neck = at + turn[3] * (rest[4]-rest[3]);
            Quaternion local = Quaternion.Inverse(pose.Rotation);
            Vector3 look = local * (pose.Gaze-pose.Position) - neck;
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(look.y, Mathf.Sqrt(look.x*look.x + look.z*look.z)) * Mathf.Rad2Deg;
            float view = a.headTurn + a.watch * Mathf.Clamp(yaw,-62f,62f);
            float nod = a.headPitch + a.watch * Mathf.Clamp(pitch,-30f,36f);
            turn[4] = Quaternion.Euler(.49f * (a.lean+nod),.48f * (a.yaw+view),a.headTilt*.44f);
            turn[5] = Quaternion.Euler(nod,view,a.headTilt);
            Vector3 head = neck + turn[4] * (rest[5]-rest[4]);
            Arm(Left,-1,at,head,m,p,t,a,local*(pose.LeftHand-pose.Position),pose.LeftReach);
            Arm(Right,1,at,head,m,p,t,a,local*(pose.RightHand-pose.Position),pose.RightReach);
            jaw = Mathf.Clamp01(jaw);
        }

        // The foot travels backwards at precisely the actor's speed during
        // stance. A cubic return gives zero world velocity at lift and landing.
        static Vector3 Contact(int side, in Shape a, float height, out float lift)
        {
            float phase = Mathf.Repeat(a.step + (side < 0 ? 0f : 1f),2f);
            float stance = a.speed == 1f ? .82f : 1.06f;
            float x = Mathf.InverseLerp(stance,2f,phase);
            lift = Mathf.Sin(Mathf.PI*x);
            lift *= lift;
            return a.stride == 0 ? Vector3.zero : a.axis * (a.stride *
                (.5f*stance - phase + 2f*Mathf.SmoothStep(0,1,x))) + Vector3.up*(lift * height);
        }

        Vector3 Foot(int side, int s, in Shape a)
        {
            Vector3 offset = Contact(s,a,.055f + .117f*a.speed,out float lift);
            float drag = s > 0 ? a.injury : 0f;
            if (drag > 0f)
            {
                // The right leg trails, scraping over the floor without
                // taking weight. The other foot and both palms still plant.
                offset = Vector3.Lerp(offset,new Vector3(.105f,0f,.19f+.025f*a.swing),drag);
                lift *= 1f-drag;
            }
            float pitch = 31f * lift + 28f*a.jump + (47f + 17f*a.prone)*a.crawl - 25f*drag;
            float angle = s*(9f + 29f*a.crawl + 46f*drag);
            turn[side+21] = Quaternion.Euler(pitch,angle,0f);
            turn[side+22] = Quaternion.Euler(pitch*.33f,angle,0f);
            Vector3 toe = turn[side+21] * (rest[side+22]-rest[side+21]);
            // Toe joints sit above the contact patch. The skinned pad extends
            // farther below the joint as the ankle rolls onto the front toes.
            float ankle = Mathf.Max(.119f,.030f + a.crawl*(.021f+.007f*a.prone) - toe.y);
            float z = -.044f - a.crawl * (.49f + .19f*a.prone) - .16f*a.jump;
            return new Vector3(s*(.19f + a.spread),ankle + .22f*a.jump,z) + offset;
        }

        Vector3 Hip(int i) => hips + turn[0] * (rest[i+19]-rest[0]);

        void Lower(int i, Vector3 ankle)
        {
            float reach = lengths[i+19] + lengths[i+20] - .004f;
            var d = Hip(i) - ankle;
            float max = Mathf.Sqrt(Mathf.Max(.01f,reach*reach-d.x*d.x-d.z*d.z));
            hips.y -= Mathf.Max(0f,d.y-max);
        }

        void Leg(int i, int s, Vector3 ankle, in Shape a)
        {
            float injury = s > 0 ? a.injury : 0f;
            var pole = new Vector3(s*(.46f + 1.75f*a.crawl),.1f+.55f*injury,1f-2.8f*injury);
            Chain(i+19,Hip(i),ankle,pole);
        }

        // Analytical two-segment IK. A pole in the contact frame keeps the
        // elbow or knee on the same side of the limb as the target moves.
        void Chain(int i, Vector3 origin, Vector3 end, Vector3 pole)
        {
            var upper = rest[i+1]-rest[i];
            var lower = rest[i+2]-rest[i+1];
            float u = lengths[i], l = lengths[i+1];
            Vector3 axis = end-origin;
            float len = axis.magnitude;
            axis = len > .0001f ? axis / len : Vector3.down;
            float d = Mathf.Clamp(len, Mathf.Abs(u-l)+.003f, u+l-.001f);
            float x = (u*u-l*l+d*d)/(2f*d);
            var outer = Vector3.ProjectOnPlane(pole,axis);
            if (outer.sqrMagnitude < .00001f) outer = Vector3.Cross(axis,Vector3.right);
            Vector3 bend = axis*x + outer.normalized * Mathf.Sqrt(Mathf.Max(0f,u*u-x*x));
            turn[i] = Quaternion.FromToRotation(upper,bend);
            turn[i+1] = Quaternion.FromToRotation(turn[i] * lower,axis*d-bend) * turn[i];
        }
    }
}
