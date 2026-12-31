using System;
using System.IO;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // ANM files (SMD animations by Player7z). Like SLD they only exist when their name is chosen in Options > Developer.
    public partial class MainForm
    {
        private OpenFileDialog openFileDialogANM;
        private SaveFileDialog saveFileDialogANM;
        private ToolStripMenuItem playAnmMenu;
        private ToolStripMenuItem toolStripMenuItemSaveANM, toolStripMenuItemSaveAsANM, toolStripMenuItemClearANM, toolStripMenuItemHideANM;

        private void InitAnmMenus()
        {
            if (SldPreview.IsHiddenType("ANM")) { return; }

            treeViewObjs.Nodes.Add(DataBase.NodeANM);

            openFileDialogANM = new OpenFileDialog { DefaultExt = "ANM", Filter = "ANM File|*.ANM|All files|*.*", Title = Lang.GetText(eLang.toolStripMenuItemOpenANM) };
            saveFileDialogANM = new SaveFileDialog { DefaultExt = "ANM", Filter = "ANM File|*.ANM", Title = Lang.GetText(eLang.toolStripMenuItemSaveANM) };
            openFileDialogANM.FileOk += (s, e) => OpenFromDialog(openFileDialogANM, e, "ANM");
            saveFileDialogANM.FileOk += (s, e) => SaveFromDialog(saveFileDialogANM, e, SaveAnm, p => Globals.FilePathANM = p);

            InsertMenuItemAfter(toolStripMenuItemNewSMX, "toolStripMenuItemNewANM", eLang.toolStripMenuItemNewANM, (s, e) =>
            {
                FileManager.NewFileANM();
                Globals.FilePathANM = null;
                TreeViewUpdateSelecteds();
                glControl.Invalidate();
            });
            InsertMenuItemAfter(toolStripMenuItemOpenBLK, "toolStripMenuItemOpenANM", eLang.toolStripMenuItemOpenANM, (s, e) => { SetInitialDirectory(openFileDialogANM, "ANM"); openFileDialogANM.ShowDialog(); });
            toolStripMenuItemSaveANM = InsertMenuItemAfter(toolStripMenuItemSaveBLK, "toolStripMenuItemSaveANM", eLang.toolStripMenuItemSaveANM, (s, e) => SaveNewFormat(DataBase.FileANM != null, Globals.FilePathANM, SaveAnm, saveFileDialogANM, "ANM"));
            toolStripMenuItemSaveAsANM = InsertMenuItemAfter(toolStripMenuItemSaveAsBLK, "toolStripMenuItemSaveAsANM", eLang.toolStripMenuItemSaveAsANM, (s, e) => SaveNewFormatAs(DataBase.FileANM != null, Globals.FilePathANM, saveFileDialogANM, "ANM"));
            toolStripMenuItemClearANM = InsertMenuItemAfter(toolStripMenuItemClearBLK, "toolStripMenuItemClearANM", eLang.toolStripMenuItemClearANM, (s, e) => ClearAnmFile());
            toolStripMenuItemHideANM = InsertMenuItemAfter(toolStripMenuItemHideBLK, "toolStripMenuItemHideANM", eLang.toolStripMenuItemHideANM, (s, e) => { Globals.RenderFileANM = !toolStripMenuItemHideANM.Checked; treeViewObjs.Invalidate(); });
            toolStripMenuItemHideANM.CheckOnClick = true;

            ToolStripMenuItem play = playAnmMenu = InsertMenuItemAfter(toolStripMenuItemBadLocks, "toolStripMenuItemPlayAnm", eLang.toolStripMenuItemPlayAnm, null);
            InsertMenuItemAfter(play, "toolStripMenuItemAnmTimeline", eLang.toolStripMenuItemPlayAnm, (s, e) => OpenAnmTimeline())
                .Text = Lang.T("ANM6 Timeline...");
            play.CheckOnClick = true;
            play.Click += (s, e) =>
            {
                Globals.PlayAnm = play.Checked;
                AnmPlayer.Restart();
                glControl.Invalidate();
            };
        }

        /// <summary>Saves, then tells what the patch would not accept: it refuses the whole file because of one record.</summary>
        private void SaveAnm(FileStream stream)
        {
            FileManager.SaveFileANM(stream);
            string problem = DataBase.FileANM.CheckAll();
            if (problem != null)
            {
                BeginInvoke(new Action(() => MessageBox.Show(string.Format(Lang.GetText(eLang.AnmSavedWithProblem), problem), "ANM", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
            }
        }

        private void ClearAnmFile()
        {
            if (DataBase.FileANM == null) return;
            PushClearUndoSnapshot();
            FileManager.ClearANM();
            Globals.FilePathANM = null;
            propertyGridObjs.SelectedObject = null;
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private static Object3D DuplicateAnmNode(Object3D item)
        {
            File_ANM_Group file = DataBase.FileANM;
            if (file == null || file.Lines.Count >= File_ANM_Group.MaxRecords || !file.Lines.ContainsKey(item.ObjLineRef)) return null;
            ushort line = file.ChangeAmountMethods.AddNewLineID();
            file.Lines[line] = (byte[])file.Lines[item.ObjLineRef].Clone();
            file.MakeIdUnique(line);
            Object3D node = Object3D.CreateNewInstance(GroupType.ANM, line);
            DataBase.NodeANM.Nodes.Add(node);
            return node;
        }
    }
}
