using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private static readonly string recoveryDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Re4QuadRemake", "Recovery");
        /// <summary>Each open map has a snapshot of its own.</summary>
        private static string recoveryPath
        {
            get
            {
                OpenMap map = OpenMaps.Active;
                return map.RecoveryPath ?? (map.RecoveryPath = Path.Combine(recoveryDirectory,
                    "Quad-" + Process.GetCurrentProcess().Id + "-" + Guid.NewGuid().ToString("N") + ProjectManager.ProjectExtension));
            }
        }
        private readonly Timer recoveryTimer = new Timer { Interval = 45000 };
        private static string recoveryRevision { get { return OpenMaps.Active.RecoveryRevision; } set { OpenMaps.Active.RecoveryRevision = value; } }

        private static string RoomFileName(GroupType type) => type == GroupType.BLK_CONNECT ? "BLK" : type.ToString();

        private static GroupType RoomFileType(string type) => type == "BLK" ? GroupType.BLK_CONNECT :
            Enum.TryParse(type, out GroupType group) ? group : GroupType.NULL;

        private void InitRoomRecovery()
        {
            recoveryTimer.Tick += (sender, args) => WriteRecoverySnapshot();
            FormClosed += (sender, args) =>
            {
                recoveryTimer.Dispose();
                foreach (OpenMap map in OpenMaps.All) RemoveRecovery(map.RecoveryPath);
            };
            recoveryTimer.Start();
            OfferRoomRecovery(false);
        }

        private static void RemoveCurrentRecovery() { RemoveRecovery(OpenMaps.Active.RecoveryPath); }

        private static void RemoveRecovery(string path)
        {
            if (path == null || !File.Exists(path)) return;
            try { File.Delete(path); }
            catch (IOException ex) { Program.LogError(ex, "Remove Quad recovery snapshot"); }
            catch (UnauthorizedAccessException ex) { Program.LogError(ex, "Remove Quad recovery snapshot"); }
        }

        private bool WriteRecoverySnapshot(bool force = false)
        {
            if ((!force && ActiveForm != this) || !glResourcesLoaded || clearingScene || restoringEditorSession || gizmoTool.IsDragging) return false;
            var files = UndoManager.UnsavedGroups().ToArray();
            string revision = string.Join(";", files.Select(type => $"{type}:{UndoManager.CurrentRevision(type)}"));
            string bankRevision = BankRecoveryRevision();
            revision += "|" + bankRevision;
            if (revision == recoveryRevision) return File.Exists(recoveryPath);
            if (files.Length == 0 && bankRevision.Length == 0)
            {
                RemoveCurrentRecovery();
                recoveryRevision = revision;
                return false;
            }

            try
            {
                Directory.CreateDirectory(recoveryDirectory);
                var types = new HashSet<string>(files.Select(RoomFileName));
                if (bankRevision.Length != 0) types.Add("SideLoadingBanks");
                ProjectManager.SaveProject(recoveryPath, null, true, types);
                recoveryRevision = revision;
                return true;
            }
            catch (Exception ex) { Program.LogError(ex, "Write Quad recovery snapshot"); return false; }
        }

        private static bool IsLiveRecovery(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path).Split('-');
            if (name.Length != 3 || !int.TryParse(name[1], out int id)) return true;
            try
            {
                using (var process = Process.GetProcessById(id)) return !process.HasExited;
            }
            catch (ArgumentException) { return false; }
        }

        private void OfferRoomRecovery(bool requested)
        {
            string session = null; // of the program that stopped: it can have left one for each of its maps
            for (int i = 0; OfferRoomRecovery(requested && i == 0, i > 0, ref session); i++) { }
        }

        /// <summary>True when the entries were restored, so there may be another one.</summary>
        private bool OfferRoomRecovery(bool requested, bool inNewMap, ref string session)
        {
            if (!glResourcesLoaded) return false;
            string wanted = session;
            try
            {
                var old = Directory.Exists(recoveryDirectory) ? new DirectoryInfo(recoveryDirectory)
                    .EnumerateFiles("Quad-*.re4qrp").Where(file => !IsLiveRecovery(file.FullName) && (wanted == null || file.Name.Split('-')[1] == wanted)).OrderByDescending(file => file.LastWriteTime).FirstOrDefault() : null;
                if (old == null)
                {
                    if (requested) ShowEditStatus(Lang.T("No unsaved recovery snapshot found."));
                    return false;
                }
                string[] files = ProjectManager.ListProjectFiles(old.FullName);
                if (files.Length == 0) return false;
                session = old.Name.Split('-')[1];

                using (var dialog = new RoomChoiceDialog(Lang.T("Recover unsaved room files"), files,
                    Enumerable.Range(0, files.Length), selected => Lang.T("Snapshot from {0:g}. Restore {1} entries from the snapshot into Quad. Original files on disk stay as they are until you save.", old.LastWriteTime, selected.Length)))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                    if (inNewMap) AddEmptyMap();
                    string[] chosen = dialog.Chosen.Select(index => files[index]).ToArray();
                    glControl.MakeCurrent();
                    ProjectManager.LoadProject(old.FullName, null, true, new HashSet<string>(chosen));
                    foreach (string type in chosen) UndoManager.MarkRecovered(RoomFileType(type));
                    TreeViewUpdateSelecteds();
                    ShowMaps();
                    InvalidateLinkedEntries();
                    bool complete = WriteRecoverySnapshot(force: true) && chosen.Length == files.Length;
                    if (complete) File.Delete(old.FullName);
                    ShowEditStatus(Lang.T("Recovered {0} as unsaved edits", string.Join(", ", chosen)));
                    return complete;
                }
            }
            catch (Exception ex)
            {
                Program.LogError(ex, "Read Quad recovery snapshot");
                MessageBox.Show(ex.Message, Lang.T("Recover unsaved room files"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
    }
}
