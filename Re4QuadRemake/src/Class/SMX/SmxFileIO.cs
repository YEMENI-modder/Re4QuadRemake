using System;
using System.Collections.Generic;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class.SMX
{
    /// <summary>Reads and writes UHD .SMX files (little endian): 16 byte header (0x10, amount) + 144 byte records.</summary>
    public static class SmxFileIO
    {
        public const int MaxEntries = 250;   // the game rejects ModelNo >= 0xFA

        public static byte[] NewHeader()
        {
            byte[] h = new byte[0x10];
            h[0] = 0x10;
            return h;
        }

        public static void Read(string path, out byte[] header, out List<SmxEditableEntry> entries)
        {
            entries = new List<SmxEditableEntry>();
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                header = new byte[0x10];
                if (fs.Length < 0x10) throw new InvalidDataException("The file is too small to be an SMX file.");
                fs.Read(header, 0, 0x10);
                fs.Position = 0;
                List<byte[]> lines = SmxRawExtract.Extract(fs);   // checks the magic and the size
                for (int i = 0; i < lines.Count; i++) entries.Add(new SmxEditableEntry(lines[i]));
            }
        }

        public static List<byte[]> ToLines(IList<SmxEditableEntry> entries)
        {
            List<byte[]> lines = new List<byte[]>(entries.Count);
            for (int i = 0; i < entries.Count; i++) lines.Add(entries[i].Raw);
            return lines;
        }

        /// <summary>Writes the file. The first time a file is overwritten a copy is kept next to it as "name.SMX.bak".</summary>
        public static void Write(string path, byte[] header, IList<SmxEditableEntry> entries)
        {
            if (entries.Count > MaxEntries) throw new InvalidDataException("An SMX file can have at most " + MaxEntries + " records.");
            if (File.Exists(path))
            {
                string bak = path + ".bak";
                if (!File.Exists(bak)) File.Copy(path, bak);
            }
            byte[] h = new byte[0x10];
            if (header != null) Array.Copy(header, h, Math.Min(header.Length, 0x10));
            h[0] = 0x10;
            h[1] = (byte)entries.Count;
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            {
                fs.Write(h, 0, h.Length);
                for (int i = 0; i < entries.Count; i++) fs.Write(entries[i].Raw, 0, SmxEditableEntry.RecordSize);
            }
        }
    }
}
