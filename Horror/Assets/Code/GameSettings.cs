using UnityEngine;

namespace Winda
{
    // Options from the menu. Unity keeps them between sessions.
    static class GameSettings
    {
        const string Prefix = "Zmiennik.";
        const int Calm = 60;
        public const float MinSensitivity = .3f, MaxSensitivity = 2.2f, MinBrightness = .75f, MaxBrightness = 1.45f,
            MinSubtitles = .8f, MaxSubtitles = 1.6f;

        public static float Volume { get; private set; } = 1f;
        public static float Sensitivity { get; private set; } = 1f;
        public static float Brightness { get; private set; } = 1f;
        // Slow changes instead of flashes, for people sensitive to light.
        public static bool CalmFlicker { get; private set; }
        // The card with the passenger, the floors and the clock during a ride.
        public static bool RideCard { get; private set; } = true;
        public static float Subtitles { get; private set; } = 1f;
        // At most 60 frames a second, so the card stays cool and quiet. Otherwise as many as the screen shows.
        public static bool LimitFrames { get; private set; } = true;
        // No limit at all while the performance panel measures. Never saved.
        public static bool Measuring { get; private set; }
        static int? previousSync;

        public static void Load(Camera eyes)
        {
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Glosnosc", 1f));
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Czulosc", 1f), MinSensitivity, MaxSensitivity);
            Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Jasnosc", 1f), MinBrightness, MaxBrightness);
            CalmFlicker = PlayerPrefs.GetInt(Prefix + "SpokojneSwiatlo", 0) != 0;
            RideCard = PlayerPrefs.GetInt(Prefix + "KartaKursu", 1) != 0;
            Subtitles = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Napisy", 1f), MinSubtitles, MaxSubtitles);
            LimitFrames = PlayerPrefs.GetInt(Prefix + "Limit60", 1) != 0;
            previousSync ??= QualitySettings.vSyncCount;
            Pace();
            AudioListener.volume = Volume;
            ScreenBrightness.Set(eyes, Brightness);
        }

        public static void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat(Prefix + "Glosnosc", Volume);
        }

        public static void SetSensitivity(float value)
        {
            Sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            PlayerPrefs.SetFloat(Prefix + "Czulosc", Sensitivity);
        }

        public static void SetBrightness(Camera eyes, float value)
        {
            Brightness = Mathf.Clamp(value, MinBrightness, MaxBrightness);
            ScreenBrightness.Set(eyes, Brightness);
            PlayerPrefs.SetFloat(Prefix + "Jasnosc", Brightness);
        }

        public static void SetCalmFlicker(bool value)
        {
            CalmFlicker = value;
            PlayerPrefs.SetInt(Prefix + "SpokojneSwiatlo", value ? 1 : 0);
        }

        public static void SetRideCard(bool value)
        {
            RideCard = value;
            PlayerPrefs.SetInt(Prefix + "KartaKursu", value ? 1 : 0);
        }

        public static void SetSubtitles(float value)
        {
            Subtitles = Mathf.Clamp(value, MinSubtitles, MaxSubtitles);
            PlayerPrefs.SetFloat(Prefix + "Napisy", Subtitles);
        }

        public static void SetLimitFrames(bool value)
        {
            LimitFrames = value;
            PlayerPrefs.SetInt(Prefix + "Limit60", value ? 1 : 0);
            Pace();
        }

        public static void Measure(bool value)
        {
            if (Measuring == value) return;
            Measuring = value;
            Pace();
        }

        // Without a limit the card draws hundreds of frames that nobody ever sees. The game window
        // of the editor has its own sync, so there the target does the whole work.
        static void Pace()
        {
            int screen = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            QualitySettings.vSyncCount = Measuring || LimitFrames || Application.isEditor ? 0 : 1;
            Application.targetFrameRate = Measuring ? -1 : LimitFrames ? Calm : Mathf.Max(Calm, screen);
        }

        // Leaves the project settings of the editor as they were.
        public static void Release()
        {
            if (previousSync.HasValue) QualitySettings.vSyncCount = previousSync.Value;
            Application.targetFrameRate = -1;
            previousSync = null;
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                int width = Display.main.systemWidth, height = Display.main.systemHeight;
                if (value) Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(width * 3 / 4, height * 3 / 4, FullScreenMode.Windowed);
            }
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
