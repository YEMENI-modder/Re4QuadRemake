using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Reads/edits "Key = true/false" settings of the RE4 UHD mod loader (EnableModExpansion,
    /// ForceETSApplyScale) inside [GAME PATH]\Bin32.
    ///
    /// The loader can be installed as any one of several proxy DLLs, each with its own .ini,
    /// so the files are tried in a fixed order: for every file in turn, "does it exist? does it
    /// contain the key?" - the first file that has the key wins. A file that is missing, or
    /// exists without the key, just moves on to the next one.
    /// </summary>
    public static class ModExpansionIni
    {
        public const string KeyEnableModExpansion = "EnableModExpansion";
        public const string KeyForceEtsApplyScale = "ForceETSApplyScale";

        private static readonly string[] IniFileNames =
        {
            "dinput8.ini",
            "Winmm.ini",
            "X3DAudio1_7.ini",
            "D3d9.ini",
            "Xinput1_3.ini",
        };

        // Latin-1 maps every byte 1:1 to a char, so the file is written back byte-identical
        // except for the single true/false word that changes (keeps BOM / encoding untouched).
        private static readonly Encoding RawEncoding = Encoding.GetEncoding(28591);

        private static Regex BuildRegex(string key)
        {
            return new Regex(@"^(?<pre>[ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*)(?<val>true|false)\b",
                RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);
        }

        /// <summary>
        /// Looks for the key in Bin32's ini files, in order. Returns true when it was found;
        /// <paramref name="value"/> is then the current setting and <paramref name="filePath"/>
        /// the file that holds it.
        /// </summary>
        public static bool TryGet(string gameDirectory, string key, out bool value, out string filePath)
        {
            value = false;
            filePath = null;
            if (string.IsNullOrEmpty(gameDirectory)) { return false; }

            string bin32 = Path.Combine(gameDirectory, "Bin32");
            if (!Directory.Exists(bin32)) { return false; }

            Regex regex = BuildRegex(key);
            foreach (string name in IniFileNames)
            {
                string path = Path.Combine(bin32, name);
                if (!File.Exists(path)) { continue; }

                try
                {
                    string text = RawEncoding.GetString(File.ReadAllBytes(path));
                    Match m = regex.Match(text);
                    if (m.Success)
                    {
                        value = string.Equals(m.Groups["val"].Value, "true", StringComparison.OrdinalIgnoreCase);
                        filePath = path;
                        return true;
                    }
                }
                catch (Exception)
                {
                    // unreadable file: treat like "not here" and try the next one
                }
            }
            return false;
        }

        /// <summary>
        /// Sets the key to true/false in the first ini file that contains it.
        /// Returns false (with <paramref name="error"/> filled when a write failed) if the key
        /// was not found anywhere or the file could not be written.
        /// </summary>
        public static bool TrySet(string gameDirectory, string key, bool newValue, out string filePath, out string error)
        {
            error = null;
            if (!TryGet(gameDirectory, key, out _, out filePath)) { return false; }

            try
            {
                string text = RawEncoding.GetString(File.ReadAllBytes(filePath));
                string word = newValue ? "true" : "false";
                string result = BuildRegex(key).Replace(text, m => m.Groups["pre"].Value + word, 1);
                File.WriteAllBytes(filePath, RawEncoding.GetBytes(result));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
