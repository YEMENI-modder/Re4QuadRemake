using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using OpenTK;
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
    // Edit Map Mode: the Map menu and the same tools in the right click menu of the SMD objects.
    public partial class MainForm
    {
        private ToolStripMenuItem menuMap;
        private ToolStripItem treeMenuMapSeparator, treeMenuMapModel;
        private ToolStripMenuItem treeMenuMapTools;
        private readonly Dictionary<ushort, ModelEditorForm> modelEditors = new Dictionary<ushort, ModelEditorForm>();

        #region menus

        private void InitMapMenu()
        {
            menuMap = new ToolStripMenuItem(Lang.GetText(eLang.menuMap)) { Name = "menuMap" };
            AddMapItem(menuMap, eLang.MapNew, NewMap);
            AddMapItem(menuMap, eLang.MapOpenAnother, () => OpenAnotherMap());
            menuMap.DropDownItems.Add(new ToolStripSeparator());
            AddMapItem(menuMap, eLang.MapAddShape, AddMapShape);
            AddMapItem(menuMap, eLang.MapImportObj, ImportMapObj);
            AddMapItem(menuMap, eLang.MapImportSmd, ImportMapSmd);
            AddMapItem(menuMap, eLang.MapExportAll, () => ExportMapObj(false));
            menuMap.DropDownItems.Add(new ToolStripSeparator());
            AddMapItem(menuMap, eLang.PartMode, () => SetPartMode(!SmdParts.On));
            AddMapObjectItems(menuMap);
            menuMap.DropDownItems.Add(new ToolStripSeparator());
            AddMapItem(menuMap, eLang.MapTextures, ShowMapTextures);
            AddMapItem(menuMap, eLang.MapPlayMotion, () => PlaySmdMotion(!Globals.PlaySmdMotion));
            AddMapItem(menuMap, eLang.MapCheckMenu, CheckMap);
            AddMapItem(menuMap, eLang.MapCleanMenu, CleanMap);
            menuMap.Visible = false;
            menuStripMenu.Items.Add(menuMap);
            InitSmdMotionMenu();
        }

        private static void AddMapItem(ToolStripMenuItem menu, eLang text, Action click)
        {
            var item = new ToolStripMenuItem(Lang.GetText(text)) { Name = "menu" + text };
            item.Click += (s, e) => click();
            menu.DropDownItems.Add(item);
        }

        private void AddMapObjectItems(ToolStripMenuItem menu)
        {
            AddMapItem(menu, eLang.ModelEditor, EditMapModel);
            AddMapItem(menu, eLang.MapCopyTo, () => SendToMap(false));
            AddMapItem(menu, eLang.MapMoveTo, () => SendToMap(true));
            AddMapItem(menu, eLang.MapPivot, SetMapPivot);
            AddMapItem(menu, eLang.MapApply, () => OnMapObjects(eLang.MapApplyAsk, MapTools.ApplyTransform));
            AddMapItem(menu, eLang.MapUnique, () => OnMapObjects(null, (f, id) => MapTools.MakeUnique(f, id)));
            AddMapItem(menu, eLang.MapSeparateMaterial, () => SeparateMapObject(true));
            AddMapItem(menu, eLang.MapSeparateLoose, () => SeparateMapObject(false));
            AddMapItem(menu, eLang.MapJoin, JoinMapObjects);
            AddMapItem(menu, eLang.MapCollision, AddMapCollision);
            AddMapItem(menu, eLang.MapExportSelected, () => ExportMapObj(true));
        }

        /// <summary>Doors, lifts, traps...: what the game moves (Type 09 / 0D). In the map menu and in View > SMX Options, for both modes.</summary>
        private void PlaySmdMotion(bool on)
        {
            Globals.PlaySmdMotion = on;
            SmdMotion.Restart();
            ((ToolStripMenuItem)menuMap.DropDownItems["menu" + eLang.MapPlayMotion]).Checked = on;
            if (toolStripMenuItemPlaySmdMotion.Checked != on) toolStripMenuItemPlaySmdMotion.Checked = on;
            glControl.Invalidate();
            if (on && !restoringShowOptions && DataBase.FileSMD != null && SmdEditor.CountMotions((int)RoomOfOpenMap()) == 0)
                MapMessage(string.Format(Lang.GetText(eLang.MapNoMotion), "r" + RoomOfOpenMap().ToString("x3")), MessageBoxIcon.Information);
        }

        private ToolStripMenuItem toolStripMenuItemPlaySmdMotion;

        private void InitSmdMotionMenu()
        {
            toolStripMenuItemPlaySmdMotion = InsertMenuItemAfter(toolStripMenuItemEnableSmxMotion, "toolStripMenuItemPlaySmdMotion", eLang.MapPlayMotion, null);
            toolStripMenuItemPlaySmdMotion.CheckOnClick = true;
            toolStripMenuItemPlaySmdMotion.Click += (s, e) => PlaySmdMotion(toolStripMenuItemPlaySmdMotion.Checked);
        }

        /// <summary>Texts of a language that was loaded after the menus were made.</summary>
        private void UpdateMapMenuTexts()
        {
            menuMap.Text = Lang.GetText(eLang.menuMap);
            toolStripMenuItemPlaySmdMotion.Text = Lang.GetText(eLang.MapPlayMotion);
            UpdatePartsBar();
            foreach (ToolStripItem item in menuMap.DropDownItems.Cast<ToolStripItem>().Concat(treeMenuMapTools == null ? Enumerable.Empty<ToolStripItem>() : treeMenuMapTools.DropDownItems.Cast<ToolStripItem>()))
            {
                eLang text;
                if (item is ToolStripMenuItem && Enum.TryParse(item.Name.Substring(4), out text)) item.Text = Lang.GetText(text);
            }
        }

        private void InitMapTreeMenu()
        {
            treeMenu.Items.Add(treeMenuMapSeparator = new ToolStripSeparator());
            treeMenuMapModel = treeMenu.Items.Add("", null, (s, e) => EditMapModel());
            treeMenuMapTools = new ToolStripMenuItem();
            AddMapObjectItems(treeMenuMapTools);
            treeMenuMapTools.DropDownItems.RemoveAt(0); // already above
            treeMenu.Items.Add(treeMenuMapTools);
        }

        private void UpdateMapTreeMenu(Object3D node)
        {
            treeMenuMapSeparator.Visible = treeMenuMapModel.Visible = treeMenuMapTools.Visible = node.Group == GroupType.SMD;
            treeMenuMapModel.Text = Lang.GetText(eLang.ModelEditor);
            treeMenuMapTools.Text = Lang.GetText(eLang.menuMap);
        }

        #endregion

        #region helpers

        private static List<ushort> SelectedMapObjects()
        {
            if (DataBase.FileSMD == null) return new List<ushort>();
            var ids = DataBase.SelectedNodes.Values.OfType<Object3D>().Where(o => o.Group == GroupType.SMD && DataBase.FileSMD.Lines.ContainsKey(o.ObjLineRef)).OrderBy(o => o.Index).Select(o => o.ObjLineRef).ToList();
            // the one that was clicked last is the main one
            var last = DataBase.LastSelectNode as Object3D;
            if (last != null && last.Group == GroupType.SMD && ids.Remove(last.ObjLineRef)) ids.Insert(0, last.ObjLineRef);
            return ids;
        }

        private bool NeedMap()
        {
            if (DataBase.FileSMD != null) return true;
            MapMessage(Lang.GetText(eLang.MapErrorNoFile), MessageBoxIcon.Information);
            return false;
        }

        private bool NeedMapObjects(out List<ushort> ids)
        {
            ids = SelectedMapObjects();
            if (!NeedMap()) return false;
            if (ids.Count > 0) return true;
            MapMessage(Lang.GetText(eLang.MapSelectFirst), MessageBoxIcon.Information);
            return false;
        }

        private static void MapMessage(string text, MessageBoxIcon icon) { MessageBox.Show(text, Lang.GetText(eLang.menuMap), MessageBoxButtons.OK, icon); }

        /// <summary>Runs a change of the map as one step of Ctrl+Z. What a failed one already did is taken back.</summary>
        private bool RunMapChange(Action change)
        {
            object before = UndoManager.Latest;
            string problem = null;
            using (UndoManager.Track(new[] { GroupType.SMD, GroupType.SMX, GroupType.SAT, GroupType.EAT }))
            {
                try { change(); }
                catch (Exception ex) { problem = ex is MapException ? ex.Message : ex.GetType().Name + ": " + ex.Message; }
            }
            if (problem != null && !ReferenceEquals(before, UndoManager.Latest)) UndoManager.Undo();
            treeViewObjs.Refresh();
            propertyGridObjs.Refresh();
            UpdatePartsBar();
            glControl.Invalidate();
            if (problem != null) MapMessage(problem, MessageBoxIcon.Warning);
            return problem == null;
        }

        private void SelectMapObjects(List<Object3D> nodes)
        {
            if (nodes.Count == 0) return;
            treeViewObjs.SelectedNodes = null;
            treeViewObjs.SelectedNodes = nodes.ToDictionary(n => n.HashCodeID, n => (TreeNode)n);
            nodes[nodes.Count - 1].EnsureVisible();
            treeViewObjs_AfterSelect(treeViewObjs, new TreeViewEventArgs(nodes[nodes.Count - 1]));
            treeViewObjs.Refresh();
            glControl.Invalidate();
        }

        /// <summary>In front of the camera, on the ground when there is one. Game units.</summary>
        private Vector3 PlaceForNewObject()
        {
            Vector3 p = (camera.Position + camera.Front * 40f) * 100f;
            p.Y = SmdEditor.HasGround ? SmdEditor.DropToGround(p, null) : 0f;
            return new Vector3((float)Math.Round(p.X / 100) * 100, p.Y, (float)Math.Round(p.Z / 100) * 100);
        }

        private void OnMapObjects(eLang? question, Action<File_SMD_Group, ushort> change)
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            // the game turns these around with values that fit the old model
            if (question.HasValue && ids.Any(DataBase.FileSMD.IsScripted) && MessageBox.Show(Lang.GetText(question.Value), Lang.GetText(eLang.menuMap), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            RunMapChange(() => { foreach (ushort id in ids) change(DataBase.FileSMD, id); });
        }

        #endregion

        #region new map, shapes, import and export

        internal static uint RoomOfOpenMap()
        {
            Match m = Regex.Match(Globals.FilePathSMD ?? "", @"[\\/_]r([0-9a-f])([0-9a-f]{2})(?![0-9a-f])", RegexOptions.IgnoreCase);
            return m.Success ? Convert.ToUInt32(m.Groups[1].Value + m.Groups[2].Value, 16) : DataBase.FileSMD == null ? 0x303 : DataBase.FileSMD.MainPackId & 0xFFF;
        }

        private void NewMap()
        {
            File_SMD_Group old = DataBase.FileSMD;
            bool canKeep = old != null;
            var dialog = new MapDialog(eLang.MapNew, eLang.MapCreate);
            using (dialog)
            {
                TextBox room = dialog.Input(eLang.MapRoom, "r" + RoomOfOpenMap().ToString("x3"));
                Re4QuadExtremeEditor.src.Controls.XToggle keep = canKeep ? dialog.Toggle(eLang.MapKeepScripted, true) : null;
                var floor = dialog.Toggle(eLang.MapWithFloor, true);
                NumericUpDown size = dialog.Number(eLang.MapFloorSize, 20, 1, 1000);
                dialog.Note(Lang.GetText(canKeep ? eLang.MapNewKeepNote : eLang.MapNewNote), !canKeep);
                if (!dialog.Ask(this)) return;
                Match m = Regex.Match(room.Text.Trim(), "^r?([0-9a-f]{1,3})$", RegexOptions.IgnoreCase);
                if (!m.Success) { MapMessage(Lang.GetText(eLang.MapErrorRoom), MessageBoxIcon.Warning); return; }
                uint pack = TexturePack.RoomPrefix | Convert.ToUInt32(m.Groups[1].Value, 16);

                if (keep != null && keep.Checked)
                {
                    RunMapChange(() =>
                    {
                        MapTools.CheckWritable(old);
                        MapTools.KeepOnlyScripted(old);
                        int a, b;
                        MapCheck.Clean(old, out a, out b);
                        if (floor.Checked) AddFloor(old, (float)size.Value);
                    });
                    TreeViewUpdateSelecteds();
                    return;
                }
                if (old != null) { TreeViewUpdateSelecteds(); OpenMaps.Add(); } // the open one stays open beside it
                else if (!MapTextureForm.MayLeavePack(this)) return;
                FileManager.NewFileSMD(pack);
                Globals.FilePathSMD = null;
                MapTextures.SetPack(null);
                TreeViewUpdateSelecteds();
                ShowMaps();
                if (floor.Checked) RunMapChange(() => AddFloor(DataBase.FileSMD, (float)size.Value));
                glControl.Invalidate();
            }
        }

        private static void AddFloor(File_SMD_Group f, float meters)
        {
            float size = meters * MapTools.Meter;
            byte texture = f.TextureLists.Count > 0 && f.TextureLists[0].Count > 0 ? (byte)0 : SmdPart.NoTexture;
            MapTools.AddObject(f, MapShapes.Make(MapShape.Floor, size, 0, size, Math.Max(1, (int)(meters / 4)), 2 * MapTools.Meter, texture), Vector3.Zero);
        }

        private static readonly eLang[] ShapeNames = { eLang.MapShapeFloor, eLang.MapShapeWall, eLang.MapShapeWallDoor, eLang.MapShapeBox, eLang.MapShapeRoom, eLang.MapShapeStairs, eLang.MapShapeRamp, eLang.MapShapeCylinder };
        // width, height, depth, steps
        private static readonly decimal[][] ShapeSizes =
        {
            new decimal[] { 10, 0, 10, 4 }, new[] { 4, 3, 0.2m, 1 }, new[] { 4, 3, 0.2m, 1 }, new decimal[] { 1, 1, 1, 1 },
            new decimal[] { 8, 3, 8, 1 }, new decimal[] { 2, 3, 5, 15 }, new decimal[] { 2, 1, 4, 1 }, new[] { 0.6m, 3, 0.6m, 16 }
        };

        private void AddMapShape()
        {
            if (!NeedMap()) return;
            SmdTexture texture = null;
            using (var dialog = new MapDialog(eLang.MapAddShape, eLang.MapAdd))
            {
                ComboBox shape = dialog.Choice(eLang.MapShapeKind, 0, ShapeNames);
                NumericUpDown width = dialog.Number(eLang.MapWidth, 10, 0.01m, 1000), height = dialog.Number(eLang.MapHeight, 0, 0, 1000), depth = dialog.Number(eLang.MapDepth, 10, 0.01m, 1000);
                NumericUpDown steps = dialog.Number(eLang.MapSteps, 4, 1, 128, 0), tile = dialog.Number(eLang.MapTile, 2, 0.01m, 1000);
                PowerLib.WinForms.Controls.XButton pick = null;
                pick = dialog.Button(eLang.ModelTexture, Lang.GetText(eLang.MapTextureNone), (s, e) =>
                {
                    using (var window = new MapTextureForm(DataBase.FileSMD, true, texture))
                    {
                        if (window.ShowDialog(dialog) != DialogResult.OK) return;
                        texture = window.Chosen;
                        pick.Text = texture.ToString();
                    }
                });
                var collision = dialog.Toggle(eLang.MapWithCollision, false);
                shape.SelectedIndexChanged += (s, e) =>
                {
                    decimal[] sizes = ShapeSizes[shape.SelectedIndex];
                    width.Value = sizes[0]; height.Value = sizes[1]; depth.Value = sizes[2]; steps.Value = sizes[3];
                };
                dialog.Note(Lang.GetText(eLang.MapShapeNote));
                if (!dialog.Ask(this)) return;

                if (collision.Checked) NeedCollisionFiles(true, true);
                Object3D node = null;
                Vector3 place = PlaceForNewObject();
                bool done = RunMapChange(() =>
                {
                    File_SMD_Group f = DataBase.FileSMD;
                    byte number = texture != null ? MapTools.TextureNumber(f, texture.Clone()) : f.TextureLists.Count > 0 && f.TextureLists[0].Count > 0 ? (byte)0 : SmdPart.NoTexture;
                    float m = MapTools.Meter;
                    SmdMesh mesh = MapShapes.Make((MapShape)shape.SelectedIndex, (float)width.Value * m, (float)height.Value * m, (float)depth.Value * m, (int)steps.Value, (float)tile.Value * m, number);
                    node = MapTools.AddObject(f, mesh, place);
                    if (collision.Checked) MakeCollision(new[] { node.ObjLineRef }, true, true, false);
                });
                if (done) SelectMapObjects(new List<Object3D> { node });
            }
        }

        private void ImportMapObj()
        {
            if (!NeedMap()) return;
            string path;
            using (var open = new OpenFileDialog { Filter = "OBJ|*.obj|All files|*.*" })
            {
                if (open.ShowDialog(this) != DialogResult.OK) return;
                path = open.FileName;
            }
            using (var dialog = new MapDialog(eLang.MapImportObj, eLang.MapImport))
            {
                bool names = false;
                try { names = File.ReadLines(path).Any(l => (l.StartsWith("g ") || l.StartsWith("o ")) && l.Contains("SMD_")); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                NumericUpDown scale = dialog.Number(eLang.MapImportScale, names ? 100 : 1000, 0.001m, 1000000, 3, 100);
                var update = dialog.Toggle(eLang.MapImportUpdate, names);
                var pivot = dialog.Toggle(eLang.MapImportPivot, true);
                var collision = dialog.Toggle(eLang.MapWithCollision, false);
                dialog.Note(Lang.GetText(eLang.MapImportNote));
                if (!dialog.Ask(this)) return;

                if (collision.Checked) NeedCollisionFiles(true, true);
                MapObj.Result result = null;
                bool done = RunMapChange(() =>
                {
                    Cursor.Current = Cursors.WaitCursor;
                    result = MapObj.Import(DataBase.FileSMD, MapObj.Read(path, (float)scale.Value), update.Checked, pivot.Checked);
                    if (collision.Checked && result.Added.Count > 0) MakeCollision(result.Added.Select(n => n.ObjLineRef), true, true, false);
                });
                if (!done) return;
                SelectMapObjects(result.Added);
                string text = string.Format(Lang.GetText(eLang.MapImportDone), result.Added.Count, result.Updated, result.Same);
                if (result.MissingImages.Count > 0) text += Environment.NewLine + Environment.NewLine + Lang.GetText(eLang.MapImportNoImages) + Environment.NewLine + string.Join(Environment.NewLine, result.MissingImages.Distinct().Take(20));
                MapMessage(text, result.MissingImages.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }

        /// <summary>"1, 4, 7-9" -> 1 4 7 8 9. Null when it cannot be read.</summary>
        private static List<ushort> ReadNumbers(string text)
        {
            var list = new List<ushort>();
            foreach (string part in text.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Match m = Regex.Match(part, @"^(\d{1,5})(?:-(\d{1,5}))?$");
                if (!m.Success) return null;
                int a = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), b = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : a;
                if (b < a || b > ushort.MaxValue) return null;
                for (int i = a; i <= b; i++) list.Add((ushort)i);
            }
            return list;
        }

        private void ImportMapSmd()
        {
            if (!NeedMap()) return;
            using (var open = new OpenFileDialog { Filter = "SMD|*.SMD|All files|*.*" })
            {
                if (open.ShowDialog(this) != DialogResult.OK) return;
                File_SMD_Group other = null;
                try { using (FileStream stream = File.OpenRead(open.FileName)) other = File_SMD_Group.Load(stream, new FileInfo(open.FileName)); }
                catch (Exception ex) { MapMessage(ex.Message, MessageBoxIcon.Warning); return; }
                if (other == null) { MapMessage(Lang.GetText(eLang.NewFormatInvalidSMD), MessageBoxIcon.Warning); return; }
                using (var dialog = new MapDialog(eLang.MapImportSmd, eLang.MapImport))
                {
                    TextBox which = dialog.Input(eLang.MapImportWhich, "");
                    var pack = dialog.Toggle(eLang.MapImportToPack, other.MainPackId != DataBase.FileSMD.MainPackId);
                    dialog.Note(string.Format(Lang.GetText(eLang.MapImportSmdNote), other.Lines.Count));
                    if (!dialog.Ask(this)) return;
                    List<ushort> ids = ReadNumbers(which.Text);
                    if (ids == null) { MapMessage(Lang.GetText(eLang.MapErrorNumbers), MessageBoxIcon.Warning); return; }
                    if (ids.Count == 0) ids = other.Lines.Keys.OrderBy(k => k).ToList();
                    List<Object3D> added = null;
                    if (RunMapChange(() => added = MapTools.ImportFrom(DataBase.FileSMD, other, ids, pack.Checked))) SelectMapObjects(added);
                }
            }
        }

        private void ExportMapObj(bool selected)
        {
            List<ushort> ids;
            if (selected) { if (!NeedMapObjects(out ids)) return; ids.Sort(); }
            else { if (!NeedMap()) return; ids = DataBase.NodeSMD.Nodes.Cast<Object3D>().Select(n => n.ObjLineRef).ToList(); }
            using (var save = new SaveFileDialog { Filter = "OBJ|*.obj", FileName = "r" + RoomOfOpenMap().ToString("x3") + (selected ? "_" + ids[0].ToString("D3") : "") + ".obj" })
            {
                if (save.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Cursor.Current = Cursors.WaitCursor;
                    MapObj.Export(DataBase.FileSMD, ids, save.FileName, true);
                    MapMessage(Lang.GetText(eLang.MapExportDone), MessageBoxIcon.Information);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { MapMessage(ex.Message, MessageBoxIcon.Warning); }
            }
        }

        #endregion

        #region objects

        private void EditMapModel()
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            ushort id = ids[0];
            try { MapTools.MeshOf(DataBase.FileSMD, id); }
            catch (MapException ex) { MapMessage(ex.Message, MessageBoxIcon.Warning); return; }
            ModelEditorForm window;
            if (modelEditors.TryGetValue(id, out window) && !window.IsDisposed) { window.Activate(); return; }
            window = new ModelEditorForm(DataBase.FileSMD, id, RunMapChange, () => glControl.Invalidate());
            window.UndoAsked += undo => RunUndoRedo(!undo);
            window.FormClosed += (s, e) => modelEditors.Remove(id);
            modelEditors[id] = window;
            window.Show(this);
        }

        private void SetMapPivot()
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            using (var dialog = new MapDialog(eLang.MapPivot, eLang.MapSet))
            {
                ComboBox x = dialog.Choice(eLang.MapPivotX, 1, eLang.MapPivotLow, eLang.MapPivotMiddle, eLang.MapPivotHigh, eLang.MapPivotTyped);
                ComboBox y = dialog.Choice(eLang.MapPivotY, 0, eLang.MapPivotLow, eLang.MapPivotMiddle, eLang.MapPivotHigh, eLang.MapPivotTyped);
                ComboBox z = dialog.Choice(eLang.MapPivotZ, 1, eLang.MapPivotLow, eLang.MapPivotMiddle, eLang.MapPivotHigh, eLang.MapPivotTyped);
                Vector3 now = Vector3.Clamp(DataBase.FileSMD.GetPosition(ids[0]) * 100f, new Vector3(-1000000), new Vector3(1000000));
                NumericUpDown px = dialog.Number(eLang.MapPivotRoomX, (decimal)now.X, -1000000, 1000000, 3, 10), py = dialog.Number(eLang.MapPivotRoomY, (decimal)now.Y, -1000000, 1000000, 3, 10), pz = dialog.Number(eLang.MapPivotRoomZ, (decimal)now.Z, -1000000, 1000000, 3, 10);
                dialog.Note(Lang.GetText(eLang.MapPivotNote));
                if (!dialog.Ask(this)) return;
                RunMapChange(() =>
                {
                    File_SMD_Group f = DataBase.FileSMD;
                    var done = new HashSet<int>();
                    foreach (ushort id in ids)
                    {
                        if (!done.Add(f.GetModelNumber(id))) continue; // the lines of one model move together
                        Vector3 low, high;
                        MapTools.MeshOf(f, id).Bounds(out low, out high);
                        // the place in the room, seen from the model
                        Vector3 typed = Vector3.TransformPosition(new Vector3((float)px.Value, (float)py.Value, (float)pz.Value), Matrix4.Invert(MapTools.MatrixOf(f, id)));
                        Func<int, float, float, float, float> at = (choice, a, b, own) => choice == 0 ? a : choice == 1 ? (a + b) / 2 : choice == 2 ? b : own;
                        MapTools.SetPivot(f, id, new Vector3(at(x.SelectedIndex, low.X, high.X, typed.X), at(y.SelectedIndex, low.Y, high.Y, typed.Y), at(z.SelectedIndex, low.Z, high.Z, typed.Z)));
                    }
                });
            }
        }

        private void SeparateMapObject(bool byMaterial)
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            var added = new List<Object3D>();
            if (RunMapChange(() => { foreach (ushort id in ids) added.AddRange(MapTools.Separate(DataBase.FileSMD, id, byMaterial)); })) SelectMapObjects(added);
        }

        private void JoinMapObjects()
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            Object3D first = DataBase.NodeSMD.Nodes.Cast<Object3D>().First(n => n.ObjLineRef == ids[0]);
            bool done = RunMapChange(() =>
            {
                treeViewObjs.SelectedNodes = null; // the joined ones leave the tree
                MapTools.Join(DataBase.FileSMD, ids);
            });
            if (done) SelectMapObjects(new List<Object3D> { first });
        }

        private static int MakeCollision(IEnumerable<ushort> ids, bool sat, bool eat, bool box)
        {
            int count = 0;
            List<ushort> list = ids.ToList();
            if (sat) count += MapTools.AddCollision(DataBase.FileSMD, list, false, box, 0, 0, 0);
            if (eat) count += MapTools.AddCollision(DataBase.FileSMD, list, true, box, 0, 0, 0);
            return count;
        }

        /// <summary>A map without collision files gets empty ones, outside of the step of Ctrl+Z.</summary>
        private static void NeedCollisionFiles(bool sat, bool eat)
        {
            if (sat && DataBase.FileSAT == null) FileManager.NewFileCollision(false);
            if (eat && DataBase.FileEAT == null) FileManager.NewFileCollision(true);
        }

        private void AddMapCollision()
        {
            List<ushort> ids;
            if (!NeedMapObjects(out ids)) return;
            using (var dialog = new MapDialog(eLang.MapCollision, eLang.MapAdd))
            {
                ComboBox shape = dialog.Choice(eLang.MapCollisionShape, 0, eLang.MapCollisionExact, eLang.MapCollisionBox);
                var sat = dialog.Toggle(eLang.MapCollisionSat, true);
                var eat = dialog.Toggle(eLang.MapCollisionEat, true);
                dialog.Note(Lang.GetText(eLang.MapCollisionNote));
                if (!dialog.Ask(this) || !(sat.Checked || eat.Checked)) return;
                NeedCollisionFiles(sat.Checked, eat.Checked);
                int count = 0;
                if (RunMapChange(() => count = MakeCollision(ids, sat.Checked, eat.Checked, shape.SelectedIndex == 1))) MapMessage(string.Format(Lang.GetText(eLang.MapCollisionDone), count), MessageBoxIcon.Information);
            }
        }

        #endregion

        #region textures, check, save

        private void ShowMapTextures()
        {
            if (!NeedMap()) return;
            using (var window = new MapTextureForm(DataBase.FileSMD, false, null)) window.ShowDialog(this);
            glControl.Invalidate();
        }

        private void CheckMap()
        {
            if (!NeedMap()) return;
            Cursor.Current = Cursors.WaitCursor;
            List<string> problems = MapCheck.Problems(DataBase.FileSMD, 25);
            MapMessage(problems.Count == 0 ? Lang.GetText(eLang.MapCheckOk) : string.Join(Environment.NewLine, problems), problems.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void CleanMap()
        {
            if (!NeedMap()) return;
            int models = 0, textures = 0;
            if (RunMapChange(() => MapCheck.Clean(DataBase.FileSMD, out models, out textures))) MapMessage(string.Format(Lang.GetText(eLang.MapCleanDone), models, textures), MessageBoxIcon.Information);
        }

        #endregion
    }
}
