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
                int found = 0, mirrors = 0, encounters = 0, passengers = 0, corridors = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var station in root.GetComponentsInChildren<LiftStation>(true))
                    {
                        if (!station.Ready())
                            throw new InvalidOperationException("Brak powiązań w komponencie LiftStation.");
                        if (!station.PlayerReady())
                            throw new InvalidOperationException("Sprawdź model operatora i powiązanie z kamerą.");
                        found++;
                    }
                    foreach (var mirror in root.GetComponentsInChildren<CabinMirror>(true))
                    {
                        if (!mirror.Ready() || !mirror.GetComponent<Collider>() ||
                            !mirror.Viewer || (mirror.Viewer.cullingMask & (1 << CabinMirror.GlassLayer)) == 0)
                            throw new InvalidOperationException("Nieprawidłowa tafla lub kamera lustra.");
                        Vector3 eye = mirror.Viewer.transform.position;
                        if ((mirror.Reflect(mirror.Reflect(eye)) - eye).sqrMagnitude > .000001f ||
                            Vector3.Dot(mirror.transform.position - eye, mirror.transform.forward) <= 0f)
                            throw new InvalidOperationException("Sprawdź orientację płaszczyzny lustra.");
                        mirrors++;
                    }
                    foreach (var encounter in root.GetComponentsInChildren<MirrorEncounter>(true))
                    {
                        if (!encounter.Ready())
                            throw new InvalidOperationException("Brak powiązań w komponencie MirrorEncounter.");
                        encounters++;
                    }
                    foreach (var hall in root.GetComponentsInChildren<CorridorEncounter>(true))
                    {
                        if (!hall.enabled || !hall.gameObject.activeInHierarchy || !hall.Ready())
                            throw new InvalidOperationException("Sprawdź model Bellhop, klip biegu i korytarze.");
                        if (!hall.PassageReady())
                            throw new InvalidOperationException("Brak wejść do pokoi, dźwięków lub animacji Zszytego.");
                        corridors++;
                    }
                    foreach (var passenger in root.GetComponentsInChildren<BusinessPassenger>(true))
                    {
                        if (!passenger.enabled || !passenger.gameObject.activeInHierarchy || !passenger.Ready())
                            throw new InvalidOperationException("Sprawdź szkielet, materiał, warstwy i powiązania biznesmena.");
                        passengers++;
                    }
                    foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>(true))
                        if (!mesh.sharedMaterial || !mesh.sharedMaterial.shader ||
                            !mesh.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                            throw new InvalidOperationException("Brak geometrii lub materiału obiektu " + mesh.name);
                }
                if (found != 1) throw new InvalidOperationException("W scenie powinna być jedna winda.");
                if (corridors != 1) throw new InvalidOperationException("Brak zdarzeń w korytarzu lub powielony komponent.");
                if (passengers != 1) throw new InvalidOperationException("Dodaj jednego biznesmena do kabiny.");
                if (mirrors != 1 || encounters != 1 || !Resources.Load<TextAsset>("Porter/PorterMesh"))
                    throw new InvalidOperationException("Sprawdź lustro, zdarzenie i siatkę Zmiennika.");
                foreach (string name in new[] { "Digit", "Lustro", "Zmiennik" })
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Materials/" + name + ".shader");
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Sprawdź shader " + name + ".");
                }
                foreach (string name in new[] { "Helena/Odbicie", "Helena/Wizjer" })
                {
                    var shader = Resources.Load<Shader>(name);
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Sprawdź shader lustra " + name + ".");
                }
                LiftChecks.CheckHelena();
                LiftChecks.CheckBusiness();
                LiftChecks.CheckShift();
                LiftChecks.CheckListener();
                LiftChecks.CheckButtonEcho();
                LiftChecks.CheckTestPlans();
                LiftChecks.CheckMotion();
                LiftChecks.CheckMirror();
                LiftChecks.CheckAvatar();
                LiftChecks.CheckWatch();
                LiftChecks.CheckCorridor();
                LiftChecks.CheckPassage();
                CheckAnimations();
                Debug.Log("Scena windy jest gotowa do testu w trybie Play.");
            }
            finally
            {
                if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("Hotel/Sprawdź animacje szkieletowe")]
        public static void CheckAnimations()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Przed sprawdzeniem wyjdź z trybu Play.");
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var stage = new GameObject("Test ruchu") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(stage, preview);
                MotionProbe.Check(stage.transform, AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Bellhop.mat"));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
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
