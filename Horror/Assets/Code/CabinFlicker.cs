using UnityEngine;

namespace Winda
{
    // Both cameras see the same fixture. Never dim a passenger's flash,
    // the landing lights or a shared material used outside the cabin.
    sealed class CabinFlicker
    {
        static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        static readonly int Tint = Shader.PropertyToID("_Color");
        // Light of the cabin walls comes from textures, see Korytarze/Shadery/Wypiek.cginc.
        static readonly int Dim = Shader.PropertyToID("_CabinDim");
        readonly Light lamp;
        readonly MeshRenderer cover;
        readonly MaterialPropertyBlock original = new MaterialPropertyBlock();
        readonly MaterialPropertyBlock dimmed = new MaterialPropertyBlock();
        readonly AudioSource sound;
        readonly AudioClip arc;
        Color emission, diffuse;
        float intensity, level = 1f;
        internal AudioClip Arc => arc;
        // Light of the lamp, 1 when it burns steadily.
        internal float Level => level;

        public CabinFlicker(Transform cabin)
        {
            Shader.SetGlobalFloat(Dim, 0f);
            lamp = cabin.Find("Wnętrze/Światło")?.GetComponent<Light>();
            cover = cabin.Find("Wnętrze/Plafon")?.GetComponent<MeshRenderer>();
            if (!lamp || !cover || !cover.sharedMaterial)
                Debug.LogWarning("Sprawdź światło i plafon we wnętrzu kabiny.", cabin);
            if (!lamp) return;
            arc = FirstArc(Resources.Load<AudioClip>("Audio/electric"));
            if (!arc)
            {
                Debug.LogWarning("Brak dźwięku zwarcia. Sprawdź Audio/electric.", cabin);
                return;
            }
            sound = lamp.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = .9f;
            sound.minDistance = 1.35f;
            sound.maxDistance = 5f;
            sound.dopplerLevel = 0f;
        }

        // The recording contains several discharges. End the first one in
        // the quiet gap before 0.20 s so the ride controls the rhythm.
        static AudioClip FirstArc(AudioClip recording)
        {
            if (!recording) return null;
            int frames = Mathf.Min(recording.samples, Mathf.RoundToInt(.19f * recording.frequency));
            int channels = recording.channels;
            var data = new float[frames * channels];
            if (!recording.GetData(data, 0)) return null;
            int fade = Mathf.Max(1, frames / 6);
            for (int i = 0; i < fade; ++i)
                for (int c = 0; c < channels; ++c)
                    data[(frames - 1 - i) * channels + c] *= (float)i / fade;
            var clip = AudioClip.Create("Zwarcie plafonu", frames, channels, recording.frequency, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Apply(float brightness, bool playClick)
        {
            if (playClick && sound) sound.PlayOneShot(arc, .45f);
            brightness = Mathf.Clamp01(brightness);
            if (GameSettings.CalmFlicker) brightness = Mathf.Lerp(1f, brightness, .45f);
            if (brightness == level) return;
            Shader.SetGlobalFloat(Dim, .95f * (1f - Mathf.Pow(brightness, 1.6f)));
            if (level == 1f)
            {
                if (lamp) intensity = lamp.intensity;
                if (cover && cover.sharedMaterial)
                {
                    cover.GetPropertyBlock(original);
                    cover.GetPropertyBlock(dimmed);
                    emission = original.HasColor(Glow) ? original.GetColor(Glow) : cover.sharedMaterial.GetColor(Glow);
                    diffuse = original.HasColor(Tint) ? original.GetColor(Tint) : cover.sharedMaterial.GetColor(Tint);
                }
            }
            level = brightness;
            if (lamp) lamp.intensity = intensity * level;
            if (!cover || !cover.sharedMaterial) return;
            if (level == 1f) cover.SetPropertyBlock(original.isEmpty ? null : original);
            else
            {
                dimmed.SetColor(Glow, emission * level);
                dimmed.SetColor(Tint, diffuse * level);
                cover.SetPropertyBlock(dimmed);
            }
        }

        public void Reset()
        {
            Apply(1f, false);
            if (sound) sound.Stop();
        }

        public void Dispose()
        {
            Reset();
            if (sound) Object.Destroy(sound);
            if (arc) Object.Destroy(arc);
        }
    }
}
