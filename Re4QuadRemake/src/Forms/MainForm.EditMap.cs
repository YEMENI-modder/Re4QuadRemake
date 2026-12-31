using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    /// <summary>Edit Map Mode: Misc > Switch Edit Map Mode, the SMD menus, and the mode specific UI.</summary>
    public partial class MainForm
    {
        private OpenFileDialog openFileDialogSMD;
        private SaveFileDialog saveFileDialogSMD;
        private ToolStripMenuItem toolStripMenuItemOpenSMD;
        private ToolStripMenuItem toolStripMenuItemSaveSMD, toolStripMenuItemSaveMapTextures;
        private ToolStripMenuItem toolStripMenuItemSaveAsSMD;
        private ToolStripMenuItem toolStripMenuItemClearSMD;
        private ToolStripMenuItem toolStripMenuItemHideSMD;
        private ToolStripMenuItem toolStripMenuItemEditMapMode;

        /// <summary>Every tree group in the normal order, so the groups can be filtered per mode and restored.</summary>
        private TreeNode[] allTreeGroups;

        // Groups shown in Edit Map Mode: LIT, EFF, SMD, SMX, SAT/EAT, SLD, RTP.
        private static readonly GroupType[] EditMapGroups =
        {
            GroupType.LIT_GROUPS, GroupType.LIT_ENTRYS,
            GroupType.EFF, GroupType.EFF_Table0, GroupType.EFF_Table1, GroupType.EFF_Table2, GroupType.EFF_Table3,
            GroupType.EFF_Table4, GroupType.EFF_Table6, GroupType.EFF_Table7_Effect_0, GroupType.EFF_Table8_Effect_1, GroupType.EFF_Table9,
            GroupType.EFF_EffectEntry, GroupType.EFF_EffectEntry_ForAdd_Table7, GroupType.EFF_EffectEntry_ForAdd_Table8,
            GroupType.SMD, GroupType.SMX, GroupType.SAT, GroupType.EAT, GroupType.SLD, GroupType.RTP
        };

        // Formats that only exist in the normal mode; their menu items are hidden in Edit Map Mode.
        private static readonly string[] NormalModeOnlyFormats =
            { "ESL", "ETS", "ITA", "AEV", "DSE", "FSE", "SAR", "EAR", "EMI", "AVL", "CAM", "ESE", "SHD", "BLK", "OSD" };

        private static readonly string[] NormalModeOnlyMenuNames =
        {
            "toolStripMenuItemHideEnemyESL", "toolStripMenuItemHideEtcmodelETS", "toolStripMenuItemHideItemsITA",
            "toolStripMenuItemHideEventsAEV", "toolStripMenuItemHideRoomModel",
            // View menu: option submenus of ESL / ITA / AEV / ETS / AVL and the player
            "toolStripMenuItemSubMenuEnemy", "toolStripMenuItemSubMenuItem", "toolStripMenuItemSubMenuSpecial",
            "toolStripMenuItemSubMenuEtcModel", "toolStripMenuItemSubMenuAvl", "toolStripMenuItemSubMenuPlayerOptions",
            "toolStripMenuItemHideDesabledEnemy", "toolStripMenuItemHideItemTriggerZone", "toolStripMenuItemHideItemTriggerRadius",
            "toolStripMenuItemHideSpecialTriggerZone", "toolStripMenuItemHideExtraObjs", "toolStripMenuItemHideOnlyWarpDoor",
            "toolStripMenuItemHideExtraExceptWarpDoor"
        };

        private void InitSmdMenus()
        {
            treeViewObjs.Nodes.Add(DataBase.NodeSMD);

            openFileDialogSMD = new OpenFileDialog { DefaultExt = "SMD", Filter = "SMD File|*.SMD|All files|*.*", Title = Lang.GetText(eLang.toolStripMenuItemOpenSMD) };
            saveFileDialogSMD = new SaveFileDialog { DefaultExt = "SMD", Filter = "SMD File|*.SMD", Title = Lang.GetText(eLang.toolStripMenuItemSaveSMD) };
            openFileDialogSMD.FileOk += (s, e) => OpenFromDialog(openFileDialogSMD, e, "SMD");
            saveFileDialogSMD.FileOk += (s, e) => SaveFromDialog(saveFileDialogSMD, e, FileManager.SaveFileSMD, p => Globals.FilePathSMD = p);

            toolStripMenuItemOpenSMD = InsertMenuItemAfterText(toolStripMenuItemOpenBLK, "toolStripMenuItemOpenSMD", Lang.GetText(eLang.toolStripMenuItemOpenSMD), (s, e) => { SetInitialDirectory(openFileDialogSMD, "SMD"); openFileDialogSMD.ShowDialog(); });
            toolStripMenuItemSaveSMD = InsertMenuItemAfterText(toolStripMenuItemSaveBLK, "toolStripMenuItemSaveSMD", Lang.GetText(eLang.toolStripMenuItemSaveSMD), (s, e) => { SaveNewFormat(DataBase.FileSMD != null, Globals.FilePathSMD, FileManager.SaveFileSMD, saveFileDialogSMD, "SMD"); SaveMapFiles(false); });
            toolStripMenuItemSaveMapTextures = InsertMenuItemAfterText(toolStripMenuItemSaveSMD, "toolStripMenuItemSaveMapTextures", Lang.T("Save Map Texture Pack"), (s, e) => SaveMapFiles(false));
            toolStripMenuItemSaveAsSMD = InsertMenuItemAfterText(toolStripMenuItemSaveAsBLK, "toolStripMenuItemSaveAsSMD", Lang.GetText(eLang.toolStripMenuItemSaveAsSMD), (s, e) => { SaveNewFormatAs(DataBase.FileSMD != null, Globals.FilePathSMD, saveFileDialogSMD, "SMD"); SaveMapFiles(true); ShowMaps(); });
            toolStripMenuItemClearSMD = InsertMenuItemAfterText(toolStripMenuItemClearBLK, "toolStripMenuItemClearSMD", Lang.GetText(eLang.toolStripMenuItemClearSMD), (s, e) => ClearSmdFile());
            toolStripMenuItemHideSMD = InsertMenuItemAfterText(toolStripMenuItemHideBLK, "toolStripMenuItemHideSMD", Lang.GetText(eLang.toolStripMenuItemHideSMD), (s, e) => { Globals.RenderFileSMD = !toolStripMenuItemHideSMD.Checked; glControl.Invalidate(); treeViewObjs.Invalidate(); });
            toolStripMenuItemHideSMD.CheckOnClick = true;

            toolStripMenuItemEditMapMode = new ToolStripMenuItem { Name = "toolStripMenuItemEditMapMode", Text = Lang.GetText(eLang.toolStripMenuItemEditMapMode) };
            toolStripMenuItemEditMapMode.Click += (s, e) => SwitchEditMapMode();
            toolStripMenuItemMisc.DropDownItems.Insert(0, toolStripMenuItemEditMapMode);
            InitRunGameMenu();
            Re4QuadExtremeEditor.src.Controls.SaveAllExcludeMenuItem.Refresh = () => toolStripMenuItemSave_DropDownOpening(this, EventArgs.Empty);

            InitMapMenu();
            InitMapsBar();
            InitPartsBar(); // ApplyEditMapModeUI comes at the end of the constructor, when the tree has every file type
        }

        private void ClearSmdFile()
        {
            if (DataBase.FileSMD == null) return;
            PushClearUndoSnapshot();
            FileManager.ClearSMD();
            Globals.FilePathSMD = null;
            ShowMaps();
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void SaveAllSmd()
        {
            if (DataBase.FileSMD != null && (Globals.EditMapMode || Globals.EditMapModeAvailable))
            {
                SaveNewFormat(true, Globals.FilePathSMD, FileManager.SaveFileSMD, saveFileDialogSMD, "SMD");
            }
        }

        /// <summary>Misc > Switch Edit Map Mode: asks Save All, closes every file, then rebuilds the mode specific UI.</summary>
        private void SwitchEditMapMode()
        {
            if (!Globals.EditMapModeAvailable) return;
            string text = Lang.GetText(Globals.EditMapMode ? eLang.EditMapModeSwitchToNormal : eLang.EditMapModeSwitchToEdit).Replace("\\n", Environment.NewLine);
            DialogResult result = MessageBox.Show(text, Lang.GetText(eLang.EditMapModeSwitchTitle), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (result == DialogResult.Cancel) { return; }
            if (result == DialogResult.Yes)
            {
                SaveAllFiles(false, true);
                if (unsavedFiles > 0) { return; } // the switch closes every file
            }

            bool prevSuppressed = clearUndoSuppressed;
            clearUndoSuppressed = true;
            try { if (Globals.EditMapMode) CloseAllMaps(); else ClearAllFilesCore(this, EventArgs.Empty); }
            finally { clearUndoSuppressed = prevSuppressed; }
            ClearLeonSpawn();
            DataBase.SelectedRoom = null;
            MapTextures.SetPack(null);

            Globals.EditMapMode = !Globals.EditMapMode;
            Globals.BackupConfigs.EditMapMode = Globals.EditMapMode;
            try { src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch (Exception) { }

            ApplyEditMapModeUI();
            TreeViewUpdateSelecteds();
            glControl.Invalidate();
        }

        private void ApplyEditMapModeUI()
        {
            bool edit = Globals.EditMapMode;
            toolStripMenuItemEditMapMode.Checked = edit;
            toolStripMenuItemEditMapMode.Available = Globals.EditMapModeAvailable;
            toolStripMenuItemSelectRoom.Visible = !edit;
            menuMap.Visible = edit;
            panelMaps.Visible = true;
            if (!edit) SmdParts.On = false;
            UpdatePartsBar();

            // SMD menu items only exist in Edit Map Mode
            foreach (ToolStripMenuItem item in new ToolStripMenuItem[] { toolStripMenuItemOpenSMD, toolStripMenuItemSaveSMD, toolStripMenuItemSaveMapTextures, toolStripMenuItemSaveAsSMD, toolStripMenuItemClearSMD, toolStripMenuItemHideSMD })
            {
                item.Visible = edit;
            }

            // normal-mode-only formats
            List<string> names = new List<string>(NormalModeOnlyMenuNames);
            foreach (string f in NormalModeOnlyFormats)
            {
                foreach (string prefix in new string[] { "Open", "Save", "SaveAs", "Clear", "Hide" })
                {
                    names.Add("toolStripMenuItem" + prefix + f);
                    names.Add("toolStripMenuItem" + prefix + f + "_UHD");
                    // not "_Classic": the entries of the 2007 version stay hidden
                }
            }
            foreach (string name in names)
            {
                foreach (ToolStripItem item in menuStripMenu.Items.Find(name, true))
                {
                    item.Visible = !edit;
                }
            }

            // tree groups
            treeViewObjs.BeginUpdate();
            treeViewObjs.Nodes.Clear();
            foreach (TreeNode g in allTreeGroups)
            {
                bool isSmd = ReferenceEquals(g, DataBase.NodeSMD);
                bool allowed = edit
                    ? (g is TreeNodeGroup tg && EditMapGroups.Contains(tg.Group))
                    : !isSmd;
                if (allowed) { treeViewObjs.Nodes.Add(g); }
            }
            treeViewObjs.EndUpdate();
            ShowMaps();
        }
    }
}
