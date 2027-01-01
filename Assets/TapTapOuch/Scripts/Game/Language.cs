using System;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>How the letters of a language are drawn.</summary>
    public enum Script
    {
        /// <summary>Latin and Russian letters, one after the other.</summary>
        Simple,
        /// <summary>Right to left, and letters join.</summary>
        Arabic,
        /// <summary>Letters change their form next to each other.</summary>
        Hindi
    }

    /// <summary>One language of the game.</summary>
    public sealed class Language
    {
        /// <summary>The short name, for example "es". Saved on the phone.</summary>
        public readonly string code;

        /// <summary>What the language calls itself, in big letters like all buttons.</summary>
        public readonly string name;
        public readonly SystemLanguage system;
        public readonly Script script;

        /// <summary>Takes the text of this language out of a row.</summary>
        public readonly Func<Words.Row, string> pick;

        internal Language(string code, string name, SystemLanguage system, Func<Words.Row, string> pick, Script script = Script.Simple)
        {
            this.code = code;
            this.name = name;
            this.system = system;
            this.pick = pick;
            this.script = script;
        }
    }
}
