using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Forms;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // MDT files (messages): menus, opened by itself beside the files that use it, and the MDT Editor window.
    public partial class MainForm
    {
        private OpenFileDialog openFileDialogMDT;
        private SaveFileDialog saveFileDialogMDT;
        private ToolStripMenuItem toolStripMenuItemSaveMDT, toolStripMenuItemSaveAsMDT, toolStripMenuItemClearMDT;
        private ToolStripMenuItem[] treeEditMessages;

        private void InitMdtMenus()
        {
            treeViewObjs.Nodes.Add(DataBase.NodeMDT);

            openFileDialogMDT = new OpenFileDialog { DefaultExt = "MDT", Filter = "MDT File|*.MDT|All files|*.*", Title = Lang.T("Open Messages MDT File") };
            saveFileDialogMDT = new SaveFileDialog { DefaultExt = "MDT", Filter = "MDT File|*.MDT", Title = Lang.T("Save Messages MDT File") };
            openFileDialogMDT.FileOk += (s, e) => OpenFromDialog(openFileDialogMDT, e, "MDT");
            saveFileDialogMDT.FileOk += (s, e) => SaveFromDialog(saveFileDialogMDT, e, FileManager.SaveFileMDT, p => Globals.FilePathMDT = p);

            InsertMenuItemAfterText(toolStripMenuItemNewSMX, "toolStripMenuItemNewMDT", Lang.T("New Messages MDT File"), (s, e) =>
            {
                FileManager.NewFileMDT();
                Globals.FilePathMDT = null;
                TreeViewUpdateSelecteds();
            });
            InsertMenuItemAfterText(toolStripMenuItemOpenBLK, "toolStripMenuItemOpenMDT", Lang.T("Open Messages MDT File"), (s, e) => { SetInitialDirectory(openFileDialogMDT, "MDT"); openFileDialogMDT.ShowDialog(); });
            toolStripMenuItemSaveMDT = InsertMenuItemAfterText(toolStripMenuItemSaveBLK, "toolStripMenuItemSaveMDT", Lang.T("Save Messages MDT File"), (s, e) => SaveNewFormat(DataBase.FileMDT != null, Globals.FilePathMDT, FileManager.SaveFileMDT, saveFileDialogMDT, "MDT"));
            toolStripMenuItemSaveAsMDT = InsertMenuItemAfterText(toolStripMenuItemSaveAsBLK, "toolStripMenuItemSaveAsMDT", Lang.T("Save As Messages MDT File"), (s, e) => SaveNewFormatAs(DataBase.FileMDT != null, Globals.FilePathMDT, saveFileDialogMDT, "MDT"));
            toolStripMenuItemClearMDT = InsertMenuItemAfterText(toolStripMenuItemClearBLK, "toolStripMenuItemClearMDT", Lang.T("Clear Messages MDT List"), (s, e) => ClearMdtFile());

            toolStripMenuItemMisc.DropDownItems.Insert(0, new ToolStripMenuItem(Lang.T("MDT Editor..."), null, (s, e) => OpenMdtEditor(-1)) { Name = "toolStripMenuItemMdtEditor" });
            treeViewObjs.NodeMouseDoubleClick += (s, e) =>
            {
                var row = e.Node as Object3D;
                if (row != null && row.Group == GroupType.MDT && e.Button == MouseButtons.Left) BeginInvoke(new Action(() => OpenMdtEditor(row.ObjLineRef))); // the tree must finish its click first
            };
        }

        private void ClearMdtFile()
        {
            if (DataBase.FileMDT == null) return;
            PushClearUndoSnapshot();
            FileManager.ClearMDT();
            Globals.FilePathMDT = null;
            propertyGridObjs.SelectedObject = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        /// <summary>It opens by itself, so Save All leaves it alone until something in it changes.</summary>
        private static bool MdtNeedsSave()
        {
            return DataBase.FileMDT != null && (UndoManager.IsUnsaved(GroupType.MDT) || string.IsNullOrEmpty(Globals.FilePathMDT) || !File.Exists(Globals.FilePathMDT));
        }

        #region opened by itself

        private static readonly string[] MdtUsers = { "AEV", "ITA", "AVL", "SLD" };

        /// <summary>The MDT in the folder of a file that uses it: the same name, then 0000.MDT, then the same room number (r303_05.AEV, r303_12.MDT), then the only one.</summary>
        internal static string FindMdtBeside(string path)
        {
            string folder = string.IsNullOrEmpty(path) ? null : Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return null;
            string[] files;
            try { files = Directory.GetFiles(folder).Where(f => Path.GetExtension(f).Equals(".mdt", StringComparison.OrdinalIgnoreCase)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray(); }
            catch (Exception) { return null; } // no permission
            string name = Path.GetFileNameWithoutExtension(path), room = name.Split('_')[0];
            Func<Func<string, bool>, string> first = fits => files.FirstOrDefault(f => fits(Path.GetFileNameWithoutExtension(f)));
            return first(f => f.Equals(name, StringComparison.OrdinalIgnoreCase)) ?? first(f => f == "0000")
                ?? first(f => f.Split('_')[0].Equals(room, StringComparison.OrdinalIgnoreCase)) ?? (files.Length == 1 ? files[0] : null);
        }

        /// <summary>A file that uses messages was opened: its MDT opens too. An MDT of another folder is replaced only while nothing in it was changed.</summary>
        private void OpenMdtBeside(string type, string path)
        {
            if (!MdtUsers.Contains(type)) return;
            string mdt = FindMdtBeside(path);
            if (mdt == null || string.Equals(mdt, Globals.FilePathMDT, StringComparison.OrdinalIgnoreCase)) return;
            if (DataBase.FileMDT != null && (MdtNeedsSave() || string.Equals(Path.GetDirectoryName(mdt), Path.GetDirectoryName(Globals.FilePathMDT), StringComparison.OrdinalIgnoreCase))) return;
            if (MapThatHas("MDT", mdt) != null) return;
            try
            {
                var info = new FileInfo(mdt);
                if (info.Length == 0) return;
                using (FileStream stream = info.OpenRead()) FileManager.LoadFileMDT(stream, info);
                Globals.FilePathMDT = mdt;
                CrashLog.Write("Opened MDT " + mdt);
                ShowEditStatus(Lang.T("The messages were opened too: {0}", Path.GetFileName(mdt)));
            }
            catch (Exception ex)
            {
                // nobody asked for this file: no message box
                Program.LogError(ex, "Open " + mdt);
                ShowEditStatus(Lang.T("{0} could not be read.", Path.GetFileName(mdt)));
            }
        }

        /// <summary>For the ways that open many files at once.</summary>
        private void OpenMdtOfRoom()
        {
            foreach (string type in MdtUsers)
            {
                string path = ActiveFilePath(type);
                if (!string.IsNullOrEmpty(path) && UndoManager.FileOf((GroupType)Enum.Parse(typeof(GroupType), type)) != null) OpenMdtBeside(type, path);
            }
        }

        #endregion

        #region rows of the tree

        private static Object3D DuplicateMdtNode(Object3D item)
        {
            if (DataBase.FileMDT == null || DataBase.FileMDT.Count >= File_MDT_Group.MaxMessages) return null;
            DataBase.FileMDT.Add(item.ObjLineRef);
            FileManager.RebuildNodesMDT();
            return DataBase.NodeMDT.LastNode as Object3D;
        }

        private bool emptyMessagesOnly;

        /// <summary>Removing a message that is not the last one changes the number of those after it. False = nothing is deleted.</summary>
        private bool AskDeleteMessages(Object3D[] selected)
        {
            emptyMessagesOnly = false;
            var ids = new HashSet<int>(selected.Where(o => o.Group == GroupType.MDT).Select(o => (int)o.ObjLineRef));
            if (ids.Count == 0 || DataBase.FileMDT == null) return true;
            int last = DataBase.FileMDT.Count - 1;
            if (Enumerable.Range(0, ids.Count).All(i => ids.Contains(last - i))) return true;
            DialogResult answer = MdtEditorForm.AskRemoveFromMiddle();
            emptyMessagesOnly = answer == DialogResult.No;
            return answer != DialogResult.Cancel;
        }

        private void DeleteMessages(List<ushort> ids)
        {
            foreach (ushort id in ids.OrderByDescending(id => id))
            {
                if (emptyMessagesOnly) DataBase.FileMDT.Empty(id);
                else DataBase.FileMDT.Remove(id);
            }
            FileManager.RebuildNodesMDT();
        }

        /// <summary>The messages of the room that an entry shows, by number.</summary>
        private static List<int> MessagesOf(Object3D node)
        {
            var result = new List<int>();
            if (node == null) return result;
            if (node.Group == GroupType.MDT) result.Add(node.ObjLineRef);
            else if (node.Group == GroupType.AVL || node.Group == GroupType.SLD)
            {
                foreach (string name in node.Group == GroupType.SLD ? new[] { "PROP_Message" } : new[] { "LockMessage", "UnlockMessage" })
                {
                    object value = PropertyValue(node, name);
                    if (value is byte && (byte)value != 0xFF) result.Add((byte)value);
                    if (value is ushort) result.Add((ushort)value);
                }
            }
            else
            {
                FileSpecialGroup file = node.Group == GroupType.AEV ? DataBase.FileAEV : node.Group == GroupType.ITA ? DataBase.FileITA : null;
                byte[] line;
                if (file == null || !file.Lines.TryGetValue(node.ObjLineRef, out line)) return result;
                bool uhd = file.GetRe4Version == Re4Version.UHD;
                byte type = line[0x35];
                string marker = uhd ? System.Text.Encoding.ASCII.GetString(line, 0x8C, 4) : "";
                int start = uhd ? 0x5C : 0x60;
                if (type == 0x05 && BitConverter.ToUInt16(line, start) == 0) result.Add(BitConverter.ToUInt16(line, start + 2));
                if (uhd && node.Group == GroupType.AEV)
                {
                    if (type == 0x07) { result.Add(BitConverter.ToUInt16(line, 0x5E)); result.Add(BitConverter.ToUInt16(line, 0x60)); }
                    if (type == 0x09 && (marker == "CAM1" || marker == "ANM6") || type == 0x0F && marker == "ANM6") result.Add(BitConverter.ToUInt16(line, 0x5C));
                    if (type == 0x0D && marker == "ETS1" && BitConverter.ToUInt16(line, 0x5C) == 5 && BitConverter.ToUInt16(line, 0x6E) == 0) result.Add(BitConverter.ToUInt16(line, 0x6C));
                }
            }
            return result.Where(id => id < 0x8000).Distinct().ToList();
        }

        /// <summary>Right click: edit the message of this row, or the ones this event uses.</summary>
        private void UpdateMdtTreeMenu(Object3D node)
        {
            if (treeEditMessages == null)
            {
                treeEditMessages = Enumerable.Range(0, 2).Select(i => new ToolStripMenuItem("", null, (s, e) => OpenMdtEditor((int)((ToolStripMenuItem)s).Tag))).ToArray();
                treeMenu.Items.AddRange(treeEditMessages);
            }
            List<int> ids = DataBase.FileMDT == null || treeViewObjs.SelectedNodes.Count != 1 ? new List<int>() : MessagesOf(node).Where(id => id < DataBase.FileMDT.Count).ToList();
            for (int i = 0; i < treeEditMessages.Length; i++)
            {
                treeEditMessages[i].Visible = i < ids.Count;
                if (i >= ids.Count) continue;
                treeEditMessages[i].Tag = ids[i];
                treeEditMessages[i].Text = Lang.T("Edit message {0}...", ids[i].ToString("X2"));
            }
        }

        #endregion

        /// <param name="number">The message to show first, -1 = the first one.</param>
        private void OpenMdtEditor(int number)
        {
            if (DataBase.FileMDT == null)
            {
                MessageBox.Show(Lang.T("No MDT is open. It opens by itself with an AEV, ITA, AVL or SLD of the same folder, or from File > Open."), "MDT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            CrashLog.Write("Open MDT Editor, message " + number + " of " + DataBase.FileMDT.Count);
            using (var editor = new MdtEditorForm(DataBase.FileMDT.Copy(), number))
            {
                CrashLog.Write("MDT Editor built");
                if (editor.ShowDialog(this) == DialogResult.OK && !DataBase.FileMDT.SameMessages(editor.File))
                {
                    using (UndoManager.Track(new[] { GroupType.MDT }, Lang.T("Edit messages")))
                    {
                        DataBase.FileMDT.TakeFrom(editor.File);
                        FileManager.RebuildNodesMDT();
                    }
                    RefreshFileEditMarkers();
                }
            }
            treeViewObjs.Refresh(); // the language of the list can be another one
            UpdatePropertyGrid();
        }
    }
}
