using UnityEngine;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System.Threading.Tasks;
#endif

namespace Winda
{
    // Attach to the human only. Steps and the mirror have separate clocks.
    sealed class PassengerVoice
    {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        readonly AudioSource source;
        Task<(PolishSpeech wave, string error)> pending;
        string prepared;
        bool play, warned;
        AudioClip clip;

        public PassengerVoice(Transform head)
        {
            source = new GameObject("Biznesmen — głos").AddComponent<AudioSource>();
            source.transform.SetParent(head, false);
            source.playOnAwake = false;
            source.spatialBlend = .64f;
            source.minDistance = 1.65f;
            source.maxDistance = 7f;
            source.dopplerLevel = 0f;
            source.priority = 48;
            source.volume = .88f;
        }

        void Prepare(string text)
        {
            prepared = text;
            pending = Task.Run<(PolishSpeech, string)>(() =>
            {
                try { return (PolishSpeech.Render(text), null); }
                catch (System.Exception error) { return (null, error.Message); }
            });
        }

        public void Tick(BusinessCue cue, NightShift shift, TestEvent test)
        {
            if (shift == null && !TestPlan.SpokenRide(test)) return;
            // Prepare the first request while walking. Speak on exactly the
            // same frame as the subtitle if the system has finished by then.
            if (cue.State == BusinessCue.Phase.Boarding && pending == null)
                Prepare(PassengerLines.Request(cue.Destination, shift?.Line ?? 0, false));
            string line = cue.TakeLine(shift, test);
            if (line != null)
            {
                if (line != prepared) Prepare(line);
                play = true;
            }
            if (clip && !source.isPlaying && !AudioListener.pause) ClearClip();
            if (!play || pending == null || !pending.IsCompleted) return;
            var ready = pending.Result;
            pending = null;
            play = false;
            prepared = null;
            if (ready.wave == null)
            {
                if (!warned) Debug.LogWarning("Biznesmen korzysta z napisów. " + ready.error);
                warned = true;
                return;
            }
            var wave = ready.wave;
            ClearClip();
            clip = AudioClip.Create("Kwestia biznesmena", wave.Samples.Length / wave.Channels,
                wave.Channels, wave.Rate, false);
            clip.SetData(wave.Samples, 0);
            source.pitch = wave.Male ? .98f : .86f;
            source.clip = clip;
            source.Play();
        }

        void ClearClip()
        {
            if (source)
            {
                source.Stop();
                source.clip = null;
            }
            if (clip) Object.Destroy(clip);
            clip = null;
        }

        public void Stop()
        {
            // A late worker result must never reach the next passenger or test.
            pending = null;
            prepared = null;
            play = false;
            ClearClip();
        }
#else
        public PassengerVoice(Transform head) { }
        // Subtitles still trigger the encounter when speech isn't available.
        public void Tick(BusinessCue cue, NightShift shift, TestEvent test) => cue.TakeLine(shift, test);
        public void Stop() { }
#endif
    }
}
