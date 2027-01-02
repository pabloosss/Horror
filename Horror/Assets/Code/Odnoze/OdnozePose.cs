using UnityEngine;
using static UnityEngine.Mathf;

namespace Winda
{
    // All coordinates are in metres around the centre of the lift doorway.
    // Bones are independent frames. The fingertips stay on the wall as the
    // shoulders advance, even when the head is turning the other way.
    sealed partial class OdnozePose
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

        // Inputs are in the door frame except in 94, which attaches the rig to
        // the cabin ceiling. Look offsets are the filtered operator turn, [-1,1].
        public void Sample(TestEvent kind, float p, float t, int floor, bool watched,
                           float lookX = 0, float lookY = 0, float opening = 1)
        {
            var m = Sequence(kind,p,floor,lookX,lookY);
            float z = m.Distance, reach = m.Reach, snap = m.Snap;
            bool glass = kind == TestEvent.OdnozeMirror;
            float duck = !glass && floor == 2 ? Hold(3.09f,3.54f,5.45f,5.93f,z) : 0f;
            float breath = m.Breath * Sin(t*2.85f+.14f*Sin(t*8f));
            float spasm = m.Twitch * (Sin(t*58)+.48f*Sin(t*91));
            float sway = .075f*Sin(3.7f*z+.35f) + .021f*Sin(t*1.72f)*m.Breath;
            // Shift weight before releasing the next diagonal pair. The static
            // holds stop the gait, but not the expanding ribs or throat.
            float stride = Sin(z*2*PI/.78f);
            float load = kind == TestEvent.OdnozeRush ? Hold(.33f,.49f,.528f,.58f,p) : 0;
            Vector3 body = new Vector3(sway+.016f*stride,
                2.314f - .394f*duck - .104f*reach + .022f*breath + .019f*m.Load
                - .101f*snap - .18f*m.Sag - .055f*load, z);
            Frame(Body,body,Quaternion.Euler(-3f+reach*8f-17*m.Sag-6*load,6f*Sin(3*z),
                -6.5f*Sin(5.2f*z)+2.25f*spasm+2*stride));
            Size[Body] = new Vector3(1+.024f*breath+.012f*spasm,1+.046f*breath-.028f*load,1);
            for (int i=0; i<4; ++i)
            {
                if (kind == TestEvent.OdnozePry && i<2) Pry(i,body,p,opening);
                else if (glass) CeilingGrip(i,body,p);
                else Limb(i,body,duck,floor,spasm);
            }

            float flinch = kind <= TestEvent.OdnozeBlind ? Hold(.61f,.634f,.673f,.75f,p) : 0;
            float listen = Sin(t*1.6f)*.16f*m.Breath + .82f*reach - 1.23f*flinch + m.Listen + .53f*m.Feint;
            float free = (1-snap)*(1-m.Tracking)*m.Breath;
            var head = new Vector3(sway+.13f*Sin(t*1.4f)*free+.331f*snap+m.Side + .014f*spasm,
                Lerp(body.y-.38f,1.39f,reach) + .024f*breath + .13f*m.Load + .123f*snap - .18f*m.Feint + m.Height,
                z - .84f - .36f*reach - 1.28f*snap - .32f*m.Feint + .12f*m.Load - m.Forward);
            float turn = 16f*Sin(1.47f*t)*(1-reach)*m.Breath + 6f*listen + m.Turn;
            float roll = -24f*listen + 3.1f*Sin(2.4f*t)*m.Breath + m.Roll + 5.2f*spasm;
            Frame(Skull,head,Quaternion.Euler(12+4*breath-14*reach+m.Pitch,turn,roll));
            Jaw = Clamp01(.06f+.037f*breath + reach*(watched ? .29f : .15f) + .17f*flinch +
                .14f*m.Feint + .73f*snap + m.Gape + .041f*spasm);
            for (int side=-1; side<=1; side+=2)
            {
                var joint = head + Turn[Skull]*new Vector3(side*.004f*Jaw,.167f,.013f);
                Frame(side<0 ? LeftJaw : RightJaw, joint,Turn[Skull]*Quaternion.Euler(0,-side*4f*Jaw,
                    side*(.7f+17f*Jaw)));
            }
            BendNeck(reach,listen,duck,m.Twitch,t);
        }

        // Cubic centre line. The dorsal spines and tendons use the same frames
        // as the skin, which is weighted across consecutive vertebrae.
        void BendNeck(float reach, float listen, float duck, float pulse, float t)
        {
            var a = Place[Body]+Turn[Body]*new Vector3(0,.042f,-.41f);
            var d = Head+Turn[Skull]*new Vector3(0,.17f,.065f);
            var b = a + new Vector3(-.26f*listen-.12f,.09f-.20f*duck,-.47f);
            var c = d + new Vector3(.26f*listen+.08f,.245f+.13f*reach,.16f);
            float underneath = 1 - Ease(.97f,1.76f,d.z);
            float arch = Max(0,d.y-1.79f)*underneath;
            b.y -= .493f*underneath + .40f*arch;
            c.y -= .137f*underneath + .72f*arch;
            for (int k=0; k<Links; ++k)
            {
                float u = (float)k/(Links-1), v = 1-u;
                var pos = a*(v*v*v)+b*(3*u*v*v)+c*(3*u*u*v)+d*(u*u*u);
                var axis = (b-a)*(v*v)+(c-b)*(2*u*v)+(d-c)*(u*u);
                var up = Vector3.Cross(axis,Vector3.right);
                // A short shiver travels down the vertebrae after the head turns.
                pos.x += .048f*u*v*pulse*Sin(55*t-5*u);
                Frame(Neck+k,pos,Quaternion.LookRotation(axis,up));
            }
        }

        // A step has a short flight phase followed by a fixed wall contact.
        // Diagonal paws follow one another with a small stagger. Position is a
        // function of distance, so changing frame rate cannot slide the claws.
        void Limb(int i, Vector3 body, float duck, int floor, float spasm)
        {
            int b = Arm+i*HandBones;
            float sign = (i&1)==0 ? -1 : 1, front = i<2 ? -1 : 1;
            var shoulder = body + Turn[Body]*new Vector3(.165f*sign,.005f,front*.318f);
            float phase = i==0 ? .03f : i==3 ? .24f : i==1 ? .53f : .78f;
            const float stride = .78f;
            float q = (body.z+front*.43f)/stride + phase;
            float cycle = Floor(q);
            // The rear pair must finish the transfer before the front
            // pair loads up for a strike, including the holds at 2.49 / 2.97 m.
            float planted = i==2 ? .515f : i==3 ? .57f : .61f;
            float u = Ease(.29f,planted,q-cycle);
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
            var pole = new Vector3(0,.32f-.68f*duck + .11f*sign + .07f*spasm*front,front);
            Vector3 bend = Vector3.ProjectOnPlane(pole,axis).normalized;
            const float bone = .868f;
            float h = Sqrt(Max(.0001f,bone*bone-axis.sqrMagnitude*.25f));
            var elbow = (shoulder+wrist)*.5f + bend*h;
            elbow.y = Min(2.565f,elbow.y);
            elbow.z = Clamp(elbow.z,1.614f,floor == 7 ? 4.25f : 8.5f);
            Segment(b,shoulder,elbow);
            Segment(b+1,elbow,wrist);
            // Flex each digit in turn on release, then spread before contact.
            // Fully planted fingertips never drift during a twitch.
            var hand = Quaternion.Euler(0,0,(sign>0 ? 0f : 180f)) *
                Quaternion.Euler(front*((i==0 || i==3 ? 54 : -35)+12*step),0,0);
            Palm(b,hand,wrist,step,u);
        }

        void Palm(int b, Quaternion hand, Vector3 wrist, float lift, float travel)
        {
            Frame(b+2,wrist,hand);
            for (int j=0; j<5; ++j)
            {
                float fan = (j-2)*.027f;
                float curl = lift*(29+(j-2)*(travel-.5f)*9);
                Frame(b+3+j,wrist+hand*new Vector3(.028f,fan,.076f-.017f*Abs(j-2)),
                    hand*Quaternion.Euler((2-j)*(16-9*lift),-curl,0f));
            }
        }

        // Two low hooks curl around the rubber strips on the doors. The palms
        // remain beyond the shaft leaves. Only the fingers enter the cabin.
        void Pry(int i, Vector3 body, float p, float opening)
        {
            int b = Arm+i*HandBones;
            float sign = i==0 ? -1 : 1;
            float grip = Hold(.05f+i*.042f,.263f+i*.026f,.721f,.849f,p);
            float tension = Hold(.286f,.34f,.65f,.73f,p)*Sin(94*p);
            var shoulder = body + Turn[Body]*new Vector3(.165f*sign,.005f,-.318f);
            float edge = .73f*opening;
            var wrist = new Vector3(sign*Max(.049f,edge-.066f-.035f*(1-grip)),
                1.395f+.155f*sign+.014f*tension+.27f*(1-grip),1.447f+.463f*(1-grip));
            var elbow = new Vector3(sign*(.81f+.25f*edge+.022f*tension),1.71f+.13f*sign+.16f*(1-grip),
                1.923f+.092f*(1-grip));
            Segment(b,shoulder,elbow);
            Segment(b+1,elbow,wrist);
            Lift[i] = 1-grip;
            Palm(b,Quaternion.Euler(0,180,sign>0 ? 180 : 0),wrist,1-grip,p);
        }

        // Face the mirror, set all four claws into the wood outside the light
        // covers. Keep the lamp clear as the elbows fold down over the rider.
        void CeilingGrip(int i, Vector3 body, float p)
        {
            int b = Arm+i*HandBones;
            float sign = (i&1)==0 ? -1 : 1, front = i<2 ? -1 : 1;
            var shoulder = body + Turn[Body]*new Vector3(.165f*sign,.005f,front*.318f);
            float step = Lift[i] = i==1 ? Hold(.23f,.32f,.352f,.445f,p) : 0f;
            float advance = i==1 ? .29f*Ease(.24f,.44f,p) : 0f;
            var wrist = new Vector3(sign*1.244f,2.573f-.15f*step,2.6f+front*.64f-advance);
            var elbow = new Vector3(sign*.746f,1.913f+front*.058f-.053f*step,
                2.64f+front*.85f-.13f*advance);
            Segment(b,shoulder,elbow);
            Segment(b+1,elbow,wrist);
            Palm(b,Quaternion.Euler(0,front>0 ? 180 : 0,90),wrist,step,p);
        }

        void Segment(int i, Vector3 a, Vector3 b)
        {
            Frame(i,a,Quaternion.LookRotation(b-a,Vector3.up));
            Size[i] = new Vector3(1,1,(b-a).magnitude);
        }
    }
}
