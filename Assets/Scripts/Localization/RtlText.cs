using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>
    /// Converts logical Arabic text (possibly with numbers and Latin words such as "E" or "Esc") into the visual,
    /// left-to-right string Unity's text renderer can draw, and wraps it to a width. Unity's text has no bidi or
    /// shaping support, so this does a small, deliberately limited version of it:
    ///  * words are shaped into joined Arabic forms and reversed;
    ///  * runs of Latin words/numbers keep their left-to-right order inside the right-to-left line;
    ///  * brackets are mirrored; lines are wrapped greedily and meant to be drawn right-aligned.
    /// Texts are written to stay inside these limits (no Latin word followed directly by punctuation at the end of a
    /// sentence, no nested quotation, no diacritics).
    /// </summary>
    public static class RtlText
    {
        enum Dir
        {
            Rtl,
            Ltr,
            Neutral
        }

        struct Unit
        {
            public string visual;
            public Dir dir;
        }

        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
            {
                if (ArabicShaper.IsArabicChar(c)) return true;
            }
            return false;
        }

        /// <summary>Visual string for one paragraph, no wrapping.</summary>
        public static string ToVisual(string logical) => string.Join(" ", ReversedVisualUnits(logical));

        /// <summary>Visual, wrapped text. Paragraphs are separated by '\n'. maxWidth &lt;= 0 disables wrapping.</summary>
        public static string Layout(string logical, Font font, int fontSize, float maxWidth, FontStyle style = FontStyle.Normal)
        {
            if (string.IsNullOrEmpty(logical)) return "";
            var output = new StringBuilder();
            string[] paragraphs = logical.Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                if (p > 0) output.Append('\n');
                AppendParagraph(output, paragraphs[p], font, fontSize, maxWidth, style);
            }
            return output.ToString();
        }

        // ------------------------------------------------------------------------------------------ layout

        static void AppendParagraph(StringBuilder output, string paragraph, Font font, int fontSize, float maxWidth, FontStyle style)
        {
            var units = BuildUnits(paragraph);
            if (units.Count == 0) return;

            float space = font != null ? Measure(" ", font, fontSize, style) : 0f;
            var line = new List<Unit>();
            float lineWidth = 0f;
            bool firstLine = true;

            foreach (var unit in units)
            {
                float w = font != null ? Measure(unit.visual, font, fontSize, style) : 0f;
                float needed = line.Count == 0 ? w : lineWidth + space + w;
                if (maxWidth > 0f && line.Count > 0 && needed > maxWidth)
                {
                    if (!firstLine) output.Append('\n');
                    output.Append(VisualLine(line));
                    firstLine = false;
                    line.Clear();
                    needed = w;
                }
                line.Add(unit);
                lineWidth = needed;
            }

            if (line.Count > 0)
            {
                if (!firstLine) output.Append('\n');
                output.Append(VisualLine(line));
            }
        }

        static string VisualLine(List<Unit> logicalUnits)
        {
            var parts = new string[logicalUnits.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = logicalUnits[logicalUnits.Count - 1 - i].visual;
            return string.Join(" ", parts);
        }

        static List<string> ReversedVisualUnits(string paragraph)
        {
            var units = BuildUnits(paragraph);
            var result = new List<string>(units.Count);
            for (int i = units.Count - 1; i >= 0; i--) result.Add(units[i].visual);
            return result;
        }

        static float Measure(string text, Font font, int size, FontStyle style)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            font.RequestCharactersInTexture(text, size, style);
            float width = 0f;
            foreach (char c in text)
            {
                if (font.GetCharacterInfo(c, out var info, size, style)) width += info.advance;
            }
            return width;
        }

        // ----------------------------------------------------------------------------------------- tokenising

        /// <summary>Logical-order units: Arabic words, neutral signs, and merged runs of Latin words.</summary>
        static List<Unit> BuildUnits(string paragraph)
        {
            var tokens = new List<string>(paragraph.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
            var dirs = new Dir[tokens.Count];
            for (int i = 0; i < tokens.Count; i++) dirs[i] = TokenDirection(tokens[i]);

            // a neutral sign between two Latin words belongs to the Latin run ("A / B")
            for (int i = 1; i < tokens.Count - 1; i++)
            {
                if (dirs[i] == Dir.Neutral && dirs[i - 1] == Dir.Ltr && dirs[i + 1] == Dir.Ltr) dirs[i] = Dir.Ltr;
            }

            var units = new List<Unit>();
            for (int i = 0; i < tokens.Count; i++)
            {
                if (dirs[i] == Dir.Ltr)
                {
                    if (units.Count > 0 && units[units.Count - 1].dir == Dir.Ltr)
                    {
                        var last = units[units.Count - 1];
                        last.visual += " " + tokens[i];
                        units[units.Count - 1] = last;
                    }
                    else
                    {
                        units.Add(new Unit { visual = tokens[i], dir = Dir.Ltr });
                    }
                }
                else
                {
                    units.Add(new Unit { visual = VisualWord(tokens[i]), dir = dirs[i] });
                }
            }
            return units;
        }

        static Dir TokenDirection(string token)
        {
            bool hasLatin = false;
            foreach (char c in token)
            {
                if (ArabicShaper.IsArabicChar(c)) return Dir.Rtl;
                if (char.IsLetterOrDigit(c)) hasLatin = true;
            }
            return hasLatin ? Dir.Ltr : Dir.Neutral;
        }

        // ----------------------------------------------------------------------------------------- one word

        static Dir CharDirection(char c)
        {
            if (ArabicShaper.IsArabicChar(c)) return Dir.Rtl;
            if (char.IsLetterOrDigit(c)) return Dir.Ltr;
            return Dir.Neutral;
        }

        /// <summary>One space-free token that contains Arabic (and maybe Latin or signs) to its visual form.</summary>
        static string VisualWord(string word)
        {
            var dirs = new Dir[word.Length];
            for (int i = 0; i < word.Length; i++) dirs[i] = CharDirection(word[i]);

            // neutrals take the direction of the strong character before them; leading ones the one after
            Dir previous = Dir.Neutral;
            for (int i = 0; i < word.Length; i++)
            {
                if (dirs[i] == Dir.Neutral) dirs[i] = previous;
                else previous = dirs[i];
            }
            Dir next = Dir.Rtl;
            for (int i = word.Length - 1; i >= 0; i--)
            {
                if (dirs[i] == Dir.Neutral) dirs[i] = next;
                else next = dirs[i];
            }

            var runs = new List<KeyValuePair<Dir, string>>();
            int start = 0;
            for (int i = 1; i <= word.Length; i++)
            {
                if (i == word.Length || dirs[i] != dirs[start])
                {
                    runs.Add(new KeyValuePair<Dir, string>(dirs[start], word.Substring(start, i - start)));
                    start = i;
                }
            }

            var sb = new StringBuilder(word.Length);
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                if (runs[r].Key == Dir.Rtl) sb.Append(ReverseShaped(runs[r].Value));
                else sb.Append(runs[r].Value);
            }
            return sb.ToString();
        }

        static string ReverseShaped(string run)
        {
            string shaped = ArabicShaper.ShapeLogical(run);
            var sb = new StringBuilder(shaped.Length);
            for (int i = shaped.Length - 1; i >= 0; i--) sb.Append(Mirror(shaped[i]));
            return sb.ToString();
        }

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                default: return c;
            }
        }
    }
}
