#if UNITY_EDITOR
using System;
using UnityEngine;
using Take = Winda.SkeletalMotion.Take;

namespace Winda
{
    // Exercise the same FBX imports, clip sampling and skinned meshes as Play.
    // The caller supplies an empty object in a temporary editor preview scene.
    public static class MotionProbe
    {
        public static void Check(Transform stage, Material material)
        {
            var baked = new Mesh();
            MonsterRig pair = null;
            try
            {
                foreach (string name in new[] { "Pielegniarka", "Pajeczak" })
                {
                    bool spider = name == "Pajeczak";
                    pair = new MonsterRig(stage, name, material, spider ? 1.76377f : 1.66460f);
                    void Sample(Take take, float t) =>
                        pair.Show(Vector3.forward * CorridorCue.PairStart, Vector3.back, take, t, t);
                    Sample(Take.Idle, 0);
                    var skin = stage.GetComponentInChildren<SkinnedMeshRenderer>();
                    if (spider && skin.bones.Length < 76)
                        throw new InvalidOperationException("Brak 24 dodatkowych kości odnóży.");
                    Vector3 feet = (pair.LeftToe.position + pair.RightToe.position) * .5f;
                    Sample(Take.Approach, spider ? 1.8f : 2.4f);
                    float travel = feet.z - (pair.LeftToe.position.z + pair.RightToe.position.z) * .5f;
                    if (!(travel > 2.48f && travel < 2.85f))
                        throw new InvalidOperationException(name + " — sprawdź pozycję stóp na końcu podejścia.");
                    Sample(Take.Strike, .21f);
                    float before = Front(skin, baked);
                    Sample(Take.Strike, .55f);
                    if (!(before - Front(skin, baked) > .27f))
                        throw new InvalidOperationException(name + " — brak ruchu siatki w ataku.");
                    pair.Hide();
                    pair.Dispose();
                    pair = null;
                }
                HelenaPassenger.Check(stage, material);
                BusinessPassenger.Check(stage, material);
                MarianPassenger.Check(stage, material);
                GuestBook.CheckResources();
                if (!ListenerModel.Ready()) throw new InvalidOperationException("Brak modelu, tekstury lub klipów Nasłuchującego.");
                var listener = new ListenerModel(stage,material);
                listener.Pose(ListenerCue.Phase.Listening,ListenerCue.Listen);
                var neutral = listener.Head.rotation;
                var shoe = listener.Left.position;
                listener.Pose(ListenerCue.Phase.Turning,.30f);
                if (Quaternion.Angle(neutral,listener.Head.rotation) < 28f || (shoe-listener.Left.position).magnitude > .025f)
                    throw new InvalidOperationException("Sprawdź odruch głowy i podparcie stóp Nasłuchującego.");
                listener.Pose(ListenerCue.Phase.Rushing,ListenerCue.Charge);
                var stop = stage.InverseTransformPoint(.5f*(listener.Left.position+listener.Right.position));
                if (Mathf.Abs(stop.x+.22f) > .12f || stop.z < 1.48f || stop.z > 1.92f)
                    throw new InvalidOperationException("Sprawdź kierunek i koniec szarży Nasłuchującego.");
                if (!Resources.Load<AudioClip>("Audio/button") || !Resources.Load<AudioClip>("Audio/door_tap") ||
                    !Resources.Load<AudioClip>("Audio/latch"))
                    throw new InvalidOperationException("Brak dźwięków echa przycisków.");
                var echo = new ButtonEchoCue();
                echo.Begin(1);
                echo.Press(2,0);
                echo.Tick(ButtonEchoCue.Answer-.075f);
                listener.AtDoor(echo);
                var ear = stage.InverseTransformPoint(listener.Head.position);
                var wrist = stage.InverseTransformPoint(listener.Hand.position);
                echo.Tick(.075f);
                listener.AtDoor(echo);
                float finger = Front(listener.Skin,baked);
                if (Mathf.Abs(ear.x+.22f) > .07f || ear.y < 1.49f || ear.y > 1.70f ||
                    wrist.z - stage.InverseTransformPoint(listener.Hand.position).z < .04f ||
                    finger < 1.40f || finger > 1.44f)
                    throw new InvalidOperationException("Sprawdź położenie głowy i pukanie Nasłuchującego przy drzwiach.");
                listener.Hide();
                if (!RoomRunner.Ready()) throw new InvalidOperationException("Brak klipów Do01 i Do02.");
                var guest = new RoomRunner(stage, material);
                foreach (bool right in new[] { true, false })
                {
                    float high = 0f, stride = 0f;
                    for (int frame = 0; frame <= 96; frame += 3)
                    {
                        float t = frame/60f;
                        float x = RoomPassageCue.Midpoint + (right ? 1f : -1f)*(t-.8f)*RoomPassageCue.Speed;
                        guest.Pose(x,t,right);
                        var head = guest.Head.position;
                        if ((head.x-x)*(right ? 1 : -1) < .12f || Mathf.Abs(head.z - RoomPassageCue.Depth) > .35f)
                            throw new InvalidOperationException("Błędna orientacja Zszytego.");
                        stride = Mathf.Max(stride,Mathf.Abs(guest.LeftFoot.position.x-guest.RightFoot.position.x));
                        if (frame % 12 != 0) continue;
                        guest.Skin.BakeMesh(baked);
                        foreach (var vertex in baked.vertices)
                            high = Mathf.Max(high,guest.Skin.transform.TransformPoint(vertex).y);
                    }
                    if (stride < .45f || high < 1.5f || high > 1.92f)
                        throw new InvalidOperationException("Sprawdź skalę lub pracę nóg Zszytego.");
                }
                guest.Hide();
                var runner = new BellhopModel(stage, material);
                runner.Begin(false);
                var model = stage.GetComponentInChildren<SkinnedMeshRenderer>();
                var cue = new CorridorCue(1, 4);
                cue.Tick(.01f, LiftMotion.Phase.Moving, 1, false, false);
                cue.Tick(.01f, LiftMotion.Phase.Open, 1, true, false);
                runner.Pose(cue);
                model.BakeMesh(baked);
                float y = 0f;
                foreach (var v in baked.vertices) y = Mathf.Max(y, model.transform.TransformPoint(v).y);
                if (!(y > 1.94f && y < 2.26f))
                    throw new InvalidOperationException($"Wysokość Zmiennika w spoczynku wynosi {y:F2} m.");
                float range = 0f;
                for (int frame = 0; frame < 195; ++frame)
                {
                    cue.Tick(1f / 60f, LiftMotion.Phase.Open, 1, true, false);
                    if (cue.State != CorridorCue.Phase.Running) continue;
                    runner.Pose(cue);
                    Vector3 left = runner.LeftToe.position, right = runner.RightToe.position;
                    range = Mathf.Max(range, Mathf.Abs(left.z - right.z));
                    if (Mathf.Abs(.5f * (left.x + right.x) + .22f) > .24f)
                        throw new InvalidOperationException("Stopy Zmiennika zeszły z osi drzwi.");
                }
                if (range < .45f) throw new InvalidOperationException("Brak pełnego kroku w klipie biegu.");
                Debug.Log($"Sprawdzono biznesmena i odbicie, Helenę, przebieg 01–02, deformację postaci na piętrze 2 i bieg Zmiennika. Wzrost w oczekiwaniu {y:F2} m.");
            }
            finally
            {
                pair?.Dispose();
                UnityEngine.Object.DestroyImmediate(baked);
            }
        }

        static float Front(SkinnedMeshRenderer skin, Mesh baked)
        {
            skin.BakeMesh(baked);
            float front = float.PositiveInfinity;
            foreach (var v in baked.vertices) front = Mathf.Min(front, skin.transform.TransformPoint(v).z);
            return front;
        }
    }
}
#endif
