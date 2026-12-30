using UnityEngine;

namespace Winda
{
    // One landing: lamps that can go out, paintings that can change
    // and the way from its far end to the door of the lift.
    [RequireComponent(typeof(BakedRoom))]
    public sealed class Corridor : MonoBehaviour
    {
        [System.Serializable]
        public struct Painting
        {
            [Tooltip("Obraca się wokół haczyka.")] public Transform frame;
            public MeshRenderer canvas;
            [Tooltip("Widać go tylko w lustrze.")] public bool inMirror;
        }

        [SerializeField] Painting[] paintings;
        [Tooltip("Światła, które padają na pasażerów.")]
        [SerializeField] Light[] lights;
        [Tooltip("X: od którego metra jest ciemno, gdy zgasną kolejne lampy. Y: szerokość cienia.")]
        [SerializeField] Vector2[] outage;
        [Tooltip("Miejsca gościa z próby 29, od końca korytarza do drzwi.")]
        [SerializeField] Vector2[] path;

        static readonly int Frame = Shader.PropertyToID("_Frame"), Next = Shader.PropertyToID("_Next"), Alive = Shader.PropertyToID("_Alive");
        BakedRoom found;
        MaterialPropertyBlock block;
        Quaternion[] hung;
        float[] intensity;
        bool[] lit;

        // LiftStation may ask before Awake of this component.
        BakedRoom Room => found ? found : found = GetComponent<BakedRoom>();
        public int Paintings => paintings?.Length ?? 0;
        public int Lamps => outage?.Length ?? 0;
        public int Places => path?.Length ?? 0;
        public bool InMirror(int painting) => paintings[painting].inMirror;
        public Vector3 PaintingPosition(int painting) => paintings[painting].frame.position;
        public Vector3 Place(int i) => transform.TransformPoint(new Vector3(path[i].x, 0f, path[i].y));
        // The lamp that has just gone out, a little above the eyes of the operator.
        public Vector3 LampPosition(int i) => transform.TransformPoint(new Vector3(0f, 2.1f, Mathf.Max(2f, outage[i].x + .5f * outage[i].y)));

        void Awake()
        {
            block = new MaterialPropertyBlock();
            hung = new Quaternion[Paintings];
            for (int i = 0; i < hung.Length; ++i) hung[i] = paintings[i].frame.localRotation;
            intensity = new float[lights?.Length ?? 0];
            for (int i = 0; i < intensity.Length; ++i) intensity[i] = lights[i].intensity;
        }

        public void Show(bool visible)
        {
            Room.Show(visible);
            // Preserve intentionally disabled lights, even before our Awake.
            if (lit == null)
            {
                lit = new bool[lights?.Length ?? 0];
                for (int i = 0; i < lit.Length; ++i) lit[i] = lights[i] && lights[i].enabled;
            }
            for (int i = 0; i < lit.Length; ++i)
                if (lit[i] && lights[i]) lights[i].enabled = visible;
        }

        // Lamps standing further than this place.
        public int LampsBehind(int place)
        {
            int count = 0;
            while (count < Lamps && outage[count].x > path[place].y - .3f) ++count;
            return count;
        }

        // `dark` lamps are out, counted from the far end. The others burn at `level`.
        public void SetLamps(int dark, float level = 1f)
        {
            if (dark <= 0 || Lamps == 0) Room.SetLamps(level);
            else
            {
                var edge = outage[Mathf.Min(dark, Lamps) - 1];
                Room.SetLamps(level, edge.x, edge.y);
            }
            for (int i = 0; i < intensity.Length; ++i)
                if (lights[i]) lights[i].intensity = intensity[i] * Room.LampsAt(lights[i].transform.localPosition.z);
        }

        public void Pose(int painting, float frame, float next, float alive, float swing)
        {
            var item = paintings[painting];
            if (!item.canvas || !item.frame) return;
            item.canvas.GetPropertyBlock(block);
            block.SetFloat(Frame, frame);
            block.SetFloat(Next, next);
            block.SetFloat(Alive, alive);
            item.canvas.SetPropertyBlock(block);
            item.frame.localRotation = hung[painting] * Quaternion.Euler(0f, 0f, swing);
        }

        public void Calm()
        {
            SetLamps(0);
            for (int i = 0; i < Paintings; ++i) Pose(i, 0f, 0f, 0f, 0f);
        }

        public bool Ready()
        {
            if (!TryGetComponent<BakedRoom>(out var baked) || !baked.Ready() || Lamps == 0 || Places != DarkHall.Places) return false;
            foreach (var painting in paintings)
                if (!painting.frame || !painting.canvas) return false;
            foreach (var lamp in lights)
                if (!lamp) return false;
            return true;
        }
    }
}
