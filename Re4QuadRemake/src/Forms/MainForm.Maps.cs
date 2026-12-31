using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Forms;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // Edit Map Mode: several maps open at once (the list above the tree) and objects that go from one to another.
    public partial class MainForm
    {
        private Panel panelMaps;
        private ComboBox comboBoxMaps;
        private bool fillingMaps, savingMaps;

        private void InitMapsBar()
        {
            panelMaps = new Panel { Name = "panelMaps", Dock = DockStyle.Top, Height = 34 };
            comboBoxMaps = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = AppFonts.Inter(8.25F) };
            comboBoxMaps.SelectedIndexChanged += (s, e) => { if (!fillingMaps && comboBoxMaps.SelectedItem != null) GoToMap((OpenMap)comboBoxMaps.SelectedItem); };
            var add = PresetUi.NewButton("+", 30, (s, e) => OpenAnotherMap());
            var close = PresetUi.NewButton("X", 30, (s, e) => CloseMap());
            foreach (var b in new[] { add, close }) { b.Height = 26; b.TabStop = false; }
            panelMaps.Controls.Add(comboBoxMaps);
            panelMaps.Controls.Add(add);
            panelMaps.Controls.Add(close);
            panelMaps.Resize += (s, e) =>
            {
                close.Location = new Point(panelMaps.Width - 34, 4);
                add.Location = new Point(panelMaps.Width - 68, 4);
                comboBoxMaps.SetBounds(4, 5, Math.Max(40, panelMaps.Width - 76), 24);
            };
            splitContainer2.Panel1.Controls.Add(panelMaps);
            panelMaps.SendToBack(); // docked before the tree, which fills the rest
            DarkMode.ApplyTo(panelMaps); // the window got its theme before this bar was made
            ShowMaps();
        }

        /// <summary>Names from the folder or the pack (r303), and the list above the tree.</summary>
        private void ShowMaps()
        {
            if (panelMaps == null) return;
            OpenMap active = OpenMaps.Active;
            string name = !Globals.EditMapMode ? NameOfRoom() : DataBase.FileSMD == null ? Lang.GetText(eLang.MapNameEmpty) : "r" + RoomOfOpenMap().ToString("x3"), wanted = name;
            for (int i = 2; OpenMaps.Others.Any(m => m.Name == name); i++) name = wanted + " (" + i + ")";
            if (active.Name == "" || !active.Name.StartsWith(wanted)) active.Name = name;
            comboBoxMaps.BackColor = PresetUi.ListBack;
            comboBoxMaps.ForeColor = PresetUi.Text;
            fillingMaps = true;
            comboBoxMaps.Items.Clear();
            comboBoxMaps.Items.AddRange(OpenMaps.All.Cast<object>().ToArray());
            comboBoxMaps.SelectedItem = active;
            fillingMaps = false;
        }

        private void GoToMap(OpenMap map)
        {
            if (map == OpenMaps.Active) return;
            treeViewObjs.BeginUpdate();
            try
            {
                LeaveMap();
                OpenMaps.Activate(map);
                EnterMap();
            }
            finally { treeViewObjs.EndUpdate(); }
        }

        /// <summary>Asks for an SMD and opens it beside the others. False when nothing was opened.</summary>
        private bool OpenAnotherMap()
        {
            if (!Globals.EditMapMode) return OpenAnotherRoom();
            using (var open = new OpenFileDialog { Filter = "SMD File|*.SMD|All files|*.*", Title = Lang.GetText(eLang.MapOpenAnother) })
            {
                return open.ShowDialog(this) == DialogResult.OK && OpenMapBeside(open.FileName);
            }
        }

        private bool OpenMapBeside(string path)
        {
            if (DataBase.FileSMD == null) return OpenFile(path, "SMD");
            OpenMap back = OpenMaps.Active;
            TreeViewUpdateSelecteds();
            OpenMaps.Add();
            bool done = OpenFile(path, "SMD") && DataBase.FileSMD != null;
            if (!done) OpenMaps.CloseActive(back);
            ShowMaps();
            glControl.Invalidate();
            return done;
        }

        /// <summary>An SMD while a map is open: Yes = beside it, No = instead of it. True when it was opened here already (or cancelled).</summary>
        private bool AskOpenMapBeside(string path, out bool opened)
        {
            opened = false;
            if (DataBase.FileSMD == null) return false;
            DialogResult answer = MessageBox.Show(string.Format(Lang.GetText(eLang.MapOpenHow), OpenMaps.Active.Name), Lang.GetText(eLang.menuMap), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.No) return false;
            if (answer == DialogResult.Yes) opened = OpenMapBeside(path);
            return true;
        }

        /// <summary>With more, the textures of the shared SMD of the room may not have enough places left.</summary>
        private const int ManyTextures = 200;

        /// <summary>The SMX beside the SMD belongs to it: objects cannot be moved with their settings without it.</summary>
        private void OpenSmxOf(string smd)
        {
            if (DataBase.FileSMX != null) return;
            try
            {
                string smx = Directory.GetFiles(Path.GetDirectoryName(Path.GetFullPath(smd)), Path.GetFileNameWithoutExtension(smd) + ".*").FirstOrDefault(p => p.EndsWith(".SMX", StringComparison.OrdinalIgnoreCase));
                if (smx != null) OpenFile(smx, "SMX");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        private void CloseMap()
        {
            if (!Globals.EditMapMode ? HasUnsavedFiles() : DataBase.FileSMD != null || OpenMaps.All.Count > 1)
            {
                DialogResult answer = MessageBox.Show(string.Format(Lang.GetText(eLang.MapCloseAsk), OpenMaps.Active.Name), Lang.GetText(eLang.menuMap), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel || answer == DialogResult.None) return;
                if (answer == DialogResult.Yes)
                {
                    SaveOnlyThisMap();
                    if (unsavedFiles > 0) return;
                }
            }
            CloseMapNow();
            ShowMaps();
            glControl.Invalidate();
        }

        private void CloseMapNow()
        {
            bool old = clearUndoSuppressed;
            clearUndoSuppressed = true;
            try { ClearAllFilesCore(this, EventArgs.Empty); }
            finally { clearUndoSuppressed = old; }
            TreeViewUpdateSelecteds();
            RemoveCurrentRecovery();
            Room room = DataBase.SelectedRoom;
            DataBase.SelectedRoom = null;
            if (room != null) RoomCache.Put(room.GetRoomInfo.RoomKey, room.ModelSource, room); // the cache frees it when it is not needed
            OpenMaps.CloseActive();
            EnterMap();
        }

        /// <summary>When the mode is left; the files were saved or given up already.</summary>
        private void CloseAllMaps()
        {
            while (OpenMaps.All.Count > 1) CloseMapNow();
            CloseMapNow();
            ShowMaps();
        }

        private void SaveOnlyThisMap(bool respectSelection = false)
        {
            savingMaps = true;
            try { SaveAllFiles(respectSelection); }
            finally { savingMaps = false; }
        }

        /// <summary>Option of the exit window, and before the mode is changed: the maps that are not on the screen.</summary>
        private void SaveOtherMaps(bool respectSelection)
        {
            if (savingMaps || OpenMaps.All.Count < 2) return;
            OpenMap here = OpenMaps.Active;
            int failed = unsavedFiles;
            foreach (OpenMap map in OpenMaps.Others.ToList())
            {
                GoToMap(map);
                SaveOnlyThisMap(respectSelection);
                failed += unsavedFiles;
            }
            GoToMap(here);
            unsavedFiles = failed;
        }

        /// <summary>After the SMD was saved: its new images are in the pack, which is a file of its own.</summary>
        /// <param name="ask">The SMD went somewhere else, so the files of the game are not written over without a question.</param>
        private void SaveMapFiles(bool ask)
        {
            if (DataBase.FileSMD == null || !Globals.EditMapMode && !Globals.EditMapModeAvailable) return;
            Cursor.Current = Cursors.WaitCursor;
            if (MapTextures.Pack != null && MapTextures.Pack.Changed)
            {
                if (!(ask ? MapTextureForm.MayLeavePack(this) : MapTextureForm.SavePack(this, false))) unsavedFiles++;
            }
        }

        /// <summary>Copies or moves the selected objects into another open map and goes there.</summary>
        private void SendToMap(bool move)
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            ids = DataBase.NodeSMD.Nodes.Cast<Object3D>().Select(n => n.ObjLineRef).Where(ids.Contains).ToList();
            File_SMD_Group file = DataBase.FileSMD;
            if (ids.Any(file.IsShared)) { MapMessage(string.Format(Lang.GetText(eLang.MapErrorShared), ids.First(file.IsShared)), MessageBoxIcon.Warning); return; }
            if (move && ids.Any(file.IsScripted)) { MapMessage(string.Format(Lang.GetText(eLang.MapErrorMoveScripted), ids.First(file.IsScripted)), MessageBoxIcon.Warning); return; }

            OpenMap from = OpenMaps.Active;
            if (!OpenMaps.Others.Any(m => m.Smd != null))
            {
                // the first time: the other map is chosen now
                if (MessageBox.Show(Lang.GetText(eLang.MapSendNoOther), Lang.GetText(eLang.menuMap), MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
                bool opened = OpenAnotherMap();
                GoToMap(from);
                if (!opened) return;
            }
            List<OpenMap> targets = OpenMaps.Others.Where(m => m.Smd != null).ToList();
            OpenMap to;
            using (var dialog = new MapDialog(move ? eLang.MapMoveTo : eLang.MapCopyTo, move ? eLang.MapMove : eLang.MapCopy))
            {
                ComboBox target = dialog.Choice(eLang.MapTarget, 0, targets.Select(m => m.Name).ToArray());
                dialog.Note(string.Format(Lang.GetText(eLang.MapSendNote), ids.Count));
                if (!dialog.Ask(this)) return;
                to = targets[target.SelectedIndex];
            }

            TexturePack pack = from.Pack;
            GoToMap(to);
            List<Object3D> added = null;
            int images = 0;
            bool done = RunMapChange(() =>
            {
                TexturePack mine = MapTools.EditablePack(DataBase.FileSMD);
                images = mine.Images.Count;
                added = MapTools.ImportFrom(DataBase.FileSMD, file, ids, true, pack);
                images = mine.Images.Count - images;
            });
            if (!done) { GoToMap(from); return; }
            if (move)
            {
                GoToMap(from);
                RunMapChange(() => MapTools.RemoveLines(file, ids));
                GoToMap(to);
            }
            SelectMapObjects(added);
            string text = string.Format(Lang.GetText(eLang.MapSendDone), added.Count, to.Name, images);
            int textures = DataBase.FileSMD.TextureLists[0].Count;
            if (textures > ManyTextures && MapTools.SharedTextures() < 0) text += Environment.NewLine + Environment.NewLine + string.Format(Lang.GetText(eLang.MapManyTextures), textures, File_SMD_Group.MaxTextures);
            MapMessage(text, MessageBoxIcon.Information);
        }
    }
}
