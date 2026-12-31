using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Winda.Testy
{
    // Reads the text files of Unity: scenes, materials and .meta. Every document becomes a map of fields.
    // A field is a string, a List<object> or another Dictionary<string, object>.
    sealed class UnityFile
    {
        public sealed class Document
        {
            public long Id;
            public string Type;
            public Dictionary<string, object> Fields;
        }

        public readonly List<Document> Documents = new List<Document>();
        readonly List<string> lines;
        int at;

        // A .meta file has only one part without a header.
        public static Dictionary<string, object> Meta(string path) => (Dictionary<string, object>)new UnityFile(File.ReadAllLines(path)).Block(0);

        UnityFile(string[] text) => lines = new List<string>(text);

        public UnityFile(string path) : this(File.ReadAllLines(path))
        {
            while (at < lines.Count)
            {
                string line = lines[at++];
                if (!line.StartsWith("--- !u!")) continue;
                string id = line.Substring(line.IndexOf('&') + 1).Split(' ')[0];
                var body = Block(0) as Dictionary<string, object>;
                foreach (var pair in body)
                    Documents.Add(new Document { Id = long.Parse(id, CultureInfo.InvariantCulture), Type = pair.Key, Fields = pair.Value as Dictionary<string, object> });
            }
        }

        static int Indent(string line)
        {
            int count = 0;
            while (count < line.Length && line[count] == ' ') ++count;
            return count;
        }

        bool Here(int indent) => at < lines.Count && lines[at].Length > indent && Indent(lines[at]) == indent && !lines[at].StartsWith("---");
        bool Item(int indent) => Here(indent) && lines[at].Substring(indent).StartsWith("- ");

        object Block(int indent)
        {
            if (Item(indent))
            {
                var list = new List<object>();
                while (Item(indent))
                {
                    string rest = lines[at].Substring(indent + 2);
                    if (rest[0] != '{' && rest[0] != '[' && rest[0] != '"' && Colon(rest) > 0)
                    {
                        // The first field stands in the same line as the dash.
                        lines[at] = new string(' ', indent + 2) + rest;
                        list.Add(Block(indent + 2));
                    }
                    else
                    {
                        ++at;
                        list.Add(Value(rest));
                    }
                }
                return list;
            }
            var map = new Dictionary<string, object>();
            while (Here(indent) && !Item(indent))
            {
                string line = lines[at++].Substring(indent);
                int colon = Colon(line);
                if (colon < 0) throw new InvalidDataException("Nieznany wiersz pliku Unity: " + line);
                string key = line.Substring(0, colon), rest = line.Substring(colon + 1).Trim();
                if (rest != "") map[key] = Value(rest);
                else if (at < lines.Count && Indent(lines[at]) > indent && lines[at].Trim() != "") map[key] = Block(Indent(lines[at]));
                else map[key] = Item(indent) ? Block(indent) : "";
            }
            return map;
        }

        static int Colon(string line)
        {
            int colon = line.IndexOf(": ", StringComparison.Ordinal);
            return colon >= 0 ? colon : line.EndsWith(":") ? line.Length - 1 : -1;
        }

        object Value(string text)
        {
            if (text[0] == '"')
            {
                // A long text continues in the next lines.
                while (!Closed(text) && at < lines.Count) text += " " + lines[at++].Trim();
                return Unescape(text.Substring(1, text.Length - 2));
            }
            if (text[0] == '\'') return text.Substring(1, text.Length - 2).Replace("''", "'");
            if (text == "[]") return new List<object>();
            if (text == "{}") return new Dictionary<string, object>();
            if (text[0] != '{') return text;
            while (!text.EndsWith("}") && at < lines.Count) text += " " + lines[at++].Trim();
            var map = new Dictionary<string, object>();
            foreach (var part in text.Substring(1, text.Length - 2).Split(','))
            {
                int colon = part.IndexOf(':');
                map[part.Substring(0, colon).Trim()] = part.Substring(colon + 1).Trim();
            }
            return map;
        }

        static bool Closed(string text)
        {
            int slashes = 0;
            for (int i = text.Length - 2; i >= 0 && text[i] == '\\'; --i) ++slashes;
            return text.Length > 1 && text[text.Length - 1] == '"' && slashes % 2 == 0;
        }

        static string Unescape(string text)
        {
            var result = new StringBuilder();
            for (int i = 0; i < text.Length; ++i)
            {
                if (text[i] != '\\') { result.Append(text[i]); continue; }
                char code = text[++i];
                int digits = code == 'u' ? 4 : code == 'x' ? 2 : 0;
                if (digits == 0) { result.Append(code == 'n' ? '\n' : code == 't' ? '\t' : code); continue; }
                result.Append((char)Convert.ToInt32(text.Substring(i + 1, digits), 16));
                i += digits;
            }
            return result.ToString();
        }

        // ---- fields as Unity types ------------------------------------------------
        public static float Number(object value) => float.Parse((string)value, NumberStyles.Float, CultureInfo.InvariantCulture);
        static float Part(object map, string name) => Number(((Dictionary<string, object>)map)[name]);
        public static Vector2 Pair(object map) => new Vector2(Part(map, "x"), Part(map, "y"));
        public static Vector3 Point(object map) => new Vector3(Part(map, "x"), Part(map, "y"), Part(map, "z"));
        public static Vector4 Four(object map) => new Vector4(Part(map, "x"), Part(map, "y"), Part(map, "z"), Part(map, "w"));
        public static Quaternion Turn(object map) => new Quaternion(Part(map, "x"), Part(map, "y"), Part(map, "z"), Part(map, "w"));
        public static Color Tint(object map) => new Color(Part(map, "r"), Part(map, "g"), Part(map, "b"), Part(map, "a"));
        // The number inside this file and the file itself, null for the same one.
        public static (long id, string guid) Link(object map)
        {
            var link = (Dictionary<string, object>)map;
            return (long.Parse((string)link["fileID"], CultureInfo.InvariantCulture), link.TryGetValue("guid", out var guid) ? (string)guid : null);
        }
    }
}
