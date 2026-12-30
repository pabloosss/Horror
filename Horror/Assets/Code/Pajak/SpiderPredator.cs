using UnityEngine;
using M = Winda.SpiderMove;

namespace Winda
{
    // Geometry follows Modele/Korytarze/kabina.py. Each cue samples a
    // normalized timeline, including the hand target and the prop it moves.
    sealed partial class SpiderStaging
    {
        public static Vector3 Gouge(float depth) => V(-1.345f,1.72f-.62f*depth,.56f-.22f*depth);

        void Predator(SpiderDirector brain, Vector3 door, Vector3 mark, Vector3 deep, bool calm)
        {
            switch (brain.Kind)
            {
                case TestEvent.SpiderThreshold:
                    // The silhouette starts below the sill. The palms hold the
                    // rim until the body clears the floor, then the elbows pull.
                    Prop = 75;
                    float lift = Ease(.07f,.47f), drag = Ease(.39f,.79f);
                    Body.Position = V(-.23f,-.58f*(1f-lift),1.85f-1.10f*drag);
                    Body.Distance = 1.10f*drag;
                    Act(M.Belly,0,.79f);
                    Left(V(.01f,.085f,1.14f),Window(.07f,.16f,.45f,.60f));
                    Right(V(-.47f,.077f,1.12f),Window(.012f,.10f,.38f,.51f));
                    if (p >= .79f) Act(M.Rise,.79f,1);
                    break;
                case TestEvent.SpiderTrail:
                    // He crosses the threshold at about 2.5 seconds. Follow
                    // him on the far side of the lintel without cutting through it.
                    Travel(M.Ceiling,V(-.61f,2.62f,2.35f),V(-.27f,2.62f,4.21f),.31f,.96f);
                    Body.Rotation = Quaternion.LookRotation(Vector3.forward,Vector3.down);
                    Body.Tension = .87f*Window(.24f,.37f,.83f,.97f);
                    if (p < .28f) Act(M.Crawl,0,.28f);
                    Right(V(-.73f,2.47f,2.79f),Window(.03f,.14f,.25f,.37f));
                    break;
                case TestEvent.SpiderEcho:
                    Body.Position = mark;
                    float respond = Window(.06f,.19f,.81f,.94f);
                    Body.Echo = respond;
                    Body.EchoYaw = -brain.EchoYaw;
                    Body.EchoPitch = Mathf.Clamp(brain.EchoPitch,-38f,40f);
                    if (p < .13f) Act(M.Listen,0,.13f);
                    else if (p < .83f)
                    {
                        Act(M.Sway,.13f,.83f);
                        Body.Tension = brain.Noise;
                    }
                    else Act(M.Jerk,.83f,1);
                    break;
                case TestEvent.SpiderLimp:
                    Vector3 halfway = Floor(-.34f,3.04f);
                    if (p < .48f) Travel(M.Belly,deep,halfway,0,.48f);
                    else if (p < .65f) { Body.Position = halfway; Act(M.Rise,.48f,.65f); }
                    else if (p < .88f) Travel(M.Sprint,halfway,Floor(-.23f,.70f),.65f,.88f);
                    else { Body.Position = Floor(-.23f,.70f); Act(M.Claw,.88f,1); }
                    Body.Injury = 1f-Ease(.48f,.64f);
                    break;
                case TestEvent.SpiderHide:
                    // When seen, duck back into the passenger's silhouette.
                    // A final look comes from the opposite shoulder.
                    float duck = brain.Cover*Window(.12f,.29f,.69f,.87f);
                    float peek = Window(.06f,.22f,.58f,.78f)*(1f-duck);
                    Body.Position = Floor(.93f-.44f*peek+.11f*duck,.72f+.08f*peek);
                    Body.Rotation = Quaternion.Euler(0,154f+42f*peek-12f*duck,0);
                    if (p < .67f)
                    {
                        Act(M.Peek,0,.67f);
                        Body.Progress = .42f*peek;
                    }
                    else Act(M.Straighten,.67f,1);
                    Body.Tension = duck;
                    break;
                case TestEvent.SpiderEavesdrop:
                    // Fully closed for the first listen. A narrow inspection
                    // gap opens at the ear, then responds to operator movement.
                    float listen = Window(.13f,.26f,.70f,.84f);
                    Door = 1f-Window(.02f,.19f,.72f,.89f) +
                        (.17f+.16f*brain.Noise)*Window(.27f,.36f,.61f,.71f);
                    Body.Position = Floor(-.22f+.055f*brain.Noise*listen,1.92f-.23f*listen);
                    Body.Listen = listen;
                    Body.Tension = brain.Noise;
                    if (p < .73f) Act(M.Listen,0,.73f);
                    else Act(M.Recoil,.73f,1);
                    Right(V(-.64f,1.52f,1.36f),listen);
                    break;
                case TestEvent.SpiderScars:
                    Vector3 byWall = Floor(-.765f,.32f);
                    if (p < .29f) Travel(M.Stalk,door,byWall,0,.29f);
                    else if (p < .76f) { Body.Position = byWall; Act(M.Scrape,.29f,.76f); }
                    else Travel(M.Retreat,byWall,door,.76f,1);
                    Body.Rotation = Quaternion.Euler(0,199f+71f*Window(.21f,.36f,.71f,.82f),0);
                    Cuts = Ease(SpiderCatalog.ClawsOnWall,.67f);
                    Right(Gouge(Cuts),Window(.30f,SpiderCatalog.ClawsOnWall,.67f,.75f));
                    break;
                case TestEvent.SpiderInverted:
                    float approach = Window(.03f,.39f,.76f,.96f);
                    float hang = Window(.30f,.54f,.69f,.84f);
                    Body.Position = V(-.12f,2.425f,.47f-.26f*approach);
                    Body.Rotation = Quaternion.AngleAxis(-10f*hang,Vector3.right)*Overhead;
                    Body.Distance = .26f*approach;
                    Act(M.Crawl);
                    Body.Tension = hang;
                    Left(V(-.54f,2.41f,-.17f),hang);
                    Right(V(.32f,2.41f,-.13f),hang);
                    break;
                case TestEvent.SpiderFlee:
                    // A single fade up, no flashes. The fast retreat follows
                    // the light crossing the threshold even in calm mode.
                    float dusk = Window(0,.17f,.43f,calm ? .69f : .54f);
                    Lamp = 1f - (calm ? .52f : .86f)*dusk;
                    Shade = dusk*(calm ? .18f : .36f);
                    float start = calm ? .56f : .49f;
                    if (p < start) Travel(M.Crawl,deep,door,.09f,.47f);
                    else if (p < start+.16f) { Body.Position = door; Act(M.Recoil,start,start+.16f); }
                    else Travel(M.Scuttle,door,deep,start+.16f,1);
                    Body.Rotation = Quaternion.Euler(0,180+180*Ease(start+.03f,start+.17f),0);
                    break;
                case TestEvent.SpiderBackwards:
                    Travel(M.Retreat,Floor(-.34f,3.17f),Floor(-.34f,.51f),.06f,.75f);
                    Body.Rotation = Quaternion.Euler(0,0,0);
                    Body.BackLook = .84f+.16f*Ease(.14f,.67f);
                    if (p >= .75f) Act(M.Breathe,.75f,1);
                    break;
                case TestEvent.SpiderPull:
                    Vector3 near = Floor(-.04f,.05f);
                    if (p < .39f) Travel(M.Stalk,mark,near,0,.39f);
                    else
                    {
                        Act(p < .82f ? M.Grab : M.Recoil,p < .82f ? .39f : .82f,p < .82f ? .82f : 1f);
                        Pull = Window(.56f,.68f,.74f,.91f);
                        Body.Position = near + V(0,0,.09f*Pull+.24f*Ease(.82f,.98f));
                        float reach = Window(.39f,.54f,.75f,.84f);
                        Left(V(.16f,1.37f,-.85f+.17f*Pull),reach);
                        Right(V(-.22f,1.34f,-.83f+.17f*Pull),reach);
                    }
                    break;
                case TestEvent.SpiderHunt:
                    Hunt(brain,door,mark,deep);
                    break;
            }
        }

        void Hunt(SpiderDirector brain, Vector3 door, Vector3 mark, Vector3 deep)
        {
            float side = brain.HuntSide;
            Body.Tension = Mathf.Clamp01(brain.Pressure + brain.Noise*.36f);
            switch (brain.Pass)
            {
                case 0:
                    float reveal = Window(.03f,.28f,.73f,.96f)*(1f-.57f*brain.Cover);
                    Body.Position = Floor(-.22f+side*(1.18f-.73f*reveal),2.18f);
                    Body.Rotation = Quaternion.Euler(0,180+side*32f,0);
                    Act(M.Peek);
                    Body.Listen = brain.Noise;
                    break;
                case 1:
                    // False retreat. Turn around only after stopping, then
                    // return at a different speed and in a lower stance.
                    if (p < .46f) Travel(M.Walk,mark,deep,.01f,.45f);
                    else if (p < .64f) { Body.Position = deep; Act(M.Crouch,.46f,.64f); }
                    else Travel(M.Scuttle,deep,door,.64f,.95f);
                    Body.Rotation = Quaternion.Euler(0,180*side*Ease(.42f,.63f),0);
                    break;
                case 2:
                    Travel(M.Ceiling,V(-.22f+.48f*side,2.62f,4.54f),V(-.22f,2.62f,2.12f),.07f,.80f);
                    Body.Rotation = Overhead;
                    Right(V(-.68f,2.14f,1.55f),Window(.61f,.78f,.87f,1));
                    break;
                default:
                    Vector3 spring = Floor(-.22f+.16f*side,1.64f);
                    if (p < .46f) Travel(M.Stalk,mark,spring,.06f,.46f);
                    else if (p < .64f) { Body.Position = spring; Act(M.Crouch,.46f,.64f); }
                    else Attack(.64f,.87f,1,spring,Floor(-.14f,-.08f),.47f);
                    break;
            }
        }
    }
}
