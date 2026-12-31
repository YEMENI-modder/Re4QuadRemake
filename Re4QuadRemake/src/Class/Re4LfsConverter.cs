using System;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Unpacks ".lfs" files into what they wrap (".pack", ".udas", ".esl", ...) and packs them back, with the
    /// code built into the editor (third_party\RE4LFS). No external program or DLL is used.
    /// </summary>
    public static class Re4LfsConverter
    {
        /// <summary>
        /// Resolves an ImagePackHD texture pack file given its base name without extension
        /// (e.g. "4400XXXX"), trying each of these in order inside packDir:
        ///   1. {baseFileName}.pack       - used directly if present
        ///   2. {baseFileName}.pack.lfs   - extracted via ConvertAndGetPackPath, then used
        ///   3. {baseFileName}.yz2        - used directly if present
        ///   4. {baseFileName}.yz2.lfs    - extracted via ConvertAndGetPackPath, then used
        /// .pack and .yz2 are the same binary layout (table of offsets + DDS/TGA entries,
        /// read identically by ImagePackHDLoader.LoadPack/LoadImageFromPack) - JADERLINK's own
        /// NewAge packing tool can output either one, extension only, and a pack shipped only
        /// as .yz2/.yz2.lfs was previously never found by any of the three callers of this
        /// logic (RoomModelPaths/EffTable4LinkedModels/ItmModels each only checked .pack/.pack.lfs).
        /// Returns null if none of the four are found (or if the .lfs found is damaged,
        /// see ConvertAndGetPackPath).
        /// </summary>
        public static string ResolvePackOrYz2(string packDir, string baseFileName, Func<string, string, string> findFile)
        {
            if (string.IsNullOrEmpty(packDir) || string.IsNullOrEmpty(baseFileName) || findFile == null)
            {
                return null;
            }

            // ".pack.yz2" is the name the UHD game itself uses (same layout as .pack)
            string[] extensions = { ".pack", ".pack.yz2", ".yz2" };
            foreach (string ext in extensions)
            {
                string fileName = baseFileName + ext;

                string directFile = findFile(packDir, fileName);
                if (directFile != null)
                {
                    return directFile;
                }

                string lfsFileName = fileName + ".lfs";
                string lfsFile = findFile(packDir, lfsFileName);
                if (lfsFile != null)
                {
                    string converted = ConvertAndGetPackPath(lfsFile);
                    if (converted != null)
                    {
                        return converted;
                    }
                    // Extraction failed (damaged .lfs, read-only folder, etc.) - fall through and
                    // still try .yz2/.yz2.lfs rather than giving up immediately, in case the
                    // other extension's variant happens to also be present and usable.
                }
            }

            return null;
        }

        /// <summary>Same order as ResolvePackOrYz2, but a ".lfs" is returned as it is: GameFile reads it without unpacking.</summary>
        public static string FindPackOrLfs(string packDir, string baseFileName, Func<string, string, string> findFile)
        {
            foreach (string ext in new[] { ".pack", ".pack.yz2", ".yz2" })
            {
                string file = findFile(packDir, baseFileName + ext) ?? findFile(packDir, baseFileName + ext + ".lfs");
                if (file != null) return file;
            }
            return null;
        }

        /// <summary>
        /// Unpacks lfsFilePath (e.g. "4400XXXX.pack.lfs") next to it, without the ".lfs", and then deletes the ".lfs".
        /// Returns the new path, or null if it failed (the ".lfs" stays). A file that already exists
        /// with that name is never replaced: it can be one the user repacked.
        /// </summary>
        public static string ConvertAndGetPackPath(string lfsFilePath)
        {
            string error;
            return ConvertAndGetPackPath(lfsFilePath, out error);
        }

        public static string ConvertAndGetPackPath(string lfsFilePath, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(lfsFilePath) || !File.Exists(lfsFilePath)) { error = Lang.T("file not found"); return null; }

            string outputPath = lfsFilePath.Substring(0, lfsFilePath.Length - ".lfs".Length);
            if (File.Exists(outputPath)) { error = Lang.T("{0} already exists, it was not replaced", Path.GetFileName(outputPath)); return null; }

            try { Decompress(lfsFilePath, outputPath); }
            catch (Exception ex) { error = ex.Message; return null; }

            try { File.Delete(lfsFilePath); } catch (Exception) { }
            return outputPath;
        }

        public static bool IsLfs(string path) { return path != null && path.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase); }

        /// <summary>"Emleon01.esl.lfs" -> "Emleon01.esl"; every other path as it is.</summary>
        public static string PlainPath(string path) { return IsLfs(path) ? path.Substring(0, path.Length - 4) : path; }

        /// <summary>The file itself, or its ".lfs" when only that one exists. Null when there is none.</summary>
        public static string FindFileOrLfs(string path) { return File.Exists(path) ? path : File.Exists(path + ".lfs") ? path + ".lfs" : null; }

        /// <summary>Gives the loader the content of a room file; a ".lfs" is unpacked to a temporary file for it.</summary>
        public static void Read(string path, Action<FileStream, FileInfo> load)
        {
            if (!IsLfs(path))
            {
                var info = new FileInfo(path);
                using (FileStream file = info.OpenRead()) load(file, info);
                return;
            }
            string temp = Path.GetTempFileName();
            try
            {
                Decompress(path, temp);
                var info = new FileInfo(temp);
                using (FileStream file = info.OpenRead()) load(file, info);
            }
            finally { try { File.Delete(temp); } catch (Exception) { } }
        }

        /// <summary>Writes a room file; the name ".lfs" packs it, the game crashes with plain data in one. The old file stays when anything fails.</summary>
        public static void Write(string path, Action<FileStream> save)
        {
            if (!IsLfs(path)) { SafeFileWriter.Save(path, save); return; }
            string temp = Path.GetTempFileName();
            try
            {
                SafeFileWriter.Save(temp, save);
                SafeFileWriter.Save(path, output =>
                {
                    using (FileStream input = File.OpenRead(temp)) RE4LFS.Lfs.Compress(input, output);
                    using (var check = new MemoryStream())
                    {
                        output.Position = 0;
                        RE4LFS.Lfs.Decompress(output, check);
                        byte[] plain = File.ReadAllBytes(temp), packed = check.ToArray();
                        bool same = plain.Length == packed.Length;
                        for (int i = 0; same && i < plain.Length; i++) same = plain[i] == packed[i];
                        if (!same) throw new InvalidDataException(Lang.T("The packed file is not the same as the original, nothing was saved."));
                    }
                });
            }
            finally { try { File.Delete(temp); } catch (Exception) { } }
        }

        /// <summary>Unpacks a ".lfs" in outputPath and leaves the ".lfs" alone. Throws on failure.</summary>
        public static void Decompress(string lfsFilePath, string outputPath)
        {
            using (FileStream input = File.OpenRead(lfsFilePath))
            {
                SafeFileWriter.Save(outputPath, output => RE4LFS.Lfs.Decompress(input, output));
            }
        }

        /// <summary>Packs a file as "[file].lfs" next to it. The file itself stays. Throws on failure.</summary>
        public static void Compress(string filePath)
        {
            using (FileStream input = File.OpenRead(filePath))
            {
                SafeFileWriter.Save(filePath + ".lfs", output => RE4LFS.Lfs.Compress(input, output));
            }
        }
    }
}
