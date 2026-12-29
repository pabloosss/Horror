using UnityEngine;

namespace Winda
{
    // An additive pass on the freshly sampled ride pose, before facial blend shapes.
    // The lift clock and player sight line are shared with the mirror.
    sealed class MarianIdle
    {
        enum Motion { None, Yawn, Throat, Sigh, Cough, Moustache, Stretch, Look }
        static readonly float[] Length = { 0f, 3.28f, 1.26f, 2.45f, 1.96f, 2.18f, 3.16f, 2.54f };
        readonly Transform eyes, axis, eyeUp, head, neck, hips;
        readonly Transform left, right, upper, elbow, hand, index, middle, little, other;
        readonly Transform[,] fingers = new Transform[4, 3];
        Motion motion;
        float start, due, watching, away, last;
        int count;
        bool answered, queued;

        public float Smile, Blink, Open, BrowUp, Frown, GazeY, GazeX;
        public bool Active => motion != Motion.None;
        public bool Testing { get; private set; }

        public MarianIdle(Transform model)
        {
            var bones = model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name)
            {
                foreach (var b in bones) if (b.name == name) return b;
                return null;
            }
            eyes = Find("EyeCentre");
            axis = Find("EyeAxis");
            eyeUp = Find("EyeUp");
            head = Find("Head");
            neck = Find("Neck");
            hips = Find("Hips");
            left = Find("LeftShoulder");
            right = Find("RightShoulder");
            other = Find("LeftUpperArm");
            upper = Find("RightUpperArm");
            elbow = Find("RightLowerArm");
            hand = Find("RightHand");
            var names = new[] { "Index", "Middle", "Ring", "Little" };
            for (int i = 0; i < names.Length; ++i)
            {
                string prefix = "Right" + names[i];
                fingers[i, 0] = Find(prefix + "Proximal");
                fingers[i, 1] = Find(prefix + "Intermediate");
                fingers[i, 2] = Find(prefix + "Distal");
            }
            index = fingers[0, 0];
            middle = fingers[1, 0];
            little = fingers[3, 0];
            Clear();
        }

        void Neutral() => Smile = Blink = Open = BrowUp = Frown = GazeX = GazeY = 0f;

        public void Clear()
        {
            Neutral();
            Testing = answered = queued = false;
            motion = Motion.None;
            start = away = watching = last = due = -1f;
            count = 0;
        }

        // A reflection may become visible partway through a reach. Copy only
        // the decision and its timing, then pose the second skeleton locally.
        public void CopyTiming(MarianIdle original)
        {
            motion = original.motion;
            start = original.start;
            due = original.due;
            watching = original.watching;
            away = original.away;
            last = original.last;
            count = original.count;
            answered = original.answered;
            queued = original.queued;
            Testing = original.Testing;
        }

        // K / 24 uses the same clips as normal play. A busy passenger can
        // finish his line before the requested gesture begins.
        public void Trigger(int action, float t)
        {
            if (action < 1 || action >= Length.Length) return;
            Testing = queued = true;
            last = -1f;
            motion = (Motion)action;
            start = t;
        }

        public void Sample(float t, int trip, Vector3 viewer, Vector3 forward, bool available)
        {
            if (t < last) Clear();
            Neutral();
            if (!eyes || !axis || !head || !neck || !hips || !other || !upper)
            {
                Clear();
                return;
            }
            if (t != last) Advance(t, trip, viewer, forward, available);
            if (!available || !Active || queued) return;

            float u = t - start;
            var up = (neck.position - hips.position).normalized;
            var front = Vector3.Cross(upper.position - other.position, up).normalized;
            var side = Vector3.Cross(up, front);
            void Tilt(float dip, float lean = 0f, float turn = 0f)
            {
                var q = Quaternion.AngleAxis(turn, up) * Quaternion.AngleAxis(lean, front)
                      * Quaternion.AngleAxis(dip, side);
                neck.rotation = Quaternion.Slerp(Quaternion.identity, q, .44f) * neck.rotation;
                head.rotation = Quaternion.Slerp(Quaternion.identity, q, .56f) * head.rotation;
            }
            void Shrug(float degrees)
            {
                if (left) left.rotation = Quaternion.AngleAxis(-degrees, front) * left.rotation;
                if (right) right.rotation = Quaternion.AngleAxis(degrees, front) * right.rotation;
            }
            switch (motion)
            {
                case Motion.Yawn:
                    float inhale = Pulse(u, .1f, 1.25f, 1.68f, 2.84f);
                    Open = .96f * Pulse(u, .48f, 1.34f, 1.96f, 2.63f);
                    Blink = .95f * Pulse(u, .68f, 1.15f, 2.11f, 2.63f);
                    BrowUp = .37f * inhale;
                    Tilt(-12f * inhale + 6f * Pulse(u, 2f, 2.7f, 2.75f, 3.28f));
                    Shrug(6f * inhale);
                    Reach(Pulse(u, .04f, .82f, 2.48f, 3.26f), up, side, front, 0f);
                    break;
                case Motion.Throat:
                    float catchBreath = Pulse(u, 0f, .29f, .36f, 1.15f);
                    float clear = Pulse(u, .22f, .35f, .38f, .59f) + .65f * Pulse(u, .59f, .71f, .75f, 1.06f);
                    Frown = .44f * catchBreath;
                    Blink = .56f * clear;
                    Open = .23f * clear;
                    Tilt(8f * clear - 3f * catchBreath);
                    Shrug(4f * catchBreath);
                    break;
                case Motion.Sigh:
                    float lift = Pulse(u, 0f, .65f, .79f, 1.8f);
                    float release = Pulse(u, .74f, 1.48f, 1.7f, 2.45f);
                    Shrug(8f * lift - 3f * release);
                    Tilt(-6f * lift + 9f * release);
                    GazeY = -.58f * release;
                    Blink = .86f * Pulse(u, .53f, .84f, 1.04f, 1.42f);
                    Open = .32f * Pulse(u, .67f, .89f, 1.45f, 2.03f);
                    break;
                case Motion.Cough:
                    float cover = Pulse(u, .02f, .51f, 1.26f, 1.96f);
                    float cough = Pulse(u, .48f, .61f, .66f, .89f) + .82f * Pulse(u, .89f, 1.02f, 1.06f, 1.35f);
                    Shrug(9f * cover);
                    Tilt(17f * cover + 10f * cough, -6f * cover, 26f * cover);
                    Frown = .54f * cover;
                    Blink = .22f * cover + .78f * cough;
                    Open = .46f * cough;
                    Reach(cover, up, side, front, 0f);
                    break;
                case Motion.Moustache:
                    float brush = Pulse(u, 0f, .68f, 1.42f, 2.18f);
                    float slide = Pulse(u, .71f, 1.37f, 1.51f, 2.1f);
                    GazeY = -.33f * brush;
                    Frown = .26f * brush;
                    Tilt(4f * brush, -4f * slide);
                    Reach(brush, up, side, front, slide);
                    break;
                case Motion.Stretch:
                    float a = Pulse(u, 0f, .7f, .95f, 1.73f);
                    float b = Pulse(u, 1.5f, 2.21f, 2.4f, 3.16f);
                    Tilt(10f * Pulse(u, .86f, 1.47f, 1.61f, 2.23f), 18f * a - 15f * b, 7f * (b - a));
                    Shrug(-5f * (a + b));
                    Blink = .76f * Pulse(u, .31f, .56f, .85f, 1.25f);
                    Frown = .37f * (a + b);
                    break;
                case Motion.Look:
                    float fade = !Testing && away >= 0f ? 1f - Ease(t - away, .36f) : 1f;
                    float look = fade * Pulse(u, .08f, .58f, 1.45f, 2.25f);
                    var toPlayer = viewer - eyes.position;
                    var aim = Quaternion.FromToRotation(axis.position - eyes.position, toPlayer);
                    aim = Quaternion.RotateTowards(Quaternion.identity, aim, 42f);
                    neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .4f * look) * neck.rotation;
                    head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .6f * look) * head.rotation;
                    GazeX = fade * Mathf.Clamp(2f * Vector3.Dot(side, toPlayer.normalized), -1f, 1f)
                          * Pulse(u, 0f, .13f, .23f, .71f);
                    GazeY = fade * (.21f * look - .67f * Pulse(u, 1.45f, 1.67f, 1.98f, 2.5f));
                    BrowUp = .48f * fade * Pulse(u, .08f, .45f, .66f, 1.35f);
                    Smile = .43f * fade * Pulse(u, .45f, 1.04f, 1.49f, 2.26f);
                    Tilt(7f * fade * Pulse(u, 1.66f, 2.01f, 2.1f, 2.54f));
                    break;
            }
        }

        void Advance(float t, int trip, Vector3 viewer, Vector3 forward, bool available)
        {
            last = t;
            if (due < 0f) due = 6.4f + 1.17f * (trip % 5);
            bool seen = Vector3.Dot((eyes.position - viewer).normalized, forward.normalized) > .994f;
            if (!seen)
            {
                if (away < 0f) away = t;
                if (t - away > .35f) answered = false;
            }
            else away = -1f;
            // Keep measuring through a camera check. Wait for a free pose
            // before reacting, even when individual gaps are shorter than 3 s.
            if (!seen) watching = -1f;
            else if (watching < 0f) watching = t;
            if (!available)
            {
                if (queued) start = t;
                else if (Active) Finish(t, trip);
                return;
            }

            queued = false;
            if (Active && t - start >= Length[(int)motion]) Finish(t, trip);
            if (!Active)
            {
                if (!answered && watching >= 0f && t - watching >= 3.1f)
                {
                    motion = Motion.Look;
                    answered = true;
                }
                else if (t >= due && (watching < 0f || answered))
                {
                    motion = (Motion)(1 + (trip + 5 * count++) % 6);
                }
                else return;
                start = t;
            }
        }

        void Finish(float t, int trip)
        {
            motion = Motion.None;
            Testing = false;
            watching = -1f;
            due = t + 11.6f + 1.43f * ((trip + count) % 4);
        }

        static float Ease(float t, float length) => Mathf.SmoothStep(0f, 1f, t / length);
        static float Pulse(float t, float a, float b, float c, float d)
            => Ease(t - a, b - a) * Ease(d - t, d - c);

        static void Aim(Transform joint, Transform child, Vector3 target, float weight)
        {
            var swing = Quaternion.FromToRotation(child.position - joint.position, target);
            joint.rotation = Quaternion.Slerp(Quaternion.identity, swing, weight) * joint.rotation;
        }

        // Follow the moving face in metres, rotating bones only. During a cough
        // the elbow itself is the contact point. The other gestures solve the
        // wrist first, with a low outward elbow to clear the coat and camera.
        void Reach(float w, Vector3 up, Vector3 side, Vector3 front, float slide)
        {
            if (w <= 0f || !elbow || !hand || !middle || !index || !little) return;
            var normal = (axis.position - eyes.position).normalized;
            var vertical = eyeUp ? (eyeUp.position - eyes.position).normalized : up;
            var lateral = Vector3.Cross(vertical, normal);
            var mouth = eyes.position - .064f * vertical + .025f * normal;
            var palm = Quaternion.LookRotation(middle.position - hand.position, index.position - little.position);
            bool brush = motion == Motion.Moustache;
            var path = brush ? (.59f * vertical - .81f * lateral) : (vertical - .2f * lateral).normalized;
            var goal = Quaternion.LookRotation(path, Vector3.Cross(path, normal));
            if (brush) goal = Quaternion.AngleAxis(47f, path) * goal;
            Vector3 first, second;
            if (motion == Motion.Cough)
            {
                first = mouth + .055f * front + .022f * side - upper.position;
                second = -.90f * side - .39f * up - .19f * front;
                path = (-side - .24f * up - .48f * front).normalized;
                goal = Quaternion.LookRotation(path, up);
            }
            else
            {
                var correction = goal * Quaternion.Inverse(palm);
                float reachIndex = fingers[0, 2]
                    ? (fingers[0, 2].position - index.position).magnitude + .017f : .078f;
                var wrist = brush
                    ? mouth + (.052f * slide - .01f) * lateral + .012f * vertical + .019f * normal
                        - reachIndex * path - correction * (index.position - hand.position)
                    : mouth + .044f * normal - correction * (middle.position - hand.position);
                var reach = wrist + (1f - w) * (.13f * front + .08f * side) - upper.position;
                float a = (elbow.position - upper.position).magnitude;
                float b = (hand.position - elbow.position).magnitude;
                float d = Mathf.Clamp(reach.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
                float along = (a * a + d * d - b * b) / (2f * d);
                var dir = reach.normalized;
                var bend = Vector3.ProjectOnPlane(.69f * side - up + .54f * front, dir).normalized;
                first = along * dir + Mathf.Sqrt(Mathf.Max(0f, a * a - along * along)) * bend;
                second = d * dir - first;
            }
            var rotation = goal * Quaternion.Inverse(palm) * hand.rotation;
            Aim(upper, elbow, first, w);
            Aim(elbow, hand, second, w);
            hand.rotation = Quaternion.Slerp(hand.rotation, rotation, w);
            for (int i = 0; i < 4; ++i)
            {
                var p = fingers[i, 0];
                var q = fingers[i, 1];
                var r = fingers[i, 2];
                if (!p || !q || !r) continue;
                if (brush && i > 0)
                {
                    var curl = -(goal * Vector3.right);
                    Aim(p, q, .48f * path + curl, w);
                    Aim(q, r, -.95f * path + curl, w);
                }
                else
                {
                    Aim(p, q, path, w);
                    Aim(q, r, path - (brush ? .05f : .19f) * normal, w);
                }
            }
        }
    }
}
