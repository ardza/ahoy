using System.Globalization;
using System.Text;

namespace Ahoy.Net
{
    /// <summary>What players call themselves. Names from the other PC are no more trusted than anything else it sends, so both ends clean them the same way.</summary>
    public static class Names
    {
        public const int Longest = 14;

        /// Letters and digits of any script, and space ' - . _ between them. Never null; empty means no name. Cleaning twice changes nothing.
        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var s = new StringBuilder(Longest); int marks = 9; // nothing yet for an accent to sit on
            foreach (char c in raw)
            {
                if (s.Length == Longest) break;
                char k = c == '\u2019' ? '\'' : c; // the apostrophe that phones type
                if (char.IsLetterOrDigit(k)) marks = 0;
                else if (k == ' ') { if (s.Length == 0 || s[s.Length - 1] == ' ') continue; marks = 9; }
                else if (k == '\'' || k == '-' || k == '.' || k == '_') marks = 9;
                // Vowel signs and accents belong to the letter before them, a few at most: piled up they would run all over the screen.
                else if (!Mark(k) || ++marks > 2) continue;
                s.Append(k);
            }
            while (s.Length > 0 && s[s.Length - 1] == ' ') s.Length--;
            return s.ToString();
        }

        static bool Mark(char c) { var u = char.GetUnicodeCategory(c); return u == UnicodeCategory.NonSpacingMark || u == UnicodeCategory.SpacingCombiningMark; }

        internal static void Write(Writer w, string name)
        {
            name = Clean(name); w.Byte((byte)name.Length);
            foreach (char c in name) w.UShort(c);
        }

        /// Last in its message. Missing, cut short or full of rubbish, it still gives a name, if only an empty one: nobody is turned away for it.
        internal static string Read(Reader r)
        {
            if (!r.Ok || r.Left == 0) return "";
            int n = r.Byte(); var s = new StringBuilder(n);
            for (; n > 0 && r.Left >= 2; n--) s.Append((char)r.UShort());
            return Clean(s.ToString());
        }
    }
}
