using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.JSON;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private readonly SortedDictionary<byte, RoomBank> roomBanks = new SortedDictionary<byte, RoomBank>();
        private RoomBank activeRoomBank;
        private RoomBank ordinaryRoomFiles;
        private ToolStripMenuItem sideLoadingBanksMenu;
        private ToolStripMenuItem numberedAdapterMenu;
        private TreeNode bankDirectory;

        private void InitSideLoadingBanks(ToolStripMenuItem roomMenu)
        {
            sideLoadingBanksMenu = new ToolStripMenuItem(Lang.T("SideLoading Banks"));
            numberedAdapterMenu = new ToolStripMenuItem(Lang.T("Numbered Type 04 adapter installed")) { CheckOnClick = true };
            numberedAdapterMenu.ToolTipText = Lang.T("Room Check uses the SideLoading v2.1-R rules and this setting for numbered enemy triggers.");
            sideLoadingBanksMenu.DropDownOpening += (sender, args) =>
            {
                sideLoadingBanksMenu.DropDownItems.Clear();
                sideLoadingBanksMenu.DropDownItems.Add(numberedAdapterMenu);
                sideLoadingBanksMenu.DropDownItems.Add(new ToolStripSeparator());
                if (roomBanks.Count == 0)
                    sideLoadingBanksMenu.DropDownItems.Add(new ToolStripMenuItem(Lang.T("Load a Player7z room to discover banks")) { Enabled = false });
                foreach (var bank in roomBanks.Values)
                {
                    string files = string.Join(", ", RoomBank.FileTypes.Where(type => bank.FileOf(type) != null));
                    var item = new ToolStripMenuItem($"{bank.Caption}  {files}") { Checked = bank == activeRoomBank };
                    item.Click += (s, e) => ActivateRoomBank(bank);
                    sideLoadingBanksMenu.DropDownItems.Add(item);
                }
            };
            roomMenu.DropDownItems.Add(sideLoadingBanksMenu);
            bankDirectory = new TreeNode(Lang.T("SideLoading Banks"));
            treeViewObjs.NodeMouseDoubleClick += (sender, args) =>
            {
                if (args.Node.Tag is RoomBank bank && args.Node.Parent == bankDirectory) ActivateRoomBank(bank);
            };
            UndoManager.ActivateFilesHook = ActivateUndoBank;
            ProjectManager.SideLoadingActive = () => activeRoomBank != null;
            ProjectManager.WriteSideLoadingBanks = WriteRoomBanks;
            ProjectManager.ReadSideLoadingBanks = ReadRoomBanks;
        }

        private bool ActivateUndoBank(IEnumerable<object> files)
        {
            var bank = roomBanks.Values.FirstOrDefault(candidate => files.Any(candidate.Owns));
            if (bank == null) return false;
            ActivateRoomBank(bank);
            return true;
        }

        private void ActivateRoomBank(RoomBank bank)
        {
            if (bank == activeRoomBank) return;
            EndGizmoDrag();
            if (MoveObj.MoveWithCameraActive) MoveObj.EndMoveWithCamera();
            treeViewObjs.SelectedNodes = null;
            var old = activeRoomBank ?? ordinaryRoomFiles;
            old.Capture();
            var next = bank ?? ordinaryRoomFiles;
            treeViewObjs.BeginUpdate();
            try
            {
                var oldRoots = old.Roots;
                var newRoots = next.Roots;
                for (int i = 0; i < oldRoots.Length; i++)
                {
                    TreeNode previous = oldRoots[i];
                    int index = previous.Index;
                    previous.Remove();
                    treeViewObjs.Nodes.Insert(index, newRoots[i]);
                }
                next.Bind();
                activeRoomBank = bank;
                UpdateBankDirectory();
                foreach (var root in newRoots)
                    if (root.Nodes.Count != 0) root.Expand();

                foreach (int key in DataBase.HiddenNodes.Where(pair => oldRoots.Contains(pair.Value.Parent)).Select(pair => pair.Key).ToArray())
                    DataBase.HiddenNodes.Remove(key);
                statusFileRoots = UndoManager.FileTreeRoots().ToArray();
                InvalidateLinkedEntries();
                RefreshLinkedEntries();
                AnmPlayer.Restart();
                glControl.Invalidate();
            }
            finally { treeViewObjs.EndUpdate(); }
        }

        private bool ConfirmCloseRoomBanks()
        {
            if (BankRecoveryRevision().Length == 0) return true;
            return MessageBox.Show(Lang.T("The open SideLoading banks have unsaved edits. Close them and load the new room or project?"),
                Lang.T("SideLoading Banks"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        private void ResetRoomBanks()
        {
            if (activeRoomBank != null) ActivateRoomBank(null);
            roomBanks.Clear();
            UpdateBankDirectory();
            ordinaryRoomFiles = null;
        }

        private void UpdateBankDirectory()
        {
            if (activeRoomBank == null)
            {
                bankDirectory.Remove();
                return;
            }
            if (bankDirectory.TreeView == null) treeViewObjs.Nodes.Add(bankDirectory);
            if (bankDirectory.Nodes.Count != roomBanks.Count)
            {
                bankDirectory.Nodes.Clear();
                foreach (var bank in roomBanks.Values)
                    bankDirectory.Nodes.Add(new TreeNode(bank.Caption) { Tag = bank });
            }
            foreach (TreeNode row in bankDirectory.Nodes)
            {
                var bank = (RoomBank)row.Tag;
                string types = string.Join(", ", RoomBank.FileTypes.Where(type => bank.FileOf(type) != null));
                row.Text = bank == activeRoomBank ? $"{bank.Caption}  {types}  ({Lang.T("Active")})" : $"{bank.Caption}  {types}";
            }
        }

        private void LoadSideLoadingBanks(string room, IEnumerable<(byte Bank, string Type, string Path)> paths, List<string> failures)
        {
            ordinaryRoomFiles = RoomBank.CaptureCurrent();
            foreach (var slot in paths.GroupBy(path => path.Bank))
            {
                var bank = new RoomBank(room, slot.Key);
                bank.Bind();
                try
                {
                    foreach (var member in slot)
                    {
                        try
                        {
                            OpenMap other = MapThatHas(member.Type, member.Path);
                            if (other != null)
                            {
                                if (member.Type != "ESL") throw new IOException(Lang.T("{0} is already open in {1}.", Path.GetFileName(member.Path), other.Name));
                                ShareEsl(member.Path);
                                Globals.FilePathESL = member.Path;
                                bank.Capture();
                                continue;
                            }
                            Re4LfsConverter.Read(member.Path, (stream, info) =>
                            {
                                ValidateBankPayload(stream, member.Type, bank.Number);
                                bank.LoadMember(member.Type, member.Path, stream, info);
                            });
                        }
                        catch (Exception ex)
                        {
                            Program.LogError(ex, "Open SideLoading bank " + member.Path);
                            failures.Add($"{member.Type} {slot.Key:X2}: {ex.Message}");
                        }
                    }
                    if (bank.HasFiles) roomBanks.Add(bank.Number, bank);
                }
                finally { ordinaryRoomFiles.Bind(); }
            }
            if (roomBanks.Count != 0) ActivateRoomBank(roomBanks.Values.First());
        }

        private static void ValidateBankPayload(FileStream stream, string type, byte bank)
        {
            if (type == "ESL") return;
            using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                byte[] header = reader.ReadBytes(16);
                if (header.Length < 16 || stream.Length < 16 + BitConverter.ToUInt16(header, 6) * 156L)
                    throw new InvalidDataException(Lang.T("The file is missing part of its declared records."));
                if (bank != 0 && stream.Length > 16 + 256 * 156 + 31)
                    throw new InvalidDataException(Lang.T("The file exceeds the numbered-bank size limit."));
            }
            stream.Position = 0;
        }

        private void SaveInactiveBanks(bool respectSelection)
        {
            if (activeRoomBank == null) return;
            activeRoomBank.Capture();
            try
            {
                foreach (var bank in roomBanks.Values.Where(bank => bank != activeRoomBank))
                {
                    bank.Bind();
                    foreach (string type in RoomBank.FileTypes)
                    {
                        var menu = type == "AEV" ? toolStripMenuItemSaveAEV : type == "ITA" ? toolStripMenuItemSaveITA : toolStripMenuItemSaveESL;
                        var group = (GroupType)Enum.Parse(typeof(GroupType), type);
                        if (!IncludesSave(menu, respectSelection) || !UndoManager.IsUnsaved(group)) continue;
                        string path = bank.PathOf(type);
                        try
                        {
                            if (string.IsNullOrEmpty(path)) throw new IOException(Lang.T("Activate this bank and use Save As."));
                            Re4LfsConverter.Write(path, RoomBank.Writer(type));
                            UndoManager.MarkSaved(group);
                            savedRoomFileTypes.Add($"{type} {bank.Number:X2}");
                        }
                        catch (Exception ex)
                        {
                            Program.LogError(ex, $"Save {bank.Caption} {type}");
                            unsavedFiles++;
                        }
                    }
                }
            }
            finally { activeRoomBank.Bind(); }
        }

        private List<RoomToolRow> ReadOtherRoomBanks(RoomToolMode mode)
        {
            var rows = new List<RoomToolRow>();
            if (activeRoomBank == null) return rows;
            activeRoomBank.Capture();
            try
            {
                foreach (var bank in roomBanks.Values.Where(bank => bank != activeRoomBank))
                {
                    bank.Bind();
                    if (mode == RoomToolMode.Search) rows.AddRange(ReadRoomSearch(bank.Roots));
                    else if (mode == RoomToolMode.Review)
                        rows.AddRange(ReviewRoomChanges().Where(row => row.Node == null || bank.Roots.Contains(row.Node.Parent)));
                    else
                    {
                        RefreshLinkedEntries();
                        rows.AddRange(CheckRoomReferences().Where(row => row.Node != null && bank.Roots.Contains(row.Node.Parent)));
                        rows.AddRange(BankWarnings(bank));
                    }
                }
            }
            finally
            {
                activeRoomBank.Bind();
                InvalidateLinkedEntries();
                RefreshLinkedEntries();
            }
            return rows;
        }

        private IEnumerable<RoomToolRow> BankWarnings(RoomBank bank) =>
            bank.Validate(numberedAdapterMenu.Checked).Select(message => new RoomToolRow { Entry = bank.Caption, Detail = message });

        private IEnumerable<RoomBankSession> CaptureRoomBankPaths()
        {
            activeRoomBank?.Capture();
            return BankPaths(roomBanks.Values);
        }

        private static IEnumerable<RoomBankSession> BankPaths(IEnumerable<RoomBank> banks)
        {
            foreach (var bank in banks)
                foreach (string type in RoomBank.FileTypes)
                    if (bank.FileOf(type) != null && !string.IsNullOrEmpty(bank.PathOf(type)))
                        yield return new RoomBankSession { Room = bank.Room, Bank = bank.Number, FileType = type, Path = bank.PathOf(type) };
        }

        private string BankRecoveryRevision()
        {
            activeRoomBank?.Capture();
            var dirty = from bank in roomBanks.Values
                        from type in RoomBank.FileTypes
                        let revision = UndoManager.UnsavedRevision(bank.FileOf(type))
                        where revision != 0
                        select $"{bank.Caption}/{type}:{revision}";
            return string.Join(";", dirty);
        }

        private void WriteRoomBanks(BinaryWriter writer)
        {
            activeRoomBank.Capture();
            writer.Write(activeRoomBank.Room);
            writer.Write(activeRoomBank.Number);
            writer.Write(numberedAdapterMenu.Checked);
            writer.Write(roomBanks.Count);
            try
            {
                foreach (var bank in roomBanks.Values)
                {
                    bank.Bind();
                    writer.Write(bank.Number);
                    foreach (string type in RoomBank.FileTypes)
                    {
                        bool loaded = bank.FileOf(type) != null;
                        writer.Write(loaded);
                        if (!loaded) continue;
                        writer.Write(bank.PathOf(type) ?? "");
                        writer.Write(UndoManager.IsUnsaved((GroupType)Enum.Parse(typeof(GroupType), type)));
                        var stream = (FileStream)writer.BaseStream;
                        long start = stream.Position;
                        writer.Write(0);
                        RoomBank.Writer(type)(stream);
                        long end = stream.Position;
                        stream.Position = start;
                        writer.Write(checked((int)(end - start - sizeof(int))));
                        stream.Position = end;
                    }
                }
            }
            finally { activeRoomBank.Bind(); }
        }

        private void ReadRoomBanks(BinaryReader reader, long blockEnd, bool recovered)
        {
            string room = reader.ReadString();
            if (!IsRoomKey(room)) throw new InvalidDataException(Lang.T("Invalid SideLoading room identity."));
            byte selected = reader.ReadByte();
            bool adapter = reader.ReadBoolean();
            int count = reader.ReadInt32();
            if (count < 1 || count > 256) throw new InvalidDataException(Lang.T("Invalid SideLoading bank count."));
            var old = RoomBank.CaptureCurrent();
            var opened = new SortedDictionary<byte, RoomBank>();
            try
            {
                for (int i = 0; i < count; i++)
                {
                    byte number = reader.ReadByte();
                    var bank = new RoomBank(room, number);
                    bank.Bind();
                    foreach (string type in RoomBank.FileTypes)
                    {
                        if (!reader.ReadBoolean()) continue;
                        string path = reader.ReadString();
                        bool dirty = reader.ReadBoolean();
                        int length = reader.ReadInt32();
                        if (length <= 0 || length > 16 * 1024 * 1024 || length > blockEnd - reader.BaseStream.Position)
                            throw new InvalidDataException(Lang.T("Invalid SideLoading bank payload size."));
                        byte[] payload = reader.ReadBytes(length);
                        string temp = Path.Combine(Path.GetTempPath(), "QuadBank-" + Guid.NewGuid().ToString("N"));
                        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.DeleteOnClose))
                        {
                            stream.Write(payload, 0, payload.Length);
                            stream.Flush();
                            stream.Position = 0;
                            ValidateBankPayload(stream, type, number);
                            bank.LoadMember(type, string.IsNullOrEmpty(path) ? null : path, stream, new FileInfo(temp));
                        }
                        if (dirty) UndoManager.MarkRecovered((GroupType)Enum.Parse(typeof(GroupType), type));
                    }
                    if (bank.HasFiles) opened.Add(number, bank);
                }
            }
            finally { old.Bind(); }

            if (reader.BaseStream.Position != blockEnd || opened.Count == 0)
                throw new InvalidDataException(Lang.T("Incomplete SideLoading workspace."));
            ResetRoomBanks();
            ordinaryRoomFiles = RoomBank.CaptureCurrent();
            foreach (var pair in opened) roomBanks.Add(pair.Key, pair.Value);
            numberedAdapterMenu.Checked = adapter;
            ActivateRoomBank(roomBanks.TryGetValue(selected, out var saved) ? saved : roomBanks.Values.First());
        }

        private void RevealBankForNode(Object3D node)
        {
            if (node == null || node.TreeView == treeViewObjs) return;
            var bank = roomBanks.Values.FirstOrDefault(candidate => candidate.Roots.Contains(node.Parent));
            if (bank != null) ActivateRoomBank(bank);
        }
    }
}
