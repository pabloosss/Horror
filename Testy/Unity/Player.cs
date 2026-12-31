using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public static class Time
    {
        public static float deltaTime, time, timeScale = 1f, unscaledDeltaTime, unscaledTime, fixedDeltaTime = .02f;
        public static float realtimeSinceStartup => unscaledTime;
        public static float timeSinceLevelLoad => time;
        public static int frameCount;
    }

    public struct RefreshRate { public double value; }

    public struct Resolution
    {
        public int width, height;
        public RefreshRate refreshRateRatio;
    }

    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }

    public static class Screen
    {
        public static int width = 1920, height = 1080;
        public static bool fullScreen = true;
        public static Resolution currentResolution =>
            new Resolution { width = width, height = height, refreshRateRatio = new RefreshRate { value = 60.0 } };
        public static void SetResolution(int width, int height, FullScreenMode mode) => fullScreen = mode != FullScreenMode.Windowed;
    }

    public enum CursorLockMode { None, Locked, Confined }

    public static class Cursor
    {
        public static bool visible = true;
        public static CursorLockMode lockState;
    }

    public class Display
    {
        public static Display main = new Display();
        public int systemWidth = 1920, systemHeight = 1080;
    }

    public static class Application
    {
        public static int targetFrameRate = -1;
        public static bool isPlaying = true, isEditor = true, isFocused = true;
        public static string dataPath = "", persistentDataPath = "", streamingAssetsPath = "", version = "1.0";
        public static void Quit() { }
        public static void OpenURL(string address) { }
    }

    public static class PlayerPrefs
    {
        static readonly Dictionary<string, object> saved = new Dictionary<string, object>();
        public static float GetFloat(string key, float other = 0f) => saved.TryGetValue(key, out var value) && value is float number ? number : other;
        public static int GetInt(string key, int other = 0) => saved.TryGetValue(key, out var value) && value is int number ? number : other;
        public static string GetString(string key, string other = "") => saved.TryGetValue(key, out var value) && value is string text ? text : other;
        public static void SetFloat(string key, float value) => saved[key] = value;
        public static void SetInt(string key, int value) => saved[key] = value;
        public static void SetString(string key, string value) => saved[key] = value;
        public static bool HasKey(string key) => saved.ContainsKey(key);
        public static void DeleteKey(string key) => saved.Remove(key);
        public static void DeleteAll() => saved.Clear();
        public static void Save() { }
    }

    public enum LogType { Error, Warning, Log, Exception }

    public static class Debug
    {
        // Tests listen here. An error or an unexpected warning fails them.
        public static Action<LogType, string> logged = (type, text) => Console.WriteLine(text);
        public static void Log(object text, Object context = null) => logged(LogType.Log, text?.ToString());
        public static void LogWarning(object text, Object context = null) => logged(LogType.Warning, text?.ToString());
        public static void LogError(object text, Object context = null) => logged(LogType.Error, text?.ToString());
        public static void LogException(Exception error) => logged(LogType.Exception, error.ToString());
    }

    public class TextAsset : Object
    {
        public byte[] bytes;
        public string text;
    }

    public class Font : Object { }

    public static class Resources
    {
        // A test decides what is in the Resources folder.
        public static Func<string, Type, Object> loader = (path, type) => null;
        public static Func<string, Type, Object[]> all = (path, type) => new Object[0];
        public static T Load<T>(string path) where T : Object => loader(path, typeof(T)) as T;
        public static T[] LoadAll<T>(string path) where T : Object => all(path, typeof(T)).OfType<T>().ToArray();
        public static T GetBuiltinResource<T>(string path) where T : Object => typeof(T) == typeof(Mesh) ? new Mesh() as T : null;
        public static void UnloadAsset(Object asset) { }
    }

    public static class JsonUtility
    {
        // The runner of the tests writes and reads, because this library has no JSON of its own.
        public static Func<object, string> writer = value => "";
        public static Func<string, Type, object> reader = (text, type) => null;
        public static string ToJson(object value, bool pretty = false) => writer(value);
        public static T FromJson<T>(string text) => !string.IsNullOrEmpty(text) && reader(text, typeof(T)) is T value ? value : default;
    }
}
