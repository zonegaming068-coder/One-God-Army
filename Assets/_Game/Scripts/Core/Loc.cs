using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Lightweight translation: the game is written in English, and texts are swapped for the chosen
    /// language when they are shown. Tables live in Resources/Loc/loc*.txt (en, es, pt, fr, de, tab separated).
    /// Texts with numbers or names inside match templates such as "WAVE {0}".
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Codes = { "en", "es", "pt", "fr", "de" };
        public static readonly string[] Names = { "ENGLISH", "ESPAÑOL", "PORTUGUÊS", "FRANÇAIS", "DEUTSCH" };
        const string PrefKey = "oga_lang";

        static int lang = -1;
        public static int Version { get; private set; }
        public static int Index { get { if (lang < 0) Init(); return lang; } }
        public static string Code => Codes[Index];
        public static bool English => Index == 0;

        static List<string[]> rows;
        static Dictionary<string, int> exact;
        static List<(Regex re, int row, int literal)> templates;
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        static readonly Regex inlineColor = new Regex(@"(<color=[^>]+>)(.*?)</color>", RegexOptions.Singleline);
        static readonly Regex wrapTag = new Regex(@"^(\s*(?:<[^>]+>)+)(.*?)((?:</[^>]+>)+\s*)$", RegexOptions.Singleline);

        static void Init()
        {
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            if (saved >= 0 && saved < Codes.Length) lang = saved;
            else
            {
                switch (Application.systemLanguage)
                {
                    case SystemLanguage.Spanish: lang = 1; break;
                    case SystemLanguage.Portuguese: lang = 2; break;
                    case SystemLanguage.French: lang = 3; break;
                    case SystemLanguage.German: lang = 4; break;
                    default: lang = 0; break;
                }
            }
        }

        public static void Set(int index)
        {
            lang = Mathf.Clamp(index, 0, Codes.Length - 1);
            PlayerPrefs.SetInt(PrefKey, lang);
            PlayerPrefs.Save();
            cache.Clear();
            Version++;
        }

        /// <summary>Reloads the tables (after editing them).</summary>
        public static void Reload() { rows = null; cache.Clear(); Version++; }

        public static void Next() => Set((Index + 1) % Codes.Length);

        static void Load()
        {
            rows = new List<string[]>();
            exact = new Dictionary<string, int>();
            templates = new List<(Regex, int, int)>();
            foreach (var file in new[] { "Loc/loc1", "Loc/loc2" })
            {
                var asset = Resources.Load<TextAsset>(file);
                if (asset == null) continue;
                foreach (var raw in asset.text.Split('\n'))
                {
                    var line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    var cols = line.Split('\t');
                    if (cols.Length < Codes.Length) continue;
                    for (int i = 0; i < cols.Length; i++) cols[i] = cols[i].Replace("\\n", "\n");
                    var key = cols[0];
                    if (exact.ContainsKey(key)) continue;
                    int row = rows.Count;
                    rows.Add(cols);
                    exact[key] = row;
                    if (key.Contains("{0}")) templates.Add((Compile(key), row, Regex.Replace(key, @"\{\d\}", "").Length));
                }
            }
            // The longer the fixed text, the more specific the template: try those first.
            templates.Sort((a, b) => b.literal.CompareTo(a.literal));
        }

        static Regex Compile(string key)
        {
            var sb = new StringBuilder("^");
            int i = 0;
            foreach (Match m in Regex.Matches(key, @"\{(\d)\}"))
            {
                sb.Append(Regex.Escape(key.Substring(i, m.Index - i)));
                sb.Append("(?<g").Append(m.Groups[1].Value).Append(">.+?)");
                i = m.Index + m.Length;
            }
            sb.Append(Regex.Escape(key.Substring(i))).Append('$');
            return new Regex(sb.ToString(), RegexOptions.Singleline | RegexOptions.CultureInvariant);
        }

        /// <summary>The text in the current language (or the text itself when there is no translation).</summary>
        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s) || English) return s;
            if (cache.TryGetValue(s, out var hit)) return hit;
            if (rows == null) Load();
            var r = Translate(s, 0) ?? s;
            if (cache.Count > 4000) cache.Clear();
            cache[s] = r;
            return r;
        }

        static bool HasLetters(string s)
        {
            foreach (var c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        static string Translate(string s, int depth)
        {
            if (depth > 4 || !HasLetters(s)) return null;
            if (exact.TryGetValue(s, out var row)) return rows[row][lang];

            foreach (var (re, trow, _) in templates)
            {
                var m = re.Match(s);
                if (!m.Success) continue;
                var outp = rows[trow][lang];
                for (int g = 0; g < 10; g++)
                {
                    var grp = m.Groups["g" + g];
                    if (!grp.Success) continue;
                    var val = grp.Value;
                    outp = outp.Replace("{" + g + "}", Translate(val, depth + 1) ?? val);
                }
                return outp;
            }

            if (s.IndexOf('\n') >= 0)
            {
                var parts = s.Split('\n');
                bool any = false;
                for (int i = 0; i < parts.Length; i++)
                {
                    var t = Translate(parts[i], depth + 1);
                    if (t != null) { parts[i] = t; any = true; }
                }
                return any ? string.Join("\n", parts) : null;
            }

            var w = wrapTag.Match(s);
            if (w.Success && w.Groups[2].Length > 0)
            {
                var inner = Translate(w.Groups[2].Value, depth + 1);
                if (inner != null) return w.Groups[1].Value + inner + w.Groups[3].Value;
            }

            // Highlighted values inside a sentence ("<color=#..>+5%</color> hero damage"):
            // translate the plain sentence, then highlight the same value again.
            if (s.IndexOf("<color=", System.StringComparison.Ordinal) >= 0)
            {
                var runs = new List<(string open, string inner)>();
                var plain = inlineColor.Replace(s, m => { runs.Add((m.Groups[1].Value, m.Groups[2].Value)); return m.Groups[2].Value; });
                if (runs.Count > 0 && plain != s)
                {
                    var t = Translate(plain, depth + 1);
                    if (t != null)
                    {
                        int from = 0;
                        foreach (var (open, inner) in runs)
                        {
                            var key = inner;
                            int i = inner.Length > 0 ? t.IndexOf(inner, from, System.StringComparison.Ordinal) : -1;
                            if (i < 0)
                            {
                                var num = Regex.Match(inner, @"\d+(?:[.,]\d+)?");
                                if (num.Success) { key = num.Value; i = t.IndexOf(key, from, System.StringComparison.Ordinal); }
                            }
                            if (i < 0) continue;
                            var tagged = open + key + "</color>";
                            t = t.Substring(0, i) + tagged + t.Substring(i + key.Length);
                            from = i + tagged.Length;
                        }
                        return t;
                    }
                }
            }

            var trimmed = s.Trim();
            if (trimmed.Length != s.Length && trimmed.Length > 0)
            {
                var t = Translate(trimmed, depth + 1);
                if (t != null) return s.Replace(trimmed, t);
            }
            return null;
        }
    }

    /// <summary>Keeps a TMP text in the chosen language, also when code changes it later.</summary>
    [DisallowMultipleComponent]
    public class LocText : MonoBehaviour
    {
        TMP_Text t;
        string source, shown;
        int version = -1;

        void Awake() { t = GetComponent<TMP_Text>(); }

        public void Apply()
        {
            if (t == null) t = GetComponent<TMP_Text>();
            if (t == null) return;
            var cur = t.text;
            if (!ReferenceEquals(cur, shown) && cur != shown) { source = cur; version = -1; }
            if (version == Loc.Version) return;
            version = Loc.Version;
            shown = Loc.T(source);
            if (shown != cur) t.text = shown;
        }

        void LateUpdate() => Apply();
    }
}
