using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeneathTheTide
{
    public enum Language
    {
        English = 0,
        Arabic = 1
    }

    [Serializable]
    public class LocEntry
    {
        public string key;
        public string en;
        public string ar;
    }

    [Serializable]
    class LocTable
    {
        public LocEntry[] entries;
    }

    /// <summary>
    /// Text lookup for the two supported languages. All strings live in Resources/Localization/strings.json
    /// (key, en, ar). Code and levels only ever hold keys. The chosen language is remembered in PlayerPrefs and
    /// defaults to Arabic on Arabic systems, English otherwise.
    /// </summary>
    public static class Loc
    {
        const string PrefKey = "btt_language";
        const string TableResource = "Localization/strings";

        static Dictionary<string, LocEntry> table;
        static Language? current;

        public static event Action Changed;

        public static Language Current
        {
            get
            {
                if (!current.HasValue)
                {
                    int saved = PlayerPrefs.GetInt(PrefKey, -1);
                    if (saved == (int)Language.English || saved == (int)Language.Arabic) current = (Language)saved;
                    else current = Application.systemLanguage == SystemLanguage.Arabic ? Language.Arabic : Language.English;
                }
                return current.Value;
            }
        }

        public static bool IsArabic => Current == Language.Arabic;

        public static void SetLanguage(Language language, bool persist = true)
        {
            if (current.HasValue && current.Value == language) return;
            current = language;
            if (persist)
            {
                PlayerPrefs.SetInt(PrefKey, (int)language);
                PlayerPrefs.Save();
            }
            Changed?.Invoke();
        }

        public static void Toggle() => SetLanguage(IsArabic ? Language.English : Language.Arabic);

        static void EnsureLoaded()
        {
            if (table != null) return;
            table = new Dictionary<string, LocEntry>();
            var asset = Resources.Load<TextAsset>(TableResource);
            if (asset == null)
            {
                Debug.LogError("Localization table missing: Resources/" + TableResource);
                return;
            }
            var parsed = JsonUtility.FromJson<LocTable>(asset.text);
            if (parsed == null || parsed.entries == null) return;
            foreach (var e in parsed.entries) table[e.key] = e;
        }

        public static IEnumerable<string> Keys
        {
            get
            {
                EnsureLoaded();
                return table.Keys;
            }
        }

        public static bool Has(string key)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(key) && table.ContainsKey(key);
        }

        public static string Get(string key, Language language)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(key)) return "";
            if (!table.TryGetValue(key, out var e)) return "[" + key + "]";
            string text = language == Language.Arabic ? e.ar : e.en;
            return string.IsNullOrEmpty(text) ? e.en ?? "[" + key + "]" : text;
        }

        public static string T(string key) => Get(key, Current);

        public static string T(string key, params object[] args)
        {
            string text = Get(key, Current);
            if (args == null || args.Length == 0) return text;
            try { return string.Format(text, args); }
            catch (FormatException) { return text; }
        }

        /// <summary>Test hook: forget the cached table so a changed strings file is reloaded.</summary>
        public static void ResetCache() => table = null;
    }
}
