using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>"Type 6 to Camera": lists every LIT light of type 6; the checked ones follow the camera in Show In Game.</summary>
    public class LitCameraLightsForm : Form
    {
        private readonly CheckedListBox list = new CheckedListBox();
        private readonly List<ushort> ids = new List<ushort>();

        /// <summary>Internal ids of the lights that are checked when the dialog is closed with OK.</summary>
        public HashSet<ushort> CheckedIds { get; private set; } = new HashSet<ushort>();

        public LitCameraLightsForm(IList<KeyValuePair<ushort, string>> lights, ICollection<ushort> alreadyBound)
        {
            Text = Lang.GetText(eLang.LitType6CameraTitle);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(420, 340);

            Label hint = new Label
            {
                Text = lights.Count == 0 ? Lang.GetText(eLang.LitType6CameraEmpty) : Lang.GetText(eLang.LitType6CameraHint),
                Left = 12, Top = 10, Width = 396, Height = 58
            };
            list.Left = 12; list.Top = 72; list.Width = 396; list.Height = 220;
            list.CheckOnClick = true;
            foreach (var kv in lights)
            {
                ids.Add(kv.Key);
                list.Items.Add(kv.Value, alreadyBound != null && alreadyBound.Contains(kv.Key));
            }

            PowerLib.WinForms.Controls.XButton ok = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.buttonOK), Location = new Point(232, 300), Size = new Size(84, 28), RoundedRectangleCornerRadius = 6
            };
            PowerLib.WinForms.Controls.XButton cancel = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.buttonCancel), Location = new Point(324, 300), Size = new Size(84, 28), RoundedRectangleCornerRadius = 6
            };
            ok.Click += (s, e) =>
            {
                CheckedIds = new HashSet<ushort>();
                foreach (int index in list.CheckedIndices) CheckedIds.Add(ids[index]);
                DialogResult = DialogResult.OK;
            };
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; };
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; };
            Controls.AddRange(new Control[] { hint, list, ok, cancel });

            if (Globals.DarkMode) { DarkMode.Apply(this); }
        }
    }
}
