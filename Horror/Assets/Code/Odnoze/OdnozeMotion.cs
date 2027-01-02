using UnityEngine;
using static UnityEngine.Mathf;

namespace Winda
{
    sealed partial class OdnozePose
    {
        // The feet follow distance, not time. A pause here plants all four
        // hands even if the player spends a minute watching the creature.
        struct Motion
        {
            public float Distance, Reach, Snap, Load, Feint, Twitch, Listen, Breath, Exit;
            public float Roll, Turn, Pitch, Gape, Forward, Side, Height, Sag, Tracking;
        }

        Motion Sequence(TestEvent kind, float p, int floor, float lookX, float lookY)
        {
            float far = floor == 7 ? 3.29f : 6.78f;
            float approach = 0, near = 2.49f;
            var m = new Motion { Exit = .79f, Breath = 1 };
            Opacity = Hold(0,.067f,.919f,1,p);
            switch (kind)
            {
                case TestEvent.OdnozeCeiling:
                    near = 2.97f;
                    approach = .51f*Ease(.035f,.255f,p) + .49f*Ease(.34f,.525f,p);
                    m.Reach = Hold(.40f,.60f,.76f,.87f,p);
                    m.Listen = -Hold(.297f,.326f,.365f,.483f,p);
                    m.Twitch = Hold(.32f,.327f,.348f,.389f,p);
                    break;
                case TestEvent.OdnozeRush:
                    approach = .19f*Ease(.03f,.30f,p) + .81f*Ease(.39f,.60f,p);
                    m.Reach = Hold(.46f,.62f,.72f,.81f,p);
                    m.Snap = Hold(.55f,.607f,.676f,.76f,p);
                    m.Load = Hold(.287f,.358f,.38f,.46f,p);
                    m.Feint = Hold(.205f,.236f,.247f,.31f,p);
                    m.Twitch = Hold(.21f,.226f,.26f,.31f,p);
                    m.Exit = .745f;
                    break;
                case TestEvent.OdnozeBlind:
                    approach = .11f*Ease(.04f,.21f,p) + .89f*Ease(.22f,.62f,p);
                    m.Reach = Hold(.47f,.62f,.78f,.87f,p);
                    m.Snap = Hold(.62f,.659f,.69f,.79f,p);
                    m.Exit = .795f;
                    break;
                case TestEvent.OdnozeDead:
                    // Hang by the rear pair. The head snaps upright before the
                    // chest takes its first breath. The body then scuttles away.
                    float awake = Ease(.451f,.477f,p);
                    near = Lerp(3.29f,2.97f,Ease(.54f,.594f,p));
                    approach = 1;
                    m.Reach = Hold(.43f,.50f,.74f,.85f,p);
                    m.Sag = 1-awake;
                    m.Breath = Ease(.482f,.562f,p);
                    m.Roll = -83*m.Sag + 32*Hold(.458f,.476f,.48f,.517f,p);
                    m.Turn = 48*m.Sag;
                    m.Pitch = -43*m.Sag;
                    m.Height = -.46f*m.Sag;
                    m.Twitch = Hold(.448f,.46f,.514f,.62f,p);
                    m.Gape = .34f*Hold(.464f,.53f,.625f,.746f,p);
                    m.Exit = .76f;
                    break;
                case TestEvent.OdnozePry:
                    // A fixed rear grip. The two leading wrists are driven by
                    // the physical edges of the closing leaves, see Pry().
                    near = 2.59f;
                    approach = .97f+.03f*Ease(.02f,.21f,p);
                    m.Reach = .40f*Hold(.18f,.33f,.72f,.84f,p);
                    m.Twitch = Hold(.30f,.338f,.65f,.75f,p);
                    m.Gape = .48f*Hold(.38f,.57f,.69f,.74f,p);
                    m.Roll = -27*Hold(.19f,.32f,.53f,.71f,p);
                    m.Forward = -.205f;
                    m.Exit = .81f;
                    Opacity = Hold(.02f,.16f,.80f,.94f,p);
                    break;
                case TestEvent.OdnozeDrop:
                    // Start tucked up against the ceiling inside the car.
                    // Drop almost vertically, twist and pull back under the lintel.
                    approach = 1;
                    float drop = Hold(.385f,.44f,.56f,.685f,p);
                    m.Reach = 1-Ease(.695f,.805f,p);
                    m.Height = .70f*(1-Ease(.383f,.443f,p)) - .13f*Hold(.40f,.442f,.45f,.485f,p);
                    m.Forward = 1.095f*(1-Ease(.382f,.44f,p));
                    m.Snap = drop;
                    m.Roll = 27*(1-Ease(.38f,.425f,p)) + 56*drop;
                    m.Side = .32f*(1-Ease(.38f,.44f,p));
                    m.Twitch = Hold(.40f,.44f,.49f,.55f,p);
                    m.Exit = .814f;
                    Opacity = Hold(.31f,.352f,.81f,.92f,p);
                    break;
                case TestEvent.OdnozeFlee:
                    // The first retreat is a decoy. Leave the corridor empty
                    // for nearly two seconds, then cross it in a single burst.
                    approach = (far-2.97f)/(far-near)*(1-Ease(.17f,.36f,p)) + Ease(.55f,.707f,p);
                    m.Reach = .58f*(1-Ease(.128f,.198f,p)) + Hold(.58f,.717f,.802f,.88f,p);
                    m.Snap = Hold(.685f,.723f,.762f,.84f,p);
                    m.Turn = -57*Hold(.128f,.16f,.265f,.35f,p);
                    // A sideways bite. The head crosses the opening first
                    // before twisting, so its teeth clear the door jamb.
                    float bite = Hold(.715f,.744f,.77f,.809f,p);
                    m.Roll = -55*bite;
                    m.Side = .117f*bite;
                    m.Gape = -.82f*Hold(.754f,.766f,.773f,.792f,p);
                    m.Twitch = Hold(.695f,.71f,.73f,.78f,p);
                    m.Exit = .837f;
                    Opacity *= 1-Hold(.28f,.36f,.55f,.606f,p);
                    break;
                case TestEvent.OdnozeMirror:
                    near = 2.88f;
                    approach = 1;
                    m.Reach = Hold(.088f,.50f,.74f,.96f,p);
                    m.Forward = .41f*m.Reach;
                    m.Side = .36f*m.Reach;
                    m.Height = .12f*m.Reach;
                    m.Gape = .32f*Hold(.53f,.59f,.704f,.83f,p);
                    m.Twitch = Hold(.49f,.52f,.54f,.59f,p);
                    m.Exit = .86f;
                    Opacity = Hold(.035f,.15f,.78f,.964f,p);
                    break;
                case TestEvent.OdnozeWatcher:
                    near = 2.57f;
                    approach = Ease(.008f,.2f,p);
                    m.Reach = Hold(.08f,.224f,.79f,.91f,p);
                    m.Tracking = Hold(.10f,.20f,.788f,.885f,p);
                    m.Turn = -39*lookX*m.Tracking;
                    m.Pitch = -26*lookY*m.Tracking;
                    m.Side = .17f*lookX*m.Tracking;
                    m.Height = -.10f*lookY*m.Tracking;
                    m.Roll = (-19*lookX + 21*Hold(.50f,.532f,.65f,.742f,p))*m.Tracking;
                    m.Gape = .22f*Hold(.56f,.71f,.78f,.86f,p);
                    m.Exit = .838f;
                    break;
            }
            // Do not send the arms through the metal when the doors finish closing.
            float back = kind == TestEvent.OdnozeMirror || kind == TestEvent.OdnozePry ? 0 : Ease(m.Exit,.992f,p);
            m.Distance = Lerp(far,near,approach*(1-back));
            Retreat = p >= m.Exit;
            Strike = m.Snap > .34f;
            return m;
        }
    }
}
