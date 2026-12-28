using UnityEngine;
using Phase = Winda.CorridorCue.Phase;
using Take = Winda.SkeletalMotion.Take;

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
        [SerializeField, Range(0, 4)] int chargeFloor = 1, stalkFloor = 4, pairFloor = 2;

        CorridorCue cue;
        readonly ListenerCue listening = new ListenerCue();
        ListenerModel listener;
        bool atDoor;
        int clicks, knocks, approachSteps;
        AudioClip click, tap, latch;
        AudioSource keypad, door;
        bool ListenerSelected => (station.Shift?.Variant ?? station.TestEvent) == TestEvent.Listener;
        RoomPassage passage;
        bool previewPassage, startPassage;
        BellhopModel monster;
        ContactShadow shadow;
        MonsterRig spider, nurse;
        MonsterRig Hall => cue.SpiderInHall ? spider : nurse;
        MonsterRig Glass => cue.SpiderInHall ? nurse : spider;
        AudioSource footsteps, voice, pane, impact;
        AudioClip chitin, scratch;
        GUIStyle hint;
        Light[] lights;
        float[] brightness;
        Color[] colours;
        MeshRenderer[] fixtures;
        MaterialPropertyBlock cover;
        bool preview, gestureHeard;
        int lastContact;
        float fadeFrom;
        Color emission, diffuse;
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_Color");
        public bool Active => isActiveAndEnabled && (atDoor || listening.Active || cue != null && cue.Active || passage != null && passage.Active);
        public bool PassageReady() => halls != null && halls.Length > 0 && RoomPassage.Ready(halls[0]);

        public bool Ready()
        {
            if (!station || !mirror || !mirror.Viewer || !mirrorEncounter || !uniform ||
                !uniform.mainTexture || !lampMaterial || !heel || !breath || !electric || !shock ||
                halls == null || halls.Length != 5 || chargeFloor == stalkFloor ||
                pairFloor == chargeFloor || pairFloor == stalkFloor || pairFloor == mirrorEncounter.EventFloor ||
                chargeFloor == mirrorEncounter.EventFloor || stalkFloor == mirrorEncounter.EventFloor)
                return false;
            foreach (var hall in halls)
                if (!hall || !hall.GetComponentInChildren<Light>()) return false;
            return Resources.Load<Shader>("Monsters/Kontakt") && BellhopModel.Ready() && MonsterRig.Ready("Pajeczak") && MonsterRig.Ready("Pielegniarka") &&
                Resources.Load<AudioClip>("Audio/chitin") && Resources.Load<AudioClip>("Audio/glass");
        }

        void Start()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź powiązania korytarza, modele, Read/Write pajęczaka, klipy ruchu i audio.", this);
                enabled = false;
                return;
            }
            cue = new CorridorCue(chargeFloor, stalkFloor, pairFloor);
            monster = new BellhopModel(transform, uniform);
            spider = new MonsterRig(transform, "Pajeczak", uniform, 1.76377f);
            nurse = new MonsterRig(transform, "Pielegniarka", uniform, 1.66460f);
            shadow = new ContactShadow(transform);
            if (ListenerModel.Ready()) listener = new ListenerModel(transform, uniform);
            else Debug.LogWarning("Sprawdź model, teksturę i cztery klipy Nasłuchującego.", this);
            if (PassageReady()) passage = new RoomPassage(halls[0],uniform);
            else Debug.LogError("Sprawdź pokoje 01 i 02, klipy Do01 i Do02 oraz dźwięki parteru.", this);
            cover = new MaterialPropertyBlock();
            emission = lampMaterial.GetColor(Glow);
            diffuse = lampMaterial.GetColor(Tint);
            chitin = Resources.Load<AudioClip>("Audio/chitin");
            scratch = Resources.Load<AudioClip>("Audio/glass");
            footsteps = Source("Kroki w korytarzu", .93f);
            voice = Source("Oddech", .8f);
            click = Resources.Load<AudioClip>("Audio/button");
            tap = Resources.Load<AudioClip>("Audio/door_tap");
            latch = Resources.Load<AudioClip>("Audio/latch");
            if (!click || !tap || !latch) Debug.LogWarning("Sprawdź dźwięki echa przycisków.", this);
            keypad = Source("Przyciski windy", .72f);
            door = Source("Pukanie za drzwiami", .9f);
            pane = Source("Za taflą", .95f);
            impact = Source("Próg windy", .54f);
            impact.transform.localPosition = new Vector3(-.22f, 1.4f, 1.36f);
            pane.transform.position = mirror.transform.position;
        }

        AudioSource Source(string label, float blend)
        {
            var s = new GameObject(label).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.playOnAwake = false;
            s.spatialBlend = blend;
            s.dopplerLevel = 0f;
            s.minDistance = 1.9f;
            s.maxDistance = 10f;
            return s;
        }

        void Update()
        {
            bool free = !station.AdminOpen && !ListenerSelected && TestPlan.Corridor(station.TestEvent) && !Active &&
                (station.Shift == null || station.Shift.Requesting) &&
                !mirrorEncounter.ReservesMirror && !station.Business.Crossing &&
                station.Motion != null && station.Motion.State == LiftMotion.Phase.Open;
            preview = free && Input.GetKeyDown(KeyCode.G);
            previewPassage = free && !preview && Input.GetKeyDown(KeyCode.B) && station.Motion.Current == 0;
            if (preview || previewPassage) station.FaceDoors();
        }

        bool InView()
        {
            Vector3 face = transform.TransformPoint(-.22f, cue.Paired ? 1.47f : 1.72f, cue.Depth);
            Vector3 p = mirror.Viewer.WorldToViewportPoint(face);
            return p.z > 0f && p.x > .035f && p.x < .965f && p.y > .035f && p.y < .965f;
        }

        void LateUpdate()
        {
            var ride = station.Motion;
            if (ride == null || cue == null || station.AdminOpen) return;
            if (ride.EchoPlaying)
            {
                if (listener != null) UpdateEcho(ride);
                return;
            }
            if (atDoor) Restore();
            if (listener != null && (ListenerSelected || listening.Active))
            {
                UpdateListener(ride);
                return;
            }
            if (!TestPlan.Corridor(station.TestEvent)) return;
            Phase prior = cue.State;
            int steps = cue.Steps;
            bool reflected = cue.Reflected;
            // Delay the hallway's arrival edge while passengers use the doorway.
            bool scheduled = station.Shift == null || station.Shift.HallEnabled;
            var hallState = (!scheduled && !preview && !cue.Active) ||
                station.HelenaActive || station.Business.ReservesHall(ride)
                ? LiftMotion.Phase.Closed : ride.State;
            cue.Tick(Time.deltaTime, hallState, ride.Current, cue.Active && InView(), preview,
                cue.Active && mirrorEncounter.WatchingClose);
            bool watchingLobby = false;
            if (ride.Current == 0 && hallState == LiftMotion.Phase.Open)
            {
                Vector3 p = mirror.Viewer.WorldToViewportPoint(halls[0].TransformPoint(
                    RoomPassageCue.Midpoint,1.4f,RoomPassageCue.Depth));
                watchingLobby = p.z > 0 && p.x > .10f && p.x < .90f && p.y > .10f && p.y < .90f;
            }
            // Do not consume the lobby's first open frame while the businessman boards.
            if (!station.Business.Crossing)
            {
                bool blocked = !scheduled && !previewPassage && passage?.Active != true;
                passage?.Tick(ride,watchingLobby,previewPassage || startPassage,
                    blocked || cue.Active || mirrorEncounter.ReservesMirror);
                startPassage = false;
            }
            Phase now = cue.State;
            if (now == Phase.Quiet)
            {
                if (prior != Phase.Quiet) Restore();
                return;
            }
            if (prior == Phase.Quiet) Begin(halls[ride.Current]);
            if (now == Phase.Fading)
            {
                if (prior != now) HideActors();
                float recovery = Mathf.SmoothStep(0f, 1f, cue.TimeInState / CorridorCue.FadeSeconds);
                voice.volume = footsteps.volume = pane.volume = impact.volume = 1f - recovery;
                SetLight(Mathf.Lerp(fadeFrom, 1f, recovery), 0f);
                return;
            }

            if (cue.Paired) PosePair();
            else
            {
                monster.Pose(cue);
                if (cue.Reflected)
                {
                    Vector3 echo = transform.TransformPoint(.01f, 0f, -.88f);
                    monster.ReflectAt(echo, mirror.VirtualEye);
                }
            }

            if (cue.Reflected) shadow.Hide();
            else if (cue.Paired) shadow.Track(Hall.LeftToe, Hall.RightToe, CabinMirror.CabinOnly);
            else shadow.Track(monster.LeftToe, monster.RightToe, now == Phase.Stalking ? CabinMirror.CabinOnly : 0);

            float progress = cue.Paired ? now == Phase.Reach ? 1f :
                now == Phase.Approach ? cue.TimeInState / cue.ApproachDuration : 0f :
                Mathf.InverseLerp(6.05f, CorridorCue.Threshold, cue.Depth);
            float depth = cue.Paired ? CorridorCue.PairStart - Hall.Travel : cue.Depth;
            voice.transform.localPosition = new Vector3(-.22f, 1.55f, depth);
            footsteps.transform.localPosition = new Vector3(-.22f, .14f, depth);
            Sound(prior, steps != cue.Steps, !reflected && cue.Reflected, progress);

            // The rear practical dies first, then the one above the threshold.
            // Leave the cabin, passenger, controls and player's eyes untouched.
            float light = now == Phase.Stalking ? .86f - .20f * cue.Steps - .36f * cue.Strike :
                now == Phase.Waiting ? .88f - .53f * cue.Windup :
                now == Phase.Running ? .34f + .43f * progress :
                now == Phase.Reach ? .74f * (1f - Mathf.SmoothStep(0f, 1f,
                    (cue.TimeInState - (cue.Paired ? .69f : .27f)) / (cue.Paired ? .27f : .15f))) :
                now == Phase.Approach ? .69f + .10f * Mathf.Cos(12f * progress) :
                cue.MirrorTurn ? .43f : .82f;
            fadeFrom = Mathf.Clamp01(light);
            SetLight(fadeFrom, progress);
        }

        void UpdateEcho(LiftMotion ride)
        {
            var echo = ride.Echo;
            if (!atDoor)
            {
                atDoor = true;
                clicks = knocks = approachSteps = 0;
                CaptureLights(halls[ride.Current]);
                door.transform.localPosition = new Vector3(-.22f,1.52f,1.38f);
                door.pitch = 1f;
                door.PlayOneShot(latch,.46f);
                voice.PlayOneShot(breath,.35f);
            }
            listener.AtDoor(echo);
            shadow.Track(listener.Left,listener.Right,0,Vector3.zero);
            voice.transform.position = listener.Head.position;
            if (clicks < echo.Count)
            {
                clicks = echo.Count;
                int key = echo.Button(clicks-1);
                keypad.transform.position = station.KeyPosition(key);
                keypad.pitch = .92f + .035f*key;
                keypad.PlayOneShot(click,.85f);
            }
            if (approachSteps < echo.Steps)
            {
                approachSteps = echo.Steps;
                bool left = (approachSteps & 1) != 0;
                footsteps.transform.position = (left ? listener.Left : listener.Right).position;
                footsteps.pitch = left ? .77f : .84f;
                footsteps.PlayOneShot(heel,.32f + approachSteps*.09f);
                if (approachSteps == 4) voice.PlayOneShot(breath,.68f);
            }
            while (knocks < echo.Knocks)
            {
                door.transform.position = listener.Hand.position;
                door.pitch = .83f + .042f*echo.Button(knocks++);
                door.PlayOneShot(tap,.95f);
            }
            float approach = Mathf.SmoothStep(0f,1f,echo.Approach/ButtonEchoCue.Walk);
            float after = Mathf.SmoothStep(0f,1f,echo.SinceKnock/.17f);
            float light = Mathf.Lerp(.66f,.96f,approach)*(.58f+.42f*after);
            SetLight(light,.48f*approach);
        }

        void UpdateListener(LiftMotion ride)
        {
            var before = listening.State;
            bool strike = listening.Reaching;
            int steps = listening.Contacts;
            listening.Tick(Time.deltaTime, ListenerSelected, station.Shift?.WaitingMan == true,
                station.Business, ride);
            if (!listening.Active)
            {
                if (before != ListenerCue.Phase.Quiet) Restore();
                return;
            }
            if (before == ListenerCue.Phase.Quiet) CaptureLights(halls[ride.Current]);
            float t = listening.Time;
            if (listening.State == ListenerCue.Phase.Fading)
            {
                listener.Hide();
                shadow.Hide();
                SetLight(Mathf.SmoothStep(0f,1f,t / ListenerCue.Recovery),0f);
                return;
            }
            listener.Pose(listening.State,t);
            shadow.Track(listener.Left,listener.Right,0,Vector3.zero);
            voice.transform.position = listener.Head.position;
            if (listening.State != ListenerCue.Phase.Rushing) return;
            if (before != listening.State) voice.PlayOneShot(breath,.68f);
            if (listening.Contacts > steps)
            {
                bool left = (listening.Contacts & 1) == 1;
                footsteps.transform.position = (left ? listener.Left : listener.Right).position;
                footsteps.pitch = left ? .84f : .91f;
                footsteps.PlayOneShot(heel,.40f+.09f*listening.Contacts);
            }
            if (listening.Reaching && !strike) impact.PlayOneShot(shock,.65f);
            SetLight(Mathf.SmoothStep(1f,0f,listening.Blackout),
                .56f * Mathf.InverseLerp(.2f,1.2f,t));
        }

        void PosePair()
        {
            if (cue.MirrorTurn)
            {
                // Leave room between the raised hands and the physical mirror.
                Vector3 origin = mirrorEncounter.ClosePosition - mirror.transform.forward * .50f
                    - mirror.transform.right * (Glass.IsSpider ? .35f : .115f);
                Glass.Show(origin, mirror.transform.forward, Take.Glass, cue.GlassTime, cue.Elapsed);
            }
            else Glass.Hide();
            Take take = cue.State == Phase.Reach ? Take.Strike :
                cue.State == Phase.Approach ? Take.Approach : Take.Idle;
            Hall.Show(transform.TransformPoint(-.22f, 0f, CorridorCue.PairStart),
                -transform.forward, take, cue.TimeInState, cue.Elapsed);
        }

        // Source contacts are frames 13 and 32. Negative indices are earlier cycles.
        int ContactIndex() => Mathf.FloorToInt((cue.RunSeconds * 60f - 12f) / 19f);

        void Sound(Phase prior, bool changed, bool echo, float progress)
        {
            var now = cue.State;
            if (prior != now)
            {
                if (now == Phase.Running)
                {
                    lastContact = ContactIndex();
                    impact.PlayOneShot(electric, .41f);
                }
                if (now == Phase.Approach)
                {
                    lastContact = 0;
                    voice.Stop();
                    voice.PlayOneShot(cue.SpiderInHall ? chitin : breath, .94f);
                }
                if (now == Phase.Reach)
                {
                    if (cue.Paired) Footfall(7, 1f);
                    impact.PlayOneShot(shock, cue.Paired ? .71f : .86f);
                }
            }
            if (cue.MirrorTurn && !gestureHeard && cue.GlassTime >= .33f)
            {
                gestureHeard = true;
                pane.PlayOneShot(Glass.IsSpider ? chitin : scratch, .95f);
            }
            if (now == Phase.Pair && changed)
            {
                if (cue.MirrorTurn) pane.PlayOneShot(electric, .34f);
                else footsteps.PlayOneShot(heel, .82f);
            }
            if (now == Phase.Running && lastContact != ContactIndex())
            {
                lastContact = ContactIndex();
                Footfall(lastContact, progress);
            }
            if (now == Phase.Approach && lastContact != cue.PlantCount)
            {
                lastContact = cue.PlantCount;
                Footfall(lastContact, progress);
            }
            if (now == Phase.Stalking && changed)
            {
                Footfall(cue.Steps, progress);
                if (cue.Steps == 2) voice.PlayOneShot(breath, .93f);
            }
            if (echo)
            {
                voice.Stop();
                pane.PlayOneShot(scratch, .93f);
                pane.PlayOneShot(breath, .56f);
            }
        }

        void Footfall(int index, float progress)
        {
            bool left = (index & 1) == 0;
            footsteps.pitch = (cue.Paired ? cue.SpiderInHall ? .78f : 1.16f : .89f) + (left ? -.045f : .041f);
            footsteps.PlayOneShot(heel, Mathf.Lerp(.49f, .95f, progress) * (left ? .87f : 1f));
        }

        void Begin(Transform hall)
        {
            gestureHeard = false;
            if (cue.Paired)
            {
                Hall.SetLayer(CabinMirror.CabinOnly);
                Glass.SetLayer(CabinMirror.ReflectionOnly);
            }
            else monster.Begin(cue.State == Phase.Stalking);
            CaptureLights(hall);
            voice.PlayOneShot(breath, .59f);
        }

        void CaptureLights(Transform hall)
        {
            lights = hall.GetComponentsInChildren<Light>();
            brightness = new float[lights.Length];
            colours = new Color[lights.Length];
            for (int i = 0; i < lights.Length; i++)
            {
                brightness[i] = lights[i].intensity;
                colours[i] = lights[i].color;
            }
            fixtures = System.Array.FindAll(hall.GetComponentsInChildren<MeshRenderer>(),
                part => part.sharedMaterial == lampMaterial);
            voice.volume = footsteps.volume = pane.volume = impact.volume = 1f;
        }

        float Lamp(Transform source, float baseLevel, float advance)
        {
            float z = transform.InverseTransformPoint(source.position).z;
            return baseLevel * (1f - .89f * Mathf.SmoothStep(0f, 1f, (advance - (z > 4f ? .09f : .72f)) / .32f));
        }

        void SetLight(float amount, float advance)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (!lights[i]) continue;
                float level = Lamp(lights[i].transform, amount, advance);
                lights[i].intensity = brightness[i] * level;
                lights[i].color = Color.Lerp(new Color(.49f, .64f, .84f), colours[i], level);
            }
            foreach (var panel in fixtures)
            {
                if (!panel) continue;
                float level = Lamp(panel.transform, amount, advance);
                cover.SetColor(Glow, emission * level);
                cover.SetColor(Tint, diffuse * level);
                panel.SetPropertyBlock(cover);
            }
        }

        void OnGUI()
        {
            if (cue == null || station.AdminOpen || !cue.NeedsAttention && !cue.SuggestTurn) return;
            if (hint == null)
                hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            hint.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .021f), 14, 26);
            var box = new Rect(0, Screen.height * .87f, Screen.width, hint.fontSize * 2f);
            string text = cue.SuggestTurn ? "[ F ]   Spójrz w lustro" : "[ R ]   Spójrz na korytarz";
            hint.normal.textColor = Color.black;
            GUI.Label(box, text, hint);
            box.y -= 2f;
            hint.normal.textColor = new Color(1f, .91f, .76f);
            GUI.Label(box, text, hint);
        }

        void HideActors()
        {
            listener?.Hide();
            monster?.Hide();
            shadow?.Hide();
            spider?.Hide();
            nurse?.Hide();
        }

        void Restore()
        {
            HideActors();
            atDoor = false;
            if (door) door.Stop();
            if (keypad) keypad.Stop();
            if (voice) voice.Stop();
            if (pane) pane.Stop();
            if (footsteps) footsteps.Stop();
            if (impact) impact.Stop();
            if (lights == null) return;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i])
                {
                    lights[i].intensity = brightness[i];
                    lights[i].color = colours[i];
                }
            foreach (var panel in fixtures)
                if (panel) panel.SetPropertyBlock(null);
            lights = null;
            fixtures = null;
        }

        internal void ResetForTest(TestEvent id)
        {
            listening.Reset();
            Restore();
            passage?.Reset();
            preview = previewPassage = false;
            startPassage = id == TestEvent.Passage;
            if (cue != null) cue = new CorridorCue(chargeFloor, stalkFloor, pairFloor, id == TestEvent.Nurse);
        }

        void OnDisable() => ResetForTest(TestEvent.None);

        void OnDestroy()
        {
            passage?.Dispose();
            spider?.Dispose();
            nurse?.Dispose();
            shadow?.Dispose();
        }
    }
}
