using UnityEngine;
using M = Winda.SpiderMove;

namespace Winda
{
    internal sealed partial class SpiderRig
    {
        void Arm(int i, int s, Vector3 chest, Vector3 head, M m, float p, float t,
                 in Shape a, Vector3 goal, float reach)
        {
            bool right = s > 0;
            Vector3 shoulder = chest + turn[3] * (rest[i]-rest[3]);
            turn[i] = turn[3] * Quaternion.Euler(0,0,s*(4f*a.breath+8f*a.tension));
            Vector3 upper = shoulder + turn[i]*(rest[i+1]-rest[i]);
            float act = Act(p), hit = Hit(p), wind = Wind(p);
            float swing = s*a.swing;
            float curl = a.tension;
            var target = upper + new Vector3(s*(.139f+.026f*a.beat),-.507f,.062f+.036f*a.breath);
            var fingers = Vector3.down + Vector3.forward * .17f;
            var pole = new Vector3(s,.36f,-.42f);
            float palm = 0f;

            // Hand positions are wrists. The palm and distal phalanges extend
            // another 23 cm. A spread hand lies flat during quadrupedal stance.
            if (a.crawl > 0f)
            {
                Vector3 pad = new Vector3(s*(.31f+.053f*a.prone),.131f,.523f+.085f*a.prone)
                            + Contact(-s,a,.112f-.045f*a.prone,out float lift);
                target = Vector3.Lerp(target,pad,a.crawl);
                fingers = Vector3.Lerp(fingers,new Vector3(s*.24f,-.24f-lift*.26f,1f),a.crawl);
                curl = Mathf.Lerp(curl,.015f+.16f*lift,a.crawl);
                palm = a.crawl;
            }
            else if (a.stride > 0)
            {
                float run = m == M.Sprint ? 1f : .45f;
                target += new Vector3(s*.045f,.18f*run*(1f+Mathf.Abs(swing)),.46f*run*swing);
                fingers += Vector3.forward * run*(.68f+swing);
            }

            Vector3 face = head + turn[5] * new Vector3(0,0,.135f);
            void Reach(Vector3 at, Vector3 point, float w)
            {
                target = Vector3.Lerp(target,at,w);
                // Pass through a forward-facing palm, never through zero when
                // the fingers pivot from hanging down to pointing straight up.
                float arc = Mathf.Clamp01(point.y-fingers.y);
                fingers = Vector3.Lerp(fingers,point,w) + Vector3.forward*(2.45f*arc*w*(1f-w));
                pole = Vector3.Lerp(pole,new Vector3(s*.79f,-1f,-.13f),w);
            }

            switch (m)
            {
                case M.Retreat: case M.Recoil:
                    Reach(upper + new Vector3(s*.17f,-.16f,.38f),Vector3.up,m == M.Retreat ? .69f : act);
                    break;
                case M.Squeeze: case M.Coat:
                    Reach(chest+new Vector3(s*(.095f+.041f*Mathf.Sin(21f*p)),.01f,.184f), Vector3.up,act);
                    curl += .39f*act;
                    break;
                case M.Stumble: case M.Drop:
                    Reach(new Vector3(s*.36f,.075f,.75f),Vector3.forward,m == M.Drop ? p : hit);
                    break;
                case M.Fingers: case M.Clench:
                    Reach(upper + new Vector3(s*.12f,-.12f,.405f),new Vector3(-s*.34f,.78f,.21f),act);
                    break;
                case M.Listen:
                    if (right)
                    {
                        Vector3 ear = head + turn[5]*new Vector3(.125f,-.128f,-.032f);
                        // Give the ear the foremost point. The palm settles
                        // beside it with the fingertips against the door.
                        ear = Vector3.Lerp(ear,new Vector3(.173f,1.346f,.252f),a.listen);
                        var tips = Vector3.Lerp(turn[5]*Vector3.up,new Vector3(.13f,1f,.113f),a.listen);
                        Reach(ear,tips,Mathf.Max(act,a.listen));
                        curl = Mathf.Lerp(curl,.24f,a.listen);
                    }
                    break;
                case M.Scratch: case M.Moustache: case M.Cough:
                    if (right)
                    {
                        Vector3 wrist = m == M.Scratch ?
                            chest + new Vector3(-.051f,.025f+.054f*Mathf.Sin(41f*p),.21f) :
                            face + new Vector3(.114f+.032f*Mathf.Sin(18f*p),-.153f,.013f);
                        Reach(wrist,new Vector3(-.7f,.63f,-.17f),act);
                        curl += (m == M.Cough ? .61f : .07f)*act;
                    }
                    break;
                case M.CoverEyes: case M.Photo:
                    float peek = m == M.CoverEyes ? Pulse(p,.41f,.59f,.69f,.76f) : 0f;
                    Reach(face + turn[5]*new Vector3(s*(.067f+.038f*peek),-.134f,m == M.Photo ? .092f : .023f),
                        turn[5]*new Vector3(-s*.23f,1f,0f),act);
                    if (m == M.Photo) curl = .67f*act;
                    break;
                case M.Point: case M.PressButton:
                    if (right)
                    {
                        Reach(upper + new Vector3(-.04f,-.11f,.54f),Vector3.forward,act);
                        curl = .77f;
                    }
                    break;
                case M.Pry:
                    Reach(upper+new Vector3(s*(.35f*hit-.158f),-.143f,.439f),Vector3.up,act);
                    break;
                case M.Brace: case M.GripFrame: case M.Scrape:
                case M.TouchGlass: case M.FaceGlass:
                    if (right || m == M.FaceGlass)
                    {
                        float slide = m == M.Scrape ? .39f*p : 0f;
                        Reach(upper + new Vector3(s*.141f,.06f-slide,.482f),Vector3.up,act);
                        if (m == M.GripFrame) curl += .47f*act;
                    }
                    break;
                case M.Crouch:
                    Reach(new Vector3(s*.42f,.237f,.593f), Vector3.down,.81f);
                    break;
                case M.Slam: case M.Lunge: case M.Grab:
                case M.Pounce: case M.Claw: case M.Feint:
                    float delay = right ? .037f : 0f;
                    float outstretch = Pulse(p-delay,.18f,.425f,.62f,.962f);
                    Reach(upper+new Vector3(s*.378f,m == M.Slam ? .419f : -.25f,m == M.Slam ? .19f : -.21f), Vector3.up,wind);
                    float sweep = m == M.Claw && right ? .69f*(.67f-p)*2.6f : s*.058f;
                    if (m == M.Grab) sweep += s*(.225f-.34f*Ease(.35f,.64f,p));
                    float high = m == M.Slam ? .42f-.67f*hit : .083f+.102f*s;
                    Reach(upper + new Vector3(sweep,high,.55f),new Vector3(-s*.3f,.03f,1f),outstretch);
                    curl = .09f+.73f*Pulse(p,.43f,.65f,.73f,.98f);
                    break;
            }
            reach = Mathf.Clamp01(reach);
            if (reach > 0f)
            {
                Vector3 direction = (goal-upper).normalized;
                if (handsOnly)
                {
                    direction = new Vector3(.06f*s,-.18f,1f).normalized;
                    goal.y = Mathf.Max(.073f,goal.y);
                    curl = .051f + .035f*Mathf.Sin(12f*t+s);
                    palm = 1f;
                }
                // Target is the fingertip. Leave the knuckles free to curl
                // over the jamb or scrape the wall as the wrist glides.
                float length = .202f;
                if (m == M.Scrape || m == M.TouchGlass || m == M.PressButton || m == M.Brace || m == M.Listen)
                {
                    length = m == M.PressButton ? .245f : m == M.Scrape ? .240f : .246f;
                    curl = Mathf.Lerp(curl,m == M.Scrape ? .14f : .03f,reach);
                }
                Reach(goal - direction*length,direction,reach);
            }
            // The arm swings through the same quadrant as a fixed pole.
            // Transport its pole with the wrist to avoid flipping the elbow.
            var travel = (target - upper).normalized;
            var elbow = Vector3.Cross(Vector3.right,travel) + Vector3.right*(s*.58f);
            pole = Vector3.Lerp(elbow,pole,a.crawl);
            Vector3 axis = rest[i+7]-rest[i+3];
            float pitch = -Mathf.Atan2(fingers.z,-fingers.y) * Mathf.Rad2Deg;
            Quaternion wristTurn = Quaternion.AngleAxis(pitch,Vector3.right);
            var q = Quaternion.FromToRotation(wristTurn * axis, fingers) * wristTurn;
            if (palm > .001f)
            {
                // In the bind pose the palms face the thighs. Orient each
                // middle finger along the surface, then roll the palm down.
                var ray = fingers.normalized;
                Vector3 inward = Vector3.ProjectOnPlane(q*(-s*Vector3.right),ray);
                float roll = Vector3.SignedAngle(inward,Vector3.ProjectOnPlane(Vector3.down,ray),ray);
                q = Quaternion.AngleAxis(roll*palm,ray)*q;
            }
            turn[i+3] = q;
            float free = 1f-palm;
            float ripple = .058f*free;
            // Keep planted digits still. A lifted hand curls from the little
            // finger inward, and the same wave runs along the door gap.
            for (int finger = 0; finger < 5; ++finger)
            {
                float tension = curl;
                if (m == M.Fingers) tension = .48f+.44f*Mathf.Sin(7f*t + .98f*finger);
                if (finger == 0 && right && (m == M.Point || m == M.PressButton)) tension = 0f;
                if (finger == 0 && right && m == M.Photo) tension += .26f*Pulse(p,.44f,.49f,.52f,.61f);
                if (handsOnly)
                    tension += .12f*Mathf.Max(0f,Mathf.Sin(10f*t+1.1f*finger+s));
                else if (free > .001f)
                {
                    tension += ripple*Mathf.Sin(5.3f*t+finger+.57f*s);
                    tension += free*(.062f*a.tremor+.027f*(finger-1)*a.alert);
                }
                tension = Mathf.Clamp01(tension);
                float amount = finger == 4 ? 12f : 24f + 2.5f*finger;
                var bend = Quaternion.AngleAxis(-s*amount*tension,Vector3.forward);
                int joint = i+4+3*finger;
                turn[joint] = q * bend;
                turn[joint+1] = turn[joint]*bend;
                turn[joint+2] = turn[joint+1]*bend;
            }
            if (right && reach > .3f && (m == M.Scrape || m == M.Listen || m == M.TouchGlass))
            {
                // Resolve the foremost knuckle or claw against the wall.
                // These offsets come from the bind mesh's two longest
                // fingertips, whose order reverses during the stroke.
                Vector3 middle = q*(rest[i+7]-rest[i+3]) + turn[i+7]*(rest[i+8]-rest[i+7])
                               + turn[i+8]*(rest[i+9]-rest[i+8]);
                Vector3 ring = q*(rest[i+10]-rest[i+3]) + turn[i+10]*(rest[i+11]-rest[i+10])
                             + turn[i+11]*(rest[i+12]-rest[i+11]);
                var end = turn[i+9];
                Vector3 tip = middle + end*new Vector3(-.0275f,-.0297f,-.0094f);
                float fore = Mathf.Max(tip.z,(ring + turn[i+12]*new Vector3(-.030f,-.026f,-.016f)).z);
                fore = Mathf.Max(fore,(middle + end*new Vector3(-.014f,-.027f,-.005f)).z);
                fore = Mathf.Max(fore,(middle + end*new Vector3(-.004f,-.019f,0f)).z);
                tip.z = Mathf.Max(fore,(middle + end*new Vector3(.004f,-.008f,.002f)).z);
                target = Vector3.Lerp(target,goal-tip,Ease(.30f,1f,reach));
            }
            Chain(i+1,upper,target,pole);
        }
    }
}
