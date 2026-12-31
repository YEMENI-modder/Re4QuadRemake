using System;
using System.Collections.Generic;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Reads the files of the game in place for the ITM / ETM / Em models. A ".lfs" is read as if it was unpacked, nothing is
    /// written to the disk. Remembers the size and date of every file it opened, for the "Refresh" buttons in Options.
    /// </summary>
    internal static class GameFile
    {
        private static readonly Dictionary<string, string> used = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Other programs can still replace or delete the file while it is open here.</summary>
        public static Stream Open(string path)
        {
            used[path] = Stamp(path);
            var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
            if (!path.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase)) return file;
            try { return new RE4LFS.LfsStream(file); }
            catch (Exception) { file.Dispose(); throw; }
        }

        /// <summary>Changes when the file changes.</summary>
        public static string Stamp(string path)
        {
            var info = new FileInfo(path);
            return info.Exists ? info.Length + "|" + info.LastWriteTimeUtc.Ticks : "";
        }

        public static byte[] Read(Stream stream, long offset, int count)
        {
            if (offset < 0 || count < 0 || offset + count > stream.Length) throw new EndOfStreamException();
            var data = new byte[count];
            stream.Position = offset;
            for (int done = 0; done < count;)
            {
                int n = stream.Read(data, done, count - done);
                if (n <= 0) throw new EndOfStreamException();
                done += n;
            }
            return data;
        }

        /// <summary>True when a file that was read is now different or gone.</summary>
        public static bool AnyChanged()
        {
            foreach (var file in used) if (Stamp(file.Key) != file.Value) return true;
            return false;
        }

        public static void Forget() { used.Clear(); }

        /// <summary>Until this version the models were copied to these folders; they are not used anymore.</summary>
        public static void DeleteOldCaches()
        {
            foreach (string name in new[] { "ItmModelsCache", "EtmModelsCache", "EmModelsCache" })
            {
                try
                {
                    string folder = Path.Combine(Consts.dataDiretory, name);
                    if (Directory.Exists(folder)) Directory.Delete(folder, true);
                }
                catch (Exception) { } // in use or read-only: tried again the next time
            }
        }
    }
}
