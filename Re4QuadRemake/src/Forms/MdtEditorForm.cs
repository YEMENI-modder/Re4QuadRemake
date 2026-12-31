using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>Misc > MDT Editor: the messages of the room, their text in each language. Works on a copy; the main window takes it with OK.</summary>
    public class MdtEditorForm : Form
    {
        public new File_MDT_Group File { get; private set; }

        private readonly ListBox list = new ListBox { IntegralHeight = false, Dock = DockStyle.Fill, HorizontalScrollbar = false };
        private readonly TextBox text = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        private readonly ComboBox languages = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        private readonly ComboBox codes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, DropDownWidth = 420 };
        private readonly ReaLTaiizor.Controls.HopeCheckBox sopMode = new ReaLTaiizor.Controls.HopeCheckBox { Text = Lang.T("Sop mode"), Anchor = AnchorStyles.Left, TabStop = false };
        private readonly Label title = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Panel state; // under the text: a hint or the mistake, and the buttons
        private string stateText = "";
        private bool stateIsError;
        private bool everyLanguage; // the text goes in every language: a new message, or the button
        private readonly File_MDT_Group.Language[] choices;
        private readonly Control delete;
        private int shown = -1; // the message in the text box
        private bool loading;

        public MdtEditorForm(File_MDT_Group copy, int number)
        {
            File = copy;
            Font = AppFonts.Inter(8.25F);
            choices = copy.Western.ToArray();

            Text = "MDT Editor" + (string.IsNullOrEmpty(Globals.FilePathMDT) ? "" : " - " + System.IO.Path.GetFileName(Globals.FilePathMDT));
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(900, 520);
            MinimumSize = new Size(700, 420);
            KeyPreview = true;

            foreach (File_MDT_Group.Language language in choices) languages.Items.Add(Lang.T(File_MDT_Group.LanguageNames[language.Index]) + " (" + language.Messages.Count + ")");
            codes.Items.Add(Lang.T("Insert a code..."));
            foreach (MdtText.CodeName code in MdtText.Names.Where(n => n.Code > 1)) codes.Items.Add(code.Example + "  -  " + Lang.T(code.Help));
            codes.SelectedIndex = 0;

            var left = Rows(new RowStyle(SizeType.Absolute, 30), new RowStyle(SizeType.Percent, 100), new RowStyle(SizeType.AutoSize));
            left.Controls.Add(languages);
            left.Controls.Add(list);
            var edit = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
            edit.Controls.Add(PresetUi.AutoButton(Lang.T("Add Message"), () => AddMessage(false)));
            edit.Controls.Add(PresetUi.AutoButton(Lang.T("Duplicate"), () => AddMessage(true)));
            edit.Controls.Add(delete = PresetUi.AutoButton(Lang.T("Delete"), DeleteMessage));
            left.Controls.Add(edit);

            var right = Rows(new RowStyle(SizeType.Absolute, 30), new RowStyle(SizeType.Percent, 100), new RowStyle(SizeType.Absolute, 78));
            var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Margin = Padding.Empty };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            sopMode.Font = AppFonts.Inter(8.25F);
            sopMode.Checked = Globals.BackupConfigs != null && Globals.BackupConfigs.MdtSopMode;
            top.Controls.Add(title);
            top.Controls.Add(sopMode);
            top.Controls.Add(codes);
            right.Controls.Add(top);
            right.Controls.Add(text);
            // Placed by hand and the text painted in one line: with labels that wrap and nested layout panels here the program froze under Wine (Winlator).
            var bottom = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            Control all = PresetUi.AutoButton(Lang.T("Write this text in every language"), WriteEveryLanguage);
            Control cancel = PresetUi.AutoButton(Lang.GetText(eLang.buttonCancel), () => DialogResult = DialogResult.Cancel);
            Control ok = PresetUi.AutoButton(Lang.GetText(eLang.buttonOK), Accept, true);
            all.Visible = choices.Length > 1;
            all.Location = new Point(0, 44);
            bottom.Controls.AddRange(new[] { all, ok, cancel });
            bottom.SizeChanged += (s, e) =>
            {
                cancel.Location = new Point(bottom.Width - cancel.Width, 44);
                ok.Location = new Point(cancel.Left - ok.Width - 6, 44);
                bottom.Invalidate();
            };
            bottom.Paint += (s, e) => PresetUi.DrawLine(e.Graphics, stateText, Font, new Rectangle(0, 8, bottom.Width, 26), stateIsError ? PresetUi.Warning : PresetUi.Muted);
            state = bottom;
            right.Controls.Add(bottom);

            var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(8) };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            split.Controls.Add(left);
            split.Controls.Add(right);
            Controls.Add(split);

            if (Globals.DarkMode) DarkMode.Apply(this); else DarkMode.ApplyLight(this);
            text.Font = AppFonts.Inter(11F); // never new Font(family, size): the fonts of the program are bold only and it throws

            languages.SelectedIndex = Math.Max(0, Array.IndexOf(choices, File.Shown));
            languages.SelectedIndexChanged += (s, e) => LanguageChosen();
            list.SelectedIndexChanged += (s, e) => { if (!loading) MessageChosen(); };
            sopMode.CheckedChanged += (s, e) => { if (!loading) SopModeChanged(); };
            text.TextChanged += (s, e) => { if (!loading) Check(); };
            codes.SelectionChangeCommitted += (s, e) => InsertCode();
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape && !codes.DroppedDown && !languages.DroppedDown) DialogResult = DialogResult.Cancel;
                if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Accept(); }
                if (e.Control && e.KeyCode == Keys.A && text.Focused) { e.SuppressKeyPress = true; text.SelectAll(); }
            };
            FormClosing += (s, e) =>
            {
                if (DialogResult == DialogResult.OK || !IsChanged()) return;
                if (MessageBox.Show(Lang.T("Close without keeping the changes?"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) e.Cancel = true;
            };
            RememberLanguage();
            Original = copy.Copy();
            FillList(number < 0 ? 0 : number);
        }

        private File_MDT_Group Original { get; set; }

        private static TableLayoutPanel Rows(params RowStyle[] rows)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows.Length, Margin = new Padding(4, 0, 4, 0) };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (RowStyle row in rows) panel.RowStyles.Add(row);
            return panel;
        }

        private File_MDT_Group.Language Current { get { return choices[languages.SelectedIndex]; } }
        private string TextOf(int number)
        {
            byte[] message = File_MDT_Group.Get(Current, number);
            return message == null ? "" : MdtText.Decode(message, SopMode);
        }
        /// <summary>The codes as their bytes ({0x0300}) and not as names ({NewLine}).</summary>
        private bool SopMode { get { return rawCodes; } }
        private bool rawCodes = Globals.BackupConfigs != null && Globals.BackupConfigs.MdtSopMode;

        /// <summary>Only the way the codes are shown changes, the text that was typed is kept first in the old way.</summary>
        private void SopModeChanged()
        {
            if (!KeepOrTell())
            {
                loading = true;
                sopMode.Checked = rawCodes;
                loading = false;
                return;
            }
            rawCodes = sopMode.Checked;
            if (Globals.BackupConfigs != null)
            {
                Globals.BackupConfigs.MdtSopMode = rawCodes;
                try { Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch (Exception) { }
            }
            ShowMessage();
        }

        private string Typed { get { return MdtText.FromLines(text.Text); } }
        private bool IsChanged() { return !File.SameMessages(Original) || shown >= 0 && Typed != TextOf(shown); }

        private string RowText(int number)
        {
            byte[] message = File_MDT_Group.Get(Current, number);
            return number.ToString("X2") + " - " + (message == null ? Lang.T("(not in this language)") : MdtText.Short(message, 90));
        }

        private void FillList(int select)
        {
            loading = true;
            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < File.Count; i++) list.Items.Add(RowText(i));
            list.SelectedIndex = Math.Min(select, list.Items.Count - 1);
            list.EndUpdate();
            loading = false;
            ShowMessage();
        }

        private void ShowMessage()
        {
            loading = true;
            shown = list.SelectedIndex;
            text.Enabled = codes.Enabled = delete.Enabled = shown >= 0;
            title.Text = shown < 0 ? "" : Lang.T("Message {0} ({1})", shown.ToString("X2"), shown);
            text.Text = shown < 0 ? "" : MdtText.ToLines(TextOf(shown));
            text.Select(text.TextLength, 0);
            loading = false;
            Check();
        }

        private bool Check()
        {
            string error = null;
            if (shown >= 0) MdtText.Encode(Typed, out error);
            ShowState(error ?? (SopMode ? "{0x0300}  {0x0400}  {0x0800}  {0x0600}{0x0100}" : "{NewLine}  {NewPage}  {Pause}  {Color:1}  {0x0300}"), error != null);
            return error == null;
        }

        /// <summary>Puts the text of the box in the message. False when it has a mistake.</summary>
        private bool Keep()
        {
            if (shown < 0) return true;
            string typed = Typed;
            bool changed = typed != TextOf(shown);
            if (!changed && !everyLanguage) return true;
            string error;
            byte[] message = changed ? MdtText.Encode(typed, out error) : File_MDT_Group.Get(Current, shown);
            if (message == null) return !changed;
            foreach (File_MDT_Group.Language language in everyLanguage ? choices : new[] { Current })
            {
                byte[] old = File_MDT_Group.Get(language, shown);
                if (old == null || !old.SequenceEqual(message)) File_MDT_Group.Set(language, shown, message);
            }
            loading = true;
            if (shown < list.Items.Count) list.Items[shown] = RowText(shown);
            loading = false;
            return true;
        }

        private void ShowState(string line, bool error)
        {
            stateText = line;
            stateIsError = error;
            state.Invalidate();
        }

        private void WriteEveryLanguage()
        {
            if (shown < 0) return;
            bool before = everyLanguage;
            everyLanguage = true;
            bool done = KeepOrTell();
            everyLanguage = before;
            if (done) ShowState(Lang.T("Every language has this text now."), false);
        }

        private bool KeepOrTell()
        {
            if (Keep()) return true;
            System.Media.SystemSounds.Beep.Play();
            MessageBox.Show(stateText, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            text.Focus();
            return false;
        }

        private void MessageChosen()
        {
            int wanted = list.SelectedIndex;
            if (wanted == shown) return;
            bool kept = KeepOrTell();
            loading = true;
            list.SelectedIndex = kept ? wanted : shown;
            loading = false;
            if (!kept) return;
            everyLanguage = false; // asked for one message, not for the next ones too
            ShowMessage();
        }

        private int languageBefore = -1;

        private void LanguageChosen()
        {
            if (loading) return;
            int wanted = languages.SelectedIndex;
            loading = true;
            languages.SelectedIndex = languageBefore;
            loading = false;
            if (!KeepOrTell()) return;
            loading = true;
            languages.SelectedIndex = wanted;
            loading = false;
            RememberLanguage();
            if (Globals.BackupConfigs != null)
            {
                Globals.BackupConfigs.MdtLanguage = Current.Index;
                try { Re4QuadExtremeEditor.src.JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs); } catch (Exception) { }
            }
            FillList(Math.Max(0, shown));
        }

        private void RememberLanguage() { languageBefore = languages.SelectedIndex; }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            CrashLog.Write("MDT Editor shown");
            text.Focus();
            text.Select(text.TextLength, 0);
        }

        private void InsertCode()
        {
            int index = codes.SelectedIndex - 1;
            if (index >= 0)
            {
                string code = MdtText.Names.Where(n => n.Code > 1).ElementAt(index).Example, error;
                if (SopMode) code = MdtText.Decode(MdtText.Encode(code, out error), true);
                text.SelectedText = MdtText.ToLines(code);
            }
            BeginInvoke(new Action(() => { codes.SelectedIndex = 0; text.Focus(); }));
        }

        private void AddMessage(bool copy)
        {
            if (copy && shown < 0 || !KeepOrTell()) return;
            if (File.Count >= File_MDT_Group.MaxMessages) return;
            int number = File.Add(copy ? shown : (int?)null);
            everyLanguage = !copy; // the players of the other languages must see something too
            FillList(number);
            text.Focus();
        }

        /// <summary>Yes = remove it, No = only empty the text.</summary>
        internal static DialogResult AskRemoveFromMiddle()
        {
            return MessageBox.Show(Lang.T("There are messages after this one. If it is removed they get a number less, and the events that use them show another text.")
                + Environment.NewLine + Environment.NewLine + Lang.T("Yes = remove it. No = only empty its text, the numbers stay."), "MDT", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        }

        private void DeleteMessage()
        {
            if (shown < 0) return;
            int number = shown;
            DialogResult answer = number == File.Count - 1 ? DialogResult.Yes : AskRemoveFromMiddle();
            if (answer == DialogResult.Cancel) return;
            if (answer == DialogResult.Yes) File.Remove((ushort)number); else File.Empty((ushort)number);
            shown = -1;
            everyLanguage = false;
            FillList(number);
        }

        private void Accept() { if (KeepOrTell()) DialogResult = DialogResult.OK; }
    }
}
