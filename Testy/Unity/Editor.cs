using System;
using UnityEngine;

// Only so that the checks from the Hotel menu can be compiled and called without the editor.
namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)]
    public class MenuItem : Attribute
    {
        public readonly string path;
        public MenuItem(string path) => this.path = path;
    }

    public static class EditorApplication { public static bool isPlaying, isPlayingOrWillChangePlaymode; }

    // Tests answer these three questions from the real project, see Checks.cs.
    public static class AssetDatabase
    {
        public static Func<string, Type, UnityEngine.Object> loader = (path, type) => null;
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object => loader(path, typeof(T)) as T;
    }

    public class AssetImporter : UnityEngine.Object
    {
        public static Func<string, AssetImporter> finder = path => null;
        public static AssetImporter GetAtPath(string path) => finder(path);
    }
    public enum TextureImporterType { Default, NormalMap }
    public class TextureImporter : AssetImporter { public TextureImporterType textureType; }
    public enum ModelImporterNormals { Import, Calculate, None }
    public class ModelImporter : AssetImporter
    {
        public bool importBlendShapes;
        public ModelImporterNormals importNormals, importBlendShapeNormals;
    }

    public static class ShaderUtil { public static bool ShaderHasError(Shader shader) => false; }

    public enum BuildTarget { StandaloneWindows64 }
    [Flags] public enum BuildOptions { None }
    public class BuildPlayerOptions
    {
        public BuildTarget target;
        public BuildOptions options;
        public string[] scenes;
        public string locationPathName;
    }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions options) => null; }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Succeeded }
    public struct BuildSummary { public BuildResult result; }
    public class BuildReport { public BuildSummary summary; }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;

    public enum OpenSceneMode { Single, Additive }
    public static class EditorSceneManager
    {
        public static Scene OpenScene(string path) => OpenScene(path, OpenSceneMode.Single);
        public static Scene OpenScene(string path, OpenSceneMode mode) => new Scene { isLoaded = true, roots = SceneManager.opener(path) };
        public static bool CloseScene(Scene scene, bool remove) => true;
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() => true;
        public static Scene NewPreviewScene() => default;
        public static bool ClosePreviewScene(Scene scene) => true;
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public bool isLoaded;
        internal GameObject[] roots;
        public GameObject[] GetRootGameObjects() => roots;
    }
    public static class SceneManager
    {
        public static Func<string, GameObject[]> opener = path => new GameObject[0];
        public static Scene GetSceneByPath(string path) => default;
        public static void MoveGameObjectToScene(GameObject thing, Scene scene) { }
    }
}
