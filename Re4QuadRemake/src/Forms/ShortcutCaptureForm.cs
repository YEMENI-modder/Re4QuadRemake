using System;
using System.Drawing;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>Small dialog that captures the key combination pressed by the user (Esc cancels).</summary>
    public class ShortcutCaptureForm : Form
    {
        public Keys CapturedKeys { get; private set; }

        private readonly Label labelKeys;

        public ShortcutCaptureForm(string actionName, Keys current)
        {
            CapturedKeys = current;

            Text = Lang.GetText(eLang.ShortcutsCaptureTitle);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(420, 170);

            Label labelPrompt = new Label
            {
                AutoSize = false,
                Location = new Point(16, 14),
                Size = new Size(388, 40),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F),
                Text = string.Format(Lang.GetText(eLang.ShortcutsCapturePrompt), actionName)
            };

            labelKeys = new Label
            {
                AutoSize = false,
                Location = new Point(16, 58),
                Size = new Size(388, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.FixedSingle,
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(12F, FontStyle.Bold),
                Text = ShortcutManager.ToText(current)
            };

            PowerLib.WinForms.Controls.XButton buttonOk = new PowerLib.WinForms.Controls.XButton { Text = "OK", Location = new Point(16, 120), Size = new Size(90, 30), TabStop = false, RoundedRectangleCornerRadius = 6 };
            PowerLib.WinForms.Controls.XButton buttonRemove = new PowerLib.WinForms.Controls.XButton { Text = Lang.GetText(eLang.ShortcutsCaptureRemove), Location = new Point(116, 120), Size = new Size(180, 30), TabStop = false, RoundedRectangleCornerRadius = 6 };
            PowerLib.WinForms.Controls.XButton buttonCancel = new PowerLib.WinForms.Controls.XButton { Text = Lang.GetText(eLang.ShortcutsCaptureCancel), Location = new Point(314, 120), Size = new Size(90, 30), TabStop = false, RoundedRectangleCornerRadius = 6 };
            buttonOk.Click += (s, e) => { DialogResult = DialogResult.OK; };
            buttonCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; };
            buttonRemove.Click += (s, e) => { CapturedKeys = Keys.None; DialogResult = DialogResult.OK; };

            Controls.Add(labelPrompt);
            Controls.Add(labelKeys);
            Controls.Add(buttonOk);
            Controls.Add(buttonRemove);
            Controls.Add(buttonCancel);

            if (Globals.DarkMode)
            {
                Re4QuadExtremeEditor.src.DarkMode.Apply(this);
            }
        }

        // ProcessCmdKey sees every key first (F-keys, Alt combinations, Tab, Enter), so the dialog can capture them all.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys keyOnly = keyData & Keys.KeyCode;

            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }

            // only modifiers pressed so far: show them, wait for the real key
            if (keyOnly == Keys.ControlKey || keyOnly == Keys.ShiftKey || keyOnly == Keys.Menu || keyOnly == Keys.LWin || keyOnly == Keys.RWin)
            {
                return true;
            }

            CapturedKeys = keyData;
            labelKeys.Text = ShortcutManager.ToText(keyData);
            return true;
        }
    }
}
