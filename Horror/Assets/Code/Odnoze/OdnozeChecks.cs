#if UNITY_EDITOR
using System;
using UnityEngine;
using static Winda.OdnozePose;

namespace Winda
{
    // Test the deformed surface, including teeth and claws, without a camera or GPU.
    static class OdnozeChecks
    {
        public static void Run()
        {
            var pose = new OdnozePose();
            pose.Sample(TestEvent.OdnozeCeiling,.57f,4.9f,2,true);
            var mesh = new OdnozeModel().Make(pose);
            try
            {
                var vertices = mesh.vertices;
                var weights = mesh.boneWeights;
                var bind = mesh.bindposes;
                var skin = new Matrix4x4[Count];
                if (vertices.Length == 0 || weights.Length != vertices.Length || bind.Length != Count)
                    throw new InvalidOperationException("Odnóże — niekompletny szkielet lub siatka.");
                foreach (var w in weights)
                    if ((uint)w.boneIndex0 >= Count || (uint)w.boneIndex1 >= Count ||
                        !(w.weight0 >= 0 && w.weight1 >= 0 && Mathf.Abs(w.weight0+w.weight1-1) < .001f))
                        throw new InvalidOperationException("Odnóże — nieprawidłowe wagi kości.");

                foreach (int floor in new[] {2,7})
                for (var kind = TestEvent.OdnozeCeiling; kind <= TestEvent.OdnozeWatcher; ++kind)
                {
                    bool attacked = false;
                    bool glass = kind == TestEvent.OdnozeMirror;
                    bool pry = kind == TestEvent.OdnozePry;
                    var lift = new LiftMotion(8,3.2f,1f,2f);
                    lift.StartAt(floor);
                    lift.Select(0);
                    if (pry) lift.CatchDoors();
                    for (int frame = 0; frame <= 100; ++frame)
                    {
                        float p = frame / 100f;
                        if (pry && frame > 0) lift.Tick(LiftMotion.PryDuration/100);
                        float look = floor == 2 ? -1 : 1;
                        pose.Sample(kind,p,p*OdnozeEvent.Duration(kind),floor,
                            kind != TestEvent.OdnozeBlind || p <= OdnozeEvent.StopAt || p > OdnozeEvent.RevealAt,
                            look,look,lift.DoorOpen);
                        attacked |= pose.Strike && pose.Jaw > .9f && pose.Head.z < .1f;
                        for (int hand = 0; hand < 4; ++hand)
                        {
                            bool holding = kind == TestEvent.OdnozeWatcher && p >= .25f && p <= .78f ||
                                kind == TestEvent.OdnozeDead && p < .44f || pose.Strike && pose.Head.z < .1f;
                            if (holding && pose.Lift[hand] > .001f)
                                throw new InvalidOperationException($"Odnóże {kind} — łapa {hand} w powietrzu przy {frame}%.");
                            var wrist = pose.Place[Arm+hand*HandBones+2];
                            float offset = glass ? Mathf.Abs(wrist.y-2.573f) : pry && hand < 2 ?
                                Mathf.Abs(.73f*lift.DoorOpen-Mathf.Abs(wrist.x)-.066f) :
                                Mathf.Abs(Wall-Mathf.Abs(wrist.x)-.059f);
                            if (pose.Lift[hand] == 0 && offset > .001f)
                                throw new InvalidOperationException($"Odnóże {kind} — brak podparcia dłoni {hand}.");
                        }
                        for (int i = 0; i < Count; ++i) skin[i] = pose.Matrix(i)*bind[i];
                        for (int i = 0; i < vertices.Length; ++i)
                        {
                            var v = vertices[i];
                            var w = weights[i];
                            var point = skin[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0 +
                                        skin[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1;
                            if (pry && point.z > 1.264f && point.z < 1.406f &&
                                Mathf.Abs(point.x) > .73f*lift.DoorOpen-.0065f)
                                throw new InvalidOperationException($"Odnóże — palce przecinają drzwi przy {frame}%.");
                            if (glass ? !FitsCabin(point) : !Fits(point,floor))
                                throw new InvalidOperationException(
                                    $"Odnóże {kind} — piętro {floor}, postęp {frame}%, punkt {i} poza korytarzem {point}.");
                        }
                    }
                    bool lunge = kind == TestEvent.OdnozeRush || kind == TestEvent.OdnozeBlind ||
                        kind == TestEvent.OdnozeDrop || kind == TestEvent.OdnozeFlee;
                    if (attacked != lunge)
                        throw new InvalidOperationException($"Odnóże {kind} — sprawdź zasięg skoku i rozwarcie szczęk.");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        static bool FitsCabin(Vector3 point)
        {
            var q = OdnozeRig.CabinMount + OdnozeRig.ToMirror*(point*OdnozeRig.CabinScale);
            if (Mathf.Abs(q.x) < .81f && Mathf.Abs(q.z+.06f) < .724f && q.y > 2.455f) return false;
            return Mathf.Abs(q.x) < 1.30f && q.z > -1.285f && q.z < 1.1f && q.y > .4f && q.y < 2.491f;
        }

        // Metres from the door centre. The floor 2 sign and floor 7 arch differ.
        static bool Fits(Vector3 point, int floor)
        {
            float x = Mathf.Abs(point.x), y = point.y, z = point.z;
            if (!(x <= Wall+.002f && y > .4f && y < 2.67f && z > -.35f && z < 8.15f)) return false;
            if (z >= 1.15f && z <= 1.50f && (x > .73f || y > 2.16f)) return false;
            if (floor == 2 && z >= 4.52f && z < 4.56f && x < .72f && y > 2.27f) return false;
            if (floor == 7 && z >= 4.38f && (x > 1.18f || y > 2.30f)) return false;
            if (y < 2.54f) return true;
            float dz = floor == 7 ? z-2.8f : z < 4.75f ? z-3.15f : z-6.35f;
            float radius = Mathf.Sqrt(x*x+dz*dz);
            float lamp = radius < .012f ? .124f : radius < .06f ? .105f : radius < .116f ? .101f :
                         radius < .154f ? .08f : radius < .171f ? .053f : radius < .192f ? .03f : 0f;
            return y < 2.67f-lamp;
        }
    }
}
#endif
