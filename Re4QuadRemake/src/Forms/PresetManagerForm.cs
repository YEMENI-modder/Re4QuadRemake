using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Preset;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.JSON;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Main Preset window (Misc -> Presets). Three columns: file types, the presets, and the details of the selected
    /// preset with its actions. This form only shows things and asks questions; PresetService does the work.
    /// After a preset was used the form closes with DialogResult.OK and Result holds the affected objects.
    /// </summary>
    public class PresetManagerForm : Form
    {
        private const int Pad = 16;
        private const int TypesWidth = 176;
        private const int DetailsWidth = 288;
        private const int ContentTop = 72;
        private const int FooterHeight = 62;

        // remembered while the program is open
        private static bool placeAtSavedPosition = false;
        private static bool keepPosition = true;
        private static GroupType lastType = GroupType.NULL;

        private readonly Camera camera;
        private readonly List<Object3D> selection;

        private readonly TextBox textBoxSearch;
        private readonly PresetListBox listTypes;
        private readonly PresetListBox listPresets;
        private readonly PresetListBox listContents;
        private readonly Label labelEmpty;
        private readonly Panel panelDetails;
        private readonly Label labelName;
        private readonly Label labelInfo;
        private readonly TextBox textBoxDescription;
        private readonly Label labelPlace;
        private readonly ComboBox comboBoxPlace;
        private readonly CheckBox checkBoxKeepPosition;
        private readonly PowerLib.WinForms.Controls.XButton buttonAdd;
        private readonly PowerLib.WinForms.Controls.XButton buttonReplace;
        private readonly PowerLib.WinForms.Controls.XButton buttonSaveSelection;

        private readonly Font fontTitle = AppFonts.Inter(10F, FontStyle.Bold);
        private readonly Font fontText = AppFonts.Inter(8.25F);
        private readonly Font fontBadge = AppFonts.Inter(7.5F, FontStyle.Bold);

        // SLD is a hidden feature: it must not show up while it is locked
        private readonly GroupType[] shownTypes = PresetService.FileTypes.Where(t => !SldPreview.IsHiddenType(t.ToString())).ToArray();

        private List<PresetEntry> presets = new List<PresetEntry>();

        public PresetResult Result { get; private set; }

        private sealed class TypeRow
        {
            public GroupType Type; // NULL = all
            public string Text;
            public int Count;
        }

        /// <param name="camera">View camera, used to place added objects in front of it.</param>
        /// <param name="selectedNodes">The objects selected in the tree.</param>
        public PresetManagerForm(Camera camera, IEnumerable<TreeNode> selectedNodes)
        {
            this.camera = camera;
            selection = PresetService.FilterSupported(selectedNodes);

            Text = Lang.GetText(eLang.PresetWindowTitle);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = fontText;
            KeyPreview = true;

            // Winlator screens can be as small as 800x600
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(940, screen.Width - 40), Math.Min(600, screen.Height - 60));
            MinimumSize = new Size(Math.Min(760, screen.Width), Math.Min(520, screen.Height));
            int w = ClientSize.Width, h = ClientSize.Height;
            int contentHeight = h - ContentTop - FooterHeight;

            Label labelTitle = new Label
            {
                Text = Lang.GetText(eLang.PresetWindowTitle),
                Font = AppFonts.Inter(15F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(Pad - 2, 10)
            };
            Label labelSubtitle = new Label
            {
                Text = Lang.GetText(eLang.PresetWindowSubtitle),
                AutoSize = false,
                AutoEllipsis = true,
                Bounds = new Rectangle(Pad, 42, w - 2 * Pad - 300, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Label labelSearch = new Label
            {
                Text = Lang.GetText(eLang.PresetSearch),
                AutoSize = true,
                Location = new Point(w - Pad - DetailsWidth, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            textBoxSearch = new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                Bounds = new Rectangle(w - Pad - DetailsWidth, 36, DetailsWidth, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            textBoxSearch.TextChanged += (s, e) => FillPresets(null);

            listTypes = new PresetListBox(22, true, PaintTypeRow)
            {
                Bounds = new Rectangle(Pad, ContentTop, TypesWidth, contentHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };
            Rectangle middle = new Rectangle(Pad + TypesWidth + 12, ContentTop,
                w - 2 * Pad - TypesWidth - DetailsWidth - 24, contentHeight);
            const AnchorStyles fill = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            listPresets = new PresetListBox(60, true, PaintPresetRow) { Bounds = middle, Anchor = fill };
            labelEmpty = new Label
            {
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(24),
                Bounds = middle,
                Anchor = fill,
                Visible = false
            };

            // details of the selected preset
            panelDetails = new Panel
            {
                Bounds = new Rectangle(w - Pad - DetailsWidth, ContentTop, DetailsWidth, contentHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right
            };
            int inner = DetailsWidth - 24, bottom = contentHeight;
            const AnchorStyles down = AnchorStyles.Bottom | AnchorStyles.Left;
            labelName = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Font = AppFonts.Inter(12F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(9, 4, inner + 3, 32) };
            labelInfo = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Bounds = new Rectangle(12, 36, inner, 18) };
            textBoxDescription = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                TabStop = false,
                BorderStyle = BorderStyle.None,
                ScrollBars = ScrollBars.Vertical,
                Bounds = new Rectangle(12, 60, inner, 56)
            };
            listContents = new PresetListBox(28, false, PaintContentRow)
            {
                TabStop = false,
                Bounds = new Rectangle(12, 124, inner, bottom - 124 - 196),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };
            labelPlace = new Label { Text = Lang.GetText(eLang.PresetPlace), AutoSize = true, Location = new Point(12, bottom - 191), Anchor = down };
            comboBoxPlace = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(12, bottom - 169, inner, 24), Anchor = down };
            comboBoxPlace.Items.Add(Lang.GetText(eLang.PresetPlaceCamera));
            comboBoxPlace.Items.Add(Lang.GetText(eLang.PresetPlaceSaved));
            comboBoxPlace.SelectedIndex = placeAtSavedPosition ? 1 : 0;
            comboBoxPlace.SelectedIndexChanged += (s, e) => placeAtSavedPosition = comboBoxPlace.SelectedIndex == 1;
            buttonAdd = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonAdd), inner, (s, e) => AddToRoom());
            buttonAdd.Location = new Point(12, bottom - 138);
            buttonAdd.Anchor = down;
            buttonReplace = PresetUi.NewButton("", inner, (s, e) => ReplaceSelected());
            buttonReplace.Location = new Point(12, bottom - 100);
            buttonReplace.Anchor = down;
            checkBoxKeepPosition = new CheckBox
            {
                Text = Lang.GetText(eLang.PresetKeepPosition),
                Checked = keepPosition,
                AutoSize = false,
                Bounds = new Rectangle(13, bottom - 66, inner, 20),
                Anchor = down
            };
            checkBoxKeepPosition.CheckedChanged += (s, e) => keepPosition = checkBoxKeepPosition.Checked;

            int third = (inner - 16) / 3;
            var buttonEdit = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonEdit), third, (s, e) => EditSelected());
            var buttonExport = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonExport), third, (s, e) => ExportSelected());
            var buttonDelete = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonDelete), third, (s, e) => DeleteSelected());
            buttonEdit.Location = new Point(12, bottom - 40);
            buttonExport.Location = new Point(12 + third + 8, bottom - 40);
            buttonDelete.Location = new Point(12 + 2 * (third + 8), bottom - 40);
            buttonEdit.Anchor = buttonExport.Anchor = buttonDelete.Anchor = down;

            panelDetails.Controls.AddRange(new Control[] { labelName, labelInfo, textBoxDescription, listContents, labelPlace,
                comboBoxPlace, buttonAdd, buttonReplace, checkBoxKeepPosition, buttonEdit, buttonExport, buttonDelete });

            // footer
            buttonSaveSelection = PresetUi.NewButton(string.Format(Lang.GetText(eLang.PresetButtonSaveSelection), selection.Count), 270, (s, e) => SaveSelection());
            buttonSaveSelection.Location = new Point(Pad, h - 46);
            buttonSaveSelection.Anchor = down;
            buttonSaveSelection.Enabled = selection.Count > 0;
            var buttonImport = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonImport), 110, (s, e) => Import());
            buttonImport.Location = new Point(Pad + 278, h - 46);
            buttonImport.Anchor = down;
            var buttonClose = PresetUi.NewButton(Lang.GetText(eLang.PresetButtonClose), 110, (s, e) => Close());
            buttonClose.Location = new Point(w - Pad - 110, h - 46);
            buttonClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            Controls.AddRange(new Control[] { labelTitle, labelSubtitle, labelSearch, textBoxSearch, listTypes, listPresets,
                labelEmpty, panelDetails, buttonSaveSelection, buttonImport, buttonClose });

            listTypes.SelectedIndexChanged += (s, e) =>
            {
                TypeRow row = listTypes.SelectedItem as TypeRow;
                if (row == null) return;
                lastType = row.Type;
                FillPresets(SelectedPreset);
            };
            listPresets.SelectedIndexChanged += (s, e) => ShowDetails();
            listPresets.DoubleClick += (s, e) => { if (buttonAdd.Enabled && SelectedPreset != null) AddToRoom(); };
            KeyDown += Form_KeyDown;

            PresetUi.ApplyTheme(this);
            labelSubtitle.ForeColor = PresetUi.Muted;
            labelInfo.ForeColor = PresetUi.Muted;
            labelEmpty.ForeColor = PresetUi.Muted;
            listTypes.BackColor = listPresets.BackColor = listContents.BackColor = labelEmpty.BackColor = PresetUi.ListBack;
            panelDetails.BackColor = PresetUi.ListBack;
            foreach (Control c in panelDetails.Controls)
            {
                if (c is Label || c is CheckBox || c == textBoxDescription) c.BackColor = PresetUi.ListBack;
            }
            PresetUi.StyleButton(buttonSaveSelection, false);

            Reload(null);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                fontTitle.Dispose();
                fontText.Dispose();
                fontBadge.Dispose();
            }
        }

        private PresetEntry SelectedPreset
        {
            get { return listPresets.SelectedItem as PresetEntry; }
        }

        #region fill

        private void Reload(string pathToSelect)
        {
            presets = PresetFile.LoadAll().OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

            listTypes.BeginUpdate();
            listTypes.Items.Clear();
            listTypes.Items.Add(new TypeRow { Type = GroupType.NULL, Text = Lang.GetText(eLang.PresetTypeAll), Count = presets.Count });
            foreach (GroupType type in shownTypes)
            {
                listTypes.Items.Add(new TypeRow
                {
                    Type = type,
                    Text = TypeName(type),
                    Count = presets.Count(p => p.GetFileTypes().Contains(type))
                });
            }
            listTypes.EndUpdate();

            PresetEntry toSelect = pathToSelect == null ? null : presets.FirstOrDefault(p => p.FilePath == pathToSelect);
            // a preset that was just saved or imported must be visible
            if (toSelect != null)
            {
                textBoxSearch.Text = "";
                if (lastType != GroupType.NULL && !toSelect.GetFileTypes().Contains(lastType)) lastType = GroupType.NULL;
            }
            listTypes.SelectedIndex = lastType == GroupType.NULL ? 0 : Array.IndexOf(shownTypes, lastType) + 1;
            FillPresets(toSelect);
        }

        private void FillPresets(PresetEntry toSelect)
        {
            string search = textBoxSearch.Text.Trim();
            var visible = presets.Where(p => lastType == GroupType.NULL || p.GetFileTypes().Contains(lastType))
                .Where(p => search.Length == 0 || Contains(p.Name, search) || Contains(p.Author, search)
                    || Contains(p.Description, search) || p.Objects.Any(o => Contains(o.Label, search))).ToArray();

            listPresets.BeginUpdate();
            listPresets.Items.Clear();
            listPresets.Items.AddRange(visible);
            listPresets.EndUpdate();

            listPresets.Visible = visible.Length > 0;
            labelEmpty.Visible = visible.Length == 0;
            labelEmpty.Text = Lang.GetText(presets.Count == 0 ? eLang.PresetEmpty : eLang.PresetNothingFound);

            if (visible.Length > 0) listPresets.SelectedIndex = Math.Max(0, Array.IndexOf(visible, toSelect));
            ShowDetails();
        }

        private static bool Contains(string text, string search)
        {
            return text != null && text.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static string TypeName(GroupType type)
        {
            switch (type)
            {
                case GroupType.ESL: return Lang.GetText(eLang.PresetTypeESL);
                case GroupType.ETS: return Lang.GetText(eLang.PresetTypeETS);
                case GroupType.ITA: return Lang.GetText(eLang.PresetTypeITA);
                case GroupType.AEV: return Lang.GetText(eLang.PresetTypeAEV);
                case GroupType.AVL: return Lang.GetText(eLang.PresetTypeAVL);
                case GroupType.DSE: return Lang.GetText(eLang.PresetTypeDSE);
                case GroupType.FSE: return Lang.GetText(eLang.PresetTypeFSE);
                case GroupType.ESE: return Lang.GetText(eLang.PresetTypeESE);
                case GroupType.SAR: return Lang.GetText(eLang.PresetTypeSAR);
                case GroupType.EAR: return Lang.GetText(eLang.PresetTypeEAR);
                case GroupType.EMI: return Lang.GetText(eLang.PresetTypeEMI);
                case GroupType.OSD: return Lang.GetText(eLang.PresetTypeOSD);
                case GroupType.ANM: return Lang.GetText(eLang.PresetTypeANM);
                case GroupType.SLD: return Lang.GetText(eLang.PresetTypeSLD);
                case GroupType.EFF: return Lang.GetText(eLang.PresetTypeEFF);
                case GroupType.CAM: return Lang.GetText(eLang.PresetTypeCAM);
                case GroupType.RTP: return Lang.GetText(eLang.PresetTypeRTP);
                case GroupType.SMX: return Lang.GetText(eLang.PresetTypeSMX);
                case GroupType.SAT: return Lang.GetText(eLang.PresetTypeSAT);
                case GroupType.EAT: return Lang.GetText(eLang.PresetTypeEAT);
                case GroupType.LIT_ENTRYS: return Lang.GetText(eLang.PresetTypeLIT);
                default: return type.ToString();
            }
        }

        private void ShowDetails()
        {
            PresetEntry preset = SelectedPreset;
            panelDetails.Visible = preset != null;
            if (preset == null) return;

            labelName.Text = preset.Name;
            string date = (preset.CreatedDate ?? "").Split(' ')[0];
            labelInfo.Text = string.Join("   ", new[] { preset.Author, date }.Where(x => !string.IsNullOrWhiteSpace(x)));
            textBoxDescription.Text = string.IsNullOrWhiteSpace(preset.Description) ? Lang.GetText(eLang.PresetNoDescription) : preset.Description;
            textBoxDescription.ForeColor = string.IsNullOrWhiteSpace(preset.Description) ? PresetUi.Muted : PresetUi.Text;

            listContents.BeginUpdate();
            listContents.Items.Clear();
            listContents.Items.AddRange(preset.Objects.ToArray());
            listContents.EndUpdate();

            int targets = PresetService.GetReplaceTargets(preset, selection).Count;
            buttonAdd.Enabled = preset.Objects.Any(o => PresetService.IsLoaded(o.GetGroupType()));
            buttonReplace.Enabled = targets > 0;
            checkBoxKeepPosition.Enabled = targets > 0;
            buttonReplace.Text = string.Format(Lang.GetText(eLang.PresetButtonReplace), targets);
            PresetUi.StyleButton(buttonAdd, true);
            PresetUi.StyleButton(buttonReplace, false);
        }

        #endregion

        #region paint

        private void PaintTypeRow(Graphics g, Rectangle r, object item, bool selected)
        {
            TypeRow row = (TypeRow)item;
            bool strong = row.Count > 0 || selected;
            using (SolidBrush brush = new SolidBrush(row.Type == GroupType.NULL ? PresetUi.Muted : PresetUi.TypeColor(row.Type)))
            {
                g.FillRectangle(brush, 0, r.Top + 4, 3, r.Height - 8);
            }
            int countWidth = TextRenderer.MeasureText(row.Count.ToString(), fontText).Width;
            PresetUi.DrawLine(g, row.Text, fontText, new Rectangle(12, r.Top, r.Width - 26 - countWidth, r.Height), strong ? PresetUi.Text : PresetUi.Muted);
            if (row.Count > 0)
            {
                PresetUi.DrawLine(g, row.Count.ToString(), fontText, new Rectangle(r.Width - 6 - countWidth, r.Top, countWidth, r.Height), PresetUi.Muted);
            }
        }

        private void PaintPresetRow(Graphics g, Rectangle r, object item, bool selected)
        {
            PresetEntry preset = (PresetEntry)item;
            List<GroupType> types = preset.GetFileTypes();
            bool one = types.Count == 1;
            PresetUi.DrawBadge(g, new Rectangle(10, r.Top + 11, 44, 38), one ? PresetService.ShortName(types[0]) : "x" + preset.Objects.Count,
                one ? PresetUi.TypeColor(types[0]) : Color.FromArgb(84, 92, 106), fontBadge);

            Rectangle text = new Rectangle(66, r.Top + 10, r.Width - 76, 21);
            PresetUi.DrawLine(g, preset.Name, fontTitle, text, PresetUi.Text);
            text.Offset(0, 21);
            string second = string.IsNullOrWhiteSpace(preset.Author) ? preset.GetSummary() : preset.GetSummary() + "   -   " + preset.Author;
            PresetUi.DrawLine(g, second, fontText, text, PresetUi.Muted);

            using (Pen pen = new Pen(PresetUi.Line)) g.DrawLine(pen, 0, r.Bottom - 1, r.Width, r.Bottom - 1);
        }

        private void PaintContentRow(Graphics g, Rectangle r, object item, bool selected)
        {
            PresetObject obj = (PresetObject)item;
            GroupType type = obj.GetGroupType();
            PresetUi.DrawBadge(g, new Rectangle(4, r.Top + 5, 32, 18), PresetService.ShortName(type), PresetUi.TypeColor(type), fontBadge);

            bool loaded = PresetService.IsLoaded(type);
            string text = loaded ? obj.Label : Lang.GetText(eLang.PresetProblemNotLoaded);
            PresetUi.DrawLine(g, text, fontText, new Rectangle(42, r.Top, r.Width - 46, r.Height), loaded ? PresetUi.Text : PresetUi.Warning);
        }

        #endregion

        #region actions

        private void Form_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
            else if (e.KeyCode == Keys.Delete && listPresets.Focused)
            {
                DeleteSelected();
            }
            else if (e.KeyCode == Keys.Enter && listPresets.Focused && SelectedPreset != null && buttonAdd.Enabled)
            {
                e.Handled = e.SuppressKeyPress = true;
                AddToRoom();
            }
            else if (e.KeyCode == Keys.F && e.Control)
            {
                textBoxSearch.Focus();
            }
        }

        private void AddToRoom()
        {
            PresetEntry preset = SelectedPreset;
            if (preset == null) return;
            PresetResult result;
            using (UndoManager.Track(preset.GetGroupTypes()))
            {
                result = PresetService.Add(preset, placeAtSavedPosition ? null : camera);
            }
            Finish(result);
        }

        private void ReplaceSelected()
        {
            PresetEntry preset = SelectedPreset;
            if (preset == null) return;
            PresetResult result;
            using (UndoManager.Track(preset.GetGroupTypes()))
            {
                result = PresetService.Replace(preset, PresetService.GetReplaceTargets(preset, selection), keepPosition);
            }
            Finish(result);
        }

        private void Finish(PresetResult result)
        {
            if (result.Problems.Count > 0)
            {
                string intro = Lang.GetText(result.Objects.Count > 0 ? eLang.PresetPartlyDone : eLang.PresetNotDone);
                MessageBox.Show(this, intro + "\n\n" + string.Join("\n", result.Problems.Distinct()), Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            if (result.Objects.Count == 0) return;
            Result = result;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void SaveSelection()
        {
            PresetEntry preset = SaveAsPreset(this, selection);
            if (preset != null) Reload(preset.FilePath);
        }

        /// <summary>Asks for a name and saves the objects as a new preset. Returns null when cancelled.</summary>
        public static PresetEntry SaveAsPreset(IWin32Window owner, List<Object3D> objects)
        {
            PresetEntry preset = PresetService.CreateFromObjects(objects);
            using (PresetEditForm form = new PresetEditForm(preset, true))
            {
                return form.ShowDialog(owner) == DialogResult.OK ? preset : null;
            }
        }

        private void EditSelected()
        {
            PresetEntry preset = SelectedPreset;
            if (preset == null) return;
            using (PresetEditForm form = new PresetEditForm(preset, false))
            {
                if (form.ShowDialog(this) == DialogResult.OK) Reload(preset.FilePath);
            }
        }

        private void DeleteSelected()
        {
            PresetEntry preset = SelectedPreset;
            if (preset == null) return;
            if (MessageBox.Show(this, string.Format(Lang.GetText(eLang.PresetDeleteQuestion), preset.Name), Text,
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK) return;
            TryFile(() => PresetFile.Delete(preset));
            Reload(null);
        }

        private void ExportSelected()
        {
            PresetEntry preset = SelectedPreset;
            if (preset == null) return;
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = Lang.GetText(eLang.PresetFileFilter) + " (*.json)|*.json";
                dialog.FileName = Path.GetFileName(preset.FilePath);
                if (dialog.ShowDialog(this) == DialogResult.OK) TryFile(() => PresetFile.WriteTo(preset, dialog.FileName));
            }
        }

        private void Import()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = Lang.GetText(eLang.PresetFileFilter) + " (*.json)|*.json";
                dialog.Multiselect = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                string lastPath = null;
                List<string> failed = new List<string>();
                foreach (string path in dialog.FileNames)
                {
                    PresetEntry preset = PresetFile.Read(path);
                    if (preset == null)
                    {
                        failed.Add(Path.GetFileName(path));
                        continue;
                    }
                    preset.Name = PresetFile.GetFreeName(preset.Name);
                    TryFile(() => PresetFile.Save(preset));
                    lastPath = preset.FilePath;
                }

                Reload(lastPath);
                if (failed.Count > 0)
                {
                    MessageBox.Show(this, Lang.GetText(eLang.PresetImportFailed) + "\n\n" + string.Join("\n", failed), Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void TryFile(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
    }
}
