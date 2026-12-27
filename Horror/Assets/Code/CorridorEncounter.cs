using UnityEngine;
using Phase = Winda.CorridorCue.Phase;

namespace Winda
{
    [DefaultExecutionOrder(110), DisallowMultipleComponent]
    public sealed class CorridorEncounter : MonoBehaviour
    {
        [SerializeField] LiftStation station;
        [SerializeField] CabinMirror mirror;
        [SerializeField] MirrorEncounter mirrorEncounter;
        [SerializeField] Material uniform, lampMaterial;
        [SerializeField] Transform[] halls;
        [SerializeField] AudioClip heel, breath, electric, shock;
        [SerializeField, Range(0, 4)] int chargeFloor = 1, stalkFloor = 4;

        CorridorCue cue;
        BellhopModel monster;
        AudioSource effects;
        GUIStyle hint;
        Light[] lights;
        float[] brightness;
        MeshRenderer[] fixtures;
        MaterialPropertyBlock cover;
        bool preview;
        int lastContact;
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_Color");

        public bool Active => isActiveAndEnabled && cue != null && cue.Active;

        public bool Ready()
        {
            if (!station || !mirror || !mirror.Viewer || !mirrorEncounter || !uniform ||
                !uniform.mainTexture || !lampMaterial || !heel || !breath || !electric || !shock ||
                halls == null || halls.Length != 5 || chargeFloor == stalkFloor ||
                chargeFloor == mirrorEncounter.EventFloor || stalkFloor == mirrorEncounter.EventFloor)
                return false;
            foreach (var hall in halls)
                if (!hall || !hall.GetComponentInChildren<Light>()) return false;
            return BellhopModel.Ready();
        }

        void Start()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź model Bellhop, klip biegu, piętra i dźwięki w CorridorEncounter.", this);
                enabled = false;
                return;
            }
            cue = new CorridorCue(chargeFloor, stalkFloor);
            monster = new BellhopModel(transform, uniform);
            cover = new MaterialPropertyBlock();
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0f;
        }

        void Update()
        {
            preview = Input.GetKeyDown(KeyCode.G) && !Active && !mirrorEncounter.ReservesMirror &&
                station.Motion != null && station.Motion.State == LiftMotion.Phase.Open;
            if (preview) station.FaceDoors();
        }

        bool InView()
        {
            Vector3 face = transform.TransformPoint(-.22f, 1.72f, cue.Depth);
            Vector3 p = mirror.Viewer.WorldToViewportPoint(face);
            return p.z > 0f && p.x > .035f && p.x < .965f && p.y > .035f && p.y < .965f;
        }

        void LateUpdate()
        {
            var ride = station.Motion;
            if (ride == null || cue == null) return;
            Phase prior = cue.State;
            int steps = cue.Steps;
            cue.Tick(Time.deltaTime, ride.State, ride.Current, cue.Active && InView(), preview);
            Phase now = cue.State;
            if (now == Phase.Quiet)
            {
                if (prior != Phase.Quiet) Restore();
                return;
            }
            if (prior == Phase.Quiet)
            {
                Begin(halls[ride.Current], now == Phase.Stalking);
                effects.PlayOneShot(breath, .48f);
            }
            if (prior != now)
            {
                if (now == Phase.Running)
                {
                    lastContact = ContactIndex();
                    effects.PlayOneShot(electric, .37f);
                }
                if (now == Phase.Reach && lastContact < 0) effects.PlayOneShot(shock, .74f);
                if (now == Phase.Fading)
                {
                    monster.Hide();
                    if (prior == Phase.Stalking) effects.PlayOneShot(electric, .46f);
                }
            }
            if (now == Phase.Running && ContactIndex() != lastContact)
            {
                lastContact = ContactIndex();
                // The impact transient follows the last step by about .35 seconds.
                if (lastContact == 0) effects.PlayOneShot(shock, .74f);
                effects.PlayOneShot(heel, Mathf.Lerp(.38f, 1f, Mathf.InverseLerp(6.05f, 1.65f, cue.Depth)));
            }
            if (now == Phase.Stalking && steps != cue.Steps)
            {
                effects.PlayOneShot(heel, cue.Steps == 1 ? .63f : 1f);
                if (cue.Steps == 2) effects.PlayOneShot(breath, .82f);
            }
            if (cue.Visible) monster.Pose(cue);
            effects.volume = now == Phase.Fading ? Mathf.SmoothStep(1f, 0f, cue.TimeInState / .62f) : 1f;
            float strength = now == Phase.Fading ? Mathf.SmoothStep(.06f, 1f, cue.TimeInState / .62f)
                : now == Phase.Running ? Mathf.SmoothStep(.2f, .72f, cue.TimeInState / .31f)
                : now == Phase.Stalking ? .74f - .16f * cue.Steps : .74f;
            SetLight(strength);
        }

        // Footfalls at source frames 13 and 32. Phase can be negative before the last loop.
        int ContactIndex() => Mathf.FloorToInt((cue.RunSeconds * 60f - 12f) / 19f);

        void Begin(Transform hall, bool stalk)
        {
            monster.Begin(stalk);
            lights = hall.GetComponentsInChildren<Light>();
            brightness = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) brightness[i] = lights[i].intensity;
            fixtures = System.Array.FindAll(hall.GetComponentsInChildren<MeshRenderer>(),
                part => part.sharedMaterial == lampMaterial);
        }

        void SetLight(float amount)
        {
            for (int i = 0; i < lights.Length; i++)
                if (lights[i]) lights[i].intensity = brightness[i] * amount;
            cover.SetColor(Glow, lampMaterial.GetColor(Glow) * amount);
            cover.SetColor(Tint, lampMaterial.GetColor(Tint) * amount);
            foreach (var panel in fixtures)
                if (panel) panel.SetPropertyBlock(cover);
        }

        void OnGUI()
        {
            if (cue == null) return;
            if (cue.State == Phase.Fading && Event.current.type == EventType.Repaint)
            {
                Color original = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(.93f, 0f, cue.TimeInState / .56f));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = original;
            }
            if (!cue.NeedsAttention && !cue.SuggestTurn) return;
            if (hint == null)
                hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            hint.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .023f), 14, 28);
            var box = new Rect(0, Screen.height * .87f, Screen.width, hint.fontSize * 2f);
            string text = cue.SuggestTurn ? "[ F ]   Spójrz w lustro" : "[ R ]   Spójrz na korytarz";
            hint.normal.textColor = Color.black;
            GUI.Label(box, text, hint);
            box.y -= 2f;
            hint.normal.textColor = new Color(1f, .91f, .76f);
            GUI.Label(box, text, hint);
        }

        void Restore()
        {
            monster?.Hide();
            if (effects) effects.Stop();
            if (lights == null) return;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i]) lights[i].intensity = brightness[i];
            foreach (var panel in fixtures)
                if (panel) panel.SetPropertyBlock(null);
            lights = null;
            fixtures = null;
        }

        void OnDisable()
        {
            Restore();
            if (cue != null) cue = new CorridorCue(chargeFloor, stalkFloor);
        }
    }
}
