using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // Private import cache. The existing OBJ uses centimetres and an inverted forward axis.
    // Unity generates the cache only when a local copy of the source model is available.
    public static class HotelBuild
    {
        const string Cache = "Assets/Resources/GuestCache";
        const string Scene = "Assets/Scenes/Hotel.unity";

        static void ImportOnce()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(Cache + "/Guest.asset"))
                ImportGuest();
        }

        [MenuItem("Hotel/Poprzedni prototyp/Importuj pasażera")]
        public static void ImportGuest()
        {
            const string oldName = "Humano_01BusinessOffice_01_Rhino";
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string[] candidates = {
                Path.GetFullPath(Path.Combine(project, "..", "..", "Modele", "Humano")),
                Path.Combine(project, "..", "..", oldName),
                Path.Combine(project, "..", oldName),
                Path.Combine(project, oldName)
            };
            const string meshFile = "Humano_01Business_01_30K.obj";
            const string textureFile = "Humano_01Business_01_Diffuse01.jpg";
            string folder = Array.Find(candidates, path =>
                File.Exists(Path.Combine(path, "ObjFbx", meshFile)) &&
                File.Exists(Path.Combine(path, "Maps", textureFile)));
            if (folder == null)
            {
                Debug.LogWarning("Brak plików w Modele/Humano. Prototyp użyje grafiki zastępczej.");
                return;
            }
            string obj = Path.Combine(folder, "ObjFbx", meshFile);
            string jpg = Path.Combine(folder, "Maps", textureFile);
            try
            {
                Mesh m = ParseObj(obj);
                if (!AssetDatabase.IsValidFolder(Cache)) AssetDatabase.CreateFolder("Assets/Resources", "GuestCache");
                File.Copy(jpg, Cache + "/Suit.jpg", true);
                AssetDatabase.ImportAsset(Cache + "/Suit.jpg", ImportAssetOptions.ForceSynchronousImport);
                string target = Cache + "/Guest.asset";
                Mesh previous = AssetDatabase.LoadAssetAtPath<Mesh>(target);
                if (previous == null) AssetDatabase.CreateAsset(m, target);
                else { EditorUtility.CopySerialized(m, previous); EditorUtility.SetDirty(previous); UnityEngine.Object.DestroyImmediate(m); }
                AssetDatabase.SaveAssets();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Import gościa pominięty. Gra użyje grafiki zastępczej. " + e.Message);
            }
        }

        // Match per-corner indices across UV seams. Positions and normals use opposite handedness in Unity.
        static Mesh ParseObj(string src)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var normals = new List<Vector3>();
            var xyz = new List<Vector3>();
            var map = new List<Vector2>();
            var nrm = new List<Vector3>();
            var triangles = new List<int>();
            var keys = new Dictionary<string, int>();
            float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            int Index(string key)
            {
                if (keys.TryGetValue(key, out int id)) return id;
                string[] q = key.Split('/');
                id = xyz.Count;
                xyz.Add(points[int.Parse(q[0]) - 1]);
                map.Add(uv[int.Parse(q[1]) - 1]);
                nrm.Add(normals[int.Parse(q[2]) - 1]);
                keys.Add(key, id);
                return id;
            }
            char[] white = { ' ', '\t' };
            foreach (string line in File.ReadLines(src))
            {
                string[] row = line.Split(white, StringSplitOptions.RemoveEmptyEntries);
                if (row.Length < 3) continue;
                switch (row[0])
                {
                    case "v": points.Add(new Vector3(Num(row[1]), Num(row[2]), -Num(row[3])) * .01f); break;
                    case "vt": uv.Add(new Vector2(Num(row[1]), Num(row[2]))); break;
                    case "vn": normals.Add(new Vector3(Num(row[1]), Num(row[2]), -Num(row[3]))); break;
                    case "f":
                        for (int i = 3; i < row.Length; ++i)
                        {
                            triangles.Add(Index(row[1]));
                            triangles.Add(Index(row[i]));
                            triangles.Add(Index(row[i-1]));
                        }
                        break;
                }
            }
            if (triangles.Count < 3) throw new InvalidDataException("Brak trójkątów OBJ.");
            Mesh m = new Mesh { name = "Gość", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(xyz);
            m.SetUVs(0, map);
            m.SetNormals(nrm);
            m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            return m;
        }

        [MenuItem("Hotel/Poprzedni prototyp/Sprawdź zasoby")]
        public static void Validate()
        {
            void Require<T>(string resource) where T : UnityEngine.Object
            {
                if (!Resources.Load<T>(resource))
                    throw new InvalidDataException("Brak zasobu Resources/" + resource);
            }
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene))
                throw new InvalidDataException("Brak sceny " + Scene);
            foreach (string shader in new[] {"Film","HotelSurface","Glass","Letter"})
            {
                Require<Shader>("Shaders/"+shader);
                var loaded = Resources.Load<Shader>("Shaders/"+shader);
                foreach (var msg in ShaderUtil.GetShaderMessages(loaded))
                    if (msg.severity.ToString()=="Error") throw new InvalidDataException(shader+": "+msg.message);
            }
            foreach (string image in new[] {"case","faces","guests","halls","four","watch"})
                Require<Texture2D>("Stills/"+image);
            foreach (string sound in new[] {"room","motor","doors","bell","click","ring","line","pickup",
                "knock","breath","electric","shock","step"})
                Require<AudioClip>("Audio/"+sound);
            Require<TextAsset>("Data/night");
            var night = JsonUtility.FromJson<ShiftData>(Resources.Load<TextAsset>("Data/night").text);
            if (night?.rides==null || night.rides.Length==0)
                throw new InvalidDataException("Pusty grafik.");
            foreach (var r in night.rides)
                if (r.from<0 || r.to<0 || r.from>4 || r.to>4 || r.from==r.to || string.IsNullOrEmpty(r.line))
                    throw new InvalidDataException("Niewłaściwe wezwanie o "+r.hour);
            Debug.Log("Zmiennik. Sprawdzono zasoby oraz grafik ("+night.rides.Length+" kursów).");
        }

        [MenuItem("Hotel/Poprzedni prototyp/Zbuduj wersję Windows x64")]
        public static void Windows()
        {
            ImportOnce();
            Validate();
            PlayerSettings.productName = "Zmiennik";
            Directory.CreateDirectory("Builds/Windows");
            var opts = new BuildPlayerOptions {
                target = BuildTarget.StandaloneWindows64,
                scenes = new[] { Scene },
                locationPathName = "Builds/Windows/Zmiennik.exe",
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Budowa gry nie powiodła się.");
        }
    }
}
