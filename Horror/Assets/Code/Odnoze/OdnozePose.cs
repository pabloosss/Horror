using UnityEngine;
using static UnityEngine.Mathf;

namespace Winda
{
    // All coordinates are in metres around the centre of the lift doorway.
    // Bones are independent frames. The fingertips stay on the wall as the
    // shoulders advance, even when the head is turning the other way.
    sealed class OdnozePose
    {
        public const int Body = 0, Skull = 1, LeftJaw = 2, RightJaw = 3;
        public const int Neck = 4, Links = 12, Arm = Neck + Links, HandBones = 8;
        public const int Count = Arm + HandBones * 4;
        public const float Wall = 1.53f;
        public readonly Vector3[] Place = new Vector3[Count];
        public readonly Quaternion[] Turn = new Quaternion[Count];
        public readonly Vector3[] Size = new Vector3[Count];
        public readonly float[] Lift = new float[4];
        public float Jaw, Opacity;
        public bool Strike, Retreat;
        public Vector3 Head => Place[Skull];

        public Matrix4x4 Matrix(int i) => Matrix4x4.TRS(Place[i], Turn[i], Size[i]);

        void Frame(int i, Vector3 at, Quaternion angle)
        {
            Place[i] = at;
            Turn[i] = angle;
            Size[i] = Vector3.one;
        }

        static float Ease(float a, float b, float t) => SmoothStep(0, 1, InverseLerp(a,b,t));
        static float Hold(float a, float b, float c, float d, float t) => Ease(a,b,t) * (1f - Ease(c,d,t));

        public void Sample(TestEvent kind, float p, float t, int floor, bool watched)
        {
            // Different rhythms. In 89 only the gaze controller advances p,
            // so the actor breathes but never walks in place during a stare.
            bool rush = kind == TestEvent.OdnozeRush;
            bool blind = kind == TestEvent.OdnozeBlind;
            float approach, reach, returnAt, snap;
            if (rush)
            {
                approach = .19f*Ease(.03f,.30f,p) + .81f*Ease(.39f,.60f,p);
                reach = Hold(.46f,.62f,.72f,.81f,p);
                snap = Hold(.55f,.62f,.676f,.76f,p);
                returnAt = .745f;
            }
            else if (blind)
            {
                approach = .11f * Ease(.04f,.21f,p) + .89f*Ease(.22f,.62f,p);
                reach = Hold(.47f,.62f,.78f,.87f,p);
                snap = Hold(.62f,.659f,.69f,.79f,p);
                returnAt = .795f;
            }
            else
            {
                approach = .51f*Ease(.035f,.255f,p) + .49f*Ease(.34f,.525f,p);
                reach = Hold(.40f,.60f,.76f,.87f,p);
                snap = 0;
                returnAt = .79f;
            }
            float back = Ease(returnAt,.992f,p);
            Strike = snap > .34f;
            Retreat = p >= returnAt;
            Opacity = Hold(0,.067f,.919f,1,p);
            // Floor 7 has a low arch at z=4.40. Stay entirely in its vestibule.
            // Floor 2 has a suspended sign at 4.55. Fold under it instead.
            float near = rush || blind ? 2.49f : 2.97f;
            float start = floor == 7 ? 3.29f : 6.78f;
            float z = Lerp(start,near,approach*(1f-back));
            float duck = floor == 2 ? Hold(3.09f,3.54f,5.45f,5.93f,z) : 0f;
            float breath = Sin(t*2.85f+.14f*Sin(t*8f));
            float sway = .075f*Sin(3.7f*z+.35f) + .021f*Sin(t*1.72f);
            // Draw back and feint before the leap. The lift light recovers just
            // as the jaws cross the threshold. Only the skull moves in the feint.
            float tuck = rush ? Hold(.287f,.358f,.38f,.46f,p) : 0;
            float feint = rush ? Hold(.205f,.236f,.247f,.31f,p) : 0;
            float cock = !rush && !blind ? Hold(.297f,.326f,.365f,.483f,p) : 0;
            Vector3 body = new Vector3(sway, 2.325f - .394f*duck - .104f*reach +
                .022f*breath + .019f*tuck - .101f*snap, z);
            Frame(Body, body, Quaternion.Euler(-3f+reach*8f, 6f*Sin(3*z), -6.5f*Sin(5.2f*z)));
            Size[Body] = new Vector3(1+.024f*breath,1+.046f*breath,1);
            for (int i=0; i<4; ++i) Limb(i,body,duck,floor);

            float flinch = Hold(.61f,.634f,.673f,.75f,p);
            float listen = Sin(t*1.6f)*.16f + .82f*reach - 1.23f*flinch - cock + .53f*feint;
            // Keep the neck below the header as the skull reaches over the sill.
            var head = new Vector3(sway+.13f*Sin(t*1.4f)*(1f-snap)+.331f*snap,
                Lerp(body.y-.38f,1.39f,reach) + .024f*breath + .13f*tuck + .123f*snap - .18f*feint,
                z - .84f - .36f*reach - 1.28f*snap - .32f*feint + .12f*tuck);
            float turn = 16f*Sin(1.47f*t)*(1f-reach) + 6f*listen;
            Frame(Skull,head,Quaternion.Euler(12+4*breath-14*reach,turn,-24f*listen+3.1f*Sin(2.4f*t)));
            Jaw = Clamp01(.06f+.037f*breath + reach*(watched ? .29f : .15f) + .17f*flinch + .14f*feint + .73f*snap);
            for (int side=-1; side<=1; side+=2)
            {
                var joint = head + Turn[Skull]*new Vector3(side*.004f*Jaw,.167f,.013f);
                Frame(side<0 ? LeftJaw : RightJaw, joint,Turn[Skull]*Quaternion.Euler(0,-side*4f*Jaw,
                    side*(.7f+17f*Jaw)));
            }
            BendNeck(reach,listen,duck);
        }

        // Cubic centre line. The dorsal spines and tendons use the same frames
        // as the skin, which is weighted across consecutive vertebrae.
        void BendNeck(float reach, float listen, float duck)
        {
            var a = Place[Body]+Turn[Body]*new Vector3(0,.042f,-.41f);
            var d = Head+Turn[Skull]*new Vector3(0,.17f,.065f);
            var b = a + new Vector3(-.26f*listen-.12f,.09f-.20f*duck,-.47f);
            var c = d + new Vector3(.26f*listen+.08f,.245f+.13f*reach,.16f);
            float underneath = 1 - Ease(.97f,1.76f,d.z);
            b.y -= .493f*underneath;
            c.y -= .137f*underneath;
            for (int k=0; k<Links; ++k)
            {
                float u = (float)k/(Links-1), v = 1-u;
                var pos = a*(v*v*v)+b*(3*u*v*v)+c*(3*u*u*v)+d*(u*u*u);
                var axis = (b-a)*(v*v)+(c-b)*(2*u*v)+(d-c)*(u*u);
                var up = Vector3.Cross(axis,Vector3.right);
                Frame(Neck+k,pos,Quaternion.LookRotation(axis,up));
            }
        }

        // A step has a short flight phase followed by a fixed wall contact.
        // Diagonal paws follow one another with a small stagger. Position is a
        // function of distance, so changing frame rate cannot slide the claws.
        void Limb(int i, Vector3 body, float duck, int floor)
        {
            int b = Arm+i*HandBones;
            float sign = (i&1)==0 ? -1 : 1, front = i<2 ? -1 : 1;
            var shoulder = body + Turn[Body]*new Vector3(.165f*sign,.005f,front*.318f);
            float phase = i==0 ? .03f : i==3 ? .24f : i==1 ? .53f : .78f;
            const float stride = .78f;
            float q = (body.z+front*.43f)/stride + phase;
            float cycle = Floor(q);
            float u = Ease(.29f,.61f,q-cycle);
            float step = Lift[i] = 4*u*(1-u);
            float dz = (cycle-phase+u)*stride;
            // Keep the full finger fan above the photographs and upper door trim.
            // Sample each contact once per stride, interpolate only while in the air.
            float Height(float k)
            {
                float at = (k-phase)*stride;
                if (floor==2 && (sign<0 ? at>4.18f : Abs(at-6.55f)<.90f)) return 2.433f;
                return (i==0 ? 2.249f : i==1 ? 2.132f : 2.272f) + .045f*Sin(k*4+i);
            }
            float y = Lerp(Height(cycle),Height(cycle+1),u);
            // The dark fingers close, arc away from the wall, then spread again.
            var wrist = new Vector3(sign*(Wall-.059f-.197f*step),y+.047f*step,dz);
            Vector3 axis = wrist - shoulder;
            var pole = new Vector3(0,.32f-.68f*duck + .11f*sign,front);
            Vector3 bend = Vector3.ProjectOnPlane(pole,axis).normalized;
            const float bone = .868f;
            float h = Sqrt(Max(.0001f,bone*bone-axis.sqrMagnitude*.25f));
            var elbow = (shoulder+wrist)*.5f + bend*h;
            elbow.y = Min(2.565f,elbow.y);
            elbow.z = Clamp(elbow.z,1.614f,floor == 7 ? 4.25f : 8.5f);
            Segment(b,shoulder,elbow);
            Segment(b+1,elbow,wrist);
            // Local x is the wall normal. Palms face opposite directions on
            // opposite walls; the two rear hands point back towards the lift.
            var hand = Quaternion.Euler(0,0,(sign>0 ? 0f : 180f)) *
                Quaternion.Euler(front*(i==0 || i==3 ? 54 : -35),0,0);
            Frame(b+2,wrist,hand);
            for (int j=0; j<5; ++j)
            {
                float fan = (j-2)*.027f;
                Frame(b+3+j,wrist+hand*new Vector3(.028f,fan,.076f-.017f*Abs(j-2)),
                    hand*Quaternion.Euler((2-j)*(16-9*step),-29*step,0f));
            }
        }

        void Segment(int i, Vector3 a, Vector3 b)
        {
            Frame(i,a,Quaternion.LookRotation(b-a,Vector3.up));
            Size[i] = new Vector3(1,1,(b-a).magnitude);
        }
    }
}
