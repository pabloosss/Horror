using UnityEngine;

namespace Winda
{
    public enum SpiderMove
    {
        Idle, Walk, Stalk, Crawl, Belly, Sprint, Scuttle,
        SideStep, Retreat, Climb, Ceiling, Drop, Squeeze, Stumble,
        Rise, Breathe, Twitch, Clench, Fingers, Sway, Jerk,
        Listen, Straighten, SnapNeck, Freeze, Rock, Sniff, Scratch,
        Brace, GripFrame, Scrape, Pry, TouchGlass, Headbutt, PressButton,
        Peek, FaceGlass, Crouch, Lunge, Grab, Claw, Pounce,
        Feint, Slam, Recoil, Dead, Bow, CoverEyes, Moustache,
        Photo, Point, Cough, Coat, Nod
    }

    // World space. The contact plane is local XZ, +Z is the actor's forward.
    public struct SpiderPose
    {
        public Vector3 Position, Gaze, LeftHand, RightHand;
        public Quaternion Rotation;
        public float Time, Progress, Distance, LeftReach, RightReach, Intensity;
        public float Injury, Listen, Tension, BackLook;
        public float Echo, EchoYaw, EchoPitch;
        public int Layer;
        public SpiderMove Move;
    }
}
