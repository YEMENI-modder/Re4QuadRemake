using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Preset;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    /// <summary>
    /// The menus of the menu bar stay open after a click, until the user leaves them or a window opens; and the right click
    /// menu of the object tree (Copy, Paste, Duplicate).
    /// </summary>
    public partial class MainForm
    {
        #region menus stay open

        private readonly HashSet<ToolStripDropDown> menusThatStay = new HashSet<ToolStripDropDown>();

        private void InitMenusStayOpen()
        {
            foreach (ToolStripMenuItem root in menuStripMenu.Items.OfType<ToolStripMenuItem>())
            {
                KeepOpen(root);
                root.DropDownOpening += (s, e) => KeepOpen((ToolStripMenuItem)s); // items added later
            }
            // a message or a dialog must not be under an open menu
            Application.EnterThreadModal += CloseMenus;
            Disposed += (s, e) => Application.EnterThreadModal -= CloseMenus;
            // Mono (Wine without .NET) never raises EnterThreadModal
            MessageBox.Opening = () => { if (!InvokeRequired) CloseMenus(null, null); };
            Deactivate += (s, e) => { if (ActiveForm != null && ActiveForm != this) CloseMenus(null, null); };
        }

        private void KeepOpen(ToolStripMenuItem item)
        {
            if (!item.HasDropDownItems) return;
            if (menusThatStay.Add(item.DropDown))
            {
                item.DropDown.Closing += (s, e) => { if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked && Globals.BackupConfigs?.KeepMenusOpen == true) e.Cancel = true; };
            }
            foreach (ToolStripMenuItem child in item.DropDownItems.OfType<ToolStripMenuItem>()) KeepOpen(child);
        }

        private void CloseMenus(object sender, EventArgs e)
        {
            foreach (ToolStripMenuItem root in menuStripMenu.Items.OfType<ToolStripMenuItem>())
            {
                if (root.HasDropDownItems && root.DropDown.Visible) root.HideDropDown();
            }
        }

        #endregion

        #region tree menu

        private ContextMenuStrip treeMenu;
        private ToolStripMenuItem treeEffEntries, treeEffAddEntry, treeEffEarLink;
        private Object3D effMenuNode;
        private ToolStripMenuItem treeGoToLinkedEntry, treeEditRoomLinks, treePreviewEvent;
        private List<PresetEntry> copiedEntries = new List<PresetEntry>(); // one object in each

        private void InitTreeMenu()
        {
            treeMenu = new ContextMenuStrip();
            treeMenu.Items.Add("", null, (s, e) => CopyEntries());
            treeMenu.Items.Add("", null, (s, e) => PasteEntries());
            treeMenu.Items.Add("", null, toolStripMenuItemDuplicateObj_Click);
            InitCamTreeMenu();
            InitMapTreeMenu();
            InitCollisionTreeMenu();
            treeEffEntries = new ToolStripMenuItem();
            treeEffAddEntry = new ToolStripMenuItem("", null, (s, e) => ShowAddNewObject((GroupType)((ToolStripMenuItem)s).Tag, effMenuNode));
            treeEffEarLink = new ToolStripMenuItem("", null, (s, e) => ShowAddNewObject(GroupType.EFF_Table2, effMenuNode));
            treeGoToLinkedEntry = new ToolStripMenuItem("", null, (s, e) => NavigateToLinkedEntry((Object3D)((ToolStripMenuItem)s).Tag));
            treeEditRoomLinks = new ToolStripMenuItem("", null, (s, e) => EditRoomEntryLinks((Object3D)((ToolStripMenuItem)s).Tag));
            treePreviewEvent = new ToolStripMenuItem("", null, (s, e) => ShowRoomTools(RoomToolMode.Preview));
            treeMenu.Items.AddRange(new ToolStripItem[] { treeEffEntries, treeEffAddEntry, treeEffEarLink, treeGoToLinkedEntry, treeEditRoomLinks, treePreviewEvent });

            InitRoomTreeMenu();

            treeViewObjs.MouseUp += (s, e) =>
            {
                if (e.Button != MouseButtons.Right) return;
                TreeNode row = treeViewObjs.GetNodeAt(e.Location);
                var linked = row as LinkedEntryRow;
                Object3D node = linked?.Target ?? row as Object3D;
                if (node == null || !treeViewObjs.SelectedNodes.ContainsKey(row.GetHashCode())) return;
                treeGoToLinkedEntry.Visible = linked != null && !linked.LockPart;
                treeGoToLinkedEntry.Tag = linked?.Target;
                treeGoToLinkedEntry.Text = Lang.T("Go to linked entry");
                treeEditRoomLinks.Visible = node.Group == GroupType.AEV || node.Group == GroupType.ITA;
                bool type04 = node.Group == GroupType.AEV && DataBase.FileAEV.Methods.ReturnSpecialType(node.ObjLineRef) == 4;
                treeEditRoomLinks.Text = Lang.T(type04 ? "Assign Type 04 enemies" : "Edit linked target");
                treeEditRoomLinks.Tag = node;
                treePreviewEvent.Visible = node.Group == GroupType.AEV;
                treePreviewEvent.Text = Lang.T("Preview AEV");

                treeMenu.Items[0].Text = Lang.GetText(eLang.TreeMenuCopy);
                treeMenu.Items[1].Text = Lang.GetText(eLang.TreeMenuPaste);
                treeMenu.Items[2].Text = Lang.GetText(eLang.TreeMenuDuplicate);
                List<Object3D> selected = PresetService.FilterSupported(treeViewObjs.SelectedNodes.Values);
                treeMenu.Items[0].Enabled = selected.Any(o => PresetService.CanReplace(o.Group));
                treeMenu.Items[1].Enabled = PasteTargets().Count != 0;
                treeMenu.Items[2].Enabled = node.Group != GroupType.EXTRAS;
                UpdateCamTreeMenu(node);
                UpdateLinkedCamMenu(node);
                UpdateMdtTreeMenu(node);
                UpdateMapTreeMenu(node);
                UpdateCollisionTreeMenu(node);
                UpdateEffTreeMenu(node);
                UpdateRoomTreeMenu();
                DarkMode.ApplyToContextMenuStrip(treeMenu, Globals.DarkMode);
                treeMenu.Show(treeViewObjs, e.Location);
            };
        }

        private void UpdateEffTreeMenu(Object3D node)
        {
            var file = DataBase.FileEFF;
            EffectEntryTableID table = default;
            ushort order = 0;
            bool group = file != null && file.TryGetEffectGroup(node, out table, out order);
            treeEffEntries.Visible = treeEffAddEntry.Visible = group;
            treeEffEarLink.Visible = group && table == EffectEntryTableID.Table8;
            treeEffEntries.DropDownItems.Clear();
            effMenuNode = group ? node : null;
            if (!group) return;

            var entries = file._TableEffectEntry.EffectEntry
                .Where(pair => pair.Value.TableID == table && pair.Value.GroupOrderID == order)
                .OrderBy(pair => pair.Value.EntryOrderID).ToArray();
            treeEffEntries.Text = Lang.T("Entries in Group {0} ({1})", order, entries.Length);
            treeEffEntries.Enabled = entries.Length != 0;
            foreach (var entry in entries)
            {
                var row = DataBase.NodeEFF_EffectEntry.Nodes[entry.Key.ToString()] as Object3D;
                if (row == null) continue;
                treeEffEntries.DropDownItems.Add(Lang.T("Entry {0}", entry.Value.EntryOrderID), null, (s, e) =>
                {
                    treeViewObjs.ToSelectSingleNode(row);
                    row.EnsureVisible();
                });
            }

            var addType = table == EffectEntryTableID.Table7 ? GroupType.EFF_EffectEntry_ForAdd_Table7 : GroupType.EFF_EffectEntry_ForAdd_Table8;
            treeEffAddEntry.Text = Lang.T("Add Effect Entry Here");
            treeEffEarLink.Text = Lang.T("Edit Table 2 EAR Link");
            treeEffAddEntry.Tag = addType;
        }

        private void CopyEntries()
        {
            copiedEntries = PresetService.FilterSupported(treeViewObjs.SelectedNodes.Values).Where(o => PresetService.CanReplace(o.Group))
                .Select(o => PresetService.CreateFromObjects(new[] { o })).Where(p => p.Objects.Count == 1).ToList();
        }

        /// <summary>The selected entries of a copied type, each with the one it gets (several are used in order).</summary>
        private List<KeyValuePair<Object3D, PresetEntry>> PasteTargets()
        {
            var result = new List<KeyValuePair<Object3D, PresetEntry>>();
            foreach (var group in PresetService.FilterSupported(treeViewObjs.SelectedNodes.Values).GroupBy(o => o.Group))
            {
                List<PresetEntry> copies = copiedEntries.Where(p => p.Objects[0].GetGroupType() == group.Key).ToList();
                if (copies.Count == 0) continue;
                int i = 0;
                foreach (Object3D target in group) result.Add(new KeyValuePair<Object3D, PresetEntry>(target, copies[i++ % copies.Count]));
            }
            return result;
        }

        /// <summary>Writes the copied entry over the selected one. It keeps its index (and an enemy its room), so other files still find it.</summary>
        private void PasteEntries()
        {
            var problems = new List<string>();
            using (UndoManager.TrackSelected())
            {
                foreach (var pair in PasteTargets())
                {
                    problems.AddRange(PresetService.Replace(pair.Value, new List<Object3D> { pair.Key }, false).Problems);
                }
            }
            treeViewObjs.Refresh();
            UpdatePropertyGrid();
            glControl.Invalidate();
            if (problems.Count != 0)
            {
                MessageBox.Show(string.Join("\n", problems.Distinct()), Lang.GetText(eLang.MessageBoxWarningTitle), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        #endregion

        #region ESL: the number of enemies is fixed

        /// <summary>Delete of an enemy: every byte of its line becomes 0.</summary>
        private static void ClearEnemy(Object3D enemy)
        {
            var methods = DataBase.NodeESL.PropertyMethods;
            methods.SetLine(enemy.ObjLineRef, new byte[methods.ReturnLine(enemy.ObjLineRef).Length]);
        }

        /// <summary>Duplicate of enemies: written over the ones that come after the last selected enemy. Returns those.</summary>
        private static List<Object3D> DuplicateEnemies(List<Object3D> enemies)
        {
            var result = new List<Object3D>();
            if (enemies.Count == 0) return result;
            var methods = DataBase.NodeESL.PropertyMethods;
            enemies = enemies.OrderBy(o => o.Index).ToList();
            List<byte[]> lines = enemies.Select(o => (byte[])methods.ReturnLine(o.ObjLineRef).Clone()).ToList();
            if (RoomBank.Bound?.Number > 0)
            {
                var file = DataBase.FileESL;
                foreach (byte[] line in lines)
                {
                    if (file.Lines.Count >= 256) break;
                    ushort id = (ushort)file.Lines.Count;
                    file.Lines.Add(id, line);
                    var row = Object3D.CreateNewInstance(GroupType.ESL, id);
                    DataBase.NodeESL.Nodes.Add(row);
                    result.Add(row);
                }
                return result;
            }

            Object3D next = enemies[enemies.Count - 1].NextNode as Object3D;
            for (int i = 0; i < lines.Count && next != null; i++, next = next.NextNode as Object3D)
            {
                methods.SetLine(next.ObjLineRef, lines[i]);
                result.Add(next);
            }
            return result;
        }

        #endregion
    }
}
