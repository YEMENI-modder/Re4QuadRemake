using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Forms;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor
{
    internal enum RoomToolMode { Search, Check, Review, Preview }

    internal sealed class RoomToolRow
    {
        public Object3D Node;
        public string Entry;
        public string Detail;
        public string Keywords;
        public Action Preview;
    }

    internal sealed class RoomToolsDialog : Form
    {
        private readonly ComboBox modes;
        private readonly TextBox query;
        private readonly ListView list;
        private readonly Label summary;
        private readonly PowerLib.WinForms.Controls.XButton goTo, play;
        private readonly Func<RoomToolMode, List<RoomToolRow>> read;
        private readonly Action<Object3D> navigate;
        private List<RoomToolRow> rows = new List<RoomToolRow>();

        public RoomToolsDialog(Func<RoomToolMode, List<RoomToolRow>> read, Action<Object3D> navigate)
        {
            this.read = read;
            this.navigate = navigate;
            Text = Lang.T("Room Tools");
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(920, 480);
            MinimumSize = new Size(660, 300);
            KeyPreview = true;
            ShowInTaskbar = false;

            var head = new TableLayoutPanel { Dock = DockStyle.Top, Height = 46, ColumnCount = 3, Padding = new Padding(6) };
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            modes = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            modes.Items.AddRange(new[] { Lang.T("Search room"), Lang.T("Room check"), Lang.T("Review changes"), Lang.T("Preview event") });
            query = new TextBox { Dock = DockStyle.Fill };
            var refresh = PresetUi.AutoButton(Lang.T("Refresh"), Reload);
            head.Controls.Add(modes);
            head.Controls.Add(query);
            head.Controls.Add(refresh);

            list = new ListView
            {
                Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
                HideSelection = false, MultiSelect = false
            };
            list.Columns.Add(Lang.T("Entry"), 340);
            list.Columns.Add(Lang.T("Details"), 545);
            PresetUi.StyleHeader(list);
            summary = new Label { Dock = DockStyle.Bottom, Height = 21, Padding = new Padding(6, 0, 0, 0) };
            goTo = PresetUi.AutoButton(Lang.T("Go to entry"), GoTo, true);
            play = PresetUi.AutoButton(Lang.T("Play preview"), () => Current?.Preview?.Invoke());
            var close = PresetUi.AutoButton(Lang.T("Close"), Close);
            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(4) };
            footer.Controls.Add(close);
            footer.Controls.Add(goTo);
            footer.Controls.Add(play);

            Controls.Add(list);
            Controls.Add(summary);
            Controls.Add(footer);
            Controls.Add(head);

            list.SelectedIndexChanged += (sender, args) => UpdateActions();
            list.DoubleClick += (sender, args) => GoTo();
            query.TextChanged += (sender, args) => ApplyFilter();
            modes.SelectedIndexChanged += (sender, args) => Reload();
            KeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Escape) Close();
                if (args.KeyCode == Keys.Enter && (query.Focused || list.Focused))
                {
                    GoTo();
                    args.SuppressKeyPress = true;
                }
            };
            if (Globals.DarkMode) DarkMode.Apply(this);
            else DarkMode.ApplyLight(this);
        }

        public void ShowMode(RoomToolMode mode)
        {
            query.Clear();
            if (modes.SelectedIndex == (int)mode) Reload();
            else modes.SelectedIndex = (int)mode;
            if (mode == RoomToolMode.Search) query.Focus();
        }

        private RoomToolRow Current => list.SelectedItems.Count == 0 ? null : list.SelectedItems[0].Tag as RoomToolRow;

        private void UpdateActions()
        {
            goTo.Enabled = Current?.Node != null;
            play.Visible = modes.SelectedIndex == (int)RoomToolMode.Preview;
            play.Enabled = Current?.Preview != null;
        }

        private void GoTo()
        {
            if (Current?.Node != null) navigate(Current.Node);
        }

        private void Reload()
        {
            if (modes.SelectedIndex < 0) return;
            rows = read((RoomToolMode)modes.SelectedIndex);
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var words = query.Text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var results = rows.Where(row => words.All(word =>
                (row.Entry + " " + row.Detail + " " + row.Keywords).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
                .Select(row => new ListViewItem(new[] { row.Entry, row.Detail }) { Tag = row }).ToArray();

            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                list.Items.AddRange(results);
                if (results.Length != 0) results[0].Selected = true;
            }
            finally { list.EndUpdate(); }
            summary.Text = results.Length == 0 && modes.SelectedIndex == (int)RoomToolMode.Check && words.Length == 0
                ? Lang.T("No issues found in the loaded files.")
                : Lang.T("{0} of {1} entries", results.Length, rows.Count);
            UpdateActions();
        }
    }
}
