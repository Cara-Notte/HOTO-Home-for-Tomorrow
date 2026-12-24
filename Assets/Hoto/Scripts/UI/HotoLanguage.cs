using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace Hoto
{
    // Source strings remain unchanged for simulation, layout keys and save compatibility.
    // TMP invokes this only when preparing the displayed text.
    internal sealed class HotoLanguage : ITextPreprocessor
    {
        internal static readonly string[] Names = { "English", "Bahasa Indonesia", "简体中文", "Español", "日本語", "한국어", "Русский", "Português" };
        internal static readonly string[] Codes = { "en", "id", "zh-Hans", "es", "ja", "ko", "ru", "pt" };
        const string Preference = "Hoto.Language";
#if UNITY_WEBGL && !UNITY_EDITOR
        static readonly bool testing = false;
#else
        readonly bool testing = Array.IndexOf(Environment.GetCommandLineArgs(), "-hoto-self-test") >= 0;
#endif
        readonly Dictionary<string, string[]> phrases = new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> rendered = new();
        static readonly Regex Numbers = new(@"\d+(?:[.,:]\d+)*");
        static readonly Regex Separators = new(@"(\n| +[·|/–\-] +| {2,}|: | +(?=\()|(?<=\)) +)");
        static readonly Regex Fragments = new(@"[A-Za-z]+(?:['-][A-Za-z]+)*(?: [A-Za-z]+(?:['-][A-Za-z]+)*)*");
        internal int Index { get; private set; }
        internal Font UnicodeFont { get; private set; }
        internal TMP_FontAsset Glyphs { get; private set; }

        // The browser fetches this face after English play begins, or first for other languages.
        internal void AttachGlyphs(Font face)
        {
            UnicodeFont = face;
            Glyphs = TMP_FontAsset.CreateFontAsset(UnicodeFont, 40, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                2048, 2048, AtlasPopulationMode.Dynamic);
            Glyphs.isMultiAtlasTexturesEnabled = true;
            Glyphs.name = "Hoto multilingual";
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        internal void AddLanguages(string table)
        {
            foreach (var line in table.Split('\n'))
            {
                var full = line.Split('|');
                if (full.Length != Codes.Length) throw new FormatException("Translation columns: " + line);
                // Keep the first two columns, which can hold wording supplied by the host.
                Array.Copy(full, 2, phrases[SingleSpaces(full[0])], 2, Codes.Length - 2);
            }
        }
#endif

        internal HotoLanguage()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            AttachGlyphs(Resources.Load<Font>("NotoSansCJKsc-Regular"));
#endif
            foreach (var table in Resources.LoadAll<TextAsset>("Languages"))
            foreach (var line in table.text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("//")) continue;
                var row = line.TrimEnd('\r').Split('|');
#if UNITY_WEBGL && !UNITY_EDITOR
                // The browser starts with English and Indonesian. AddLanguages brings the others.
                if (row.Length == 2) Array.Resize(ref row, Codes.Length);
#endif
                if (row.Length != Codes.Length) throw new FormatException(table.name + " translation columns: " + row[0]);
                phrases.Add(SingleSpaces(row[0]), row);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            var startup = SaverBridge.Config;
            Index = Math.Max(0, Array.IndexOf(Codes, startup.language));
            foreach (var item in startup.translations)
            {
                if (string.IsNullOrEmpty(item.value)) continue;
                if (phrases.TryGetValue(SingleSpaces(item.source), out var row))
                {
                    int placeholder = 0;
                    if (row[0].Contains("#")) row[0] = Regex.Replace(row[0], "#", _ => "{" + placeholder++ + "}");
                    row[Index] = item.value;
                }
            }
#else
            Index = testing ? 0 : Math.Max(0, Array.IndexOf(Codes, PlayerPrefs.GetString(Preference, "en")));
#endif
        }

        // Every run of white space becomes one space. Most phrases already look that way.
        static string SingleSpaces(string text)
        {
            bool tidy = true, space = false;
            foreach (char c in text)
            {
                bool white = char.IsWhiteSpace(c);
                if (white && (space || c != ' ')) { tidy = false; break; }
                space = white;
            }
            if (tidy) return text;
            var result = new System.Text.StringBuilder(text.Length);
            space = false;
            foreach (char c in text)
            {
                bool white = char.IsWhiteSpace(c);
                if (!white) result.Append(c);
                else if (!space) result.Append(' ');
                space = white;
            }
            return result.ToString();
        }

        internal void Select(int index)
        {
            Index = index;
            rendered.Clear();
#if UNITY_WEBGL && !UNITY_EDITOR
            SaverBridge.Language(Codes[index]);
#endif
            if (testing) return;
            PlayerPrefs.SetString(Preference, Codes[index]);
            PlayerPrefs.Save();
        }

        public string PreprocessText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
#if !UNITY_WEBGL || UNITY_EDITOR
            if (Index == 0) return text;
#endif
            if (rendered.TryGetValue(text, out var cached)) return cached;
            string result = TranslateLine(text);
            if (rendered.Count > 2048) rendered.Clear();
            rendered[text] = result;
            return result;
        }

        string Exact(string source)
        {
            if (phrases.TryGetValue(source, out var row)) return row[Index];
            if (!Numbers.IsMatch(source)) return null;
            string pattern = Numbers.Replace(source, "#");
            if (!phrases.TryGetValue(pattern, out row)) return null;
            var values = Numbers.Matches(source);
            string translated = row[Index];
            for (int i = 0; i < values.Count; i++)
            {
                var value = values[i].Value;
#if UNITY_WEBGL && !UNITY_EDITOR
                if (Index <= 1 && !source.Contains(":") && value.Length > 3) value = SaverBridge.HotoNumber(value);
#endif
                translated = translated.Replace("{" + i + "}", value);
            }
            return translated;
        }

        string TranslateLine(string text)
        {
            string whole = Exact(SingleSpaces(text.Trim()));
            if (whole != null) return whole;
            // Composite HUD rows consist of translated labels, numeric values and separators.
            var parts = Separators.Split(text);
            for (int i = 0; i < parts.Length; i += 2)
            {
                string piece = parts[i];
                parts[i] = Exact(piece) ?? Fragments.Replace(piece, m => Exact(m.Value) ?? m.Value);
            }
            return string.Concat(parts);
        }
    }
}
