using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.JSON;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor.src.JSON
{
    /// <summary>Paths to the last open files and the room. Editor settings are stored separately.</summary>
    public sealed class EditorSession
    {
        public string RoomKey { get; set; }
        public RoomModelLoadSource RoomSource { get; set; }
        public Dictionary<string, string> RoomFiles { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, Re4Version> FileVersions { get; set; } = new Dictionary<string, Re4Version>();
        public List<Dictionary<string, string>> Maps { get; set; } = new List<Dictionary<string, string>>();
        public int ActiveMap { get; set; }
        public List<RoomBankSession> SideLoadingFiles { get; set; } = new List<RoomBankSession>();
        public byte SideLoadingBank { get; set; }
        public bool NumberedType04Adapter { get; set; }

        public EditorCameraPose ViewportCamera { get; set; }

        /// <summary>The other rooms that were open beside this one.</summary>
        public List<EditorSession> OtherRooms { get; set; } = new List<EditorSession>();

        internal bool HasPaths => !string.IsNullOrWhiteSpace(RoomKey) || RoomFiles.Count != 0 || SideLoadingFiles?.Count > 0 || Maps.Any(map => map.Count != 0) || OtherRooms?.Count > 0;
    }

    public sealed class RoomBankSession
    {
        public string Room { get; set; }
        public byte Bank { get; set; }
        public string FileType { get; set; }
        public string Path { get; set; }
    }

    public sealed class EditorCameraPose
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public float FieldOfView { get; set; }
    }

}

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        internal static IEnumerable<string> EditorFileTypes => DropLoaders.Keys;
        private bool restoringEditorSession;
        internal bool SessionPathsEdited { get; set; }

        private static string SessionPathField(string type) => "FilePath" + (type == "EFF" ? "EFFBLOB" : type);

        private static string ActiveFilePath(string type) => typeof(Globals).GetField(SessionPathField(type))?.GetValue(null) as string;

        private EditorSession CaptureEditorSession()
        {
            var session = new EditorSession
            {
                RoomKey = DataBase.SelectedRoom?.GetRoomInfo.RoomKey,
                RoomSource = DataBase.SelectedRoom?.ModelSource ?? RoomModelLoadSource.Xcar,
                ActiveMap = OpenMaps.All.IndexOf(OpenMaps.Active),
                ViewportCamera = CameraPose()
            };
            if (!Globals.EditMapMode)
            {
                session.ActiveMap = 0;
                session.OtherRooms = OpenMaps.Others.Select(SessionOf).Where(room => room.HasPaths).ToList();
            }

            if (activeRoomBank != null)
            {
                session.SideLoadingFiles = CaptureRoomBankPaths().ToList();
                session.SideLoadingBank = activeRoomBank.Number;
                session.NumberedType04Adapter = numberedAdapterMenu.Checked;
            }
            foreach (string type in EditorFileTypes.Where(type => !OpenMaps.Formats.Contains(type) &&
                (activeRoomBank == null || !RoomBank.FileTypes.Contains(type))))
            {
                string path = ActiveFilePath(type);
                if (!string.IsNullOrWhiteSpace(path)) session.RoomFiles[type] = path;
            }
            if (session.RoomFiles.ContainsKey("ETS") && DataBase.FileETS != null)
                session.FileVersions["ETS"] = DataBase.FileETS.GetRe4Version;
            if (session.RoomFiles.ContainsKey("ITA") && DataBase.FileITA != null)
                session.FileVersions["ITA"] = DataBase.FileITA.GetRe4Version;
            if (session.RoomFiles.ContainsKey("AEV") && DataBase.FileAEV != null)
                session.FileVersions["AEV"] = DataBase.FileAEV.GetRe4Version;

            foreach (OpenMap map in Globals.EditMapMode ? OpenMaps.All : new[] { OpenMaps.Active })
            {
                var files = new Dictionary<string, string>();
                foreach (string type in OpenMaps.Formats)
                {
                    string path = map.Active ? ActiveFilePath(type) : map.StoredPath(SessionPathField(type));
                    if (!string.IsNullOrWhiteSpace(path)) files[type] = path;
                }
                session.Maps.Add(files);
            }
            return session;
        }

        private bool startupShown, sessionRestoreQueued, explicitStartupProject;

        private void QueueSessionRestore()
        {
            if (!startupShown || !glResourcesLoaded || sessionRestoreQueued) return;
            sessionRestoreQueued = true;
            BeginInvoke(new Action(() =>
            {
                RestoreRememberedSession();
                InitRoomRecovery();
            }));
        }

        private void RestoreRememberedSession()
        {
            var cfg = Globals.BackupConfigs;
            if (cfg?.RestoreEditorSession != true || cfg.RememberedSession == null || !glResourcesLoaded ||
                explicitStartupProject || Globals.IsProjectActive || DataBase.SelectedRoom != null || EditorFileTypes.Any(type => ActiveFilePath(type) != null))
                return;

            var session = cfg.RememberedSession;
            if (!session.HasPaths && session.ViewportCamera == null) return;
            var missing = new List<string>();
            restoringEditorSession = true;
            CrashLog.Write("Restore session " + session.RoomKey);
            treeViewObjs.BeginUpdate();
            try
            {
                glControl.MakeCurrent();
                RestoreSessionRoom(session, missing);
                if (Globals.EditMapModeAvailable && !Globals.EditMapMode && (session.Maps.Count > 1 || session.Maps.Any(map => map.ContainsKey("SMD"))))
                {
                    Globals.EditMapMode = true;
                    cfg.EditMapMode = true;
                    ApplyEditMapModeUI();
                }

                for (int i = 0; i < session.Maps.Count; i++)
                {
                    if (i > 0 && !Globals.EditMapModeAvailable) break;
                    if (i > 0) OpenMaps.Add();
                    RestoreSessionFiles(Globals.EditMapModeAvailable ? session.Maps[i] : session.Maps[i].Where(file => file.Key != "SMD").ToDictionary(file => file.Key, file => file.Value), null, missing);
                }
                if (session.ActiveMap >= 0 && session.ActiveMap < OpenMaps.All.Count)
                    GoToMap(OpenMaps.All[session.ActiveMap]);

                if (session.OtherRooms != null && session.OtherRooms.Count > 0 && !Globals.EditMapMode)
                {
                    OpenMap first = OpenMaps.Active;
                    foreach (EditorSession other in session.OtherRooms.Where(room => room != null))
                    {
                        AddEmptyMap();
                        RestoreSessionRoom(other, missing);
                        OpenMaps.Active.Camera = other.ViewportCamera;
                        RestoreSessionCamera(other.ViewportCamera);
                        ShowMaps();
                    }
                    GoToMap(first);
                }

                ShowMaps();
                ShowRoomLabel();
            }
            catch (Exception ex)
            {
                Program.LogError(ex, "Restore saved room and files");
            }
            finally
            {
                restoringEditorSession = false;
                treeViewObjs.EndUpdate();
            }
            RestoreSessionCamera(session.ViewportCamera);
            if (missing.Count != 0)
                MessageBox.Show(Lang.T("These session files could not be reopened.") + Environment.NewLine + string.Join(Environment.NewLine, missing),
                    Lang.T("Restore session"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RestoreSessionRoom(EditorSession session, List<string> missing)
        {
            if (!string.IsNullOrWhiteSpace(session.RoomKey))
            {
                var room = DataBase.RoomList.FirstOrDefault(r => string.Equals(r.RoomKey, session.RoomKey, StringComparison.OrdinalIgnoreCase));
                if (room != null)
                {
                    try { DataBase.SelectedRoom = new Room(room, session.RoomSource); }
                    catch (Exception ex) { Program.LogError(ex, "Restore room"); missing.Add(session.RoomKey); }
                }
                else missing.Add(session.RoomKey);
            }

            RestoreSessionFiles(session.RoomFiles, session.FileVersions, missing);
            var roomBanksOnDisk = session.SideLoadingFiles?.Where(file => file != null && IsRoomKey(file.Room) &&
                RoomBank.FileTypes.Contains(file.FileType) && !string.IsNullOrWhiteSpace(file.Path)).ToArray();
            if (roomBanksOnDisk?.Length > 0)
            {
                string room = roomBanksOnDisk[0].Room;
                LoadSideLoadingBanks(room, roomBanksOnDisk.Where(file => string.Equals(file.Room, room, StringComparison.OrdinalIgnoreCase))
                    .Select(file => (file.Bank, file.FileType, file.Path)), missing);
                if (roomBanks.TryGetValue(session.SideLoadingBank, out var bank)) ActivateRoomBank(bank);
                numberedAdapterMenu.Checked = session.NumberedType04Adapter;
            }
        }

        private void RestoreSessionCamera(EditorCameraPose pose)
        {
            if (pose == null || !new[] { pose.X, pose.Y, pose.Z, pose.Yaw, pose.Pitch }.All(
                value => !float.IsNaN(value) && !float.IsInfinity(value))) return;

            cameraMove.SetCameraModeFly();
            camera.SetToFlyMode();
            pendingLookDX = pendingLookDY = 0f;
            camera.Position = new Vector3(pose.X, pose.Y, pose.Z);
            camera.YawDegrees = pose.Yaw;
            camera.PitchDegrees = pose.Pitch;
            if (pose.FieldOfView > 0 && !float.IsInfinity(pose.FieldOfView))
            {
                SetFovTarget(pose.FieldOfView);
                Globals.FOV = fovCurrent = fovTarget;
                cameraMove.SyncFovDisplay(fovTarget);
                ProjMatrix = ReturnNewProjMatrix();
            }
            UpdateCameraMatrix();
            CrashLog.Write("Restored editor viewport " + camera.Position + " yaw=" + camera.YawDegrees + " pitch=" + camera.PitchDegrees);
            glControl.Invalidate();
        }

        private void RestoreSessionFiles(Dictionary<string, string> files, Dictionary<string, Re4Version> versions, List<string> missing)
        {
            // Load SMD first so other map files attach to the intended map. Use the same loaders as File > Open.
            foreach (string type in EditorFileTypes.OrderBy(type => type == "SMD" ? 0 : 1))
            {
                if (!files.TryGetValue(type, out string path) || string.IsNullOrWhiteSpace(path)) continue;
                if ((type == "SLD" && !SldPreview.Unlocked) || (type == "ANM" && !SldPreview.SaveAllExclusionUnlocked)) continue;
                Action<FileStream, FileInfo> loader = null;
                if (versions != null && versions.TryGetValue(type, out var version) && version == Re4Version.Classic)
                {
                    if (type == "AEV") loader = FileManager.LoadFileAEV_Classic;
                    else if (type == "ITA") loader = FileManager.LoadFileITA_Classic;
                    else if (type == "ETS") loader = FileManager.LoadFileETS_Classic;
                }
                if (!File.Exists(path) || !OpenFile(path, type, loader)) missing.Add(path);
            }
            if (!files.ContainsKey("MDT")) OpenMdtOfRoom();
        }

        private void RememberViewportControls()
        {
            var settings = Globals.BackupConfigs?.ViewportControls;
            if (settings == null) return;
            settings["Fov"] = (int)Math.Round(fovTarget);
            settings["GizmoMode"] = (int)currentBlenderTool;
            settings["GizmoOrientation"] = orientationControl.OrientationComboBox.SelectedIndex;
            settings["GizmoAutoSize"] = orientationControl.AutoSizeCheckBox.Checked ? 1 : 0;
            cameraMove.RememberControls(settings);
            objectMove.RememberControls(settings);
        }

        private void RestoreViewportControls()
        {
            var settings = Globals.BackupConfigs?.ViewportControls;
            if (settings == null) return;
            cameraMove.RestoreControls(settings);
            objectMove.RestoreControls(settings);
            if (settings.TryGetValue("Fov", out int fov))
            {
                SetFovTarget(fov);
                cameraMove.SyncFovDisplay(fovTarget);
            }
            if (settings.TryGetValue("GizmoMode", out int mode) && Enum.IsDefined(typeof(BlenderTool), mode))
                SetBlenderTool((BlenderTool)mode);
            if (settings.TryGetValue("GizmoOrientation", out int orientation) &&
                orientation >= 0 && orientation < orientationControl.OrientationComboBox.Items.Count)
                orientationControl.OrientationComboBox.SelectedIndex = orientation;
            if (settings.TryGetValue("GizmoAutoSize", out int autoSize)) orientationControl.AutoSizeCheckBox.Checked = autoSize != 0;
        }
    }
}
