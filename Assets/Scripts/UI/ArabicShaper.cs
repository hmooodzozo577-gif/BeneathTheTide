using System.Collections.Generic;
using System.Text;

namespace BeneathTheTide
{
    /// <summary>
    /// Minimal Arabic letter shaper. Unity's built-in text has no Arabic shaping, so letters are converted to their
    /// joined presentation forms (isolated / initial / medial / final). <see cref="ShapeLogical"/> keeps logical order;
    /// <see cref="Shape"/> additionally reverses the string for a single-line, purely Arabic title.
    /// Multi-word text with numbers and Latin words goes through <see cref="RtlText"/> instead.
    /// </summary>
    public static class ArabicShaper
    {
        // Order of forms: isolated, final, initial, medial. 0 = form does not exist (letter never joins to the next one).
        static readonly Dictionary<char, int[]> Forms = new Dictionary<char, int[]>
        {
            { 'ء', new[] { 0xFE80, 0, 0, 0 } },
            { 'آ', new[] { 0xFE81, 0xFE82, 0, 0 } },
            { 'أ', new[] { 0xFE83, 0xFE84, 0, 0 } },
            { 'ؤ', new[] { 0xFE85, 0xFE86, 0, 0 } },
            { 'إ', new[] { 0xFE87, 0xFE88, 0, 0 } },
            { 'ئ', new[] { 0xFE89, 0xFE8A, 0xFE8B, 0xFE8C } },
            { 'ا', new[] { 0xFE8D, 0xFE8E, 0, 0 } },
            { 'ب', new[] { 0xFE8F, 0xFE90, 0xFE91, 0xFE92 } },
            { 'ة', new[] { 0xFE93, 0xFE94, 0, 0 } },
            { 'ت', new[] { 0xFE95, 0xFE96, 0xFE97, 0xFE98 } },
            { 'ث', new[] { 0xFE99, 0xFE9A, 0xFE9B, 0xFE9C } },
            { 'ج', new[] { 0xFE9D, 0xFE9E, 0xFE9F, 0xFEA0 } },
            { 'ح', new[] { 0xFEA1, 0xFEA2, 0xFEA3, 0xFEA4 } },
            { 'خ', new[] { 0xFEA5, 0xFEA6, 0xFEA7, 0xFEA8 } },
            { 'د', new[] { 0xFEA9, 0xFEAA, 0, 0 } },
            { 'ذ', new[] { 0xFEAB, 0xFEAC, 0, 0 } },
            { 'ر', new[] { 0xFEAD, 0xFEAE, 0, 0 } },
            { 'ز', new[] { 0xFEAF, 0xFEB0, 0, 0 } },
            { 'س', new[] { 0xFEB1, 0xFEB2, 0xFEB3, 0xFEB4 } },
            { 'ش', new[] { 0xFEB5, 0xFEB6, 0xFEB7, 0xFEB8 } },
            { 'ص', new[] { 0xFEB9, 0xFEBA, 0xFEBB, 0xFEBC } },
            { 'ض', new[] { 0xFEBD, 0xFEBE, 0xFEBF, 0xFEC0 } },
            { 'ط', new[] { 0xFEC1, 0xFEC2, 0xFEC3, 0xFEC4 } },
            { 'ظ', new[] { 0xFEC5, 0xFEC6, 0xFEC7, 0xFEC8 } },
            { 'ع', new[] { 0xFEC9, 0xFECA, 0xFECB, 0xFECC } },
            { 'غ', new[] { 0xFECD, 0xFECE, 0xFECF, 0xFED0 } },
            { 'ف', new[] { 0xFED1, 0xFED2, 0xFED3, 0xFED4 } },
            { 'ق', new[] { 0xFED5, 0xFED6, 0xFED7, 0xFED8 } },
            { 'ك', new[] { 0xFED9, 0xFEDA, 0xFEDB, 0xFEDC } },
            { 'ل', new[] { 0xFEDD, 0xFEDE, 0xFEDF, 0xFEE0 } },
            { 'م', new[] { 0xFEE1, 0xFEE2, 0xFEE3, 0xFEE4 } },
            { 'ن', new[] { 0xFEE5, 0xFEE6, 0xFEE7, 0xFEE8 } },
            { 'ه', new[] { 0xFEE9, 0xFEEA, 0xFEEB, 0xFEEC } },
            { 'و', new[] { 0xFEED, 0xFEEE, 0, 0 } },
            { 'ى', new[] { 0xFEEF, 0xFEF0, 0, 0 } },
            { 'ي', new[] { 0xFEF1, 0xFEF2, 0xFEF3, 0xFEF4 } },
        };

        // Lam followed by an alef variant must become one ligature glyph: { isolated, final }.
        static readonly Dictionary<char, int[]> LamAlef = new Dictionary<char, int[]>
        {
            { 'آ', new[] { 0xFEF5, 0xFEF6 } },
            { 'أ', new[] { 0xFEF7, 0xFEF8 } },
            { 'إ', new[] { 0xFEF9, 0xFEFA } },
            { 'ا', new[] { 0xFEFB, 0xFEFC } },
        };

        public static bool IsArabicLetter(char c) => Forms.ContainsKey(c);

        /// <summary>True for Arabic letters, shaped presentation forms and Arabic punctuation (comma, semicolon, question mark).</summary>
        public static bool IsArabicChar(char c) =>
            Forms.ContainsKey(c) || (c >= 0xFB50 && c <= 0xFDFF) || (c >= 0xFE70 && c <= 0xFEFF) || c == '،' || c == '؛' || c == '؟';

        /// <summary>Joined presentation forms in logical order (first letter first).</summary>
        public static string ShapeLogical(string logical)
        {
            if (string.IsNullOrEmpty(logical)) return logical;

            var shaped = new StringBuilder(logical.Length);
            for (int i = 0; i < logical.Length; i++)
            {
                char c = logical[i];
                if (!Forms.TryGetValue(c, out var forms))
                {
                    shaped.Append(c);
                    continue;
                }

                bool prevJoins = i > 0 && Forms.TryGetValue(logical[i - 1], out var prevForms) && prevForms[2] != 0;

                if (c == 'ل' && i + 1 < logical.Length && LamAlef.TryGetValue(logical[i + 1], out var ligature))
                {
                    shaped.Append((char)(prevJoins ? ligature[1] : ligature[0]));
                    i++;
                    continue;
                }

                bool nextJoins = forms[2] != 0 && i + 1 < logical.Length && Forms.ContainsKey(logical[i + 1]);
                int code;
                if (prevJoins && nextJoins) code = forms[3];
                else if (prevJoins) code = forms[1];
                else if (nextJoins) code = forms[2];
                else code = forms[0];
                if (code == 0) code = forms[0]; // letters that never join (hamza, alef, dal...) use the isolated form everywhere
                shaped.Append((char)code);
            }
            return shaped.ToString();
        }

        /// <summary>Shaped and reversed for a left-to-right renderer. Only for a single purely Arabic line.</summary>
        public static string Shape(string logical)
        {
            string shaped = ShapeLogical(logical);
            if (string.IsNullOrEmpty(shaped)) return shaped;
            var sb = new StringBuilder(shaped.Length);
            for (int i = shaped.Length - 1; i >= 0; i--) sb.Append(shaped[i]);
            return sb.ToString();
        }
    }
}
