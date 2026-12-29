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
        readonly bool female, marian;
        readonly string speaker;
        Task<(PolishSpeech wave, string error)> pending;
        string prepared;
        bool play, warned, spoke;
        AudioClip clip;

        public PassengerVoice(Transform head, bool female = false, bool marian = false)
        {
            this.female = female;
            this.marian = marian;
            speaker = female ? "Helena" : marian ? "Marian" : "Biznesmen";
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

        void Prepare(string text)
        {
            prepared = text;
            pending = Task.Run<(PolishSpeech, string)>(() =>
            {
                try { return (PolishSpeech.Render(text, female), null); }
                catch (System.Exception error) { return (null, error.Message); }
            });
        }

        public void Tick(BusinessCue cue, NightShift shift, TestEvent test)
        {
            if (!cue.Active || shift == null && !TestPlan.SpokenRide(test)) { Stop(); return; }
            // Prepare the first request while walking. Speak on exactly the
            // same frame as the subtitle if the system has finished by then.
            if (cue.State == BusinessCue.Phase.Boarding && pending == null)
                Prepare(PassengerLines.Request(cue.Destination, shift?.Line ?? 0, false));
            Speak(cue.TakeLine(shift, test), shift == null || shift.Speaking || shift.SayingThanks);
        }

        public void Tick(HelenaCue cue, NightShift shift)
        {
            // Only the real guest on a shift speaks, never a knock, a leftover
            // reflection or a console rehearsal.
            if (shift == null || cue == null || (cue.State != HelenaCue.Phase.Boarding &&
                cue.State != HelenaCue.Phase.Riding && cue.State != HelenaCue.Phase.Exiting))
            {
                Stop();
                return;
            }
            if (cue.State == HelenaCue.Phase.Boarding && pending == null)
                Prepare(PassengerLines.Request(cue.Destination, shift.Line, false));

            bool ask = cue.State == HelenaCue.Phase.Riding && shift.Requesting;
            bool thanks = cue.State == HelenaCue.Phase.Exiting && shift.SayingThanks;
            string line = null;
            if (!spoke && ask) line = PassengerLines.Request(cue.Destination, shift.Line, shift.WrongStop);
            if (!spoke && thanks) line = PassengerLines.Thanks(shift.Line);
            spoke = ask || thanks; // Doors closing reset the latch for the next stop.
            Speak(line, shift.Speaking || thanks);
        }

        void Speak(string line, bool canStart)
        {
            if (line != null)
            {
                if (line != prepared) Prepare(line);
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

        public void Stop()
        {
            spoke = false;
            ForgetPending();
            if (clip) ClearClip();
        }
#else
        public PassengerVoice(Transform head, bool female = false, bool marian = false) { }
        // Subtitles still trigger the encounter when speech isn't available.
        public void Tick(BusinessCue cue, NightShift shift, TestEvent test) => cue.TakeLine(shift, test);
        public void Tick(HelenaCue cue, NightShift shift) { }
        public void Stop() { }
#endif
    }
}
