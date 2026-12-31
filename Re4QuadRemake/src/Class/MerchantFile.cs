using System;
using System.Collections.Generic;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The merchants of BIO4\SideLoad\Merchant\0000.MER (Player7z, Flexible W-I-M System v1.0), only to offer their IDs for AEV Type 0C.
    /// The file is made with the editor of Player7z and is never written here.
    /// </summary>
    internal static class MerchantFile
    {
        public struct Merchant
        {
            public ushort Id;
            public int Buy, Tune;
        }

        private static string path, stamp;
        private static List<Merchant> merchants = new List<Merchant>();

        /// <summary>Of the folder that the open AEV is in, or of the game. Empty when there is none or its version is not known.</summary>
        public static List<Merchant> Read()
        {
            string found = Find(), now = found == null ? "" : GameFile.Stamp(found);
            if (found == path && now == stamp) return merchants;
            path = found;
            stamp = now;
            merchants = new List<Merchant>();
            try { if (found != null) merchants = Parse(File.ReadAllBytes(found)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return merchants;
        }

        private static string Find()
        {
            const string name = "Merchant\\0000.MER";
            var folders = new List<string>();
            try
            {
                // ...\SideLoad\Room\r103\0003.AEV
                if (!string.IsNullOrEmpty(Globals.FilePathAEV)) folders.Add(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Globals.FilePathAEV)), "..", ".."));
                if (!string.IsNullOrEmpty(Globals.DirectoryUHDRE4)) folders.Add(Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "SideLoad"));
                foreach (string folder in folders)
                {
                    string file = Path.Combine(folder, name.Replace('\\', Path.DirectorySeparatorChar));
                    if (File.Exists(file)) return Path.GetFullPath(file);
                }
            }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (IOException) { }
            return null;
        }

        /// <summary>
        /// Version 8: "MER1", version, size of the file, number of merchants, of all Buy rows, of all Tune Up rows, checksum, two more numbers;
        /// from 0x20 on 20 bytes for each merchant: ID, first Buy row, Buy rows, Tune Up rows.
        /// </summary>
        internal static List<Merchant> Parse(byte[] file)
        {
            const int head = 0x20, size = 20;
            var list = new List<Merchant>();
            if (file.Length < head || System.Text.Encoding.ASCII.GetString(file, 0, 4) != "MER1" || BitConverter.ToInt32(file, 4) != 8 || BitConverter.ToInt32(file, 8) != file.Length) return list;
            int count = BitConverter.ToInt32(file, 12), buy = 0, tune = 0;
            if (count < 0 || count > 32 || head + count * size > file.Length) return list;
            for (int i = 0; i < count; i++)
            {
                int at = head + i * size;
                var m = new Merchant { Id = BitConverter.ToUInt16(file, at), Buy = BitConverter.ToUInt16(file, at + 4), Tune = BitConverter.ToUInt16(file, at + 6) };
                buy += m.Buy;
                tune += m.Tune;
                list.Add(m);
            }
            // the totals say whether the rows were understood
            if (buy != BitConverter.ToInt32(file, 16) || tune != BitConverter.ToInt32(file, 20)) list.Clear();
            return list;
        }
    }
}
