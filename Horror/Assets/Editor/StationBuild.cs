using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Winda
{
    public static class StationBuild
    {
        const string PathToScene = "Assets/Scenes/Winda.unity";

        [MenuItem("Hotel/Otwórz windę")]
        public static void Open()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(PathToScene);
        }

        [MenuItem("Hotel/Sprawdź scenę windy")]
        public static void Validate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Przed sprawdzeniem wyjdź z trybu Play.");
            var scene = SceneManager.GetSceneByPath(PathToScene);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen)
                scene = EditorSceneManager.OpenScene(PathToScene, OpenSceneMode.Additive);
            try
            {
                int found = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var station in root.GetComponentsInChildren<LiftStation>(true))
                    {
                        if (!station.Ready())
                            throw new InvalidOperationException("Brak powiązań w komponencie LiftStation.");
                        found++;
                    }
                    foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>(true))
                        if (!mesh.sharedMaterial || !mesh.sharedMaterial.shader ||
                            !mesh.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                            throw new InvalidOperationException("Brak geometrii lub materiału obiektu " + mesh.name);
                }
                if (found != 1) throw new InvalidOperationException("W scenie powinna być jedna winda.");
                var digits = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Materials/Digit.shader");
                if (!digits || ShaderUtil.ShaderHasError(digits))
                    throw new InvalidOperationException("Sprawdź shader cyfr na panelu.");
                LiftChecks.CheckMotion();
                Debug.Log("Scena windy jest gotowa do testu w trybie Play.");
            }
            finally
            {
                if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("Hotel/Zbuduj wersję Windows x64")]
        public static void Windows()
        {
            Validate();
            Directory.CreateDirectory("Builds/Winda");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target = BuildTarget.StandaloneWindows64,
                scenes = new[] { PathToScene },
                locationPathName = "Builds/Winda/Zmiennik.exe",
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Nie udało się zbudować windy dla Windows.");
        }
    }
}
