using UnityEngine;

namespace Winda
{
    // Options from the menu. Unity keeps them between sessions.
    static class GameSettings
    {
        const string Prefix = "Zmiennik.";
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

        public static void Load(Camera eyes)
        {
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Glosnosc", 1f));
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Czulosc", 1f), MinSensitivity, MaxSensitivity);
            Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Jasnosc", 1f), MinBrightness, MaxBrightness);
            CalmFlicker = PlayerPrefs.GetInt(Prefix + "SpokojneSwiatlo", 0) != 0;
            RideCard = PlayerPrefs.GetInt(Prefix + "KartaKursu", 1) != 0;
            Subtitles = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Napisy", 1f), MinSubtitles, MaxSubtitles);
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
