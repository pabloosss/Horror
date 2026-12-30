using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // Either a permanent pair with independent poses, or a visual-only
    // alternate rig following the passenger during a light failure.
    [DefaultExecutionOrder(180), DisallowMultipleComponent]
    public sealed class MirrorActor : MonoBehaviour
    {
        [SerializeField] Transform inCabin;
        [SerializeField] Transform inMirror;
        [Tooltip("Pokaż drugi model tylko podczas migotania. Oba modele muszą mieć zgodny szkielet.")]
        [SerializeField] bool flickerOnly;
        [SerializeField] GuestId passenger;

        LiftStation station;
        CabinMirror mirror;
        Transform neck, head, eyes, axis;
        readonly List<(Transform source, Transform target)> joints = new List<(Transform, Transform)>();
        bool showing;

        internal bool SupportsFlicker(GuestId id) => flickerOnly && passenger == id &&
            isActiveAndEnabled && station && mirror && inCabin.gameObject.activeInHierarchy;

        void Awake()
        {
            if (!inCabin || !inMirror || inCabin == inMirror ||
                inCabin.parent != transform || inMirror.parent != transform)
            {
                Debug.LogError("Podepnij dwa osobne modele będące dziećmi pasażera.", this);
                enabled = false;
                return;
            }
            SetVisualLayer(inMirror, CabinMirror.ReflectionOnly);
            if (!flickerOnly)
            {
                SetVisualLayer(inCabin, CabinMirror.CabinOnly);
                return;
            }

            SetVisualLayer(inCabin, 0);
            inMirror.gameObject.SetActive(false);
            station = GetComponentInParent<LiftStation>();
            mirror = station ? station.GetComponentInChildren<CabinMirror>() : null;
            foreach (var behaviour in inMirror.GetComponentsInChildren<Behaviour>(true))
                behaviour.enabled = false;
            foreach (var collider in inMirror.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var renderer in inMirror.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;

            // Pair matching rigs once. The second model is visual only, with
            // no extra controller, footfalls or dialogue.
            var source = new Dictionary<string, Transform>();
            foreach (var t in inCabin.GetComponentsInChildren<Transform>(true))
                if (t != inCabin) source[t.name] = t;
            foreach (var t in inMirror.GetComponentsInChildren<Transform>(true))
            {
                if (t == inMirror || !source.TryGetValue(t.name, out var from)) continue;
                joints.Add((from, t));
                if (t.name == "Neck") neck = t;
                if (t.name == "Head") head = t;
                if (t.name == "EyeCentre") eyes = t;
                if (t.name == "EyeAxis") axis = t;
            }
            if (!station || !mirror || !neck || !head || !eyes || !axis)
            {
                Debug.LogError("Sprawdź windę, lustro i wspólne kości Neck, Head, EyeCentre oraz EyeAxis.", this);
                enabled = false;
            }
        }

        void LateUpdate()
        {
            if (!flickerOnly) return;
            var shift = station.Shift;
            bool visible = station.isActiveAndEnabled && PerformanceHUD.MirrorEnabled &&
                shift != null && shift.Flicker.Visible && SupportsFlicker(shift.Passenger.Id);
            if (!visible) { Restore(); return; }
            if (!showing)
            {
                showing = true;
                SetVisualLayer(inCabin, CabinMirror.CabinOnly);
                inMirror.gameObject.SetActive(true);
            }
            inMirror.SetPositionAndRotation(inCabin.position, inCabin.rotation);
            foreach (var pair in joints)
                pair.target.SetLocalPositionAndRotation(pair.source.localPosition, pair.source.localRotation);
            if (shift.Flicker.Staring) FaceViewer(neck, head, eyes, axis, mirror.VirtualEye);
        }

        void OnDisable() => Restore();

        void Restore()
        {
            if (!showing) return;
            showing = false;
            if (inCabin) SetVisualLayer(inCabin, 0);
            if (inMirror) inMirror.gameObject.SetActive(false);
        }

        internal static void FaceViewer(Transform neck, Transform head, Transform eyes,
                                        Transform axis, Vector3 virtualEye)
        {
            Quaternion Aim() => Quaternion.FromToRotation(axis.position - eyes.position,
                                                           virtualEye - eyes.position);
            neck.rotation = Quaternion.Slerp(Quaternion.identity, Aim(), .42f) * neck.rotation;
            head.rotation = Aim() * head.rotation;
            // The eyes moved around the head pivot. Correct the residual angle.
            head.rotation = Aim() * head.rotation;
        }

        public static void SetVisualLayer(Transform visual, int layer)
        {
            foreach (Renderer part in visual.GetComponentsInChildren<Renderer>(true))
                part.gameObject.layer = layer;
        }
    }
}
