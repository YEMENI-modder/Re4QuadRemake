using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Controls;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>Small window with a few fields, for the tools of the Map menu. Add the fields from top to bottom and call Ask.</summary>
    internal sealed class MapDialog : Form
    {
        private const int Side = 20, Inner = 400, FieldWidth = 170;
        private int top = 16;
        private readonly eLang action;
        private readonly List<Control> warnings = new List<Control>();

        public MapDialog(eLang title, eLang action)
        {
            this.action = action;
            Text = Lang.GetText(title);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = AppFonts.Inter(8.25F);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); else if (e.KeyCode == Keys.Enter) { e.Handled = e.SuppressKeyPress = true; DialogResult = DialogResult.OK; } };
        }

        private T Row<T>(eLang label, T field) where T : Control
        {
            Controls.Add(new Label { Text = Lang.GetText(label), AutoSize = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(Side, top, Inner - FieldWidth - 8, 26) });
            field.Location = new Point(Side + Inner - field.Width, top + (26 - field.Height) / 2);
            Controls.Add(field);
            top += 34;
            return field;
        }

        public NumericUpDown Number(eLang label, decimal value, decimal low, decimal high, int decimals = 2, decimal step = 1)
        {
            return Row(label, new NumericUpDown { DecimalPlaces = decimals, Increment = step, Minimum = low, Maximum = high, Value = Math.Max(low, Math.Min(high, value)), Width = FieldWidth });
        }

        public ComboBox Choice(eLang label, int index, params string[] items)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = FieldWidth, DropDownWidth = 260 };
            box.Items.AddRange(items);
            if (items.Length > 0) box.SelectedIndex = Math.Max(0, Math.Min(index, items.Length - 1));
            return Row(label, box);
        }

        public ComboBox Choice(eLang label, int index, params eLang[] items) { return Choice(label, index, items.Select(i => Lang.GetText(i)).ToArray()); }

        public XToggle Toggle(eLang label, bool on) { return Row(label, new XToggle { Size = new Size(44, 22), Checked = on }); }

        public TextBox Input(eLang label, string text) { return Row(label, new TextBox { Text = text, Width = FieldWidth }); }

        public PowerLib.WinForms.Controls.XButton Button(eLang label, string text, EventHandler click) { return Row(label, PresetUi.NewButton(text, FieldWidth, click)); }

        public void Note(string text, bool warning = false)
        {
            int height = TextRenderer.MeasureText(text, Font, new Size(Inner - 6, 0), TextFormatFlags.WordBreak).Height + 6;
            var label = new Label { Text = text, AutoSize = false, Bounds = new Rectangle(Side, top, Inner, height) };
            Controls.Add(label);
            if (warning) warnings.Add(label);
            top += height + 6;
        }

        public bool Ask(IWin32Window owner)
        {
            var ok = PresetUi.NewButton(Lang.GetText(action), 120, (s, e) => DialogResult = DialogResult.OK);
            var cancel = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonCancel), 100, (s, e) => Close());
            ok.Location = new Point(Side + Inner - 228, top + 6);
            cancel.Location = new Point(Side + Inner - 100, top + 6);
            Controls.Add(ok);
            Controls.Add(cancel);
            ClientSize = new Size(Inner + 2 * Side, top + 52);
            PresetUi.ApplyTheme(this);
            foreach (Control c in warnings) c.ForeColor = PresetUi.Warning;
            PresetUi.StyleButton(ok, true);
            return ShowDialog(owner) == DialogResult.OK;
        }
    }
}
