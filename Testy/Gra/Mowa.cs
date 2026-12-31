using System;

namespace Winda
{
    // Replaces PolishSpeech.cs in the simulation. The voice is a hum as long as the sentence. It is ready
    // at once, so every run of the tests is the same.
    sealed class PolishSpeech
    {
        // false: a computer without the Polish voice, where everybody uses subtitles.
        public static bool Installed = true;

        public readonly int Rate = 16000, Channels = 1;
        public readonly float[] Samples;
        public readonly bool Male;

        PolishSpeech(float[] samples, bool male)
        {
            Samples = samples;
            Male = male;
        }

        public static PolishSpeech Render(string text, bool female)
        {
            if (!Installed) throw new InvalidOperationException("Brak polskiego głosu.");
            var samples = new float[1000 * text.Length];
            for (int i = 0; i < samples.Length; ++i)
                samples[i] = (float)Math.Sin(.05 * i) * (i / 1600 % 3 == 0 ? .02f : .3f);
            return new PolishSpeech(samples, !female);
        }
    }

    // The game looks for these names here before it looks in System.Threading.Tasks.
    static class Task
    {
        public static Task<T> Run<T>(Func<T> work) => new Task<T>(work());
    }

    sealed class Task<T>
    {
        public readonly T Result;
        public bool IsCompleted => true;
        public Task(T result) => Result = result;
    }
}
