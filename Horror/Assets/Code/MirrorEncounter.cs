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
        [SerializeField, Range(0, 4)] int eventFloor = 3;

        Transform apparition;
        MirrorCue cue;
        AudioSource effects;
        GUIStyle hint;
        float brightness;
        Color warm, emission, diffuse;
        MaterialPropertyBlock cover;
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_Color");

        public int EventFloor => eventFloor;
        public Vector3 ClosePosition => closeMark.position;
        public bool WatchingClose => mirror.isActiveAndEnabled && LookingAt(closeMark);
        public bool ReservesMirror => isActiveAndEnabled &&
            ((cue != null && cue.State != Phase.Quiet) ||
             (station && station.Motion != null && station.Motion.State == LiftMotion.Phase.Closing &&
              station.Motion.Target == eventFloor));

        public bool Ready()
        {
            return station && mirror && mirror.Ready() && ceilingLight && lampCover &&
                lampCover.sharedMaterial && porter && porter.mainTexture && farMark && closeMark &&
                knock && electric && breath && shock && eventFloor >= 0 && eventFloor < 5;
        }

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
            apparition.gameObject.SetActive(false);
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0f;
            brightness = ceilingLight.intensity;
            warm = ceilingLight.color;
            emission = lampCover.sharedMaterial.GetColor(Glow);
            diffuse = lampCover.sharedMaterial.GetColor(Tint);
            cover = new MaterialPropertyBlock();
            cue = new MirrorCue(eventFloor);
        }

        bool LookingAt(Transform mark)
        {
            // Measure the reflected face in the actual player camera, including free look.
            Vector3 point = mirror.Reflect(mark.position + transform.up * 1.84f);
            Vector3 p = mirror.Viewer.WorldToViewportPoint(point);
            return p.z > 0f && p.x > .12f && p.x < .88f && p.y > .1f && p.y < .9f;
        }

        void LateUpdate()
        {
            if (cue == null || station.Motion == null) return;
            if (!mirror.isActiveAndEnabled)
            {
                if (cue.State != Phase.Quiet) ResetEncounter();
                return;
            }
            Phase previous = cue.State;
            bool watching = (previous == Phase.Distant && LookingAt(farMark)) ||
                            (previous == Phase.Close && LookingAt(closeMark));
            var ride = station.Motion;
            cue.Tick(Time.deltaTime, ride.State, ride.Target, watching);
            Phase now = cue.State;
            if (previous != now)
            {
                apparition.gameObject.SetActive(now == Phase.Distant || now == Phase.Close);
                switch (now)
                {
                    case Phase.Knocking:
                        effects.PlayOneShot(knock, .85f);
                        break;
                    case Phase.Distant:
                        effects.PlayOneShot(electric, .48f);
                        effects.PlayOneShot(breath, .68f);
                        break;
                    case Phase.Close:
                        effects.PlayOneShot(shock, .56f);
                        break;
                    case Phase.Quiet:
                        Restore();
                        break;
                }
            }

            if (now == Phase.Quiet) return;
            if (now == Phase.Distant || now == Phase.Close)
            {
                Transform mark = now == Phase.Distant ? farMark : closeMark;
                // The model faces local -Z. Turn it towards the virtual viewer, never the main lens.
                Vector3 back = Vector3.ProjectOnPlane(mark.position - mirror.VirtualEye, transform.up);
                apparition.SetPositionAndRotation(mark.position, Quaternion.LookRotation(back, transform.up));
            }
            float t = cue.TimeInState;
            float amount = now == Phase.Knocking ? Mathf.SmoothStep(0f, 1f, (t - .95f) / .31f)
                         : now == Phase.Fading ? Mathf.SmoothStep(1f, 0f, t / .6f) : 1f;
            float dip = now == Phase.Close ? Mathf.SmoothStep(.15f, 1f, t / .24f) : 1f;
            ceilingLight.intensity = brightness * Mathf.Lerp(1f, .38f, amount) * dip;
            ceilingLight.color = Color.Lerp(warm, new Color(.56f, .74f, 1f), amount * .55f);
            float strength = Mathf.Lerp(1f, .24f, amount) * dip;
            cover.SetColor(Glow, emission * strength);
            cover.SetColor(Tint, diffuse * strength);
            lampCover.SetPropertyBlock(cover);
        }

        void OnGUI()
        {
            if (cue == null || cue.State != Phase.Distant || cue.Seen || cue.TimeInState > 7f) return;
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
            if (effects) effects.Stop();
            if (apparition) apparition.gameObject.SetActive(false);
            if (lampCover) lampCover.SetPropertyBlock(null);
            if (ceilingLight)
            {
                ceilingLight.intensity = brightness;
                ceilingLight.color = warm;
            }
        }

        void ResetEncounter()
        {
            Restore();
            cue = new MirrorCue(eventFloor);
        }

        void OnDisable()
        {
            if (cue != null) ResetEncounter();
        }
    }
}
