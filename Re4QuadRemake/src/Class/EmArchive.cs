using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// An enemy archive, [GAME]\BIO4\Em\emXX.udas / plXX.udas (or .udas.lfs), read in place: only the entries that are asked for
    /// are read, nothing is unpacked to the disk. Layout from JADERLINK's extractor (third_party\DATUDAS_TOOL).
    /// </summary>
    public sealed class EmArchive
    {
        private struct Entry { public long Offset; public int Length; public string Extension; }

        private static readonly Dictionary<string, EmArchive> known = new Dictionary<string, EmArchive>(StringComparer.OrdinalIgnoreCase);

        private readonly string path, stamp;
        private readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();
        private Stream stream;

        /// <summary>"em10", "pl0e"...</summary>
        public string Name { get; private set; }

        /// <summary>name = archive name, e.g. "em10" or "pl0e". Null when the game has no such file.</summary>
        public static string FindSource(string gameDirectory, string name)
        {
            if (string.IsNullOrEmpty(gameDirectory)) return null;
            string plain = Path.Combine(gameDirectory, "BIO4", "Em", name + ".udas");
            // the game opens the .lfs first when both exist
            if (File.Exists(plain + ".lfs")) return plain + ".lfs";
            return File.Exists(plain) ? plain : null;
        }

        /// <summary>Null when the file cannot be read.</summary>
        public static EmArchive Get(string path)
        {
            EmArchive archive;
            if (known.TryGetValue(path, out archive)) return archive;
            try { archive = new EmArchive(path); }
            catch (Exception ex) { archive = null; EmModels.Log(path + ": " + ex.Message); }
            return known[path] = archive;
        }

        /// <summary>True when an enemy file was replaced, or its .lfs was added or removed, after it was read.</summary>
        public static bool AnyReplaced()
        {
            foreach (var item in known)
            {
                string plain = item.Key.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase) ? item.Key.Substring(0, item.Key.Length - 4) : item.Key;
                bool lfs = File.Exists(plain + ".lfs");
                if (lfs != (plain.Length != item.Key.Length)) return true;
                if (item.Value != null && item.Value.stamp != GameFile.Stamp(item.Key)) return true;
            }
            return false;
        }

        /// <summary>The files are looked at again the next time.</summary>
        public static void Reset()
        {
            foreach (EmArchive archive in known.Values) if (archive != null) archive.Close();
            known.Clear();
        }

        private EmArchive(string path)
        {
            this.path = path;
            stamp = GameFile.Stamp(path);
            Name = Path.GetFileName(path).Split('.')[0].ToLowerInvariant();
            try { ReadEntries(); }
            finally { Close(); }
        }

        private void ReadEntries()
        {
            stream = GameFile.Open(path);
            for (int block = 0x20; block <= 0x40; block += 0x20)
            {
                byte[] head = GameFile.Read(stream, block, 16);
                uint type = BitConverter.ToUInt32(head, 0), size = BitConverter.ToUInt32(head, 4), start = BitConverter.ToUInt32(head, 12);
                if (type == 0xFFFFFFFF) break;
                if (type != 0) continue; // sound

                int amount = BitConverter.ToInt32(GameFile.Read(stream, start, 4), 0);
                if (amount < 0 || amount >= 0x10000) throw new InvalidDataException("invalid archive");
                byte[] table = GameFile.Read(stream, start + 16L, amount * 8); // offsets, then types
                for (int i = 0; i < amount; i++)
                {
                    long offset = BitConverter.ToUInt32(table, i * 4);
                    long end = i + 1 < amount ? BitConverter.ToUInt32(table, i * 4 + 4) : size;
                    if (end <= offset) continue;
                    entries[i] = new Entry
                    {
                        Offset = start + offset,
                        Length = (int)(end - offset),
                        Extension = Encoding.ASCII.GetString(table, (amount + i) * 4, 4).Trim('\0', ' ').ToUpperInvariant()
                    };
                }
                return;
            }
            throw new InvalidDataException("the archive has no files");
        }

        /// <summary>Entry numbers of that type ("FCV"), in order.</summary>
        public List<int> Find(string extension)
        {
            var result = new List<int>();
            foreach (var entry in entries) if (entry.Value.Extension == extension) result.Add(entry.Key);
            result.Sort();
            return result;
        }

        /// <summary>The same for an entry of any type, null when there is no such entry.</summary>
        public byte[] Read(int index)
        {
            Entry entry;
            return entries.TryGetValue(index, out entry) ? Read(index, entry.Extension) : null;
        }

        /// <summary>The archive stays open until Close.</summary>
        public byte[] Read(int index, string extension)
        {
            Entry entry;
            if (!entries.TryGetValue(index, out entry) || !string.Equals(entry.Extension, extension, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("entry " + index + " is not " + extension);
            if (stream == null) stream = GameFile.Open(path);
            return GameFile.Read(stream, entry.Offset, entry.Length);
        }

        public void Close()
        {
            if (stream != null) stream.Dispose();
            stream = null;
        }
    }
}
