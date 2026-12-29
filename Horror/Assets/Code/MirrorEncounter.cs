using UnityEngine;
using Phase = Winda.MirrorCue.Phase;

namespace Winda
{
    // Runs after the player's movement and before the mirror renders.
    [DefaultExecutionOrder(100)]
    public sealed class MirrorEncounter : MonoBehaviour
    {
        [SerializeField] LiftStation station;
        [SerializeField] CabinMirror mirror;
        [SerializeField] Light ceilingLight;
        [SerializeField] MeshRenderer lampCover;
        [SerializeField] Material porter;
        [SerializeField] Transform farMark, closeMark;
        [SerializeField] AudioClip knock, electric, breath, shock;
        [SerializeField, Range(0, PassengerLines.FloorCount - 1)] int eventFloor = 3;

        Transform apparition;
        PorterModel actor;
        MirrorCue cue;
        AudioSource pane, whisper, fixture;
        GUIStyle hint;
        float brightness, dim, fadeFrom;
        Color warm, emission, diffuse;
        MaterialPropertyBlock cover;
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_Color");

        public int EventFloor => eventFloor;
        public bool Active => isActiveAndEnabled && cue != null && cue.State != Phase.Quiet;
        bool Allowed => station.Shift == null && TestPlan.Porter(station.TestEvent);
        public Vector3 ClosePosition => closeMark.position;
        public bool WatchingClose => mirror.isActiveAndEnabled && LookingAt(ClosePosition);
        public bool ReservesMirror => (station && station.HelenaActive) || isActiveAndEnabled &&
            ((cue != null && cue.State != Phase.Quiet) ||
             (station && Allowed && station.Motion != null && station.Motion.State == LiftMotion.Phase.Closing &&
              station.Motion.Target == eventFloor));

        public bool Ready()
        {
            return station && mirror && mirror.Ready() && ceilingLight && lampCover &&
                lampCover.sharedMaterial && porter && porter.mainTexture && farMark && closeMark &&
                knock && electric && breath && shock && eventFloor >= 0 && eventFloor < PassengerLines.FloorCount;
        }

        // Leave the rear edge of the mirror free for the raised hand on either side.
        Vector3 NearSpot => ClosePosition - mirror.transform.right * (cue.AnswerKnocks ? .23f : .105f);
        Vector3 BehindShoulder => farMark.position - mirror.transform.right * .035f;

        void Start()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź odwołania w komponencie MirrorEncounter.", this);
                enabled = false;
                return;
            }
            apparition = PorterModel.Create(transform, CabinMirror.ReflectionOnly, porter);
            if (!apparition)
            {
                enabled = false;
                return;
            }
            actor = apparition.GetComponent<PorterModel>();
            apparition.gameObject.SetActive(false);
            pane = Sound("Stuknięcia w taflę", closeMark.position + transform.up * 1.58f);
            whisper = Sound("Oddech za ramieniem", farMark.position + transform.up * 1.72f);
            fixture = Sound("Brzęczenie lampy", ceilingLight.transform.position);
            brightness = ceilingLight.intensity;
            warm = ceilingLight.color;
            emission = lampCover.sharedMaterial.GetColor(Glow);
            diffuse = lampCover.sharedMaterial.GetColor(Tint);
            cover = new MaterialPropertyBlock();
            cue = new MirrorCue(eventFloor);
        }

        AudioSource Sound(string label, Vector3 position)
        {
            var source = new GameObject(label).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.transform.position = position;
            source.playOnAwake = false;
            source.spatialBlend = .95f;
            source.minDistance = 1.35f;
            source.maxDistance = 5f;
            source.dopplerLevel = 0f;
            return source;
        }

        bool LookingAt(Vector3 feet)
        {
            // Measure the reflected face in the actual player camera, including free look.
            Vector3 point = mirror.Reflect(feet + transform.up * 1.84f);
            Vector3 p = mirror.Viewer.WorldToViewportPoint(point);
            return p.z > 0f && p.x > .12f && p.x < .88f && p.y > .1f && p.y < .9f;
        }

        void LateUpdate()
        {
            if (cue == null || station.Motion == null || station.AdminOpen || !TestPlan.Porter(station.TestEvent)) return;
            if (!Allowed || !mirror.isActiveAndEnabled || station.HelenaActive)
            {
                if (cue.State != Phase.Quiet) ResetEncounter();
                return;
            }
            Phase previous = cue.State;
            bool watching = previous == Phase.Distant ? LookingAt(BehindShoulder) :
                (previous == Phase.Missing || previous == Phase.Close) && LookingAt(NearSpot);
            var ride = station.Motion;
            cue.Tick(Time.deltaTime, ride.State, ride.Target, watching);
            Phase now = cue.State;
            if (previous != now) Enter(now);
            if (now == Phase.Quiet) return;

            float t = cue.TimeInState;
            float press = now == Phase.Close ? PalmPressure(t, cue.AnswerKnocks) : 0f;
            if (now == Phase.Distant || now == Phase.Close)
                actor.Pose(mirror.VirtualEye, cue.AnswerKnocks, now == Phase.Close, t, cue.Recognition, press);

            // One gradual cooling of the cabin. The knocks move the wrist, not the lights.
            if (now == Phase.Fading)
            {
                float remaining = 1f - Ease(0f, MirrorCue.FadeSeconds, t);
                dim = fadeFrom * remaining;
                pane.volume = whisper.volume = fixture.volume = remaining;
            }
            else
            {
                float target = now == Phase.Knocking ? .68f * Ease(.74f, 1.32f, t) :
                    now == Phase.Distant ? .68f + .12f * Ease(0f, .8f, cue.Recognition) :
                    now == Phase.Missing ? .46f : .94f;
                dim = Mathf.MoveTowards(dim, target, 1.45f * Time.deltaTime);
                if (now == Phase.Missing) whisper.volume = 1f - Ease(0f, .38f, t);
            }
            ceilingLight.intensity = brightness * Mathf.Lerp(1f, .43f, dim);
            ceilingLight.color = Color.Lerp(warm, new Color(.56f, .74f, 1f), dim * .66f);
            float strength = Mathf.Lerp(1f, .33f, dim);
            cover.SetColor(Glow, emission * strength);
            cover.SetColor(Tint, diffuse * strength);
            lampCover.SetPropertyBlock(cover);
        }

        void Enter(Phase now)
        {
            bool close = now == Phase.Close;
            bool visible = now == Phase.Distant || close;
            if (visible)
            {
                // Both poses have fixed foot placements. Cross the cabin only while absent.
                Vector3 point = close ? NearSpot : BehindShoulder;
                apparition.SetPositionAndRotation(point, Quaternion.LookRotation(-mirror.transform.forward, transform.up));
            }
            apparition.gameObject.SetActive(visible);
            switch (now)
            {
                case Phase.Knocking:
                    pane.volume = whisper.volume = fixture.volume = 1f;
                    pane.PlayOneShot(knock, .84f);
                    break;
                case Phase.Distant:
                    fixture.PlayOneShot(electric, .29f);
                    whisper.PlayOneShot(breath, .68f);
                    break;
                case Phase.Missing:
                    fixture.PlayOneShot(electric, .17f);
                    break;
                case Phase.Close:
                    whisper.Stop();
                    whisper.volume = 1f;
                    pane.PlayOneShot(cue.AnswerKnocks ? knock : shock, cue.AnswerKnocks ? .92f : .64f);
                    break;
                case Phase.Fading:
                    fadeFrom = dim;
                    break;
                case Phase.Quiet:
                    Restore();
                    break;
            }
        }

        static float Ease(float a, float b, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        // Contact times follow the transients of knock.ogg and shock.ogg.
        static float PalmPressure(float t, bool answer)
        {
            if (!answer) return Ease(.16f, .39f, t) * (1f - .42f * Ease(1.02f, 1.96f, t));
            float Tap(float at) => Ease(at - .10f, at, t) * (1f - Ease(at + .03f, at + .19f, t));
            return Tap(.065f) + Tap(.37f) + Tap(1.0f);
        }

        void OnGUI()
        {
            if (cue == null || station.AdminOpen) return;
            bool prompt = cue.State == Phase.Distant && !cue.Seen && cue.TimeInState > 1.7f && cue.TimeInState < 7f;
            if (!prompt && !(cue.State == Phase.Missing && cue.TimeInState > 1.7f)) return;
            if (hint == null)
                hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            hint.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .023f), 14, 28);
            var box = new Rect(0, Screen.height * .87f, Screen.width, hint.fontSize * 2f);
            const string text = "[ F ]   Spójrz w lustro";
            hint.normal.textColor = Color.black;
            GUI.Label(box, text, hint);
            box.y -= 2f;
            hint.normal.textColor = new Color(1f, .91f, .76f);
            GUI.Label(box, text, hint);
        }

        void Restore()
        {
            if (pane) pane.Stop();
            if (whisper) whisper.Stop();
            if (fixture) fixture.Stop();
            dim = 0f;
            if (apparition) apparition.gameObject.SetActive(false);
            if (lampCover) lampCover.SetPropertyBlock(null);
            if (ceilingLight)
            {
                ceilingLight.intensity = brightness;
                ceilingLight.color = warm;
            }
        }

        void ResetEncounter() => ResetForTest(TestEvent.None);

        internal void ResetForTest(TestEvent id)
        {
            if (cue == null) return;
            Restore();
            cue = new MirrorCue(eventFloor, id == TestEvent.Answer);
        }

        void OnDisable()
        {
            if (cue != null) ResetEncounter();
        }
    }
}
