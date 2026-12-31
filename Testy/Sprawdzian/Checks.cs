using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Winda.Testy
{
    // Everything from the menu Hotel → Sprawdź… A new check in that menu is found here by itself.
    static class Checks
    {
        const string Menu = "Hotel/Sprawdź ";

        public static IEnumerable<(string name, Action run)> All(Project project)
        {
            foreach (var type in typeof(LiftChecks).Assembly.GetTypes().OrderBy(type => type.Name))
                foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var entry = method.GetCustomAttribute<MenuItem>();
                    if (entry == null || !entry.path.StartsWith(Menu)) continue;
                    yield return (entry.path.Replace("/", " → "), () =>
                    {
                        Prepare(project);
                        try { method.Invoke(null, null); }
                        catch (TargetInvocationException error) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); }
                    });
                }
        }

        // The editor before Play: the real scene, materials and import settings.
        static void Prepare(Project project)
        {
            Engine.Clear(play: false);
            UnityEngine.Random.InitState(1);
            project.Connect();
            Debug.logged = (type, text) =>
            {
                if (type != LogType.Log) throw new InvalidOperationException(text);
            };
            AssetDatabase.loader = project.Load;
            AssetImporter.finder = path => Importer(Path.Combine(project.Root, path + ".meta"));
            SceneManager.opener = path => new Stage(project, play: false).Roots.ToArray();
        }

        static AssetImporter Importer(string meta)
        {
            var fields = UnityFile.Meta(meta);
            if (fields.TryGetValue("TextureImporter", out var picture))
                return new TextureImporter { textureType = (TextureImporterType)int.Parse((string)((Dictionary<string, object>)picture)["textureType"]) };
            if (!fields.TryGetValue("ModelImporter", out var model)) return null;
            var meshes = (Dictionary<string, object>)((Dictionary<string, object>)model)["meshes"];
            var tangents = (Dictionary<string, object>)((Dictionary<string, object>)model)["tangentSpace"];
            return new ModelImporter
            {
                importBlendShapes = (string)meshes["importBlendShapes"] == "1",
                importNormals = (ModelImporterNormals)int.Parse((string)tangents["normalImportMode"]),
                importBlendShapeNormals = (ModelImporterNormals)int.Parse((string)tangents["blendShapeNormalImportMode"])
            };
        }
    }
}
