using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// Every text in the language of the player. The code asks with the English text,
    /// and the other languages are in Resources/texts.json.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Words
    {
        const string Key = "language";

        /// <summary>One text in every language.</summary>
        [Serializable]
        public sealed class Row
        {
            public string en, es, pt, hi, id, ru, ar, tr, fr, de;
        }

        [Serializable]
        sealed class Table
        {
            public Row[] rows;
        }

        // The order of the list on the language screen: most players first.
        [NoAutoStaticsCleanup]
        static readonly Language[] languages =
        {
            new Language("en", "ENGLISH", SystemLanguage.English, row => row.en),
            new Language("es", "ESPAÑOL", SystemLanguage.Spanish, row => row.es),
            new Language("pt", "PORTUGUÊS", SystemLanguage.Portuguese, row => row.pt),
            new Language("hi", "हिन्दी", SystemLanguage.Hindi, row => row.hi, Script.Hindi),
            new Language("id", "INDONESIA", SystemLanguage.Indonesian, row => row.id),
            new Language("ru", "РУССКИЙ", SystemLanguage.Russian, row => row.ru),
            new Language("ar", "العربية", SystemLanguage.Arabic, row => row.ar, Script.Arabic),
            new Language("tr", "TÜRKÇE", SystemLanguage.Turkish, row => row.tr),
            new Language("fr", "FRANÇAIS", SystemLanguage.French, row => row.fr),
            new Language("de", "DEUTSCH", SystemLanguage.German, row => row.de)
        };

        static Language language;
        static Dictionary<string, string> texts;

        public static IReadOnlyList<Language> Languages => languages;

        /// <summary>The language on the screen changed.</summary>
        public static event Action Changed;

        /// <summary>What the player chose, or else the language of the phone.</summary>
        public static Language Language => language ??= Find(PlayerPrefs.GetString(Key, "")) ?? FromPhone(Application.systemLanguage);

        /// <summary>The language of the phone, or English if the game doesn't have it.</summary>
        public static Language FromPhone(SystemLanguage phone)
        {
            foreach (Language one in languages)
                if (one.system == phone) return one;
            return languages[0];
        }

        public static void Choose(Language chosen)
        {
            // With the language of the phone nothing is saved, so the game keeps following the phone.
            if (chosen == FromPhone(Application.systemLanguage)) PlayerPrefs.DeleteKey(Key);
            else PlayerPrefs.SetString(Key, chosen.code);
            PlayerPrefs.Save();
            language = chosen;
            texts = null;
            Changed?.Invoke();
        }

        /// <summary>The text in the language of the player. If it is missing, the English one.</summary>
        public static string Get(string english)
        {
            texts ??= Load(Language);
            return texts.TryGetValue(english, out string text) && !string.IsNullOrEmpty(text) ? text : english;
        }

        /// <summary>A text with a number or a name in it, for example "Level {0}".</summary>
        public static string Get(string english, object value) => string.Format(Get(english), value);

        /// <summary>Big letters. Turkish has its own big i.</summary>
        public static string Upper(string text)
        {
            if (Language.system == SystemLanguage.Turkish) text = text.Replace('i', 'İ').Replace('ı', 'I');
            return text.ToUpperInvariant();
        }

        /// <summary>All texts, for the tests.</summary>
        public static Row[] LoadRows() => JsonUtility.FromJson<Table>(Resources.Load<TextAsset>("texts").text).rows;

        static Dictionary<string, string> Load(Language language)
        {
            var loaded = new Dictionary<string, string>();
            foreach (Row row in LoadRows()) loaded[row.en] = language.pick(row);
            return loaded;
        }

        static Language Find(string code)
        {
            foreach (Language one in languages)
                if (one.code == code) return one;
            return null;
        }
    }
}
