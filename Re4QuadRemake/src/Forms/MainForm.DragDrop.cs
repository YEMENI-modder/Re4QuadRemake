using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.Preset;
using Re4QuadExtremeEditor.src.JSON;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    /// <summary>
    /// Files dropped on the window: every format of File > Open, project files, presets (.json), .udas / .lfs (extract),
    /// .idxj (repack), and folders (one file of each format). A new format only needs a line in DropLoaders.
    /// </summary>
    public partial class MainForm
    {
        private sealed class DropLoader
        {
            public Action<FileStream, FileInfo> Load;
            public Action<string> SetPath;
        }

        private static DropLoader Drop(Action<FileStream, FileInfo> load, Action<string> setPath) { return new DropLoader { Load = load, SetPath = setPath }; }

        private static readonly Dictionary<string, DropLoader> DropLoaders = new Dictionary<string, DropLoader>(StringComparer.OrdinalIgnoreCase)
        {
            { "ESL", Drop(FileManager.LoadFileESL, p => Globals.FilePathESL = p) },
            { "ETS", Drop(ByVersion(FileManager.LoadFileETS_UHD, FileManager.LoadFileETS_Classic, 0, 40, 64), p => Globals.FilePathETS = p) },
            { "ITA", Drop(ByVersion(FileManager.LoadFileITA_UHD, FileManager.LoadFileITA_Classic, 6, 156, 176), p => Globals.FilePathITA = p) },
            { "AEV", Drop(ByVersion(FileManager.LoadFileAEV_UHD, FileManager.LoadFileAEV_Classic, 6, 156, 160), p => Globals.FilePathAEV = p) },
            { "DSE", Drop(FileManager.LoadFileDSE, p => Globals.FilePathDSE = p) },
            { "FSE", Drop(FileManager.LoadFileFSE, p => Globals.FilePathFSE = p) },
            { "SAR", Drop(FileManager.LoadFileSAR, p => Globals.FilePathSAR = p) },
            { "EAR", Drop(FileManager.LoadFileEAR, p => Globals.FilePathEAR = p) },
            { "EMI", Drop(FileManager.LoadFileEMI_UHD, p => Globals.FilePathEMI = p) },
            { "ESE", Drop(FileManager.LoadFileESE_UHD, p => Globals.FilePathESE = p) },
            { "LIT", Drop(FileManager.LoadFileLIT_UHD, p => Globals.FilePathLIT = p) },
            { "EFF", Drop((s, i) => FileManager.LoadFileEFFBLOB(s, SimpleEndianBinaryIO.Endianness.LittleEndian), p => Globals.FilePathEFFBLOB = p) },
            { "AVL", Drop(FileManager.LoadFileAVL, p => Globals.FilePathAVL = p) },
            { "SMX", Drop(FileManager.LoadFileSMX, p => Globals.FilePathSMX = p) },
            { "CAM", Drop(FileManager.LoadFileCAM, p => Globals.FilePathCAM = p) },
            { "RTP", Drop(FileManager.LoadFileRTP, p => Globals.FilePathRTP = p) },
            { "SAT", Drop(FileManager.LoadFileSAT, p => Globals.FilePathSAT = p) },
            { "EAT", Drop(FileManager.LoadFileEAT, p => Globals.FilePathEAT = p) },
            { "SHD", Drop(FileManager.LoadFileSHD_UHD, p => Globals.FilePathSHD = p) },
            { "BLK", Drop(FileManager.LoadFileBLK_UHD, p => Globals.FilePathBLK = p) },
            { "OSD", Drop(FileManager.LoadFileOSD, p => Globals.FilePathOSD = p) },
            { "ANM", Drop(FileManager.LoadFileANM, p => Globals.FilePathANM = p) },
            { "MDT", Drop(FileManager.LoadFileMDT, p => Globals.FilePathMDT = p) },
            { "SLD", Drop(FileManager.LoadFileSLD, p => Globals.FilePathSLD = p) },
            { "SMD", Drop(FileManager.LoadFileSMD, p => Globals.FilePathSMD = p) },
        };

        /// <summary>
        /// The two versions have no mark, only entries of another size. Classic is used when its entries fit in the file and the
        /// extra bytes are too many to be the padding at the end of a UHD file (with one or two entries that cannot be known: UHD).
        /// </summary>
        private static Action<FileStream, FileInfo> ByVersion(Action<FileStream, FileInfo> uhd, Action<FileStream, FileInfo> classic, int countOffset, int uhdSize, int classicSize)
        {
            return (stream, info) =>
            {
                var header = new byte[16];
                int read = stream.Read(header, 0, 16);
                stream.Position = 0;
                long count = read < 16 ? 0 : BitConverter.ToUInt16(header, countOffset);
                bool isClassic = info.Length - 16 >= count * classicSize && count * (classicSize - uhdSize) > 32;
                (isClassic ? classic : uhd)(stream, info);
            };
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            // before the 3D view is ready nothing can be loaded
            e.Effect = glResourcesLoaded && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (!glResourcesLoaded || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths == null || paths.Length == 0) return;
            // the program the files come from waits until this method ends: a message box here would freeze it
            BeginInvoke(new Action(() => OpenDroppedFiles(paths)));
        }

        private static string DropType(string path)
        {
            if (path.EndsWith(".esl.lfs", StringComparison.OrdinalIgnoreCase)) return "ESL"; // opened as it is, the other .lfs are unpacked
            return Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
        }

        private void OpenDroppedFiles(string[] paths)
        {
            var files = new List<string>();
            foreach (string path in paths)
            {
                if (Directory.Exists(path)) files.AddRange(FilesOfFolder(path));
                else files.Add(path);
            }

            // these replace every open file, so they go before the rest
            files = files.OrderBy(f => DropType(f) == "RE4QRP" ? 0 : DropType(f) == "SMD" ? 1 : 2).ToList();

            var unknown = new List<string>();
            var archives = new List<string>();
            var repack = new List<string>();
            foreach (string file in files)
            {
                string type = DropType(file);
                if (type == "RE4QRP") OpenProjectFileWhenReady(file);
                else if (type == "UDAS" || type == "LFS") archives.Add(file);
                else if (type == "IDXJ") repack.Add(file);
                else if (type == "JSON") ImportDroppedPreset(file);
                else if (SldPreview.IsHiddenType(type)) unknown.Add(file);
                else if (DropLoaders.ContainsKey(type)) OpenFile(file, type);
                else unknown.Add(file);
            }

            if (archives.Count > 0 && AskDropped(eLang.DropExtractQuestion, archives)) RunUdasBatchAsync(() => UdasBatchProcessor.ExtractFiles(archives));
            if (repack.Count > 0 && AskDropped(eLang.DropRepackQuestion, repack)) RunUdasBatchAsync(() => UdasBatchProcessor.RepackFiles(repack));
            if (unknown.Count > 0 || files.Count == 0)
            {
                string known = string.Join(" ", DropLoaders.Keys.Where(k => !SldPreview.IsHiddenType(k))) + " RE4QRP JSON UDAS LFS IDXJ";
                MessageBox.Show(string.Format(Lang.GetText(eLang.DropNotSupported), string.Join("\n", (files.Count == 0 ? paths : (IEnumerable<string>)unknown).Take(10).Select(Path.GetFileName)), known),
                    Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static bool AskDropped(eLang question, List<string> files)
        {
            return MessageBox.Show(string.Format(Lang.GetText(question), files.Count) + "\n\n" + string.Join("\n", files.Take(10).Select(Path.GetFileName)),
                "Udas", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        /// <summary>The room files of a folder; only the first one of each format, a room has one of each open.</summary>
        private static IEnumerable<string> FilesOfFolder(string folder)
        {
            try
            {
                return Directory.GetFiles(folder).Where(f => DropLoaders.ContainsKey(DropType(f)))
                    .Where(f => (DropType(f) == "SMD") == Globals.EditMapMode && !SldPreview.IsHiddenType(DropType(f)))
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).GroupBy(DropType).Select(g => g.First()).ToList();
            }
            catch (Exception) { return new string[0]; } // no permission
        }

        /// <summary>Opens a file of one of the formats of DropLoaders, from File > Open or dropped. False when it could not be opened.</summary>
        /// <param name="load">Null = the loader of the format.</param>
        private bool OpenFile(string path, string type, Action<FileStream, FileInfo> load = null)
        {
            if (type == "SMD" && !Globals.EditMapMode && !restoringEditorSession)
            {
                if (!Globals.EditMapModeAvailable) return false;
                SwitchEditMapMode(); // asks first
                if (!Globals.EditMapMode) return false;
            }
            bool opened;
            if (type == "SMD" && !restoringEditorSession && AskOpenMapBeside(path, out opened)) return opened;

            if (!restoringEditorSession && type != "ESL")
            {
                OpenMap other = MapThatHas(type, path);
                if (other != null)
                {
                    MessageBox.Show(Lang.T("{0} is already open in {1}.", Path.GetFileName(path), other.Name), Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
            }

            try
            {
                CrashLog.Write("Open " + type + " " + path);
                if (glResourcesLoaded) glControl.MakeCurrent();
                var info = new FileInfo(path);
                // the map holds its models too, every other format is small
                if (info.Length > 0x1000000 && type != "SMD")
                {
                    MessageBox.Show(Lang.GetText(eLang.MessageBoxFile16MB), Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK);
                    return false;
                }
                if (info.Length == 0)
                {
                    MessageBox.Show(Lang.GetText(eLang.MessageBoxFile0MB), Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK);
                    return false;
                }
                if (info.Length < 16 && (type == "ETS" || type == "ITA" || type == "AEV"))
                {
                    MessageBox.Show(Lang.GetText(eLang.MessageBoxFile16Bytes), Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK);
                    return false;
                }
                if (type != "ESL" || !ShareEsl(path)) Re4LfsConverter.Read(path, load ?? DropLoaders[type].Load);
                DropLoaders[type].SetPath(path);
                CrashLog.Write("Opened " + type + " " + path);
                if (!restoringEditorSession)
                {
                    SaveLastDirectory(path, type);
                    if (type == "SMD") OpenSmxOf(path);
                    OpenMdtBeside(type, path);
                    ShowMaps();
                }
            }
            catch (Exception ex)
            {
                Program.LogError(ex, "Open " + path);
                if (!restoringEditorSession) MessageBox.Show(Path.GetFileName(path) + "\n\n" + ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
            return true;
        }

        private void ImportDroppedPreset(string path)
        {
            PresetEntry preset = PresetFile.Read(path);
            if (preset == null)
            {
                MessageBox.Show(Lang.GetText(eLang.PresetImportFailed) + "\n" + Path.GetFileName(path), Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            preset.Name = PresetFile.GetFreeName(preset.Name);
            preset.FilePath = null;
            try { PresetFile.Save(preset); }
            catch (Exception ex) { MessageBox.Show(ex.Message, Lang.GetText(eLang.MessageBoxErrorTitle), MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
            MessageBox.Show(string.Format(Lang.GetText(eLang.DropPresetAdded), preset.Name), Lang.GetText(eLang.PresetWindowTitle), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
