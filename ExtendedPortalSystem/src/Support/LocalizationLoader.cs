using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace ExtendedPortalSystem
{
    /// <summary>
    /// Registers the translations with Jotunn.
    ///
    /// Every "&lt;modname&gt;.&lt;language&gt;.json" of the project's Localizations folder is built into the DLL, so the mod
    /// works as a single file. A file with the same name placed next to the DLL overrides the built-in one: its texts
    /// replace the built-in texts with the same key (keys it lacks keep the built-in text), and a language that
    /// has no built-in file can be added the same way. The language part of the name must be a Valheim language
    /// name (English, Ukrainian, Russian, German, Portuguese_Brazilian, ...); Jotunn applies the texts when that
    /// language is selected, and Valheim falls back to English for keys a language lacks.
    /// </summary>
    internal static class LocalizationLoader
    {
        // Every built-in translation is a resource called "Localizations.ExtendedPortalSystem.<Language>.json".
        private const string ResourcePrefix = "Localizations.";

        /// <summary>Registers all translations: the files built into the DLL first, then the files next to the DLL on top of them, then one call to Jotunn per language.</summary>
        internal static void Load(string pluginDirectory, string modName)
        {
            // language -> (token -> text)
            Dictionary<string, Dictionary<string, string>> languages =
                new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            int builtIn = 0;
            int overrides = 0;

            // 1. The built-in files.
            Assembly assembly = typeof(LocalizationLoader).Assembly;
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal)) { continue; }

                string language = LanguageOf(resource.Substring(ResourcePrefix.Length), modName);
                if (language == null) { continue; }

                try
                {
                    using (Stream stream = assembly.GetManifestResourceStream(resource))
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
                    {
                        Merge(languages, language, FlatJson.Parse(reader.ReadToEnd()));
                    }
                    builtIn++;
                }
                catch (Exception e)
                {
                    Log.Warn($"Could not load the built-in localization '{resource}': {e.Message}");
                }
            }

            // 2. The files next to the DLL: they override the built-in ones.
            if (!string.IsNullOrEmpty(pluginDirectory) && Directory.Exists(pluginDirectory))
            {
                foreach (string path in Directory.GetFiles(pluginDirectory, modName + ".*.json"))
                {
                    string language = LanguageOf(Path.GetFileName(path), modName);
                    if (language == null)
                    {
                        Log.Warn($"Skipping '{Path.GetFileName(path)}': expected {modName}.<Language>.json");
                        continue;
                    }

                    try
                    {
                        Merge(languages, language, FlatJson.Parse(File.ReadAllText(path, Encoding.UTF8)));
                        overrides++;
                        Log.Debug($"Localization '{language}' overridden by {path}");
                    }
                    catch (Exception e)
                    {
                        Log.Warn($"Could not load localization '{Path.GetFileName(path)}': {e.Message}");
                    }
                }
            }

            // 3. Hand the result to Jotunn.
            CustomLocalization localization = LocalizationManager.Instance.GetLocalization();
            foreach (KeyValuePair<string, Dictionary<string, string>> language in languages)
            {
                localization.AddJsonFile(language.Key, FlatJson.Write(language.Value));
            }
            Log.Debug($"Localization: {builtIn} built-in file(s), {overrides} file(s) next to the DLL, {languages.Count} language(s).");

            if (languages.Count == 0)
            {
                Log.Warn($"No {modName}.<Language>.json localization found; texts will show as raw keys.");
            }
            else if (!languages.ContainsKey("English"))
            {
                Log.Warn($"{modName}.English.json is missing; languages without a file will show raw keys.");
            }
        }

        /// <summary>"ExtendedPortalSystem.German.json" gives "German"; anything that does not fit gives null.</summary>
        private static string LanguageOf(string fileName, string modName)
        {
            string name = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? fileName.Substring(0, fileName.Length - ".json".Length)
                : fileName;

            if (!name.StartsWith(modName + ".", StringComparison.Ordinal)) { return null; }

            string language = name.Substring(modName.Length + 1);
            return language.Length == 0 || language.IndexOf('.') >= 0 ? null : language;
        }

        /// <summary>Adds the texts to the language, replacing the texts that are already there with the same key.</summary>
        private static void Merge(Dictionary<string, Dictionary<string, string>> languages, string language, Dictionary<string, string> texts)
        {
            if (!languages.TryGetValue(language, out Dictionary<string, string> target))
            {
                target = new Dictionary<string, string>();
                languages[language] = target;
            }
            foreach (KeyValuePair<string, string> text in texts) { target[text.Key] = text.Value; }
        }
    }

    /// <summary>A reader and a writer for the only JSON this mod has: one object of text keys and text values.</summary>
    internal static class FlatJson
    {
        /// <summary>Reads a flat JSON object of text keys and text values; throws FormatException on anything else.</summary>
        internal static Dictionary<string, string> Parse(string json)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            int i = 0;

            SkipSpace(json, ref i);
            Expect(json, ref i, '{');
            SkipSpace(json, ref i);

            // An empty object {} has no texts.
            if (i < json.Length && json[i] == '}') { return result; }

            while (true)
            {
                SkipSpace(json, ref i);
                string key = ReadString(json, ref i);
                SkipSpace(json, ref i);
                Expect(json, ref i, ':');
                SkipSpace(json, ref i);
                // Later keys replace earlier ones with the same name.
                result[key] = ReadString(json, ref i);
                SkipSpace(json, ref i);

                if (i < json.Length && json[i] == ',') { i++; continue; }
                Expect(json, ref i, '}');
                return result;
            }
        }

        /// <summary>Writes the texts as a flat JSON object.</summary>
        internal static string Write(Dictionary<string, string> texts)
        {
            StringBuilder text = new StringBuilder("{\n");
            bool first = true;
            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (!first) { text.Append(",\n"); }
                first = false;
                text.Append("  ").Append(Quote(pair.Key)).Append(": ").Append(Quote(pair.Value));
            }
            return text.Append("\n}").ToString();
        }

        /// <summary>A text in double quotes, with the characters JSON requires escaped.</summary>
        private static string Quote(string value)
        {
            StringBuilder text = new StringBuilder("\"");
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': text.Append("\\\""); break;
                    case '\\': text.Append("\\\\"); break;
                    case '\n': text.Append("\\n"); break;
                    case '\r': text.Append("\\r"); break;
                    case '\t': text.Append("\\t"); break;
                    default:
                        // Control characters are written as \uXXXX; everything else (also non-Latin letters) is written as it is.
                        if (c < ' ') { text.Append("\\u").Append(((int)c).ToString("x4")); }
                        else { text.Append(c); }
                        break;
                }
            }
            return text.Append('"').ToString();
        }

        /// <summary>Moves the position over white space.</summary>
        private static void SkipSpace(string json, ref int i)
        {
            while (i < json.Length && char.IsWhiteSpace(json[i])) { i++; }
        }

        /// <summary>Moves the position over the expected character, or throws FormatException if it is not there.</summary>
        private static void Expect(string json, ref int i, char expected)
        {
            if (i >= json.Length || json[i] != expected)
            {
                throw new FormatException($"'{expected}' expected at position {i}");
            }
            i++;
        }

        /// <summary>Reads a JSON text in double quotes, starting at the position, and moves the position past it.</summary>
        private static string ReadString(string json, ref int i)
        {
            Expect(json, ref i, '"');
            StringBuilder text = new StringBuilder();

            while (i < json.Length)
            {
                char c = json[i++];
                if (c == '"') { return text.ToString(); }
                if (c != '\\') { text.Append(c); continue; }

                if (i >= json.Length) { break; }
                char escaped = json[i++];
                switch (escaped)
                {
                    case '"': text.Append('"'); break;
                    case '\\': text.Append('\\'); break;
                    case '/': text.Append('/'); break;
                    case 'b': text.Append('\b'); break;
                    case 'f': text.Append('\f'); break;
                    case 'n': text.Append('\n'); break;
                    case 'r': text.Append('\r'); break;
                    case 't': text.Append('\t'); break;
                    // A \uXXXX escape is four hexadecimal digits.
                    case 'u':
                        if (i + 4 > json.Length) { throw new FormatException("incomplete \\u escape"); }
                        text.Append((char)Convert.ToInt32(json.Substring(i, 4), 16));
                        i += 4;
                        break;
                    default:
                        throw new FormatException($"unknown escape '\\{escaped}' at position {i - 1}");
                }
            }
            throw new FormatException("the text is not closed");
        }
    }
}
