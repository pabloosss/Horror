using System;

namespace UnityEngine
{
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public enum AudioDataLoadState { Unloaded, Loading, Loaded, Failed }
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }

    public class AudioClip : Object
    {
        float[] data;
        public AudioClipLoadType loadType;
        public int samples, channels = 1, frequency = 44100;
        public float length => (float)samples / frequency;
        public AudioDataLoadState loadState => AudioDataLoadState.Loaded;
        public bool LoadAudioData() => true;
        public static AudioClip Create(string name, int samples, int channels, int frequency, bool stream)
        {
            if (samples <= 0 || channels <= 0 || frequency <= 0) throw new ArgumentException("Pusty dźwięk " + name + ".");
            return new AudioClip { name = name, samples = samples, channels = channels, frequency = frequency };
        }
        public bool SetData(float[] values, int offset)
        {
            data = (float[])values.Clone();
            return true;
        }
        public bool GetData(float[] values, int offset)
        {
            for (int i = 0; i < values.Length; ++i) values[i] = data != null && offset + i < data.Length ? data[offset + i] : 0f;
            return true;
        }
    }

    public class AudioSource : Behaviour
    {
        // Tests listen here: one-shot sounds and lines that start.
        public static Action<AudioSource, AudioClip, float> played = (source, clip, volume) => { };
        public bool playOnAwake = true, loop, ignoreListenerPause, spatialize, bypassReverbZones, mute;
        public float spatialBlend, minDistance = 1f, maxDistance = 500f, dopplerLevel = 1f, volume = 1f, pitch = 1f, spread, panStereo, reverbZoneMix = 1f;
        public int priority = 128, timeSamples;
        public AudioRolloffMode rolloffMode;
        public AudioClip clip;
        public bool isPlaying { get; private set; }
        public float time { get => clip ? (float)timeSamples / clip.frequency : 0f; set => timeSamples = clip ? (int)(value * clip.frequency) : 0; }
        public void Play()
        {
            if (!clip) return;
            isPlaying = true;
            timeSamples = 0;
            played(this, clip, volume);
        }
        public void PlayDelayed(float seconds) => Play();
        public void Pause() => isPlaying = false;
        public void UnPause() => isPlaying = clip;
        public void Stop()
        {
            isPlaying = false;
            timeSamples = 0;
        }
        public void PlayOneShot(AudioClip sound, float scale = 1f)
        {
            if (!sound) throw new ArgumentNullException(nameof(sound));
            played(this, sound, volume * scale);
        }
        internal void Advance(float seconds)
        {
            if (!isPlaying || !clip || AudioListener.pause && !ignoreListenerPause) return;
            timeSamples += (int)(clip.frequency * pitch * seconds);
            if (timeSamples < clip.samples) return;
            if (loop) timeSamples %= clip.samples;
            else Stop();
        }
    }

    public class AudioListener : Behaviour
    {
        public static bool pause;
        public static float volume = 1f;
    }

    public static class AudioSettings { public static int outputSampleRate = 48000; }

    public class AudioLowPassFilter : Behaviour { public float cutoffFrequency = 5000f, lowpassResonanceQ = 1f; }
    public class AudioHighPassFilter : Behaviour { public float cutoffFrequency = 5000f, highpassResonanceQ = 1f; }
    public class AudioEchoFilter : Behaviour { public float delay = 500f, decayRatio = .5f, dryMix = 1f, wetMix = 1f; }
    public class AudioDistortionFilter : Behaviour { public float distortionLevel = .5f; }
    public class AudioReverbFilter : Behaviour
    {
        public AudioReverbPreset reverbPreset = AudioReverbPreset.User;
        public float dryLevel, room, roomHF, roomLF, decayTime = 1f, decayHFRatio = .5f, reflectionsLevel = -10000f, reflectionsDelay, reverbLevel,
            reverbDelay = .04f, hfReference = 5000f, lfReference = 250f, diffusion = 100f, density = 100f;
    }
    public enum AudioReverbPreset
    {
        Off, Generic, PaddedCell, Room, Bathroom, Livingroom, Stoneroom, Auditorium, Concerthall, Cave, Arena, Hangar, CarpetedHallway, Hallway,
        StoneCorridor, Alley, Forest, City, Mountains, Quarry, Plain, ParkingLot, SewerPipe, Underwater, Drugged, Dizzy, Psychotic, User
    }
}
