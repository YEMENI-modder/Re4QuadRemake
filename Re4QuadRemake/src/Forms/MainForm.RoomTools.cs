using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private RoomToolsDialog roomTools;
        private Object3D previewEvent;

        private void InitRoomTools()
        {
            var check = new ToolStripMenuItem(Lang.T("Room Check"), null, (s, e) => ShowRoomTools(RoomToolMode.Check));
            var search = new ToolStripMenuItem(Lang.T("Search Room"), null, (s, e) => ShowRoomTools(RoomToolMode.Search))
                { ShortcutKeyDisplayString = "Ctrl+F" };
            var review = new ToolStripMenuItem(Lang.T("Review Unsaved Changes"), null, (s, e) => ShowRoomTools(RoomToolMode.Review));
            var preview = new ToolStripMenuItem(Lang.T("Preview Selected Event or Effect"), null, (s, e) => ShowRoomTools(RoomToolMode.Preview));
            var recover = new ToolStripMenuItem(Lang.T("Recover Unsaved Files"), null, (s, e) => OfferRoomRecovery(true));
            var roomMenu = new ToolStripMenuItem(Lang.T("Room Tools"));
            roomMenu.DropDownItems.AddRange(new ToolStripItem[] { search, check, review, preview, recover });
            InitSideLoadingBanks(roomMenu);
            // Misc: Undo, Redo, line, Room Tools, the rest
            toolStripMenuItemMisc.DropDownItems.Insert(toolStripMenuItemMisc.DropDownItems.IndexOf(redoEdit) + 2, roomMenu);
        }

        private void ShowRoomTools(RoomToolMode mode)
        {
            if (mode == RoomToolMode.Preview)
                previewEvent = DataBase.SelectedNodes.Values.OfType<Object3D>().LastOrDefault(node => node.Group == GroupType.AEV ||
                    node.Group == GroupType.EAR || node.Group == GroupType.EFF_Table7_Effect_0 || node.Group == GroupType.EFF_Table8_Effect_1);
            if (roomTools == null || roomTools.IsDisposed)
                roomTools = new RoomToolsDialog(ReadRoomTools, node => NavigateToLinkedEntry(node));
            roomTools.ShowMode(mode);
            if (!roomTools.Visible) roomTools.Show(this);
            roomTools.Activate();
            if (mode == RoomToolMode.Search) roomTools.ShowMode(mode);
        }

        private List<RoomToolRow> ReadRoomTools(RoomToolMode mode)
        {
            RefreshLinkedEntries();
            if (mode == RoomToolMode.Preview) return PreviewRoomEvent();
            var rows = mode == RoomToolMode.Check ? CheckRoomReferences() :
                mode == RoomToolMode.Review ? ReviewRoomChanges() : ReadRoomSearch(treeViewObjs.Nodes.Cast<TreeNode>());
            if (mode == RoomToolMode.Check && activeRoomBank != null) rows.AddRange(BankWarnings(activeRoomBank));
            rows.AddRange(ReadOtherRoomBanks(mode));
            return rows;
        }

        private List<RoomToolRow> ReadRoomSearch(IEnumerable<TreeNode> roots)
        {
            return roots.SelectMany(Objects).Where(node => node.Group != GroupType.EXTRAS || node.TreeView == treeViewObjs).Select(node =>
            {
                string type = RoomFileName(node.Group);
                int logicalId = node.ObjLineRef;
                if (node.Group == GroupType.AEV) logicalId = DataBase.FileAEV.Methods.ReturnSpecialIndex(node.ObjLineRef);
                else if (node.Group == GroupType.ITA) logicalId = DataBase.FileITA.Methods.ReturnSpecialIndex(node.ObjLineRef);
                else if (node.Group == GroupType.ETS) logicalId = DataBase.NodeETS.PropertyMethods.ReturnETS_ID(node.ObjLineRef);
                string bank = node.Group == GroupType.AEV ? Lang.T("Bank {0:X2}", NumberedRoomBank(Globals.FilePathAEV, false)) :
                    node.Group == GroupType.ITA ? Lang.T("Bank {0:X2}", NumberedRoomBank(Globals.FilePathITA, false)) :
                    node.Group == GroupType.ESL ? Lang.T("Bank {0:X2}", NumberedRoomBank(Globals.FilePathESL, true)) : "";
                string room = node.Parent is TreeNodeGroup group && (group.Group == GroupType.AEV || group.Group == GroupType.ITA ||
                    group.Group == GroupType.ESL) ? RoomPathKey(ActiveFilePath(type), type == "ESL") : null;
                return new RoomToolRow { Node = node, Entry = $"{type} {logicalId:X2}  {room} {bank}".TrimEnd(), Detail = node.AltText,
                    Keywords = $"{logicalId} 0x{logicalId:X2} {node.ObjLineRef:X2}" };
            }).ToList();
        }

        private static bool HasLink(Object3D node, string role) =>
            node.Nodes.OfType<LinkedEntryRow>().Any(link => link.Role.StartsWith(role, StringComparison.Ordinal));

        private List<RoomToolRow> CheckRoomReferences()
        {
            var problems = new List<RoomToolRow>();
            void Warn(Object3D node, string reason) =>
                problems.Add(new RoomToolRow { Node = node, Entry = $"{node.Group}  {node.AltText}", Detail = reason });

            var aev = Objects(DataBase.NodeAEV).ToArray();
            var ita = Objects(DataBase.NodeITA).ToArray();
            var events = aev.Concat(ita).ToArray();
            foreach (var duplicate in events.GroupBy(node => (node.Group, Index: node.Group == GroupType.AEV
                ? DataBase.FileAEV.Methods.ReturnSpecialIndex(node.ObjLineRef) : DataBase.FileITA.Methods.ReturnSpecialIndex(node.ObjLineRef)))
                .Where(group => group.Count() > 1))
                foreach (var node in duplicate)
                    Warn(node, Lang.T("Index {0:X2} is used by {1} rows in this bank.", duplicate.Key.Index, duplicate.Count()));

            foreach (var node in events)
            {
                bool isAev = node.Group == GroupType.AEV;
                var file = isAev ? DataBase.FileAEV : DataBase.FileITA;
                ushort id = node.ObjLineRef;
                byte[] line = file.Lines[id];
                var parent = file.Methods.GetRefInteractionType(id);
                byte target = file.Methods.ReturnRefInteractionIndex(id);
                if (parent == RefInteractionType.EtcModel && !HasLink(node, "ETS"))
                    Warn(node, DataBase.FileETS == null ? Lang.T("Open the ETS file to verify parent {0:X2}.", target) :
                        Lang.T("ETS parent {0:X2} is missing.", target));
                if (parent == RefInteractionType.Enemy && !HasLink(node, "ESL") && !HasLink(node, "ITA enemy condition") &&
                    !(isAev && RemoteEnemy(line, DataBase.SelectedRoom?.GetRoomInfo.RoomId)))
                    Warn(node, Lang.T("Enemy reference {0:X2} is unresolved in the loaded bank.", target));

                if (line.Length != 156) continue;
                if (isAev && line[0x35] == 4 && !HasLink(node, "ESL spawn"))
                    Warn(node, DataBase.FileESL == null ? Lang.T("Open the matching ESL bank to check Type 04 HK {0:X2}.", line[0x5E]) :
                        Lang.T("Type 04 HH {0:X2}{1:X2} / HK {2:X2}{3:X2} has no eligible ESL spawn in the loaded bank.", line[0x5C], line[0x5D], line[0x5E], line[0x5F]));
                if (isAev && BadLock.IsLock(line) && !HasLink(node, "ETS"))
                    Warn(node, Lang.T("The lock's ETS door could not be resolved."));
                if (isAev && line[0x35] == 0x0D && MarkerIs(line, "ETS1") && !HasLink(node, "ETS"))
                    Warn(node, Lang.T("The ETS control event has no loaded target ETS."));
                if (isAev && (MarkerIs(line, "CAM1") || MarkerIs(line, "ANM6")) &&
                    BitConverter.ToUInt16(line, 0x60) != ushort.MaxValue && !HasLink(node, "CAM"))
                    Warn(node, Lang.T("Camera {0:X2} is missing from the loaded CAM.", BitConverter.ToUInt16(line, 0x60)));
                if (isAev && MarkerIs(line, "ANM6") && BitConverter.ToUInt16(line, 0x64) != ushort.MaxValue &&
                    !HasLink(node, "ITA reveal/hide"))
                    Warn(node, Lang.T("ITA reveal/hide Index {0:X2} is unresolved.", BitConverter.ToUInt16(line, 0x64)));
                if (!isAev && ((line[0x59] == 0xEE && !HasLink(node, "AEV pickup")) ||
                    (line[0x59] == 0xEA && !HasLink(node, "AEV spawner"))))
                    Warn(node, Lang.T("ITA link {0:X2}{1:X2} has no matching loaded AEV.", line[0x58], line[0x59]));
            }

            var eff = DataBase.FileEFF;
            if (eff != null)
            {
                foreach (var node in Objects(DataBase.NodeEFF_EffectEntry))
                    if (eff._TableEffectEntry.EffectEntry.TryGetValue(node.ObjLineRef, out var entry) &&
                        (!eff._TableEffectGroups.TryGetValue(entry.TableID, out var groups) || !groups.GetExistGroupID(entry.GroupOrderID)))
                        Warn(node, Lang.T("The destination effect group header is missing."));
                if (DataBase.FileEAR != null)
                {
                    var areas = new HashSet<byte>(DataBase.FileEAR.Lines.Values.Where(line => line.Length > 2).Select(line => line[2]));
                    foreach (var node in Objects(DataBase.NodeEFF_Table2))
                    {
                        ushort link = eff._Table2.Methods2.ReturnEarLinkID(node.ObjLineRef);
                        if (link != ushort.MaxValue && (link > byte.MaxValue || !areas.Contains((byte)link)))
                            Warn(node, Lang.T("EAR area {0:X2} is missing.", link));
                    }
                }
            }
            return problems;
        }

        private static bool MarkerIs(byte[] line, string text)
        {
            for (int i = 0; i < text.Length; i++)
                if (line[0x8C + i] != text[i]) return false;
            return true;
        }

        private List<RoomToolRow> ReviewRoomChanges()
        {
            var results = new List<RoomToolRow>();
            foreach (GroupType group in UndoManager.UnsavedGroups())
            {
                string type = RoomFileName(group);
                var changes = RoomChangeReview.Changes(group, UndoManager.FileOf(group)).ToArray();
                if (changes.Length == 0) results.Add(new RoomToolRow { Entry = type, Detail = Lang.T("Unsaved file changes") });
                else foreach (var change in changes)
                    results.Add(new RoomToolRow { Node = change.Node, Entry = $"{type}  {change.Action}", Detail = change.Entry });
            }
            return results;
        }

        private RoomToolRow EffectPreviewRow(Object3D group)
        {
            return new RoomToolRow
            {
                Node = group, Entry = group.AltText,
                Detail = Lang.T("{0} entries. Play restarts the room's existing effect preview.", group.Nodes.OfType<LinkedEntryRow>().Count(row => row.Role == "EFF")),
                Preview = () =>
                {
                    if (group.TreeView != treeViewObjs || DataBase.FileEFF == null) return;
                    NavigateToLinkedEntry(group);
                    toolStripMenuItemEffPlayback.Checked = true;
                    Re4QuadExtremeEditor.src.Class.Re4Eff.EffPlayback.On = true;
                    glControl.Invalidate();
                }
            };
        }

        private List<RoomToolRow> PreviewRoomEvent()
        {
            var result = new List<RoomToolRow>();
            Object3D source = previewEvent;
            if (source?.TreeView == treeViewObjs && source.Group != GroupType.AEV)
            {
                if (source.Group == GroupType.EAR)
                    foreach (var group in source.Nodes.OfType<LinkedEntryRow>().Where(row => row.Role == "EFF group"))
                        result.Add(EffectPreviewRow(group.Target));
                else
                    result.Add(EffectPreviewRow(source));
                if (result.Count == 0)
                    result.Add(new RoomToolRow { Node = source, Entry = source.AltText, Detail = Lang.T("This EAR area has no linked effect groups in the loaded EFF.") });
                return result;
            }
            if (source?.TreeView != treeViewObjs || DataBase.FileAEV == null ||
                !DataBase.FileAEV.Lines.TryGetValue(source.ObjLineRef, out byte[] line))
            {
                result.Add(new RoomToolRow { Entry = Lang.T("Select an AEV"), Detail = Lang.T("Choose an event in the tree, then open Preview Selected AEV.") });
                return result;
            }

            var methods = DataBase.FileAEV.Methods;
            result.Add(new RoomToolRow { Node = source, Entry = Lang.T("Trigger"),
                Detail = Lang.T("AEV {0:X2} / Type {1:X2} / Activation {2:X2}", methods.ReturnSpecialIndex(source.ObjLineRef), methods.ReturnSpecialType(source.ObjLineRef), methods.ReturnActivationType(source.ObjLineRef)) });

            void AppendLinks(Object3D node)
            {
                foreach (var linked in node.Nodes.OfType<LinkedEntryRow>().Where(row => row.Role != "AEV completion master" && row.Role != "AEV follower"))
                {
                    Object3D target = linked.Target;
                    var row = new RoomToolRow { Node = target, Entry = Lang.T(linked.Role), Detail = target.AltText };
                    if (target.Group == GroupType.CAM || target.Group == GroupType.CAM_ZONE)
                    {
                        row.Preview = () =>
                        {
                            NavigateToLinkedEntry(target);
                            if (CamPlayer.Playing) LeaveCamView();
                            PlayCamAnimation();
                        };
                    }
                    if (target.Group == GroupType.ETS)
                    {
                        row.Detail += "  " + Lang.T("(loaded ETS target)");
                    }
                    result.Add(row);
                }
            }

            AppendLinks(source);
            if (line.Length != 156 || !(MarkerIs(line, "CAM1") || MarkerIs(line, "ANM6") || BadLock.IsLock(line))) return result;
            int direction = line[0x88] == 0xFB ? 1 : line[0x88] == 0xFA ? -1 : 0;
            if (direction == 0 || line[0x89] != 0 || line[0x8A] != 0 || line[0x8B] != 0) return result;
            var ordered = Objects(DataBase.NodeAEV).ToArray();
            int start = Array.IndexOf(ordered, source);
            for (int i = start + direction; start >= 0 && i >= 0 && i < ordered.Length; i += direction)
            {
                var node = ordered[i];
                result.Add(new RoomToolRow { Node = node, Entry = Lang.T("Toggle AEV"), Detail = node.AltText });
                AppendLinks(node);
                var next = DataBase.FileAEV.Lines[node.ObjLineRef];
                if (next.Length != 156 || BitConverter.ToUInt32(next, 0x88) != 0xFF) break;
            }
            return result;
        }
    }
}
