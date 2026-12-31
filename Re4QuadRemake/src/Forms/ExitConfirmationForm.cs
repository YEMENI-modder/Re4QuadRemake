using System;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    public partial class ExitConfirmationForm : Form
    {
        private readonly Re4QuadExtremeEditor.src.Controls.XToggle rememberSession;
        public bool RememberSession => rememberSession.Checked;

        public ExitDialogResult Result { get; private set; } = ExitDialogResult.Cancel;

        private readonly Re4QuadExtremeEditor.src.Controls.XToggle saveOtherMaps;
        public bool SaveOtherMaps => saveOtherMaps != null && saveOtherMaps.Checked;

        /// <param name="otherMaps">Names of the maps that are open but not on the screen; the option is only there with them.</param>
        public ExitConfirmationForm(bool isProjectActive, bool rememberThisSession, string otherMaps = null)
        {
            InitializeComponent();

            rememberSession = AddToggle(Lang.T("Remember this session"), buttonCancel.Bottom + 8, rememberThisSession);
            // off every time: Save All is for the map on the screen
            if (!string.IsNullOrEmpty(otherMaps)) saveOtherMaps = AddToggle(Lang.T("Save All also saves the other open maps: {0}", otherMaps), rememberSession.Bottom + 8, false);

            buttonSaveProject.Enabled = isProjectActive;

            buttonSaveProject.Click += ButtonSaveProject_Click;
            buttonSaveAll.Click += ButtonSaveAll_Click;
            buttonQuitWithoutSaving.Click += ButtonQuitWithoutSaving_Click;
            buttonCancel.Click += ButtonCancel_Click;

            this.Load += ExitConfirmationForm_Load;
        }

        private Re4QuadExtremeEditor.src.Controls.XToggle AddToggle(string text, int top, bool on)
        {
            var toggle = new Re4QuadExtremeEditor.src.Controls.XToggle
            {
                Size = new System.Drawing.Size(44, 22),
                Left = buttonSaveProject.Left,
                Top = top,
                Checked = on,
                TabIndex = buttonCancel.TabIndex + 1,
            };
            Controls.Add(toggle);
            // a long list of maps goes on in the next line
            var label = new Label
            {
                AutoSize = true, UseMnemonic = false, Text = text, Location = new System.Drawing.Point(toggle.Right + 8, top + 4),
                MaximumSize = new System.Drawing.Size(ClientSize.Width - toggle.Right - 16, 0)
            };
            label.Click += (s, e) => toggle.Checked = !toggle.Checked;
            Controls.Add(label);
            ClientSize = new System.Drawing.Size(ClientSize.Width, Math.Max(toggle.Bottom, label.Bottom) + 9);
            return toggle;
        }

        private void ExitConfirmationForm_Load(object sender, EventArgs e)
        {
            if (Globals.DarkMode)
            {
                DarkMode.Apply(this);
            }
        }

        private void ButtonSaveProject_Click(object sender, EventArgs e)
        {
            Result = ExitDialogResult.SaveProject;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void ButtonSaveAll_Click(object sender, EventArgs e)
        {
            Result = ExitDialogResult.SaveAll;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void ButtonQuitWithoutSaving_Click(object sender, EventArgs e)
        {
            Result = ExitDialogResult.QuitWithoutSaving;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            Result = ExitDialogResult.Cancel;
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
