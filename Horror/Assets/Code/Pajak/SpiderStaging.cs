using UnityEngine;
using M = Winda.SpiderMove;

namespace Winda
{
    // Paths in metres in the cabin's coordinate system. The door is centred at
    // (-.22, 0, 1.30). Only the resulting pose is transformed into world space.
    // Motion is sampled from one clock; looking into the mirror can't advance it.
    sealed partial class SpiderStaging
    {
        public SpiderPose Body;
        public float Shade, Lamp, Door, Opacity, Pull, Cuts;
        public bool Visible, Press;
        public int Prop;
        float p;
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
        static Vector3 Floor(float x,float z) => V(x,0f,z);
        static readonly Quaternion Forward = Quaternion.Euler(0,180,0);
        static readonly Quaternion Overhead = Quaternion.LookRotation(Vector3.back, Vector3.down);
        static readonly Quaternion Wall = Quaternion.LookRotation(Vector3.up, Vector3.right);

        float Part(float a, float b) => Mathf.InverseLerp(a,b,p);
        float Ease(float a, float b) => Mathf.SmoothStep(0f,1f,Part(a,b));
        float Window(float a,float b,float c,float d) => Ease(a,b)*(1f-Ease(c,d));
        void Act(M move, float a=0, float b=1)
        {
            Body.Move = move;
            Body.Progress = Part(a,b);
        }

        // Distance and position share an easing curve. The IK stride is measured
        // in travelled metres, including the acceleration and deceleration ramps.
        void Travel(M move, Vector3 from, Vector3 to, float a, float b, bool turn = false)
        {
            Act(move,a,b);
            float s = Ease(a,b);
            Body.Position = Vector3.Lerp(from,to,s);
            Vector3 delta = to-from;
            Body.Distance = delta.magnitude*s;
            if (turn && delta.sqrMagnitude > .0001f) Body.Rotation = Quaternion.LookRotation(delta);
        }
        void Right(Vector3 target,float weight)
        {
            Body.RightHand = target;
            Body.RightReach = weight;
        }
        void Left(Vector3 target,float weight)
        {
            Body.LeftHand = target;
            Body.LeftReach = weight;
        }
        void Attack(float a, float b, float end, Vector3 from, Vector3 to, float height)
        {
            Travel(M.Pounce,from,to,a+.2f*(b-a),a+.84f*(b-a));
            Body.Position.y += height * Mathf.Sin(Mathf.PI * Body.Progress);
            Act(M.Pounce,a,b);
            if (p >= b) Act(M.Grab,b,end);
            float reach = Window(a,.5f*(a+b),b,end);
            Left(V(.06f,1.56f,-.60f),reach);
            Right(V(-.31f,1.49f,-.58f),reach);
        }
        void Mirror()
        {
            Body.Layer = CabinMirror.ReflectionOnly;
            Body.Rotation = Quaternion.Euler(0f,105f,0f);
        }

        public void Sample(SpiderDirector brain, SpiderLab lab, LiftMotion lift, Vector3 button,
                           Transform cabin, Vector3 viewer, Vector3 virtualEye, bool calm)
        {
            p = brain.Progress;
            Body = new SpiderPose
            {
                Position = Floor(-.22f,3.8f), Rotation = Forward, Time = brain.Time,
                Progress = p, Intensity = Mathf.Clamp01(.29f + .29f*brain.Values[0] +
                    .30f*brain.Values[4] + .12f*brain.Values[3])
            };
            Lamp = Door = Opacity = 1f;
            Shade = Pull = Cuts = 0f;
            Press = false;
            Prop = 0;
            Visible = !SpiderDirector.SoundOnly(brain.Kind);
            if (brain.Preview) Preview(lab);
            else
            {
                Body.Tension = brain.Pressure;
                Choreograph(brain,lift,button,calm);
            }

            var focus = Body.Layer == CabinMirror.ReflectionOnly ? virtualEye : viewer;
            if (!brain.Preview)
            {
                Vector3 guest = cabin.TransformPoint(.80f,1.62f,.19f);
                float guestLook = (1f - brain.Values[6])*(.23f+.58f*brain.Values[1]) * Window(.03f,.12f,.33f,.49f);
                if (brain.Kind == TestEvent.SpiderMimic && p < .25f) guestLook = 1f;
                if (brain.Kind == TestEvent.SpiderTake || brain.Kind == TestEvent.SpiderTrail) guestLook = 1f;
                if (brain.Kind == TestEvent.SpiderBackwards || brain.Kind == TestEvent.SpiderEcho ||
                    brain.Kind == TestEvent.SpiderPull || brain.Kind == TestEvent.SpiderHunt) guestLook = 0f;
                if (brain.Kind == TestEvent.SpiderPanel && p < .76f) guest = cabin.TransformPoint(button);
                focus = Vector3.Lerp(focus,guest,guestLook);
            }
            Body.Gaze = focus;
            Body.Position = cabin.TransformPoint(Body.Position);
            Body.Rotation = cabin.rotation * Body.Rotation;
            if (Body.RightReach > 0) Body.RightHand = cabin.TransformPoint(Body.RightHand);
            if (Body.LeftReach > 0) Body.LeftHand = cabin.TransformPoint(Body.LeftHand);
        }

        void Preview(SpiderLab lab)
        {
            Act(lab.Move);
            Opacity = Window(0,.045f,.95f,1);
            float d = Ease(.04f,.93f);
            bool walking = SpiderRig.StepIndex(lab.Move,3f) > 0;
            float length = walking ? (lab.Location == 0 ? 2.9f : 1.15f) : 0f;
            float sign = lab.Move == M.Retreat ? -1f : 1f;
            Body.Distance = length*d;
            switch (lab.Location)
            {
                case 1: Body.Position = Floor(-.42f,.39f); break;
                case 2: Body.Position = V(-1.68f,1.29f,4.38f); Body.Rotation = Wall; break;
                case 3: Body.Position = V(-.33f,2.44f,.14f); Body.Rotation = Overhead; break;
                case 4: Body.Position = Floor(-.63f,-.08f); Mirror(); break;
                default: Body.Position = Floor(-.22f,3.9f); break;
            }
            if (lab.Move == M.SideStep)
            {
                Body.Distance = d*.74f;
                Body.Position += Body.Rotation * Vector3.right * (d-.5f) * .74f;
            }
            else Body.Position += Body.Rotation * Vector3.forward * ((d-.5f)*length*sign);
            // Lift away from the support plane, also on walls and ceilings.
            if (lab.Move == M.Pounce) Body.Position += Body.Rotation * Vector3.up * (.40f*Mathf.Sin(Mathf.PI*Part(.2f,.84f)));
            if (lab.Move == M.Drop) Body.Position += Body.Rotation * Vector3.up * (.65f*(1f-Ease(.04f,.62f)));
        }

        void Choreograph(SpiderDirector brain, LiftMotion lift, Vector3 key, bool calm)
        {
            float t = brain.Time;
            float nerve = brain.Values[8];
            float close = .21f * (1f-nerve);
            var rooms = SpiderRooms.At(brain.Origin);
            Vector3 door = Floor(-.22f,1.86f);
            Vector3 mark = Floor(-.28f,2.7f + close);
            Vector3 deep = Floor(-.22f,lift.Current == 0 ? 4.46f : 6.62f);
            Opacity = Window(0f,.038f,.942f,1f);
            switch (brain.Kind)
            {
                case TestEvent.SpiderClimb:
                    Climb();
                    // Adapt the corner and ceiling arc to narrower hotels
                    // after an incorrect stop, without sliding on the wall.
                    float inset = rooms.Left.x + 1.691f;
                    Body.Position.x += inset * Window(0,.22f,.78f,1);
                    if (brain.Origin != 2) Body.Position.z = 3.23f;
                    break;
                case TestEvent.SpiderHang:
                    Body.Rotation = Quaternion.AngleAxis(-45f*Window(.18f,.54f,.75f,.91f),Vector3.right) * Overhead;
                    Body.Position = V(-.2f,2.63f,3.65f - 1.17f*Window(0,.32f,.79f,1));
                    Body.Distance = 1.17f*Window(0,.32f,.79f,1);
                    Act(M.Ceiling);
                    Right(V(-.66f,2.14f,1.53f),Window(.32f,.53f,.76f,.9f));
                    break;
                case TestEvent.SpiderReflection:
                    Mirror();
                    Body.Position = Floor(-.88f+.42f*Ease(.1f,.75f),-.99f);
                    Body.Distance = .42f*Ease(.1f,.75f);
                    if (p < .51f) Act(M.Stalk,0,.51f);
                    else if (p < .76f) Act(M.Sniff,.51f,.76f);
                    else Act(M.Claw,.76f,1);
                    break;
                case TestEvent.SpiderPry:
                    Body.Position = Floor(-.22f,1.78f+.52f*Ease(.67f,.95f));
                    Act(p < .73f ? M.Pry : M.Recoil,p < .73f ? 0f : .73f,p < .73f ? .73f : 1f);
                    float grip = Window(.025f,.24f,.62f,.745f);
                    float edge = .73f * lift.DoorOpen;
                    Left(V(-.22f+edge-.04f,1.44f,1.22f),grip);
                    Right(V(-.22f-edge+.04f,1.25f,1.22f),grip);
                    break;
                case TestEvent.SpiderCharge:
                    Prop = 47;
                    Vector3 launch = Floor(-.37f,4.72f);
                    Vector3 entry = rooms.Left - .32f*Vector3.right;
                    if (p < .28f) Travel(M.Scuttle,entry,launch,0,.28f,true);
                    else if (p < .68f)
                    {
                        Travel(M.Sprint,launch,Floor(-.22f,1.61f),.28f,.68f);
                        Body.Rotation = Quaternion.Slerp(Quaternion.LookRotation(launch-entry),Forward,Ease(.28f,.42f));
                    }
                    else { Body.Position = Floor(-.22f,1.61f); Act(M.Slam,.68f,1f); }
                    break;
                case TestEvent.SpiderFreeze:
                    // Keep the entire last sample, including hands and gaze,
                    // while observed. SpiderScene suppresses the actual pose write.
                    Travel(M.Stalk,deep,Floor(-.24f,.42f),0,1);
                    Opacity = Window(0,.011f,.988f,1f);
                    break;
                case TestEvent.SpiderCrossing:
                    Prop = 49;
                    Vector3 start = rooms.Left - .34f*Vector3.right, end = rooms.Right + .40f*Vector3.right;
                    Travel(M.Scuttle,start,end,.16f,.86f,true);
                    if (p < .16f) Act(M.Crouch,0,.16f);
                    if (p >= .86f) Act(M.Squeeze,.86f,1);
                    break;
                case TestEvent.SpiderShoulder:
                    Body.Position = Floor(.29f-.58f*Ease(.29f,.83f),.99f);
                    // Pass behind his right shoulder, clear of the panel.
                    Body.Position.x += .25f*(1f-Ease(.34f,.78f));
                    Body.Distance = .58f*Ease(.29f,.83f)+.25f*Ease(.34f,.78f);
                    if (p < .27f) Act(M.Rise,0,.27f);
                    else if (p < .72f) Act(M.SideStep,.27f,.72f);
                    else Act(M.Clench,.72f,1);
                    break;
                case TestEvent.SpiderCorpse:
                    if (p < .47f) { Body.Position = mark; Act(M.Dead,0,.47f); }
                    else if (p < .65f) { Body.Position = mark; Act(M.Rise,.47f,.65f); }
                    else Attack(.65f,.91f,1,mark,Floor(-.26f,.58f),.32f);
                    break;
                case TestEvent.SpiderCeiling:
                    Travel(M.Ceiling,V(-.32f,2.44f,.99f),V(-.45f,2.44f,-.48f),.03f,.97f);
                    Body.Rotation = Overhead;
                    break;
                case TestEvent.SpiderDark:
                    // Displacements happen only under a closed shutter.
                    float cut = p < .31f ? .16f : p < .61f ? .46f : .76f;
                    Shade = 1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.043f,calm ? .149f : .098f,Mathf.Abs(p-cut)));
                    Lamp = 1f - .94f*Shade;
                    Body.Position = p < .16f ? deep : p < .46f ? mark : p < .76f ? door : Floor(-.26f,.21f);
                    if (p < .46f) Act(M.Listen,0,.46f);
                    else if (p < .76f) Act(M.Freeze,.46f,.76f);
                    else Act(M.Grab,.76f,1);
                    break;
                case TestEvent.SpiderAttack:
                    if (p < .43f) Travel(M.Scuttle,deep,door,0,.43f);
                    else if (p < .57f) { Body.Position = door; Act(M.Crouch,.43f,.57f); }
                    else Attack(.57f,.87f,1,door,Floor(-.16f,-.12f),.56f);
                    break;
                case TestEvent.SpiderFingers:
                    // The rear door on floor two. Only the hands pass beneath it.
                    Prop = 55;
                    Body.Rotation = rooms.GapRotation;
                    Body.Position = rooms.Gap - Body.Rotation * V(0,0,.87f);
                    Act(M.Belly);
                    Left(rooms.Gap + Body.Rotation * V(-.16f,.045f,-.14f+.38f*Window(.17f,.49f,.69f,.89f)),1f);
                    Right(rooms.Gap + Body.Rotation * V(.14f,.044f,-.14f+.51f*Window(.025f,.32f,.62f,.92f)),1f);
                    break;
                case TestEvent.SpiderQueue:
                    if (p < .34f) Travel(M.Walk,deep,mark,0,.34f);
                    else
                    {
                        Body.Position = mark;
                        if (p < .57f) Act(M.Straighten,.34f,.57f);
                        else if (p < .73f) Act(M.Nod,.57f,.73f);
                        else Act(M.Point,.73f,1);
                    }
                    break;
                case TestEvent.SpiderPeek:
                    float tip = Window(.04f,.17f,.23f,.31f) + Window(.37f,.54f,.63f,.71f) + Window(.76f,.83f,.93f,1);
                    tip *= 1f - .42f*brain.Cover*(1f-Ease(.69f,.78f));
                    Body.Position = Floor(-1.46f+.58f*tip,2.12f);
                    Body.Rotation = Quaternion.Euler(0,141+11f*brain.Noise,0);
                    Left(V(-.95f,1.51f,1.51f),tip);
                    Act(M.Peek);
                    break;
                case TestEvent.SpiderMimic:
                    Body.Position = mark;
                    if (t < 1.42f) Act(M.Listen,0,.16f);
                    else if (t < 3.18f) { Act(M.Moustache); Body.Progress = Mathf.InverseLerp(1.42f,3.18f,t); }
                    else if (p < .58f) Act(M.Cough,.36f,.58f);
                    else if (p < .83f) Act(M.Photo,.58f,.83f);
                    else Act(M.Nod,.83f,1f);
                    Body.Rotation *= Quaternion.Euler(brain.EchoPitch*.32f,-brain.EchoYaw*.43f,-brain.EchoYaw*.17f);
                    break;
                case TestEvent.SpiderPanel:
                    Vector3 panel = Floor(.38f,.76f);
                    if (p < .29f) Travel(M.Stalk,door,panel,0,.29f,true);
                    else if (p < .72f)
                    {
                        Body.Position = panel;
                        Body.Rotation = Quaternion.Euler(0,Mathf.Lerp(151.39f,51f,Ease(.29f,.43f)),0);
                        Right(key,Window(.38f,.5f,.61f,.7f));
                        Press = p >= .5f && p < .61f;
                        Act(M.PressButton,.29f,.72f);
                    }
                    else
                    {
                        Travel(M.Retreat,panel,door,.72f,1);
                        Body.Rotation = Quaternion.Euler(0,Mathf.Lerp(51f,151.39f,Ease(.72f,.86f)),0);
                    }
                    break;
                case TestEvent.SpiderFeint:
                    if (p < .57f) Travel(M.Sprint,deep,Floor(-.24f,1.58f),.02f,.57f);
                    else if (p < .78f) { Body.Position = Floor(-.24f,1.58f); Act(M.Feint,.57f,.78f); }
                    else Travel(M.Retreat,Floor(-.24f,1.58f),mark,.78f,1f);
                    break;
                default:
                    if (brain.Kind >= TestEvent.SpiderThreshold) Predator(brain,door,mark,deep,calm);
                    else Later(brain,door,mark,deep);
                    break;
            }
        }

        void Climb()
        {
            // The real left wall on floor 2 lies at x = -1.75. Turn about
            // each corner on a circular path, keeping palms on the surface.
            Vector3 foot = Floor(-1.40f,4.63f);
            Quaternion across = Quaternion.LookRotation(Vector3.left);
            if (p < .22f)
            {
                Travel(M.Crawl,Floor(-.18f,4.63f),foot,0,.22f);
                Body.Rotation = across;
            }
            else if (p < .35f)
            {
                float a = Ease(.22f,.35f);
                Body.Rotation = Quaternion.Slerp(across,Wall,a);
                Body.Position = V(-1.40f-.30f*Mathf.Sin(a*Mathf.PI/2),.30f*(1f-Mathf.Cos(a*Mathf.PI/2)),4.63f);
                Act(M.Climb,.22f,.35f);
                Body.Distance = .47f*a;
            }
            else if (p < .64f)
            {
                Travel(M.Climb,V(-1.70f,.3f,4.63f),V(-1.70f,2.26f,4.63f),.35f,.64f);
                Body.Rotation = Wall;
                Body.Distance += .47f;
            }
            else if (p < .78f)
            {
                float a = Ease(.64f,.78f);
                Body.Rotation = Quaternion.Slerp(Wall,Quaternion.LookRotation(Vector3.right,Vector3.down),a);
                Body.Position = V(-1.70f+.36f*(1-Mathf.Cos(a*Mathf.PI/2)),2.26f+.36f*Mathf.Sin(a*Mathf.PI/2),4.63f);
                Act(M.Climb,.64f,.78f);
                Body.Distance = 2.43f+.56f*a;
            }
            else
            {
                Travel(M.Ceiling,V(-1.34f,2.62f,4.63f),V(.84f,2.62f,4.63f),.78f,1f);
                Body.Rotation = Quaternion.LookRotation(Vector3.right,Vector3.down);
            }
        }

        void Later(SpiderDirector brain, Vector3 door, Vector3 mark, Vector3 deep)
        {
            float t = brain.Time;
            switch (brain.Kind)
            {
                case TestEvent.SpiderScratch:
                    Body.Position = V(1.31f,1.66f-.68f*Ease(.34f,.78f),1.12f-2.37f*Ease(0,1));
                    break;
                case TestEvent.SpiderNeck:
                    Body.Position = mark;
                    Body.Rotation = Quaternion.Euler(0,12,0);
                    Body.BackLook = .65f*Ease(.44f,.74f);
                    if (p < .3f) Act(M.Breathe,0,.30f);
                    else if (p < .77f) Act(M.SnapNeck,.30f,.77f);
                    else Act(M.Twitch,.77f,1);
                    break;
                case TestEvent.SpiderCloser:
                    Body.Position = Floor(-.26f,Mathf.Lerp(4.62f,1.72f,brain.Pass/3f));
                    Opacity = Ease(0,.044f);
                    if (brain.Pass == 3 && p > .23f) Act(M.Grab,.23f,.58f);
                    else Act(brain.Pass == 0 ? M.Idle : M.Rock);
                    break;
                case TestEvent.SpiderCoat:
                    Body.Position = mark;
                    if (p < .33f) Act(M.Straighten,0,.33f);
                    else if (p < .78f) Act(M.Coat,.33f,.78f);
                    else Act(M.Jerk,.78f,1f);
                    break;
                case TestEvent.SpiderRace:
                    Body.Position = V(-1.48f,Mathf.Lerp(-1.32f,3.8f,p),.85f-1.42f*p);
                    break;
                case TestEvent.SpiderLastStep:
                    Body.Position = p < .8f ? Floor(-.24f,Mathf.Lerp(6f,1.42f,Ease(0,.62f))) : Floor(-.41f,-.79f);
                    break;
                case TestEvent.SpiderKnock:
                    Door = 1f-Window(0,.118f,.68f,.84f);
                    Body.Position = door;
                    if (p < .68f)
                    {
                        Act(M.Slam,0,.68f);
                        float reach = Window(.08f,.13f,.14f,.19f) + Window(.19f,.24f,.25f,.31f) + Window(.54f,.63f,.65f,.68f);
                        Right(V(-.25f,1.44f,1.39f),reach);
                    }
                    else { Act(M.Listen,.68f,1); Body.Rotation *= Quaternion.Euler(0,0,-13*Ease(.69f,.9f)); }
                    break;
                case TestEvent.SpiderTouch:
                    Mirror();
                    Body.Position = V(.81f,0f,.11f);
                    Body.Rotation = Quaternion.Euler(0,90,0);
                    Right(V(1.31f,1.62f+.23f*Window(.23f,.38f,.54f,.83f),-.11f+.27f*Ease(.26f,.75f)),
                        Window(.05f,.24f,.66f,.84f));
                    if (p < .68f) Act(M.TouchGlass,0,.68f);
                    else Act(M.FaceGlass,.68f,1);
                    break;
                case TestEvent.SpiderEyes:
                    Body.Position = mark;
                    if (p < .77f) Act(M.CoverEyes,0,.77f);
                    else Act(M.Jerk,.77f,1);
                    break;
                case TestEvent.SpiderWatcher:
                    Prop = 70;
                    Travel(M.Belly,Floor(-.23f,4.48f),Floor(-.23f,3.56f),.08f,.67f);
                    Body.Rotation = Quaternion.Euler(0,180+14f*Mathf.Sin(t*1.63f),0);
                    break;
                case TestEvent.SpiderTooLate:
                    if (p < .24f)
                    {
                        Body.Position = door;
                        Act(M.Freeze,0,.24f);
                    }
                    else
                    {
                        Mirror();
                        Body.Position = Floor(-.54f,-.19f);
                        if (p < .73f) Act(M.Straighten,.24f,.73f);
                        else Act(M.Claw,.73f,1);
                    }
                    break;
                case TestEvent.SpiderPassenger:
                    Vector3 spot = Floor(-.69f,.38f);
                    float enter = Mathf.SmoothStep(0f,1f,brain.Boarding);
                    float exit = Mathf.SmoothStep(0f,1f,brain.Leaving);
                    Body.Position = Vector3.Lerp(Vector3.Lerp(mark,spot,enter),Floor(-.84f,3.34f),exit);
                    Opacity = Mathf.Clamp01(t*4f) * Mathf.Clamp01((1f-exit)*16f);
                    if (brain.Leaving > 0)
                    {
                        Body.Rotation = Quaternion.Euler(0,Mathf.Lerp(114f,0f,Mathf.Clamp01(brain.Leaving*5f)),0);
                        Body.Distance = exit*2.97f;
                        Act(M.Walk); Body.Progress = brain.Leaving;
                    }
                    else if (brain.Boarding < 1f)
                    {
                        Act(M.Walk); Body.Progress = brain.Boarding;
                        Body.Rotation = Quaternion.Euler(0,Mathf.Lerp(190f,114f,enter*enter*enter),0);
                        Body.Distance = enter*Vector3.Distance(mark,spot);
                    }
                    else
                    {
                        Body.Rotation = Quaternion.Euler(0,114,0);
                        Act(M.Breathe);
                    }
                    break;
                case TestEvent.SpiderBow:
                    if (p < .52f) { Body.Position = mark; Act(M.Bow,0,.52f); }
                    else Travel(M.Scuttle,mark,Floor(-.29f,.96f),.52f,.94f);
                    break;
                case TestEvent.SpiderTake:
                    Vector3 grab = V(-.54f,0,1.72f);
                    Vector3 target = MarianPassenger.DragPoint(t);
                    float pull = Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.21f,4.57f,t));
                    if (t < 2.5f)
                    {
                        Travel(M.SideStep,Floor(-1.51f,1.99f),grab,.22f,.50f);
                        Body.Distance *= -1f;
                    }
                    else
                    {
                        Body.Position = Vector3.Lerp(grab,Floor(-1.41f,3.06f),pull);
                        Act(t < 3.38f ? M.Grab : M.Retreat,t < 3.38f ? .49f : .665f,t < 3.38f ? .665f : .97f);
                        Body.Distance = 1.6f*pull;
                        Left(target,Window(.48f,.57f,.88f,.95f));
                        Right(target+V(-.11f,-.19f,.11f),Window(.56f,.64f,.88f,.94f));
                    }
                    Lamp = 1f - .51f*Window(.48f,.66f,.86f,1);
                    break;
            }
        }
    }
}
