using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// The messages of an MDT as text, in the TXT form of re4mdt (emoose; TXT form by Thief1987, names from the notes of Zatarita
    /// and JADERLINK): codes are {NewLine}, {Color:1}... or {0x0300} with the bytes in the order of the file.
    /// A message is its bytes in the file: u16 codes, 0 at the start and 1 at the end.
    /// </summary>
    public static class MdtText
    {
        // the characters of the codes from 0x80, \0 = no character (0x125 is ; as in v1 of re4mdt)
        private const string Chars = "\u0020\u25BA\u25BC\u0030\u0031\u0032\u0033\u0034\u0035\u0036\u0037\u0038\u0039\u003A\u0025\u0026"
            + "\u002B\u002D\u002F\u003D\u002C\u002E\u02D9\u2026\u0028\u0029\u0021\u003F\u201C\u201D\u007E\u263C"
            + "\u25AC\u003C\u003E\u005B\u005D\u2460\u2461\u0041\u0042\u0043\u0044\u0045\u0046\u0047\u0048\u0049"
            + "\u004A\u004B\u004C\u004D\u004E\u004F\u0050\u0051\u0052\u0053\u0054\u0055\u0056\u0057\u0058\u0059"
            + "\u005A\u0061\u0062\u0063\u0064\u0065\u0066\u0067\u0068\u0069\u006A\u006B\u006C\u006D\u006E\u006F"
            + "\u0070\u0071\u0072\u0073\u0074\u0075\u0076\u0077\u0078\u0079\u007A\u00E2\u00EA\u00EE\u00F4\u00FB"
            + "\u00C2\u00CA\u00CE\u00D4\u00DB\u00E0\u00E8\u00EC\u00F2\u00F9\u00C0\u00C8\u00CC\u00D2\u00D9\u00E1"
            + "\u00E9\u00ED\u00F3\u00FA\u00FD\u00C1\u00C9\u00CD\u00D3\u00DA\u00DD\u00E4\u00EB\u00EF\u00F6\u00FC"
            + "\u00FF\u00C4\u00CB\u00CF\u00D6\u00DC\u0178\u00E3\u00F5\u00C3\u00D5\u00F1\u00D1\u00E5\u00C5\u00E7"
            + "\u00C7\u00F8\u00D8\u00DE\u00FE\u0161\u0160\u00DF\u00D0\u0192\u03BC\u00F0\u00E6\u0153\u00C6\u0152"
            + "\u00B0\u00A1\u00BF\u0027\u2122\u003B\u0023\u0040\u2192\u2190\u2191\u2193\u0000\u0022\u201E\u00AE"
            + "\u0000\u0000\u0000\u0000\u002A\u00D7\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000"
            + "\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000"
            + "\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000\u0000"
            + "\u0000\u0000\u0024\u005C\u0000\u005F\u201B\u007B\u007C\u007D\u02DA\u00B1\u00B2\u00B3\u00B4\u00B6"
            + "\u00B7\u00B8\u00B9\u00A2\u00A3\u00A4\u00A5\u00A6\u00A7\u00A8\u00A9\u00AA\u00AB\u00AC\u00AF\u00BB"
            + "\u00BC\u00BD\u00BE\u00F7";

        public sealed class CodeName
        {
            public readonly ushort Code;
            public readonly string Name;
            public readonly bool HasValue;
            /// <summary>English, shown through Lang.T.</summary>
            public readonly string Help;
            public CodeName(ushort code, string name, bool hasValue, string help) { Code = code; Name = name; HasValue = hasValue; Help = help; }
            public string Example { get { return HasValue ? "{" + Name + ":" + (Code == 9 ? 30 : Code == 0xB || Code == 0xC ? 100 : Code == 0x12 ? 0 : 1) + "}" : "{" + Name + "}"; } }
        }

        public static readonly CodeName[] Names =
        {
            new CodeName(0x03, "NewLine", false, "New line"),
            new CodeName(0x04, "NewPage", false, "New page"),
            new CodeName(0x08, "Pause", false, "Wait for a button press"),
            new CodeName(0x07, "Option", false, "Choice, like Yes / No"),
            new CodeName(0x06, "Color", true, "Text color"),
            new CodeName(0x05, "Speed", true, "Text speed, higher = slower"),
            new CodeName(0x09, "Sleep", true, "Wait for a time"),
            new CodeName(0x0B, "PosX", true, "Distance from the left of the screen"),
            new CodeName(0x0C, "PosY", true, "Distance from the top of the screen"),
            new CodeName(0x10, "LastItem", false, "Name of the last item picked up"),
            new CodeName(0x0A, "Quantity", false, "Quantity of the last item picked up"),
            new CodeName(0x11, "Item", true, "Item name (core_017.mdt)"),
            new CodeName(0x12, "Character", true, "Character name: 0 Leon, 1 Hunnigan, 2 Salazar, 3 Saddler"),
            new CodeName(0x0F, "Core", true, "Text from core_006.mdt"),
            new CodeName(0x02, "Insert", true, "Another message of this MDT"),
            new CodeName(0x0E, "Return", false, "Only at the end of a message used by Insert, it freezes the game anywhere else"),
            new CodeName(0x00, "Start", false, "Start of the message, added by itself"),
            new CodeName(0x01, "End", false, "End of the message, added by itself"),
        };

        // 0x0D has no known meaning, but a number follows it
        private static bool HasValue(int code) { return code == 0x0D || Names.Any(n => n.Code == code && n.HasValue); }

        public static readonly byte[] Empty = { 0, 0, 1, 0 };

        /// <summary>The message without what follows its end code.</summary>
        public static byte[] Trim(byte[] data, int start, int limit)
        {
            for (int i = start; i + 1 < limit; i += 2)
            {
                int code = data[i] | data[i + 1] << 8;
                if (code == 1) return Part(data, start, i + 2);
                if (HasValue(code)) i += 2;
            }
            return Part(data, start, start + Math.Max(0, limit - start) / 2 * 2); // no end code
        }

        private static byte[] Part(byte[] data, int start, int end)
        {
            var part = new byte[end - start];
            Array.Copy(data, start, part, 0, part.Length);
            return part;
        }

        /// <summary>One line of text. The start and end codes are left out where Encode puts them back.</summary>
        /// <param name="raw">Every code as its bytes: {0x0300} for {NewLine}, {0x0600}{0x0100} for {Color:1}.</param>
        public static string Decode(byte[] data, bool raw = false)
        {
            var text = new StringBuilder();
            int length = data.Length / 2 * 2;
            for (int i = 0; i < length; i += 2)
            {
                int code = data[i] | data[i + 1] << 8;
                if (i == 0 && code == 0 || i == length - 2 && code == 1) continue;
                CodeName name = Names.FirstOrDefault(n => n.Code == code);
                char c = code >= 0x80 && code - 0x80 < Chars.Length ? Chars[code - 0x80] : '\0';
                bool value = HasValue(code) && i + 3 < length;
                if (!raw && name != null && (value || !name.HasValue))
                {
                    text.Append('{').Append(name.Name);
                    if (value) text.Append(':').Append(data[i + 2] | data[i + 3] << 8);
                    text.Append('}');
                    if (value) i += 2;
                    continue;
                }
                if (c != '\0' && c != '{') text.Append(c);
                else AppendHex(text, data, i);
                if (value) { i += 2; AppendHex(text, data, i); } // the number is not a character
            }
            return text.ToString();
        }

        private static void AppendHex(StringBuilder text, byte[] data, int i)
        {
            text.Append("{0x").Append(data[i].ToString("X2")).Append(data[i + 1].ToString("X2")).Append('}');
        }

        /// <summary>The bytes of a text. Null, with the first problem, when something in it is not in the game's font or is no code.</summary>
        public static byte[] Encode(string text, out string error)
        {
            error = null;
            var codes = new List<ushort>();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '{')
                {
                    int close = text.IndexOf('}', i);
                    if (close < 0) { error = Lang.T("A code is not closed: {0}", text.Substring(i, Math.Min(20, text.Length - i))); return null; }
                    string code = text.Substring(i + 1, close - i - 1).Trim();
                    if (!AddCode(code, codes)) { error = Lang.T("Unknown code: {0}", "{" + code + "}"); return null; }
                    i = close;
                    continue;
                }
                if (c == '\u2019' || c == '\u2018') c = '\'';
                int index = c == '\0' ? -1 : Chars.IndexOf(c);
                if (index < 0) { error = Lang.T("The font of the game has no character {0}", "\"" + c + "\""); return null; }
                codes.Add((ushort)(index + 0x80));
            }

            if (codes.Count == 0 || codes[0] != 0) codes.Insert(0, 0);
            if (!HasEnd(codes)) codes.Add(1);
            return codes.SelectMany(code => new[] { (byte)code, (byte)(code >> 8) }).ToArray();
        }

        // "0x0300", "0300", "NewLine", "Color:1", "Color:0x1"
        private static bool AddCode(string text, List<ushort> codes)
        {
            ushort value;
            string hex = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? text.Substring(2) : text;
            if (hex.Length == 4 && hex.All(Uri.IsHexDigit) && ushort.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value))
            {
                codes.Add((ushort)(value >> 8 | value << 8));
                return true;
            }
            string[] parts = text.Split(new[] { ':' }, 2);
            CodeName name = Names.FirstOrDefault(n => n.Name.Equals(parts[0].Trim(), StringComparison.OrdinalIgnoreCase));
            if (name == null || name.HasValue != parts.Length > 1) return false;
            codes.Add(name.Code);
            if (!name.HasValue) return true;
            string number = parts[1].Trim();
            bool ok = number.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? ushort.TryParse(number.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value)
                : ushort.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out value);
            codes.Add(value);
            return ok;
        }

        // the last number being 1 is not enough, it can belong to a code: {Color:1}
        private static bool HasEnd(List<ushort> codes)
        {
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i] == 1) return true;
                if (HasValue(codes[i])) i++;
            }
            return false;
        }

        /// <summary>For a text box with several lines: a real line break after each {NewLine} and {NewPage}, also in the raw form.</summary>
        public static string ToLines(string text) { return text.Replace("{NewLine}", "{NewLine}\r\n").Replace("{NewPage}", "{NewPage}\r\n")
            .Replace("{0x0300}", "{0x0300}\r\n").Replace("{0x0400}", "{0x0400}\r\n"); }

        /// <summary>Back to one line. A line break without a code in front of it is a {NewLine}.</summary>
        public static string FromLines(string text)
        {
            string[] lines = text.Replace("\r", "").Split('\n');
            var result = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                result.Append(lines[i]);
                if (i == lines.Length - 1) break;
                string end = lines[i].TrimEnd();
                string[] breaks = { "{NewLine}", "{NewPage}", "{0x0300}", "{0x0400}", "{0300}", "{0400}" };
                if (!breaks.Any(b => end.EndsWith(b, StringComparison.OrdinalIgnoreCase))) result.Append("{NewLine}");
            }
            return result.ToString();
        }

        /// <summary>Short text for lists: the codes that only place the text become spaces.</summary>
        public static string Short(byte[] data, int length)
        {
            if (data == null) return "-";
            string text = Decode(data);
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\{(NewLine|NewPage|Pause|Speed:\d+|Color:\d+|Sleep:\d+|Pos[XY]:\d+)\}", " ");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();
            if (text.Length == 0) return Lang.T("(empty)");
            return text.Length > length ? text.Substring(0, length) + "..." : text;
        }
    }
}
