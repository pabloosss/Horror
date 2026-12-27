using UnityEngine;

namespace Winda
{
    // Actor and camera are siblings in cabin space. Both meshes use the same feet origin.
    public sealed class OperatorAvatar : MonoBehaviour
    {
        [SerializeField] TextAsset bodyMesh;
        [SerializeField] TextAsset headMesh;
        [SerializeField] Material uniform;

        // Measured landmarks in the unrotated meshes, in metres. The face points down -Z.
        public static readonly Vector3 Neck = new Vector3(0f, 1.453f, 0f);
        public static readonly Vector3 Eyes = new Vector3(0f, 1.55f, -.11f);

        Transform body, head;

        public bool Ready() => bodyMesh && headMesh && uniform && uniform.mainTexture;

        void Awake()
        {
            if (!Ready())
            {
                Debug.LogError("Sprawdź model i materiał operatora windy.", this);
                enabled = false;
                return;
            }
            body = PorterModel.CreatePart(transform, 0, uniform, bodyMesh, "Mundur");
            // Only the mirror may render our head. The player's lens starts between the eyes.
            head = PorterModel.CreatePart(transform, CabinMirror.ReflectionOnly, uniform, headMesh, "Głowa");
        }

        void OnEnable() => SetVisible(true);
        void OnDisable() => SetVisible(false);

        void SetVisible(bool visible)
        {
            if (body) body.gameObject.SetActive(visible);
            if (head) head.gameObject.SetActive(visible);
        }

        public static void Solve(Quaternion aim, out Quaternion shoulders, out Quaternion face,
                                 out Vector3 eyeFromFeet)
        {
            Vector3 look = aim * Vector3.forward;
            float yaw = Mathf.Atan2(look.x, look.z);
            float pitch = Mathf.Asin(Mathf.Clamp(-look.y, -1f, 1f)) * Mathf.Rad2Deg;
            // Keep the neck within a natural range, including the wrap at +/-180 degrees.
            float heading = yaw * Mathf.Rad2Deg + 180f;
            shoulders = Quaternion.Euler(0f, heading - 32f * Mathf.Sin(yaw), 0f);
            face = Quaternion.Euler(-Mathf.Clamp(pitch, -24f, 24f), heading, 0f);
            eyeFromFeet = Neck + face * (Eyes - Neck);
        }

        public Vector3 AlignView(Vector3 position, Quaternion aim)
        {
            if (!head || !isActiveAndEnabled) return position;
            Solve(aim, out var shoulders, out var face, out var eyeFromFeet);
            position.y = eyeFromFeet.y;
            transform.localPosition = position - eyeFromFeet;
            transform.localRotation = shoulders;
            Quaternion relative = Quaternion.Inverse(shoulders) * face;
            head.localRotation = relative;
            head.localPosition = Neck - relative * Neck;
            return position;
        }
    }
}
