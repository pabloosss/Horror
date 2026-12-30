using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Winda
{
    // One instance per view, driven by the passenger's pose clock. No Update,
    // Animator or Rigidbody: resampling a paused pose does not advance the prop.
    sealed class MarianCameraV2
    {
        public const float Duration = 4.5f;
        const float Exposure = 2.22f, Wind = 3.34f;
        public float Squint { get; private set; }
        public bool Ready { get; private set; }
        // Marian's other belongings share this material.
        public Material Paint => metal;

        readonly Transform neck, hips, eyes, axis, eyeUp;
        readonly Grip right, left;
        readonly Transform camera, focus, release, lever, lamp, cloth;
        readonly ShirtCorner corner;
        readonly Light flash;
        readonly AudioSource sound;
        readonly AudioClip shutterSound, filmSound;
        readonly Ribbon strap;
        readonly Material metal;
        readonly Texture2D swatches;
        readonly List<Mesh> owned = new List<Mesh>(7);
        readonly int layer;
        float lastShot = -1f;

        public MarianCameraV2(Transform model, Transform[] bones, bool reflection = false)
        {
            Transform Find(string name)
            {
                foreach (var b in bones) if (b.name == name) return b;
                return null;
            }
            neck = Find("Neck");
            hips = Find("Hips");
            eyes = Find("EyeCentre");
            axis = Find("EyeAxis");
            eyeUp = Find("EyeUp");
            right = new Grip(Find, "Right");
            left = new Grip(Find, "Left");
            if (!neck || !hips || !eyes || !axis || !left.Valid || !right.Valid) return;

            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            layer = skin ? skin.gameObject.layer : model.gameObject.layer;
            var shader = Shader.Find("Standard");
            if (!shader) shader = Resources.Load<Shader>("Helena/Odbicie");
            if (!shader) return;
            swatches = Parts.Palette();
            metal = new Material(shader) { name = "Marian • aparat", mainTexture = swatches };
            if (metal.HasProperty("_Glossiness")) metal.SetFloat("_Glossiness", .38f);
            if (metal.HasProperty("_Metallic")) metal.SetFloat("_Metallic", .26f);

            camera = Piece(model, Parts.Body());
            // The T-pose has been scaled to 1.75 m. Construct the prop in world metres.
            var s = camera.lossyScale;
            camera.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            focus = Piece(camera, Parts.Lens());
            release = Piece(camera, Parts.Shutter());
            lever = Piece(camera, Parts.Winder());
            lever.localPosition = new Vector3(.055f, .046f, -.009f);
            lamp = Piece(camera, Parts.Bulb());
            lamp.localPosition = new Vector3(0, .051f, .023f);
            lamp.gameObject.SetActive(false);
            strap = new Ribbon();
            Piece(camera, strap.mesh);
            corner = new ShirtCorner();
            cloth = Piece(camera, corner.mesh);
            cloth.gameObject.SetActive(false);

            if (!reflection)
            {
                flash = lamp.gameObject.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.shadows = LightShadows.None;
                flash.color = new Color(.86f, .91f, 1f);
                flash.range = 2.3f;
                sound = camera.gameObject.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.spatialBlend = .89f;
                sound.dopplerLevel = 0f;
                sound.minDistance = .9f;
                sound.maxDistance = 5f;
                shutterSound = Mechanism(false);
                filmSound = Mechanism(true);
            }
            Ready = true;
        }

        Transform Piece(Transform parent, Mesh mesh)
        {
            owned.Add(mesh);
            var obj = new GameObject(mesh.name) { layer = layer };
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = metal;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return obj.transform;
        }

        static float Ease(float a, float b, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        // What stays in the eyes of somebody who looked into the flash.
        public static float Glare(float shot) => shot < Exposure ? 0f : Mathf.Exp(-3.4f * (shot - Exposure));

        static float Pulse(float t, float a, float b, float c, float d) =>
            Ease(a, b, t) * (1f - Ease(c, d, t));

        // t = phase time, shotTime = seconds since the start of the photograph,
        // or -1 outside the gesture. Call *after* the body clip and neck rotations.
        public void Sample(float t, float inspect, float shotTime = -1f, float settle = 0f, bool walking = false,
                           int action = 0, float actionTime = 0f, float brake = 0f, float impulse = 0f,
                           float nerves = 0f, float fade = 1f, float carryRight = 0f, float carryLeft = 0f)
        {
            if (!Ready) return;
            float weight = walking ? 0f : Mathf.Clamp01(1f - settle);
            float shot = walking ? -1f : shotTime;
            // A photograph of the operator can be interrupted like any other gesture.
            if (action == MarianBehaviour.Snap) weight *= Mathf.Clamp01(fade);
            // A real exposure owns both hands. The abandoned shot only borrows
            // the reach and focus poses, never the shutter, light or sound clock.
            float w = shot < 0f ? weight * Mathf.Clamp01(fade) : 0f;
            float u = actionTime;
            float wipe = action == 8 ? w : 0f;
            float check = action == 9 ? w : 0f;
            float strapFix = action == 10 ? w : 0f;
            float cancel = action == 11 ? w : 0f;
            float clean = wipe * Pulse(u, .52f, 1.25f, 3.7f, 4.22f);
            float read = check * (Pulse(u, .44f, 1.25f, 1.76f, 2.6f)
                                + .14f * Pulse(u, 1.47f, 1.8f, 1.98f, 2.24f));
            float tug = strapFix * Pulse(u, .79f, 1.43f, 1.76f, 2.58f);
            float abandon = cancel * Pulse(u, .8f, 1.63f, 2.03f, 3.08f);
            float hold = weight * Pulse(shot, 0f, .78f, 3.74f, Duration)
                       + cancel * Pulse(u, 0f, .8f, 3.11f, 3.8f);
            float lift = weight * Pulse(shot, .77f, 1.61f, 2.52f, 3.27f)
                       + abandon * (.84f - .09f * Ease(1.63f, 1.99f, u));
            float adjust = Mathf.Clamp01(inspect) * weight * (1f - hold);
            float press = Pulse(shot, 2.09f, Exposure, 2.28f, 2.43f) * weight;
            float wind = Pulse(shot, 3.26f, 3.59f, 3.64f, 3.81f) * weight;
            float turn = weight * Pulse(shot, 1.42f, 1.94f, 2.66f, 3.45f)
                       + .36f * cancel * Pulse(u, 1.24f, 1.91f, 2.06f, 2.73f);
            float steady = Mathf.Clamp01(brake) * weight;
            float reach = wipe * Pulse(u, 0f, .69f, 4.12f, 4.8f)
                        + check * Pulse(u, 0f, .61f, 2.57f, 3.2f)
                        + strapFix * Pulse(u, .24f, .94f, 2.48f, 3.22f);
            carryRight *= weight;
            carryLeft *= weight;
            float grip = Mathf.Max(Mathf.Max(hold + adjust, reach), Mathf.Max(steady, carryRight));
            Squint = weight * Pulse(shot, 1.32f, 1.65f, 2.56f, 2.95f)
                   + .48f * cancel * Pulse(u, 1.32f, 1.67f, 1.84f, 2.23f);

            var up = (neck.position - hips.position).normalized;
            var across = right.Shoulder - left.Shoulder;
            var front = Vector3.Cross(across, up).normalized;
            var torso = Quaternion.LookRotation(front, up);
            var sight = Quaternion.LookRotation(axis.position - eyes.position,
                eyeUp ? eyeUp.position - eyes.position : up);
            float swing = Mathf.Sin(t * (walking ? Mathf.PI * 2f : 2.43f)) * (walking ? 1f : .19f);
            float bounce = Mathf.Sin(t * (walking ? Mathf.PI * 4f : 2.7f)) * (walking ? 1f : .22f);
            // The input is the signed acceleration response from the cabin. No
            // integration here, so a held frame or a new reflection cannot drift.
            float lag = Mathf.Clamp(impulse, -1f, 1f) * (1f - .74f * grip);
            float shake = grip * (.14f + .86f * Mathf.Clamp01(nerves));
            float tx = shake * (.6f * Mathf.Sin(48f * t) + .4f * Mathf.Sin(63.3f * t));
            float ty = shake * Mathf.Sin(53.8f * t + .8f * Mathf.Sin(5.1f * t));
            float rub = wipe * Pulse(u, 1.42f, 1.68f, 3.25f, 3.56f);
            float phase = 6f * Mathf.PI * Ease(1.38f, 3.58f, u);
            float scrub = rub * Mathf.Sin(phase);
            swing *= 1f - .92f * grip;
            bounce *= 1f - .81f * grip;
            var hang = neck.position + torso * new Vector3(
                .014f * swing + .016f * read - .012f * tug + .002f * tx - .003f * scrub,
                -.300f + .004f * bounce + .022f * adjust + .095f * read + .044f * clean
                + .021f * tug + .018f * lag + .002f * ty,
                .203f + .006f * bounce + .029f * grip + .052f * read + .014f * clean
                - .017f * steady + .011f * lag);
            var finder = eyes.position + sight * new Vector3(.032f, -.031f, .056f);
            float arc = 4f * lift * (1f - lift);
            var position = Vector3.Lerp(hang, finder, lift) + front * (.066f * arc);
            var tilt = Quaternion.Euler(
                7f - 19f * adjust + 2.2f * bounce + 16f * clean - 28f * read + lag * 6f + .58f * ty,
                -6f * adjust - 17f * clean - 9f * read + 4f * tug + .45f * tx,
                -3f * swing - 9f * read - 7f * tug + 3f * clean + 1.5f * scrub + 2f * lag);
            var rotation = Quaternion.Slerp(torso * tilt, sight, lift);
            camera.SetPositionAndRotation(position, rotation);

            float rack = turn + .36f * adjust;
            focus.localPosition = new Vector3(0f, -.004f, .025f + .008f * rack);
            focus.localRotation = Quaternion.AngleAxis(-49f * rack, Vector3.forward);
            release.localPosition = new Vector3(.048f, .046f - .003f * press, .012f);
            lever.localRotation = Quaternion.AngleAxis(-69f * wind, Vector3.up);
            var pinch = strap.Sample(camera, neck.position, torso, lift, swing, lag, tug,
                .31f - .28f * Pulse(u, .78f, 1.55f, 1.8f, 2.54f));
            right.Pose(camera, torso, grip, lift, press, wind);
            float pickup = wipe * Pulse(u, .1f, .83f, 4.01f, 4.8f);
            float pinchWeight = strapFix * Pulse(u, 0f, .8f, 2.56f, 3.4f);
            float draw = wipe * Pulse(u, .83f, 1.47f, 3.54f, 4.06f);
            bool visible = draw > .001f;
            if (cloth.gameObject.activeSelf != visible) cloth.gameObject.SetActive(visible);
            left.Pose(camera, torso, Mathf.Max(hold + check * Pulse(u, .15f, .8f, 2.47f, 3.07f), carryLeft), lift, rack, 0f);
            if (pickup > 0f)
            {
                var hem = neck.position + torso * new Vector3(-.052f, -.408f, .165f);
                var glass = camera.TransformPoint(new Vector3(.015f * scrub,
                    -.004f + .012f * rub * Mathf.Cos(phase), .079f + .008f * rack));
                var touch = Vector3.Lerp(hem, glass, draw)
                    + torso * new Vector3(-.031f, -.016f, .068f) * (4f * draw * (1f - draw));
                var frame = Quaternion.Slerp(torso, rotation, draw);
                if (visible) corner.Sample(camera, hem, touch, frame, draw, scrub);
                left.Pinch(touch, frame, torso, pickup, draw);
            }
            else if (pinchWeight > 0f)
            {
                var frame = torso * Quaternion.AngleAxis(49f + 10f * tug, Vector3.forward);
                left.Pinch(pinch, frame, torso, pinchWeight, tug);
            }

            bool click = shot >= Exposure && lastShot < Exposure && shot < Exposure + .18f;
            bool advance = shot >= Wind && lastShot < Wind && shot < Wind + .18f;
            if (sound && weight > .75f && Application.isPlaying && !AudioListener.pause)
            {
                if (click) sound.PlayOneShot(shutterSound, .56f);
                if (advance) sound.PlayOneShot(filmSound, .34f);
            }
            lastShot = shot;
            // Keep the shutter and gesture in calm mode, without the direct
            // light, bright bulb or a flash reflected from the baked walls.
            float pulse = GameSettings.CalmFlicker || shot < Exposure ? 0f :
                (1f - Ease(Exposure, Exposure + .085f, shot)) * weight;
            bool enabled = pulse > .01f;
            bool changed = lamp.gameObject.activeSelf != enabled;
            if (changed) lamp.gameObject.SetActive(enabled);
            if (flash && (enabled || changed))
            {
                flash.intensity = 2.6f * pulse;
                BakedRoom.Flash(enabled ? flash : null);
            }
        }

        public void Stop()
        {
            if (sound) sound.Stop();
            if (lamp) lamp.gameObject.SetActive(false);
            if (flash) BakedRoom.Flash(null);
            if (cloth) cloth.gameObject.SetActive(false);
            lastShot = -1f;
            Squint = 0f;
        }

        static void Release(Object item)
        {
            if (!item) return;
            if (Application.isPlaying) Object.Destroy(item);
            else Object.DestroyImmediate(item);
        }

        public void Dispose()
        {
            if (!Ready) return;
            Stop();
            Ready = false;
            if (camera) Release(camera.gameObject);
            foreach (var mesh in owned) Release(mesh);
            Release(metal);
            Release(swatches);
            Release(shutterSound);
            Release(filmSound);
        }

        // Two shutter curtains and the shorter teeth of the film ratchet.
        static AudioClip Mechanism(bool film)
        {
            const int rate = 32000;
            var data = new float[film ? 10240 : 5440];
            uint seed = 193;
            float previous = 0;
            for (int i = 0; i < data.Length; ++i)
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                float noise = (seed >> 8) * (2f / 16777216f) - 1f;
                float t = (float)i / rate;
                float decay = film ? .51f * Mathf.Exp(-212f * (t % .029f)) * (1f - t / .32f)
                    : Mathf.Exp(-78f * t) + (t < .068f ? 0f : .76f * Mathf.Exp(-55f * (t - .068f)));
                data[i] = decay * (.52f * noise - .27f * previous + .18f * Mathf.Sin(3600f * t));
                previous = noise;
            }
            var clip = AudioClip.Create(film ? "Naciąg filmu" : "Migawka", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Anatomical frames built from joint positions instead of imported FBX bone axes.
        sealed class Grip
        {
            readonly Transform upper, elbow, wrist;
            readonly Transform[,] fingers = new Transform[5, 3];
            readonly bool right;
            public Vector3 Shoulder => upper.position;
            public bool Valid => upper && elbow && wrist && fingers[0, 0] && fingers[1, 0] && fingers[3, 0];

            public Grip(System.Func<string, Transform> joint, string side)
            {
                right = side == "Right";
                upper = joint(side + "UpperArm");
                elbow = joint(side + "LowerArm");
                wrist = joint(side + "Hand");
                var names = new[] { "Index", "Middle", "Ring", "Little", "Thumb" };
                for (int i = 0; i < names.Length; ++i)
                {
                    fingers[i, 0] = joint(side + names[i] + "Proximal");
                    fingers[i, 1] = joint(side + names[i] + "Intermediate");
                    fingers[i, 2] = joint(side + names[i] + "Distal");
                }
            }

            static void Aim(Transform a, Transform b, Vector3 direction, float weight)
            {
                var swing = Quaternion.FromToRotation(b.position - a.position, direction);
                a.rotation = Quaternion.Slerp(Quaternion.identity, swing, weight) * a.rotation;
            }

            public void Pose(Transform camera, Quaternion torso, float weight, float lift, float action, float wind)
            {
                if (weight <= .0001f) return;
                var palmGoal = camera.rotation * (right
                    ? Quaternion.LookRotation(new Vector3(-.43f, .05f + .53f * lift, .80f - .15f * lift),
                        new Vector3(-.22f, 1f, .04f))
                    : Quaternion.LookRotation(new Vector3(.83f, -.06f + .54f * lift, .56f - .17f * lift), Vector3.forward));
                var knuckle = right ? new Vector3(.086f, .009f, .021f)
                    : new Vector3(-.022f, -.055f, .054f + .008f * action);
                Solve(camera.position, camera.rotation, torso, palmGoal, knuckle, weight, action, wind, false);
            }

            // The same fingertips follow a fold of shirt or the moving left
            // edge of the strap. Local X runs along the index finger.
            public void Pinch(Vector3 contact, Quaternion frame, Quaternion torso, float weight, float squeeze)
            {
                var palmGoal = frame * Quaternion.LookRotation(new Vector3(1f, -.16f, .54f), Vector3.up);
                Solve(contact, frame, torso, palmGoal, new Vector3(-.074f, -.020f, .028f),
                      weight, squeeze, 0f, true);
            }

            void Solve(Vector3 origin, Quaternion frame, Quaternion torso, Quaternion palmGoal,
                       Vector3 knuckle, float weight, float action, float wind, bool pinch)
            {
                Vector3 middle = fingers[1, 0].position - wrist.position;
                var radial = fingers[0, 0].position - fingers[3, 0].position;
                var palm = Quaternion.LookRotation(middle, radial);
                var correction = palmGoal * Quaternion.Inverse(palm);
                var wristRotation = correction * wrist.rotation;
                Vector3 goal = origin + frame * knuckle - correction * middle;
                float side = right ? 1f : -1f;
                goal += torso * new Vector3(side * .056f, 0f, .082f) * (1f - weight);

                // Two-link analytic IK. The pole keeps the elbow away from the jacket.
                float a = Vector3.Distance(upper.position, elbow.position);
                float b = Vector3.Distance(elbow.position, wrist.position);
                Vector3 v = goal - upper.position;
                float d = MarianArms.Stretch(v.magnitude, a, b);
                Vector3 dir = v.normalized;
                var pole = torso * new Vector3(.8f * side, -1.2f, .24f);
                var bend = Vector3.ProjectOnPlane(pole, dir).normalized;
                float along = (a * a + d * d - b * b) / (2f * d);
                var first = dir * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
                Aim(upper, elbow, first, weight);
                Aim(elbow, wrist, dir * d - first, weight);
                wrist.rotation = Quaternion.Slerp(wrist.rotation, wristRotation, weight);

                // Solve for the fully closed grip even while interpolating the reach.
                var local = Quaternion.Inverse(frame) * wristRotation * Quaternion.Inverse(wrist.rotation);
                for (int i = 0; i < 5; ++i)
                {
                    var p = fingers[i, 0];
                    var q = fingers[i, 1];
                    var r = fingers[i, 2];
                    if (!p || !q || !r) continue;
                    var start = knuckle + local * (p.position - fingers[1, 0].position);
                    Vector3 one, two;
                    if (pinch)
                    {
                        if (i == 4)
                        {
                            one = new Vector3(1f, .62f - .21f * action, -.25f);
                            two = new Vector3(.88f, -.36f, -.65f);
                        }
                        else
                        {
                            // Leave the index pad flat against the fabric and
                            // curl each successive finger a little further.
                            one = new Vector3(1f, .09f, -.18f + .095f * i);
                            two = new Vector3(1f, -.07f * i, -.14f - .09f * i * i);
                        }
                    }
                    else if (i == 4)
                    {
                        one = (right ? new Vector3(.081f, .008f + .027f * wind, -.043f)
                            : new Vector3(-.068f, -.034f, .041f + .019f * action)) - start;
                        two = right ? new Vector3(-.82f, .35f + .24f * wind, .34f + .43f * wind)
                            : new Vector3(.71f, .89f + .22f * action, .06f);
                    }
                    else if (right)
                    {
                        one = (i == 0 ? new Vector3(.077f, .053f - .002f * action, .023f)
                            : new Vector3(.063f + .004f * i, start.y, .050f)) - start;
                        two = i == 0 ? new Vector3(-1f, .37f - .12f * action, -.34f)
                            : new Vector3(-1f, .07f, -.23f);
                    }
                    else
                    {
                        one = new Vector3(1f, .038f + .06f * action, .06f);
                        two = new Vector3(1f, i == 3 ? .06f : .36f + .084f * action, .04f);
                    }
                    Aim(p, q, frame * one, weight);
                    Aim(q, r, frame * two, weight);
                    var curl = Quaternion.FromToRotation(one, two);
                    var end = frame * Quaternion.Slerp(Quaternion.identity, curl, .48f) *
                              Quaternion.Inverse(frame);
                    r.rotation = Quaternion.Slerp(Quaternion.identity, end, weight) * r.rotation;
                }
            }
        }

        // The woven band follows the collar, then folds in front of the jacket
        // as the camera rises. Shared vertices along each of the two ribbon runs.
        sealed class Ribbon
        {
            const int Steps = 24, Row = 6, Run = (Steps + 1) * Row;
            public readonly Mesh mesh = new Mesh { name = "Pasek na szyję" };
            readonly Vector3[] points = new Vector3[2 * Run];
            readonly Vector3[] normals = new Vector3[2 * Run];
            readonly float[] offsets = { -.009f, -.007f, -.007f, .007f, .007f, .009f };

            readonly Vector3[] bands = new Vector3[Steps + 1], directions = new Vector3[Steps + 1];

            public Ribbon()
            {
                for (int i = 0; i <= Steps; ++i)
                {
                    bands[i] = Vector3.Slerp(Vector3.up, Vector3.right, Ease(2f, 9f, i));
                    directions[i] = Vector3.Slerp(Vector3.up, Vector3.forward, Ease(3f, 9f, i));
                }
                var uv = new Vector2[points.Length];
                var tris = new int[Steps * 2 * 3 * 12];
                int n = 0;
                for (int j = 0; j < 2; ++j)
                for (int i = 0; i <= Steps; ++i)
                for (int k = 0; k < Row; k += 2)
                {
                    int a = j * Run + i * Row + k;
                    uv[a] = uv[a + 1] = Parts.Ink(k == 2 ? 1 : 6);
                    if (i == Steps) continue;
                    tris[n++] = a; tris[n++] = a + 1; tris[n++] = a + Row;
                    tris[n++] = a + Row; tris[n++] = a + 1; tris[n++] = a + Row + 1;
                    tris[n++] = a; tris[n++] = a + Row; tris[n++] = a + 1;
                    tris[n++] = a + Row; tris[n++] = a + Row + 1; tris[n++] = a + 1;
                }
                mesh.MarkDynamic();
                mesh.vertices = points;
                mesh.uv = uv;
                mesh.triangles = tris;
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1.7f);
            }

            public Vector3 Sample(Transform camera, Vector3 neck, Quaternion chest, float lift, float sway,
                                  float lag, float tug, float slide)
            {
                Quaternion relative = Quaternion.Inverse(camera.rotation) * chest;
                Vector3 origin = camera.InverseTransformPoint(neck);
                Vector3 pinch = default;
                for (int j = 0; j < 2; ++j)
                {
                    float sign = 2 * j - 1;
                    Vector3 back = origin + relative * new Vector3(0f, .025f, -.112f);
                    Vector3 shoulder = origin + relative * new Vector3(.165f * sign, .087f, -.085f);
                    Vector3 collar = origin + relative * new Vector3(.141f * sign, .046f, .112f);
                    Vector3 anchor = origin + relative * new Vector3(.106f * sign, -.057f, .113f);
                    Vector3 lug = new Vector3(.074f * sign, .021f, -.016f);
                    Vector3 bow = relative * new Vector3(sign * lift * .036f + .006f * sway + .007f * lag,
                        -.17f * lift + .009f * lag, .012f + .113f * lift + .015f * lag);
                    var pull = relative * new Vector3(-.028f, .015f, .055f) * tug;
                    if (j == 0) anchor += .76f * pull;
                    Vector3 Strand(float f) => Vector3.Lerp(anchor, lug, f) + bow * (4f * f * (1f - f))
                        + (j == 0 ? .42f * pull * Mathf.Min(f / slide, (1f - f) / (1f - slide)) : Vector3.zero);
                    if (j == 0) pinch = camera.TransformPoint(Strand(slide));
                    for (int i = 0; i <= Steps; ++i)
                    {
                        Vector3 p;
                        if (i < 9)
                        {
                            float t = i / 9f, u = 1f - t;
                            p = back * (u*u*u) + shoulder * (3*u*u*t) + collar * (3*u*t*t) + anchor * (t*t*t);
                        }
                        else
                        {
                            float t = (i - 9f) / (Steps - 9f);
                            p = Strand(t);
                        }
                        var band = relative * bands[i];
                        var normal = relative * directions[i];
                        int row = j * Run + i * Row;
                        for (int k = 0; k < Row; ++k)
                        {
                            points[row + k] = p + band * offsets[k];
                            normals[row + k] = normal;
                        }
                    }
                }
                mesh.SetVertices(points, 0, points.Length, MeshUpdateFlags.DontRecalculateBounds);
                mesh.SetNormals(normals);
                return pinch;
            }
        }

        // A folded triangular flap between the shirt beneath the open jacket
        // and the pad of the index finger. The stitched edge overlaps the pad.
        sealed class ShirtCorner
        {
            const int Rows = 17, Columns = 13;
            public readonly Mesh mesh = new Mesh { name = "Róg koszuli" };
            readonly Vector3[] points = new Vector3[Rows * Columns];

            public ShirtCorner()
            {
                var uv = new Vector2[points.Length];
                var faces = new int[(Rows - 1) * (Columns - 1) * 12];
                int n = 0;
                for (int i = 0; i < Rows; ++i)
                for (int j = 0; j < Columns; ++j)
                {
                    int k = Columns * i + j;
                    uv[k] = Parts.Ink(i == Rows - 2 || j == 1 || j == Columns - 2 ? 13 : 12);
                    if (i == Rows - 1 || j == Columns - 1) continue;
                    faces[n++] = k; faces[n++] = k + 1; faces[n++] = k + Columns;
                    faces[n++] = k + 1; faces[n++] = k + Columns + 1; faces[n++] = k + Columns;
                    faces[n++] = k; faces[n++] = k + Columns; faces[n++] = k + 1;
                    faces[n++] = k + 1; faces[n++] = k + Columns; faces[n++] = k + Columns + 1;
                }
                mesh.MarkDynamic();
                mesh.vertices = points;
                mesh.uv = uv;
                mesh.triangles = faces;
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1.2f);
            }

            readonly Vector3[] normals = new Vector3[Rows * Columns];
            public void Sample(Transform camera, Vector3 hem, Vector3 touch, Quaternion frame, float draw, float rub)
            {
                Vector3 start = camera.InverseTransformPoint(hem);
                Vector3 pad = camera.InverseTransformPoint(touch);
                var basis = Quaternion.Inverse(camera.rotation) * frame;
                Vector3 side = basis * Vector3.right, up = basis * Vector3.up, normal = basis * Vector3.forward;
                Vector3 fold = start + draw * (.097f * normal - .012f * up);
                Vector3 edge = pad + draw * (.024f * up - .011f * side);
                Vector3 bend = pad + draw * (-.057f * up + .032f * normal);
                for (int i = 0; i < Rows; ++i)
                {
                    float v = (float)i / (Rows - 1), a = 1f - v;
                    var center = start * (a*a*a) + fold * (3*a*a*v) + bend * (3*a*v*v) + edge * (v*v*v);
                    for (int j = 0; j < Columns; ++j)
                    {
                        float x = 2f * j / (Columns - 1) - 1f;
                        float crease = x * 10f - .8f * v + rub * a;
                        float pleat = (.0026f + .004f * a) * (1f + Mathf.Cos(crease));
                        int k = i * Columns + j;
                        points[k] = center + draw * (side * (x * (.036f + .021f * a)) +
                            normal * pleat - up * (x * x * .014f * v));
                        normals[k] = (normal + .65f * Mathf.Sin(crease) * side - a * up).normalized;
                    }
                }
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
            }
        }

        // All dimensions below in millimetres. Use one palette and a mesh per
        // moving assembly rather than a GameObject and draw call per detail.
        internal sealed class Parts
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            public const int Dark = 0, Leather = 1, Paint = 2, Edge = 3, Alloy = 4, Satin = 5,
                Red = 6, Gold = 7, Glass = 8, Violet = 9, Aqua = 10, Ivory = 11;

            public static Vector2 Ink(int slot) => new Vector2((slot + .5f) / 14f, .5f);

            public static Texture2D Palette()
            {
                var map = new Texture2D(14, 1, TextureFormat.RGBA32, false)
                    { name = "Aparat — emalia i chrom", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                map.SetPixels32(new Color32[] {
                    new Color32(10,11,13,255), new Color32(29,27,25,255), new Color32(42,43,44,255),
                    new Color32(82,80,74,255), new Color32(167,163,148,255), new Color32(214,211,197,255),
                    new Color32(153,36,26,255), new Color32(198,151,74,255), new Color32(17,34,41,255),
                    new Color32(50,41,70,255), new Color32(92,144,148,255), new Color32(249,249,230,255),
                    new Color32(112,139,166,255), new Color32(168,185,203,255)
                });
                map.Apply(false, true);
                return map;
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, bool triangle = false)
            {
                int i = vertices.Count;
                vertices.Add(a * .001f);
                vertices.Add(b * .001f);
                vertices.Add(c * .001f);
                var ink = Ink(color);
                uv.Add(ink); uv.Add(ink); uv.Add(ink);
                indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
                if (triangle) return;
                vertices.Add(d * .001f);
                uv.Add(ink);
                indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
            }

            // Repeats everything since `mark` turned by half a circle around a vertical
            // line, so that a flat thing gets its other face.
            public int Mark => indices.Count;
            public void Back(int mark, float x, float z)
            {
                int end = indices.Count;
                for (int i = mark; i < end; ++i)
                {
                    var v = vertices[indices[i]];
                    uv.Add(uv[indices[i]]);
                    indices.Add(vertices.Count);
                    vertices.Add(new Vector3(.002f * x - v.x, v.y, .002f * z - v.z));
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
                return mesh;
            }

            // Trapezoidal cross section for the prism housing.
            public void Box(float x, float y, float z, float w, float h, float d, int c, float cap = 0f)
            {
                Vector3 mid = new Vector3(x, y, z), side = Vector3.right * (w * .5f);
                Vector3 top = cap > 0 ? Vector3.right * (.5f * cap) : side;
                Vector3 up = Vector3.up * (h * .5f), front = Vector3.forward * (d * .5f);
                Vector3 a = mid - side - up + front, b = mid + side - up + front;
                Vector3 e = mid + top + up + front, f = mid - top + up + front;
                Vector3 t = -2f * front;
                Face(a,b,e,f,c); Face(b+t,a+t,f+t,e+t,c);
                Face(a+t,b+t,b,a,c); Face(f,e,e+t,f+t,c);
                Face(a,f,f+t,a+t,c); Face(e,b,b+t,e+t,c);
            }

            // A grooved cylinder with an optional front aperture.
            public void Disc(float x, float y, float z, float radius, float depth, int edge, int surface,
                float hole = 0f, bool vertical = false, int segments = 36, bool ridged = false)
            {
                var mid = new Vector3(x,y,z);
                var j = vertical ? Vector3.back : Vector3.up;
                var k = vertical ? Vector3.up : Vector3.forward;
                var axis = k * depth;
                Vector3 a = Vector3.right;
                for (int i = 1; i <= segments; i++)
                {
                    float phi = i * 2f * Mathf.PI / segments;
                    Vector3 b = Vector3.right * Mathf.Cos(phi) + j * Mathf.Sin(phi);
                    Vector3 p = mid + a * radius, q = mid + b * radius;
                    Face(p,q,q+axis,p+axis,ridged && (i & 1) == 1 ? Edge : edge);
                    Face(p+axis,q+axis,mid+axis+b*hole,mid+axis+a*hole,surface,hole == 0f);
                    a = b;
                }
            }

            public static Mesh Body()
            {
                var p = new Parts();
                p.Box(0,0,0,142,76,45,Leather);
                p.Box(0,-36,0,144,7,46,Alloy);
                p.Box(0,30,0,144,14,47,Alloy);
                p.Box(0,37,0,142,2,46,Satin);
                p.Box(0,23,0,145,2,48,Edge);
                p.Box(0,48,0,56,22,44,Alloy,33);
                p.Box(0,60,0,26,3,20,Edge);
                p.Box(0,32,-26,27,20,10,Dark);
                p.Box(0,32,-32,19,10,2,Glass);
                p.Box(0,51,22.3f,28,9,1,Edge);
                for (int j = -5; j <= 5; j++) p.Box(j*2.35f,51,23,1.9f,7,.6f,Satin);
                p.Box(53,-4,24,29,53,9,Dark);
                for (int i=0; i<10; i++) p.Box(43+2.35f*i,-4,29,.85f,46,1,Paint);
                p.Box(-47,30,24,23,6,2,Dark);
                for (int i=0; i<5; i++) p.Box(-54+i*3,30,25.3f,1.7f,3.8f,.8f,Gold);
                p.Disc(0,-4,22,36,5,Paint,Alloy,28);
                p.Disc(0,-4,27,32,8,Edge,Dark,25);
                p.Disc(-41,15,22.6f,3,2,Dark,Red,0,false,12);
                for (int side=-1; side<=1; side+=2)
                {
                    p.Box(side*74,21,-16,6,7,12,Alloy);
                    p.Disc(side*64,30,23.5f,1.9f,1,Paint,Edge,0,false,12);
                    p.Disc(side*54,38,-9,12,6,Dark,Satin,0,true,36,true);
                    p.Disc(side*54,44,-9,7,2,Edge,Paint,0,true,24);
                }
                p.Disc(48,38,12,7,6,Edge,Paint,0,true,24);
                // Frame-count window on the film advance spindle.
                p.Disc(54,46,-9,8,2,Alloy,Dark,0,true,24);
                for (int i = 0; i < 12; ++i)
                {
                    float a = i * Mathf.PI / 6f;
                    p.Disc(54 + Mathf.Sin(a)*5.8f,48,-9 + Mathf.Cos(a)*5.8f,
                        i % 3 == 0 ? .9f : .45f,.48f,Edge,i == 0 ? Red : Ivory,0,true,8);
                }
                p.Box(54,48.5f,-7,1,1,5,Gold);
                p.Disc(54,48,-9,1.3f,1,Dark,Satin,0,true,12);
                return p.Build("Marian — aparat 35 mm");
            }

            public static Mesh Lens()
            {
                var p = new Parts();
                p.Disc(0,0,0,29,18,Dark,Paint,25);
                p.Disc(0,0,18,32,17,Dark,Paint,26,false,96,true);
                p.Disc(0,0,35,30,9,Paint,Dark,22);
                p.Disc(0,0,44,30,2,Alloy,Satin,28);
                p.Disc(0,0,46,29,3,Dark,Paint,20);
                p.Disc(0,0,48,21,2,Dark,Edge,18);
                p.Disc(0,0,49,18,1,Glass,Violet,16);
                p.Disc(0,0,50,16,.6f,Glass,Glass,9);
                p.Disc(0,0,50,9,.4f,Glass,Dark);
                p.Disc(-8,8,50.7f,2,.3f,Aqua,Aqua,0,false,12);
                p.Box(0,31,20,2,3.4f,7,Red);
                for (int i=-4; i<5; ++i)
                {
                    float a = i * .29f;
                    p.Disc(Mathf.Sin(a)*25,Mathf.Cos(a)*25,49,
                        i==0 ? 1.4f : .65f,.4f,Satin,i==0 ? Red : Satin,0,false,8);
                }
                return p.Build("Pierścień ostrości");
            }

            public static Mesh Shutter()
            {
                var p = new Parts();
                p.Disc(0,-4,0,5,5,Alloy,Satin,0,true,20);
                return p.Build("Spust");
            }

            public static Mesh Winder()
            {
                var p = new Parts();
                p.Box(-10,1,0,24,3,6,Satin);
                p.Box(-23,2,0,11,6,9,Leather);
                return p.Build("Dźwignia naciągu");
            }

            public static Mesh Bulb()
            {
                var p = new Parts();
                p.Box(0,0,0,29,10,2,Ivory);
                return p.Build("Błysk");
            }
        }
    }
}
