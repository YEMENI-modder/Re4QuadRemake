using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;
using A = Re4QuadExtremeEditor.src.Class.Files.File_ANM_Group;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private Form anmTimeline;
        private ListView anmSteps;
        private TrackBar anmScrubber;
        private Label anmTime;
        private bool syncingAnmPreview;

        private void OpenAnmTimeline()
        {
            if (anmTimeline != null && !anmTimeline.IsDisposed)
            {
                anmTimeline.Activate();
                return;
            }

            Globals.PlayAnm = false;
            if (playAnmMenu != null) playAnmMenu.Checked = false;
            AnmPlayer.Restart();
            anmTimeline = new Form { Text = Lang.T("ANM6 Timeline"), ClientSize = new Size(860, 355),
                MinimumSize = new Size(700, 300), ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            anmTimeline.Controls.Add(layout);
            var transport = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
            var authoring = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            layout.Controls.Add(transport);
            anmSteps = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false };
            foreach (var column in new[] { (Lang.T("Start tick"), 80), (Lang.T("Duration"), 80), (Lang.T("Track"), 345), (Lang.T("Sequence"), 170) })
                anmSteps.Columns.Add(column.Item1, column.Item2);
            PresetUi.StyleHeader(anmSteps);
            anmSteps.DoubleClick += (s, e) =>
            {
                if (anmSteps.SelectedItems.Count == 0) return;
                uint id = (uint)anmSteps.SelectedItems[0].Tag;
                byte[] track = DataBase.FileANM?.Find(id);
                if (track == null) return;
                ushort key = DataBase.FileANM.Lines.First(pair => ReferenceEquals(pair.Value, track)).Key;
                NavigateToLinkedEntry(DataBase.NodeANM.Nodes[key.ToString()] as Object3D);
                Activate();
            };
            layout.Controls.Add(anmSteps);
            anmScrubber = new TrackBar { Dock = DockStyle.Top, Maximum = 60, TickStyle = TickStyle.None, AutoSize = true };
            anmScrubber.Scroll += (s, e) =>
            {
                var record = SelectedAnmRecord(out bool reverse, out _);
                if (record == null) return;
                AnmPlayer.Scrub(record, reverse, anmScrubber.Value);
                glControl.Invalidate();
            };
            layout.Controls.Add(anmScrubber);
            layout.Controls.Add(authoring);

            void AddButton(FlowLayoutPanel row, string label, Action click)
            {
                row.Controls.Add(PresetUi.AutoButton(Lang.T(label), () => { click(); glControl.Invalidate(); }));
            }

            AddButton(transport, "Play / Resume", () =>
            {
                var record = SelectedAnmRecord(out bool reverse, out _);
                AnmPlayer.Start(record, reverse, true);
            });
            AddButton(transport, "Pause", AnmPlayer.Pause);
            AddButton(transport, "Reset preview", AnmPlayer.Restart);
            AddButton(transport, "Fire selected Type 0F", FireAnmController);
            anmTime = new Label { Anchor = AnchorStyles.Left, AutoSize = true, Padding = new Padding(4) };
            transport.Controls.Add(anmTime);
            AddButton(authoring, "Attachments...", EditAnmAttachments);
            AddButton(authoring, "Open / Close", () => CreateAnmControllers(0, 0));
            AddButton(authoring, "Restart / Stop", () => CreateAnmControllers(1, 2));
            AddButton(authoring, "Resume / Pause", () => CreateAnmControllers(3, 4));
            AddButton(authoring, "Validate ANM6", () =>
            {
                string problem = DataBase.FileANM == null ? Lang.T("Open or create an ANM file first.") : DataBase.FileANM.CheckAll();
                MessageBox.Show(problem ?? Lang.T("The ANM6 records passed validation."), Lang.T("ANM6 Timeline"), MessageBoxButtons.OK);
            });

            var timer = new System.Windows.Forms.Timer { Interval = 33 };
            timer.Tick += (s, e) => RefreshAnmTimeline();
            anmTimeline.FormClosed += (s, e) =>
            {
                timer.Dispose();
                AnmPlayer.Restart();
                glControl.Invalidate();
            };
            if (Globals.DarkMode) DarkMode.Apply(anmTimeline);
            anmTimeline.Show(this);
            timer.Start();
            RefreshAnmTimeline();
        }

        private byte[] SelectedAnmRecord(out bool reverse, out ushort command) =>
            AnmPlayer.RecordFor(DataBase.LastSelectNode as Object3D, out reverse, out command);

        private void RefreshAnmTimeline()
        {
            if (syncingAnmPreview) return;
            syncingAnmPreview = true;
            try
            {
                var record = SelectedAnmRecord(out bool reverse, out _);
                A file = DataBase.FileANM;
                var sequence = record == null ? null : file?.Sequence(record);
                double tick = 0;
                var values = new List<(uint Id, string Time, string Duration, string Name, string Role)>();
                if (sequence != null)
                {
                    uint loop = A.U32(record, A.LoopStart);
                    foreach (var group in sequence)
                    {
                        for (int i = 0; i < group.Count; i++)
                        {
                            byte[] track = group[i];
                            uint id = A.U16(track, A.ID);
                            values.Add((id, tick.ToString("0.##"), A.F(track, A.Duration).ToString("0.##"), A.Label(track),
                                i != 0 ? Lang.T("Parallel") : id == loop ? Lang.T("Loop starts here") : Lang.T("Step")));
                        }
                        tick += group.Max(track => A.F(track, A.Duration));
                    }
                }
                else values.Add((0, "", "", record == null ? Lang.T("Select an ANM record or a Type 0F controller.") :
                    Lang.T("The animation has an unresolved or circular link."), ""));

                if (anmSteps.Items.Count != values.Count || values.Where((value, i) =>
                    !anmSteps.Items[i].SubItems.Cast<ListViewItem.ListViewSubItem>().Select(item => item.Text)
                        .SequenceEqual(new[] { value.Time, value.Duration, value.Name, value.Role })).Any())
                {
                    anmSteps.BeginUpdate();
                    anmSteps.Items.Clear();
                    foreach (var row in values)
                        anmSteps.Items.Add(new ListViewItem(new[] { row.Time, row.Duration, row.Name, row.Role }) { Tag = row.Id });
                    anmSteps.EndUpdate();
                }

                double end = record == null ? 0 : AnmPlayer.EndTick(file, record, reverse);
                double shownEnd = double.IsPositiveInfinity(end) ? Math.Max(tick * 2, AnmPlayer.Position + tick) : end;
                anmScrubber.Maximum = Math.Max(1, (int)Math.Min(int.MaxValue, Math.Ceiling(double.IsNaN(shownEnd) ? 0 : shownEnd)));
                anmScrubber.Value = (int)Math.Min(anmScrubber.Maximum, Math.Max(0, AnmPlayer.Position));
                anmScrubber.Enabled = sequence != null;
                anmTime.Text = record == null ? "" : Lang.T("{0:0.0} ticks", AnmPlayer.Position) +
                    (DataBase.SelectedRoom?.HasAnmModel(record[A.Model], record[A.Target] == 1) == true ? "" : "  " + Lang.T("The room on screen does not have this model. Load it from its SMD."));
                if (AnmPlayer.Moving) glControl.Invalidate();
            }
            finally { syncingAnmPreview = false; }
        }

        private void FireAnmController()
        {
            if (!(DataBase.LastSelectNode is Object3D selected) || selected.Group != GroupType.AEV) return;
            byte[] record = SelectedAnmRecord(out bool reverse, out ushort command);
            if (record == null) return;
            if (command == 2 || command == 4) AnmPlayer.Pause(record);
            else AnmPlayer.Start(record, reverse, command == 3);
        }

        private void CreateAnmControllers(ushort start, ushort stop)
        {
            byte[] record = SelectedAnmRecord(out _, out _);
            if (record == null || !InAnimationBank() || DataBase.FileAEV?.GetRe4Version != Re4Version.UHD)
            {
                ShowEditStatus(Lang.T("Select an ANM record and open the room's UHD AEV bank 00."));
                return;
            }
            var file = DataBase.FileAEV;
            var used = new HashSet<int>(file.Lines.Values.Select(line => (int)line[0x36]));
            var ids = Enumerable.Range(1, 255).Concat(new[] { 0 }).Where(index => !used.Contains(index)).Take(2).ToArray();
            if (ids.Length != 2)
            {
                ShowEditStatus(Lang.T("The AEV needs two unused event indices."));
                return;
            }
            if (start == 0 && (A.U32(record, A.LoopMode) != 0 || A.U32(record, A.MotionType) != 0 ||
                A.F(record, A.StartTicks) != 0 || A.F(record, A.PauseTicks) != 0 || A.F(record, A.ResumeTicks) != 0))
            {
                ShowEditStatus(Lang.T("Open / Close needs a one-way move or rotate graph without loops, swings or playback ramps."));
                return;
            }

            ushort animation = A.U16(record, A.ID);
            Object3D template = DataBase.LastSelectNode as Object3D;
            byte[] templateLine = template?.Group == GroupType.AEV && file.Lines.TryGetValue(template.ObjLineRef, out var current) ? current : null;
            var controllers = new Object3D[2];
            string action = start == 0 ? "Create Open / Close" : start == 1 ? "Create Restart / Stop" : "Create Resume / Pause";
            using (UndoManager.Track(new[] { GroupType.AEV }, Lang.T(action)))
            {
                for (int i = 0; i < controllers.Length; i++)
                {
                    ushort lineId = file.ChangeAmountMethods.AddNewLineID();
                    byte[] line = file.Lines[lineId];
                    if (templateLine != null) Array.Copy(templateLine, 4, line, 4, 0x30);
                    else
                    {
                        float x = camera.Position.X * 100f + i * 1200f;
                        float z = camera.Position.Z * 100f;
                        A.SetF(line, 8, camera.Position.Y * 100f - 350f);
                        A.SetF(line, 0x0C, 550f);
                        for (int corner = 0; corner < 4; corner++)
                        {
                            A.SetF(line, 0x14 + corner * 8, x + (corner == 1 || corner == 2 ? 400f : -400f));
                            A.SetF(line, 0x18 + corner * 8, z + (corner >= 2 ? 400f : -400f));
                        }
                    }
                    line[5] = 1;
                    line[0x34] = (byte)(start == 0 && i == 1 ? 2 : 3);
                    line[0x35] = 0x0F;
                    file.Methods.SetSpecialIndex(lineId, (byte)ids[i]);
                    line[0x37] = 1;
                    line[0x38] = 8;
                    line[0x39] = 1;
                    Player7zHelp.ConvertToAnm6(line);
                    A.Set16(line, 0x6A, i == 1 && start != 0 ? (ushort)0 : animation);
                    A.Set16(line, 0x6E, start == 0 ? (ushort)(2 + i) : (ushort)0);
                    if (start == 0)
                    {
                        if (i == 1) A.Set16(line, 0x70, (ushort)ids[0]);
                    }
                    else
                    {
                        A.Set16(line, 0x76, i == 0 ? start : stop);
                        A.Set32(line, 0x78, (uint)ids[0]);
                    }
                    controllers[i] = Object3D.CreateNewInstance(GroupType.AEV, lineId);
                }
                DataBase.NodeAEV.Nodes.AddRange(controllers);
            }
            InvalidateLinkedEntries();
            NavigateToLinkedEntry(controllers[0]);
            ShowEditStatus(Lang.T("{0}. Position the two trigger zones before testing.", action));
        }

        private bool InAnimationBank() =>
            activeRoomBank?.Number == 0 || (activeRoomBank == null &&
            NumberedRoomBank(Globals.FilePathAEV, false) == 0 && NumberedRoomBank(Globals.FilePathITA, false) == 0);

        private void EditAnmAttachments()
        {
            byte[] record = SelectedAnmRecord(out _, out _);
            if (record == null || !InAnimationBank())
            {
                ShowEditStatus(Lang.T("Select an ANM record with the room's bank 00 files loaded."));
                return;
            }

            using (var dialog = new Form { Text = Lang.T("ANM6 Attachments"), ClientSize = new Size(760, 420),
                StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false })
            {
                var tabs = new TabControl { Dock = DockStyle.Fill };
                dialog.Controls.Add(tabs);
                var aev = AttachmentGrid(tabs, record, false);
                var ita = AttachmentGrid(tabs, record, true);
                var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 42, Padding = new Padding(4) };
                dialog.Controls.Add(bar);
                void Accept()
                {
                    aev.EndEdit();
                    ita.EndEdit();
                    var events = ReadAttachments(aev, false);
                    var items = ReadAttachments(ita, true);
                    if (events.Count > A.MaxAevAttachments || items.Count > A.MaxItaAttachments)
                    {
                        MessageBox.Show(Lang.T("The attachment limit is 32 AEV and 128 ITA entries."), dialog.Text, MessageBoxButtons.OK);
                        return;
                    }
                    using (UndoManager.Track(new[] { GroupType.ANM }, Lang.T("Edit ANM attachments")))
                    {
                        WriteAttachments(record, events, false);
                        WriteAttachments(record, items, true);
                    }
                    dialog.DialogResult = DialogResult.OK;
                }
                void Cancel() { dialog.DialogResult = DialogResult.Cancel; }
                bar.Controls.Add(PresetUi.AutoButton(Lang.T("Apply"), Accept, true));
                bar.Controls.Add(PresetUi.AutoButton(Lang.T("Cancel"), Cancel));
                PresetUi.SetKeys(dialog, null, Cancel);
                if (Globals.DarkMode) DarkMode.Apply(dialog);
                dialog.ShowDialog(anmTimeline);
            }
            glControl.Invalidate();
        }

        private static DataGridView AttachmentGrid(TabControl tabs, byte[] record, bool item)
        {
            var tab = new TabPage(item ? "ITA" : "AEV");
            tabs.TabPages.Add(tab);
            var grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            tab.Controls.Add(grid);
            grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = Lang.T("Follow"), FillWeight = 35 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Lang.T("Entry index"), ReadOnly = true });
            grid.Columns.Add(new DataGridViewComboBoxColumn { HeaderText = Lang.T("Mode"), DataSource = new[] { "POSITION", "TRANSFORM" } });
            if (!item)
                grid.Columns.Add(new DataGridViewComboBoxColumn { HeaderText = Lang.T("Pivot"), DataSource = new[] { "SMD", "SELF" } });

            int list = item ? A.ItaList : A.AevList;
            int count = Math.Min(A.U16(record, item ? A.ItaCount : A.AevCount), item ? A.MaxItaAttachments : A.MaxAevAttachments);
            var attached = new Dictionary<ushort, ushort>();
            for (int i = 0; i < count; i++) attached[A.U16(record, list + i * 4)] = A.U16(record, list + i * 4 + 2);
            var root = item ? DataBase.NodeITA : DataBase.NodeAEV;
            var descriptions = Objects(root).Where(node => !item || root.PropertyMethods.GetSpecialType(node.ObjLineRef) == SpecialType.T03_Items)
                .GroupBy(node => (ushort)root.PropertyMethods.ReturnSpecialIndex(node.ObjLineRef))
                .Where(group => !item || group.Key < 128)
                .ToDictionary(group => group.Key, group => group.First().AltText);
            foreach (ushort index in attached.Keys.Union(descriptions.Keys).OrderBy(id => id))
            {
                bool follow = attached.TryGetValue(index, out ushort mode);
                string name = descriptions.TryGetValue(index, out var description) ? description : Lang.T("Entry is missing");
                grid.Rows.Add(item ? new object[] { follow, $"{index:X2}  {name}", (mode & 255) == 2 ? "TRANSFORM" : "POSITION" } :
                    new object[] { follow, $"{index:X2}  {name}", (mode & 255) == 2 ? "TRANSFORM" : "POSITION", mode >> 8 == 1 ? "SELF" : "SMD" });
                grid.Rows[grid.Rows.Count - 1].Tag = index;
            }
            return grid;
        }

        private static List<(ushort Index, ushort Mode)> ReadAttachments(DataGridView grid, bool item) =>
            grid.Rows.Cast<DataGridViewRow>().Where(row => row.Cells[0].Value is bool follow && follow)
                .Select(row =>
                {
                    int mode = (string)row.Cells[2].Value == "TRANSFORM" ? 2 : 1;
                    if (!item && mode == 2 && (string)row.Cells[3].Value == "SELF") mode |= 256;
                    return ((ushort)row.Tag, (ushort)mode);
                }).ToList();

        private static void WriteAttachments(byte[] record, List<(ushort Index, ushort Mode)> entries, bool item)
        {
            int list = item ? A.ItaList : A.AevList;
            Array.Clear(record, list, 4 * (item ? A.MaxItaAttachments : A.MaxAevAttachments));
            A.Set16(record, item ? A.ItaCount : A.AevCount, (ushort)entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                A.Set16(record, list + 4 * i, entries[i].Index);
                A.Set16(record, list + 4 * i + 2, entries[i].Mode);
            }
        }
    }
}
