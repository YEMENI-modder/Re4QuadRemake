using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Newtonsoft.Json;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.JSON;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>Edits only the paths used when reopening the saved session.</summary>
    internal sealed class EditorSessionForm : Form
    {
        public EditorSession Session { get; private set; }

        public EditorSessionForm(EditorSession original)
        {
            Session = original == null ? new EditorSession() : JsonConvert.DeserializeObject<EditorSession>(JsonConvert.SerializeObject(original));
            if (Session.Maps.Count == 0) Session.Maps.Add(new Dictionary<string, string>());
            Text = Lang.T("Saved session");
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(780, 500);
            MinimumSize = new Size(560, 340);
            var fields = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(6), WrapContents = false };
            var room = new TextBox { Width = 90, Text = Session.RoomKey ?? "" };
            var source = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
            source.DataSource = Enum.GetValues(typeof(RoomModelLoadSource));
            source.SelectedItem = Session.RoomSource;
            var activeMap = new NumericUpDown { Minimum = 1, Maximum = Session.Maps.Count, Width = 50, Value = Math.Max(1, Math.Min(Session.Maps.Count, Session.ActiveMap + 1)) };
            fields.Controls.AddRange(new Control[] { LabelFor("Room key"), room, LabelFor("Room models"), source, LabelFor("Active map"), activeMap });

            var paths = new DataGridView
            {
                Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                EditMode = DataGridViewEditMode.EditOnEnter, SelectionMode = DataGridViewSelectionMode.CellSelect,
            };
            paths.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Lang.T("Scope"), FillWeight = 18, ReadOnly = true });
            paths.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Lang.T("File"), FillWeight = 12, ReadOnly = true });
            paths.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = Lang.T("Path"), FillWeight = 70 });
            AddRows(paths, Lang.T("Room files"), MainForm.EditorFileTypes.Except(OpenMaps.Formats), Session.RoomFiles);
            for (int i = 0; i < Session.Maps.Count; i++)
                AddRows(paths, Lang.T("Map") + " " + (i + 1), OpenMaps.Formats, Session.Maps[i]);

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 44, Padding = new Padding(6) };
            void ClearPaths()
            {
                room.Clear();
                Session.ViewportCamera = null;
                foreach (DataGridViewRow row in paths.Rows) row.Cells[2].Value = "";
            }
            void Accept()
            {
                paths.EndEdit();
                Session.RoomKey = room.Text.Trim();
                if (source.SelectedItem is RoomModelLoadSource roomSource) Session.RoomSource = roomSource;
                Session.ActiveMap = (int)activeMap.Value - 1;
                foreach (DataGridViewRow row in paths.Rows)
                {
                    var files = (Dictionary<string, string>)row.Tag;
                    string type = (string)row.Cells[1].Value;
                    string path = (row.Cells[2].Value as string)?.Trim().Trim('"');
                    if (string.IsNullOrWhiteSpace(path)) files.Remove(type);
                    else
                    {
                        if (files == Session.RoomFiles && files.TryGetValue(type, out string oldPath) && path != oldPath)
                            Session.FileVersions.Remove(type);
                        files[type] = path;
                    }
                }
                if (!Session.HasPaths && Session.ViewportCamera == null) Session = null;
                DialogResult = DialogResult.OK;
            }
            void Cancel() { DialogResult = DialogResult.Cancel; }
            buttons.Controls.AddRange(new Control[] { PresetUi.AutoButton(Lang.T("Cancel"), Cancel), PresetUi.AutoButton(Lang.T("OK"), Accept, true), PresetUi.AutoButton(Lang.T("Clear saved paths"), ClearPaths) });
            PresetUi.SetKeys(this, null, Cancel);

            Controls.Add(paths);
            Controls.Add(buttons);
            Controls.Add(fields);
            if (Globals.DarkMode)
            {
                DarkMode.Apply(this);
                paths.BackgroundColor = PresetUi.ListBack;
                paths.DefaultCellStyle.BackColor = PresetUi.ListBack;
                paths.DefaultCellStyle.ForeColor = PresetUi.Text;
                paths.EnableHeadersVisualStyles = false;
                paths.ColumnHeadersDefaultCellStyle.BackColor = PresetUi.ListBack;
                paths.ColumnHeadersDefaultCellStyle.ForeColor = PresetUi.Text;
            }
        }

        private static Label LabelFor(string text) => new Label { Text = Lang.T(text), AutoSize = true, Padding = new Padding(0, 4, 0, 0) };

        private static void AddRows(DataGridView grid, string scope, IEnumerable<string> types, Dictionary<string, string> paths)
        {
            foreach (string type in types)
            {
                paths.TryGetValue(type, out string path);
                grid.Rows[grid.Rows.Add(scope, type, path ?? "")].Tag = paths;
            }
        }
    }
}
