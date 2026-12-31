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
    // A recorded sentence is played, any other is spoken by Windows or left to the subtitles.
    sealed class PassengerVoice
    {
        readonly PassengerProfile guest;
        readonly AudioSource source;
        readonly bool marian;
        bool interrupted;
        string warning;
#if WINDOWS_SPEECH
        Task<(PolishSpeech wave, string error)> pending;
        string prepared;
        bool play, warned;
        AudioClip clip; // Only the runtime speech buffer is ours to destroy.
#endif

        public PassengerVoice(Transform head, PassengerProfile guest)
        {
            this.guest = guest;
            marian = guest.Id == GuestId.Marian;
#if !WINDOWS_SPEECH
            if (guest.Recordings.Length == 0 && !marian) return;
#endif
            source = new GameObject(guest.Name + " — głos").AddComponent<AudioSource>();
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
            string path = PassengerLines.Recording(guest, line);
            return path == null || !source ? null : Resources.Load<AudioClip>(path);
        }

        void PlayRecording(string line, AudioClip recording)
        {
            Stop();
            source.pitch = 1f;
            source.clip = recording;
            if (marian) MarianSpeech.Begin(line, source);
            source.Play();
        }

        public bool Playing => source && source.isPlaying;

        // Does not consume the next passenger line or alter the requested floor.
        public void PreviewMarian()
        {
            if (!marian) return;
            string line = PassengerLines.MarianRequest(2, 0, false);
            var recording = Recording(line);
            if (recording) PlayRecording(line, recording);
            else { Stop(); MarianSpeech.Begin(line); }
        }

        public void Tick(GuestCue cue, NightShift shift, string spiderLine = null)
        {
            if (cue == null || !cue.CanTalk || shift == null) { Stop(); return; }
            if (marian && shift.Scare.Is(TestEvent.BehindYou) && shift.Scare.Progress >= RideScares.SilenceAt)
            {
                if (!interrupted) Stop();
                interrupted = true;
                return;
            }
            interrupted = false;
            if (marian) MarianSpeech.Tick();
            var line = cue.TakeLine(shift) ?? (marian ? cue.TakeSmallTalk(shift) : null);
            // Consume a reminder falling inside the warning, so it cannot
            // arrive late. Stop also invalidates a pending Windows worker.
            if (marian && warning != spiderLine)
            {
                Stop();
                warning = spiderLine;
                line = spiderLine ?? line;
            }
            else if (warning != null) line = null;
            var recording = Recording(line);
            if (recording)
            {
                PlayRecording(line, recording);
                if (shift.Speaking) shift.HoldRequest(recording.length);
                return;
            }
#if WINDOWS_SPEECH
            if (marian && shift.Scare.Kind == TestEvent.BehindYou && !shift.Scare.Active &&
                prepared != PassengerLines.Interrupted)
            {
                ForgetPending();
                Prepare(PassengerLines.Interrupted);
            }
            if (cue.State == GuestCue.Phase.Boarding && prepared == null)
            {
                var request = shift.Request(false);
                if (Recording(request)) prepared = request;
                else Prepare(request);
            }
            Speak(line, warning != null || shift.Speaking || shift.WaitingReminder || shift.SayingThanks ||
                (marian && shift.SmallTalk != null));
#else
            if (marian && line != null) MarianSpeech.Begin(line);
#endif
        }

#if WINDOWS_SPEECH
        void Prepare(string text)
        {
            prepared = text;
            pending = Task.Run<(PolishSpeech, string)>(() =>
            {
                try { return (PolishSpeech.Render(text, guest.Voice.Female), null); }
                catch (System.Exception error) { return (null, error.Message); }
            });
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
            string utterance = prepared;
            ForgetPending();
            if (ready.wave == null)
            {
                if (marian) MarianSpeech.Begin(utterance);
                if (!warned) Debug.LogWarning(guest.Name + " korzysta z napisów. " + ready.error);
                warned = true;
                return;
            }
            var wave = ready.wave;
            ClearClip();
            clip = AudioClip.Create(guest.Name + " — kwestia", wave.Samples.Length / wave.Channels,
                wave.Channels, wave.Rate, false);
            clip.SetData(wave.Samples, 0);
            source.pitch = guest.Voice.Female || wave.Male ? guest.Voice.Pitch : guest.Voice.SparePitch;
            source.clip = clip;
            if (marian) MarianSpeech.Begin(utterance, source, wave.Samples);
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

#endif

        public void Stop()
        {
            warning = null;
            if (marian) MarianSpeech.Stop();
#if WINDOWS_SPEECH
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
