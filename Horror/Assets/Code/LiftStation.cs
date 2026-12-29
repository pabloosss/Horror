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

        [Header("Od parteru w górę")]
        [SerializeField] Collider[] keys;
        [SerializeField] MeshRenderer[] faces;
        [SerializeField] DoorPair[] landings;

        [Header("Metry i sekundy")]
        [SerializeField, Min(.1f)] float floorHeight = 3.2f;
        [SerializeField, Min(.1f)] float leafWidth = .73f;
        [SerializeField, Min(.1f)] float doorSeconds = 1f;
        [SerializeField, Min(.1f)] float speed = 2f;

        [Header("Nocna zmiana")]
        [SerializeField, Range(0, 100), Tooltip("Szansa po 3–4 spokojnych kursach (%). Rośnie przy kolejnych próbach. 0 wyłącza zdarzenia.")]
        int anomalyChance = 30;

        LiftMotion motion;
        public LiftMotion Motion => motion;
        internal Vector3 KeyPosition(int floor) => keys[floor].bounds.center;
        public BusinessCue Business { get; private set; } = new BusinessCue();
        public NightShift Shift { get; private set; }
        readonly RidePrompt prompt = new RidePrompt();
        CorridorEncounter hall;
        MirrorEncounter pane;
        public TestEvent TestEvent { get; private set; }
        readonly AdminConsole console = new AdminConsole();
        readonly GuestBook book = new GuestBook();
        public bool AdminOpen => console.Open || book.Open;
        MarianPassenger marian;
        public bool MirrorFocused => lookingAtMirror && focus > .85f;
        BusinessPassenger guest;
        bool businessReady;
        HelenaCue cue;
        HelenaPassenger helenaPassenger;
        PassengerVoice helenaVoice;
        public bool HelenaActive => cue != null && cue.Active;
        bool AtStop => motion.State == LiftMotion.Phase.Open || motion.State == LiftMotion.Phase.Closed;
        bool CanSelect => motion.EchoPlaying ? motion.Echo.Accepting :
            Shift?.CanSelect ?? ((TestEvent != TestEvent.Listener || !Business.Crossing) &&
                (AtStop || cue?.State == HelenaCue.Phase.Farewell || cue?.State == HelenaCue.Phase.Declined));
        Vector3 initialPosition;
        Vector3 seat;
        Quaternion initialRotation;
        Vector3 previousMouse;
        float yaw, pitch, focus, normalFov;
        bool lookingAtMirror;
        int previousHot = -2, previousSelection = -2, previousIndicator = -1, previousFlash = -1;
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
            hall = cabin.GetComponentInChildren<CorridorEncounter>();
            pane = cabin.GetComponentInChildren<MirrorEncounter>();
            guest = cabin.GetComponentInChildren<BusinessPassenger>();
            businessReady = guest && guest.isActiveAndEnabled;
            if (!businessReady) Debug.LogWarning("Winda działa bez biznesmena. Sprawdź komponent i modele obu postaci.", this);

            var mirror = mirrorGlass.GetComponent<CabinMirror>();
            if (!mirror || !mirror.isActiveAndEnabled || mirror.Viewer != eyes || !HelenaPassenger.Ready())
                Debug.LogWarning("Sprawdź lustro, modele i animacje Heleny. Winda działa bez pasażerki.", this);
            else
            {
                helenaPassenger = new HelenaPassenger(cabin, mirror);
                helenaVoice = new PassengerVoice(helenaPassenger.VoiceAnchor, true);
                cue = new HelenaCue();
            }
            if (mirror && mirror.isActiveAndEnabled && mirror.Viewer == eyes && MarianPassenger.Ready())
                marian = new MarianPassenger(cabin, mirror);
            else Debug.LogWarning("Winda działa bez Mariana. Sprawdź lustro, oba FBX, klipy i tekstury.", this);
            StartShift();
        }

        void StartShift()
        {
            if (businessReady || cue != null || marian != null)
                Shift = new NightShift(motion, businessReady ? Business : null, cue,
                    anomalyChance, new System.Random(), pane ? pane.EventFloor : 3, hasMarian: marian != null);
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

        void Select(int floor)
        {
            if (Shift != null) Shift.Select(floor);
            else if (motion.EchoPlaying) motion.Select(floor);
            else Business.Select(motion, cue, floor);
        }

        void BeginTest(TestEvent id)
        {
            // Clear the previous scene effects before replacing the clocks.
            marian?.Hide();
            helenaVoice?.Stop();
            helenaPassenger?.Hide();
            if (businessReady) guest.ResetForTest();
            if (hall) hall.ResetForTest(id);
            if (pane) pane.ResetForTest(id);

            TestEvent = id;
            motion = new LiftMotion(keys.Length, floorHeight, doorSeconds, speed);
            Business = new BusinessCue();
            cue = helenaPassenger != null ? new HelenaCue(id) : null;
            Shift = null;
            if (id == TestEvent.None) StartShift();
            else Shift = TestPlan.Begin(id, motion, Business, cue, businessReady, marian != null);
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
            // In standalone corridor rehearsals G retains its existing charge shortcut.
            if (!console.Open && (book.Open || Shift != null) && book.Handle()) return;
            if (console.Handle(out var selected))
            {
                if (selected.HasValue) BeginTest(selected.Value);
                return;
            }
            if (cue?.State == HelenaCue.Phase.Choice)
            {
                if (Input.GetKeyDown(KeyCode.E)) cue.Decide(true);
                else if (Input.GetKeyDown(KeyCode.Q)) cue.Decide(false);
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
                    for (int i = 0; i < keys.Length; i++)
                        if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i)) ||
                            Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i)))
                            Select(i);
                }
            }
            Look(clickGlass);

            if (!AtStop || motion.EchoPlaying)
            {
                motion.Tick(Time.deltaTime);
                ApplyPose();
            }
            bool watching = MirrorFocused && cue?.State == HelenaCue.Phase.Riding && helenaPassenger.Watching;
            bool hadHelena = HelenaActive;
            if (Shift != null)
                Shift.Tick(Time.deltaTime, watching);
            else
            {
                if (HelenaActive) cue.Tick(Time.deltaTime, motion, watching);
                if (businessReady && TestPlan.Business(TestEvent)) Business.Tick(Time.deltaTime, motion, cue);
            }
            if (hadHelena && !HelenaActive) helenaPassenger.Hide();
            Panel(CanSelect ? hot : -1);
        }

        // CabinMirror renders at order 200, after the passenger has been posed.
        void LateUpdate()
        {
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
            if (!AdminOpen)
            {
                if (Shift != null)
                {
                    prompt.Draw(Shift, motion, MirrorFocused);
                    if (TestEvent == TestEvent.None && !lookingAtMirror) book.Hint(Shift);
                }
                else if (motion.EchoPlaying) prompt.DrawEcho(motion.Echo, MirrorFocused);
                else if (TestEvent == TestEvent.Listener) prompt.DrawListenerTest(Business, motion);
                else helenaPassenger?.Hint(cue, motion);
            }
            console.Draw();
        }

        void OnDisable()
        {
            console.Close();
            book.Close();
            marian?.Hide();
            helenaVoice?.Stop();
            helenaPassenger?.Hide();
        }
        void OnDestroy()
        {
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
            int queued = Business.Crossing ? Business.Queued : (cue?.Queued ?? -1);
            int selected = CanSelect || (Shift != null && AtStop) ? queued : motion.Target;
            if (Shift?.UncalledStop == true) selected = Shift.Destination;
            int flash = -1;
            if (motion.EchoPlaying)
            {
                var echo = motion.Echo;
                selected = -1;
                if (echo.SinceClick < .11f) flash = echo.Button(echo.Count - 1);
                else if (echo.SinceKnock < .11f) flash = echo.Button(echo.Knocks - 1);
                else if (echo.Closing >= 0f) selected = echo.Destination;
            }
            if (previousHot == hot && previousSelection == selected && previousFlash == flash) return;
            for (int i = 0; i < faces.Length; i++)
            {
                block.Clear();
                block.SetFloat(Glow, selected == i || flash == i ? 1f : hot == i ? .45f : 0f);
                faces[i].SetPropertyBlock(block);
            }
            previousHot = hot;
            previousSelection = selected;
            previousFlash = flash;
        }
    }
}
