using System.Collections.Generic;
using UnityEngine;
using Do = Winda.MarianBehaviour;

namespace Winda
{
    // Where Marian keeps his arms between the big gestures, and the gestures that
    // start from such a stance. A pose depends only on the values passed in, so the
    // cabin and the mirror can sample the same instant. The camera, the print and
    // pointing at a button belong to MarianCameraV2 and MarianHands.
    sealed class MarianArms
    {
        public const int Sides = 0, Camera = 1, Clasp = 2, Behind = 3, Pocket = 4, Rail = 5, Strap = 6;

        // 0 is the imported open hand, 1 a closed fist.
        readonly struct Fingers
        {
            public readonly float index, middle, ring, little, thumb, fold;
            public Fingers(float index, float middle, float ring, float little, float thumb, float fold)
            {
                this.index = index;
                this.middle = middle;
                this.ring = ring;
                this.little = little;
                this.thumb = thumb;
                this.fold = fold;
            }

            public static Fingers Mix(Fingers a, Fingers b, float k) => new Fingers(
                Mathf.Lerp(a.index, b.index, k), Mathf.Lerp(a.middle, b.middle, k),
                Mathf.Lerp(a.ring, b.ring, k), Mathf.Lerp(a.little, b.little, k),
                Mathf.Lerp(a.thumb, b.thumb, k), Mathf.Lerp(a.fold, b.fold, k));
        }

        static readonly Fingers Loose = new Fingers(.13f, .20f, .27f, .33f, .22f, .16f);
        static readonly Fingers Flat = new Fingers(.05f, .06f, .08f, .10f, .12f, .10f);
        static readonly Fingers Cup = new Fingers(.16f, .20f, .24f, .28f, .20f, .25f);
        static readonly Fingers Wrap = new Fingers(.38f, .42f, .46f, .48f, .30f, .30f);
        static readonly Fingers Fist = new Fingers(.80f, .84f, .86f, .88f, .55f, .60f);
        static readonly Fingers Pinch = new Fingers(.42f, .56f, .66f, .74f, .30f, .48f);
        static readonly Fingers Point = new Fingers(.02f, .82f, .88f, .90f, .62f, .55f);

        // A place for one hand, in metres from the neck. X points to the side of the
        // arm, so both arms can share a symmetrical pose. `palm` runs from the wrist
        // to the knuckles, `back` leaves the back of the hand, `elbow` is the side
        // the elbow points to and `via` bends the way there around the body.
        readonly struct Hold
        {
            public readonly Vector3 wrist, palm, back, elbow, via;
            public readonly Fingers fingers;
            public Hold(Vector3 wrist, Vector3 palm, Vector3 back, Vector3 elbow, Vector3 via, Fingers fingers)
            {
                this.wrist = wrist;
                this.palm = palm;
                this.back = back;
                this.elbow = elbow;
                this.via = via;
                this.fingers = fingers;
            }

            public static Hold Mix(Hold a, Hold b, float k) => new Hold(Vector3.Lerp(a.wrist, b.wrist, k),
                Vector3.Slerp(a.palm.normalized, b.palm.normalized, k), Vector3.Slerp(a.back.normalized, b.back.normalized, k),
                Vector3.Slerp(a.elbow.normalized, b.elbow.normalized, k), Vector3.Lerp(a.via, b.via, k), Fingers.Mix(a.fingers, b.fingers, k));
        }

        // The knuckle of the middle finger is this far from the wrist.
        const float Knuckle = .1166f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Hold At(Vector3 knuckle, Vector3 palm, Vector3 back, Vector3 elbow, Vector3 via, Fingers fingers) =>
            new Hold(knuckle - Knuckle * palm.normalized, palm, back, elbow, via, fingers);

        static readonly Hold RightClasp = new Hold(V(.095f, -.412f, .204f), V(-.80f, -.58f, .12f), V(.05f, .1f, 1f),
            V(.96f, -.10f, -.26f), V(.05f, .02f, .12f), Wrap);
        static readonly Hold LeftClasp = new Hold(V(.10f, -.402f, .234f), V(-.85f, -.46f, .02f), V(.1f, .2f, 1f),
            V(.96f, -.10f, -.26f), V(.05f, .02f, .14f), Wrap);
        static readonly Hold RightBehind = new Hold(V(.055f, -.385f, -.178f), V(-.80f, -.58f, -.05f), V(0f, .05f, 1f),
            V(.75f, -.1f, -.65f), V(.06f, .02f, -.16f), Wrap);
        static readonly Hold LeftBehind = new Hold(V(.075f, -.375f, -.205f), V(-.85f, -.46f, .02f), V(0f, .05f, 1f),
            V(.75f, -.1f, -.65f), V(.06f, .02f, -.17f), Wrap);
        static readonly Hold InPocket = new Hold(V(.178f, -.350f, .108f), V(-.82f, -.48f, .22f), V(.3f, .1f, .95f),
            V(.55f, -.15f, -.82f), V(.05f, .06f, .02f), Loose);
        static readonly Hold OnStrap = At(V(.088f, -.195f, .178f), V(-.93f, .12f, -.18f), V(-.15f, .1f, 1f),
            V(.35f, -.92f, -.15f), V(.05f, .05f, .16f), Fist);

        // Close to the grips of MarianCameraV2, which finish the last centimetres.
        static readonly Hold RightCamera = At(V(.086f, -.293f, .250f), V(-.43f, .05f, .80f), V(.80f, .16f, .42f),
            V(.8f, -1.2f, .24f), V(.03f, .01f, .08f), Cup);
        static readonly Hold LeftCamera = At(V(.022f, -.357f, .285f), V(-.83f, -.06f, .56f), V(.06f, -.83f, 0f),
            V(.8f, -1.2f, .24f), V(.03f, .01f, .08f), Cup);

        // The brass rail runs along the mirror wall, 92.5 cm above the floor.
        const float RailX = 1.292f, RailY = .925f, RailZ = .11f;
        Hold OnRail()
        {
            Vector3 Turn(Vector3 v) { v = Quaternion.Inverse(torso) * v; v.x = -v.x; return v; }
            var palm = cabin.TransformDirection(new Vector3(.66f, -.24f, -.71f)).normalized;
            var top = cabin.TransformPoint(RailX, RailY + .040f, RailZ);
            return new Hold(Turn(top - .072f * palm - neck.position), Turn(palm), Turn(cabin.TransformDirection(new Vector3(.18f, 1f, -.12f))),
                V(.75f, .15f, -.6f), V(.06f, .03f, .05f), Wrap);
        }

        sealed class Arm
        {
            public readonly Transform upper, elbow, wrist;
            readonly Transform[,] finger = new Transform[5, 3];
            readonly Quaternion[,] open = new Quaternion[5, 3];
            readonly Vector3[,] hinge = new Vector3[5, 3];
            readonly float side;
            readonly Transform index, middle, little;

            Vector3 shoulder, rest, place, bend;
            float swivel;
            bool moved;
            Quaternion hanging, facing;
            Fingers fingers;

            // What a gesture asks from this hand. The stance keeps the rest of the weight.
            readonly List<(Hold hold, float weight)> asked = new List<(Hold, float)>(2);
            public float Busy { get; private set; }
            public void Ask(Hold hold, float k)
            {
                if (k <= 0f) return;
                asked.Add((hold, k));
                Claim(k);
            }
            public void Claim(float k) => Busy = Mathf.Max(Busy, k);

            public Arm(System.Func<string, Transform> joint, string name)
            {
                side = name == "Right" ? 1f : -1f;
                upper = joint(name + "UpperArm");
                elbow = joint(name + "LowerArm");
                wrist = joint(name + "Hand");
                string[] names = { "Index", "Middle", "Ring", "Little", "Thumb" }, parts = { "Proximal", "Intermediate", "Distal" };
                for (int i = 0; i < 5; ++i)
                    for (int j = 0; j < 3; ++j)
                        finger[i, j] = joint(name + names[i] + parts[j]);
                index = finger[0, 0];
                middle = finger[1, 0];
                little = finger[3, 0];
                var palm = Palm();
                Vector3 back = palm * Vector3.up, across = side * (palm * Vector3.right);   // index → little
                for (int i = 0; i < 5; ++i)
                    for (int j = 0; j < 3; ++j)
                    {
                        var bone = finger[i, j];
                        open[i, j] = bone.localRotation;
                        var line = j < 2 ? finger[i, j + 1].position - bone.position : bone.position - finger[i, j - 1].position;
                        // Fingers close towards the palm, the thumb also across it.
                        var goal = i < 4 ? -back : j == 0 ? -back + .35f * across : -.35f * back + across;
                        hinge[i, j] = Quaternion.Inverse(bone.parent.rotation) * Vector3.Cross(line, goal).normalized;
                    }
            }

            // Z runs to the knuckles, Y leaves the back of the hand.
            public Quaternion Palm()
            {
                var line = middle.position - wrist.position;
                return Quaternion.LookRotation(line, side * Vector3.Cross(index.position - little.position, line));
            }

            Vector3 Mirror(Vector3 v) => new Vector3(side * v.x, v.y, v.z);

            public Vector3 Knuckles => middle.position;

            // Where the thumb and the index finger meet.
            public Vector3 Between => index.position + Palm() * new Vector3(-.005f * side, -.053f, -.001f);

            public void Begin(Vector3 neck, Quaternion torso)
            {
                var local = Quaternion.Inverse(torso);
                shoulder = local * (upper.position - neck);
                rest = place = local * (wrist.position - neck);
                hanging = facing = local * Palm();
                bend = Quaternion.FromToRotation(rest - shoulder, Ahead) *
                    Vector3.ProjectOnPlane(local * (elbow.position - upper.position), rest - shoulder).normalized;
                swivel = 0f;
                fingers = Loose;
                moved = false;
                asked.Clear();
                Busy = 0f;
            }

            // The side of the elbow after the arm swings from a point in front of him to `line`.
            // A hold only turns it further around that line, so the elbow never jumps over.
            // The opposite direction, up behind his back, is out of reach.
            Vector3 Ahead => new Vector3(.35f * side, -.55f, .76f);
            Vector3 Carried(Vector3 line) => Quaternion.FromToRotation(Ahead, line) * bend;

            Quaternion Offered
            {
                get
                {
                    var hand = Quaternion.LookRotation(Vector3.forward, new Vector3(side, 0f, 0f));
                    return Quaternion.Dot(hand, hanging) < 0f ? new Quaternion(-hand.x, -hand.y, -hand.z, -hand.w) : hand;
                }
            }

            // Every hold adds its own way out of the hanging arm. Two of them can
            // overlap while he changes one for another.
            public void Add(Hold hold, float k)
            {
                if (k <= 0f) return;
                moved = true;
                place += 2f * k * (1f - k) * Mirror(hold.via) + k * k * (Mirror(hold.wrist) - rest);
                // Every turn starts from the hanging hand. Otherwise the wrist could choose the
                // other way round halfway between two holds. Fingers pointing straight up are
                // half a turn away, so they go through a hand stretched out in front of him.
                var goal = Quaternion.LookRotation(Mirror(hold.palm), Mirror(hold.back));
                float way = Quaternion.Dot(goal, hanging);
                if (Mathf.Abs(way) < .2f) way = Quaternion.Dot(goal, Offered);
                float same = way < 0f ? -k : k, left = 1f - k;
                facing = new Quaternion(left * facing.x + same * goal.x, left * facing.y + same * goal.y,
                    left * facing.z + same * goal.z, left * facing.w + same * goal.w);
                var line = Mirror(hold.wrist) - shoulder;
                swivel = Mathf.Lerp(swivel, Vector3.SignedAngle(Carried(line), Vector3.ProjectOnPlane(Mirror(hold.elbow), line), line), k);
                fingers = Fingers.Mix(fingers, hold.fingers, k);
            }

            static void Aim(Transform joint, Transform child, Vector3 direction) =>
                joint.rotation = Quaternion.FromToRotation(child.position - joint.position, direction) * joint.rotation;

            // The first of two links, a and b long, that end at `way` and bend towards `pole`.
            static Vector3 First(Vector3 way, float a, float b, Vector3 pole)
            {
                float d = Stretch(way.magnitude, a, b);
                var line = way.normalized;
                float along = (a * a - b * b + d * d) / (2f * d);
                return along * line + Mathf.Sqrt(Mathf.Max(0f, a * a - along * along)) * Vector3.ProjectOnPlane(pole, line).normalized;
            }

            public void Finish(Vector3 neck, Quaternion torso)
            {
                foreach (var part in asked) Add(part.hold, part.weight);
                if (moved)
                {
                    var goal = neck + torso * place;
                    var turned = torso * facing.normalized * Quaternion.Inverse(Palm()) * wrist.rotation;
                    var line = place - shoulder;
                    Aim(upper, elbow, First(goal - upper.position, Vector3.Distance(upper.position, elbow.position),
                        Vector3.Distance(elbow.position, wrist.position), torso * (Quaternion.AngleAxis(swivel, line) * Carried(line))));
                    Aim(elbow, wrist, goal - elbow.position);
                    // The forearm shares the twist, otherwise the cuff wrings like a rag.
                    var turn = turned * Quaternion.Inverse(wrist.rotation);
                    var axis = (wrist.position - elbow.position).normalized;
                    float twist = 2f * Mathf.Rad2Deg * Mathf.Atan2(Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), axis), turn.w);
                    elbow.rotation = Quaternion.AngleAxis(.55f * Mathf.DeltaAngle(0f, twist), axis) * elbow.rotation;
                    wrist.rotation = turned;
                }
                for (int i = 0; i < 5; ++i)
                    for (int j = 0; j < 3; ++j)
                    {
                        float bent = i == 0 ? fingers.index : i == 1 ? fingers.middle : i == 2 ? fingers.ring :
                            i == 3 ? fingers.little : j == 0 ? fingers.fold : fingers.thumb;
                        float range = i == 4 ? (j == 0 ? 42f : 58f) : j == 0 ? 72f : j == 1 ? 88f : 58f;
                        finger[i, j].localRotation = Quaternion.AngleAxis(range * bent, hinge[i, j]) * open[i, j];
                    }
            }

            // Bring one fingertip exactly to a point. The last joint keeps its bend.
            public void Touch(int i, Vector3 point, float k)
            {
                if (k <= 0f) return;
                var palm = Palm();
                Transform p = finger[i, 0], q = finger[i, 1], r = finger[i, 2];
                float a = Vector3.Distance(p.position, q.position), b = Vector3.Distance(q.position, r.position) + (i == 4 ? .026f : .022f);
                var first = First(point - p.position, a, b, palm * (i == 4 ? new Vector3(-.6f * side, 1f, 0f) : new Vector3(0f, .5f, .8f)));
                p.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(q.position - p.position, first), k) * p.rotation;
                q.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(r.position - q.position, point - q.position), k) * q.rotation;
                r.localRotation = Quaternion.Slerp(r.localRotation, open[i, 2], k);
            }
        }

        // How far two links of length a and b really reach. The last centimetres come
        // slower and slower, otherwise the elbow snaps when the arm straightens.
        public static float Stretch(float distance, float a, float b)
        {
            float all = a + b, free = .95f * all;
            if (distance > free) distance = free + (all - free) * (1f - Mathf.Exp((free - distance) / (all - free)));
            return Mathf.Max(distance, Mathf.Abs(a - b) + .0005f);
        }

        // The stance `from` leaves while `stance` arrives. `rightFree` and `leftFree`
        // fall to 0 when a gesture borrows the hand.
        public struct Input
        {
            public int from, stance, gesture;
            public float leaving, coming, rightFree, leftFree, age, weight;
            // Showing a print or a button.
            public MarianHands.Aimed aimed;
        }

        readonly Transform cabin, neck, hips, eyes, axis, crown;
        readonly Arm right, left;
        Quaternion torso;
        // The pocket is shared by a stance and by the things he keeps there.
        Hold inPocket;
        float pocket;
        bool drawing;

        public MarianArms(Transform cabin, Transform[] bones)
        {
            Transform Bone(string name) => System.Array.Find(bones, x => x.name == name);
            this.cabin = cabin;
            neck = Bone("Neck");
            hips = Bone("Hips");
            eyes = Bone("EyeCentre");
            axis = Bone("EyeAxis");
            crown = Bone("EyeUp");
            right = new Arm(Bone, "Right");
            left = new Arm(Bone, "Left");
        }

        // How much each hand holds the camera, for MarianCameraV2.
        public float CarryRight { get; private set; }
        public float CarryLeft { get; private set; }

        // How much a gesture needs either hand at this moment. A stance does not count.
        public float Busy => Mathf.Max(right.Busy, left.Busy);

        // For the things in MarianPocket. `Taken` is 0 in the pocket and 1 in use.
        public float Taken { get; private set; }
        public Vector3 PinchPoint => right.Between;
        public Vector3 RightKnuckle => right.Knuckles;
        public Quaternion RightPalm => right.Palm();
        public Quaternion Body => torso;

        // The body follows the arms, see MarianBody.Sample.
        public static Vector3 Lean(int stance) => stance switch
        {
            Behind => new Vector3(.006f, 0f, 2.2f),
            Pocket => new Vector3(.018f, -1f, -1.2f),
            Rail => new Vector3(-.022f, -3.2f, -.8f),
            Strap => new Vector3(.014f, 0f, 0f),
            Clasp => new Vector3(-.008f, 0f, -.6f),
            _ => Vector3.zero
        };

        public void Sample(Input x)
        {
            var up = (neck.position - hips.position).normalized;
            torso = Quaternion.LookRotation(Vector3.Cross(right.upper.position - left.upper.position, up), up);
            CarryRight = CarryLeft = pocket = Taken = 0f;
            inPocket = InPocket;
            drawing = false;
            right.Begin(neck.position, torso);
            left.Begin(neck.position, torso);
            if (x.weight > 0f) Act(x.gesture, x.age, x.weight);
            if (x.aimed.weight > 0f)
            {
                var local = Quaternion.Inverse(torso);
                right.Ask(new Hold(local * (x.aimed.wrist - neck.position), local * x.aimed.knuckles,
                    local * Vector3.Cross(x.aimed.index, x.aimed.knuckles), local * x.aimed.elbow, V(.06f, .02f, .08f), x.aimed.finger ? Point : Loose), x.aimed.weight);
            }
            Take(x.from, x.leaving * x.rightFree, x.leaving * x.leftFree);
            Take(x.stance, x.coming * x.rightFree, x.coming * x.leftFree);
            right.Add(inPocket, pocket);
            right.Finish(neck.position, torso);
            left.Finish(neck.position, torso);
            if (x.weight > 0f) Touch(x.gesture, x.age, x.weight);
        }

        void Take(int stance, float r, float l)
        {
            // The hand goes straight from its stance to the gesture and back, only from
            // behind his back it has to come round the hip first.
            float still = r;
            r *= stance == Behind ? 1f - Ease(right.Busy, 0f, .55f) : 1f - right.Busy * right.Busy;
            l *= stance == Behind ? 1f - Ease(left.Busy, 0f, .55f) : 1f - left.Busy * left.Busy;
            switch (stance)
            {
                case Camera:
                    right.Add(RightCamera, r);
                    left.Add(LeftCamera, l);
                    // The exact grip only once the hand is almost there.
                    CarryRight = Mathf.Max(CarryRight, r * r * r * r);
                    CarryLeft = Mathf.Max(CarryLeft, l * l * l * l);
                    break;
                // Clasped hands let go together.
                case Clasp: right.Add(RightClasp, Mathf.Min(r, l)); left.Add(LeftClasp, Mathf.Min(r, l)); break;
                case Behind: right.Add(RightBehind, r); left.Add(LeftBehind, l); break;
                // A hand that is already in the pocket does not leave it to reach for the key.
                case Pocket: pocket = Mathf.Max(pocket, drawing ? still : r); break;
                case Rail: left.Add(OnRail(), l); break;
                case Strap: right.Add(OnStrap, r); break;
            }
        }

        static float Ease(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Pulse(float t, float a, float b, float c, float d) => Ease(t, a, b) * (1f - Ease(t, c, d));
        static float Wave(float t, float rate) => Mathf.Sin(2f * Mathf.PI * rate * t);

        // Measured from his eyes: X to his right, Y up, Z ahead.
        Quaternion Face => Quaternion.LookRotation(axis.position - eyes.position, crown.position - eyes.position);
        Vector3 OnFace(float x, float y, float z) => eyes.position + Face * new Vector3(x, y, z);
        Vector3 OnBody(float x, float y, float z) => neck.position + torso * new Vector3(x, y, z);

        // The right hand near the face. `knuckle`, `palm` and `back` move with the head.
        Hold AtFace(Vector3 knuckle, Vector3 palm, Vector3 back, Vector3 elbow, Vector3 via, Fingers fingers)
        {
            var local = Quaternion.Inverse(torso);
            var face = local * Face;
            palm = palm.normalized;
            return new Hold(local * (eyes.position - neck.position) + face * (knuckle - Knuckle * palm),
                face * palm, face * back, elbow, via, fingers);
        }

        void Act(int id, float u, float w)
        {
            switch (id)
            {
                case Do.Yawn:
                    // The palm covers the mouth, the fingers run across the cheek.
                    right.Ask(AtFace(V(-.004f, -.086f, .055f), V(-.76f, .64f, -.10f), V(.12f, .05f, 1f),
                        V(.55f, -.85f, .15f), V(.04f, .02f, .15f), Cup), w * Pulse(u, .02f, .86f, 2.36f, 3.24f));
                    break;
                case Do.Throat:
                    right.Ask(AtFace(V(-.004f, -.058f, .066f), V(-.80f, .58f, .02f), V(.60f, .78f, .10f),
                        V(.6f, -.8f, .1f), V(.03f, .02f, .14f), Fist), w * Pulse(u, 0f, .66f, 1.38f, 2.14f));
                    break;
                case Do.Cough:
                    Elbow(w * Pulse(u, 0f, .60f, 1.34f, 2.12f));
                    break;
                case Do.Moustache:
                    float slide = Slide(u);
                    right.Ask(AtFace(V(.020f - .004f * slide, -.088f - .005f * slide, .092f), V(-.80f, .55f, -.15f), V(.10f, -.10f, 1f),
                        V(.6f, -.8f, .1f), V(.03f, .02f, .15f), Pinch), w * Pulse(u, 0f, .70f, 1.55f, 2.36f));
                    break;
                case Do.Key:
                    float jingle = Wave(u, 3.1f) * Pulse(u, 2.02f, 2.2f, 2.7f, 3.0f);
                    Draw(At(V(.150f, -.130f + .006f * jingle, .265f), V(-.62f, .34f + .10f * jingle, .70f), V(.42f, .88f, -.18f),
                        V(.6f, -.75f, -.25f), Vector3.zero, Pinch), w * Pulse(u, 1.12f, 1.95f, 3.55f, 4.32f), w * Pulse(u, 0f, .82f, 4.5f, 5.2f));
                    break;
                case Do.Cloth:
                    float across = Ease(u, 1.75f, 2.45f), over = Ease(u, 2.45f, 3.15f);
                    var wipe = Vector3.Lerp(Vector3.Lerp(V(.066f, .038f, -.006f), V(-.040f, .060f, .022f), across), V(.022f, .118f, -.052f), over);
                    var skin = Vector3.Slerp(Vector3.Slerp(V(.75f, .15f, .65f), V(-.35f, .35f, 1f).normalized, across), V(.15f, 1f, .25f).normalized, over);
                    Draw(AtFace(wipe + .020f * skin, V(-.80f, .42f - .3f * over, -.18f - .5f * over), skin,
                        V(.85f, -.25f, .45f), Vector3.zero, Flat), w * Pulse(u, 1.02f, 1.80f, 3.2f, 4.32f), w * Pulse(u, 0f, .82f, 4.5f, 5.2f));
                    break;
                case Do.Rub:
                    float slip = .022f * Wave(u - .8f, 2.5f) * Pulse(u, .75f, 1f, 2.15f, 2.4f), blow = Pulse(u, 2.2f, 2.65f, 3.02f, 3.5f);
                    for (int i = -1; i < 2; i += 2)
                    {
                        var rub = V(-.30f, .42f, .86f);
                        var palms = Hold.Mix(At(V(.014f, -.145f, .275f) + i * slip * rub, rub, V(1f, .10f, .25f), V(.75f, -.65f, .1f), V(.02f, .02f, .10f), Flat),
                            At(V(.020f, .070f, .232f), V(-.12f, .97f, -.05f), V(1f, .05f, .55f), V(.75f, -.65f, .1f), V(.02f, .02f, .10f), Cup), blow);
                        (i > 0 ? right : left).Ask(palms, w * Pulse(u, .05f, .88f, 3.05f, 3.9f));
                    }
                    break;
                case Do.Nape:
                    float scratch = Wave(u, 2.9f) * Pulse(u, .85f, 1.05f, 1.95f, 2.2f);
                    right.Ask(At(V(.035f, .070f + .012f * scratch, -.098f), V(-.76f, -.10f - .16f * scratch, -.62f), V(.25f, .35f, -.9f),
                        V(.55f, .72f, .42f), V(.02f, .50f, .20f), Wrap), w * Pulse(u, 0f, .95f, 2.15f, 3.15f));
                    break;
                case Do.Spine:
                    right.Ask(At(V(.085f, -.385f, -.160f), V(-.86f, -.42f, -.22f), V(.12f, .10f, -1f),
                        V(.8f, .05f, -.6f), V(.10f, .03f, -.10f), Flat), w * Pulse(u, 0f, .82f, 2.6f, 3.5f));
                    break;
                case Do.Listen:
                    right.Ask(At(V(.190f, .055f, .190f), V(-.06f, .97f, .20f), V(.72f, .10f, -.55f),
                        V(.4f, -.9f, -.15f), V(.06f, .02f, .14f), Point), w * Pulse(u, .42f, 1.24f, 3.2f, 4.2f));
                    break;
                case Do.Collar:
                    float tug = Tug(u);
                    right.Ask(At(V(.040f + .012f * tug, -.045f - .004f * Mathf.Abs(tug), .150f), V(-.30f, .86f, -.40f), V(.30f, .35f, .88f),
                        V(.62f, -.75f, .05f), V(.04f, .02f, .14f), Pinch), w * Pulse(u, 0f, .74f, 2.0f, 2.9f));
                    break;
                case Do.Ask:
                    right.Ask(At(V(.275f, -.235f, .215f), V(.10f, .12f, .98f), V(.12f, -1f, .10f),
                        V(.55f, -.75f, -.35f), V(.02f, 0f, .08f), Loose), w * Pulse(u, .15f, .80f, 1.75f, 2.75f));
                    break;
                case Do.Farewell:
                    float flick = Wave(u, 1.9f) * Pulse(u, .60f, .78f, 1.55f, 1.75f);
                    right.Ask(At(V(.275f + .022f * flick, .070f, .085f), V(.10f + .30f * flick, .98f, -.05f), V(.2f, 0f, 1f),
                        V(.7f, -.7f, -.1f), V(.08f, .02f, .12f), Flat), w * Pulse(u, 0f, .72f, 1.7f, 2.5f));
                    break;
            }
        }

        // Something taken out of the pocket. `out_` leads the hand from there to the place
        // where he uses the thing, `k` is the reach to the pocket and back.
        void Draw(Hold use, float out_, float k)
        {
            inPocket = Hold.Mix(InPocket, use, out_);
            inPocket = new Hold(inPocket.wrist + 4f * out_ * (1f - out_) * V(.045f, .01f, .05f), inPocket.palm, inPocket.back,
                inPocket.elbow, InPocket.via, inPocket.fingers);
            pocket = k;
            Taken = k * out_;
            drawing = true;
            right.Claim(k);
        }

        static float Slide(float u) => Pulse(u, .72f, 1.42f, 1.56f, 2.2f);
        public static float Tug(float u) => Wave(u - .8f, 1.15f) * Pulse(u, .74f, 1.0f, 1.8f, 2.1f);

        // Fingertips that have to meet the skin or the collar.
        void Touch(int id, float u, float w)
        {
            switch (id)
            {
                case Do.Moustache:
                    float k = w * Pulse(u, .56f, .82f, 1.5f, 1.74f), slide = Slide(u);
                    right.Touch(0, OnFace(-.008f - .028f * slide, -.056f - .006f * slide, .042f - .011f * slide), k);
                    right.Touch(4, OnFace(.016f + .024f * slide, -.060f - .006f * slide, .042f - .011f * slide), k);
                    break;
                case Do.Key:
                    k = w * Pulse(u, .8f, 1.0f, 4.3f, 4.5f);
                    right.Touch(0, right.Between, k);
                    right.Touch(4, right.Between, k);
                    break;
                case Do.Collar:
                    k = w * Pulse(u, .55f, .82f, 1.95f, 2.2f);
                    float tug = Tug(u);
                    right.Touch(0, OnBody(.030f + .012f * tug, .016f, .092f), k);
                    right.Touch(4, OnBody(.046f + .012f * tug, .006f, .100f), k);
                    break;
            }
        }

        // He coughs into the bend of the arm, so the elbow is the contact point.
        void Elbow(float k)
        {
            if (k <= 0f) return;
            var local = Quaternion.Inverse(torso);
            float a = Vector3.Distance(right.upper.position, right.elbow.position), b = Vector3.Distance(right.elbow.position, right.wrist.position);
            var shoulder = local * (right.upper.position - neck.position);
            var first = local * (OnFace(0f, -.064f, .025f) - neck.position) + V(.022f, 0f, .055f) - shoulder;
            var palm = V(-1f, -.24f, -.48f);
            right.Ask(new Hold(shoulder + a * first.normalized + b * V(-.90f, -.39f, -.19f).normalized, palm,
                Vector3.Cross(Vector3.up, palm), first, V(.03f, .02f, .10f), Loose), k);
        }
    }
}
