using UnityEngine;

namespace Winda
{
    // Optional for future passengers. Parent movement is shared, but each child
    // can have its own Animator, look target or pose. No second room or physics.
    [DisallowMultipleComponent]
    public sealed class MirrorActor : MonoBehaviour
    {
        [SerializeField] Transform inCabin;
        [SerializeField] Transform inMirror;

        void Awake()
        {
            if (!inCabin || !inMirror || inCabin == inMirror ||
                inCabin.parent != transform || inMirror.parent != transform)
            {
                Debug.LogError("Podepnij dwa osobne modele będące dziećmi pasażera.", this);
                return;
            }
            SetVisualLayer(inCabin, CabinMirror.CabinOnly);
            SetVisualLayer(inMirror, CabinMirror.ReflectionOnly);
        }

        static void SetVisualLayer(Transform visual, int layer)
        {
            foreach (Renderer part in visual.GetComponentsInChildren<Renderer>(true))
                part.gameObject.layer = layer;
        }
    }
}
