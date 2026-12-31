using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.Preset;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.JSON;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // Normal mode: several rooms open at once (the list above the tree) and entries that go from one to another.
    public partial class MainForm
    {
        #region changing the room

        private sealed class WaitingBanks
        {
            public RoomBank[] All;
            public RoomBank Active, Ordinary;
        }

        /// <summary>Before another map becomes the active one: nothing may still point at the entries of this one.</summary>
        private void LeaveMap()
        {
            if (glResourcesLoaded) glControl.MakeCurrent();
            EndGizmoDrag();
            LeaveCamView();
            if (MoveObj.MoveWithCameraActive) MoveObj.EndMoveWithCamera();
            TreeViewUpdateSelecteds();
            SubSelection.Clear();
            if (Globals.EditMapMode) return;
            WriteRecoverySnapshot(force: true);
            OpenMap map = OpenMaps.Active;
            map.Camera = CameraPose();
            map.Banks = roomBanks.Count == 0 ? null : new WaitingBanks { All = roomBanks.Values.ToArray(), Active = activeRoomBank, Ordinary = ordinaryRoomFiles };
            ResetRoomBanks();
        }

        /// <summary>After a map became the active one.</summary>
        private void EnterMap()
        {
            OpenMap map = OpenMaps.Active;
            var banks = map.Banks as WaitingBanks;
            map.Banks = null;
            if (banks != null)
            {
                foreach (RoomBank bank in banks.All) roomBanks.Add(bank.Number, bank);
                ordinaryRoomFiles = banks.Ordinary;
                ActivateRoomBank(banks.Active);
            }
            if (!Globals.EditMapMode)
            {
                RestoreSessionCamera(map.Camera as EditorCameraPose);
                ShowRoomLabel();
            }
            InvalidateLinkedEntries();
            RefreshLinkedEntries();
            RefreshFileEditMarkers();
            AnmPlayer.Restart();
            ShowMaps();
            glControl.Invalidate();
        }

        private void ShowRoomLabel()
        {
            SelectRoom_onLoadButtonClick(DataBase.SelectedRoom == null ? (object)string.Empty : DataBase.SelectedRoom.GetRoomInfo, EventArgs.Empty);
        }

        private EditorCameraPose CameraPose()
        {
            return new EditorCameraPose
            {
                X = camera.Position.X, Y = camera.Position.Y, Z = camera.Position.Z,
                Yaw = camera.YawDegrees, Pitch = camera.PitchDegrees, FieldOfView = fovTarget,
            };
        }

        /// <summary>The room, or the first file when only files were opened.</summary>
        private string NameOfRoom()
        {
            if (DataBase.SelectedRoom != null) return DataBase.SelectedRoom.GetRoomInfo.RoomKey;
            if (activeRoomBank != null) return activeRoomBank.Room;
            string path = EditorFileTypes.Select(ActiveFilePath).FirstOrDefault(p => !string.IsNullOrEmpty(p));
            if (path != null) return Path.GetFileName(path);
            return Lang.GetText(eLang.MapNameEmpty);
        }

        private bool HasUnsavedFiles() { return UndoManager.UnsavedGroups().Any() || BankRecoveryRevision().Length != 0; }

        private static bool IsEmptyMap() { return DataBase.SelectedRoom == null && UndoManager.FileTreeRoots().All(root => UndoManager.FileOf(root.Group) == null); }

        private void AddEmptyMap()
        {
            treeViewObjs.BeginUpdate();
            try
            {
                LeaveMap();
                OpenMaps.Add();
                EnterMap();
            }
            finally { treeViewObjs.EndUpdate(); }
        }

        /// <summary>"+": Select Room for a map of its own. The new map is closed again when no room was chosen.</summary>
        private bool OpenAnotherRoom()
        {
            OpenMap back = OpenMaps.Active;
            bool added = !IsEmptyMap();
            if (added) AddEmptyMap();
            toolStripMenuItemSelectRoom_Click(this, EventArgs.Empty);
            if (added && IsEmptyMap())
            {
                RemoveCurrentRecovery();
                OpenMaps.CloseActive(back);
                EnterMap();
                return false;
            }
            ShowMaps();
            return !IsEmptyMap();
        }

        #endregion

        #region one file in two maps

        /// <summary>The waiting map that has this file open, null when there is none.</summary>
        private static OpenMap MapThatHas(string type, string path)
        {
            FileEnemyEslGroup esl;
            return MapThatHas(type, path, out esl);
        }

        private static OpenMap MapThatHas(string type, string path, out FileEnemyEslGroup esl)
        {
            esl = null;
            if (string.IsNullOrEmpty(path)) return null;
            string full = Path.GetFullPath(path);
            Func<string, bool> same = p => !string.IsNullOrEmpty(p) && string.Equals(Path.GetFullPath(p), full, StringComparison.OrdinalIgnoreCase);
            foreach (OpenMap map in OpenMaps.Others)
            {
                if (same(map.StoredPath(SessionPathField(type))))
                {
                    esl = map.StoredFile(type) as FileEnemyEslGroup;
                    return map;
                }
                var banks = map.Banks as WaitingBanks;
                if (banks == null || !RoomBank.FileTypes.Contains(type)) continue;
                RoomBank bank = banks.All.FirstOrDefault(b => same(b.PathOf(type)));
                if (bank == null) continue;
                esl = bank.FileOf(type) as FileEnemyEslGroup;
                return map;
            }
            return null;
        }

        /// <summary>The rooms of a chapter have one ESL. Two copies of it would write over each other, so both maps use the same one. False when no other map has it.</summary>
        private static bool ShareEsl(string path)
        {
            FileEnemyEslGroup esl;
            if (MapThatHas("ESL", path, out esl) == null || esl == null) return false;
            FileManager.ShowESL(esl);
            return true;
        }

        private EditorSession SessionOf(OpenMap map)
        {
            var session = new EditorSession
            {
                RoomKey = map.Room?.GetRoomInfo.RoomKey,
                RoomSource = map.Room?.ModelSource ?? RoomModelLoadSource.Xcar,
                ViewportCamera = map.Camera as EditorCameraPose
            };
            foreach (string type in EditorFileTypes)
            {
                string path = map.StoredPath(SessionPathField(type));
                if (!string.IsNullOrWhiteSpace(path)) session.RoomFiles[type] = path;
            }
            if (map.StoredFile("ETS") is FileEtcModelEtsGroup ets) session.FileVersions["ETS"] = ets.GetRe4Version;
            if (map.StoredFile("ITA") is FileSpecialGroup ita) session.FileVersions["ITA"] = ita.GetRe4Version;
            if (map.StoredFile("AEV") is FileSpecialGroup aev) session.FileVersions["AEV"] = aev.GetRe4Version;
            if (map.Banks is WaitingBanks banks && banks.Active != null)
            {
                session.SideLoadingFiles = BankPaths(banks.All).ToList();
                session.SideLoadingBank = banks.Active.Number;
                session.NumberedType04Adapter = numberedAdapterMenu.Checked;
            }
            return session;
        }

        #endregion

        #region entries to another room

        private ToolStripMenuItem treeCopyToRoom, treeMoveToRoom;

        private void InitRoomTreeMenu()
        {
            treeCopyToRoom = new ToolStripMenuItem();
            treeMoveToRoom = new ToolStripMenuItem();
            // after Copy, Paste, Duplicate
            treeMenu.Items.Insert(3, treeCopyToRoom);
            treeMenu.Items.Insert(4, treeMoveToRoom);
        }

        private void UpdateRoomTreeMenu()
        {
            bool visible = !Globals.EditMapMode && EntriesToSend().Count != 0;
            foreach (ToolStripMenuItem menu in new[] { treeCopyToRoom, treeMoveToRoom })
            {
                bool move = menu == treeMoveToRoom;
                menu.Available = visible;
                menu.Text = Lang.GetText(move ? eLang.MapMoveTo : eLang.MapCopyTo);
                menu.DropDownItems.Clear();
                foreach (OpenMap map in OpenMaps.Others) menu.DropDownItems.Add(map.Name, null, (s, e) => SendEntries(map, move));
                if (menu.DropDownItems.Count != 0) menu.DropDownItems.Add(new ToolStripSeparator());
                menu.DropDownItems.Add(Lang.GetText(eLang.MapOpenAnother), null, (s, e) =>
                {
                    List<Object3D> entries = EntriesToSend();
                    OpenMap from = OpenMaps.Active;
                    if (!OpenAnotherRoom()) return;
                    OpenMap to = OpenMaps.Active;
                    GoToMap(from);
                    SendEntries(to, move, entries);
                });
            }
        }

        /// <summary>The selected entries that can go into another file; the rows below an entry stand for the entry they show.</summary>
        private List<Object3D> EntriesToSend()
        {
            return PresetService.FilterSupported(treeViewObjs.SelectedNodes.Values.Select(n => n is LinkedEntryRow row && !row.LockPart ? row.Target : n).Distinct())
                .Where(o => o.Group != GroupType.SLD).ToList();
        }

        /// <summary>
        /// Copies or moves entries into another open room, at the same coordinates, and goes there. They become the last ones of
        /// their files and get the next index; the links between them stay.
        /// </summary>
        private void SendEntries(OpenMap to, bool move, List<Object3D> entries = null)
        {
            entries = entries ?? EntriesToSend();
            if (entries.Count == 0 || to == OpenMaps.Active) return;
            OpenMap from = OpenMaps.Active;
            PresetEntry preset;
            EffTransfer effects = null;
            using (new WaitCursor())
            {
                List<Object3D> all = EffTransfer.WithStartedGroups(entries);
                preset = PresetService.CreateFromObjects(all);
                if (preset.Objects.Any(o => o.GetGroupType() == GroupType.EFF_EffectEntry)) effects = new EffTransfer(preset);
            }

            GoToMap(to);
            List<string> closed = preset.GetGroupTypes().Where(t => !PresetService.IsLoaded(t)).Select(PresetService.ShortName).Distinct().ToList();
            if (closed.Count != 0)
            {
                GoToMap(from);
                MapMessage(Lang.T("Open this file in {0} first: {1}", to.Name, string.Join(", ", closed)), MessageBoxIcon.Information);
                return;
            }

            PresetResult result;
            try
            {
                if (effects != null && !BringRoomPictures(effects)) { GoToMap(from); return; }
                using (new WaitCursor())
                using (UndoManager.Track(preset.GetGroupTypes(), Lang.T("Copied {0} entries to {1}", entries.Count, to.Name)))
                {
                    effects?.Bring();
                    PresetService.AfterTheLast = true;
                    try { result = PresetService.Add(preset, null); }
                    finally { PresetService.AfterTheLast = false; }
                    if (effects != null && result.Problems.Count == 0) effects.Finish(result.Objects);
                    if (DataBase.SelectedRoom != null)
                        foreach (Object3D enemy in result.Objects.Where(o => o.Group == GroupType.ESL)) DataBase.NodeESL.PropertyMethods.SetRoomID(enemy.ObjLineRef, (ushort)DataBase.SelectedRoom.GetRoomInfo.RoomId);
                }
            }
            catch (Exception ex)
            {
                Program.LogError(ex, "Send entries to another map");
                GoToMap(from);
                MapMessage(ex.Message, MessageBoxIcon.Error);
                return;
            }

            if (move && result.Problems.Count == 0)
            {
                GoToMap(from);
                RemoveSentEntries(entries, to);
                GoToMap(to);
            }
            ShowSentEntries(result.Objects);
            ShowEditStatus(Lang.T(move ? "Moved {0} entries to {1}" : "Copied {0} entries to {1}", entries.Count, to.Name));
            if (result.Problems.Count != 0)
            {
                string text = string.Join(Environment.NewLine, result.Problems.Distinct());
                if (move) text = Lang.T("Some entries could not be copied. Nothing was removed from {0}.", from.Name) + Environment.NewLine + Environment.NewLine + text;
                MapMessage(text, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Offers to put the images of effects into the texture pack of this room. False = cancelled.</summary>
        private bool BringRoomPictures(EffTransfer effects)
        {
            if (DataBase.SelectedRoom == null) return true;
            uint pack = TexturePack.RoomPrefix | (uint)(DataBase.SelectedRoom.GetRoomInfo.RoomId & 0xFFFF);
            int count = effects.CountRoomPictures(pack);
            string path = count == 0 ? null : EffTransfer.WritablePack(pack);
            if (path == null) return true;
            DialogResult answer = MessageBox.Show(Lang.T("{0} images of these effects are in the texture pack of the other room.\n\nYes = add them to {1} now (the first time a .bak copy of the pack is made)\nNo = keep using the other pack, the game may not show these images in this room\nCancel = do nothing",
                count, Path.GetFileName(path)), Lang.GetText(eLang.MapCopyTo), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.No) return true;
            if (answer != DialogResult.Yes) return false;
            using (new WaitCursor()) effects.CopyRoomPictures(path);
            return true;
        }

        private void RemoveSentEntries(List<Object3D> entries, OpenMap to)
        {
            // an Effect Group takes its entries along
            var gone = new List<Object3D>(entries);
            foreach (Object3D group in entries.Where(o => o.Group == GroupType.EFF_Table7_Effect_0 || o.Group == GroupType.EFF_Table8_Effect_1))
            {
                if (!DataBase.FileEFF.TryGetEffectGroup(group, out EffectEntryTableID table, out ushort order)) continue;
                gone.AddRange(DataBase.NodeEFF_EffectEntry.Nodes.Cast<Object3D>().Where(o =>
                {
                    var entry = DataBase.FileEFF._TableEffectEntry.EffectEntry[o.ObjLineRef];
                    return entry.TableID == table && entry.GroupOrderID == order;
                }));
            }
            treeViewObjs.BeginUpdate();
            try
            {
                using (UndoManager.Track(gone.Select(o => o.Group), Lang.T("Moved {0} entries to {1}", entries.Count, to.Name)))
                {
                    treeViewObjs.SelectedNodes = gone.Distinct().ToDictionary(o => o.GetHashCode(), o => (TreeNode)o);
                    DeleteSelectedEntries();
                }
                treeViewObjs.SelectedNodes = null;
                RefreshLinkedEntries();
            }
            finally { treeViewObjs.EndUpdate(); }
        }

        private void ShowSentEntries(List<Object3D> added)
        {
            InvalidateLinkedEntries();
            RefreshLinkedEntries();
            var selection = new Dictionary<int, TreeNode>();
            foreach (Object3D entry in added.Where(o => o.TreeView == treeViewObjs))
            {
                TreeNode row = EffectEntryTreeRow(entry);
                selection[row.GetHashCode()] = row;
            }
            treeViewObjs.SelectedNodes = selection;
            selection.Values.LastOrDefault()?.EnsureVisible();
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        private sealed class WaitCursor : IDisposable
        {
            public WaitCursor() { Cursor.Current = Cursors.WaitCursor; }
            public void Dispose() { Cursor.Current = Cursors.Default; }
        }

        #endregion
    }
}
