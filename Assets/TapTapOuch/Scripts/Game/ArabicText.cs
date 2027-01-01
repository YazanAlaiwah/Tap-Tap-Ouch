using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.Scripting.LifecycleManagement;

namespace TapTapOuch
{
    /// <summary>
    /// Makes Arabic ready to be drawn from left to right: joins the letters and turns the line around.
    /// Numbers and Latin words keep their direction. Only for texts with one line.
    /// </summary>
    public sealed class ArabicText : ITextPreprocessor
    {
        const char Lam = 'ل', Stretch = 'ـ';

        // The forms at the end, at the start and in the middle of a word. 0 if the letter doesn't join the next one.
        // A letter alone is the letter itself.
        [NoAutoStaticsCleanup]
        static readonly Dictionary<char, (char end, char start, char middle)> Forms = new Dictionary<char, (char, char, char)>
        {
            ['ء'] = ('\0', '\0', '\0'),
            ['آ'] = ('\uFE82', '\0', '\0'),
            ['أ'] = ('\uFE84', '\0', '\0'),
            ['ؤ'] = ('\uFE86', '\0', '\0'),
            ['إ'] = ('\uFE88', '\0', '\0'),
            ['ئ'] = ('\uFE8A', '\uFE8B', '\uFE8C'),
            ['ا'] = ('\uFE8E', '\0', '\0'),
            ['ب'] = ('\uFE90', '\uFE91', '\uFE92'),
            ['ة'] = ('\uFE94', '\0', '\0'),
            ['ت'] = ('\uFE96', '\uFE97', '\uFE98'),
            ['ث'] = ('\uFE9A', '\uFE9B', '\uFE9C'),
            ['ج'] = ('\uFE9E', '\uFE9F', '\uFEA0'),
            ['ح'] = ('\uFEA2', '\uFEA3', '\uFEA4'),
            ['خ'] = ('\uFEA6', '\uFEA7', '\uFEA8'),
            ['د'] = ('\uFEAA', '\0', '\0'),
            ['ذ'] = ('\uFEAC', '\0', '\0'),
            ['ر'] = ('\uFEAE', '\0', '\0'),
            ['ز'] = ('\uFEB0', '\0', '\0'),
            ['س'] = ('\uFEB2', '\uFEB3', '\uFEB4'),
            ['ش'] = ('\uFEB6', '\uFEB7', '\uFEB8'),
            ['ص'] = ('\uFEBA', '\uFEBB', '\uFEBC'),
            ['ض'] = ('\uFEBE', '\uFEBF', '\uFEC0'),
            ['ط'] = ('\uFEC2', '\uFEC3', '\uFEC4'),
            ['ظ'] = ('\uFEC6', '\uFEC7', '\uFEC8'),
            ['ع'] = ('\uFECA', '\uFECB', '\uFECC'),
            ['غ'] = ('\uFECE', '\uFECF', '\uFED0'),
            ['ف'] = ('\uFED2', '\uFED3', '\uFED4'),
            ['ق'] = ('\uFED6', '\uFED7', '\uFED8'),
            ['ك'] = ('\uFEDA', '\uFEDB', '\uFEDC'),
            ['ل'] = ('\uFEDE', '\uFEDF', '\uFEE0'),
            ['م'] = ('\uFEE2', '\uFEE3', '\uFEE4'),
            ['ن'] = ('\uFEE6', '\uFEE7', '\uFEE8'),
            ['ه'] = ('\uFEEA', '\uFEEB', '\uFEEC'),
            ['و'] = ('\uFEEE', '\0', '\0'),
            ['ى'] = ('\uFEF0', '\0', '\0'),
            ['ي'] = ('\uFEF2', '\uFEF3', '\uFEF4'),
            [Stretch] = (Stretch, Stretch, Stretch)
        };

        // Lam and alef are drawn as one letter: alone, and after a letter that joins.
        [NoAutoStaticsCleanup]
        static readonly Dictionary<char, (char alone, char end)> LamAlef = new Dictionary<char, (char, char)>
        {
            ['آ'] = ('\uFEF5', '\uFEF6'),
            ['أ'] = ('\uFEF7', '\uFEF8'),
            ['إ'] = ('\uFEF9', '\uFEFA'),
            ['ا'] = ('\uFEFB', '\uFEFC')
        };

        public string PreprocessText(string text) => Prepare(text);

        public static string Prepare(string text)
        {
            if (string.IsNullOrEmpty(text) || !HasArabic(text)) return text;
            return TurnAround(Join(text));
        }

        static bool HasArabic(string text)
        {
            foreach (char letter in text)
                if (Forms.ContainsKey(letter)) return true;
            return false;
        }

        static string Join(string text)
        {
            var joined = new StringBuilder(text.Length);
            bool before = false;
            for (int i = 0; i < text.Length; i++)
            {
                char letter = text[i];
                if (!Forms.TryGetValue(letter, out (char end, char start, char middle) form))
                {
                    joined.Append(letter);
                    before = false;
                    continue;
                }
                if (letter == Lam && i + 1 < text.Length && LamAlef.TryGetValue(text[i + 1], out (char alone, char end) pair))
                {
                    joined.Append(before ? pair.end : pair.alone);
                    before = false;
                    i++;
                    continue;
                }
                bool after = form.start != '\0' && i + 1 < text.Length && Forms.TryGetValue(text[i + 1], out (char end, char, char) next) && next.end != '\0';
                bool joins = before && form.end != '\0';
                joined.Append(joins ? after ? form.middle : form.end : after ? form.start : letter);
                before = after;
            }
            return joined.ToString();
        }

        static string TurnAround(string text)
        {
            var turned = new StringBuilder(text.Length);
            int i = text.Length - 1;
            while (i >= 0)
            {
                if (!IsLatin(text[i]))
                {
                    turned.Append(Mirror(text[i--]));
                    continue;
                }
                // A number or a Latin word, also with a point inside like "kenney.nl".
                int last = i;
                while (i > 0 && (IsLatin(text[i - 1]) || i > 1 && IsInside(text[i - 1]) && IsLatin(text[i - 2]))) i--;
                turned.Append(text, i, last - i + 1);
                i--;
            }
            return turned.ToString();
        }

        static bool IsLatin(char letter) => letter is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z';

        static bool IsInside(char letter) => letter is '.' or ',' or '/';

        static char Mirror(char letter) => letter switch { '(' => ')', ')' => '(', _ => letter };
    }
}
