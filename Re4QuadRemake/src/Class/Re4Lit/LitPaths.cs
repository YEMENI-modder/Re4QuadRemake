using System;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>
    /// Brightness paths of the light attribute Path (cLightMgr::initPath): entry 11 of BIO4\Etc\Core.udas, read in place.
    /// Layout: amount (u32), then the offset of every path from the start of the entry. A path is one byte for each tick,
    /// 0..200 = 0..100 % of the light colour; a bigger byte ends it.
    /// </summary>
    internal static class LitPaths
    {
        private const int CoreEntry = 11;
        public const byte Full = 200;

        private static string loadedFor;
        private static byte[] data;

        /// <summary>Start of the path in Data, -1 when the game folder or that path is missing.</summary>
        public static int Find(byte id)
        {
            Load();
            if (data == null || data.Length < 8 || id >= BitConverter.ToUInt32(data, 0) || 8 + id * 4 > data.Length) return -1;
            uint offset = BitConverter.ToUInt32(data, 4 + id * 4);
            return offset == 0 || offset >= data.Length || data[offset] > Full ? -1 : (int)offset;
        }

        /// <summary>One tick, the same as cLightPath::movePath. False when the path is over and does not start again.</summary>
        public static bool Move(int start, ref int position, byte flags, out byte value)
        {
            if (position >= data.Length || data[position] > Full)
            {
                value = 0;
                if ((flags & 1) != 0) return false;
                position = start;
            }
            value = data[position++];
            if ((flags & 2) != 0) value = (byte)(Full - value);
            return true;
        }

        private static void Load()
        {
            string game = Globals.DirectoryUHDRE4 ?? "";
            if (loadedFor == game) return;
            loadedFor = game;
            data = null;
            if (game.Length == 0) return;
            try
            {
                string etc = Path.Combine(game, "BIO4", "Etc");
                string unpacked = Path.Combine(etc, "Core");
                if (Directory.Exists(unpacked))
                {
                    string[] files = Directory.GetFiles(unpacked, "core_" + CoreEntry.ToString("D3") + ".*");
                    if (files.Length > 0) { data = File.ReadAllBytes(files[0]); return; }
                }
                string udas = Path.Combine(etc, "Core.udas");
                if (!File.Exists(udas)) udas += ".lfs";
                EmArchive archive = File.Exists(udas) ? EmArchive.Get(udas) : null;
                if (archive == null) return;
                try { data = archive.Read(CoreEntry); }
                finally { archive.Close(); }
            }
            catch (Exception ex) { DevLog.Append(DevLog.Lit, "light paths: " + ex.Message); }
        }
    }
}
