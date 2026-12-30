using System;
using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // One speaker, one clock. Both the passenger and the reflection read the same frame.
    static class MarianSpeech
    {
        public struct Mouth
        {
            // Weights already include the envelope. Strength can suppress idle gestures.
            public float Close, Open, Round, Wide, Teeth, Tongue, Strength;

            public Mouth(float close = 0, float open = 0, float round = 0,
                         float wide = 0, float teeth = 0, float tongue = 0)
            {
                Close = close; Open = open; Round = round; Wide = wide;
                Teeth = teeth; Tongue = tongue; Strength = 1f;
            }
        }

        // Times in seconds, measured on the first ElevenLabs take. Lip contacts
        // precede the corresponding plosive release. The pause is intentional.
        static readonly (float time, char sound)[] Greeting =
        {
            (0f, ' '), (.074f, 'd'), (.16f, 'd'), (.226f, 'o'), (.269f, 'o'),
            (.310f, 'b'), (.351f, 'b'), (.390f, 'r'), (.441f, 'y'), (.493f, 'w'),
            (.535f, 'i'), (.592f, 'e'), (.656f, 's'), (.714f, 'ś'), (.795f, 'ó'),
            (.861f, 'ó'), (.938f, 'r'), (1.075f, ' '),
            (1.655f, ' '), (1.739f, 'n'), (1.849f, 'a'), (1.918f, 'd'), (1.963f, 'r'),
            (2.016f, 'u'), (2.068f, 'g'), (2.104f, 'i'), (2.139f, 'e'),
            (2.192f, 'p'), (2.233f, 'p'), (2.263f, 'i'), (2.310f, 'ę'),
            (2.420f, 't'), (2.473f, 'r'), (2.531f, 'o'), (2.574f, 'o'),
            (2.612f, 'p'), (2.644f, 'p'), (2.677f, 'r'), (2.719f, 'o'),
            (2.799f, 'ś'), (2.858f, 'ś'), (2.936f, 'ę'), (3.050f, ' ')
        };

        static Mouth Shape(char sound)
        {
            switch (sound)
            {
                case ' ': return default;
                case 'm': case 'b': case 'p': return new Mouth(close: 1f);
                case 'w': case 'f': return new Mouth(teeth: .9f);
                case 'o': case 'ą': return new Mouth(open: .12f, round: .84f);
                case 'u': case 'ó': case 'ł': return new Mouth(round: .66f);
                case 'a': return new Mouth(open: .96f);
                case 'ę': case 'e': return new Mouth(open: .52f, wide: .44f);
                case 'y': case 'i': case 'j': return new Mouth(open: .2f, wide: .74f);
                case 'ś': case 'ć': case 'ż': case 'ź': return new Mouth(round: .32f, teeth: .22f);
                case 's': case 'z': case 'c': return new Mouth(wide: .27f, teeth: .37f);
                case 'd': case 't': case 'r': case 'l': case 'n': case 'ń':
                    return new Mouth(open: .17f, tongue: .56f);
                default: return new Mouth(open: .26f);
            }
        }

        // How strongly a sound shapes the jaw, and for how long. Vowels carry the
        // syllable. The tongue does most of the work of d, t, r, l and n.
        static (float pull, float spread) Reach(char sound)
        {
            if ("aąeęiouóyjł".IndexOf(sound) >= 0) return (1f, .074f);
            if (sound == ' ') return (.85f, .062f);
            return "sśzźżcć".IndexOf(sound) >= 0 ? (.55f, .052f) : (.34f, .046f);
        }

        // Neighbouring sounds share the mouth. The next vowel already forms
        // during the consonant before it, so the jaw swings once per syllable
        // instead of snapping shut between letters. Lip and tooth contacts keep
        // their exact moments.
        static Mouth Articulate(float t, float gain)
        {
            const float window = .24f;
            float open = 0f, round = 0f, wide = 0f, teeth = 0f, total = .30f, voiced = 0f;
            float seal = 0f, bite = 0f, tongue = 0f;
            foreach (var key in keys)
            {
                float d = key.time - t;
                if (d < -window) continue;
                if (d > window) break;
                var shape = Shape(key.sound);
                var (pull, spread) = Reach(key.sound);
                // Lips and jaw prepare earlier than they let go.
                float x = d / (spread * (d > 0f ? 1.24f : .92f));
                float weight = pull * Mathf.Exp(-x * x);
                total += weight;
                if (key.sound != ' ') voiced += weight;
                open += weight * shape.Open;
                round += weight * shape.Round;
                wide += weight * shape.Wide;
                float touch = Mathf.Max(0f, Mathf.Abs(d) - .012f) / .036f;
                touch = Mathf.Exp(-touch * touch);
                seal = Mathf.Max(seal, shape.Close * touch);
                if (shape.Teeth > .5f) bite = Mathf.Max(bite, shape.Teeth * touch);
                else teeth += weight * shape.Teeth;
                float tip = d / .047f;
                tongue = Mathf.Max(tongue, shape.Tongue * Mathf.Exp(-tip * tip));
            }
            float scale = 1.14f * gain / total, free = 1f - seal;
            return new Mouth
            {
                // Quiet pressure build-up before p/b still needs a full lip seal.
                Close = Mathf.Min(1f, 1.65f * gain) * seal,
                Open = scale * open * free * (1f - .7f * bite),
                Round = scale * round * (1f - .45f * seal),
                Wide = scale * wide * (1f - .6f * seal),
                Teeth = Mathf.Max(gain * bite, scale * teeth) * free,
                Tongue = gain * tongue * free,
                Strength = gain * Mathf.Clamp01(1.3f * voiced)
            };
        }

        // Placeholder timing in seconds, also used to distribute the letters of
        // a new take over its audible frames. This is a Polish spelling heuristic.
        static (float time, char sound)[] Estimate(string line)
        {
            var keys = new List<(float, char)>(line.Length + 2) { (0, ' ') };
            float t = .025f;
            for (int i = 0; i < line.Length; ++i)
            {
                char c = char.ToLowerInvariant(line[i]);
                if (i + 1 < line.Length && line[i + 1] == 'z' && "scrd".IndexOf(c) >= 0)
                { c = 'ś'; ++i; }
                float duration;
                if (char.IsWhiteSpace(c)) { t += .028f; continue; }
                if (!char.IsLetter(c))
                {
                    duration = c == ',' ? .08f : .22f;
                    c = ' ';
                }
                else duration = "aąeęiouóy".IndexOf(c) >= 0 ? .109f : .061f;
                keys.Add((t + duration * .5f, c));
                t += duration;
            }
            keys.Add((t + .025f, ' '));
            return keys.ToArray();
        }

        // Time is still measured in source samples, even if Windows playback
        // changes pitch. A relative contour is invariant to that pitch change.
        const int FramesPerSecond = 100;
        const int PointsPerFrame = 32; // 3.2 kHz downmix for pitch detection only.
        struct Frame
        {
            public float Gain, Pitch, Intensity;
        }

        // Normalised autocorrelation of a 40 ms window, at 20 ms intervals.
        // Find the earliest strong period in the 62–320 Hz range. A fricative
        // or a breath without a clear repetition should not lift the brows.
        static float Fundamental(float[] mono, int frame, float[] correlations)
        {
            int from = (frame - 2) * PointsPerFrame, end = from + 4 * PointsPerFrame;
            float best = .6f;
            for (int lag = 9; lag <= 53; ++lag)
            {
                float dot = 0f, power = 0f;
                for (int j = from + lag; j < end; ++j)
                {
                    float a = mono[j], b = mono[j - lag];
                    dot += a * b;
                    power += a * a + b * b;
                }
                correlations[lag] = 2f * dot / (power + 1e-10f);
                best = Mathf.Max(best, correlations[lag]);
            }
            for (int lag = 10; lag <= 52; ++lag)
            {
                float a = correlations[lag - 1], b = correlations[lag], c = correlations[lag + 1];
                if (b < .6f || b < .9f * best || b <= a || b < c) continue;
                // Interpolate the peak so pitch does not jump in whole samples.
                float period = lag + .5f * (c - a) / ((b - a) + (b - c));
                return FramesPerSecond * PointsPerFrame / period;
            }
            return 0f;
        }

        static void Prosody(Frame[] frames, float[] mono, float peak)
        {
            var frequency = new float[frames.Length];
            var correlations = new float[54];
            float total = 0f, weight = 0f;
            for (int i = 2; i + 2 <= frames.Length; i += 2)
            {
                float rms = frames[i].Gain;
                if (rms < .04f * peak) continue;
                frequency[i] = Fundamental(mono, i, correlations);
                if (frequency[i] == 0f) continue;
                total += rms * frequency[i];
                weight += rms;
            }
            float mean = weight > 0f ? total / weight : 0f;
            for (int i = 0; i < frames.Length; ++i)
            {
                // Facial muscles move more slowly than the lips. Smooth across
                // consonants, leading the stressed syllable by about 30 ms.
                float contour = 0f, level = 0f;
                for (int j = -11; j <= 11; ++j)
                {
                    int k = i + j + 3;
                    if (k < 0 || k >= frames.Length) continue;
                    float w = 12 - Math.Abs(j);
                    level += w * frames[k].Gain;
                    if (frequency[k] > 0f)
                        contour += w * Mathf.InverseLerp(.80f * mean, 1.24f * mean, frequency[k]);
                }
                frames[i].Pitch = contour / 72f;
                frames[i].Intensity = Mathf.InverseLerp(.015f * peak, .59f * peak, level / 144f);
            }
        }

        // Analyse once before playback. No audio reads, allocations or pitch
        // searches in Tick, or in the second renderer used for the reflection.
        static float[] buffer;
        static Frame[] Analyse(AudioClip clip, float[] samples)
        {
            if (samples == null && (clip.loadType != AudioClipLoadType.DecompressOnLoad ||
                clip.loadState != AudioDataLoadState.Loaded)) return null;

            int hop = Math.Max(1, clip.frequency / FramesPerSecond);
            int channels = clip.channels;
            int frames = (clip.samples + hop - 1) / hop;
            int block = Math.Min(50, frames);
            if (block == 0) return null;
            int size = Math.Min(clip.samples, block * hop) * channels;
            if (samples == null && (buffer == null || buffer.Length != size))
                buffer = new float[size];

            var rms = new float[frames];
            var mono = new float[frames * PointsPerFrame];
            for (int i = 0; i < frames; ++i)
            {
                if (samples == null && i % block == 0 && !clip.GetData(buffer, i * hop)) return null;
                var data = samples ?? buffer;
                int start = (samples == null ? i % block : i) * hop * channels;
                int count = Math.Min(hop, clip.samples - i * hop) * channels;
                float sum = 0f;
                // Average each bucket for pitch, retain full-band energy for lip sync.
                int offset = 0;
                for (int n = 0; n < PointsPerFrame; ++n)
                {
                    int end = Math.Min(count, (n + 1) * hop / PointsPerFrame * channels);
                    float value = 0f;
                    for (int s = offset; s < end; ++s)
                    {
                        float x = data[start + s];
                        value += x;
                        sum += x * x;
                    }
                    if (end > offset) mono[i * PointsPerFrame + n] = value / (end - offset);
                    offset = end;
                }
                rms[i] = Mathf.Sqrt(sum / count);
            }

            float peak = 0;
            var result = new Frame[frames];
            for (int i = 0; i < frames; ++i)
            {
                // Short blur avoids chatter and keeps closures as p/b go briefly silent.
                float energy = 0f;
                for (int j = -4; j <= 4; ++j)
                    energy += rms[Mathf.Clamp(i + j, 0, frames - 1)] * (5 - Math.Abs(j));
                result[i].Gain = energy / 25f;
                peak = Mathf.Max(peak, result[i].Gain);
            }
            if (peak > .00035f) Prosody(result, mono, peak);
            float floor = Mathf.Max(.00035f, .009f * peak);
            for (int i = 0; i < frames; ++i)
            {
                float level = result[i].Gain;
                float audible = Mathf.InverseLerp(floor, floor * 3f, level);
                result[i].Gain = audible * (.65f + .35f * Mathf.InverseLerp(floor, .48f * peak, level));
            }
            return result;
        }

        // The reflection may replay a past frame. It never advances the voice.
        public struct Expression
        {
            public Mouth Mouth;
            public float Pitch, Intensity;
            public float Accent => Intensity * (.32f + .68f * Pitch);
            public bool Active;
        }

        public static Expression Capture() => new Expression
        {
            Mouth = Current, Pitch = Pitch, Intensity = Intensity, Active = Active
        };

        public static Mouth Current { get; private set; }
        public static float Pitch { get; private set; }
        public static float Intensity { get; private set; }
        public static bool Active => keys != null;
        static AudioSource voice;
        static AudioClip audio;
        static (float time, char sound)[] keys;
        static float started;
        static Frame[] envelope;
        // Only the last bundled take, never a streamed voice or its samples.
        static AudioClip lastTake;
        static Frame[] lastAnalysis;
        static float[] progress;

        public static void Stop()
        {
            Current = default;
            Pitch = Intensity = 0f;
            keys = null;
            voice = null;
            audio = null;
            envelope = null;
            progress = null;
        }

        public static void Begin(string text, AudioSource source = null, float[] samples = null)
        {
            Stop();
            if (string.IsNullOrEmpty(text)) return;
            started = Time.time;
            voice = source;
            audio = voice ? voice.clip : null;
            if (audio)
            {
                if (samples == null && audio == lastTake) envelope = lastAnalysis;
                if (envelope == null) envelope = Analyse(audio, samples);
                if (samples == null && envelope != null)
                {
                    lastTake = audio;
                    lastAnalysis = envelope;
                }
            }
            // A replacement may happen to be equally long. Check that the
            // original two phrases and their long pause are still present.
            bool original = audio && samples == null && text == PassengerLines.MarianRequest(2, 0, false)
                         && Mathf.Abs(audio.length - 3.31755f) < .035f
                         && (envelope == null || (envelope.Length > 186 &&
                             envelope[23].Gain > .25f && envelope[142].Gain < .1f && envelope[186].Gain > .25f));
            if (original)
            {
                keys = Greeting;
                return;
            }
            keys = Estimate(text);
            if (!audio) return;
            if (envelope == null)
            {
                float factor = audio.length / keys[keys.Length - 1].time;
                for (int i = 0; i < keys.Length; i++) keys[i].time *= factor;
                return;
            }
            // Stretch the text only through sounding frames, so long breaks
            // cannot silently consume words from the next phrase.
            progress = new float[envelope.Length + 1];
            for (int i = 0; i < envelope.Length; ++i)
                progress[i + 1] = progress[i] + Mathf.Min(1f, 4f * envelope[i].Gain);
            float unit = keys[keys.Length - 1].time / Mathf.Max(1f, progress[envelope.Length]);
            for (int i = 1; i < progress.Length; ++i) progress[i] *= unit;
        }

        public static void Tick()
        {
            if (keys == null || AudioListener.pause) return;
            if (audio != null && (!voice || voice.clip != audio || !voice.isPlaying)) { Stop(); return; }
            Sample(Time.time - started, audio != null ? voice.timeSamples : 0);
        }

        static void Sample(float t, int sample)
        {
            float gain = 1f;
            if (audio != null)
            {
                t = sample / (float)audio.frequency;
                if (envelope != null)
                {
                    float cursor = (float)sample / Math.Max(1, audio.frequency / FramesPerSecond);
                    int i = Mathf.Clamp((int)cursor, 0, envelope.Length - 1);
                    var frame = envelope[i];
                    var nextFrame = envelope[Math.Min(i + 1, envelope.Length - 1)];
                    gain = Mathf.Lerp(frame.Gain, nextFrame.Gain, cursor - i);
                    Pitch = Mathf.Lerp(frame.Pitch, nextFrame.Pitch, cursor - i);
                    Intensity = Mathf.Lerp(frame.Intensity, nextFrame.Intensity, cursor - i);
                    if (progress != null) t = Mathf.Lerp(progress[i], progress[i+1], cursor - i);
                }
            }
            if (t >= keys[keys.Length-1].time) { Stop(); return; }
            int next = 1;
            while (next < keys.Length - 1 && keys[next].time < t) ++next;
            bool pause = keys[next - 1].sound == ' ' && keys[next].sound == ' ';
            if (pause) Pitch = Intensity = 0f;
            // The last sound fades out before the keys end.
            gain *= Mathf.SmoothStep(0f, 1f, (keys[keys.Length - 1].time - t) / .09f);
            Current = Articulate(t, gain);
        }

#if UNITY_EDITOR
        // The editor probe needs no listener or playback device. Feed the
        // imported clip through the same PCM envelope and sample clock.
        public static void CheckGreeting(AudioSource source, System.Action<string,float> check)
        {
            try
            {
                Begin(PassengerLines.MarianRequest(2, 0, false), source);
                if (keys != Greeting) return; // A replacement recording has its own timings.
                void Expect(float at, string shape, float threshold)
                {
                    Sample(0, (int)(audio.frequency * at));
                    check(shape, threshold);
                }
                Expect(.235f, "Round", .54f);
                Expect(.325f, "Close", .55f);
                Expect(1.35f, "Open", 0f);
                Expect(1.35f, "Round", 0f);
                Expect(1.86f, "Open", .4f);
                Expect(2.2f, "Close", .4f);
                Expect(2.63f, "Close", .4f);
            }
            finally { Stop(); }
        }
#endif
    }
}
