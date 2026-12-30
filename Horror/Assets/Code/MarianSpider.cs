using UnityEngine;
using Phase = Winda.BusinessCue.Phase;

namespace Winda
{
    sealed partial class MarianPassenger
    {
        public string SpiderLine { get; private set; }
        TestEvent warningEvent;
        bool warned, taken;
        float saidAt;

        void ForgetSpider()
        {
            warningEvent = TestEvent.None;
            warned = taken = false;
            SpiderLine = null;
        }

        // A single short warning supersedes a reminder, not the next request.
        // Voice, subtitles and mouth all take the same line on the same frame.
        void Warn(NightShift shift, Phase phase)
        {
            var id = station.SpiderPreview ? TestEvent.None : station.SpiderEvent;
            if (id != warningEvent)
            {
                warningEvent = id;
                warned = false;
            }
            if (SpiderLine != null && (previous != phase || shift.Speaking ||
                Time.time - saidAt > 4.5f || Time.time - saidAt > 2.45f && !MarianSpeech.Active))
                SpiderLine = null;

            if (warned || id == TestEvent.None || shift.Speaking || SpiderLine != null ||
                phase != Phase.Riding && (phase != Phase.Exiting || id != TestEvent.SpiderTake)) return;
            float time = station.SpiderTime;
            float delay = id == TestEvent.SpiderMimic ? 5.53f : id == TestEvent.SpiderKnock ? 1.15f :
                id == TestEvent.SpiderTake ? 2.16f : id == TestEvent.SpiderPry ? .21f :
                id == TestEvent.SpiderPassenger ? 2.62f : id == TestEvent.SpiderFreeze ? .12f : .91f;
            if (id == TestEvent.SpiderScars) delay = 4.12f;
            if (id == TestEvent.SpiderLimp) delay = 5.08f;
            if (time < delay) return;
            SpiderLine = PassengerLines.SpiderWarning(id, shift.Completed);
            warned = true;
            saidAt = Time.time;
        }

        void SpiderReaction(Phase phase, float t, ref Gesture pose, ref float shot)
        {
            if (phase != Phase.Exiting) taken = false;
            if (station.SpiderPreview) return;
            var id = station.SpiderEvent;
            if (id == TestEvent.None && !taken) return;
            if (phase == Phase.Exiting && (id == TestEvent.SpiderTake || taken))
            {
                taken |= t >= 2.55f;
                pose.wave = false;
                pose.fear = Ease(t,2.1f,2.69f);
                pose.turn = Mathf.Max(pose.turn,Pulse(t,1.9f,2.55f,3.04f,4.4f));
                if (taken) pose.dragTime = t;
                return;
            }
            if (phase == Phase.Exiting && id == TestEvent.SpiderTrail)
            {
                pose.wave = false;
                pose.nod -= 23f*Pulse(t,.86f,1.42f,2.1f,2.82f);
                pose.turn = Mathf.Max(pose.turn,Pulse(t,1.08f,1.48f,1.74f,2.58f));
                pose.fear = Pulse(t,1.12f,1.53f,3.8f,4.92f);
                return;
            }
            if (phase != Phase.Riding) return;

            var point = station.SpiderPoint;
            var local = cabin.InverseTransformPoint(point);
            float p = station.SpiderProgress, time = station.SpiderTime;
            bool glass = id == TestEvent.SpiderReflection || id == TestEvent.SpiderTouch ||
                id == TestEvent.SpiderTooLate && time >= 1f;
            bool roof = id == TestEvent.SpiderCeiling || id == TestEvent.SpiderHang || id == TestEvent.SpiderRace ||
                id == TestEvent.SpiderInverted || (id == TestEvent.SpiderHunt && local.y > 1.96f);
            bool danger = id == TestEvent.SpiderCharge || id == TestEvent.SpiderAttack ||
                id == TestEvent.SpiderFeint || id == TestEvent.SpiderBow || id == TestEvent.SpiderPry ||
                id == TestEvent.SpiderPull || id == TestEvent.SpiderLimp && p > .6f ||
                id == TestEvent.SpiderHunt && station.Shift.Spider.Pass == 3;
            // Even if the operator immediately pins the creature in place,
            // Marian still has time to notice it and warn them.
            float heed = id == TestEvent.SpiderFreeze ?
                Ease(time,0f,.12f) * (1f - Ease(p,.82f,.995f)) : Pulse(p,.015f,.16f,.82f,.995f);
            float glance = Pulse(p,.39f,.50f,.59f,.71f);
            float startle = Pulse(p,.066f,.108f,.136f,.23f);
            float panic = danger ? Pulse(p,.48f,.65f,.78f,.94f) : 0f;
            if (id == TestEvent.SpiderDark)
                startle = Pulse(p,.16f,.20f,.22f,.33f) + Pulse(p,.46f,.50f,.52f,.63f) + Pulse(p,.76f,.80f,.82f,.93f);
            if (id == TestEvent.SpiderMimic)
            {
                // The creature answers each of his four movements a beat later.
                // Keep the lens on the guest while the shutter is open.
                heed *= Ease(time,1.32f,2.18f);
                glance *= Ease(time,5.25f,5.69f);
                startle = Pulse(time,2.22f,2.36f,2.44f,2.88f);
                if (time < 1.65f)
                {
                    pose.id = MarianBehaviour.Moustache;
                    pose.weight = 1f;
                    pose.age = 1.5f * time;
                }
                else if (time < 3.1f)
                {
                    pose.id = MarianBehaviour.Cough;
                    pose.weight = 1f;
                    pose.age = 2.14f * Mathf.InverseLerp(1.65f,3.1f,time);
                }
                else if (time < 6.8f)
                {
                    pose.id = MarianBehaviour.Snap;
                    pose.age = shot = MarianCameraV2.Duration * Mathf.InverseLerp(3.1f,6.8f,time);
                    pose.weight = 1f;
                }
                else pose.nod += 12f * Pulse(time,6.8f,7.13f,7.22f,7.59f);
            }
            if (id == TestEvent.SpiderEavesdrop)
            {
                pose.nod += 7f*heed;
                pose.rest = 0f;
                startle = Pulse(p,.62f,.72f,.76f,.88f);
            }
            if (id == TestEvent.SpiderHide) glance = Pulse(p,.53f,.69f,.78f,.95f);
            if (id == TestEvent.SpiderFlee) startle = Pulse(p,.48f,.54f,.62f,.8f);
            if (id == TestEvent.SpiderLastStep) startle = Pulse(p,.86f,.895f,.92f,.99f);

            if (id == TestEvent.SpiderPassenger)
                glance = Pulse(time,2.2f,2.8f,3.6f,4.2f);
            float check = heed * (1f - glance);
            bool behind = !glass && !roof && local.z > .41f;
            pose.rest = 0f;
            pose.keyLook *= 1f - heed;
            pose.mirrorLook *= 1f - heed;
            pose.blink *= 1f - heed;
            pose.Frighten(new MarianAlarm.Fright
            {
                back = behind ? check : 0f,
                lamp = roof ? check : 0f,
                look = glance * heed,
                jolt = .84f * startle + .49f * panic,
                fear = Mathf.Max(panic, (danger ? .92f : .61f) * heed),
                relief = Pulse(p,.79f,.88f,.91f,1f)
            },point,Further(local),t);
            if (!behind && !roof)
            {
                pose.glass = glass ? mirror.VirtualEye : point;
                pose.mirrorLook = check;
                pose.turn *= 1f - check;
            }
            if (danger || id == TestEvent.SpiderPassenger)
            {
                float brace = .9f * heed;
                pose.lastStance = pose.stance;
                pose.stanceOut = pose.stanceIn * (1f - brace);
                pose.stance = MarianArms.Rail;
                pose.stanceIn = brace;
                pose.leftFree = 1f;
                pose.lean += new Vector3(-.036f,-2.8f,5.3f) * brace;
                if (id == TestEvent.SpiderPassenger) pose.shake += 8f * glance * Mathf.Sin(time*8f);
                if (panic > 0f)
                {
                    // Bring the crook of the elbow between the eyes and the attacker.
                    pose.id = MarianBehaviour.Cough;
                    pose.age = .71f;
                    pose.weight = panic;
                    pose.blink = panic;
                }
            }
            if ((id == TestEvent.SpiderPeek || id == TestEvent.SpiderFingers ||
                 id == TestEvent.SpiderWatcher || id == TestEvent.SpiderCloser ||
                 id == TestEvent.SpiderThreshold || id == TestEvent.SpiderScars) && time < 3.32f)
            {
                pose.id = MarianBehaviour.Point;
                pose.aim = point;
                pose.age = time;
                pose.weight = heed;
            }
            if (id == TestEvent.SpiderQueue && time < MarianCameraV2.Duration)
            {
                pose.id = MarianBehaviour.Snap;
                pose.age = shot = time;
                pose.weight = 1f;
                pose.turn = 0f;
                pose.key = point;
                pose.keyLook = heed;
                pose.further = Further(local);
            }
        }

        // Left shoulder in cabin coordinates. The attacker's hand and Marian
        // share this path, timed from the start of the exit clip.
        public static Vector3 DragPoint(float t)
        {
            var a = new Vector3(-.09f,1.38f,.67f);
            var b = new Vector3(-.16f,1.31f,1.18f);
            var c = new Vector3(-.40f,1.16f,1.67f);
            var d = new Vector3(-1.35f,.96f,2.50f);
            if (t <= 3.1f) return Vector3.Lerp(a,b,Mathf.InverseLerp(2.55f,3.1f,t));
            if (t <= 3.45f) return Vector3.Lerp(b,c,Mathf.InverseLerp(3.1f,3.45f,t));
            return Vector3.Lerp(c,d,Ease(t,3.45f,4.55f));
        }

        sealed partial class Figure
        {
            readonly Transform leftArm;

            void Drag(float t)
            {
                float clutch = Ease(t,2.55f,2.85f);
                float pull = Ease(t,2.86f,4.35f);
                var body = model.transform;
                var up = cabin.up;
                float ShoeHeight() => Mathf.Min(Vector3.Dot(Left.position,up),Vector3.Dot(Right.position,up));
                float floor = ShoeHeight();
                var escape = cabin.TransformDirection(.77f,.26f + .27f * Mathf.Sin(15f * t),-.92f);
                var reach = Quaternion.FromToRotation(hand.position-arm.position,escape);
                arm.rotation = Quaternion.Slerp(Quaternion.identity,reach,clutch) * arm.rotation;
                chest.rotation = Quaternion.AngleAxis(20f * pull, cabin.forward) * chest.rotation;
                neck.rotation = Quaternion.AngleAxis(-16f * pull,cabin.forward) * neck.rotation;
                Vector3 target = cabin.TransformPoint(DragPoint(t));
                // Solve the lean needed to lower his shoulder to the claw.
                // Keep whichever shoe would hit the floor first in contact.
                float required = Vector3.Dot(target,up) - floor;
                float Tilt(Transform foot)
                {
                    Vector3 span = leftArm.position - foot.position;
                    float x = Vector3.Dot(cabin.right,span), y = Vector3.Dot(up,span);
                    float radius = Mathf.Max(.001f,Mathf.Sqrt(x*x + y*y));
                    return (Mathf.Atan2(x,y) + Mathf.Acos(Mathf.Clamp(required / radius,-1f,1f))) * Mathf.Rad2Deg;
                }
                float tilt = clutch * Mathf.Clamp(Mathf.Max(Tilt(Left),Tilt(Right)),0f,49f);
                body.rotation = Quaternion.AngleAxis(tilt,cabin.forward) * body.rotation;
                Vector3 delta = target - leftArm.position;
                body.position += clutch * Vector3.ProjectOnPlane(delta,up) + up * (floor - ShoeHeight());
                relocated = true;
            }
        }
    }
}
