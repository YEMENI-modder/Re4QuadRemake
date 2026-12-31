using System;
using System.Drawing;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Preset;
using Re4QuadExtremeEditor.src.JSON;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Name / description / author of a preset. Used for saving a new preset and for editing an existing one;
    /// the file is written here, so DialogResult.OK means the preset is saved.
    /// </summary>
    public class PresetEditForm : Form
    {
        // the same person usually saves several presets in a row
        private static string lastAuthor = "";

        private readonly PresetEntry preset;
        private readonly bool isNew;
        private readonly TextBox textBoxName;
        private readonly TextBox textBoxDescription;
        private readonly TextBox textBoxAuthor;
        private readonly Label labelError;

        public PresetEditForm(PresetEntry preset, bool isNew)
        {
            this.preset = preset;
            this.isNew = isNew;

            Text = Lang.GetText(isNew ? eLang.PresetSaveTitle : eLang.PresetEditTitle);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = AppFonts.Inter(8.25F);
            ClientSize = new Size(420, 356);

            const int left = 20, width = 380;
            Label labelContents = new Label
            {
                Text = preset.GetSummary(),
                AutoSize = false,
                AutoEllipsis = true,
                Font = AppFonts.Inter(10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(left - 3, 12, width + 3, 28)
            };

            textBoxName = AddField(eLang.PresetFieldName, 48, 24, false);
            textBoxDescription = AddField(eLang.PresetFieldDescription, 106, 92, true);
            textBoxAuthor = AddField(eLang.PresetFieldAuthor, 232, 24, false);
            textBoxName.Text = preset.Name;
            textBoxDescription.Text = preset.Description;
            textBoxAuthor.Text = isNew ? lastAuthor : preset.Author;

            labelError = new Label { AutoSize = false, AutoEllipsis = true, Bounds = new Rectangle(left, 286, width, 18) };

            var buttonSave = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonSave), 100, ButtonSave_Click);
            var buttonCancel = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonCancel), 100, (s, e) => Close());
            buttonSave.Location = new Point(left + width - 208, 310);
            buttonCancel.Location = new Point(left + width - 100, 310);
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    Close();
                }
                else if (e.KeyCode == Keys.Enter && ActiveControl != textBoxDescription)
                {
                    e.Handled = e.SuppressKeyPress = true;
                    ButtonSave_Click(this, EventArgs.Empty);
                }
            };

            Controls.Add(labelContents);
            Controls.Add(labelError);
            Controls.Add(buttonSave);
            Controls.Add(buttonCancel);

            PresetUi.ApplyTheme(this);
            labelError.ForeColor = PresetUi.Warning;
            PresetUi.StyleButton(buttonSave, true);
            ActiveControl = textBoxName;
        }

        private TextBox AddField(eLang label, int top, int height, bool multiline)
        {
            Controls.Add(new Label { Text = Lang.GetText(label), AutoSize = true, Location = new Point(20, top) });
            TextBox box = new TextBox
            {
                Multiline = multiline,
                AcceptsReturn = multiline,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
                BorderStyle = BorderStyle.FixedSingle,
                Bounds = new Rectangle(20, top + 20, 380, height)
            };
            Controls.Add(box);
            return box;
        }

        private void ButtonSave_Click(object sender, EventArgs e)
        {
            string name = textBoxName.Text.Trim();
            if (name.Length == 0)
            {
                labelError.Text = Lang.GetText(eLang.PresetErrorNameRequired);
                textBoxName.Focus();
                return;
            }
            if (PresetFile.NameIsTaken(name, preset))
            {
                labelError.Text = Lang.GetText(eLang.PresetErrorNameTaken);
                textBoxName.Focus();
                textBoxName.SelectAll();
                return;
            }

            string oldName = preset.Name, oldDescription = preset.Description, oldAuthor = preset.Author;
            preset.Name = name;
            preset.Description = textBoxDescription.Text.Trim();
            preset.Author = textBoxAuthor.Text.Trim();
            try
            {
                PresetFile.Save(preset);
            }
            catch (Exception ex)
            {
                preset.Name = oldName;
                preset.Description = oldDescription;
                preset.Author = oldAuthor;
                labelError.Text = ex.Message;
                return;
            }

            if (isNew) lastAuthor = preset.Author;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
