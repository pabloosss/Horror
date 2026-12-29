using UnityEngine;

namespace Winda
{
    // One assembly moves. Each landing and its pair of shaft doors stays at its own height.
    public sealed class LiftStation : MonoBehaviour
    {
        [System.Serializable]
        public struct DoorPair
        {
            public Transform left;
            public Transform right;
            public void Set(float fraction, float width)
            {
                float offset = width * (.5f + fraction);
                var a = left.localPosition;
                var b = right.localPosition;
                a.x = -offset;
                b.x = offset;
                left.localPosition = a;
                right.localPosition = b;
            }
        }

        [Header("Kabina")]
        [SerializeField] Transform cabin;
        [SerializeField] Camera eyes;
        [SerializeField] OperatorAvatar player;
        [SerializeField] DoorPair doors;
        [SerializeField] MeshRenderer indicator;

        [Header("Lustro")]
        [SerializeField] Collider mirrorGlass;
        [SerializeField] Transform mirrorView;
        [SerializeField, Range(35, 85)] float focusFov = 59f;
        [Tooltip("Szansa migotania w procentach przy prawidłowym wyborze piętra. Próba 27 pomija losowanie.")]
        [SerializeField, Range(0, 100)] int flickerChance = 20;

        [Header("Od parteru w górę")]
        [SerializeField] Collider[] keys;
        [SerializeField] MeshRenderer[] faces;
        [SerializeField] DoorPair[] landings;

        [Header("Metry i sekundy")]
        [SerializeField, Min(.1f)] float floorHeight = 3.2f;
        [SerializeField, Min(.1f)] float leafWidth = .73f;
        [SerializeField, Min(.1f)] float doorSeconds = 1f;
        [SerializeField, Min(.1f)] float speed = 2f;

        LiftMotion motion;
        public LiftMotion Motion => motion;
        internal Vector3 KeyPosition(int floor) => keys[floor].bounds.center;
        public BusinessCue Business { get; private set; } = new BusinessCue();
        public NightShift Shift { get; private set; }
        readonly RidePrompt prompt = new RidePrompt();
        public TestEvent TestEvent { get; private set; }
        readonly AdminConsole console = new AdminConsole();
        readonly GuestBook book = new GuestBook();
        public bool AdminOpen => console.Open || book.Open;
        MarianPassenger marian;
        CabinMirror mirror;
        CabinFlicker fixture;
        internal float ViewPitch => pitch;
        internal bool CanAcknowledge => !lookingAtMirror && focus < .001f && !previewing && !AdminOpen;
        public bool MirrorFocused => lookingAtMirror && focus > .85f;
        BusinessPassenger guest;
        bool businessReady;
        HelenaCue cue;
        HelenaPassenger helenaPassenger;
        PassengerVoice helenaVoice;
        public bool HelenaActive => cue != null && cue.Active;
        bool AtStop => motion.State == LiftMotion.Phase.Open || motion.State == LiftMotion.Phase.Closed;
        bool CanSelect => Shift?.CanSelect ?? AtStop;
        Vector3 initialPosition;
        Vector3 seat;
        Quaternion initialRotation;
        Vector3 previousMouse;
        float yaw, pitch, focus, normalFov;
        bool lookingAtMirror, previewing;
        int previousHot = -2, previousSelection = -2, previousIndicator = -1;
        MaterialPropertyBlock block;
        static readonly int Number = Shader.PropertyToID("_Digit");
        static readonly int Glow = Shader.PropertyToID("_Glow");

        void Awake()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź odwołania w komponencie LiftStation.", this);
                enabled = false;
                return;
            }
            if (TestPlan.MarianOnly)
            {
                // This child normally builds the businessman's rig and audio in its later Awake.
                var passenger = cabin.GetComponentInChildren<BusinessPassenger>();
                if (passenger) passenger.gameObject.SetActive(false);
            }
            motion = new LiftMotion(keys.Length, floorHeight, doorSeconds, speed);
            initialPosition = cabin.localPosition;
            initialRotation = eyes.transform.localRotation;
            seat = eyes.transform.localPosition;
            normalFov = eyes.fieldOfView;
            block = new MaterialPropertyBlock();
            ApplyPose();
            Panel(-1);
        }

        void Start()
        {
            mirror = mirrorGlass.GetComponent<CabinMirror>();
            fixture = new CabinFlicker(cabin);
            if (!TestPlan.MarianOnly)
            {
                guest = cabin.GetComponentInChildren<BusinessPassenger>();
                businessReady = guest && guest.isActiveAndEnabled;
                if (!businessReady) Debug.LogWarning("Winda działa bez biznesmena. Sprawdź komponent i model.", this);

                if (!mirror || !mirror.isActiveAndEnabled || mirror.Viewer != eyes || !HelenaPassenger.Ready())
                    Debug.LogWarning("Sprawdź lustro, modele i animacje Heleny. Winda działa bez pasażerki.", this);
                else
                {
                    helenaPassenger = new HelenaPassenger(cabin, mirror);
                    helenaVoice = new PassengerVoice(helenaPassenger.VoiceAnchor, true);
                    cue = new HelenaCue();
                }
            }
            if (mirror && mirror.isActiveAndEnabled && mirror.Viewer == eyes && MarianPassenger.Ready())
                marian = new MarianPassenger(cabin, mirror, this);
            else Debug.LogWarning("Winda działa bez Mariana. Sprawdź lustro, FBX, klipy i teksturę.", this);
            StartShift();
        }

        void StartShift(TestEvent requested = TestEvent.None)
        {
            // Sync the preview counters even if Unity kept static panel state across plays.
            fixture.Reset();
            marian?.Hide();
            TestEvent = TestPlan.ForStation(requested);
            Shift = TestPlan.Begin(TestEvent, motion, Business, cue, businessReady, marian != null);
            if (Shift == null && !TestPlan.MarianOnly && (businessReady || cue != null || marian != null))
            {
                if (TestEvent != TestEvent.None)
                    Debug.LogWarning("Brak pasażera do próby. Uruchamiam zwykłą zmianę.", this);
                TestEvent = TestEvent.None;
                Shift = new NightShift(motion, businessReady ? Business : null, cue,
                    new System.Random(), hasMarian: marian != null);
            }
            MarianPanel.Begin(TestEvent == TestEvent.MarianRide && Shift != null);
        }

        public bool Ready()
        {
            if (!cabin || !eyes || !indicator || !doors.left || !doors.right ||
                !mirrorGlass || !mirrorView || mirrorView.parent != cabin ||
                keys == null || faces == null || landings == null ||
                keys.Length != PassengerLines.FloorCount || faces.Length != keys.Length || landings.Length != keys.Length)
                return false;
            for (int i = 0; i < keys.Length; i++)
                if (!keys[i] || !faces[i] || !landings[i].left || !landings[i].right)
                    return false;
            return true;
        }

        // Only roll for a passenger with a working alternate reflection.
        // New paired models can opt in directly on their MirrorActor.
        bool CanFlicker()
        {
            if (!mirror || !mirror.isActiveAndEnabled) return false;
            if (Shift.Marian?.Active == true)
                return marian != null && !marian.PreviewingGesture && !MarianPanel.CustomReflection;
            foreach (var actor in cabin.GetComponentsInChildren<MirrorActor>())
                if (actor.SupportsFlicker(Shift.Passenger.Id)) return true;
            return false;
        }

        void Select(int floor)
        {
            if (Shift != null)
            {
                if (Shift.Select(floor, CanFlicker() ? flickerChance : 0) && Shift.Marian?.Active == true)
                    marian?.Selected(floor, Shift.Marian.Time);
            }
            else motion.Select(floor);
        }

        void SelectWithKeyboard()
        {
            for (int i = 0; i < keys.Length; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i)) ||
                    Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i)))
                    Select(i);
        }

        void BeginTest(TestEvent id)
        {
            // Clear the previous scene effects before replacing the clocks.
            helenaVoice?.Stop();
            helenaPassenger?.Hide();
            if (businessReady) guest.ResetForTest();
            motion = new LiftMotion(keys.Length, floorHeight, doorSeconds, speed);
            Business = new BusinessCue();
            cue = helenaPassenger != null ? new HelenaCue() : null;
            StartShift(id);
            FaceDoors();
            focus = 0f;
            eyes.transform.localPosition = player ? player.AlignView(seat, initialRotation) : seat;
            eyes.transform.localRotation = initialRotation;
            eyes.fieldOfView = normalFov;
            previousIndicator = previousSelection = previousHot = -2;
            ApplyPose();
            Panel(-1);
        }

        void Update()
        {
            if (!console.Open && (book.Open || Shift != null) && book.Handle()) return;
            if (console.Handle(out var selected))
            {
                if (selected.HasValue) BeginTest(selected.Value);
                return;
            }
            if (marian != null && marian.PreviewingVoice) return;
            if (marian != null && marian.PreviewingGesture && Shift?.Requesting == true)
            {
                SelectWithKeyboard();
                Shift.Tick(Time.deltaTime, previewGesture: true);
                return;
            }
            int hot = -1;
            bool clickGlass = false;
            if (!Input.GetMouseButton(1))
            {
                Ray ray = eyes.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 5f))
                {
                    if (hit.collider == mirrorGlass) clickGlass = Input.GetMouseButtonDown(0);
                    else if (CanSelect)
                        hot = System.Array.IndexOf(keys, hit.collider);
                }
                if (CanSelect)
                {
                    if (hot >= 0 && Input.GetMouseButtonDown(0)) Select(hot);
                    SelectWithKeyboard();
                }
            }
            Look(clickGlass);

            if (!AtStop)
            {
                motion.Tick(Time.deltaTime);
                ApplyPose();
            }
            bool hadHelena = HelenaActive;
            int previousPulse = Shift?.Flicker.Pulse ?? 0;
            Shift?.Tick(Time.deltaTime);
            if (Shift != null && previousPulse != Shift.Flicker.Pulse)
                fixture.Apply(Shift.Flicker.Brightness, Shift.Flicker.Visible);
            if (hadHelena && !HelenaActive) helenaPassenger.Hide();
            Panel(CanSelect ? hot : -1);
        }

        // CabinMirror renders at order 200, after the passenger has been posed.
        void LateUpdate()
        {
            if (MarianPanel.Enabled && Shift?.MarianState != null)
                MarianPanel.Apply(Shift.MarianState);
            if (marian != null && Shift?.Marian?.Active == true &&
                (console.MarianOpen || (!AdminOpen && (marian.PreviewingVoice ||
                 (marian.PreviewingGesture && Shift.Requesting)))))
            {
                previewing = true;
                marian.Pose(Shift);
                FrameMarian(console.MarianOpen);
                return;
            }
            if (previewing)
            {
                // Restore the exact previous F/R interpolation and mouse angles.
                previewing = false;
                ApplyView();
            }
            if (AdminOpen) return;
            marian?.Pose(Shift);
            if (HelenaActive) helenaPassenger.Pose(cue, motion, Shift);
            helenaVoice?.Tick(cue, Shift);
        }

        void OnGUI()
        {
            if (book.Open)
            {
                book.Draw(Shift);
                return;
            }
            if (!AdminOpen && (marian == null || (!marian.PreviewingVoice && !marian.PreviewingGesture)))
            {
                if (Shift != null)
                {
                    prompt.Draw(Shift, motion, MirrorFocused);
                    if ((TestEvent == TestEvent.None || TestPlan.MarianOnly) && !lookingAtMirror) book.Hint(Shift);
                }
            }
            console.Draw(Shift?.Requesting == true);
        }

        void OnDisable()
        {
            console.Close();
            book.Close();
            if (previewing) { previewing = false; ApplyView(); }
            MarianPanel.Begin(false);
            Shift?.Flicker.Reset();
            fixture?.Reset();
            marian?.Hide();
            helenaVoice?.Stop();
            helenaPassenger?.Hide();
        }
        void OnDestroy()
        {
            fixture?.Dispose();
            book.Dispose();
            marian?.Dispose();
            helenaPassenger?.Dispose();
        }

        public void FaceDoors()
        {
            lookingAtMirror = false;
            yaw = pitch = 0f;
        }

        void Look(bool clickGlass)
        {
            if (Input.GetKeyDown(KeyCode.F) || clickGlass)
            {
                lookingAtMirror = !lookingAtMirror;
                yaw = pitch = 0f;
            }
            if (Input.GetKeyDown(KeyCode.R) || Input.GetMouseButtonDown(2)) FaceDoors();
            Vector3 mouse = Input.mousePosition;
            if (Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1))
            {
                Vector3 change = mouse - previousMouse;
                yaw = Mathf.DeltaAngle(0f, yaw + 220f * change.x / Screen.width);
                pitch = Mathf.Clamp(pitch - 105f * change.y / Screen.height, -62f, 60f);
            }
            previousMouse = mouse;
            focus = Mathf.MoveTowards(focus, lookingAtMirror ? 1f : 0f, Time.deltaTime / .38f);
            ApplyView();
        }

        void FrameMarian(bool panelVisible)
        {
            var origin = MarianPanel.ViewMirror ? mirrorView.localPosition : seat;
            bool action = !panelVisible && marian.PreviewingGesture;
            float offset = action ? .265f : MarianPanel.Zoom ? .045f : .32f;
            float radius = action ? .63f : MarianPanel.Zoom ? .24f : .86f;
            var target = marian.PreviewEyes - cabin.up * offset;
            if (MarianPanel.ViewMirror) target = mirror.Reflect(target);
            Vector3 direction = cabin.InverseTransformPoint(target) - origin;
            float fov = 2f * Mathf.Atan2(radius, direction.magnitude) * Mathf.Rad2Deg;
            // Shift Marian to the middle of the free space next to the controls.
            float shift = Mathf.Atan(Mathf.Tan(.5f*fov*Mathf.Deg2Rad) * (panelVisible ? MarianPanel.SideWidth : 0f) /
                Mathf.Max(1f, Screen.height)) * Mathf.Rad2Deg;
            Quaternion aim = Quaternion.LookRotation(direction) * Quaternion.Euler(0f,-shift,0f);
            eyes.transform.localPosition = player ? player.AlignView(origin, aim) : origin;
            eyes.transform.localRotation = aim;
            eyes.fieldOfView = fov;
        }

        void ApplyView()
        {
            float t = Mathf.SmoothStep(0f, 1f, focus);
            Vector3 position = Vector3.Lerp(seat, mirrorView.localPosition, t);
            Quaternion aim = Quaternion.Slerp(initialRotation, mirrorView.localRotation, t);
            Quaternion rotation = Quaternion.Euler(0, yaw, 0) * aim * Quaternion.Euler(pitch, 0, 0);
            if (player) position = player.AlignView(position, rotation);
            eyes.transform.localPosition = position;
            eyes.transform.localRotation = rotation;
            // Retain the width of the mirror view on narrower Game windows.
            float aspect = Mathf.Clamp(eyes.aspect, 1.25f, 16f / 9f);
            float focusAngle = 2f * Mathf.Rad2Deg * Mathf.Atan(
                Mathf.Tan(.5f * Mathf.Deg2Rad * focusFov) * (16f / 9f) / aspect);
            eyes.fieldOfView = Mathf.Lerp(normalFov, focusAngle, t);
        }

        public bool PlayerReady() => player && player.Ready() && player.transform.parent == cabin &&
                                     eyes && eyes.transform.parent == cabin;

        void ApplyPose()
        {
            cabin.localPosition = initialPosition + Vector3.up * motion.Height;
            doors.Set(motion.DoorOpen, leafWidth);
            for (int i = 0; i < landings.Length; i++)
                landings[i].Set(i == motion.Current ? motion.DoorOpen : 0f, leafWidth);
            if (previousIndicator != motion.Current)
            {
                block.Clear();
                block.SetFloat(Number, motion.Current);
                block.SetFloat(Glow, 1f);
                indicator.SetPropertyBlock(block);
                previousIndicator = motion.Current;
            }
        }

        void Panel(int hot)
        {
            int selected = AtStop ? -1 : motion.Target;
            if (previousHot == hot && previousSelection == selected) return;
            for (int i = 0; i < faces.Length; i++)
            {
                block.Clear();
                block.SetFloat(Glow, selected == i ? 1f : hot == i ? .45f : 0f);
                faces[i].SetPropertyBlock(block);
            }
            previousHot = hot;
            previousSelection = selected;
        }
    }
}
