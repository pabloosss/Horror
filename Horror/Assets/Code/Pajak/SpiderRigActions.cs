using UnityEngine;
using M = Winda.SpiderMove;

namespace Winda
{
    internal sealed partial class SpiderRig
    {
        // Progress belongs to the event, not to the render frame. Anticipation,
        // impact and follow-through therefore still meet the sound on slow frames.
        static float Hit(float p) => Pulse(p,.19f,.43f,.58f,1f);
        static float Wind(float p) => Pulse(p,0f,.16f,.19f,.38f);
        static float Act(float p) => Pulse(p,.02f,.3f,.74f,.99f);

        void ShapeBody(ref Shape a, M m, float p, float t)
        {
            float act = Act(p), hit = Hit(p), wind = Wind(p);
            float jab = Pulse(p,.23f,.31f,.35f,.48f);
            switch (m)
            {
                case M.Idle:
                    a.headTurn += 5f*Mathf.Sin(2.4f*t);
                    break;
                case M.Walk:
                    a.lean -= 10f;
                    a.height += .04f;
                    break;
                case M.Stalk:
                    a.lean += 19f;
                    a.height -= .12f;
                    a.headTilt -= 11f;
                    a.spread = .04f;
                    break;
                case M.Crawl: case M.Scuttle: case M.Belly:
                case M.Climb: case M.Ceiling:
                    a.crawl = 1f;
                    a.prone = m == M.Belly ? 1f : m == M.Ceiling ? .36f : m == M.Climb ? .18f : 0f;
                    a.headPitch = 15f + 36f * a.prone;
                    a.roll *= 1.38f;
                    if (m == M.Scuttle) { a.headTilt = 0f; jaw += .42f; }
                    break;
                case M.Sprint:
                    a.lean += 15f;
                    a.headPitch = 9f;
                    a.tension += .23f;
                    jaw += .45f;
                    break;
                case M.SideStep:
                    a.roll += a.side*97f;
                    a.spread = .08f;
                    a.height -= .075f;
                    break;
                case M.Retreat:
                    a.lean -= 9f;
                    a.yaw -= 24f;
                    a.drive = -.05f;
                    break;
                case M.Drop:
                    a.jump = 1f-Ease(.5f,.77f,p);
                    a.height -= .31f*Pulse(p,.54f,.8f,.83f,1f);
                    a.lean += 28f*Pulse(p,.59f,.8f,.84f,1f);
                    a.roll -= 11f*a.jump;
                    break;
                case M.Squeeze:
                    a.yaw += 67f*act;
                    a.roll -= 15f*act;
                    a.side += .095f*act;
                    a.spread = -.07f*act;
                    a.headTilt += 21f*act;
                    break;
                case M.Stumble:
                    a.height -= .34f*hit;
                    a.lean += 48f*hit;
                    a.roll += 18f*hit;
                    a.drive += .16f*hit;
                    a.headPitch += 39f*Pulse(p,.31f,.51f,.64f,.91f);
                    break;
                case M.Rise:
                case M.Dead:
                    a.crawl = m == M.Dead ? 1f : 1f-Ease(.29f,.95f,p);
                    a.prone = m == M.Dead ? 1f : 1f-Ease(.08f,.51f,p);
                    // A limping animal keeps its gaze on the operator when
                    // rising. Only the feigned corpse starts with a limp neck.
                    float limp = a.prone*(1f-a.injury);
                    a.headTilt = 63f*limp;
                    a.headPitch = 72f*limp + 51f*a.injury;
                    a.watch *= 1f-limp;
                    a.roll += 29f*limp;
                    a.headTurn += 33f*limp;
                    jaw = .72f*a.crawl;
                    break;
                case M.Breathe:
                    a.height += .028f*a.breath;
                    a.lean += 7f*a.breath;
                    a.headPitch -= 10f*a.breath;
                    jaw += .24f + .27f*a.breath;
                    break;
                case M.Twitch:
                    a.roll += 9f*Mathf.Sin(48f*t)*act;
                    a.yaw += 8f*Mathf.Cos(36f*t)*act;
                    a.headTilt += 21f*Mathf.Sin(33f*t)*act;
                    break;
                case M.Clench:
                    a.tension = .93f*act;
                    a.lean += 12f*act;
                    break;
                case M.Fingers: a.headPitch += 25f*act; a.watch *= 1f-act; break;
                case M.Sway: a.side += .11f*a.beat; a.roll -= 16f*a.beat; break;
                case M.Jerk:
                    a.yaw -= 27f*jab;
                    a.headPitch -= 32f*jab;
                    a.headTurn += 41f*Pulse(p,.27f,.35f,.41f,.59f);
                    jaw += .54f*jab;
                    break;
                case M.Listen:
                    a.headTilt -= 49f*act;
                    a.headTurn += 26f*act;
                    a.watch -= .62f*act;
                    a.side += .09f*act;
                    break;
                case M.Straighten:
                    float up = Ease(.07f,.88f,p);
                    a.height += .117f*up;
                    a.lean *= 1f-up;
                    a.spread = -.064f*up;
                    a.headTilt *= 1f-up;
                    break;
                case M.SnapNeck:
                    float snap = Ease(.30f,.39f,p);
                    a.headTurn = 161f*snap + 12f*Pulse(p,.32f,.402f,.406f,.56f);
                    a.headTilt -= 26f*snap;
                    a.yaw += 17f*snap;
                    a.watch = 0f;
                    break;
                case M.Freeze:
                    a.lean = 34f;
                    a.height = .79f;
                    a.headTilt = -17f;
                    a.watch = 0f;
                    jaw = .44f;
                    break;
                case M.Rock:
                    a.drive += .125f*Mathf.Sin(3.9f*t);
                    a.lean += 14f*Mathf.Sin(3.9f*t-.4f);
                    break;
                case M.Sniff:
                    float scent = act * (.5f+.5f*Mathf.Sin(p*32f));
                    a.headPitch -= 19f*scent;
                    a.drive += .08f*act;
                    jaw += .22f*scent;
                    break;
                case M.Scratch: a.headTilt += 26f*act; a.roll += 9f*act; break;
                case M.Brace: case M.GripFrame: case M.Scrape:
                    a.roll -= 14f*act;
                    a.side += .09f*act;
                    a.yaw += (m == M.GripFrame ? -25f : 22f)*act;
                    break;
                case M.Pry:
                    a.height -= .143f*act;
                    a.yaw += 9f*Mathf.Sin(24f*t)*hit;
                    a.drive += .19f*act;
                    a.spread += .13f*hit;
                    a.tension += .45f*hit;
                    break;
                case M.TouchGlass: case M.FaceGlass:
                    a.drive += (m == M.TouchGlass ? .08f : .155f)*act;
                    a.lean += (m == M.TouchGlass ? 2f : 18f)*act;
                    a.headTilt -= 18f*act;
                    a.tension *= 1f-act;
                    break;
                case M.Headbutt:
                    a.drive += .17f*hit - .11f*wind;
                    a.lean += 28f*hit - 20f*wind;
                    a.headPitch += 32f*hit;
                    jaw += .6f*hit;
                    break;
                case M.PressButton: case M.Point: a.yaw -= 16f*act; a.headPitch += 12f*act; break;
                case M.Peek:
                    a.side += .16f*act;
                    a.roll -= 26f*act;
                    a.headTilt -= 39f*act;
                    a.yaw += 21f*act;
                    break;
                case M.Crouch:
                    a.height -= .34f;
                    a.spread = .126f;
                    a.lean += 37f;
                    a.tension += .42f;
                    break;
                case M.Lunge: case M.Grab: case M.Claw: case M.Feint:
                case M.Pounce: case M.Slam:
                    a.height -= .24f*wind + .118f*hit;
                    a.drive += (m == M.Feint ? .15f : .28f)*hit - .16f*wind;
                    a.lean += 13f*hit + 11f*wind;
                    a.yaw += (m == M.Claw ? 56f : 13f)*(hit-wind);
                    a.headTilt -= 16f*hit;
                    a.spread += .07f*act;
                    a.tension += .36f*wind;
                    if (m == M.Pounce) a.jump = Pulse(p,.2f,.4f,.66f,.88f);
                    if (m == M.Slam) a.lean += 21f*hit;
                    jaw += .77f*hit;
                    break;
                case M.Recoil:
                    float back = Pulse(p,0f,.15f,.23f,1f);
                    a.drive -= .16f*back;
                    a.lean -= 35f*back;
                    a.headPitch -= 35f*back;
                    a.roll += 10f*back;
                    break;
                case M.Bow:
                    a.lean += 66f*act;
                    a.headPitch += 79f*act;
                    a.watch *= 1f-act;
                    a.drive -= .148f*act;
                    break;
                case M.CoverEyes: a.headPitch += 12f*act; a.tension *= 1f-act; break;
                case M.Moustache: a.headTilt -= 11f*act; a.headPitch -= 7f*act; break;
                case M.Photo: a.headTilt += 14f*act; a.lean -= 7f*act; break;
                case M.Cough:
                    float cough = Pulse(p,.15f,.25f,.31f,.45f) + .72f*Pulse(p,.53f,.62f,.69f,.88f);
                    a.headPitch += 25f*cough;
                    a.lean += 17f*cough;
                    jaw += .55f*cough;
                    break;
                case M.Coat: a.lean -= 14f*act; a.height += .064f*act; break;
                case M.Nod: a.headPitch += 31f*hit-11f*wind; break;
            }
        }
    }
}
