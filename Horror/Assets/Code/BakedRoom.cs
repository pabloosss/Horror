using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // Hands the light computed in Blender to every surface of one room.
    // It also runs in the editor, so the hotel looks the same before Play.
    [ExecuteAlways]
    public sealed class BakedRoom : MonoBehaviour
    {
        [Header("Światło policzone w Blenderze")]
        [SerializeField] Texture2D lamps;
        [SerializeField] Texture2D rest;
        [SerializeField] Texture2D lampReflection;
        [SerializeField] Texture2D restReflection;
        [Tooltip("Najjaśniejsze miejsca czterech map. Wartości zapisuje eksport.py.")]
        [SerializeField] Vector4 range = Vector4.one;

        [Header("Odbicia w błyszczących rzeczach")]
        [SerializeField] Vector3 probe;
        [SerializeField] Vector3 boxMin, boxMax;

        [Header("Wygląd")]
        [SerializeField, Range(.5f, 4f)] float exposure = 1.7f;
        [SerializeField] bool inCabin;

        static readonly int LampMap = Shader.PropertyToID("_LampMap"), RestMap = Shader.PropertyToID("_RestMap"),
            LampReflection = Shader.PropertyToID("_LampReflection"), RestReflection = Shader.PropertyToID("_RestReflection"),
            RangeId = Shader.PropertyToID("_Range"), Power = Shader.PropertyToID("_Power"), Probe = Shader.PropertyToID("_Probe"),
            BoxMin = Shader.PropertyToID("_BoxMin"), BoxMax = Shader.PropertyToID("_BoxMax"), Anchor = Shader.PropertyToID("_Anchor"),
            Exposure = Shader.PropertyToID("_Exposure"), InCabin = Shader.PropertyToID("_InCabin"),
            FlashPlace = Shader.PropertyToID("_FlashPlace"), FlashLight = Shader.PropertyToID("_FlashLight");
        // Brings the flash to the scale of the baked light.
        const float FlashPower = 4.5f;
        // Lamps, other light, where the darkness starts and how sharp its edge is.
        static readonly Vector4 Lit = new Vector4(1f, 1f, 1000f, 1f);

        MeshRenderer[] surfaces;
        MaterialPropertyBlock block;
        Vector4 power = Lit;
        bool visible = true;

        void OnEnable() => Refresh();

        void OnValidate()
        {
            if (isActiveAndEnabled) Refresh();
        }

        public void Refresh()
        {
            if (block == null) block = new MaterialPropertyBlock();
            var found = new List<MeshRenderer>();
            foreach (var surface in GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = surface.sharedMaterial;
                if (!material || !material.shader || !material.shader.name.StartsWith("Hotel/")) continue;
                found.Add(surface);
                // Buttons and paintings keep their own values in the same block.
                surface.GetPropertyBlock(block);
                block.SetTexture(LampMap, Or(lamps));
                block.SetTexture(RestMap, Or(rest));
                block.SetTexture(LampReflection, Or(lampReflection));
                block.SetTexture(RestReflection, Or(restReflection));
                block.SetVector(RangeId, range);
                block.SetVector(Power, power);
                block.SetVector(Probe, probe);
                block.SetVector(BoxMin, boxMin);
                block.SetVector(BoxMax, boxMax);
                block.SetVector(Anchor, transform.InverseTransformPoint(surface.transform.position));
                block.SetFloat(Exposure, exposure);
                block.SetFloat(InCabin, inCabin ? 1f : 0f);
                surface.SetPropertyBlock(block);
            }
            surfaces = found.ToArray();
        }

        static Texture Or(Texture2D map) => map ? map : Texture2D.blackTexture;

        // Everything further from the lift than `edge` loses the light of its lamps.
        public void SetLamps(float level, float edge = 1000f, float width = 1f)
        {
            var value = new Vector4(level, 1f, edge, 1f / Mathf.Max(.01f, width));
            if (value == power) return;
            if (surfaces == null) Refresh();
            power = value;
            foreach (var surface in surfaces)
            {
                if (!surface) continue;
                surface.GetPropertyBlock(block);
                block.SetVector(Power, power);
                surface.SetPropertyBlock(block);
            }
        }

        // Baked walls cannot see lights of the scene. Marian's flash is passed to them here, null puts it out.
        internal static void Flash(Light lamp)
        {
            bool on = lamp && lamp.isActiveAndEnabled && lamp.intensity > 0f;
            Vector4 place = on ? lamp.transform.position : Vector3.zero;
            place.w = on ? 1f / (lamp.range * lamp.range) : 1f;
            Shader.SetGlobalVector(FlashPlace, place);
            Shader.SetGlobalVector(FlashLight, on ? (Vector4)(lamp.color.linear * (FlashPower * lamp.intensity)) : Vector4.zero);
        }

        public float LampsAt(float z) => power.x * Mathf.Clamp01((power.z - z) * power.w + .5f);

        // Closed doors hide the whole landing. There is no need to draw it.
        public void Show(bool value)
        {
            if (visible == value) return;
            if (surfaces == null) Refresh();
            visible = value;
            foreach (var surface in surfaces)
                if (surface) surface.enabled = value;
        }

        public bool Ready() => lamps && lampReflection && range.x > 0f && boxMax.x > boxMin.x && boxMax.z > boxMin.z;
    }
}
