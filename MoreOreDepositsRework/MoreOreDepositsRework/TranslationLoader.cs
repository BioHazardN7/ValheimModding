using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace MoreOreDepositsRework
{
    /// <summary>
    /// Registers the translations with Jotunn, the same way as ExtendedPortalSystem does.
    ///
    /// Every "MoreOreDepositsRework.&lt;Language&gt;.json" of the project's translations folder is built into the DLL. A file with
    /// the same name placed next to the DLL (or in a "translations" folder next to it) overrides the built-in one: its texts
    /// replace the built-in texts with the same key (keys it lacks keep the built-in text), and a language that has no built-in
    /// file can be added the same way. The language part of the name must be a Valheim language name (English, Ukrainian,
    /// Portuguese_Brazilian, ...). Valheim falls back to English for keys a language lacks.
    ///
    /// Localization is local to every player: the language of a dedicated server does not matter, each client shows its own.
    ///
    /// Load is called from Awake, before the game sets up its language. Two extra safety nets exist because the texts must not
    /// depend on that timing (another mod can set up the language again, a mod can replace a token): the texts are put into
    /// the game's text table every time the game sets up a language, and a check every few seconds repairs and logs a mismatch.
    /// </summary>
    internal static class TranslationLoader
    {
        private const string ResourcePrefix = "MoreOreDepositsRework.translations.";
        private const string BaseLanguage = "English";
        private static readonly string[] FilePrefixes = { "MoreOreDepositsRework.", "MoreOreDeposits." };   // the second is the old name

        // language -> (token -> text), built-in texts with the override files applied
        private static Dictionary<string, Dictionary<string, string>> final =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        internal static void Load(string pluginDirectory)
        {
            var languages = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            int builtIn = 0;
            int overrides = 0;

            // 1. The built-in files.
            Assembly assembly = typeof(TranslationLoader).Assembly;
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string language = LanguageOf(resource.Substring(ResourcePrefix.Length));
                if (language == null)
                {
                    continue;
                }

                try
                {
                    using (Stream stream = assembly.GetManifestResourceStream(resource))
                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    {
                        Merge(languages, language, FlatJson.Parse(reader.ReadToEnd()));
                    }
                    builtIn++;
                }
                catch (Exception e)
                {
                    Jotunn.Logger.LogWarning("Could not load the built-in translation '" + resource + "': " + e.Message);
                }
            }

            // 2. The files next to the DLL override the built-in ones.
            if (!string.IsNullOrEmpty(pluginDirectory))
            {
                foreach (string folder in new[] { pluginDirectory, Path.Combine(pluginDirectory, "translations") })
                {
                    if (!Directory.Exists(folder))
                    {
                        continue;
                    }

                    foreach (string path in Directory.GetFiles(folder, "*.json"))
                    {
                        string language = LanguageOf(Path.GetFileName(path));
                        if (language == null)
                        {
                            continue; // a JSON file of another mod
                        }

                        try
                        {
                            Merge(languages, language, FlatJson.Parse(File.ReadAllText(path, Encoding.UTF8)));
                            overrides++;
                            Jotunn.Logger.LogInfo("Translation override loaded: " + path + " (" + language + ")");
                        }
                        catch (Exception e)
                        {
                            Jotunn.Logger.LogWarning("Could not load the translation '" + Path.GetFileName(path) + "': " + e.Message);
                        }
                    }
                }
            }

            // 3. Hand the result to Jotunn.
            CustomLocalization localization = LocalizationManager.Instance.GetLocalization();
            foreach (KeyValuePair<string, Dictionary<string, string>> language in languages)
            {
                localization.AddJsonFile(language.Key, FlatJson.Write(language.Value));
            }
            final = languages;

            if (languages.Count == 0)
            {
                Jotunn.Logger.LogWarning("No MoreOreDepositsRework.<Language>.json translation found; texts will show as raw keys.");
            }
            else if (!languages.ContainsKey(BaseLanguage))
            {
                Jotunn.Logger.LogWarning("MoreOreDepositsRework.English.json is missing; languages without a file will show raw keys.");
            }

            string current = CurrentLanguage();
            Jotunn.Logger.LogInfo("Translations: " + builtIn + " built-in file(s), " + overrides + " override file(s), "
                + languages.Count + " language(s)." + (current != null ? " Game language: " + current : ""));

            // when the game has its text table already
            Apply(current, GameLocalization());
        }

        // ---------------------------------------------------------------- safety nets

        private static FieldInfo instanceField;
        private static bool instanceFieldLooked;

        /// <summary>
        /// The game's Localization if it exists already. Reading Localization.instance would create it (and set up the
        /// language) at a moment the mod does not control, so the private field is read instead.
        /// </summary>
        private static Localization GameLocalization()
        {
            try
            {
                if (!instanceFieldLooked)
                {
                    instanceField = AccessTools.Field(typeof(Localization), "m_instance");
                    instanceFieldLooked = true;
                }
                return instanceField != null ? instanceField.GetValue(null) as Localization : Localization.instance;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string CurrentLanguage()
        {
            try
            {
                MethodInfo method = AccessTools.Method(typeof(Localization), "GetSelectedLanguage");
                Localization game = GameLocalization();
                if (method != null && game != null)
                {
                    return method.Invoke(game, null) as string;
                }
            }
            catch (Exception)
            {
                // diagnostics only
            }
            return null;
        }

        /// <summary>Puts the texts of a language (English first, then the language) into the game's text table.</summary>
        internal static void Apply(string language, Localization target)
        {
            if (string.IsNullOrEmpty(language) || target == null || final.Count == 0)
            {
                return;
            }

            try
            {
                AddWords(target, Find(final, BaseLanguage));
                if (!string.Equals(language, BaseLanguage, StringComparison.OrdinalIgnoreCase))
                {
                    AddWords(target, Find(final, language));
                }
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogWarning("Could not apply the texts of '" + language + "': " + ex.Message);
            }
        }

        private const string ProbeKey = "MODR_GoldDeposit";
        private static int repairs;
        private static bool stillFailingReported;

        /// <summary>
        /// Asks the game for one of the mod's texts and compares it with what the current language must show. If something
        /// replaced it, the texts are put back and a warning is written. Called every few seconds from the plugin.
        /// </summary>
        internal static void Verify()
        {
            Localization game = GameLocalization();
            if (game == null || final.Count == 0)
            {
                return;
            }

            string language = CurrentLanguage();
            if (string.IsNullOrEmpty(language))
            {
                return;
            }

            string want = null;
            Dictionary<string, string> specific = Find(final, language);
            Dictionary<string, string> english = Find(final, BaseLanguage);
            if ((specific == null || !specific.TryGetValue(ProbeKey, out want)) && (english == null || !english.TryGetValue(ProbeKey, out want)))
            {
                return;
            }

            string got = game.Localize("$" + ProbeKey);
            if (got == want)
            {
                return;
            }

            Apply(language, game);
            string after = game.Localize("$" + ProbeKey);

            if (after == want)
            {
                repairs++;
                if (repairs <= 3)
                {
                    Jotunn.Logger.LogWarning("Translation check: language '" + language + "' showed '" + got + "' instead of '" + want
                        + "'. The texts of the mod were re-applied (something replaced them).");
                }
            }
            else if (!stillFailingReported)
            {
                stillFailingReported = true;
                Jotunn.Logger.LogWarning("Translation check failed: language '" + language + "', expected '" + want + "', the game shows '" + after
                    + "' even after the texts were re-applied. Another mod probably overrides the token '" + ProbeKey + "'.");
            }
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>"MoreOreDepositsRework.German.json" gives "German"; anything that does not fit gives null.</summary>
        private static string LanguageOf(string fileName)
        {
            string name = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? fileName.Substring(0, fileName.Length - ".json".Length)
                : fileName;

            foreach (string prefix in FilePrefixes)
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    string language = name.Substring(prefix.Length);
                    return language.Length == 0 || language.IndexOf('.') >= 0 ? null : language;
                }
            }
            return null;
        }

        private static Dictionary<string, string> Find(Dictionary<string, Dictionary<string, string>> source, string language)
        {
            Dictionary<string, string> result;
            return source.TryGetValue(language, out result) ? result : null;
        }

        private static void AddWords(Localization target, Dictionary<string, string> texts)
        {
            if (texts == null)
            {
                return;
            }
            foreach (KeyValuePair<string, string> text in texts)
            {
                target.AddWord(text.Key, text.Value);
            }
        }

        private static void Merge(Dictionary<string, Dictionary<string, string>> languages, string language, Dictionary<string, string> texts)
        {
            Dictionary<string, string> target;
            if (!languages.TryGetValue(language, out target))
            {
                target = new Dictionary<string, string>();
                languages[language] = target;
            }
            foreach (KeyValuePair<string, string> text in texts)
            {
                target[text.Key] = text.Value;
            }
        }
    }

    /// <summary>A reader and a writer for the only JSON this mod has: one object of text keys and text values.</summary>
    internal static class FlatJson
    {
        internal static Dictionary<string, string> Parse(string json)
        {
            var result = new Dictionary<string, string>();
            int i = 0;

            SkipSpace(json, ref i);
            if (i < json.Length && json[i] == '\uFEFF')
            {
                i++;
                SkipSpace(json, ref i);
            }
            Expect(json, ref i, '{');
            SkipSpace(json, ref i);

            if (i < json.Length && json[i] == '}')
            {
                return result;
            }

            while (true)
            {
                SkipSpace(json, ref i);
                string key = ReadString(json, ref i);
                SkipSpace(json, ref i);
                Expect(json, ref i, ':');
                SkipSpace(json, ref i);
                result[key] = ReadString(json, ref i);
                SkipSpace(json, ref i);

                if (i < json.Length && json[i] == ',')
                {
                    i++;
                    continue;
                }
                Expect(json, ref i, '}');
                return result;
            }
        }

        internal static string Write(Dictionary<string, string> texts)
        {
            var text = new StringBuilder("{\n");
            bool first = true;
            foreach (KeyValuePair<string, string> pair in texts)
            {
                if (!first)
                {
                    text.Append(",\n");
                }
                first = false;
                text.Append("  ").Append(Quote(pair.Key)).Append(": ").Append(Quote(pair.Value));
            }
            return text.Append("\n}").ToString();
        }

        private static string Quote(string value)
        {
            var text = new StringBuilder("\"");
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
                        if (c < ' ')
                        {
                            text.Append("\\u").Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            text.Append(c);
                        }
                        break;
                }
            }
            return text.Append('"').ToString();
        }

        private static void SkipSpace(string json, ref int i)
        {
            while (i < json.Length && char.IsWhiteSpace(json[i]))
            {
                i++;
            }
        }

        private static void Expect(string json, ref int i, char expected)
        {
            if (i >= json.Length || json[i] != expected)
            {
                throw new FormatException("'" + expected + "' expected at position " + i);
            }
            i++;
        }

        private static string ReadString(string json, ref int i)
        {
            Expect(json, ref i, '"');
            var text = new StringBuilder();

            while (i < json.Length)
            {
                char c = json[i++];
                if (c == '"')
                {
                    return text.ToString();
                }
                if (c != '\\')
                {
                    text.Append(c);
                    continue;
                }

                if (i >= json.Length)
                {
                    break;
                }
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
                    case 'u':
                        if (i + 4 > json.Length)
                        {
                            throw new FormatException("incomplete \\u escape");
                        }
                        text.Append((char)Convert.ToInt32(json.Substring(i, 4), 16));
                        i += 4;
                        break;
                    default:
                        throw new FormatException("unknown escape '\\" + escaped + "' at position " + (i - 1));
                }
            }
            throw new FormatException("the text is not closed");
        }
    }
}
