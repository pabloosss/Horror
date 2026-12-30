using UnityEngine;

namespace Winda
{
    // The head, the shoulders and the face of a gesture, added to the freshly sampled
    // ride pose. MarianArms moves the hands afterwards, so they follow the face.
    sealed class MarianIdle
    {
        readonly Transform eyes, axis, head, neck, hips, left, right, upper, other;

        // Contact is the share of the look that belongs to the operator's eyes.
        public float Smile, Blink, Open, BrowUp, Frown, GazeY, GazeX, Contact;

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
            head = Find("Head");
            neck = Find("Neck");
            hips = Find("Hips");
            left = Find("LeftShoulder");
            right = Find("RightShoulder");
            other = Find("LeftUpperArm");
            upper = Find("RightUpperArm");
        }

        void Neutral() => Smile = Blink = Open = BrowUp = Frown = GazeX = GazeY = Contact = 0f;

        public void Sample(int id, float u, Vector3 viewer, float weight)
        {
            Neutral();
            if (weight <= 0f || !eyes || !axis || !head || !neck || !hips || !other || !upper) return;
            var up = (neck.position - hips.position).normalized;
            var front = Vector3.Cross(upper.position - other.position, up).normalized;
            var side = Vector3.Cross(up, front);
            void Tilt(float dip, float lean = 0f, float turn = 0f)
            {
                dip *= weight; lean *= weight; turn *= weight;
                var q = Quaternion.AngleAxis(turn, up) * Quaternion.AngleAxis(lean, front)
                      * Quaternion.AngleAxis(dip, side);
                neck.rotation = Quaternion.Slerp(Quaternion.identity, q, .44f) * neck.rotation;
                head.rotation = Quaternion.Slerp(Quaternion.identity, q, .56f) * head.rotation;
            }
            void Shrug(float degrees)
            {
                degrees *= weight;
                if (left) left.rotation = Quaternion.AngleAxis(-degrees, front) * left.rotation;
                if (right) right.rotation = Quaternion.AngleAxis(degrees, front) * right.rotation;
            }
            // Towards the operator with the neck and the head, no further than is comfortable.
            void Turn(float share)
            {
                var aim = Quaternion.FromToRotation(axis.position - eyes.position, viewer - eyes.position);
                aim = Quaternion.RotateTowards(Quaternion.identity, aim, 42f);
                neck.rotation = Quaternion.Slerp(Quaternion.identity, aim, .4f * share * weight) * neck.rotation;
                head.rotation = Quaternion.Slerp(Quaternion.identity, aim, .6f * share * weight) * head.rotation;
            }
            switch (id)
            {
                case MarianBehaviour.Yawn:
                    float inhale = Pulse(u, .1f, 1.25f, 1.68f, 2.84f);
                    Open = .96f * Pulse(u, .48f, 1.34f, 1.96f, 2.63f);
                    Blink = .95f * Pulse(u, .68f, 1.15f, 2.11f, 2.63f);
                    BrowUp = .37f * inhale;
                    Tilt(-12f * inhale + 6f * Pulse(u, 2f, 2.7f, 2.75f, 3.28f));
                    Shrug(6f * inhale);
                    break;
                case MarianBehaviour.Throat:
                    float catchBreath = Pulse(u, .05f, .5f, 1.3f, 2f);
                    float clear = Pulse(u, .62f, .75f, .78f, .99f) + .65f * Pulse(u, .99f, 1.11f, 1.15f, 1.46f);
                    Frown = .44f * catchBreath;
                    Blink = .56f * clear;
                    Open = .23f * clear;
                    Tilt(8f * clear - 3f * catchBreath);
                    Shrug(4f * catchBreath);
                    break;
                case MarianBehaviour.Sigh:
                    float lift = Pulse(u, 0f, .65f, .79f, 1.8f);
                    float release = Pulse(u, .74f, 1.48f, 1.7f, 2.45f);
                    Shrug(11f * lift - 4f * release);
                    Tilt(-7f * lift + 13f * release);
                    GazeY = -.58f * release;
                    Blink = .86f * Pulse(u, .53f, .84f, 1.04f, 1.42f);
                    Open = .32f * Pulse(u, .67f, .89f, 1.45f, 2.03f);
                    break;
                case MarianBehaviour.Cough:
                    float cover = Pulse(u, .02f, .58f, 1.34f, 2.08f);
                    float cough = Pulse(u, .55f, .68f, .73f, .96f) + .82f * Pulse(u, .96f, 1.09f, 1.13f, 1.42f);
                    Shrug(9f * cover);
                    Tilt(17f * cover + 10f * cough, -6f * cover, 26f * cover);
                    Frown = .54f * cover;
                    Blink = .22f * cover + .78f * cough;
                    Open = .46f * cough;
                    break;
                case MarianBehaviour.Moustache:
                    float brush = Pulse(u, 0f, .68f, 1.42f, 2.18f);
                    float slide = Pulse(u, .71f, 1.37f, 1.51f, 2.1f);
                    GazeY = -.33f * brush;
                    Frown = .26f * brush;
                    Tilt(4f * brush, -4f * slide);
                    break;
                case MarianBehaviour.Stretch:
                    float a = Pulse(u, 0f, .7f, .95f, 1.73f);
                    float b = Pulse(u, 1.5f, 2.21f, 2.4f, 3.16f);
                    Tilt(10f * Pulse(u, .86f, 1.47f, 1.61f, 2.23f), 18f * a - 15f * b, 7f * (b - a));
                    Shrug(-5f * (a + b));
                    Blink = .76f * Pulse(u, .31f, .56f, .85f, 1.25f);
                    Frown = .37f * (a + b);
                    break;
                case MarianBehaviour.Look:
                    float look = Pulse(u, .08f, .58f, 1.45f, 2.25f);
                    Turn(look);
                    Contact = Pulse(u, 0f, .13f, 1.52f, 1.98f);
                    GazeY = (.21f * look - .67f * Pulse(u, 1.45f, 1.67f, 1.98f, 2.5f));
                    BrowUp = .48f * Pulse(u, .08f, .45f, .66f, 1.35f);
                    Smile = .43f * Pulse(u, .45f, 1.04f, 1.49f, 2.26f);
                    Tilt(7f * Pulse(u, 1.66f, 2.01f, 2.1f, 2.54f));
                    break;
                case MarianBehaviour.Key:
                    // The number on the tag, then straight ahead again.
                    float read = Pulse(u, 1.02f, 1.78f, 3.4f, 4.1f);
                    Tilt(16f * read, -3f * read, 14f * read);
                    GazeY = -.60f * read;
                    GazeX = -.34f * read;
                    BrowUp = .32f * Pulse(u, 1.62f, 1.95f, 2.3f, 3f);
                    Smile = .22f * Pulse(u, 2.4f, 2.9f, 3.5f, 4.3f);
                    break;
                case MarianBehaviour.Rub:
                    float cold = Pulse(u, .1f, .8f, 3f, 3.8f), blow = Pulse(u, 2.3f, 2.62f, 3f, 3.35f);
                    Tilt(6f * cold + 9f * blow);
                    Shrug(7f * cold);
                    GazeY = -.42f * cold;
                    Open = .20f * blow;
                    Blink = .42f * blow;
                    break;
                case MarianBehaviour.Nape:
                    float itch = Pulse(u, .1f, .85f, 2.15f, 2.95f);
                    Tilt(15f * itch, 6f * itch, -9f * itch);
                    GazeY = -.45f * itch;
                    Frown = .20f * itch;
                    Blink = .46f * Pulse(u, .9f, 1.12f, 1.9f, 2.2f);
                    break;
                case MarianBehaviour.Spine:
                    float ache = Pulse(u, .35f, 1.35f, 2.05f, 3.1f);
                    Tilt(-8f * ache + 5f * Pulse(u, 2.3f, 2.95f, 3f, 3.6f), 3f * ache);
                    Frown = .62f * ache;
                    Blink = .72f * Pulse(u, .95f, 1.3f, 1.95f, 2.35f);
                    Open = .24f * Pulse(u, 1.25f, 1.6f, 2f, 2.7f);
                    break;
                case MarianBehaviour.Cloth:
                    float dab = Pulse(u, 1.15f, 1.8f, 3.1f, 3.8f);
                    Tilt(-7f * dab + 9f * Pulse(u, 2.5f, 3.05f, 3.2f, 3.9f), 0f, 4f * dab);
                    Blink = .82f * Pulse(u, 1.6f, 1.82f, 2.4f, 2.7f);
                    BrowUp = .38f * dab;
                    Open = .12f * Pulse(u, 2.6f, 2.95f, 3.2f, 3.9f);
                    GazeY = -.5f * Pulse(u, 3.2f, 3.45f, 3.95f, 4.4f);
                    break;
                case MarianBehaviour.Listen:
                    // Something moved in the shaft. The eyes follow it along the ceiling.
                    float heard = Pulse(u, .05f, .55f, 2.9f, 3.7f), ask = Pulse(u, 2.85f, 3.35f, 3.9f, 4.5f);
                    Tilt(-10f * heard, 9f * heard, 5f * heard);
                    GazeY = .62f * heard * (1f - ask);
                    GazeX = heard * (1f - ask) * (.42f - .84f * Ease(u - 1.3f, 1.3f));
                    BrowUp = .56f * heard;
                    Open = .10f * heard;
                    Turn(.55f * ask);
                    Contact = Pulse(u, 2.8f, 2.95f, 3.9f, 4.4f);
                    break;
                case MarianBehaviour.Rock:
                    float ease = Pulse(u, .2f, .9f, 3f, 3.7f);
                    Tilt(-4f * ease, 2.5f * ease);
                    Smile = .18f * ease;
                    GazeY = .24f * ease;
                    break;
                case MarianBehaviour.Collar:
                    float tight = Pulse(u, .15f, .74f, 2f, 2.7f), tug = MarianArms.Tug(u);
                    Tilt(-9f * tight, -5f * tug, 5f * tug);
                    Frown = .28f * tight;
                    GazeY = .22f * tight;
                    Blink = .5f * Pulse(u, 1.02f, 1.12f, 1.2f, 1.4f);
                    break;
                case MarianBehaviour.Ask:
                    // Chin up, eyebrows up: "well, what is it?"
                    float why = Pulse(u, .1f, .62f, 1.9f, 2.7f);
                    Turn(why);
                    Contact = Pulse(u, 0f, .13f, 1.95f, 2.4f);
                    Tilt(-9f * Pulse(u, .55f, .84f, 1.2f, 1.75f), 4f * why);
                    BrowUp = .88f * Pulse(u, .4f, .72f, 1.7f, 2.4f);
                    Open = .07f * why;
                    break;
            }
            Smile *= weight; Blink *= weight; Open *= weight;
            BrowUp *= weight; Frown *= weight; GazeY *= weight; GazeX *= weight; Contact *= weight;
        }

        static float Ease(float t, float length) => Mathf.SmoothStep(0f, 1f, t / length);
        static float Pulse(float t, float a, float b, float c, float d)
            => Ease(t - a, b - a) * Ease(d - t, d - c);
    }
}
