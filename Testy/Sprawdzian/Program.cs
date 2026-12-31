using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Winda.Testy
{
    // dotnet run --project Testy/Sprawdzian [-- część nazwy sprawdzenia]
    static class Program
    {
        static readonly bool OnGitHub = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
        static readonly List<string> Warnings = new List<string>();

        static int Main(string[] arguments)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            string filter = string.Join(" ", arguments), repository = Repository();
            var project = new Project(Path.Combine(repository, "Horror"), Path.Combine(repository, "Testy/Dane"));
            var tests = Files.All(project, repository, Warnings.Add).Concat(Checks.All(project)).Concat(Game.All(project))
                .Where(test => test.name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (tests.Length == 0)
            {
                Console.WriteLine($"Nie ma sprawdzenia, które ma w nazwie „{filter}”.");
                return 1;
            }

            var results = new List<(string name, double seconds, string fault)>();
            foreach (var (name, run) in tests)
            {
                var watch = Stopwatch.StartNew();
                string fault = null;
                try { run(); }
                catch (Exception error) { fault = error.Message.Trim() + "\n" + Trail(error); }
                results.Add((name, watch.Elapsed.TotalSeconds, fault?.Trim()));
                Console.WriteLine($"{(fault == null ? "dobrze" : "BŁĄD  ")}  {name}  ({watch.Elapsed.TotalSeconds:0.0} s)");
                if (fault != null) Console.WriteLine("        " + fault.Trim().Replace("\n", "\n        "));
            }

            int bad = results.Count(result => result.fault != null);
            string summary = bad == 0
                ? $"Wszystko działa. Sprawdzeń: {results.Count}, czas: {results.Sum(result => result.seconds):0} s."
                : $"Nie działa: {bad} z {results.Count}.";
            foreach (var warning in Warnings) Console.WriteLine("uwaga   " + warning);
            Console.WriteLine(summary);
            if (OnGitHub) Publish(results, summary);
            return bad == 0 ? 0 : 1;
        }

        static string Repository()
        {
            foreach (var start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
                for (var folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
                    if (File.Exists(Path.Combine(folder.FullName, "Horror/Assets/Scenes/Winda.unity"))) return folder.FullName;
            throw new DirectoryNotFoundException("Uruchom sprawdzian z katalogu gry.");
        }

        // Where it happened: the lines of the game. The lines of the tests only when the test itself is broken.
        static string Trail(Exception error)
        {
            string stack = error.ToString().Replace('\\', '/');
            string[] Places(string folder) => Regex.Matches(stack, $@"({folder}/[^\n:]+\.cs):line (\d+)")
                .Select(match => $"→ {match.Groups[1].Value}:{match.Groups[2].Value}").Distinct().Take(6).ToArray();
            var places = Places("Horror/Assets");
            if (places.Length == 0 && !(error is InvalidOperationException)) places = Places("Testy");
            return string.Join("\n", places);
        }

        // Red and yellow notes next to the commit, and a table on the page of the run.
        static void Publish(List<(string name, double seconds, string fault)> results, string summary)
        {
            static string Escape(string text) => text.Replace("%", "%25").Replace("\r", "").Replace("\n", "%0A");
            foreach (var (name, _, fault) in results)
            {
                if (fault == null) continue;
                var place = Regex.Match(fault, @"→ (Horror/[^\n:]+):(\d+)");
                string where = place.Success ? $"file={place.Groups[1].Value},line={place.Groups[2].Value}," : "";
                Console.WriteLine($"::error {where}title={Escape(name).Replace(",", "%2C").Replace(":", "%3A")}::{Escape(fault)}");
            }
            foreach (var warning in Warnings) Console.WriteLine("::warning::" + Escape(warning));

            string path = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
            if (string.IsNullOrEmpty(path)) return;
            var page = new StringBuilder($"### {summary}\n\n| | Sprawdzenie | Czas |\n| --- | --- | ---: |\n");
            foreach (var (name, seconds, fault) in results) page.Append($"| {(fault == null ? "✅" : "❌")} | {name} | {seconds:0.0} s |\n");
            foreach (var (name, _, fault) in results)
                if (fault != null) page.Append($"\n**❌ {name}**\n\n```text\n{fault}\n```\n");
            foreach (var warning in Warnings) page.Append($"\n⚠️ {warning}\n");
            File.AppendAllText(path, page.ToString());
        }
    }
}
