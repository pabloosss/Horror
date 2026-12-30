using UnityEngine;

namespace Winda
{
    // Brightness from the options. The default value leaves the camera untouched.
    [RequireComponent(typeof(Camera))]
    public sealed class ScreenBrightness : MonoBehaviour
    {
        static readonly int Gamma = Shader.PropertyToID("_Gamma");
        Material material;
        float value = 1f;

        internal static void Set(Camera eyes, float brightness)
        {
            if (!eyes) return;
            bool plain = Mathf.Abs(brightness - 1f) < .01f;
            if (!eyes.TryGetComponent<ScreenBrightness>(out var screen))
            {
                if (plain) return;
                var shader = Resources.Load<Shader>("Menu/Jasnosc");
                if (!shader)
                {
                    Debug.LogWarning("Brak shadera Resources/Menu/Jasnosc. Suwak jasności nie zadziała.");
                    return;
                }
                screen = eyes.gameObject.AddComponent<ScreenBrightness>();
                screen.material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            screen.value = brightness;
            screen.enabled = !plain;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!material)
            {
                Graphics.Blit(source, destination);
                return;
            }
            material.SetFloat(Gamma, 1f / value);
            Graphics.Blit(source, destination, material);
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }
}
