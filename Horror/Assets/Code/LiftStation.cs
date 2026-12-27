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
        [SerializeField] DoorPair doors;
        [SerializeField] MeshRenderer indicator;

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
        Vector3 initialPosition;
        Quaternion initialRotation;
        Vector3 previousMouse;
        float yaw, pitch;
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
            motion = new LiftMotion(keys.Length, floorHeight, doorSeconds, speed);
            initialPosition = cabin.localPosition;
            initialRotation = eyes.transform.localRotation;
            block = new MaterialPropertyBlock();
            ApplyPose();
            Panel(-1);
        }

        public bool Ready()
        {
            if (!cabin || !eyes || !indicator || !doors.left || !doors.right ||
                keys == null || faces == null || landings == null ||
                keys.Length != 5 || faces.Length != keys.Length || landings.Length != keys.Length)
                return false;
            for (int i = 0; i < keys.Length; i++)
                if (!keys[i] || !faces[i] || !landings[i].left || !landings[i].right)
                    return false;
            return true;
        }

        void Update()
        {
            Look();
            int hot = -1;
            if (motion.State == LiftMotion.Phase.Open && !Input.GetMouseButton(1))
            {
                Ray ray = eyes.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 5f))
                    hot = System.Array.IndexOf(keys, hit.collider);
                if (hot >= 0 && Input.GetMouseButtonDown(0)) motion.Select(hot);
                for (int i = 0; i < keys.Length; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + i)) ||
                        Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + i)))
                        motion.Select(i);
            }

            if (motion.State != LiftMotion.Phase.Open)
            {
                motion.Tick(Time.deltaTime);
                ApplyPose();
                hot = -1;
            }
            Panel(hot);
        }

        void Look()
        {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetMouseButtonDown(2))
                yaw = pitch = 0f;
            Vector3 mouse = Input.mousePosition;
            if (Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1))
            {
                Vector3 change = mouse - previousMouse;
                yaw = Mathf.Clamp(yaw + 165f * change.x / Screen.width, -130f, 130f);
                pitch = Mathf.Clamp(pitch - 105f * change.y / Screen.height, -62f, 60f);
            }
            previousMouse = mouse;
            eyes.transform.localRotation = Quaternion.Euler(0, yaw, 0) * initialRotation *
                Quaternion.Euler(pitch, 0, 0);
        }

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
            int selected = motion.State == LiftMotion.Phase.Open ? -1 : motion.Target;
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
