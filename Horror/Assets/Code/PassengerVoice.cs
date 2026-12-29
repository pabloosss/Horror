#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
#define WINDOWS_SPEECH
#endif
using UnityEngine;
#if WINDOWS_SPEECH
using System.Threading.Tasks;
#endif

namespace Winda
{
    // Attach to the human only. Steps and the mirror have separate clocks.
    sealed class PassengerVoice
    {
        static readonly string Greeting = PassengerLines.Request(4, 0, false);
        readonly AudioSource source;
        readonly AudioClip greeting;
        readonly bool marian;
#if WINDOWS_SPEECH
        readonly bool female;
        readonly string speaker;
        Task<(PolishSpeech wave, string error)> pending;
        string prepared;
        bool play, warned, spoke;
        AudioClip clip; // Only the runtime speech buffer is ours to destroy.
#endif

        public PassengerVoice(Transform head, bool female = false, bool marian = false)
        {
            this.marian = marian;
            if (!female && !marian) greeting = Resources.Load<AudioClip>("Audio/biz_01");
#if WINDOWS_SPEECH
            this.female = female;
            speaker = female ? "Helena" : marian ? "Marian" : "Biznesmen";
#else
            if (!greeting && !marian) return;
            string speaker = marian ? "Marian" : "Biznesmen";
#endif
            source = new GameObject(speaker + " — głos").AddComponent<AudioSource>();
            source.transform.SetParent(head, false);
            source.playOnAwake = false;
            source.spatialBlend = .64f;
            source.minDistance = 1.65f;
            source.maxDistance = 7f;
            source.dopplerLevel = 0f;
            source.priority = 48;
            source.volume = .88f;
        }

        AudioClip Recording(string line)
        {
            if (line == null) return null;
            if (!marian) return line == Greeting ? greeting : null;
            string path = PassengerLines.MarianClip(line);
            return path == null ? null : Resources.Load<AudioClip>(path);
        }

        public void Tick(BusinessCue cue, NightShift shift)
        {
            if (!cue.Active || shift == null) { Stop(); return; }
            var line = cue.TakeLine(shift);
            var recording = Recording(line);
            if (recording)
            {
                Stop();
                source.pitch = 1f;
                source.clip = recording;
                source.Play();
                if (shift.Speaking) shift.HoldRequest(recording.length);
                return;
            }
#if WINDOWS_SPEECH
            if (cue.State == BusinessCue.Phase.Boarding && prepared == null)
            {
                var request = shift.Request(false);
                if (Recording(request)) prepared = request;
                else Prepare(request);
            }
            Speak(line, shift.Speaking || shift.WaitingReminder || shift.SayingThanks);
#endif
        }

#if WINDOWS_SPEECH
        void Prepare(string text)
        {
            prepared = text;
            pending = Task.Run<(PolishSpeech, string)>(() =>
            {
                try { return (PolishSpeech.Render(text, female), null); }
                catch (System.Exception error) { return (null, error.Message); }
            });
        }

        public void Tick(HelenaCue cue, NightShift shift)
        {
            if (shift == null || cue == null || (cue.State != HelenaCue.Phase.Boarding &&
                cue.State != HelenaCue.Phase.Riding && cue.State != HelenaCue.Phase.Exiting))
            {
                Stop();
                return;
            }
            if (cue.State == HelenaCue.Phase.Boarding && pending == null)
                Prepare(shift.Request(false));

            bool ask = cue.State == HelenaCue.Phase.Riding && shift.Requesting;
            bool thanks = cue.State == HelenaCue.Phase.Exiting && shift.SayingThanks;
            string line = null;
            if (!spoke && ask) line = shift.Request(shift.WrongStop);
            if (!spoke && thanks) line = shift.Thanks;
            spoke = ask || thanks; // Doors closing reset the latch for the next stop.
            Speak(line, shift.Speaking || thanks);
        }

        void Speak(string line, bool canStart)
        {
            if (line != null)
            {
                if (line != prepared || pending == null) Prepare(line);
                play = true;
            }
            if (clip && !source.isPlaying && !AudioListener.pause) ClearClip();
            if (!play) return;
            // A fast operator can answer before Windows finishes. Let a line
            // already playing finish but never start it at the next stop.
            if (!canStart) { ForgetPending(); return; }
            if (!pending.IsCompleted || AudioListener.pause) return;
            var ready = pending.Result;
            ForgetPending();
            if (ready.wave == null)
            {
                if (!warned) Debug.LogWarning(speaker + " korzysta z napisów. " + ready.error);
                warned = true;
                return;
            }
            var wave = ready.wave;
            ClearClip();
            clip = AudioClip.Create(speaker + " — kwestia", wave.Samples.Length / wave.Channels,
                wave.Channels, wave.Rate, false);
            clip.SetData(wave.Samples, 0);
            source.pitch = female ? 1f : marian ? (wave.Male ? .93f : .83f) : (wave.Male ? .98f : .86f);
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

        void ForgetPending()
        {
            // A late worker result must never reach the next passenger or test.
            pending = null;
            prepared = null;
            play = false;
        }

#else
        public void Tick(HelenaCue cue, NightShift shift) { }
#endif

        public void Stop()
        {
#if WINDOWS_SPEECH
            spoke = false;
            ForgetPending();
            if (clip) ClearClip();
#endif
            if (source && source.clip)
            {
                source.Stop();
                source.clip = null;
            }
        }
    }
}
