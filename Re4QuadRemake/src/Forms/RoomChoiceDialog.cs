using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor
{
    internal sealed class RoomChoiceDialog : Form
    {
        private readonly CheckedListBox choices;
        private readonly Func<int[], string> preview;
        private readonly Label summary;
        private readonly PowerLib.WinForms.Controls.XButton apply;
        private readonly bool allowEmpty;

        public int[] Chosen => choices.CheckedIndices.Cast<int>().ToArray();

        public RoomChoiceDialog(string title, string[] labels, IEnumerable<int> selected,
            Func<int[], string> preview, bool allowEmpty = false, int maximumChoices = int.MaxValue)
        {
            this.preview = preview;
            this.allowEmpty = allowEmpty;
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(630, 400);
            MinimumSize = new Size(480, 270);
            ShowInTaskbar = false;

            choices = new CheckedListBox
            {
                Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, HorizontalScrollbar = true
            };
            choices.Items.AddRange(labels);
            foreach (int i in selected) choices.SetItemChecked(i, true);
            choices.ItemCheck += (sender, args) =>
            {
                int[] next = Chosen.Where(i => i != args.Index).Concat(args.NewValue == CheckState.Checked ? new[] { args.Index } : Array.Empty<int>()).ToArray();
                if (next.Length > maximumChoices)
                {
                    args.NewValue = args.CurrentValue;
                    return;
                }
                UpdateSummary(next);
            };

            summary = new Label { Dock = DockStyle.Top, Height = 62, Padding = new Padding(8) };
            apply = PresetUi.AutoButton(Lang.T("Apply"), () => DialogResult = DialogResult.OK, true);
            var cancel = PresetUi.AutoButton(Lang.T("Cancel"), () => DialogResult = DialogResult.Cancel);
            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = 42, Padding = new Padding(4) };
            footer.Controls.Add(cancel);
            footer.Controls.Add(apply);

            Controls.Add(choices);
            Controls.Add(summary);
            Controls.Add(footer);
            PresetUi.SetKeys(this, null, () => DialogResult = DialogResult.Cancel);
            UpdateSummary(Chosen);
            if (Globals.DarkMode) DarkMode.Apply(this);
            else DarkMode.ApplyLight(this);
        }

        private void UpdateSummary(int[] selected)
        {
            summary.Text = preview(selected);
            apply.Enabled = allowEmpty || selected.Length != 0;
        }
    }
}
