using System;
using System.IO;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
#endif

namespace Winda
{
    // One temporary, in-memory utterance. This code runs off the Unity thread.
    sealed class PolishSpeech
    {
        public readonly int Rate, Channels;
        public readonly float[] Samples;
        public readonly bool Male;

        PolishSpeech(int rate, int channels, float[] samples, bool male)
        {
            Rate = rate;
            Channels = channels;
            Samples = samples;
            Male = male;
        }

        // SpeechSynthesisStream is a RIFF file. Extra chunks may precede the PCM.
        internal static PolishSpeech Decode(byte[] wav, bool male)
        {
            int rate = 0, channels = 0;
            if (wav.Length < 12 || BitConverter.ToUInt32(wav,0) != 0x46464952 ||
                BitConverter.ToUInt32(wav,8) != 0x45564157) throw new InvalidDataException("RIFF/WAVE");
            for (int i = 12; i <= wav.Length - 8;)
            {
                uint id = BitConverter.ToUInt32(wav, i);
                int bytes = BitConverter.ToInt32(wav, i+4);
                i += 8;
                if (bytes < 0 || bytes > wav.Length - i) break;
                if (id == 0x20746d66 && bytes >= 16) // fmt
                {
                    if (BitConverter.ToUInt16(wav,i) != 1 || BitConverter.ToUInt16(wav,i+14) != 16)
                        throw new InvalidDataException("PCM 16-bit");
                    channels = BitConverter.ToUInt16(wav,i+2);
                    rate = BitConverter.ToInt32(wav,i+4);
                }
                else if (id == 0x61746164 && bytes > 0) // data
                {
                    if (channels < 1 || channels > 2 || rate < 8000 || rate > 96000 || bytes % (2*channels) != 0)
                        break;
                    var samples = new float[bytes / 2];
                    for (int j = 0; j < samples.Length; ++j) samples[j] = BitConverter.ToInt16(wav,i+2*j) / 32768f;
                    return new PolishSpeech(rate, channels, samples, male);
                }
                i += bytes + (bytes & 1);
            }
            throw new InvalidDataException("Brak danych PCM.");
        }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        // The desktop Unity editor does not project .winmd types. Use the same
        // Windows Runtime ABI in the editor and player, without a plug-in DLL.
        const string ClassName = "Windows.Media.SpeechSynthesis.SpeechSynthesizer";
        static readonly Guid InstalledVoices = new Guid("7d526ecc-7533-4c3f-85be-888c2baeebdc");
        static readonly Guid Synthesizer = new Guid("ce9f7c76-97f4-4ced-ad68-d51c458e45c6");
        static readonly Guid AsyncInfo = new Guid("00000036-0000-0000-c000-000000000046");
        static readonly Guid Stream = new Guid("0000000c-0000-0000-c000-000000000046");

        [DllImport("combase.dll")] static extern int RoInitialize(int type);
        [DllImport("combase.dll")] static extern void RoUninitialize();
        [DllImport("combase.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int WindowsCreateString(string text, int length, out IntPtr value);
        [DllImport("combase.dll")] static extern IntPtr WindowsGetStringRawBuffer(IntPtr value, out int length);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr value);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr name, ref Guid iid, out IntPtr factory);
        [DllImport("combase.dll")] static extern int RoActivateInstance(IntPtr name, out IntPtr instance);
        [DllImport("shcore.dll")] static extern int CreateStreamOverRandomAccessStream(IntPtr input, ref Guid iid, out IntPtr stream);

        delegate int Query(IntPtr self, ref Guid iid, out IntPtr value);
        delegate uint Release(IntPtr self);
        delegate int Get(IntPtr self, out IntPtr value);
        delegate int Number(IntPtr self, out int value);
        delegate int Item(IntPtr self, int index, out IntPtr value);
        delegate int Set(IntPtr self, IntPtr value);
        delegate int Synthesize(IntPtr self, IntPtr text, out IntPtr result);
        delegate int Cancel(IntPtr self);
        delegate int Read(IntPtr self, IntPtr buffer, int count, out int bytes);

        // IUnknown occupies slots 0–2. IInspectable occupies 3–5 on WinRT
        // interfaces. The method order below follows UniversalApiContract.
        static T Method<T>(IntPtr obj, int slot) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size));

        static void Check(int result)
        {
            if (result < 0) Marshal.ThrowExceptionForHR(result);
        }

        static IntPtr StringHandle(string text)
        {
            Check(WindowsCreateString(text, text.Length, out var value));
            return value;
        }

        // Release all interface references on the apartment that acquired them.
        sealed class References : IDisposable
        {
            readonly Stack<IntPtr> handles = new Stack<IntPtr>();

            public IntPtr Keep(int result, IntPtr value)
            {
                Check(result);
                if (value == IntPtr.Zero) throw new InvalidOperationException("Brak interfejsu mowy.");
                handles.Push(value);
                return value;
            }

            public IntPtr As(IntPtr obj, Guid iid) =>
                Keep(Method<Query>(obj,0)(obj, ref iid, out var value), value);

            public void Dispose()
            {
                while (handles.Count > 0)
                {
                    IntPtr obj = handles.Pop();
                    Method<Release>(obj,2)(obj);
                }
            }
        }

        static bool SelectVoice(References refs, IntPtr name, IntPtr synth, bool female)
        {
            Guid iid = InstalledVoices;
            refs.Keep(RoGetActivationFactory(name, ref iid, out var factory), factory);
            refs.Keep(Method<Get>(factory,6)(factory, out var voices), voices); // AllVoices
            Check(Method<Number>(voices,7)(voices, out int count));
            IntPtr selected = IntPtr.Zero;
            bool male = false;
            for (int i = 0; i < count; ++i)
            {
                refs.Keep(Method<Item>(voices,6)(voices,i,out var candidate), candidate);
                Check(Method<Get>(candidate,8)(candidate, out var language));
                try
                {
                    IntPtr raw = WindowsGetStringRawBuffer(language, out int length);
                    if (!string.Equals(Marshal.PtrToStringUni(raw,length), "pl-PL", StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                finally { WindowsDeleteString(language); }
                Check(Method<Number>(candidate,10)(candidate, out int gender));
                // Helena needs a female voice. The businessman still accepts a
                // lower-pitched Polish fallback if no male voice is installed.
                if (female && gender != 1) continue;
                selected = candidate;
                male = gender == 0;
                if (female || male) break;
            }
            if (selected == IntPtr.Zero)
                throw new InvalidOperationException(female ? "Brak polskiego głosu kobiecego w Windows." :
                    "Brak polskiego głosu w Windows.");
            Check(Method<Set>(synth,8)(synth, selected)); // put_Voice
            return male;
        }

        static byte[] ReadWave(References refs, IntPtr operation)
        {
            IntPtr info = refs.As(operation, AsyncInfo);
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                Check(Method<Number>(info,7)(info, out int status)); // IAsyncInfo.Status
                if (status != 0) break; // GetResults propagates cancellation and errors.
                if (timer.ElapsedMilliseconds > 4000)
                {
                    Method<Cancel>(info,9)(info);
                    throw new TimeoutException("Przekroczony czas syntezy mowy.");
                }
                Thread.Sleep(10);
            }
            refs.Keep(Method<Get>(operation,8)(operation,out var result), result); // GetResults
            Guid iid = Stream;
            refs.Keep(CreateStreamOverRandomAccessStream(result, ref iid, out var input), input);
            const int chunk = 16384;
            var bytes = new byte[chunk];
            var wave = new MemoryStream();
            IntPtr buffer = Marshal.AllocHGlobal(chunk);
            try
            {
                var read = Method<Read>(input,3); // IStream inherits IUnknown, not IInspectable.
                while (wave.Length < 2 * 1024 * 1024)
                {
                    Check(read(input,buffer,chunk,out int n));
                    if (n == 0) return wave.ToArray();
                    Marshal.Copy(buffer,bytes,0,n);
                    wave.Write(bytes,0,n);
                }
                throw new InvalidDataException("Zbyt długie nagranie.");
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        public static PolishSpeech Render(string text, bool female = false)
        {
            Check(RoInitialize(1)); // RO_INIT_MULTITHREADED
            IntPtr name = IntPtr.Zero, phrase = IntPtr.Zero;
            try
            {
                name = StringHandle(ClassName);
                phrase = StringHandle(text);
                using (var refs = new References())
                {
                    refs.Keep(RoActivateInstance(name, out var instance), instance);
                    IntPtr synth = refs.As(instance,Synthesizer);
                    bool male = SelectVoice(refs,name,synth,female);
                    refs.Keep(Method<Synthesize>(synth,6)(synth,phrase,out var operation), operation);
                    return Decode(ReadWave(refs,operation), male);
                }
            }
            finally
            {
                WindowsDeleteString(phrase);
                WindowsDeleteString(name);
                RoUninitialize();
            }
        }
#endif
    }
}
