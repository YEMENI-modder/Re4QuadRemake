using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using XButton = PowerLib.WinForms.Controls.XButton;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Changes one property on many objects. Left: the properties of the selected objects; right: the new value and a preview
    /// of every object. Works for every format PropertyFactory knows; reading and checking values is in MultiSelectValues.
    /// </summary>
    public class MultiSelectEditorForm : Form
    {
        private const int Pad = 16;
        private const int ListWidth = 316;
        private const int ContentTop = 78;
        private const int FooterHeight = 58;

        private readonly MultiSelectObjInfoToProperty info;
        private readonly List<MultiSelectGroup> groups;
        private List<MultiSelectField> fields = new List<MultiSelectField>();
        private MultiSelectField field;
        private MultiSelectMode mode = MultiSelectMode.Set;
        private bool loading;

        private readonly ComboBox comboBoxGroup;
        private readonly TextBox textBoxSearch;
        private readonly PresetListBox listFields;
        private readonly Label labelName, labelInfo, labelValue, labelStep, labelPreview, labelStatus;
        private readonly XButton buttonSet, buttonAdd, buttonSequence, buttonColor, buttonApply;
        private readonly ComboBox comboBoxValue;
        private readonly TextBox textBoxValue, textBoxStep, textBoxDescription;
        private readonly CheckBox checkBoxHex;
        private readonly PresetListBox listPreview;

        private readonly Font fontTitle = AppFonts.Inter(10F, FontStyle.Bold);
        private readonly Font fontText = AppFonts.Inter(8.25F);
        private readonly Font fontSmall = AppFonts.Inter(7.5F);

        private sealed class PreviewRow
        {
            public MultiSelectTarget Target;
            public string Name, CurrentText, NewText;
            public object Current, New;
        }
        private List<PreviewRow> preview = new List<PreviewRow>();
        private string error;

        public MultiSelectEditorForm(MultiSelectObjInfoToProperty info)
        {
            this.info = info;
            groups = MultiSelectGroup.FromNodes(info.Nodes);

            Text = Lang.GetText(eLang.MultiSelectEditor);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = fontText;
            KeyPreview = true;

            // Winlator screens can be as small as 800x600
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(900, screen.Width - 40), Math.Min(600, screen.Height - 60));
            MinimumSize = new Size(Math.Min(760, screen.Width), Math.Min(520, screen.Height));
            int w = ClientSize.Width, h = ClientSize.Height;
            int right = Pad + ListWidth + 16, rightWidth = w - right - Pad;
            const AnchorStyles topWide = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Controls.Add(new Label
            {
                Text = Text, Font = AppFonts.Inter(15F, FontStyle.Bold), AutoSize = true, Location = new Point(Pad - 2, 10)
            });
            Controls.Add(new Label
            {
                Text = Lang.GetText(eLang.MultiSelectSubtitle), AutoEllipsis = true,
                Bounds = new Rectangle(Pad, 44, w - 2 * Pad, 18), Anchor = topWide
            });

            // left column
            Controls.Add(NewLabel(eLang.MultiSelectFile, Pad, ContentTop, ListWidth));
            comboBoxGroup = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(Pad, ContentTop + 18, ListWidth, 24) };
            foreach (MultiSelectGroup g in groups) comboBoxGroup.Items.Add(g.Title + "  (" + g.Nodes.Count + ")");
            Controls.Add(NewLabel(eLang.MultiSelectSearch, Pad, ContentTop + 52, ListWidth));
            textBoxSearch = new TextBox { BorderStyle = BorderStyle.FixedSingle, Bounds = new Rectangle(Pad, ContentTop + 70, ListWidth, 24) };
            listFields = new PresetListBox(38, true, PaintField)
            {
                Bounds = new Rectangle(Pad, ContentTop + 102, ListWidth, h - ContentTop - 102 - FooterHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };

            // right column
            labelName = new Label { Font = fontTitle, UseMnemonic = false, Bounds = new Rectangle(right, ContentTop - 4, rightWidth, 24), Anchor = topWide };
            labelInfo = new Label { UseMnemonic = false, Bounds = new Rectangle(right, ContentTop + 20, rightWidth, 20), Anchor = topWide };
            textBoxDescription = new TextBox
            {
                Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, TabStop = false,
                Bounds = new Rectangle(right, ContentTop + 40, rightWidth, 56), Anchor = topWide
            };

            int y = ContentTop + 104, third = (rightWidth - 16) / 3;
            buttonSet = NewModeButton(eLang.MultiSelectModeSet, MultiSelectMode.Set, new Point(right, y), third);
            buttonAdd = NewModeButton(eLang.MultiSelectModeAdd, MultiSelectMode.Add, new Point(right + third + 8, y), third);
            buttonSequence = NewModeButton(eLang.MultiSelectModeSequence, MultiSelectMode.Sequence, new Point(right + 2 * (third + 8), y), third);

            y += 42;
            int half = (rightWidth - 12) / 2;
            labelValue = new Label { Bounds = new Rectangle(right, y - 3, half, 20) };
            labelStep = new Label { Bounds = new Rectangle(right + half + 12, y - 3, half, 20), Text = Lang.GetText(eLang.MultiSelectStep) };
            comboBoxValue = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, MaxDropDownItems = 16, Bounds = new Rectangle(right, y + 18, rightWidth, 24), Anchor = topWide };
            textBoxValue = new TextBox { BorderStyle = BorderStyle.FixedSingle, Bounds = new Rectangle(right, y + 18, half, 24) };
            textBoxStep = new TextBox { BorderStyle = BorderStyle.FixedSingle, Text = "1", Bounds = new Rectangle(right + half + 12, y + 18, half, 24) };
            buttonColor = PresetUi.NewButton(Lang.GetText(eLang.MultiSelectPickColor), 130, (s, e) => PickColor());
            buttonColor.Location = new Point(right + half + 12, y + 14);
            checkBoxHex = new CheckBox { Text = Lang.GetText(eLang.MultiSelectHex), AutoSize = true, Location = new Point(right, y + 46) };

            y += 74;
            labelPreview = new Label { Bounds = new Rectangle(right, y - 3, rightWidth, 20), Anchor = topWide };
            listPreview = new PresetListBox(22, false, PaintPreview)
            {
                Bounds = new Rectangle(right, y + 20, rightWidth, h - y - 20 - FooterHeight), TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            // footer
            const AnchorStyles bottomRight = AnchorStyles.Bottom | AnchorStyles.Right;
            XButton buttonClose = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonClose), 96, (s, e) => Close());
            buttonClose.Location = new Point(w - Pad - 96, h - 44);
            buttonClose.Anchor = bottomRight;
            buttonApply = PresetUi.NewButton("", 190, (s, e) => ApplyValues());
            buttonApply.Location = new Point(buttonClose.Left - 8 - 190, h - 44);
            buttonApply.Anchor = bottomRight;
            labelStatus = new Label
            {
                AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
                Bounds = new Rectangle(Pad, h - 48, buttonApply.Left - Pad - 12, 38),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            Controls.AddRange(new Control[] { comboBoxGroup, textBoxSearch, listFields, labelName, labelInfo, textBoxDescription, buttonSet, buttonAdd,
                buttonSequence, labelValue, labelStep, comboBoxValue, textBoxValue, textBoxStep, buttonColor, checkBoxHex, labelPreview, listPreview,
                labelStatus, buttonApply, buttonClose });

            comboBoxGroup.SelectedIndexChanged += (s, e) => LoadGroup(null);
            textBoxSearch.TextChanged += (s, e) => FillFields(field?.Name);
            listFields.SelectedIndexChanged += (s, e) => { if (!loading) ShowField(); };
            comboBoxValue.SelectedIndexChanged += (s, e) => InputChanged();
            textBoxValue.TextChanged += (s, e) => InputChanged();
            textBoxStep.TextChanged += (s, e) => InputChanged();
            checkBoxHex.CheckedChanged += (s, e) => InputChanged();
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.KeyCode == Keys.Enter && (textBoxValue.Focused || textBoxStep.Focused)) { e.SuppressKeyPress = true; ApplyValues(); }
            };

            PresetUi.ApplyTheme(this);
            listFields.BackColor = PresetUi.ListBack;
            listPreview.BackColor = PresetUi.ListBack;
            textBoxDescription.BackColor = BackColor;
            textBoxDescription.ForeColor = PresetUi.Muted;
            labelInfo.ForeColor = PresetUi.Muted;
            PresetUi.StyleButton(buttonClose, false);
            PresetUi.StyleButton(buttonColor, false);

            if (comboBoxGroup.Items.Count > 0) comboBoxGroup.SelectedIndex = 0;
            else ShowField();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { fontTitle.Dispose(); fontText.Dispose(); fontSmall.Dispose(); }
            base.Dispose(disposing);
        }

        private static Label NewLabel(eLang text, int x, int y, int width)
        {
            return new Label { Text = Lang.GetText(text), Bounds = new Rectangle(x, y - 3, width, 20) };
        }

        private XButton NewModeButton(eLang text, MultiSelectMode value, Point location, int width)
        {
            XButton button = PresetUi.NewButton(Lang.GetText(text), width, (s, e) => { mode = value; ShowInputs(); InputChanged(); });
            button.Location = location;
            return button;
        }

        private MultiSelectGroup Group { get { return comboBoxGroup.SelectedIndex < 0 ? null : groups[comboBoxGroup.SelectedIndex]; } }

        // ---------------------------------------------------------------- lists

        private void LoadGroup(string selectName)
        {
            fields = Group.ReadFields();
            FillFields(selectName);
        }

        private void FillFields(string selectName)
        {
            string search = textBoxSearch.Text.Trim();
            loading = true;
            listFields.BeginUpdate();
            listFields.Items.Clear();
            foreach (MultiSelectField f in fields)
            {
                if (search.Length == 0 || f.DisplayName.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || f.Category.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0) listFields.Items.Add(f);
            }
            int index = listFields.Items.Cast<MultiSelectField>().ToList().FindIndex(f => f.Name == selectName);
            if (listFields.Items.Count > 0) listFields.SelectedIndex = Math.Max(0, index);
            listFields.EndUpdate();
            loading = false;
            ShowField();
        }

        private void PaintField(Graphics g, Rectangle bounds, object item, bool selected)
        {
            MultiSelectField f = (MultiSelectField)item;
            PresetUi.DrawLine(g, f.DisplayName, fontText, new Rectangle(10, 4, bounds.Width - 20, 16), PresetUi.Text);
            string second = f.Category;
            if (f.Targets.Count < Group.Nodes.Count) second += "   " + f.Targets.Count + " / " + Group.Nodes.Count;
            PresetUi.DrawLine(g, second, fontSmall, new Rectangle(10, 20, bounds.Width - 20, 14), PresetUi.Muted);
            using (Pen pen = new Pen(PresetUi.Line)) g.DrawLine(pen, 0, bounds.Height - 1, bounds.Width, bounds.Height - 1);
        }

        private void PaintPreview(Graphics g, Rectangle bounds, object item, bool selected)
        {
            PreviewRow row = (PreviewRow)item;
            int nameWidth = bounds.Width * 45 / 100, valueWidth = (bounds.Width - nameWidth - 34) / 2;
            bool changes = row.New != null && !MultiSelectValues.Same(row.Current, row.New);
            PresetUi.DrawLine(g, row.Name, fontText, new Rectangle(8, 0, nameWidth - 12, bounds.Height), PresetUi.Text);
            PresetUi.DrawLine(g, row.CurrentText, fontText, new Rectangle(nameWidth, 0, valueWidth, bounds.Height), PresetUi.Muted);
            PresetUi.DrawLine(g, "\u2192", fontText, new Rectangle(nameWidth + valueWidth + 4, 0, 18, bounds.Height), PresetUi.Muted);
            PresetUi.DrawLine(g, row.New == null ? "\u2014" : row.NewText, fontText, new Rectangle(nameWidth + valueWidth + 24, 0, valueWidth, bounds.Height),
                row.New == null ? PresetUi.Warning : changes ? PresetUi.Text : PresetUi.Muted);
        }

        // ---------------------------------------------------------------- the chosen property

        private void ShowField()
        {
            field = listFields.SelectedItem as MultiSelectField;
            loading = true;
            labelStatus.Text = "";
            labelName.Text = field == null ? Lang.GetText(eLang.MultiSelectNothing) : field.DisplayName;
            labelInfo.Text = field == null ? "" : field.Targets.Count == Group.Nodes.Count ? field.Category
                : string.Format(Lang.GetText(eLang.MultiSelectOnlySome), field.Targets.Count, Group.Nodes.Count);
            textBoxDescription.Text = field == null ? "" : (field.Description ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");

            // a scroll bar only when the text needs it
            int textHeight = TextRenderer.MeasureText(textBoxDescription.Text + " ", textBoxDescription.Font,
                new Size(textBoxDescription.Width - 8, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            textBoxDescription.ScrollBars = textHeight > textBoxDescription.Height ? ScrollBars.Vertical : ScrollBars.None;

            comboBoxValue.Items.Clear();
            preview = new List<PreviewRow>();
            if (field != null)
            {
                preview = field.Targets.Select(t =>
                {
                    object value = t.Value;
                    return new PreviewRow { Target = t, Name = t.Node.AltText, Current = value, CurrentText = t.Display(value) };
                }).ToList();
                if (field.Choices != null) comboBoxValue.Items.AddRange(field.Choices);
                checkBoxHex.Checked = field.ShownAsHex;
                if (!CanCalculate) mode = MultiSelectMode.Set;
            }
            listPreview.BeginUpdate();
            listPreview.Items.Clear();
            listPreview.Items.AddRange(preview.Cast<object>().ToArray());
            listPreview.EndUpdate();
            loading = false;

            ShowInputs();
            InputChanged();
        }

        private bool CanCalculate { get { return field != null && field.IsNumber; } }
        private bool UsesList { get { return field != null && field.Choices != null && mode == MultiSelectMode.Set; } }

        /// <summary>Shows the inputs the property and mode need, with a sensible starting value.</summary>
        private void ShowInputs()
        {
            loading = true;
            buttonSet.Enabled = field != null;
            buttonAdd.Enabled = buttonSequence.Enabled = CanCalculate;
            PresetUi.StyleButton(buttonSet, mode == MultiSelectMode.Set);
            PresetUi.StyleButton(buttonAdd, mode == MultiSelectMode.Add);
            PresetUi.StyleButton(buttonSequence, mode == MultiSelectMode.Sequence);

            labelValue.Text = Lang.GetText(mode == MultiSelectMode.Set ? eLang.MultiSelectValue
                : mode == MultiSelectMode.Add ? eLang.MultiSelectAmount : eLang.MultiSelectFirstValue);
            labelValue.Visible = field != null;
            comboBoxValue.Visible = UsesList;
            textBoxValue.Visible = field != null && !UsesList;
            labelStep.Visible = textBoxStep.Visible = mode == MultiSelectMode.Sequence;
            buttonColor.Visible = field != null && field.IsColor;
            checkBoxHex.Visible = field != null && !UsesList && MultiSelectValues.IsInteger(field.Type);

            if (field != null)
            {
                PreviewRow first = preview[0];
                if (UsesList) comboBoxValue.SelectedIndex = comboBoxValue.Items.IndexOf(first.CurrentText);
                else textBoxValue.Text = mode == MultiSelectMode.Add ? "0" : TextOf(first);
            }
            loading = false;
        }

        private string TextOf(PreviewRow row)
        {
            if (row.Current is Color color) return color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            if (row.Current is float number) return number.ToString("R", CultureInfo.InvariantCulture);
            if (MultiSelectValues.IsInteger(field.Type))
            {
                if (!checkBoxHex.Checked) return Convert.ToString(row.Current, CultureInfo.InvariantCulture);
                return string.Format("{0:X" + System.Runtime.InteropServices.Marshal.SizeOf(field.Type) * 2 + "}", row.Current);
            }
            return row.CurrentText;
        }

        private void PickColor()
        {
            using (ColorDialog dialog = new ColorDialog { FullOpen = true })
            {
                byte[] rgb;
                if (MultiSelectValues.TryParseBytes(textBoxValue.Text, 3, out rgb)) dialog.Color = Color.FromArgb(rgb[0], rgb[1], rgb[2]);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                textBoxValue.Text = dialog.Color.R.ToString("X2") + dialog.Color.G.ToString("X2") + dialog.Color.B.ToString("X2");
            }
        }

        // ---------------------------------------------------------------- new values

        private void InputChanged()
        {
            if (loading) return;
            error = field == null ? "" : CalculateNewValues();
            int changes = preview.Count(r => r.New != null && !MultiSelectValues.Same(r.Current, r.New));

            labelPreview.Text = field == null ? "" : string.Format(Lang.GetText(eLang.MultiSelectPreview), changes, preview.Count);
            if (field?.Name == nameof(NewAge_EFF_EffectEntry_Property.PROP_GroupOrderID) && Group?.Type == GroupType.EFF_EffectEntry && changes > 0)
            {
                var destinations = preview.Where(row => row.New != null && !MultiSelectValues.Same(row.Current, row.New))
                    .Select(row =>
                    {
                        var table = DataBase.FileEFF._TableEffectEntry.EffectEntry[row.Target.Node.ObjLineRef].TableID;
                        return Lang.T("Effect {0} / Group {1}", table == EffectEntryTableID.Table7 ? 0 : 1, row.New);
                    }).Distinct().ToArray();
                labelPreview.Text += "  " + string.Join(", ", destinations.Take(3));
                if (destinations.Length > 3) labelPreview.Text += "  +" + (destinations.Length - 3);
            }
            labelStatus.ForeColor = PresetUi.Warning;
            labelStatus.Text = error ?? "";
            buttonApply.Text = string.Format(Lang.GetText(eLang.MultiSelectApply), changes);
            buttonApply.Enabled = error == null && changes > 0;
            PresetUi.StyleButton(buttonApply, true);
            listPreview.Invalidate();
        }

        /// <summary>Fills New of every row. Returns what is wrong with the input, or null.</summary>
        private string CalculateNewValues()
        {
            foreach (PreviewRow row in preview) row.New = null;
            string badValue = Lang.GetText(eLang.MultiSelectBadValue);
            Func<PreviewRow, int, object> calculate;

            if (UsesList)
            {
                string text = comboBoxValue.SelectedItem as string;
                if (text == null) return Lang.GetText(eLang.MultiSelectChooseValue);
                object chosen;
                try { chosen = MultiSelectValues.FromChoice(field.Targets[0], text); }
                catch (Exception) { return badValue; }
                calculate = (row, i) => chosen;
            }
            else if (field.Type == typeof(float))
            {
                double value, step = 0;
                if (!MultiSelectValues.TryParseFloat(textBoxValue.Text, out value)) return badValue;
                if (mode == MultiSelectMode.Sequence && !MultiSelectValues.TryParseFloat(textBoxStep.Text, out step)) return badValue;
                calculate = (row, i) => MultiSelectValues.ToFloat(mode == MultiSelectMode.Add ? (float)row.Current + value : value + step * i);
            }
            else if (MultiSelectValues.IsInteger(field.Type))
            {
                decimal value, step = 0;
                bool hex = checkBoxHex.Checked;
                if (!MultiSelectValues.TryParseInteger(textBoxValue.Text, hex, field.Type, mode != MultiSelectMode.Add, out value)) return badValue;
                if (mode == MultiSelectMode.Sequence && !MultiSelectValues.TryParseInteger(textBoxStep.Text, hex, field.Type, false, out step)) return badValue;
                calculate = (row, i) => MultiSelectValues.ToInteger(mode == MultiSelectMode.Add ? Convert.ToDecimal(row.Current) + value : value + step * i, field.Type);
            }
            else if (field.Type == typeof(string))
            {
                string text = textBoxValue.Text;
                calculate = (row, i) => text;
            }
            else
            {
                byte[] bytes;
                int count = field.Type == typeof(Color) ? 3 : field.ByteCount;
                if (!MultiSelectValues.TryParseBytes(textBoxValue.Text, count, out bytes))
                    return string.Format(Lang.GetText(eLang.MultiSelectBadBytes), count * 2);
                calculate = (row, i) => field.Type == typeof(Color) ? (object)Color.FromArgb(((Color)row.Current).A, bytes[0], bytes[1], bytes[2]) : bytes.Clone();
            }

            int outside = 0;
            for (int i = 0; i < preview.Count; i++)
            {
                try { preview[i].New = calculate(preview[i], i); }
                catch (Exception) { return badValue; }
                if (preview[i].New == null) outside++;
                else preview[i].NewText = preview[i].Target.Display(preview[i].New);
            }
            if (outside == 0) return null;
            string range = MultiSelectValues.IsInteger(field.Type) ? MultiSelectValues.Min(field.Type) + " \u2013 " + MultiSelectValues.Max(field.Type) : "\u00B1" + Consts.MyFloatMax;
            return string.Format(Lang.GetText(eLang.MultiSelectOutOfRange), outside, range);
        }

        private void ApplyValues()
        {
            if (!buttonApply.Enabled) return;
            GroupType type = Group.Type;
            int changed = 0, limited = 0, failed = 0;
            string failure = "";
            var written = new List<PreviewRow>();
            using (UndoManager.Track(new[] { type }, Lang.T("Batch edit {0}", field.DisplayName)))
            {
                foreach (PreviewRow row in preview.Where(r => !MultiSelectValues.Same(r.Current, r.New)))
                {
                    try { row.Target.Property.SetValue(row.Target.Owner, row.New); written.Add(row); }
                    catch (Exception ex) { failed++; failure = (ex.InnerException ?? ex).Message; }
                }
                // read back at the end: the file has its own limits (counts, table numbers) and two CAM nodes can be the same camera
                foreach (PreviewRow row in written)
                {
                    object result = row.Target.Value;
                    if (!MultiSelectValues.Same(result, row.Current)) changed++;
                    if (!MultiSelectValues.Same(result, row.New)) limited++;
                }
                if (type == GroupType.SMX) FileManager.ApplySmxToRoom();
            }

            info.UpdateMethods.UpdateTreeViewObjs();
            info.UpdateMethods.UpdateMoveObjSelection();
            info.UpdateMethods.UpdateOrbitCamera();
            info.UpdateMethods.UpdateGL();

            // keep what was typed, a changed value can change the rows of the objects (AEV type)
            string typed = textBoxValue.Text, name = field.Name;
            MultiSelectMode usedMode = mode;
            bool hex = checkBoxHex.Checked;
            LoadGroup(name);
            if (field != null && field.Name == name && (usedMode == MultiSelectMode.Set || CanCalculate))
            {
                mode = usedMode;
                ShowInputs();
                loading = true;
                checkBoxHex.Checked = hex;
                textBoxValue.Text = usedMode == MultiSelectMode.Add ? "0" : typed; // a second click must not add again
                loading = false;
                InputChanged();
            }

            labelStatus.ForeColor = failed + limited > 0 ? PresetUi.Warning : PresetUi.Muted;
            labelStatus.Text = string.Format(Lang.GetText(eLang.MultiSelectDone), changed)
                + (limited > 0 ? "  " + string.Format(Lang.GetText(eLang.MultiSelectLimited), limited) : "")
                + (failed > 0 ? "  " + string.Format(Lang.GetText(eLang.MultiSelectFailed), failed, failure) : "");
        }
    }
}
