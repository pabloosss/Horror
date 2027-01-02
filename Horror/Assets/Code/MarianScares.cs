using UnityEngine;
using Phase = Winda.GuestCue.Phase;

namespace Winda
{
    sealed partial class MarianPassenger
    {
        // Fix these marks to the cabin at the cut. Turning the camera must
        // not drag Marian with it or move what he sees behind the operator.
        Vector3 nearEyes, behind;

        void ResetScare()
        {
            nearEyes = behind = default;
            historyCount = 0;
        }

        // Follow the skull over the shoulder. In Martwy punkt he keeps breathing
        // while the creature holds its position. He recoils only when the jaws open.
        void WatchCeiling(OdnozeEvent encounter, Vector3 head, ref Gesture pose)
        {
            float p = encounter.Progress;
            // In the moving cabin he sees only the reflection. The startled
            // glance returns to the player before the image fades.
            if (encounter.Kind == TestEvent.OdnozeMirror)
            {
                float glass = Pulse(p,.12f,.33f,.60f,.80f);
                pose.glass = mirror.VirtualEye;
                pose.mirrorLook = glass;
                pose.doors *= 1-glass;
                pose.keyLook *= 1-glass;
                pose.turn = Mathf.Lerp(pose.turn,.91f,Pulse(p,.64f,.78f,.86f,1f));
                pose.fear = Pulse(p,.32f,.53f,.78f,.99f);
                pose.lean.z += 3f*glass;
                return;
            }
            float notice = Pulse(p,.06f,.22f,.79f,1f);
            float flinch = encounter.Kind switch
            {
                TestEvent.OdnozeRush => Pulse(p,.54f,.61f,.65f,.79f),
                TestEvent.OdnozeBlind => Pulse(p,OdnozeEvent.RevealAt,.665f,.71f,.83f),
                TestEvent.OdnozeDead => Pulse(p,.465f,.498f,.524f,.62f),
                TestEvent.OdnozePry => Pulse(p,.30f,.39f,.49f,.65f) + .5f*Pulse(p,.74f,.79f,.81f,.87f),
                TestEvent.OdnozeDrop => Pulse(p,.401f,.446f,.49f,.597f),
                TestEvent.OdnozeFlee => Pulse(p,.696f,.734f,.767f,.88f),
                _ => 0
            };
            if (encounter.Kind == TestEvent.OdnozeDrop)
                notice = Pulse(p,.29f,.42f,.74f,.96f);
            if (encounter.Kind == TestEvent.OdnozeFlee)
            {
                // He relaxes too early and turns to the operator.
                float fooled = Pulse(p,.28f,.42f,.566f,.68f);
                notice *= 1-fooled;
                pose.turn = Mathf.Lerp(pose.turn,.92f,fooled);
            }
            if (encounter.Kind == TestEvent.OdnozeWatcher)
                pose.tilt += 8f*Pulse(p,.48f,.58f,.64f,.78f);
            pose.rest *= 1f - notice;
            pose.mirrorLook *= 1f - notice;
            pose.keyLook *= 1f - notice;
            pose.Frighten(new MarianAlarm.Fright
            {
                back = notice * (1f - .42f * flinch),
                fear = Mathf.Max(.64f * notice, flinch),
                jolt = flinch,
                relief = Pulse(p, .79f, .89f, .92f, 1f)
            }, head, Further(cabin.InverseTransformPoint(head)), encounter.Time);
            pose.blink = Mathf.Max(pose.blink, flinch);
            pose.lean.z += 4f * flinch;
        }

        void React(NightShift shift, Transform viewer, ref Gesture pose)
        {
            var scare = shift.Scare;
            float p = scare.Progress;
            float startle = Pulse(p, .05f, .12f, .15f, .28f);
            float alert = Pulse(p, .06f, .27f, .73f, .98f);
            switch (scare.Kind)
            {
                case TestEvent.RoofSteps:
                    // The steps travel from the doors to the back wall.
                    pose.Frighten(new MarianAlarm.Fright { jolt = .72f * startle,
                        lamp = alert, fear = .54f * alert, look = .75f * Pulse(p, .73f, .84f, .9f, 1f) },
                        default, 0f, scare.Time);
                    pose.yaw += alert * Mathf.Lerp(24f, -23f, Ease(p, .2f, .76f));
                    break;

                case TestEvent.ExtraPassenger:
                case TestEvent.GlassBreath:
                    // Check the glass, then the operator's reaction.
                    float glass = Pulse(p, .13f, .34f, .59f, .76f);
                    pose.turn = Mathf.Lerp(pose.turn, .88f * Pulse(p, .61f, .74f, .85f, 1f), alert);
                    pose.keyLook *= 1f - glass;
                    pose.doors *= 1f - glass;
                    pose.glass = mirror.VirtualEye;
                    pose.mirrorLook = glass;
                    pose.fear = alert * (scare.Kind == TestEvent.GlassBreath ? .44f : .91f);
                    pose.lean.z += 3f * glass;
                    break;

                case TestEvent.Basement:
                    // Look down on the descent, then up at the indicator.
                    pose.lookDown = Mathf.Max(pose.lookDown, .81f * Pulse(p, .01f, .09f, .14f, .23f));
                    pose.Await(Pulse(p, .16f, .26f, .59f, .74f));
                    pose.fear = .73f * alert;
                    pose.turn = Mathf.Max(pose.turn, .93f * Pulse(p, .62f, .74f, .83f, .95f));
                    break;

                case TestEvent.Blackout:
                    if (p < .19f || p >= .78f) { nearEyes = default; break; }
                    if (nearEyes == Vector3.zero)
                    {
                        var way = Vector3.ProjectOnPlane(viewer.forward, cabin.up).normalized;
                        nearEyes = cabin.InverseTransformPoint(viewer.position + .39f * way);
                        nearEyes.y += .02f + .11f * Vector3.Dot(viewer.forward, cabin.up);
                    }
                    pose.close = nearEyes;
                    pose.turn = pose.fear = 1f;
                    pose.keyLook = pose.mirrorLook = pose.doors = pose.blink = pose.rest = 0f;
                    pose.tilt = 7f;
                    break;

                case TestEvent.BehindYou:
                    float stop = Pulse(p, RideScares.SilenceAt, .54f, .90f, 1f);
                    pose.turn = Mathf.Max(pose.turn, Pulse(p, 0f, .15f, RideScares.SilenceAt, .54f)) * (1f - stop);
                    pose.doors *= 1f - Mathf.Max(pose.turn, stop);
                    if (stop <= 0f) break;
                    if (behind == Vector3.zero)
                        behind = cabin.InverseTransformPoint(viewer.position - .54f * viewer.forward +
                            .34f * viewer.right + .14f * cabin.up);
                    pose.glass = cabin.TransformPoint(behind);
                    pose.mirrorLook = pose.fear = stop;
                    pose.rest *= 1f - stop;
                    pose.blink *= 1f - stop;
                    pose.shoulders += .43f * stop;
                    break;

                case TestEvent.MirrorDelay:
                    // Give even a quiet ride a clearly legible change of pose.
                    pose.turn = Mathf.Max(pose.turn, Pulse(p, .12f, .23f, .39f, .5f));
                    pose.mirrorLook = Pulse(p, .43f, .55f, .7f, .86f);
                    pose.doors *= 1f - Mathf.Max(pose.turn, pose.mirrorLook);
                    pose.tilt += 11f * pose.mirrorLook;
                    pose.concern = .68f * alert;
                    break;

                case TestEvent.RoguePanel:
                    var key = station.KeyPosition(Mathf.Clamp(scare.FalseFloor, 0, shift.Lift.Count - 1));
                    pose.Frighten(new MarianAlarm.Fright { back = alert, jolt = startle, fear = .57f * alert },
                        key, Further(cabin.InverseTransformPoint(key)), scare.Time);
                    break;
            }
        }

        // Record only pose inputs. Replaying a frame resamples the same clip,
        // hands, camera and lips, with no second audio source or behaviour tick.
        struct Frame
        {
            public float time, clock, shot, settle;
            public Gesture pose;
            public MarianSpeech.Expression voice;
            public Vector3 viewer, origin;
        }

        const int Capacity = 72;
        readonly Frame[] history = new Frame[Capacity];
        int historyCount, newest;

        void Delay(RideScares scare, float t, Vector3 viewer, Gesture pose, float shot, int trip, float settle)
        {
            float now = scare.Time;
            if (historyCount != 0 && now < history[newest].time) historyCount = 0;
            if (historyCount == 0 || now - history[newest].time >= 1f / 96f)
            {
                newest = (newest + 1) % Capacity;
                historyCount = Mathf.Min(Capacity, historyCount + 1);
                history[newest] = new Frame { time = now, clock = t, pose = pose, shot = shot, settle = settle,
                    viewer = viewer, origin = cabin.position, voice = MarianSpeech.Capture() };
            }
            // Fall behind, then catch up before the two cameras share one rig.
            float lag = Mathf.Min(.58f, now * .76f) * (1f - Ease(scare.Progress, .72f, 1f));
            int i = newest;
            for (int n = 1; n < historyCount; ++n)
            {
                int older = (i + Capacity - 1) % Capacity;
                if (now - lag >= .5f * (history[i].time + history[older].time)) break;
                i = older;
            }
            var frame = history[i];
            // LiftStation moves the cabin vertically while this frame waits.
            var travel = cabin.position - frame.origin;
            frame.pose.key += travel;
            frame.pose.aim += travel;
            frame.pose.glass += travel;
            reflected.Sample(Phase.Riding, frame.clock, frame.settle, frame.viewer + travel,
                frame.pose, frame.shot, trip, speech: frame.voice);
        }
    }
}
