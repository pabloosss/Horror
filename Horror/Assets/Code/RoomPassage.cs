using UnityEngine;

namespace Winda
{
    // Only the two room hinges and their practical lights belong to this event.
    // Leaving the floor immediately restores both sides, including audio tails.
    sealed class RoomPassage
    {
        sealed class Room
        {
            readonly Transform hinge;
            readonly Quaternion closed;
            readonly Light light;
            readonly float level;
            readonly float swing;
            public readonly AudioSource source;

            public Room(Transform entrance, bool right)
            {
                swing = right ? 90f : -90f;
                hinge = entrance.Find("Drzwi");
                closed = hinge.localRotation;
                light = entrance.Find("Wnętrze/Światło").GetComponent<Light>();
                level = light.intensity;
                source = Sound(entrance, "Klamka", new Vector3(0,1.05f,.52f));
                Set(0);
            }

            public void Set(float fraction)
            {
                hinge.localRotation = closed * Quaternion.Euler(0, swing*fraction, 0);
                // Point lights in these rooms have no shadow map. Block their
                // spill into the corridor when the solid leaf is closed.
                light.intensity = level * Mathf.SmoothStep(0f,1f,fraction*2f);
                light.enabled = fraction > 0;
            }
        }

        readonly Room left, right;
        readonly AudioClip latch, slam, pad;
        readonly AudioSource steps;
        readonly RoomRunner actor;
        readonly ContactShadow shadow;
        RoomPassageCue cue = new RoomPassageCue();
        public bool Active => cue.Active;

        public static bool Ready(Transform hall)
        {
            if (!hall || !RoomRunner.Ready()) return false;
            foreach (string room in new[] { "Pokoj01", "Pokoj02" })
            {
                var light = hall.Find(room + "/Wnętrze/Światło");
                if (!hall.Find(room + "/Drzwi") || !light || !light.GetComponent<Light>()) return false;
            }
            return Resources.Load<AudioClip>("Audio/latch") && Resources.Load<AudioClip>("Audio/slam") &&
                Resources.Load<AudioClip>("Audio/pad");
        }

        public RoomPassage(Transform hall, Material uniform)
        {
            left = new Room(hall.Find("Pokoj01"), false);
            right = new Room(hall.Find("Pokoj02"), true);
            actor = new RoomRunner(hall, uniform);
            shadow = new ContactShadow(hall);
            latch = Resources.Load<AudioClip>("Audio/latch");
            slam = Resources.Load<AudioClip>("Audio/slam");
            pad = Resources.Load<AudioClip>("Audio/pad");
            steps = Sound(hall, "Bose kroki", Vector3.zero);
        }

        static AudioSource Sound(Transform parent, string name, Vector3 position)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            s.transform.SetParent(parent,false);
            s.transform.localPosition = position;
            s.playOnAwake = false;
            s.spatialBlend = .94f;
            s.dopplerLevel = 0;
            s.minDistance = 3.5f;
            s.maxDistance = 12f;
            return s;
        }

        public void Tick(LiftMotion lift, bool watching, bool preview, bool busy)
        {
            bool playing = cue.Active;
            float previous = cue.Time;
            int contacts = cue.Contacts;
            cue.Tick(Time.deltaTime, lift.State, lift.Current, watching, preview, busy);
            if (!cue.Active)
            {
                if (playing) Restore();
                return;
            }
            Room from = cue.ToRight ? left : right, to = cue.ToRight ? right : left;
            if (!playing) from.source.PlayOneShot(latch,.84f);
            if (previous < RoomPassageCue.SecondLatch && cue.Time >= RoomPassageCue.SecondLatch)
                to.source.PlayOneShot(latch,.63f);
            const float impact = RoomPassageCue.Slam - .032f;
            if (previous < impact && cue.Time >= impact) to.source.PlayOneShot(slam);
            left.Set(cue.Opening(false));
            right.Set(cue.Opening(true));
            if (!cue.Visible)
            {
                actor.Hide();
                shadow.Hide();
                return;
            }
            actor.Pose(cue.X, cue.RunTime, cue.ToRight);
            float sign = cue.ToRight ? 1f : -1f;
            shadow.Track(actor.LeftFoot, actor.RightFoot, 0, new Vector3(sign*.105f,0,0));
            steps.transform.localPosition = new Vector3(cue.X,.07f,RoomPassageCue.Depth);
            if (cue.Contacts > contacts)
            {
                steps.pitch = (cue.Contacts & 1) == 1 ? .94f : 1.05f;
                steps.PlayOneShot(pad, Mathf.Abs(cue.X - RoomPassageCue.Midpoint) < 1.40f ? .8f : .52f);
            }
        }

        void Restore()
        {
            left.Set(0);
            right.Set(0);
            left.source.Stop();
            right.source.Stop();
            steps.Stop();
            actor.Hide();
            shadow.Hide();
        }

        public void Reset() { Restore(); cue = new RoomPassageCue(); }
        public void Dispose() => shadow.Dispose();
    }
}
