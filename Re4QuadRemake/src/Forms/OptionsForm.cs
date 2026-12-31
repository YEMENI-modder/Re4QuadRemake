using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Forms
{
    public partial class OptionsForm : Form
    {
        public event EventHandler onLoadButtonClick;
        public event Class.CustomDelegates.ActivateMethod OnOKButtonClick;

        private int FrationalAmount = 9;

        private bool EnableRadioButtons = false;

        // the same choices are offered by the Welcome Wizard; the order is the order of LoadModelItaMode / LoadModelEtsMode
        public static object[] ItaModelSources { get { return new object[] { Lang.T("Load from Xfile (Default)"), Lang.T("Master ITM (BIO4\\Data)"), Lang.T("Master ITM (FILES\\STAGE\\MAIN) (Raz0r)"), Lang.T("Master ITM (BIO4\\SideLoad\\Room\\Global) (Player7z DLL)") }; } }
        public static object[] EtsModelSources { get { return new object[] { Lang.T("Load from Xfile (Default)"), Lang.T("Master ETM (BIO4\\Data)"), Lang.T("Master ETM (FILES\\STAGE\\MAIN) (Raz0r)"), Lang.T("Master ETM (BIO4\\SideLoad\\Room\\Global) (Player7z DLL)") }; } }
        public static object[] EnemyModelSources { get { return new object[] { Lang.T("Load from Xfile (Default)"), Lang.T("Load From EmXX.udas") }; } }

        private ComboBox comboBoxLoadModelEnemy;

        private PowerLib.WinForms.Controls.XGroupBox groupBoxGizmo;
        private Label labelGizmoSize, labelDescGizmoSize;
        private NumericUpDown numericGizmoSize;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleHexDecimal, toggleRestoreSession;
        private Label labelHexDecimal, labelDescHexDecimal, labelRestoreSession, labelDescRestoreSession, labelSavedPaths, labelDescSavedPaths;
        private PowerLib.WinForms.Controls.XButton buttonSavedPaths;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleAutoExpandLinks;
        private Label labelAutoExpandLinks, labelDescAutoExpandLinks;
        private ComboBox comboBoxTheme; // Dark / Light / Pink, in the place of the old Dark Mode switch
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleKeepMenusOpen, toggleShowGamePath, toggleRememberLoadFiles, toggleChooseSaveAll;
        private Label labelKeepMenusOpen, labelDescKeepMenusOpen, labelShowGamePath, labelDescShowGamePath, labelRememberLoadFiles, labelDescRememberLoadFiles, labelChooseSaveAll, labelDescChooseSaveAll;
        private JSON.EditorSession editedSession;
        private bool sessionPathsEdited;

        private void InitSessionAndNumberSettings()
        {
            var cfg = Globals.BackupConfigs;
            editedSession = cfg.RememberedSession;
            toggleHexDecimal = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.UseSplitHexDecimal };
            toggleRestoreSession = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.RestoreEditorSession };
            labelHexDecimal = OptionTitle("Split HEX and DEC fields");
            labelDescHexDecimal = OptionDescription("Show the two numeric boxes in supported properties.");
            labelRestoreSession = OptionTitle("Restore saved session on startup");
            labelDescRestoreSession = OptionDescription("Reopen the saved room, maps and files.");
            labelSavedPaths = OptionTitle("Saved session files");
            labelDescSavedPaths = OptionDescription("Edit the paths that will reopen next time.");
            toggleAutoExpandLinks = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.AutoExpandLinkedEntries };
            labelAutoExpandLinks = OptionTitle("Automatically expand linked entries");
            labelDescAutoExpandLinks = OptionDescription("Open linked AEV, ITA, ESL and effect rows automatically. Turn this off to expand individual entries by hand.");
            groupBoxTreeOption.Controls.AddRange(new Control[] { toggleAutoExpandLinks, labelAutoExpandLinks, labelDescAutoExpandLinks });
            buttonSavedPaths = PresetUi.AutoButton(Lang.T("Edit paths"), () =>
            {
                using (var dialog = new EditorSessionForm(editedSession))
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        editedSession = dialog.Session;
                        sessionPathsEdited = true;
                    }
            });
            comboBoxTheme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Font = comboBoxLoadModelEts.Font };
            comboBoxTheme.Items.AddRange(new object[] { Lang.T("Dark"), Lang.T("Light"), Lang.T("Pink") });
            comboBoxTheme.SelectedIndex = !Globals.DarkMode ? 1 : Globals.PinkTheme ? 2 : 0;
            comboBoxTheme.SelectedIndexChanged += (s, e) => panelSkyColor.BackColor = DarkMode.SkyFor(comboBoxTheme.SelectedIndex, panelSkyColor.BackColor);
            toggleDarkMode.Visible = false;
            toggleKeepMenusOpen = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.KeepMenusOpen };
            labelKeepMenusOpen = OptionTitle("Keep menus open after a click");
            labelDescKeepMenusOpen = OptionDescription("The menus of the menu bar (View, Save...) stay open until you click somewhere else.");
            toggleShowGamePath = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.ShowGamePathInSelectRoom };
            labelShowGamePath = OptionTitle("Show the game path in Select Room");
            labelDescShowGamePath = OptionDescription("The game folder can be seen and changed under the Load button.");
            toggleRememberLoadFiles = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.RememberLoadFiles };
            labelRememberLoadFiles = OptionTitle("Remember the checked types of Load Files");
            labelDescRememberLoadFiles = OptionDescription("Select Room opens with the file types you checked the last time.");
            toggleChooseSaveAll = new Re4QuadExtremeEditor.src.Controls.XToggle { Size = toggleDarkMode.Size, Checked = cfg.ChooseSaveAllFiles };
            labelChooseSaveAll = OptionTitle("Choose the files of Save All");
            labelDescChooseSaveAll = OptionDescription("Check boxes in the Save menu. A marked file type is NOT saved by Save All. Off: Save All saves every file.");
            groupBoxUIOptions.Controls.AddRange(new Control[] { toggleChooseSaveAll, labelChooseSaveAll, labelDescChooseSaveAll, comboBoxTheme, toggleKeepMenusOpen, labelKeepMenusOpen, labelDescKeepMenusOpen,
                toggleShowGamePath, labelShowGamePath, labelDescShowGamePath, toggleRememberLoadFiles, labelRememberLoadFiles, labelDescRememberLoadFiles });
            groupBoxUIOptions.Controls.AddRange(new Control[] { toggleHexDecimal, labelHexDecimal, labelDescHexDecimal,
                toggleRestoreSession, labelRestoreSession, labelDescRestoreSession, buttonSavedPaths, labelSavedPaths, labelDescSavedPaths });
        }

        private Label OptionTitle(string text) => new Label { Text = Lang.T(text), AutoSize = true, Font = labelToggleDarkMode.Font };
        private Label OptionDescription(string text) => new Label { Text = Lang.T(text), Font = labelDescDarkMode.Font, Size = labelDescDarkMode.Size };

        public static NumericUpDown NewGizmoSizeBox()
        {
            return new NumericUpDown
            {
                Minimum = Class.Gizmo.MinSizePercent,
                Maximum = Class.Gizmo.MaxSizePercent,
                Increment = 10,
                Value = Class.Gizmo.LimitSize(Class.Gizmo.SizePercent),
                Size = new Size(74, 22),
            };
        }

        /// <summary>"Gizmo" card of the General page, under UI Options.</summary>
        private void InitGizmoCard()
        {
            groupBoxGizmo = new PowerLib.WinForms.Controls.XGroupBox
            {
                Font = groupBoxUIOptions.Font,
                Anchor = groupBoxUIOptions.Anchor,
                Padding = groupBoxUIOptions.Padding,
                Size = new Size(groupBoxUIOptions.Width, 90),
                Location = new Point(groupBoxUIOptions.Left, groupBoxUIOptions.Bottom + 1), // LayoutPages stacks the cards by their Top
            };
            numericGizmoSize = NewGizmoSizeBox();
            labelGizmoSize = new Label { AutoSize = true, Font = labelToggleDarkMode.Font, Location = labelToggleDarkMode.Location };
            labelDescGizmoSize = new Label { Font = labelDescDarkMode.Font, Location = labelDescDarkMode.Location, Size = labelDescDarkMode.Size };
            groupBoxGizmo.Controls.Add(numericGizmoSize);
            groupBoxGizmo.Controls.Add(labelGizmoSize);
            groupBoxGizmo.Controls.Add(labelDescGizmoSize);
            tabPageOthers.Controls.Add(groupBoxGizmo);
            SetGizmoCardTexts();
        }

        private PowerLib.WinForms.Controls.XGroupBox groupBoxUpdates;
        private PowerLib.WinForms.Controls.XButton buttonCheckUpdates;
        private Label labelVersion, labelUpdateState;

        /// <summary>"Updates" card of the General page, under the language.</summary>
        private void InitUpdatesCard()
        {
            groupBoxUpdates = new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.T("Updates"),
                Font = groupBoxUIOptions.Font,
                Anchor = groupBoxUIOptions.Anchor,
                Padding = groupBoxUIOptions.Padding,
                Size = new Size(groupBoxUIOptions.Width, 90),
                Location = new Point(groupBoxLanguage.Left, groupBoxLanguage.Top + 1), // LayoutPages stacks the cards by their Top
            };
            labelVersion = new Label { AutoSize = true, Font = labelToggleDarkMode.Font, Text = Lang.T("Version {0}", Class.UpdateChecker.Current) };
            labelUpdateState = new Label { Font = labelDescDarkMode.Font, Size = labelDescDarkMode.Size, Text = Lang.T("See if there is a new version on GitHub.") };
            buttonCheckUpdates = PresetUi.AutoButton(Lang.T("Check for updates"), CheckUpdates);
            groupBoxUpdates.Controls.AddRange(new Control[] { buttonCheckUpdates, labelVersion, labelUpdateState });
            tabPageOthers.Controls.Add(groupBoxUpdates);
        }

        private async void CheckUpdates()
        {
            if (!buttonCheckUpdates.Enabled) return;
            Form main = Application.OpenForms.OfType<MainForm>().FirstOrDefault();
            if (main == null) return;
            buttonCheckUpdates.Enabled = false;
            await Class.UpdateChecker.CheckNow(this, main, text =>
            {
                labelUpdateState.Text = text;
                LayoutPages();
            }, Close);
            if (!IsDisposed) buttonCheckUpdates.Enabled = true;
        }

        private void SetGizmoCardTexts()
        {
            groupBoxGizmo.Text = Lang.GetText(eLang.OptionsGroupBoxGizmo);
            labelGizmoSize.Text = Lang.GetText(eLang.OptionsLabelGizmoSize);
            labelDescGizmoSize.Text = Lang.GetText(eLang.OptionsLabelDescGizmoSize);
        }

        /// <summary>"Enemies" card under the ETM one (built here so the Designer file stays untouched).</summary>
        private void InitEnemyModelSource()
        {
            Control above = groupBoxLoadEtsModels;
            var box = new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.GetText(eLang.OptionsGroupBoxLoadEnemyModels),
                Font = above.Font,
                Anchor = above.Anchor,
                Size = above.Size,
                Location = new System.Drawing.Point(above.Left, above.Bottom + 12),
            };
            comboBoxLoadModelEnemy = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = comboBoxLoadModelEts.Font,
                Location = comboBoxLoadModelEts.Location,
                Size = comboBoxLoadModelEts.Size,
                Anchor = comboBoxLoadModelEts.Anchor,
            };
            comboBoxLoadModelEnemy.Items.AddRange(EnemyModelSources);
            comboBoxLoadModelEnemy.SelectedIndex = Globals.LoadModelEnemyBin ? 1 : 0;
            box.Controls.Add(comboBoxLoadModelEnemy);
            groupBoxTextureResolution.Top += box.Height + 12;
            tabPageLoadModels.Controls.Add(box);
        }

        private Panel tabPageDeveloper;
        private Label labelPageDeveloperTitle, labelPageDeveloperSubtitle, labelDeveloperName, labelToggleDeveloperLogs, labelDescDeveloperLogs;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxDeveloperName, groupBoxDeveloperLogs;
        private ComboBox comboBoxDeveloperName;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleDeveloperLogs;

        /// <summary>"Developer" page: modder name and diagnostic logs (built here so the Designer file stays untouched).</summary>
        private void InitDeveloperPage()
        {
            Label NewLabel(Label like, Point location) => new Label { AutoSize = true, Font = like.Font, Location = location };
            PowerLib.WinForms.Controls.XGroupBox NewCard(int top, int height) => new PowerLib.WinForms.Controls.XGroupBox
            {
                Font = groupBoxLoadItaModels.Font,
                Anchor = groupBoxLoadItaModels.Anchor,
                Padding = groupBoxLoadItaModels.Padding,
                Size = new Size(groupBoxLoadItaModels.Width, height),
                Location = new Point(28, top),
            };

            labelPageDeveloperTitle = NewLabel(labelPageModelsTitle, labelPageModelsTitle.Location);
            labelPageDeveloperSubtitle = NewLabel(labelPageModelsSubtitle, labelPageModelsSubtitle.Location);

            groupBoxDeveloperName = NewCard(88, 90);
            labelDeveloperName = NewLabel(labelLoadModelIta, labelLoadModelIta.Location);
            comboBoxDeveloperName = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = comboBoxLoadModelIta.Font,
                Location = comboBoxLoadModelIta.Location,
                Size = new Size(groupBoxDeveloperName.Width - 32, comboBoxLoadModelIta.Height),
                Anchor = comboBoxLoadModelIta.Anchor,
            };
            groupBoxDeveloperName.Controls.Add(labelDeveloperName);
            groupBoxDeveloperName.Controls.Add(comboBoxDeveloperName);

            groupBoxDeveloperLogs = NewCard(190, 112);
            toggleDeveloperLogs = new Re4QuadExtremeEditor.src.Controls.XToggle
            {
                Location = toggleKeepOriginalImageResolution.Location,
                Size = toggleKeepOriginalImageResolution.Size,
                Checked = Globals.BackupConfigs.DeveloperLogs,
            };
            labelToggleDeveloperLogs = NewLabel(labelToggleKeepOriginalImageResolution, labelToggleKeepOriginalImageResolution.Location);
            labelDescDeveloperLogs = new Label
            {
                Font = labelDescKeepOriginalImageResolution.Font,
                Location = labelDescKeepOriginalImageResolution.Location,
                Size = labelDescKeepOriginalImageResolution.Size,
            };
            groupBoxDeveloperLogs.Controls.Add(toggleDeveloperLogs);
            groupBoxDeveloperLogs.Controls.Add(labelToggleDeveloperLogs);
            groupBoxDeveloperLogs.Controls.Add(labelDescDeveloperLogs);

            tabPageDeveloper = new Panel { AutoScroll = true, Dock = DockStyle.Fill, Padding = tabPageLoadModels.Padding, Visible = false, Name = "tabPageDeveloper" };
            tabPageDeveloper.Controls.Add(groupBoxDeveloperName);
            tabPageDeveloper.Controls.Add(groupBoxDeveloperLogs);
            tabPageDeveloper.Controls.Add(labelPageDeveloperSubtitle);
            tabPageDeveloper.Controls.Add(labelPageDeveloperTitle);
            panelPages.Controls.Add(tabPageDeveloper);

            comboBoxDeveloperName.Items.AddRange(DeveloperNameChoices());
            comboBoxDeveloperName.SelectedIndex = DeveloperNameIndex();

            SetDeveloperPageTexts();
        }

        private void SetDeveloperPageTexts()
        {
            labelPageDeveloperTitle.Text = Lang.GetText(eLang.OptionsListBoxSectionDeveloper);
            labelPageDeveloperSubtitle.Text = Lang.GetText(eLang.OptionsPageDeveloperSubtitle);
            groupBoxDeveloperName.Text = Lang.GetText(eLang.OptionsGroupBoxDeveloperName);
            labelDeveloperName.Text = Lang.GetText(eLang.OptionsLabelDeveloperName);
            groupBoxDeveloperLogs.Text = Lang.GetText(eLang.OptionsGroupBoxDeveloperLogs);
            labelToggleDeveloperLogs.Text = Lang.GetText(eLang.OptionsToggleDeveloperLogs);
            labelDescDeveloperLogs.Text = Lang.GetText(eLang.OptionsLabelDescDeveloperLogs);
        }

        /// <summary>Stores the Developer page in the config. True when the name changed: its menus are only built at startup.</summary>
        private bool SaveDeveloperPage()
        {
            Globals.BackupConfigs.DeveloperLogs = toggleDeveloperLogs.Checked;
            return SetDeveloperName(comboBoxDeveloperName.SelectedIndex);
        }

        /// <summary>"None", then the names of SldPreview.DeveloperNames.</summary>
        public static object[] DeveloperNameChoices()
        {
            return new object[] { Lang.GetText(eLang.OptionsDeveloperNameNone) }.Concat(SldPreview.DeveloperNames.Select(n => n[0])).ToArray();
        }

        public static int DeveloperNameIndex()
        {
            return 1 + Array.FindIndex(SldPreview.DeveloperNames, n => n[1] == (Globals.BackupConfigs.Name ?? "").Trim());
        }

        /// <summary>Stores the chosen name in the config. True when it is another one.</summary>
        public static bool SetDeveloperName(int choice)
        {
            string oldName = Globals.BackupConfigs.Name ?? "";
            int index = choice - 1;
            bool oldIsKnown = SldPreview.DeveloperNames.Any(n => n[1] == oldName.Trim());
            if (index < 0 && !oldIsKnown) return false; // "None" stays shown for a name typed by hand in the config: keep it
            string newName = index < 0 ? "" : SldPreview.DeveloperNames[index][1];
            if (newName == oldName.Trim()) return false;
            Globals.BackupConfigs.Name = newName;
            return true;
        }

        private enum ModelSource { Item, Etc, Enemy }

        private readonly List<PowerLib.WinForms.Controls.XButton> refreshButtons = new List<PowerLib.WinForms.Controls.XButton>();

        /// <summary>Puts a "Refresh" button to the right of a model source combo box.</summary>
        private void AddRefreshButton(ComboBox combo, ModelSource source)
        {
            const int width = 90, gap = 6;
            combo.Width -= width + gap;
            combo.DropDownWidth = 420; // the longest path does not fit in a narrow window
            var button = new PowerLib.WinForms.Controls.XButton
            {
                Text = Lang.GetText(eLang.OptionsButtonRefreshModels),
                Font = combo.Font,
                Size = new Size(width, combo.Height + 2),
                Location = new Point(combo.Right + gap, combo.Top - 1),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                RoundedRectangleCornerRadius = 6,
                Enabled = combo.SelectedIndex > 0, // nothing to check for the Xfile models
                AccessibleName = Lang.GetText(eLang.OptionsButtonRefreshModels) + " " + source,
            };
            // an XButton does not dim its text by itself; Shown = after the theme was applied
            EventHandler dim = (s, e) => button.ForeColor = button.Enabled ? (Globals.DarkMode ? Color.White : SystemColors.ControlText)
                : (Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(92) : SystemColors.GrayText);
            button.EnabledChanged += dim;
            Shown += dim;
            combo.SelectedIndexChanged += (s, e) => button.Enabled = combo.SelectedIndex > 0;
            button.Click += (s, e) => { if (button.Enabled) RefreshModels(source); };
            combo.Parent.Controls.Add(button);
            refreshButtons.Add(button);
        }

        /// <summary>Applies the selected source, compares the hashes and reloads only when something changed.</summary>
        private void RefreshModels(ModelSource source)
        {
            if (source == ModelSource.Item)
            {
                Globals.LoadModelIta = Globals.BackupConfigs.LoadModelIta = (LoadModelItaMode)comboBoxLoadModelIta.SelectedIndex;
            }
            else if (source == ModelSource.Etc)
            {
                Globals.LoadModelEts = Globals.BackupConfigs.LoadModelEts = (LoadModelEtsMode)comboBoxLoadModelEts.SelectedIndex;
            }
            else
            {
                Globals.LoadModelEnemyBin = Globals.BackupConfigs.LoadModelEnemyBin = comboBoxLoadModelEnemy.SelectedIndex == 1;
            }
            JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs);

            string title = Lang.GetText(eLang.OptionsRefreshModelsTitle);
            bool found = true, changed = false;
            try
            {
                LoadingForm.RunWithLoading(title, setStatus =>
                {
                    Class.ItmModels.ForgetResolvedPaths();
                    if (source == ModelSource.Item)
                    {
                        string path = Class.ItmModels.ResolveItmPath();
                        found = path != null;
                        changed = found && Class.ItmModels.HasSourceChanged(path);
                    }
                    else if (source == ModelSource.Etc)
                    {
                        string path = Class.EtmModels.ResolveEtmPath();
                        found = path != null;
                        changed = found && Class.EtmModels.HasSourceChanged(path);
                    }
                    else
                    {
                        found = !string.IsNullOrEmpty(Globals.DirectoryUHDRE4) && Directory.Exists(Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "Em"));
                        changed = found && Class.GameFile.AnyChanged();
                    }

                    if (!changed) return;

                    setStatus(Lang.T("Reloading models..."));
                    // the three loaders share the same GL textures, so they are dropped together
                    Class.ItmModels.Clear();
                    Class.EmModels.Clear();
                    Class.GameFile.Forget();
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            OnOKButtonClick?.Invoke(); // redraw the main window
            eLang message = !found ? eLang.OptionsRefreshModelsNotFound
                : changed ? eLang.OptionsRefreshModelsReloaded : eLang.OptionsRefreshModelsNoChange;
            MessageBox.Show(Lang.GetText(message), title);
        }

        public OptionsForm()
        {
            InitializeComponent();
            KeyPreview = true;
            Size = MinimumSize;
            InitDeveloperPage();
            InitUiEditorPage();

            // Native scrollbar theme: DarkMode.Apply/ApplyLight (called below) themes
            // tabPageDiretory/tabPageOthers/tabPageNumbers/tabPageLoadModels (AutoScroll
            // panels) on the first pass, but their internal scrollbar HWND can still be
            // created lazily after layout - retry once shown to catch that case.
            Shown += (s, e) => DarkMode.RefreshNativeScrollbar(tabPageDiretory);
            Shown += (s, e) => DarkMode.RefreshNativeScrollbar(tabPageOthers);
            Shown += (s, e) => DarkMode.RefreshNativeScrollbar(tabPageNumbers);
            Shown += (s, e) => DarkMode.RefreshNativeScrollbar(tabPageLoadModels);
            Shown += (s, e) => DarkMode.RefreshNativeScrollbar(tabPageDeveloper);

            // Keep the "..." browse buttons next to their textboxes: the tab control is wider
            // than its host panel, so anchor-based layout pushes them out of the visible area.
            tabPageDiretory.SizeChanged += (s, e) => LayoutDirectoryRows();
            panelTabHost.SizeChanged += (s, e) => LayoutDirectoryRows();
            Shown += (s, e) => LayoutDirectoryRows();

            // Cards: equal left/right margins, rows re-flowed from real text heights.
            tabPageDiretory.SizeChanged += (s, e) => LayoutPages();
            tabPageOthers.SizeChanged += (s, e) => LayoutPages();
            tabPageNumbers.SizeChanged += (s, e) => LayoutPages();
            tabPageLoadModels.SizeChanged += (s, e) => LayoutPages();
            tabPageDeveloper.SizeChanged += (s, e) => LayoutPages();
            Shown += (s, e) => LayoutPages();
            Shown += (s, e) => DarkMode.RefreshNativeScrollbar(tabPageUiEditor);

            listBoxSections.DrawMode = DrawMode.OwnerDrawFixed;
            listBoxSections.DrawItem += ListBoxSections_DrawItem;

            // Previously hardcoded as "Directory"/"Other"/"Load models" strings directly in
            // the Designer - moved here so they follow the selected language like every other
            // UI string (see eLang.OptionsListBoxSectionDirectory/Other/LoadModels/Numbers).
            // "Other" was split in the redesign into "General" (UI/selection/panel side/
            // language/colors) and "Numbers" (item rotations + float style), so there are now
            // four sections instead of three - see the `pages` property below.
            listBoxSections.Items.Add(Lang.GetText(eLang.OptionsListBoxSectionDirectory));
            listBoxSections.Items.Add(Lang.GetText(eLang.OptionsListBoxSectionOther));
            listBoxSections.Items.Add(Lang.GetText(eLang.OptionsListBoxSectionNumbers));
            listBoxSections.Items.Add(Lang.GetText(eLang.OptionsListBoxSectionLoadModels));
            listBoxSections.Items.Add(Lang.GetText(eLang.OptionsListBoxSectionDeveloper));
            listBoxSections.Items.Add(Lang.T("UI Editor"));

            comboBoxLanguage.Items.Add(Lang.GetText(eLang.OptionsUseInternalLanguage));

            comboBoxLanguage.Items.AddRange(Globals.Langs.ToArray());
            int langIndex = comboBoxLanguage.Items.IndexOf(new JSON.LangObjForList(Globals.BackupConfigs.LangID, "", ""));
            if (langIndex == -1 || Globals.BackupConfigs.LoadLangTranslation == false)
            {
                langIndex = 0;
            }
            comboBoxLanguage.SelectedIndex = langIndex;

            comboBoxItemRotationOrder.Items.AddRange(Utils.ItemRotationOrderForListBox());

            comboBoxLoadModelIta.Items.AddRange(ItaModelSources);
            comboBoxLoadModelIta.SelectedIndex = (int)Globals.LoadModelIta;
            comboBoxLoadModelIta.SelectedIndexChanged += ComboBoxLoadModel_WarnOnMasterDataSelected;

            comboBoxLoadModelEts.Items.AddRange(EtsModelSources);
            comboBoxLoadModelEts.SelectedIndex = (int)Globals.LoadModelEts;
            comboBoxLoadModelEts.SelectedIndexChanged += ComboBoxLoadModel_WarnOnMasterDataSelected;
            toggleKeepOriginalImageResolution.Checked = Globals.KeepOriginalImageResolution;
            InitEnemyModelSource();
            InitGizmoCard();
            InitUpdatesCard();
            InitSessionAndNumberSettings();
            AddRefreshButton(comboBoxLoadModelIta, ModelSource.Item);
            AddRefreshButton(comboBoxLoadModelEts, ModelSource.Etc);
            AddRefreshButton(comboBoxLoadModelEnemy, ModelSource.Enemy);

            textBoxXfileDiretory.Text = Globals.xfileDiretory;
            textBoxXscrDiretory.Text = Globals.xscrDiretory;
            textBoxDirectoryUHDRE4.Text = Globals.DirectoryUHDRE4;
            panelSkyColor.BackColor = Globals.SkyColor;

            ConfigFrationalSymbol frationalSymbol = Globals.FrationalSymbol;
            switch (frationalSymbol)
            {
                case ConfigFrationalSymbol.AcceptsCommaAndPeriod_OutputComma:
                    radioButtonAcceptsCommaAndPeriod.Checked = true;
                    radioButtonOutputComma.Checked = true;
                    break;
                case ConfigFrationalSymbol.OnlyAcceptComma:
                    radioButtonOnlyAcceptComma.Checked = true;
                    radioButtonOutputComma.Checked = true;
                    groupBoxOutputFractionalSymbol.Enabled = false;
                    break;
                case ConfigFrationalSymbol.OnlyAcceptPeriod:
                    radioButtonOnlyAcceptPeriod.Checked = true;
                    radioButtonOutputPeriod.Checked = true;
                    groupBoxOutputFractionalSymbol.Enabled = false;
                    break;
             case ConfigFrationalSymbol.AcceptsCommaAndPeriod_OutputPeriod:
                default:
                    radioButtonAcceptsCommaAndPeriod.Checked = true;
                    radioButtonOutputPeriod.Checked = true;
                    break;
            }

            FrationalAmount = Globals.FrationalAmount;
            labelFrationalAmount.Text = FrationalAmount.ToString();

            checkBoxDisableItemRotations.Checked = Globals.ItemDisableRotationAll;
            checkBoxIgnoreRotationForZeroXYZ.Checked = Globals.ItemDisableRotationIfXorYorZequalZero;
            checkBoxIgnoreRotationForZisNotGreaterThanZero.Checked = Globals.ItemDisableRotationIfZisNotGreaterThanZero;
            numericUpDownDivider.Value = (decimal)Globals.ItemRotationCalculationDivider;
            numericUpDownMultiplier.Value = (decimal)Globals.ItemRotationCalculationMultiplier;
            comboBoxItemRotationOrder.SelectedIndex = (int)Globals.ItemRotationOrder;

            toggleDarkMode.Checked = Globals.DarkMode;
            togglePerformanceMonitor.Checked = Globals.PerformanceMonitorEnabled;
            toggleHideMoveCameraPage.Checked = Globals.HideMoveCameraPage;
            toggleAutoMoveToObjectOnTreeSelect.Checked = Globals.AutoMoveToObjectOnTreeSelect;
            toggleSelectWithLeftClick.Checked = Globals.SelectWithLeftClick;
            toggleSaveShowOptions.Checked = Globals.SaveShowOptions;

            radioButtonPanelSideRight.Checked = Globals.PanelSide == PanelSide.Right;
            radioButtonPanelSideLeft.Checked = Globals.PanelSide != PanelSide.Right;

            listBoxSections.SelectedIndex = 0;
            ShowPage(0);

            EnableRadioButtons = true;

            if (Lang.LoadedTranslation)
            {
                StartUpdateTranslation();
            }
        }

        private void OptionsForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        }

        /// <summary>
        /// The ListBox on the side works as the section selector: it just shows the matching
        /// page Panel (see panelPages/ShowPage) and hides the others.
        /// </summary>
        private void listBoxSections_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxSections.SelectedIndex < 0 || listBoxSections.SelectedIndex >= pages.Length)
            {
                return;
            }

            ShowPage(listBoxSections.SelectedIndex);
        }

        // The four section pages (Directory / General / Numbers / Load models), in the same
        // order as listBoxSections. Plain Panels stacked with Dock=Fill - only one visible at
        // a time. "Numbers" (item rotations + float/fractional style) was split out of the
        // old combined "Other" page during the redesign so each page stays focused.
        private Panel[] pages => new Panel[] { tabPageDiretory, tabPageOthers, tabPageNumbers, tabPageLoadModels, tabPageDeveloper, tabPageUiEditor };

        private void ShowPage(int index)
        {
            Panel[] all = pages;
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Visible = i == index;
            }
        }

        /// <summary>
        /// Warns the user when they switch either Load Model combo box to "Master ITM/ETM
        /// (Data)": that mode reads straight from the master data files instead of the default
        /// Xfile path, which increases load time and can drop frames. Fires only on the user's
        /// own selection (SelectedIndexChanged also fires for the initial Items.Add/SelectedIndex
        /// set above, which is not a user action and should never warn).
        /// </summary>
        private void ComboBoxLoadModel_WarnOnMasterDataSelected(object sender, EventArgs e)
        {
            if (!(sender is ComboBox comboBox) || comboBox.SelectedIndex < 1)
            {
                return;
            }

            MessageBox.Show(
                Lang.GetText(eLang.OptionsFormLoadModelSourceWarningDialog),
                Lang.GetText(eLang.OptionsFormLoadModelSourceWarningTitle),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        /// <summary>
        /// Desenha cada item da listBoxSections com um destaque de "seção selecionada" mais claro
        /// (barra de cor + fundo) do que a seleção padrão de um ListBox comum, para reforçar
        /// visualmente que funciona como navegação de categorias, não como uma lista qualquer.
        /// </summary>
        private void ListBoxSections_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color backColor = selected
                ? (Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(60) : SystemColors.Highlight)
                : (Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(45) : SystemColors.Window);
            Color foreColor = selected
                ? (Globals.DarkMode ? Color.White : SystemColors.HighlightText)
                : (Globals.DarkMode ? Color.FromArgb(220, 220, 220) : SystemColors.ControlText);
            Color accentColor = Re4QuadExtremeEditor.src.DarkMode.AccentColor;

            using (SolidBrush backBrush = new SolidBrush(backColor))
            {
                e.Graphics.FillRectangle(backBrush, e.Bounds);
            }

            if (selected)
            {
                using (SolidBrush accentBrush = new SolidBrush(accentColor))
                {
                    e.Graphics.FillRectangle(accentBrush, new Rectangle(e.Bounds.X, e.Bounds.Y, 4, e.Bounds.Height));
                }
            }

            string text = listBoxSections.Items[e.Index].ToString();
            TextRenderer.DrawText(
                e.Graphics,
                text,
                e.Font,
                new Rectangle(e.Bounds.X + 14, e.Bounds.Y, e.Bounds.Width - 14, e.Bounds.Height),
                foreColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void linkLabelMissingXfileXscar_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            const string urlNormal = "https://www.mediafire.com/file/ln05hjl9yce8haa/Xfile%2BXscar.rar/file";
            const string urlHd = "https://www.mediafire.com/file/2fijuplkiej1uyy/Xfile%2BXcar_Hd_(without_Enemy).zip/file";

            DialogResult result = MessageBox.Show(
                Lang.T("Choose which version to download:\n\nYES = Xfile+Xscar (Normal)\nNO = Xfile+Xscar HD (without Enemy)"),
                Lang.T("Download Xfile+Xscar"),
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            try
            {
                if (result == DialogResult.Yes)
                {
                    System.Diagnostics.Process.Start(urlNormal);
                }
                else if (result == DialogResult.No)
                {
                    System.Diagnostics.Process.Start(urlHd);
                }
            }
            catch { /* navegador não pôde ser aberto */ }
        }

        private void buttonOK_Click(object sender, EventArgs e)
        {
            // Xfile / Xscar are optional: empty = "I don't have them", no warning. Only a typed folder that does not exist is warned about.
            bool xfileOk = textBoxXfileDiretory.Text.Length == 0 || Directory.Exists(textBoxXfileDiretory.Text);
            bool xscrOk = textBoxXscrDiretory.Text.Length == 0 || Directory.Exists(textBoxXscrDiretory.Text);
            bool xfileXscrValid = xfileOk && xscrOk;

            if (!xfileXscrValid)
            {
                // Previously this blocked saving entirely. Now it's a warning: settings
                // still get saved below (xfile/xscr just get saved as whatever the user
                // typed, valid or not), so the user isn't forced to have them set up
                // before they can save anything else in this dialog.
                MessageBox.Show(Lang.GetText(eLang.OptionsFormDiretoryMessageBoxDialog), Lang.GetText(eLang.OptionsFormDiretoryMessageBoxTitle));
            }

            {
                if (textBoxXscrDiretory.Text.Length > 0 && textBoxXscrDiretory.Text[textBoxXscrDiretory.Text.Length - 1] != '\\')
                {
                    textBoxXscrDiretory.Text += "\\";
                }
                if (textBoxXfileDiretory.Text.Length > 0 && textBoxXfileDiretory.Text[textBoxXfileDiretory.Text.Length - 1] != '\\')
                {
                    textBoxXfileDiretory.Text += "\\";
                }


                bool ForceReload = checkBoxForceReloadModels.Checked;
                bool DiretoryChanged = false;

                if (textBoxXfileDiretory.Text != Globals.BackupConfigs.xfileDiretory || textBoxXscrDiretory.Text != Globals.BackupConfigs.xscrDiretory)
                {
                    DiretoryChanged = true;
                }

                Globals.SkyColor = panelSkyColor.BackColor;
                Globals.xfileDiretory = textBoxXfileDiretory.Text;
                Globals.xscrDiretory = textBoxXscrDiretory.Text;

                Globals.DirectoryUHDRE4 = textBoxDirectoryUHDRE4.Text;
                if (!string.IsNullOrEmpty(Globals.DirectoryUHDRE4) && Globals.DirectoryUHDRE4[Globals.DirectoryUHDRE4.Length - 1] != '\\')
                {
                    Globals.DirectoryUHDRE4 += "\\";
                }
                Globals.BackupConfigs.DirectoryUHDRE4 = Globals.DirectoryUHDRE4;

                if (radioButtonAcceptsCommaAndPeriod.Checked && radioButtonOutputComma.Checked)
                {
                    Globals.FrationalSymbol = ConfigFrationalSymbol.AcceptsCommaAndPeriod_OutputComma;
                }
                else if (radioButtonAcceptsCommaAndPeriod.Checked && radioButtonOutputPeriod.Checked)
                {
                    Globals.FrationalSymbol = ConfigFrationalSymbol.AcceptsCommaAndPeriod_OutputPeriod;
                }
                else if (radioButtonOnlyAcceptComma.Checked)
                {
                    Globals.FrationalSymbol = ConfigFrationalSymbol.OnlyAcceptComma;
                }
                else if (radioButtonOnlyAcceptPeriod.Checked)
                {
                    Globals.FrationalSymbol = ConfigFrationalSymbol.OnlyAcceptPeriod;
                }

                Globals.FrationalAmount = FrationalAmount;

                Globals.ItemDisableRotationAll = checkBoxDisableItemRotations.Checked;
                Globals.ItemDisableRotationIfXorYorZequalZero = checkBoxIgnoreRotationForZeroXYZ.Checked;
                Globals.ItemDisableRotationIfZisNotGreaterThanZero = checkBoxIgnoreRotationForZisNotGreaterThanZero.Checked;
                Globals.ItemRotationCalculationDivider = (float)numericUpDownDivider.Value;
                Globals.ItemRotationCalculationMultiplier = (float)numericUpDownMultiplier.Value;
                Globals.ItemRotationOrder = (ObjRotationOrder)comboBoxItemRotationOrder.SelectedIndex;
                Globals.LoadModelIta = (LoadModelItaMode)comboBoxLoadModelIta.SelectedIndex;
                Globals.LoadModelEts = (LoadModelEtsMode)comboBoxLoadModelEts.SelectedIndex;
                Globals.LoadModelEnemyBin = comboBoxLoadModelEnemy.SelectedIndex == 1;
                Globals.BackupConfigs.LoadModelEnemyBin = Globals.LoadModelEnemyBin;
                Class.EmModels.Clear(); // the game folder or texture size may have changed


                Globals.BackupConfigs.SkyColor = Globals.SkyColor;
                Globals.BackupConfigs.GizmoSize = Class.Gizmo.SizePercent = (int)numericGizmoSize.Value;
                Globals.BackupConfigs.xfileDiretory = Globals.xfileDiretory;
                Globals.BackupConfigs.xscrDiretory = Globals.xscrDiretory;
                Globals.BackupConfigs.FrationalAmount = Globals.FrationalAmount;
                Globals.BackupConfigs.FrationalSymbol = Globals.FrationalSymbol;
                Globals.BackupConfigs.ItemDisableRotationAll = Globals.ItemDisableRotationAll;
                Globals.BackupConfigs.ItemDisableRotationIfXorYorZequalZero = Globals.ItemDisableRotationIfXorYorZequalZero;
                Globals.BackupConfigs.ItemDisableRotationIfZisNotGreaterThanZero = Globals.ItemDisableRotationIfZisNotGreaterThanZero;
                Globals.BackupConfigs.ItemRotationCalculationDivider = Globals.ItemRotationCalculationDivider;
                Globals.BackupConfigs.ItemRotationCalculationMultiplier = Globals.ItemRotationCalculationMultiplier;
                Globals.BackupConfigs.ItemRotationOrder = Globals.ItemRotationOrder;
                Globals.BackupConfigs.LoadModelIta = Globals.LoadModelIta;
                Globals.BackupConfigs.LoadModelEts = Globals.LoadModelEts;
                // Changing the texture resolution rule invalidates every ITM/ETM model/texture already
                // loaded (they were built with the old rule): free them so they are rebuilt below.
                bool keepOriginalResolution = toggleKeepOriginalImageResolution.Checked;
                if (Globals.KeepOriginalImageResolution != keepOriginalResolution)
                {
                    Class.ItmModels.Clear();
                }
                Globals.KeepOriginalImageResolution = keepOriginalResolution;
                Globals.BackupConfigs.KeepOriginalImageResolution = Globals.KeepOriginalImageResolution;

                Globals.DarkMode = comboBoxTheme.SelectedIndex != 1;
                Globals.PinkTheme = comboBoxTheme.SelectedIndex == 2;
                Globals.BackupConfigs.PinkTheme = Globals.PinkTheme;
                Globals.BackupConfigs.KeepMenusOpen = toggleKeepMenusOpen.Checked;
                Globals.BackupConfigs.ShowGamePathInSelectRoom = toggleShowGamePath.Checked;
                Globals.BackupConfigs.RememberLoadFiles = toggleRememberLoadFiles.Checked;
                Globals.BackupConfigs.ChooseSaveAllFiles = toggleChooseSaveAll.Checked;
                Globals.PerformanceMonitorEnabled = togglePerformanceMonitor.Checked;
                Globals.HideMoveCameraPage = toggleHideMoveCameraPage.Checked;
                Globals.AutoMoveToObjectOnTreeSelect = toggleAutoMoveToObjectOnTreeSelect.Checked;
                Globals.SelectWithLeftClick = toggleSelectWithLeftClick.Checked;
                Globals.SaveShowOptions = toggleSaveShowOptions.Checked;
                Globals.BackupConfigs.SaveShowOptions = Globals.SaveShowOptions;
                Globals.BackupConfigs.DarkMode = Globals.DarkMode;
                Globals.BackupConfigs.PerformanceMonitorEnabled = Globals.PerformanceMonitorEnabled;
                Globals.BackupConfigs.HideMoveCameraPage = Globals.HideMoveCameraPage;
                Globals.BackupConfigs.UseSplitHexDecimal = toggleHexDecimal.Checked;
                Globals.BackupConfigs.RestoreEditorSession = toggleRestoreSession.Checked;
                Globals.BackupConfigs.AutoExpandLinkedEntries = toggleAutoExpandLinks.Checked;
                Globals.BackupConfigs.RememberedSession = editedSession;
                Globals.BackupConfigs.AutoMoveToObjectOnTreeSelect = Globals.AutoMoveToObjectOnTreeSelect;
                Globals.BackupConfigs.SelectWithLeftClick = Globals.SelectWithLeftClick;

                PanelSide selectedSide = radioButtonPanelSideRight.Checked ? PanelSide.Right : PanelSide.Left;
                bool modeChanged = selectedSide != Globals.PanelSide;

                if (Globals.DarkMode)
                    ApplyDarkMode(Application.OpenForms.Cast<Form>().ToList());
                else
                    ApplyLightMode(Application.OpenForms.Cast<Form>().ToList());

                var mainForm = Application.OpenForms.OfType<MainForm>().FirstOrDefault();
                mainForm?.SetPerformanceMonitorVisible(Globals.PerformanceMonitorEnabled);
                mainForm?.ApplyHideMoveCameraPage();
                mainForm?.ApplyPropertySearchBarTheme();
                mainForm?.InvalidateLinkedEntries();
                if (sessionPathsEdited && mainForm != null) mainForm.SessionPathsEdited = true;

                if (modeChanged)
                {
                    Globals.PanelSide = selectedSide;
                    Globals.BackupConfigs.PanelSide = Globals.PanelSide;
                }

                string oldLangID = Globals.BackupConfigs.LangID;
                bool oldLoadLang = Globals.BackupConfigs.LoadLangTranslation;

                if (comboBoxLanguage.SelectedIndex <= 0)
                {
                    Globals.BackupConfigs.LoadLangTranslation = false;
                    Globals.BackupConfigs.LangID = "";
                }
                else 
                {
                    var langSelected = (JSON.LangObjForList)comboBoxLanguage.SelectedItem;
                    Globals.BackupConfigs.LoadLangTranslation = true;
                    Globals.BackupConfigs.LangID = langSelected.LangID;
                }

                bool developerNameChanged = SaveDeveloperPage();
                SaveUiEditorPage();

                mainForm?.CollectShowOptionsState();
                JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs);

                bool languageChanged = oldLoadLang != Globals.BackupConfigs.LoadLangTranslation
                    || !string.Equals(oldLangID ?? "", Globals.BackupConfigs.LangID ?? "", System.StringComparison.Ordinal);

                if (modeChanged)
                {
                    mainForm?.RebuildUIForMode();
                }


                panelPages.Enabled = false;
                checkBoxForceReloadModels.Enabled = false;
                buttonCancel.Enabled = false;
                buttonOK.Enabled = false;

                if (ForceReload || DiretoryChanged)
                {
                    Class.ModelReloader.Run(ForceReload);
                }

                onLoadButtonClick?.Invoke("", new EventArgs());
                OnOKButtonClick?.Invoke();

                bool restart = false;
                if (developerNameChanged)
                {
                    restart = MessageBox.Show(Lang.GetText(eLang.OptionsDeveloperNameChangedMessage),
                        Lang.GetText(eLang.OptionsListBoxSectionDeveloper), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
                }

                Close();

                if (languageChanged && !restart && mainForm != null)
                {
                    mainForm.BeginInvoke(new System.Action(mainForm.ApplyLanguage));
                }

                if (restart && mainForm != null)
                {
                    // Runs after this dialog is gone, on the main form's own message loop.
                    mainForm.BeginInvoke(new System.Action(() => mainForm.RestartApplicationForLanguageChange()));
                }
            }
        }

        /// <summary>
        /// Keeps each "..." browse button pinned to the right edge of its own card
        /// (groupBoxDiretory/groupBoxGamePath, both Anchored Left+Right so their own Width
        /// already tracks the page) and the textbox next to it sized to fill the remaining
        /// space. Anchor alone can't do this because the button must stay a fixed width while
        /// the textbox grows/shrinks - this re-derives textBox.Width from the card's current
        /// ClientSize every time it (or the window) is resized.
        /// </summary>
        private bool layoutPagesBusy = false;

        /// <summary>
        /// Re-flows every page: cards get the same margin on both sides (the designer's fixed
        /// 498px cards left 28px on the left but 56px on the right), toggle rows are
        /// right-aligned and re-stacked using the real wrapped height of their description
        /// (Inter is wider than the font the 28px heights were drawn for, so 2-3 line texts were
        /// clipped), and cards are stacked with a constant gap.
        /// </summary>
        private void LayoutPages()
        {
            if (layoutPagesBusy) return;
            layoutPagesBusy = true;
            try
            {
                const int margin = 28, gap = 16;
                Panel[] pageList = pages;
                foreach (Panel page in pageList)
                {
                    int cardWidth = Math.Max(420, page.ClientSize.Width - 2 * margin);
                    var cards = new List<Control>();
                    foreach (Control c in page.Controls)
                    {
                        if (c is PowerLib.WinForms.Controls.XGroupBox) cards.Add(c);
                    }
                    cards.Sort((a, b) => a.Top.CompareTo(b.Top));

                    int y = 0; bool firstCard = true;
                    foreach (Control c in cards)
                    {
                        PowerLib.WinForms.Controls.XGroupBox card = (PowerLib.WinForms.Controls.XGroupBox)c;
                        if (firstCard) { y = card.Top; firstCard = false; }
                        card.Left = margin;
                        card.Width = cardWidth;
                        PushContentBelowTitle(card);
                        FlowToggleRows(card);
                        card.Top = y;
                        y = card.Bottom + gap;
                    }
                }
                LayoutDirectoryRows();
            }
            finally { layoutPagesBusy = false; }
        }

        private readonly HashSet<Control> cardsShifted = new HashSet<Control>();

        /// <summary>
        /// XGroupBox paints its title in the top strip (title font height) and only its
        /// DisplayRectangle starts below it, but child Locations are plain client coordinates -
        /// the designer put the first control at y=8, i.e. right on top of the title text (the
        /// overlap seen in the Language / Colors / UI Options cards). Once per card, everything
        /// is moved below the title strip and inside the left padding, and the card grows by
        /// the same amount.
        /// </summary>
        private void PushContentBelowTitle(PowerLib.WinForms.Controls.XGroupBox card)
        {
            if (cardsShifted.Contains(card) || card.Controls.Count == 0) return;
            cardsShifted.Add(card);

            Rectangle disp = card.DisplayRectangle;
            int minTop = int.MaxValue, minLeft = int.MaxValue;
            foreach (Control c in card.Controls)
            {
                minTop = Math.Min(minTop, c.Top);
                minLeft = Math.Min(minLeft, c.Left);
            }
            int dy = Math.Max(0, disp.Top + 6 - minTop);
            int dx = Math.Max(0, card.Padding.Left - minLeft);
            if (dy == 0 && dx == 0) return;

            foreach (Control c in card.Controls)
            {
                c.Left += dx;
                c.Top += dy;
            }
            card.Height += dy;
        }

        private void FlowToggleRows(PowerLib.WinForms.Controls.XGroupBox card)
        {
            Control[][] rows = null;
            if (card == groupBoxUIOptions)
                rows = new Control[][] {
                    new Control[] { comboBoxTheme, labelToggleDarkMode, labelDescDarkMode, panelRowSepUI1 },
                    new Control[] { togglePerformanceMonitor, labelTogglePerformanceMonitor, labelDescPerformanceMonitor, panelRowSepUI2 },
                    new Control[] { toggleHideMoveCameraPage, labelToggleHideMoveCameraPage, labelDescHideMoveCameraPage, panelRowSepUI3 },
                    new Control[] { toggleSaveShowOptions, labelToggleSaveShowOptions, labelDescSaveShowOptions, null },
                    new Control[] { toggleKeepMenusOpen, labelKeepMenusOpen, labelDescKeepMenusOpen, null },
                    new Control[] { toggleShowGamePath, labelShowGamePath, labelDescShowGamePath, null },
                    new Control[] { toggleRememberLoadFiles, labelRememberLoadFiles, labelDescRememberLoadFiles, null },
                    new Control[] { toggleChooseSaveAll, labelChooseSaveAll, labelDescChooseSaveAll, null },
                    new Control[] { toggleHexDecimal, labelHexDecimal, labelDescHexDecimal, null },
                    new Control[] { toggleRestoreSession, labelRestoreSession, labelDescRestoreSession, null },
                    new Control[] { buttonSavedPaths, labelSavedPaths, labelDescSavedPaths, null } };
            else if (card == groupBoxTreeOption)
                rows = new Control[][] {
                    new Control[] { toggleAutoMoveToObjectOnTreeSelect, labelToggleAutoMoveToObjectOnTreeSelect, labelDescAutoMoveToObject, panelRowSepTree1 },
                    new Control[] { toggleSelectWithLeftClick, labelToggleSelectWithLeftClick, labelDescSelectWithLeftClick, null },
                    new Control[] { toggleAutoExpandLinks, labelAutoExpandLinks, labelDescAutoExpandLinks, null } };
            else if (card == groupBoxTextureResolution)
                rows = new Control[][] {
                    new Control[] { toggleKeepOriginalImageResolution, labelToggleKeepOriginalImageResolution, labelDescKeepOriginalImageResolution, null } };
            else if (card == groupBoxGizmo)
                rows = new Control[][] { new Control[] { numericGizmoSize, labelGizmoSize, labelDescGizmoSize, null } };
            else if (card == groupBoxUpdates)
                rows = new Control[][] { new Control[] { buttonCheckUpdates, labelVersion, labelUpdateState, null } };
            else if (card == groupBoxDeveloperLogs)
                rows = new Control[][] { new Control[] { toggleDeveloperLogs, labelToggleDeveloperLogs, labelDescDeveloperLogs, null } };
            else if (card == groupBoxPanelSide)
            {
                labelDescPanelSide.Width = card.Width - card.Padding.Horizontal;
                FitLabelHeight(labelDescPanelSide);
                card.Height = labelDescPanelSide.Bottom + card.Padding.Bottom + 12;
                return;
            }
            if (rows == null) return;

            // client coordinates: content spans Padding.Left .. Width - Padding.Right and starts
            // below the title strip (DisplayRectangle.Top)
            int left = card.Padding.Left;
            int right = card.Width - card.Padding.Right;
            int y = card.DisplayRectangle.Top + 6;
            foreach (Control[] r in rows)
            {
                if (r[0] == null) continue;
                Control toggle = r[0], title = r[1];
                Label desc = (Label)r[2];
                Control sep = r[3];

                toggle.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                toggle.Left = right - toggle.Width;
                toggle.Top = y;
                title.Left = left;
                title.Top = y + 2;
                desc.Left = left;
                desc.Top = title.Bottom + 4;
                desc.Width = toggle.Left - 12 - desc.Left;
                FitLabelHeight(desc);

                int bottom = Math.Max(desc.Bottom, toggle.Bottom);
                if (sep != null)
                {
                    sep.Left = left;
                    sep.Width = right - left;
                    sep.Top = bottom + 8;
                    y = sep.Bottom + 8;
                }
                else
                {
                    y = bottom + 4;
                }
            }
            card.Height = y + card.Padding.Bottom + 6;
        }

        private static void FitLabelHeight(Label label)
        {
            Size m = TextRenderer.MeasureText(label.Text, label.Font, new Size(label.Width, 0), TextFormatFlags.WordBreak);
            label.AutoSize = false;
            label.Height = m.Height + 6;
        }

        private void LayoutDirectoryRows()
        {
            FitBrowseRow(groupBoxDiretory, textBoxXfileDiretory, buttonXfileDiretory);
            FitBrowseRow(groupBoxDiretory, textBoxXscrDiretory, buttonXscrDiretory);
            FitBrowseRow(groupBoxGamePath, textBoxDirectoryUHDRE4, buttonDirectoryUHDRE4);
        }

        private static void FitBrowseRow(Control group, Control textBox, Control button)
        {
            // DisplayRectangle.Width is the group box's content width (ClientSize minus its
            // Padding) - child controls are positioned relative to that content area, so the
            // button's target Left has to be measured from it rather than from ClientSize.Width
            // directly or it would sit too far right/left depending on the card's padding.
            // Child Locations are CLIENT coordinates (0,0 = card corner, title strip included),
            // not DisplayRectangle coordinates, so the right edge is Width - Padding.Right.
            int contentRight = group.Width - group.Padding.Right;
            button.Left = contentRight - button.Width;
            textBox.Width = Math.Max(50, button.Left - 6 - textBox.Left);
        }

        private void buttonXfileDiretory_Click(object sender, EventArgs e)
        {
            folderBrowserDialogDiretory.Description = Lang.GetText(eLang.OptionsFormSelectDiretoryXFILE);
            folderBrowserDialogDiretory.SelectedPath = "";
            if (Directory.Exists(textBoxXfileDiretory.Text))
            {
                folderBrowserDialogDiretory.SelectedPath = textBoxXfileDiretory.Text;
            }
            if (folderBrowserDialogDiretory.ShowDialog() == DialogResult.OK)
            {
                textBoxXfileDiretory.Text = folderBrowserDialogDiretory.SelectedPath;
                if (textBoxXfileDiretory.Text[textBoxXfileDiretory.Text.Length -1] != '\\')
                {
                    textBoxXfileDiretory.Text += "\\";
                }
            }
        }

        private void buttonXscrDiretory_Click(object sender, EventArgs e)
        {
            folderBrowserDialogDiretory.Description = Lang.GetText(eLang.OptionsFormSelectDiretoryXSCR);
            folderBrowserDialogDiretory.SelectedPath = "";
            if (Directory.Exists(textBoxXscrDiretory.Text))
            {
                folderBrowserDialogDiretory.SelectedPath = textBoxXscrDiretory.Text;
            }
            if (folderBrowserDialogDiretory.ShowDialog() == DialogResult.OK)
            {
                textBoxXscrDiretory.Text = folderBrowserDialogDiretory.SelectedPath;
                if (textBoxXscrDiretory.Text[textBoxXscrDiretory.Text.Length - 1] != '\\')
                {
                    textBoxXscrDiretory.Text += "\\";
                }
            }
        }

        private void buttonDirectoryUHDRE4_Click(object sender, EventArgs e)
        {
            folderBrowserDialogDiretory.Description = Lang.T("Select the RE4 UHD game folder (containing BIO4)");
            folderBrowserDialogDiretory.SelectedPath = "";
            if (Directory.Exists(textBoxDirectoryUHDRE4.Text))
            {
                folderBrowserDialogDiretory.SelectedPath = textBoxDirectoryUHDRE4.Text;
            }
            if (folderBrowserDialogDiretory.ShowDialog() == DialogResult.OK)
            {
                textBoxDirectoryUHDRE4.Text = folderBrowserDialogDiretory.SelectedPath;
                if (textBoxDirectoryUHDRE4.Text[textBoxDirectoryUHDRE4.Text.Length - 1] != '\\')
                {
                    textBoxDirectoryUHDRE4.Text += "\\";
                }
            }
        }

        private void panelSkyColor_Click(object sender, EventArgs e)
        {
            colorDialogColors.Color = panelSkyColor.BackColor;
            if (colorDialogColors.ShowDialog() == DialogResult.OK)
            {
                panelSkyColor.BackColor = colorDialogColors.Color;
            }
        }

        private void radioButtonAcceptsCommaAndPeriod_CheckedChanged(object sender, EventArgs e)
        {
            if (EnableRadioButtons && radioButtonAcceptsCommaAndPeriod.Checked)
            {
                groupBoxOutputFractionalSymbol.Enabled = true;
            }
        }

        private void radioButtonOnlyAcceptComma_CheckedChanged(object sender, EventArgs e)
        {
            if (EnableRadioButtons && radioButtonOnlyAcceptComma.Checked)
            {
                groupBoxOutputFractionalSymbol.Enabled = false;
                radioButtonOutputPeriod.Checked = false;
                radioButtonOutputComma.Checked = true;
            }
        }

        private void radioButtonOnlyAcceptPeriod_CheckedChanged(object sender, EventArgs e)
        {
            if (EnableRadioButtons && radioButtonOnlyAcceptPeriod.Checked)
            {
                groupBoxOutputFractionalSymbol.Enabled = false;
                radioButtonOutputComma.Checked = false;
                radioButtonOutputPeriod.Checked = true;
            }
        }

        private void buttonFrationalMinus_Click(object sender, EventArgs e)
        {
            if (FrationalAmount > 4)
            {
                FrationalAmount -= 1;
                labelFrationalAmount.Text = FrationalAmount.ToString();
            }
        }

        private void buttonFrationalPlus_Click(object sender, EventArgs e)
        {
            if (FrationalAmount < 9)
            {
                FrationalAmount += 1;
                labelFrationalAmount.Text = FrationalAmount.ToString();
            }
        }

        public static void ApplyDarkMode(List<Form> forms)
        {
            foreach (var form in forms)
                Re4QuadExtremeEditor.src.DarkMode.Apply(form);
        }

        public static void ApplyLightMode(List<Form> forms)
        {
            foreach (var form in forms)
                Re4QuadExtremeEditor.src.DarkMode.ApplyLight(form);
        }

        private void StartUpdateTranslation() 
        {
            this.Text = Lang.GetText(eLang.OptionsForm);
            labelSidebarTitle.Text = Lang.GetText(eLang.OptionsForm);
            buttonCancel.Text = Lang.GetText(eLang.Options_buttonCancel);
            buttonOK.Text = Lang.GetText(eLang.Options_buttonOK);
            checkBoxDisableItemRotations.Text = Lang.GetText(eLang.checkBoxDisableItemRotations);
            checkBoxForceReloadModels.Text = Lang.GetText(eLang.checkBoxForceReloadModels);
            foreach (var button in refreshButtons) button.Text = Lang.GetText(eLang.OptionsButtonRefreshModels);
            checkBoxIgnoreRotationForZeroXYZ.Text = Lang.GetText(eLang.checkBoxIgnoreRotationForZeroXYZ);
            checkBoxIgnoreRotationForZisNotGreaterThanZero.Text = Lang.GetText(eLang.checkBoxIgnoreRotationForZisNotGreaterThanZero);
            groupBoxColors.Text = Lang.GetText(eLang.groupBoxColors);
            groupBoxDiretory.Text = Lang.GetText(eLang.groupBoxDiretory);
            groupBoxFloatStyle.Text = Lang.GetText(eLang.groupBoxFloatStyle);
            groupBoxFractionalPart.Text = Lang.GetText(eLang.Designer_OptionsForm_groupBoxFractionalPart);
            groupBoxInputFractionalSymbol.Text = Lang.GetText(eLang.groupBoxInputFractionalSymbol);
            groupBoxItemRotations.Text = Lang.GetText(eLang.groupBoxItemRotations);
            groupBoxLanguage.Text = Lang.GetText(eLang.groupBoxLanguage);
            groupBoxOutputFractionalSymbol.Text = Lang.GetText(eLang.groupBoxOutputFractionalSymbol);
            labelDivider.Text = Lang.GetText(eLang.labelDivider);
            labelItemExtraCalculation.Text = Lang.GetText(eLang.labelItemExtraCalculation);
            labelitemRotationOrderText.Text = Lang.GetText(eLang.labelitemRotationOrderText);
            labelLanguageWarning.Text = Lang.GetText(eLang.labelLanguageWarning);
            labelMultiplier.Text = Lang.GetText(eLang.labelMultiplier);
            labelSkyColor.Text = Lang.GetText(eLang.labelSkyColor);
            labelSkyColorDesc.Text = Lang.GetText(eLang.OptionsLabelSkyColorDesc);
            labelxfile.Text = Lang.GetText(eLang.labelxfile);
            labelxscr.Text = Lang.GetText(eLang.labelxscr);
            radioButtonAcceptsCommaAndPeriod.Text = Lang.GetText(eLang.radioButtonAcceptsCommaAndPeriod);
            radioButtonOnlyAcceptComma.Text = Lang.GetText(eLang.radioButtonOnlyAcceptComma);
            radioButtonOnlyAcceptPeriod.Text = Lang.GetText(eLang.Designer_OptionsForm_radioButtonOnlyAcceptPeriod);
            radioButtonOutputComma.Text = Lang.GetText(eLang.radioButtonOutputComma);
            radioButtonOutputPeriod.Text = Lang.GetText(eLang.radioButtonOutputPeriod);
            tabPageDiretory.Text = Lang.GetText(eLang.tabPageDiretory);
            tabPageOthers.Text = Lang.GetText(eLang.tabPageOthers);
            tabPageNumbers.Text = Lang.GetText(eLang.OptionsListBoxSectionNumbers);
            labelPagePathsTitle.Text = Lang.GetText(eLang.tabPageDiretory);
            labelPagePathsSubtitle.Text = Lang.GetText(eLang.OptionsPagePathsSubtitle);
            labelPageGeneralTitle.Text = Lang.GetText(eLang.tabPageOthers);
            labelPageGeneralSubtitle.Text = Lang.GetText(eLang.OptionsPageGeneralSubtitle);
            labelPageNumbersTitle.Text = Lang.GetText(eLang.OptionsListBoxSectionNumbers);
            labelPageNumbersSubtitle.Text = Lang.GetText(eLang.OptionsPageNumbersSubtitle);
            labelPageModelsTitle.Text = Lang.GetText(eLang.OptionsTabPageLoadModels);
            labelPageModelsSubtitle.Text = Lang.GetText(eLang.OptionsPageModelsSubtitle);
            SetDeveloperPageTexts();
            SetGizmoCardTexts();
            groupBoxGamePath.Text = Lang.GetText(eLang.OptionsGroupBoxGamePath);
            labelGamePath.Text = Lang.GetText(eLang.OptionsLabelGamePath);
            groupBoxPanelSide.Text = Lang.GetText(eLang.OptionsGroupBoxPanelSide);
            radioButtonPanelSideLeft.Text = Lang.GetText(eLang.OptionsRadioButtonPanelSideLeft);
            radioButtonPanelSideRight.Text = Lang.GetText(eLang.OptionsRadioButtonPanelSideRight);
            labelDescPanelSide.Text = Lang.GetText(eLang.OptionsLabelDescPanelSide);
            tabPageLoadModels.Text = Lang.GetText(eLang.OptionsTabPageLoadModels);
            groupBoxLoadItaModels.Text = Lang.GetText(eLang.OptionsGroupBoxLoadItaModels);
            labelLoadModelIta.Text = Lang.GetText(eLang.OptionsLabelLoadModelIta);
            groupBoxLoadEtsModels.Text = Lang.GetText(eLang.OptionsGroupBoxLoadEtsModels);
            labelLoadModelEts.Text = Lang.GetText(eLang.OptionsLabelLoadModelEts);
            groupBoxTextureResolution.Text = Lang.GetText(eLang.OptionsGroupBoxTextureResolution);
            labelToggleKeepOriginalImageResolution.Text = Lang.GetText(eLang.OptionsCheckBoxKeepOriginalImageResolution);
            labelDescKeepOriginalImageResolution.Text = Lang.GetText(eLang.OptionsLabelDescKeepOriginalImageResolution);
            linkLabelMissingXfileXscar.Text = Lang.GetText(eLang.OptionsLinkLabelMissingXfileXscar);
            groupBoxUIOptions.Text = Lang.GetText(eLang.OptionsGroupBoxUIOptions);
            groupBoxTreeOption.Text = Lang.GetText(eLang.OptionsGroupBoxTreeOption);
            labelToggleAutoMoveToObjectOnTreeSelect.Text = Lang.GetText(eLang.OptionsCheckBoxAutoMoveToObjectOnTreeSelect);
            labelToggleSelectWithLeftClick.Text = Lang.GetText(eLang.OptionsCheckBoxSelectWithLeftClick);
            labelToggleDarkMode.Text = Lang.T("Theme");
            labelTogglePerformanceMonitor.Text = Lang.GetText(eLang.OptionsCheckBoxPerformanceMonitor);
            labelToggleHideMoveCameraPage.Text = Lang.GetText(eLang.OptionsCheckBoxHideMoveCameraPage);
            labelDescDarkMode.Text = Lang.T("Colors of all editor windows. Applies as soon as you press OK.");
            labelDescPerformanceMonitor.Text = Lang.GetText(eLang.OptionsLabelDescPerformanceMonitor);
            labelDescHideMoveCameraPage.Text = Lang.GetText(eLang.OptionsLabelDescHideMoveCameraPage);
            labelDescAutoMoveToObject.Text = Lang.GetText(eLang.OptionsLabelDescAutoMoveToObject);
            labelDescSelectWithLeftClick.Text = Lang.GetText(eLang.OptionsLabelDescSelectWithLeftClick);

            // listBoxSections items: rebuild in place (same selected index) so the four
            // section names also follow a live language switch, not just their initial value.
            int selectedSectionIndex = listBoxSections.SelectedIndex;
            listBoxSections.Items[0] = Lang.GetText(eLang.OptionsListBoxSectionDirectory);
            listBoxSections.Items[1] = Lang.GetText(eLang.OptionsListBoxSectionOther);
            listBoxSections.Items[2] = Lang.GetText(eLang.OptionsListBoxSectionNumbers);
            listBoxSections.Items[3] = Lang.GetText(eLang.OptionsListBoxSectionLoadModels);
            listBoxSections.SelectedIndex = selectedSectionIndex;
        }

    }
}
