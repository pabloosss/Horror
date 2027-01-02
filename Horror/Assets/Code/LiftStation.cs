using System.Collections.Generic;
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

        [Header("Straszenie")]
        [Tooltip("0 to noc bez zdarzeń, 1 zwykła noc, 2 najwięcej zdarzeń. Resztę ustala ScareDirector. Próby z konsoli K nie zależą od tej wartości.")]
        [SerializeField, Range(0f, 2f)] float scares = 1f;
        [Tooltip("0 losuje każdą noc. Inna liczba powtarza te same losowania. Numer trwającej nocy podaje konsola Unity.")]
        [SerializeField, Min(0)] int night;

        [Header("Od parteru w górę")]
        [SerializeField] Collider[] keys;
        [SerializeField] MeshRenderer[] faces;
        [SerializeField] DoorPair[] landings;

        [Header("Korytarze od parteru w górę")]
        [SerializeField] Corridor[] corridors;

        [Header("Menu")]
        [Tooltip("Wyłącz, aby Play od razu zaczynał zmianę.")]
        [SerializeField] bool startWithMenu = true;

        [Header("Metry i sekundy")]
        [SerializeField, Min(.1f)] float floorHeight = 3.2f;
        [SerializeField, Min(.1f)] float leafWidth = .73f;
        [SerializeField, Min(.1f)] float doorSeconds = 1f;
        [SerializeField, Min(.1f)] float speed = 2f;

        LiftMotion motion;
        public LiftMotion Motion => motion;
        internal Vector3 KeyPosition(int floor) => keys[floor].bounds.center;
        public NightShift Shift { get; private set; }
        readonly RidePrompt prompt = new RidePrompt();
        public TestEvent TestEvent { get; private set; }
        readonly AdminConsole console = new AdminConsole();
        readonly GuestBook book = new GuestBook();
        readonly RideCard card = new RideCard();
        readonly NightLog log = new NightLog();
        readonly List<MirrorActor> actors = new List<MirrorActor>();
        GameMenu menu;
        TitleRide title;
        readonly GuestStage stage = new GuestStage();
        readonly HashSet<GuestId> greeted = new HashSet<GuestId>();
        bool silent;
        HallEvents halls;
        public bool AdminOpen => console.Open || book.Open || menu != null && menu.Open;
        // On the passenger page of the menu a guest stands in the lift and lives on.
        bool Presenting => menu != null && menu.Front && Shift != null;
        internal bool Frozen => AdminOpen && !Presenting;
        MarianPassenger marian;
        CabinMirror mirror;
        CabinFlicker fixture;
        CabinScares effects;
        SpiderScene spider;
        OdnozeScene odnoze;
        internal Vector3 OdnozePoint => odnoze?.Point ?? Vector3.zero;
        internal TestEvent SpiderEvent => Shift?.Spider.Active == true ? Shift.Spider.Kind : TestEvent.None;
        internal bool SpiderPreview => Shift?.Spider.Preview == true;
        internal float SpiderTime => Shift?.Spider.Time ?? 0f;
        internal float SpiderProgress => Shift?.Spider.Progress ?? 0f;
        internal Vector3 SpiderPoint => spider?.Point ?? Vector3.zero;
        int landing = -1;
        float lastDoor = -1f, lastHeight = float.NaN;
        float lastYaw, lastPitch, lastFocus, lastAspect, lastTremor, lastPull;
        bool viewReady;
        internal float ViewPitch => pitch;
        // The doors and the panel, as seen from the seat without moving the mouse.
        internal bool LooksAhead => Mathf.Abs(yaw) < 13f && Mathf.Abs(pitch) < 11f;

        // The wall where a look ends, or a place on the landing seen through the open doors.
        internal Vector3 LookedAt(Vector3 from, Vector3 way)
        {
            Vector3 a = cabin.InverseTransformPoint(from), b = cabin.InverseTransformDirection(way);
            float Along(float start, float step, float low, float high) =>
                step > .001f ? (high - start) / step : step < -.001f ? (low - start) / step : 99f;
            float d = Mathf.Min(Mathf.Min(Along(a.x, b.x, -1.37f, 1.37f), Along(a.y, b.y, 0f, 2.49f)), Along(a.z, b.z, -1.33f, 1.2f));
            var end = a + d * b;
            bool door = end.z > 1.15f && Mathf.Abs(end.x + .22f) < .73f && end.y < 2.16f && motion.DoorOpen > .5f;
            return cabin.TransformPoint(door ? a + (d + 3.5f) * b : end);
        }
        internal Omen Omen => halls?.Omen ?? new Omen { Place = -1 };
        internal void HushPainting() => halls?.Hush();
        internal bool CanAcknowledge => !lookingAtMirror && focus < .001f && !previewing && !AdminOpen;
        public bool MirrorFocused => lookingAtMirror && focus > .85f;
        // Everybody who has already been in the lift, and those whose model or sound is missing.
        readonly Dictionary<GuestId, IGuestView> views = new Dictionary<GuestId, IGuestView>();
        readonly HashSet<GuestId> missing = new HashSet<GuestId>();
        BusinessPassenger suit;
        bool AtStop => motion.State == LiftMotion.Phase.Open || motion.State == LiftMotion.Phase.Closed;
        bool CanSelect => Shift?.CanSelect ?? AtStop;
        Vector3 initialPosition;
        Vector3 seat;
        Quaternion initialRotation;
        Vector3 previousMouse;
        float yaw, pitch, focus, normalFov;
        bool lookingAtMirror, previewing;
        int previousIndicator = -2, previousDirection;
        float[] glow;
        MaterialPropertyBlock block;
        static readonly int Number = Shader.PropertyToID("_Digit");
        static readonly int Glow = Shader.PropertyToID("_Glow");
        static readonly int Direction = Shader.PropertyToID("_Direction");

        void Awake()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź odwołania w komponencie LiftStation.", this);
                enabled = false;
                return;
            }
            // The businessman builds his rig and audio in his own Awake. It waits until he is invited.
            suit = cabin.GetComponentInChildren<BusinessPassenger>(true);
            if (suit) suit.gameObject.SetActive(false);
            motion = new LiftMotion(keys.Length, floorHeight, doorSeconds, speed);
            initialPosition = cabin.localPosition;
            initialRotation = eyes.transform.localRotation;
            seat = eyes.transform.localPosition;
            normalFov = eyes.fieldOfView;
            block = new MaterialPropertyBlock();
            console.Performance.Reset();
            glow = new float[faces.Length];
            for (int i = 0; i < landings.Length; ++i)
            {
                landings[i].Set(0f, leafWidth);
                ShowLanding(i, false);
            }
            ApplyPose();
            Panel(-1, true);
        }

        void Start()
        {
            mirror = mirrorGlass.GetComponent<CabinMirror>();
            fixture = new CabinFlicker(cabin);
            Cast.Load();
            Invite(GuestId.Marian);
            if (CorridorsReady()) halls = new HallEvents(corridors, cabin, fixture);
            else Debug.LogWarning("Korytarze działają bez zdarzeń. Sprawdź komponenty Corridor i BakedRoom na piętrach.", this);
            if (mirror) mirror.Visitor = halls?.Visitor;
            effects = new CabinScares(cabin, mirror, fixture, faces[3].transform);
            odnoze = new OdnozeScene(cabin,fixture);
            spider = new SpiderScene(cabin,eyes,mirror,fixture,console.Spider,player ? player.transform : null);
            GameSettings.Load(eyes);
            menu = new GameMenu(eyes);
            if (startWithMenu) OpenTitle();
            else
            {
                console.Default();
                StartShift();
            }
        }

        // Models other than Marian are built the first time somebody needs them.
        bool Invite(GuestId id)
        {
            if (views.ContainsKey(id)) return true;
            if (missing.Contains(id)) return false;
            var guest = PassengerRoster.Profile(id);
            var view = Build(guest);
            if (view != null)
            {
                views[id] = view;
                return true;
            }
            missing.Add(id);
            Debug.LogWarning($"Winda działa bez gościa: {guest.Name}. Sprawdź lustro, model, klipy, teksturę i dźwięki.", this);
            return false;
        }

        // Marian and the businessman have their own scripts. Everybody else needs only his card.
        IGuestView Build(PassengerProfile guest)
        {
            if (guest.Id == GuestId.Businessman)
            {
                if (suit) suit.gameObject.SetActive(true);
                return suit && suit.isActiveAndEnabled ? suit : null;
            }
            if (!mirror || !mirror.isActiveAndEnabled || mirror.Viewer != eyes) return null;
            if (guest.Id == GuestId.Marian) return MarianPassenger.Ready() ? marian = new MarianPassenger(cabin, mirror, this) : null;
            return WalkingGuest.Ready(guest) ? new WalkingGuest(guest, cabin, mirror) : null;
        }

        public bool CorridorsReady()
        {
            if (corridors == null || landings == null || corridors.Length != landings.Length) return false;
            foreach (var corridor in corridors)
                if (!corridor || !corridor.Ready()) return false;
            return true;
        }

        // The empty lift keeps riding behind the main menu.
        void OpenTitle()
        {
            MarianPanel.Begin(false);
            stage.Clear();
            Present(null);
            TestEvent = TestEvent.None;
            menu.OpenFront();
        }

        // Puts one guest into the lift behind the menu. Without a guest the empty lift rides on.
        void Present(PassengerProfile who)
        {
            Rewind();
            fixture.Reset();
            if (who == null || !Invite(who.Id))
            {
                title = new TitleRide(motion, new System.Random(Fate));
                halls?.Follow(new System.Random(Fate));
                return;
            }
            Shift = GuestStage.Ahead(motion, who.Id);
            views[who.Id].Present();
            // Everybody introduces himself once. Later he only waits.
            silent = !greeted.Add(who.Id);
            if (silent) Shift.PassengerCue.TakeLine(Shift);
            ApplyPose();
            Panel(-1, true);
        }

        void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Everything random in the lift comes from the number of the night.
        int Fate => night > 0 ? night : Random.Range(1, 100000);

        void StartShift(TestEvent requested = TestEvent.None)
        {
            int number = Fate;
            // Sync the preview counters even if Unity kept static panel state across plays.
            fixture.Reset();
            marian?.Hide();
            TestEvent = TestPlan.ForStation(requested);
            Shift = TestPlan.Begin(TestEvent, motion, Invite, number);
            if (Shift == null)
            {
                if (TestEvent != TestEvent.None)
                {
                    Debug.LogWarning("Brak pasażera do próby. Uruchamiam zwykłą zmianę.", this);
                    TestEvent = TestEvent.None;
                }
                var tonight = new List<GuestId>();
                foreach (var guest in Cast.Guests)
                    if (Invite(guest.Id)) tonight.Add(guest.Id);
                // Marian also takes over when the chosen guests have no model.
                if (tonight.Count == 0 && Invite(GuestId.Marian)) tonight.Add(GuestId.Marian);
                if (tonight.Count > 0) Shift = new NightShift(motion, new System.Random(number), TestEvent.None, tonight.ToArray(), number);
            }
            if (Shift != null)
            {
                Shift.Director.Intensity = scares;
                halls?.Follow(Shift.Director.Fork());
            }
            console.Spider.Director = Shift?.Spider;
            MarianPanel.Begin(TestEvent == TestEvent.MarianRide && Shift != null);
            if (SpiderDirector.Supports(TestEvent))
            {
                if (SpiderDirector.Mirror(TestEvent) || console.Spider.Preview && console.Spider.Location == 4)
                    console.Performance.EnsureMirror();
                ApplyPose();
                spider.Warm(TestEvent);
            }
            if (OdnozeEvent.Supports(TestEvent))
            {
                if (TestEvent == TestEvent.OdnozeBlind || TestEvent == TestEvent.OdnozeMirror)
                    console.Performance.EnsureMirror();
                ApplyPose();
                odnoze.Warm();
            }
            card.Clear();
            log.Begin(Shift);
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
            if (Shift.Marian?.Active == true) return marian != null;
            cabin.GetComponentsInChildren(false,actors);
            foreach (var actor in actors)
                if (actor.SupportsFlicker(Shift.Passenger.Id)) return true;
            return false;
        }

        bool Glass => mirror && mirror.isActiveAndEnabled && PerformanceHUD.MirrorEnabled;

        // Everything that could happen on this ride. The director chooses one of these or nothing.
        // A trial from the console brings its own event.
        Beat Possible()
        {
            if (TestEvent != TestEvent.None && TestEvent != TestEvent.MarianRide ||
                MarianPanel.CustomReflection || marian?.PreviewingGesture == true) return Beat.Calm;
            var beats = halls != null ? Beat.Landing : Beat.Calm;
            if (halls != null && OdnozeEvent.Floor(motion.Current)) beats |= Beat.Odnoze;
            if (Glass && CanFlicker()) beats |= Beat.Flicker;
            if (Shift.Marian?.Active == true) beats |= Beat.Spider | Beat.Cabin | Beat.Shock;
            return beats;
        }

        void Select(int floor)
        {
            if (Shift != null)
            {
                var wanted = Shift.Director.Choice;
                if (!Shift.Select(floor, Possible(), Glass)) return;
                // The event of this landing had no time to begin and becomes one on the way.
                if (Shift.Director.Choice != wanted) halls?.Forget();
                if (Shift.Marian?.Active == true) marian?.Selected(floor, Shift.Marian.Time);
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
            stage.Clear();
            Rewind();
            StartShift(id);
        }

        // Clear the previous scene effects before replacing the clocks.
        void Rewind()
        {
            title = null;
            odnoze?.Stop();
            spider?.Stop();
            effects?.Reset();
            console.Performance.Restart();
            Shift = null;
            console.Spider.Director = null;
            previewing = viewReady = false;
            halls?.Reset();
            foreach (var view in views.Values) view.Hide();
            motion = new LiftMotion(keys.Length, floorHeight, doorSeconds, speed);
            FaceDoors();
            focus = 0f;
            eyes.transform.localPosition = player ? player.AlignView(seat, initialRotation) : seat;
            eyes.transform.localRotation = initialRotation;
            eyes.fieldOfView = normalFov;
            previousIndicator = -2;
            ApplyPose();
            Panel(-1, true);
        }

        // Returns true while a menu covers the shift.
        bool MenuOpen()
        {
            if (!menu.Open)
            {
                menu.Handle();
                return false;
            }
            // K starts any test straight from the main menu.
            if (menu.Front && (console.Open || Input.GetKeyDown(KeyCode.K)))
            {
                if (console.Handle(out var selected) && selected.HasValue)
                {
                    menu.Close();
                    BeginTest(selected.Value);
                }
                return true;
            }
            var action = menu.Handle();
            if (menu.Front && stage.Tick(menu.Guest, Time.unscaledDeltaTime))
            {
                Present(stage.Guest);
                fixture.Apply(1f, true);
            }
            menu.Shade = stage.Dark;
            menu.Speech = Presenting && !silent && stage.Dark == 0f && stage.Guest == menu.Guest && Shift.Speaking ? Shift.Request(false) : null;
            switch (action)
            {
                case GameMenu.Action.Start:
                    menu.Close();
                    console.Default();
                    BeginTest(TestEvent.None);
                    return true;
                case GameMenu.Action.Resume:
                    menu.Close();
                    return true;
                case GameMenu.Action.Title:
                    OpenTitle();
                    return true;
                case GameMenu.Action.Quit:
                    Quit();
                    return true;
            }
            if (Presenting)
            {
                // The guest starts to speak when the lamp is back.
                if (stage.Dark < .5f) Shift.Tick(Time.deltaTime, previewGesture: true);
                Panel(-1);
                FrameGuest();
                return true;
            }
            if (title == null || !menu.Front) return true;
            title.Tick(Time.deltaTime);
            halls?.Tick(Time.deltaTime, title.Waiting, motion, false, TestEvent.None, title.Landing, ScareDirector.LongestWait);
            yaw = title.Yaw;
            pitch = title.Pitch;
            ApplyView();
            ApplyPose();
            Panel(-1);
            return true;
        }

        void Update()
        {
            spider?.Audition();
            if (MenuOpen()) return;
            if (!console.Open && (book.Open || Shift != null) && book.Handle(log)) return;
            if (console.Handle(out var selected))
            {
                if (selected.HasValue) BeginTest(selected.Value);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                menu.OpenPause(Shift, log);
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
            if (!Input.GetMouseButton(1) && (CanSelect || Input.GetMouseButtonDown(0)))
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
            bool moving = !AtStop;
            if (moving) motion.Tick(Time.deltaTime);
            int previousPulse = Shift?.Flicker.Pulse ?? 0;
            Shift?.Tick(Time.deltaTime);
            if (Shift != null && previousPulse != Shift.Flicker.Pulse)
                fixture.Apply(Shift.Flicker.Brightness, Shift.Flicker.Visible);
            if (moving) ApplyPose();
            if (Shift != null)
            {
                effects.Tick(Shift.Scare, motion);
                Look(clickGlass);
                var director = Shift.Director;
                if (Shift.NeedsDirection)
                {
                    var possible = Possible();
                    Shift.Direct(possible);
                    if (director.Wants(Beat.Odnoze)) odnoze.Warm();
                    if (possible != Beat.Calm) Report(director);
                }
                // Do not trigger the return lunge until the mirror camera move
                // has brought the opening back into view.
                bool facingDoor = focus < .17f && Mathf.Abs(yaw) <= 35f && Mathf.Abs(pitch) <= 32f;
                Shift.Odnoze.Tick(Time.deltaTime, Shift, facingDoor, Glass, MirrorFocused);
                odnoze.Tick(Time.deltaTime, Shift.Odnoze, motion.DoorOpen, yaw, pitch, focus);
                float limit = spider.DoorLimit;
                spider.Tick(Time.deltaTime,Shift,TestEvent,director.Wants(Beat.Spider),lookingAtMirror,
                    !lookingAtMirror && Mathf.Abs(yaw + 24f) <= 29f && Mathf.Abs(pitch) <= 23f,
                    yaw,pitch,faces[2].transform);
                if (limit != spider.DoorLimit) ApplyPose();
                if (lastPull != spider.Pull) ApplyView();
                halls?.Tick(Time.deltaTime, Shift.Requesting, motion, MirrorFocused, TestEvent, director.Landing, director.Patience);
                var omen = Omen;
                if (omen.Dark || omen.Change > 0f) director.Happened();
                float light = fixture.Level * (1f - Mathf.Max(effects.Shade, spider.Shade));
                card.Tick(Shift, log, lookingAtMirror, light, Time.deltaTime);
                bool watching = lookingAtMirror || Vector3.Dot(eyes.transform.forward, (omen.Point - eyes.transform.position).normalized) > .8f;
                log.Tick(Shift, omen, MirrorFocused, watching, console.Spider.Seen, Time.deltaTime);
            }
            else Look(clickGlass);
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
            if (Frozen) return;
            foreach (var view in views.Values) view.Pose(Shift);
        }

        void OnGUI()
        {
            if (menu != null && menu.Open)
            {
                menu.Draw();
                if (console.Open) console.Draw(false);
                return;
            }
            if (book.Open)
            {
                book.Draw(Shift, log);
                return;
            }
            if (!AdminOpen && Event.current.type == EventType.Repaint)
            {
                if (Shift != null) console.Performance.Sample(mirror);
                if (!GameSettings.CalmFlicker && marian != null && marian.Dazzle > .01f) Glare(marian.Dazzle);
                float shade = Mathf.Max(effects?.Shade ?? 0f,spider?.Shade ?? 0f);
                if (shade > 0f)
                {
                    Color tint = GUI.color;
                    GUI.color = new Color(0f,0f,0f,shade);
                    GUI.DrawTexture(new Rect(0f,0f,Screen.width,Screen.height),Texture2D.whiteTexture);
                    GUI.color = tint;
                }
            }
            if (!AdminOpen && (marian == null || (!marian.PreviewingVoice && !marian.PreviewingGesture)))
            {
                if (Shift != null)
                {
                    card.Draw(Shift);
                    prompt.Draw(Shift, motion, MirrorFocused, card.Visible, marian?.SpiderLine);
                }
            }
            console.Draw(Shift?.Requesting == true);
            // The picture comes back from black after the menu.
            if (menu != null && menu.Fading) menu.Draw();
        }

        // One line per ride in the Unity console, to see what the director has chosen.
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        void Report(ScareDirector director) => Debug.Log(director.Report, this);

        static void Glare(float strength)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, .98f, .93f, .8f * strength);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnDisable()
        {
            console.Close();
            console.Performance.Reset();
            odnoze?.Stop();
            spider?.Stop();
            effects?.Reset();
            Shift?.Scare.Reset();
            book.Close();
            menu?.Close();
            halls?.Reset();
            if (previewing) { previewing = false; ApplyView(); }
            MarianPanel.Begin(false);
            Shift?.Flicker.Reset();
            fixture?.Reset();
            foreach (var view in views.Values) view.Hide();
        }
        void OnDestroy()
        {
            odnoze?.Dispose();
            spider?.Dispose();
            effects?.Dispose();
            if (mirror) mirror.Visitor = null;
            halls?.Dispose();
            menu?.Dispose();
            fixture?.Dispose();
            book.Dispose();
            foreach (var view in views.Values) view.Dispose();
            Ui.Dispose();
            GameSettings.Release();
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
                float turn = GameSettings.Sensitivity;
                yaw = Mathf.DeltaAngle(0f, yaw + 220f * turn * change.x / Screen.width);
                pitch = Mathf.Clamp(pitch - 105f * turn * change.y / Screen.height, -62f, 60f);
            }
            previousMouse = mouse;
            focus = Mathf.MoveTowards(focus, lookingAtMirror ? 1f : 0f, Time.deltaTime / .38f);
            ApplyView();
        }

        void FrameMarian(bool panelVisible)
        {
            viewReady = false;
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

        // Every guest on the passenger page stands in the same place, so the camera never moves.
        // The doors of his floor stay open between the page and him.
        static readonly Vector3 StageEye = new Vector3(.55f, 1.5f, -1.2f), StageAim = new Vector3(.85f, 1.13f, .2f);
        const float StageFov = 57f;

        void FrameGuest()
        {
            viewReady = false;
            float side = Mathf.Atan((2f * GameMenu.StageCentre - 1f) * Mathf.Tan(.5f * StageFov * Mathf.Deg2Rad) * eyes.aspect) * Mathf.Rad2Deg;
            var aim = Quaternion.LookRotation(StageAim - StageEye) * Quaternion.Euler(0f, -side, 0f);
            eyes.transform.localPosition = player ? player.AlignView(StageEye, aim) : StageEye;
            eyes.transform.localRotation = aim;
            eyes.fieldOfView = StageFov;
        }

        void ApplyView()
        {
            float shake = effects?.Tremor ?? 0f;
            float pull = spider?.Pull ?? 0f;
            float aspect = Mathf.Clamp(eyes.aspect, 1.25f, 16f / 9f);
            if (viewReady && lastYaw == yaw && lastPitch == pitch && lastFocus == focus &&
                lastAspect == aspect && lastTremor == shake && lastPull == pull) return;
            viewReady = true;
            lastYaw = yaw;
            lastPitch = pitch;
            lastFocus = focus;
            lastAspect = aspect;
            lastTremor = shake;
            lastPull = pull;
            float t = Mathf.SmoothStep(0f, 1f, focus);
            // The operator and the eye position move together. The mouse
            // stays live during the tug and no offset survives a replay.
            Vector3 position = Vector3.Lerp(seat, mirrorView.localPosition, t) + Vector3.forward*(.17f*pull);
            Quaternion aim = Quaternion.Slerp(initialRotation, mirrorView.localRotation, t);
            Quaternion rotation = Quaternion.Euler(0, yaw, 0) * aim * Quaternion.Euler(pitch + shake, 0, shake * .45f);
            if (player) position = player.AlignView(position, rotation);
            eyes.transform.localPosition = position;
            eyes.transform.localRotation = rotation;
            // Retain the width of the mirror view on narrower Game windows.
            float focusAngle = 2f * Mathf.Rad2Deg * Mathf.Atan(
                Mathf.Tan(.5f * Mathf.Deg2Rad * focusFov) * (16f / 9f) / aspect);
            eyes.fieldOfView = Mathf.Lerp(normalFov, focusAngle, t);
        }

        public bool PlayerReady() => player && player.Ready() && player.transform.parent == cabin &&
                                     eyes && eyes.transform.parent == cabin;

        void ShowLanding(int floor, bool visible)
        {
            if (corridors != null && floor < corridors.Length && corridors[floor])
                corridors[floor].Show(visible);
        }

        // Only one landing can have open doors. Once shut, it no longer
        // needs transform writes or visits to any other floor on every tick.
        void ApplyPose()
        {
            if (motion.Height != lastHeight)
            {
                lastHeight = motion.Height;
                cabin.localPosition = initialPosition + Vector3.up * lastHeight;
            }
            float fraction = Mathf.Min(motion.DoorOpen,spider?.DoorLimit ?? 1f);
            int visible = fraction > 0f ? motion.Current : -1;
            bool changed = visible != landing;
            if (changed)
            {
                if (landing >= 0)
                {
                    landings[landing].Set(0f,leafWidth);
                    ShowLanding(landing,false);
                }
                landing = visible;
                if (landing >= 0) ShowLanding(landing,true);
            }
            if (fraction != lastDoor || changed)
            {
                lastDoor = fraction;
                doors.Set(fraction,leafWidth);
                if (landing >= 0) landings[landing].Set(fraction,leafWidth);
            }
            int panel = Shift?.Scare.FalseFloor ?? -1;
            int number = panel >= 0 ? panel : motion.DisplayFloor;
            int direction = motion.Direction;
            if (previousIndicator == number && previousDirection == direction) return;
            indicator.GetPropertyBlock(block);
            block.SetFloat(Number,number);
            block.SetFloat(Direction,direction);
            block.SetFloat(Glow,1f);
            indicator.SetPropertyBlock(block);
            previousIndicator = number;
            previousDirection = direction;
        }

        // The chosen button stays lit and pressed until the lift arrives.
        void Panel(int hot, bool atOnce = false)
        {
            int panel = Shift?.Scare.FalseFloor ?? -1;
            int selected = AtStop || panel >= 0 ? -1 : motion.Target;
            for (int i = 0; i < faces.Length; i++)
            {
                float target = i <= panel || selected == i || i == 2 && spider?.Press == true ? 1f : hot == i ? Hover : 0f;
                if (!atOnce && Mathf.Approximately(glow[i], target)) continue;
                glow[i] = atOnce ? target : Mathf.MoveTowards(glow[i], target, Time.deltaTime * (target > glow[i] ? 9f : 3.5f));
                faces[i].GetPropertyBlock(block);
                block.SetFloat(Glow, glow[i]);
                faces[i].SetPropertyBlock(block);
                var place = faces[i].transform.localPosition;
                place.z = PressDepth * Mathf.InverseLerp(Hover, 1f, glow[i]);
                faces[i].transform.localPosition = place;
            }
        }
        const float Hover = .32f, PressDepth = .0075f;
    }
}
