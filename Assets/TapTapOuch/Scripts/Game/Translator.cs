using System;
using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// Gives every text the right font for the language, and translates the texts that never change, like "BACK".
    /// The other texts come from the scripts that show them.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Translator : MonoBehaviour
    {
        [NoAutoStaticsCleanup]
        static readonly ArabicText Arabic = new ArabicText();

        [Tooltip("For Latin letters. Russian letters are in its fallback font.")]
        [SerializeField] TMP_FontAsset simple;
        [SerializeField] TMP_FontAsset arabic;
        [SerializeField] TMP_FontAsset hindi;

        [Tooltip("Every text that follows the language.")]
        [SerializeField] TMP_Text[] texts;

        [Tooltip("The texts that never change. In the scene they are in English.")]
        [SerializeField] TMP_Text[] labels;

        string[] english;

        void Awake()
        {
            english = Array.ConvertAll(labels, label => label.text);
            Words.Changed += Apply;
            Apply();
        }

        void OnDestroy() => Words.Changed -= Apply;

        void Apply()
        {
            foreach (TMP_Text text in texts) Style(text, Words.Language);
            for (int i = 0; i < labels.Length; i++) labels[i].text = Words.Get(english[i]);
        }

        /// <summary>Makes a text ready for the letters of a language.</summary>
        public void Style(TMP_Text text, Language language)
        {
            text.font = language.script switch { Script.Arabic => arabic, Script.Hindi => hindi, _ => simple };
            text.textPreprocessor = language.script == Script.Arabic ? Arabic : null;
            // Unity's normal text can't join Hindi letters.
            text.enableAdvancedText = language.script == Script.Hindi;
            text.SetAllDirty();
        }
    }
}
