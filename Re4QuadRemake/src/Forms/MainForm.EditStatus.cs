using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private StatusStrip editStatusStrip;
        private ToolStripStatusLabel editStatus;
        private ToolStripMenuItem undoEdit, redoEdit;
        private (GroupType Group, TreeNode Node)[] statusFileRoots;
        private readonly HashSet<string> savedRoomFileTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private void InitEditStatus()
        {
            editStatusStrip = new StatusStrip { Dock = DockStyle.Bottom, SizingGrip = false };
            editStatus = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            editStatusStrip.Items.Add(editStatus);
            Controls.Add(editStatusStrip);
            editStatusStrip.BringToFront();
            editStatusStrip.BackColor = Globals.DarkMode ? DarkMode.ButtonBack : SystemColors.Control;
            editStatusStrip.ForeColor = Globals.DarkMode ? Color.Gainsboro : SystemColors.ControlText;
            editStatusStrip.SizeChanged += (sender, args) => LayoutBelowMenuStrip();
            LayoutBelowMenuStrip();

            undoEdit = new ToolStripMenuItem("", null, (sender, args) => RunUndoRedo(false));
            redoEdit = new ToolStripMenuItem("", null, (sender, args) => RunUndoRedo(true));
            toolStripMenuItemMisc.DropDownItems.Insert(0, new ToolStripSeparator());
            toolStripMenuItemMisc.DropDownItems.Insert(0, redoEdit);
            toolStripMenuItemMisc.DropDownItems.Insert(0, undoEdit);
            toolStripMenuItemMisc.DropDownOpening += (sender, args) => UpdateUndoMenu();
            statusFileRoots = UndoManager.FileTreeRoots().ToArray();
        }

        private void UpdateUndoMenu()
        {
            string undo = UndoManager.UndoAction;
            string redo = UndoManager.RedoAction;
            undoEdit.Text = undo == null ? Lang.T("Undo") : Lang.T("Undo {0}", undo);
            redoEdit.Text = redo == null ? Lang.T("Redo") : Lang.T("Redo {0}", redo);
            undoEdit.Enabled = undo != null;
            redoEdit.Enabled = redo != null;
            undoEdit.ShortcutKeyDisplayString = Re4QuadExtremeEditor.src.Class.ShortcutManager.HintText("Undo");
            redoEdit.ShortcutKeyDisplayString = Re4QuadExtremeEditor.src.Class.ShortcutManager.HintText("Redo");
        }

        private void ShowEditStatus(string text)
        {
            if (editStatus != null) editStatus.Text = text;
        }

        private void RefreshFileEditMarkers()
        {
            if (statusFileRoots == null) return;
            foreach (var file in statusFileRoots)
            {
                bool dirty = UndoManager.IsUnsaved(file.Group);
                bool hasMark = file.Node.Text.EndsWith(" *", StringComparison.Ordinal);
                if (dirty != hasMark)
                    file.Node.Text = dirty ? file.Node.Text + " *" : file.Node.Text.Substring(0, file.Node.Text.Length - 2);
            }
        }

        private void NoteFileSaved(string path, Action<FileStream> save)
        {
            string extension = Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
            string type = save.Method.Name;
            if (type.StartsWith("SaveFile", StringComparison.Ordinal))
            {
                string name = type.Substring("SaveFile".Length).ToUpperInvariant();
                if (name == "EFFBLOB" || Enum.TryParse(name, out GroupType _)) extension = name;
            }
            if (extension == "EFFBLOB") extension = "EFF";
            if (extension == "BLK")
                UndoManager.MarkSaved(GroupType.BLK_CONNECT);
            else if (Enum.TryParse(extension, out GroupType group))
                UndoManager.MarkSaved(group);
            if (extension.Length != 0) savedRoomFileTypes.Add(extension);
            RefreshFileEditMarkers();
            ShowEditStatus(Lang.T("Saved {0}", Path.GetFileName(path)));
        }

        private void RunUndoRedo(bool redo)
        {
            string name = redo ? UndoManager.RedoAction : UndoManager.UndoAction;
            bool changed = redo ? UndoManager.Redo() : UndoManager.Undo();
            if (!changed)
            {
                ShowEditStatus(Lang.T(redo ? "Nothing to redo" : "Nothing to undo"));
                return;
            }

            ShowEditStatus(Lang.T(redo ? "Redid {0}" : "Undid {0}", name ?? Lang.T("edit")));
        }

        private Timer propertiesTimer;

        private void ShowPropertiesSoon()
        {
            if (propertiesTimer == null)
            {
                propertiesTimer = new Timer { Interval = 150 };
                propertiesTimer.Tick += (s, e) => ShowPropertiesNow();
                propertyGridObjs.Enter += (s, e) => ShowPropertiesNow();
                Disposed += (s, e) => propertiesTimer.Dispose();
            }
            propertiesTimer.Stop();
            propertiesTimer.Start();
        }

        private void ShowPropertiesNow()
        {
            if (propertiesTimer == null || !propertiesTimer.Enabled) return;
            propertiesTimer.Stop();
            TreeNode row = treeViewObjs.SelectedNode;
            if (row == null || row.TreeView != treeViewObjs) return;
            bool followSelection = Globals.AutoMoveToObjectOnTreeSelect;
            Globals.AutoMoveToObjectOnTreeSelect = false;
            try { SubSelection.KeepCamParts(() => treeViewObjs_AfterSelect(treeViewObjs, new TreeViewEventArgs(row))); }
            finally { Globals.AutoMoveToObjectOnTreeSelect = followSelection; }
        }

        private bool RestoreUndoWithTree(Func<bool> restore)
        {
            TreeNode top = treeViewObjs.TopNode;
            TreeNode nearTop = top?.NextVisibleNode;
            TreeNode aboveTop = top?.PrevVisibleNode;
            TreeNode scroll = null;
            bool followSelection = Globals.AutoMoveToObjectOnTreeSelect;
            Globals.AutoMoveToObjectOnTreeSelect = false;
            treeViewObjs.BeginUpdate();
            try
            {
                if (!restore()) return false;
                var selection = new Dictionary<int, TreeNode>();
                foreach (var row in treeViewObjs.SelectedNodes.Values)
                {
                    if (row.TreeView != treeViewObjs) continue;
                    if (row is LinkedEntryRow link && link.Target.TreeView != treeViewObjs) continue;
                    selection.Add(row.GetHashCode(), row);
                }

                if (selection.Count != treeViewObjs.SelectedNodes.Count)
                    SubSelection.KeepCamParts(() => treeViewObjs.SelectedNodes = selection);
                if (!UndoManager.OnlyMoved)
                {
                    InvalidateLinkedEntries();
                    RefreshLinkedEntries();
                }
                RefreshFileEditMarkers();

                // Property labels and choices can change even when the selection itself survives.
                // Building them is by far the slowest part, so it waits until Ctrl+Z is not pressed again for a moment.
                if (treeViewObjs.SelectedNode != null) ShowPropertiesSoon();
                if (camera.isOrbitCamera())
                {
                    camera.UpdateCameraOrbitOnChangeValue();
                    UpdateCameraMatrix();
                }

                scroll = new[] { top, nearTop, aboveTop }.FirstOrDefault(row => row?.TreeView == treeViewObjs);
                return true;
            }
            finally
            {
                Globals.AutoMoveToObjectOnTreeSelect = followSelection;
                treeViewObjs.EndUpdate();
                if (scroll != null && !ReferenceEquals(scroll, treeViewObjs.TopNode)) treeViewObjs.TopNode = scroll;
                treeViewObjs.Invalidate();
                glControl.Invalidate();
            }
        }
    }
}
