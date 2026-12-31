using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Winda.Testy
{
    // The repository itself: pairs of files that Unity needs, links in the documents and the numbers of
    // the trials. Git knows also the files that were not downloaded for the tests.
    static class Files
    {
        public static IEnumerable<(string name, Action run)> All(Project project, string repository, Action<string> warn)
        {
            // A copy downloaded as a ZIP does not know which files belong to the project.
            if (Directory.Exists(Path.Combine(repository, ".git")) || File.Exists(Path.Combine(repository, ".git")))
            {
                yield return ("pliki .meta", () => Meta(project, repository));
                yield return ("linki w dokumentach", () => Links(repository));
            }
            else warn("Kopia bez Gita. Pliki .meta i linki w dokumentach nie zostały sprawdzone.");
            yield return ("numery prób w katalogu zdarzeń", () => Catalogue(project));
            yield return ("szkielety zgodne z modelami", () => Skeletons(project, repository, warn));
        }

        static void Report(List<string> faults)
        {
            if (faults.Count == 0) return;
            string more = faults.Count > 12 ? $"\n…i jeszcze {faults.Count - 12}." : "";
            throw new InvalidOperationException(string.Join("\n", faults.Take(12)) + more);
        }

        // ---- git ------------------------------------------------------------------
        static string[] Git(string repository, string arguments)
        {
            var start = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = repository, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, UseShellExecute = false
            };
            using var git = Process.Start(start);
            var complaint = new StringBuilder();
            git.ErrorDataReceived += (sender, line) => complaint.AppendLine(line.Data);
            git.BeginErrorReadLine();
            string text = git.StandardOutput.ReadToEnd();
            git.WaitForExit();
            if (git.ExitCode != 0) throw new InvalidOperationException($"git {arguments}: {complaint}");
            return text.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }

        // Files saved in Git and new ones that wait for it, without those just removed.
        static HashSet<string> Everything(string repository)
        {
            var files = new HashSet<string>(Git(repository, "ls-files -z --cached --others --exclude-standard"));
            files.ExceptWith(Git(repository, "ls-files -z --deleted"));
            return files;
        }

        static IEnumerable<string> Folders(IEnumerable<string> files)
        {
            var folders = new HashSet<string>();
            foreach (var file in files)
                for (int slash = file.LastIndexOf('/'); slash > 0; slash = file.LastIndexOf('/', slash - 1))
                    if (!folders.Add(file.Substring(0, slash))) break;
            return folders;
        }

        // ---- .meta ----------------------------------------------------------------
        // Unity gives a new number to an asset without .meta, and everything that used it loses the link.
        static void Meta(Project project, string repository)
        {
            const string assets = "Horror/Assets/";
            var files = new HashSet<string>(Everything(repository).Where(file => file.StartsWith(assets)));
            var things = new HashSet<string>(files.Where(file => !file.EndsWith(".meta")).Concat(Folders(files)).Where(path => path.StartsWith(assets)));
            var faults = new List<string>();
            foreach (var thing in things.OrderBy(path => path))
            {
                bool ignored = thing.Split('/').Any(part => part.StartsWith(".") || part.EndsWith("~"));
                if (!ignored && !files.Contains(thing + ".meta")) faults.Add($"Brakuje pliku {thing}.meta. Dodaj go razem z zasobem.");
            }
            var owners = new Dictionary<string, string>();
            foreach (var meta in files.Where(file => file.EndsWith(".meta")).OrderBy(path => path))
            {
                string thing = meta.Substring(0, meta.Length - 5);
                if (!things.Contains(thing)) faults.Add($"Plik {meta} został bez swojego zasobu.");
                string guid = Project.Guid(Path.Combine(repository, meta));
                if (!Regex.IsMatch(guid, "^[0-9a-f]{32}$")) faults.Add($"Plik {meta} ma zły numer guid.");
                if (owners.TryGetValue(guid, out var other)) faults.Add($"Zasoby {other} i {thing} mają ten sam numer guid.");
                owners[guid] = thing;
            }
            Report(faults);
        }

        // ---- documents ------------------------------------------------------------
        static void Links(string repository)
        {
            var files = Everything(repository);
            var folders = new HashSet<string>(Folders(files));
            var headings = new Dictionary<string, HashSet<string>>();
            var faults = new List<string>();
            foreach (var document in files.Where(file => file.EndsWith(".md")).OrderBy(path => path))
            {
                string text = Regex.Replace(File.ReadAllText(Path.Combine(repository, document)), @"```.*?```|`[^`\n]*`", "", RegexOptions.Singleline);
                foreach (Match link in Regex.Matches(text, @"\]\(\s*<?([^)\s>]+)>?[^)]*\)"))
                {
                    string address = Uri.UnescapeDataString(link.Groups[1].Value);
                    if (Regex.IsMatch(address, "^[a-z]+:")) continue;
                    string[] parts = address.Split('#');
                    string target = parts[0] == "" ? document : Resolve(document, parts[0]);
                    if (!files.Contains(target) && !folders.Contains(target)) faults.Add($"{document}: link {address} prowadzi donikąd.");
                    else if (parts.Length > 1 && target.EndsWith(".md") && !Headings(repository, target, headings).Contains(parts[1]))
                        faults.Add($"{document}: w pliku {target} nie ma nagłówka #{parts[1]}.");
                }
            }
            Report(faults);
        }

        static string Resolve(string document, string address)
        {
            var path = new List<string>(document.Split('/'));
            path.RemoveAt(path.Count - 1);
            foreach (var part in address.TrimEnd('/').Split('/'))
                if (part == "..") { if (path.Count > 0) path.RemoveAt(path.Count - 1); }
                else if (part != ".") path.Add(part);
            return string.Join("/", path);
        }

        // Addresses that GitHub gives to the headings: small letters, no punctuation, spaces as hyphens.
        static HashSet<string> Headings(string repository, string document, Dictionary<string, HashSet<string>> known)
        {
            if (known.TryGetValue(document, out var found)) return found;
            known[document] = found = new HashSet<string>();
            bool code = false;
            foreach (var line in File.ReadLines(Path.Combine(repository, document)))
            {
                if (line.StartsWith("```")) code = !code;
                var heading = Regex.Match(line, @"^#{1,6}\s+(.+?)\s*#*\s*$");
                if (code || !heading.Success) continue;
                string words = Regex.Replace(heading.Groups[1].Value, @"!?\[([^\]]*)\]\([^)]*\)", "$1");
                string address = Regex.Replace(words.ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-');
                string name = address;
                for (int i = 1; !found.Add(name); ++i) name = address + "-" + i;
            }
            return found;
        }

        // Every number under K has its description.
        static void Catalogue(Project project)
        {
            string text = File.ReadAllText(Path.Combine(project.Root, "Zdarzenia.md"));
            var faults = new List<string>();
            foreach (TestEvent id in Enum.GetValues(typeof(TestEvent)))
                if (!Regex.IsMatch(text, $@"\*\*{(int)id:00}\b|^#+ {(int)id:00}\b", RegexOptions.Multiline))
                    faults.Add($"W Horror/Zdarzenia.md nie ma próby {(int)id:00} {id}.");
            Report(faults);
        }

        // ---- models ---------------------------------------------------------------
        static void Skeletons(Project project, string repository, Action<string> warn)
        {
            foreach (var guest in PassengerRoster.Sorted)
                if (guest.Figure != null && !project.Skeletons.Any(skeleton => skeleton.Model == guest.Figure.Model))
                    throw new InvalidOperationException($"{guest.Name}: w Testy/Dane nie ma szkieletu modelu {guest.Figure.Model}. " +
                        "Dopisz model do listy MODELE w Testy/Dane/eksport.py i uruchom ten skrypt.");
            foreach (var skeleton in project.Skeletons)
            {
                string path = "Horror/Assets/Resources/" + skeleton.Model + ".fbx", file = Path.Combine(repository, path);
                string now = null;
                if (File.Exists(file))
                {
                    byte[] content = File.ReadAllBytes(file), head = Encoding.ASCII.GetBytes($"blob {content.Length}\0");
                    now = Convert.ToHexString(SHA1.HashData(head.Concat(content).ToArray())).ToLowerInvariant();
                }
                else
                {
                    // „100644 number 0<tab>path”. The model itself was not downloaded.
                    var entry = Git(repository, $"ls-files -s -z -- \"{path}\"").FirstOrDefault();
                    if (entry == null) throw new InvalidOperationException($"Nie ma modelu {path}, a jego szkielet został w Testy/Dane.");
                    now = entry.Split(' ')[1];
                }
                if (now != skeleton.Source)
                    warn($"Model {path} zmienił się, a testy używają jego dawnego szkieletu. Uruchom Testy/Dane/eksport.py i zapisz nowe pliki .szkielet.");
            }
        }
    }
}
