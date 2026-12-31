using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Implements the "Udas" batch Extract/Repack workflow described by the user:
    ///   Extract: for each StX room folder under [Game]\BIO4, unpacks the ".lfs" files (Re4LfsConverter)
    ///            and then extracts the ".udas" files (UdasConverter).
    ///   Repack:  for each StX room folder, builds the ".idxJ" files back into ".udas" (UdasConverter).
    /// "All Maps" walks every StX folder found under BIO4. The single-map variants
    /// (Village/Castle/Island/Mercenaries/Separate Ways) only walk their own fixed St1-St5
    /// folder and stop there, as opposed to searching for every StX like "All Maps" does.
    /// </summary>
    public static class UdasBatchProcessor
    {
        /// <summary>
        /// Result summary for a batch run, so the caller can decide whether/how to report it
        /// without needing this class to touch the UI directly.
        /// </summary>
        public class BatchResult
        {
            public int FoldersScanned;
            public int LfsConverted;
            public int UdasExtracted;
            public int IdxjRepacked;
            public List<string> Errors = new List<string>();
        }

        private static string FindBio4Dir(string gameDirectory)
        {
            if (string.IsNullOrEmpty(gameDirectory) || !Directory.Exists(gameDirectory)) { return null; }
            try
            {
                return Directory.GetDirectories(gameDirectory)
                    .FirstOrDefault(d => string.Equals(Path.GetFileName(d), "BIO4", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Finds every StX folder directly under BIO4 (St0, St1, St2, ... StN), sorted naturally.
        /// </summary>
        private static List<string> FindAllStFolders(string bio4Dir)
        {
            List<string> result = new List<string>();
            if (bio4Dir == null || !Directory.Exists(bio4Dir)) { return result; }

            try
            {
                Regex stPattern = new Regex(@"^St\d+$", RegexOptions.IgnoreCase);
                result = Directory.GetDirectories(bio4Dir)
                    .Where(d => stPattern.IsMatch(Path.GetFileName(d)))
                    .OrderBy(d =>
                    {
                        int n;
                        return int.TryParse(new string(Path.GetFileName(d).Where(char.IsDigit).ToArray()), out n) ? n : int.MaxValue;
                    })
                    .ToList();
            }
            catch (Exception) { }

            return result;
        }

        /// <summary>
        /// Finds one specific StX folder directly under BIO4 (e.g. "St1"), or null if missing.
        /// </summary>
        private static string FindSingleStFolder(string bio4Dir, int stIndex)
        {
            if (bio4Dir == null || !Directory.Exists(bio4Dir)) { return null; }
            string target = "St" + stIndex;
            try
            {
                return Directory.GetDirectories(bio4Dir)
                    .FirstOrDefault(d => string.Equals(Path.GetFileName(d), target, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Extract step for a single StX folder, with its subfolders (room folders live inside StX).
        /// </summary>
        private static void ExtractStFolder(string stFolder, BatchResult result)
        {
            result.FoldersScanned++;

            List<string> allFiles;
            try
            {
                allFiles = Directory.GetFiles(stFolder, "*.*", SearchOption.AllDirectories).ToList();
            }
            catch (Exception ex)
            {
                result.Errors.Add(stFolder + ": " + ex.Message);
                return;
            }

            ExtractFileList(allFiles, result);
        }

        /// <summary>
        /// First unpacks every ".lfs", then extracts the ".udas" files: the ones already in the list and the ones
        /// that just came out of a ".lfs". One bad file does not stop the others.
        /// </summary>
        private static void ExtractFileList(List<string> files, BatchResult result)
        {
            List<string> udasFiles = files.Where(f => f.EndsWith(".udas", StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (string lfs in files.Where(f => f.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase)))
            {
                string error;
                string unpacked = Re4LfsConverter.ConvertAndGetPackPath(lfs, out error);
                if (unpacked == null) { result.Errors.Add(lfs + ": " + error); continue; }
                result.LfsConverted++;
                if (unpacked.EndsWith(".udas", StringComparison.OrdinalIgnoreCase)) udasFiles.Add(unpacked);
            }

            foreach (string udas in udasFiles.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string error = UdasConverter.Extract(udas);
                if (error == null) result.UdasExtracted++;
                else result.Errors.Add(udas + ": " + error);
            }
        }

        private static void RepackFileList(IEnumerable<string> files, BatchResult result)
        {
            foreach (string idxj in files.Where(f => f.EndsWith(".idxj", StringComparison.OrdinalIgnoreCase)))
            {
                string error = UdasConverter.Repack(idxj);
                if (error == null) result.IdxjRepacked++;
                else result.Errors.Add(idxj + ": " + error);
            }
        }

        /// <summary>"Compress to LFS": packs each file as "[file].lfs" next to it.</summary>
        public static BatchResult CompressFiles(IEnumerable<string> filePaths)
        {
            BatchResult result = new BatchResult();
            foreach (string file in filePaths.Where(f => !f.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase)))
            {
                try { Re4LfsConverter.Compress(file); }
                catch (Exception ex) { result.Errors.Add(file + ": " + ex.Message); }
            }
            return result;
        }

        /// <summary>
        /// Repack step for a single StX folder: every ".idxJ" is built back into its ".udas".
        /// </summary>
        private static void RepackStFolder(string stFolder, BatchResult result)
        {
            result.FoldersScanned++;

            List<string> allFiles;
            try
            {
                allFiles = Directory.GetFiles(stFolder, "*.*", SearchOption.AllDirectories).ToList();
            }
            catch (Exception ex)
            {
                result.Errors.Add(stFolder + ": " + ex.Message);
                return;
            }

            RepackFileList(allFiles, result);
        }

        /// <summary>
        /// "Extract All Maps (ALL STX)": walks every StX folder found under [Game]\BIO4.
        /// </summary>
        public static BatchResult ExtractAllMaps(string gameDirectory)
        {
            BatchResult result = new BatchResult();
            string bio4 = FindBio4Dir(gameDirectory);
            if (bio4 == null)
            {
                result.Errors.Add(Lang.T("BIO4 folder not found under the game directory."));
                return result;
            }

            foreach (string stFolder in FindAllStFolders(bio4))
            {
                ExtractStFolder(stFolder, result);
            }
            return result;
        }

        /// <summary>
        /// "Extract Village/Castle/Island/Mercenaries/Separate Ways Map": walks only the one
        /// fixed StX folder (stIndex 1-5) and stops - it does not search for any other StX.
        /// </summary>
        public static BatchResult ExtractSingleMap(string gameDirectory, int stIndex)
        {
            BatchResult result = new BatchResult();
            string bio4 = FindBio4Dir(gameDirectory);
            if (bio4 == null)
            {
                result.Errors.Add(Lang.T("BIO4 folder not found under the game directory."));
                return result;
            }

            string stFolder = FindSingleStFolder(bio4, stIndex);
            if (stFolder == null)
            {
                result.Errors.Add(Lang.T("{0} folder not found under BIO4.", "St" + stIndex));
                return result;
            }

            ExtractStFolder(stFolder, result);
            return result;
        }

        /// <summary>
        /// "Repack All Maps (ALL STX)": walks every StX folder found under [Game]\BIO4.
        /// </summary>
        public static BatchResult RepackAllMaps(string gameDirectory)
        {
            BatchResult result = new BatchResult();
            string bio4 = FindBio4Dir(gameDirectory);
            if (bio4 == null)
            {
                result.Errors.Add(Lang.T("BIO4 folder not found under the game directory."));
                return result;
            }

            foreach (string stFolder in FindAllStFolders(bio4))
            {
                RepackStFolder(stFolder, result);
            }
            return result;
        }

        /// <summary>
        /// "Repack Village/Castle/Island/Mercenaries/Separate Ways Map": walks only the one
        /// fixed StX folder (stIndex 1-5) and stops.
        /// </summary>
        public static BatchResult RepackSingleMap(string gameDirectory, int stIndex)
        {
            BatchResult result = new BatchResult();
            string bio4 = FindBio4Dir(gameDirectory);
            if (bio4 == null)
            {
                result.Errors.Add(Lang.T("BIO4 folder not found under the game directory."));
                return result;
            }

            string stFolder = FindSingleStFolder(bio4, stIndex);
            if (stFolder == null)
            {
                result.Errors.Add(Lang.T("{0} folder not found under BIO4.", "St" + stIndex));
                return result;
            }

            RepackStFolder(stFolder, result);
            return result;
        }

        /// <summary>
        /// "Extract Map": user-picked files (.udas or .lfs, one or more).
        /// </summary>
        public static BatchResult ExtractFiles(IEnumerable<string> filePaths)
        {
            BatchResult result = new BatchResult();
            ExtractFileList(filePaths.Where(File.Exists).ToList(), result);
            return result;
        }

        /// <summary>
        /// "Extract folder": user-picked folder(s); recurses and behaves like ExtractStFolder
        /// but on an arbitrary folder rather than a specific StX.
        /// </summary>
        public static BatchResult ExtractFolder(string folderPath)
        {
            BatchResult result = new BatchResult();
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                result.Errors.Add(Lang.T("Folder not found: {0}", folderPath));
                return result;
            }
            ExtractStFolder(folderPath, result);
            return result;
        }

        /// <summary>
        /// "Repack Map": user-picked individual ".Idxj" files.
        /// </summary>
        public static BatchResult RepackFiles(IEnumerable<string> filePaths)
        {
            BatchResult result = new BatchResult();
            RepackFileList(filePaths.Where(File.Exists), result);
            return result;
        }

        /// <summary>
        /// "Repack folder": user-picked folder; recurses like RepackStFolder.
        /// </summary>
        public static BatchResult RepackFolder(string folderPath)
        {
            BatchResult result = new BatchResult();
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
            {
                result.Errors.Add(Lang.T("Folder not found: {0}", folderPath));
                return result;
            }
            RepackStFolder(folderPath, result);
            return result;
        }
    }
}
