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
                int found = 0, mirrors = 0, passengers = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var station in root.GetComponentsInChildren<LiftStation>(true))
                    {
                        if (!station.Ready())
                            throw new InvalidOperationException("Brak powiązań w komponencie LiftStation.");
                        if (!station.PlayerReady())
                            throw new InvalidOperationException("Sprawdź model operatora i powiązanie z kamerą.");
                        if (!station.CorridorsReady())
                            throw new InvalidOperationException("Sprawdź komponenty BakedRoom i Corridor na ośmiu piętrach.");
                        found++;
                    }
                    foreach (var mirror in root.GetComponentsInChildren<CabinMirror>(true))
                    {
                        if (!mirror.Ready() || !mirror.GetComponent<Collider>() ||
                            !mirror.Viewer || (mirror.Viewer.cullingMask & (1 << CabinMirror.GlassLayer)) == 0)
                            throw new InvalidOperationException("Nieprawidłowa tafla lub kamera lustra.");
                        if (!mirror.Viewer.allowMSAA || mirror.Viewer.renderingPath != RenderingPath.Forward ||
                            !mirror.GetComponent<MeshRenderer>().sharedMaterial.HasProperty("_PaneUV") ||
                            !mirror.GetComponent<MeshRenderer>().sharedMaterial.HasProperty("_Condensation"))
                            throw new InvalidOperationException("Sprawdź MSAA, tryb Forward i materiał tafli lustra.");
                        Vector3 eye = mirror.Viewer.transform.position;
                        if ((mirror.Reflect(mirror.Reflect(eye)) - eye).sqrMagnitude > .000001f ||
                            Vector3.Dot(mirror.transform.position - eye, mirror.transform.forward) <= 0f)
                            throw new InvalidOperationException("Sprawdź orientację płaszczyzny lustra.");
                        mirrors++;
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
                if (passengers != 1) throw new InvalidOperationException("Dodaj jednego biznesmena do kabiny.");
                if (mirrors != 1) throw new InvalidOperationException("W kabinie powinno być jedno lustro.");
                foreach (var (name, width, height) in new[] { ("Kolor", 2048, 2048), ("Twarz", 2048, 2048),
                    ("Relief", 2048, 2048), ("Negatyw", 1024, 1024), ("Wstawki", 1024, 512), ("Wlosy", 2048, 1024) })
                {
                    var texture = Resources.Load<Texture2D>("Marian/MarianV2_" + name);
                    if (!texture || texture.width < width || texture.height < height ||
                        texture.mipmapCount < 2 || texture.filterMode != FilterMode.Trilinear || texture.anisoLevel < 4)
                        throw new InvalidOperationException("Sprawdź rozdzielczość, mipmapy i filtrację tekstury MarianV2_" + name + ".");
                }
                var relief = AssetImporter.GetAtPath("Assets/Resources/Marian/MarianV2_Relief.png") as TextureImporter;
                if (!relief || relief.textureType != TextureImporterType.NormalMap)
                    throw new InvalidOperationException("W imporcie MarianV2_Relief.png ustaw Texture Type: Normal map.");
                // Unity below 6000.5 mixes imported and calculated normals here.
                // Every expression then shows the bare triangles of the skin.
                var face = AssetImporter.GetAtPath("Assets/Resources/Marian/MarianV2.fbx") as ModelImporter;
                if (!face || !face.importBlendShapes || face.importNormals != ModelImporterNormals.Import ||
                    face.importBlendShapeNormals != ModelImporterNormals.None)
                    throw new InvalidOperationException("W imporcie MarianV2.fbx ustaw Normals: Import oraz Blend Shape Normals: None.");
                foreach (string name in new[] { "Digit", "Lustro", "Zmiennik" })
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Materials/" + name + ".shader");
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Sprawdź shader " + name + ".");
                }
                foreach (string name in new[] { "Wnetrze", "Obraz", "Przycisk", "Wskaznik", "Poswiata" })
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Korytarze/Shadery/" + name + ".shader");
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Sprawdź shader korytarzy " + name + ".");
                }
                foreach (string name in new[] { "Korytarz/Zjawa", "Menu/Jasnosc", "Monsters/PajeczakSkora", "Monsters/Odnoze" })
                {
                    var shader = Resources.Load<Shader>(name);
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Sprawdź shader " + name + ".");
                }
                if (!Resources.Load<GameObject>("Monsters/Pajeczak") || !Resources.Load<Texture2D>("Monsters/Pajeczak_Kolor"))
                    throw new InvalidOperationException("Brak modelu lub koloru Pająka w Resources/Monsters.");
                if (!Resources.Load<Material>("Korytarz/Zjawa") || !Resources.Load<Material>("Korytarz/Oczy"))
                    throw new InvalidOperationException("Brak materiałów gościa z próby 29 w Resources/Korytarz.");
                foreach (string name in new[] { "heel", "slam", "breath", "door_tap", "latch", "glass", "button", "electric" })
                    if (!Resources.Load<AudioClip>("Audio/" + name))
                        throw new InvalidOperationException("Brak dźwięku zdarzenia w Resources/Audio/" + name);
                foreach (string name in new[] { "Tytul", "Tytul_Swiatlo", "Przyciski", "Skrzydlo" })
                    if (!Resources.Load<Texture2D>("Menu/" + name))
                        throw new InvalidOperationException("Brak obrazu menu " + name + ".");
                foreach (string name in new[] { "Helena/Odbicie", "Marian/MarianSkin", "Marian/Odbitka", "Monsters/Kontakt" })
                {
                    var shader = Resources.Load<Shader>(name);
                    if (!shader || ShaderUtil.ShaderHasError(shader))
                        throw new InvalidOperationException("Sprawdź shader pasażera " + name + ".");
                }
                LiftChecks.CheckShift();
                LiftChecks.CheckTestPlans();
                LiftChecks.CheckCast();
                LiftChecks.CheckHallEvents();
                LiftChecks.CheckMotion();
                LiftChecks.CheckAvatar();
                LiftChecks.CheckWatch();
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
                MotionProbe.Check(stage.transform, AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Biznesmen.mat"));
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
