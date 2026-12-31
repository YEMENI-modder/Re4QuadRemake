using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.JSON;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// First-run setup wizard: language and look, folders, where the models come from, what the 3D view shows, how the window
    /// behaves and the developer options. Saves the same settings as OptionsForm; the rows of the "3D View" page are items of
    /// the View menu (see AddViewOption). Can be re-opened from Options -> Misc -> "Welcome Panel".
    /// Nothing changes until Finish. MainForm.ApplyWizard does what needs the main window.
    ///
    /// Layout mirrors the new OptionsForm design: a section list on the right, a content panel
    /// on the left, and Back/Next/Cancel along the bottom.
    /// </summary>
    public partial class WelcomeWizardForm : Form
    {
        private readonly ListBox listBoxSteps;
        private readonly Panel panelContent;
        private readonly PowerLib.WinForms.Controls.XButton buttonBack;
        private readonly PowerLib.WinForms.Controls.XButton buttonNext;
        private readonly PowerLib.WinForms.Controls.XButton buttonCancel;

        private Panel[] stepPanels;
        private int currentStep = 0;

        private readonly Label labelStepProgress;
        private readonly Panel panelProgressTrack;
        private readonly Panel panelProgressFill;

        // 8px-based layout grid used across every step panel, so spacing stays consistent
        // instead of each step picking its own hand-tuned Y offsets. ContentMargin is the
        // left/top inset every step's controls start from; Gap is the vertical rhythm
        // between stacked elements (label -> control -> next label, etc).
        private const int FormWidth = 760, FormHeight = 560;

        private static class Layout
        {
            public const int ContentMargin = 24;
            public const int Gap = 16;
            public const int GapSmall = 8;
            public const int TitleHeight = 28;
            public const int FieldHeight = 24;
        }

        // Inner width of a step's content: derived from the real panelContent client width
        // (the old hard-coded 408 left a 34px right gap against a 24px left margin).
        // Room for the scroll bar is always kept, so the long pages do not need a horizontal one.
        private int ContentWidth { get { return panelContent.ClientSize.Width - Layout.ContentMargin - Math.Max(Layout.ContentMargin, SystemInformation.VerticalScrollBarWidth + 4); } }

        /// <summary>
        /// Wraps and sizes a fixed-width label to its real text height with the font it will
        /// actually use (Inter is wider than the old system font, so the hand-picked heights
        /// clipped long hints).
        /// </summary>
        private static void FitHeight(Label label)
        {
            Size m = TextRenderer.MeasureText(label.Text, label.Font, new Size(label.Width, 0), TextFormatFlags.WordBreak);
            label.Height = m.Height + 6;
        }

        /// <summary>
        /// XGroupBox paints its title in the strip above DisplayRectangle, but child Locations
        /// are plain client coordinates - children placed at y=8/10 landed on top of the title
        /// text. Moves every child below the title strip and inside the left padding, and grows
        /// the card by the same amount.
        /// </summary>
        internal static void ShiftBelowTitle(PowerLib.WinForms.Controls.XGroupBox card)
        {
            if (card.Controls.Count == 0) return;
            Rectangle disp = card.DisplayRectangle;
            int minTop = int.MaxValue, minLeft = int.MaxValue;
            foreach (Control c in card.Controls)
            {
                minTop = Math.Min(minTop, c.Top);
                minLeft = Math.Min(minLeft, c.Left);
            }
            int dy = Math.Max(0, disp.Top + 6 - minTop);
            int dx = Math.Max(0, card.Padding.Left - minLeft);
            foreach (Control c in card.Controls)
            {
                c.Left += dx;
                c.Top += dy;
            }
            card.Height += dy;
        }

        // one field per setting; the order is the order of the steps
        private ComboBox comboBoxLanguage, comboBoxModelIta, comboBoxModelEts, comboBoxModelEnemy, comboBoxDeveloperName;
        private Re4QuadExtremeEditor.src.Controls.XToggle togglePanelRight, toggleKeepResolution, toggleShowFps, toggleSaveView,
            toggleAutoMove, toggleSwapClick, toggleHideMovePads, toggleLogs;
        private Panel panelSkyColor;
        private NumericUpDown numericGizmoSize;
        private ReaLTaiizor.Controls.HopeTextBox textBoxXfileDiretory, textBoxXscrDiretory, textBoxDirectoryUHDRE4;
        private ReaLTaiizor.Controls.HopeCheckBox checkBoxForceReloadModels;

        private readonly Func<string, bool> viewOptionState;
        private ComboBox comboBoxTheme; // Dark / Light / Pink, like in Options
        private readonly Dictionary<string, Re4QuadExtremeEditor.src.Controls.XToggle> viewToggles = new Dictionary<string, Re4QuadExtremeEditor.src.Controls.XToggle>();

        /// <summary>Wanted state of items of the View menu, by the name of the item.</summary>
        public Dictionary<string, bool> ViewOptions { get; private set; }

        /// <summary>True when the menus or texts chosen here only exist after a restart (language, modder name).</summary>
        public bool RestartNeeded { get; private set; }
        public bool PanelSideChanged { get; private set; }
        public bool ModelSourcesChanged { get; private set; }

        /// <summary>
        /// True when "Force Reload Models And Json Files" was checked and the wizard was finished.
        /// The wizard does not reload anything itself: MainForm.ReloadAfterWizard does it.
        /// </summary>
        public bool ForceReloadModelsRequested { get; private set; }

        /// <summary>True when the wizard was finished with a different Xfile / Xscr / RE4 UHD folder.</summary>
        public bool FoldersChanged { get; private set; }

        /// <param name="viewOptionState">Tells if an item of the View menu is on; null = everything is off.</param>
        public WelcomeWizardForm(Func<string, bool> viewOptionState = null)
        {
            this.viewOptionState = viewOptionState ?? (name => false);
            Text = Lang.GetText(eLang.WelcomeWizardFormTitle);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(FormWidth, FormHeight);
            KeyPreview = true;

            // Progress header: "Step X of Y" label plus a thin accent fill bar beneath it,
            // spanning the full width above the list/content split. Gives a real, legible
            // progress signal instead of relying on the (disabled) step list alone.
            labelStepProgress = new Label
            {
                UseMnemonic = false,
                AutoSize = true,
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, FontStyle.Bold),
                Location = new Point(Layout.ContentMargin, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            panelProgressTrack = new Panel
            {
                BackColor = Color.FromArgb(60, 60, 60),
                Location = new Point(Layout.ContentMargin, 36),
                Size = new Size(FormWidth - 2 * Layout.ContentMargin, 3),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            panelProgressFill = new Panel
            {
                BackColor = Re4QuadExtremeEditor.src.DarkMode.AccentColor,
                Location = new Point(0, 0),
                Size = new Size(0, 3),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            panelProgressTrack.Controls.Add(panelProgressFill);

            listBoxSteps = new ListBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 36,
                IntegralHeight = false,
                Location = new Point(FormWidth - Layout.ContentMargin - 176, 52),
                Size = new Size(176, FormHeight - 114),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            eLang[] stepNames = { eLang.WelcomeWizardStepListItem1, eLang.WelcomeWizardStepListItem2, eLang.WelcomeWizardStepListItem4, eLang.WelcomeWizardStepListItem3,
                eLang.WelcomeWizardStepModels, eLang.WelcomeWizardStepView, eLang.WelcomeWizardStepInterface, eLang.OptionsListBoxSectionDeveloper, eLang.WelcomeWizardStepListItem5 };
            for (int i = 0; i < stepNames.Length; i++) { listBoxSteps.Items.Add((i + 1) + ". " + Lang.GetText(stepNames[i])); }
            listBoxSteps.SelectedIndexChanged += (s, e) => { if (stepPanels != null && listBoxSteps.SelectedIndex >= 0 && listBoxSteps.SelectedIndex != currentStep) ShowStep(listBoxSteps.SelectedIndex); };
            listBoxSteps.DrawItem += ListBoxSteps_DrawItem;

            panelContent = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(Layout.ContentMargin, 52),
                Size = new Size(FormWidth - 2 * Layout.ContentMargin - 176 - Layout.Gap, FormHeight - 114),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };

            buttonBack = new PowerLib.WinForms.Controls.XButton { Text = Lang.GetText(eLang.WelcomeWizardButtonBack), Location = new Point(Layout.ContentMargin, FormHeight - 48), Size = new Size(100, 32), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            buttonNext = new PowerLib.WinForms.Controls.XButton { Text = Lang.GetText(eLang.WelcomeWizardButtonNext), Location = new Point(Layout.ContentMargin + 100 + Layout.GapSmall, FormHeight - 48), Size = new Size(100, 32), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            buttonCancel = new PowerLib.WinForms.Controls.XButton { Text = Lang.GetText(eLang.WelcomeWizardButtonCancel), Location = new Point(FormWidth - Layout.ContentMargin - 100, FormHeight - 48), Size = new Size(100, 32), Anchor = AnchorStyles.Bottom | AnchorStyles.Right };

            buttonBack.Click += ButtonBack_Click;
            buttonNext.Click += ButtonNext_Click;
            buttonCancel.Click += (s, e) => Close();

            Controls.Add(labelStepProgress);
            Controls.Add(panelProgressTrack);
            Controls.Add(listBoxSteps);
            Controls.Add(panelContent);
            Controls.Add(buttonBack);
            Controls.Add(buttonNext);
            Controls.Add(buttonCancel);

            stepPanels = new Panel[]
            {
                BuildWelcomeStep(),
                BuildLanguageThemeStep(),
                BuildUhdFolderStep(),
                BuildGameFilesStep(),
                BuildModelsStep(),
                BuildViewStep(),
                BuildInterfaceStep(),
                BuildDeveloperStep(),
                BuildFinishStep()
            };

            foreach (Panel p in stepPanels)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                panelContent.Controls.Add(p);
            }

            LoadCurrentValues();
            ShowStep(0);

            if (Globals.DarkMode)
            {
                Re4QuadExtremeEditor.src.DarkMode.Apply(this);
            }
            panelSkyColor.BackColor = Globals.SkyColor; // the theme paints every panel
        }

        #region Step building

        /// <summary>
        /// Consistent step-title look across all wizard steps: bold text plus a thin
        /// accent-colored underline drawn directly below it (matches the accent bar used
        /// on the active row in listBoxSteps), instead of a plain unstyled Label. Adds a
        /// visual anchor each step was missing - previously every step just started with
        /// a bare bold Label and no separation from the body text below it.
        /// </summary>
        private Control[] BuildSectionTitle(string text, int y, float fontSize = 12F, int width = -1)
        {
            if (width < 0) width = ContentWidth;
            Label title = new Label
            {
                Text = text,
                UseMnemonic = false, // "Language & Theme"
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(fontSize, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(Layout.ContentMargin, y),
                ForeColor = Globals.DarkMode ? Color.White : Color.FromArgb(30, 30, 30)
            };

            Panel underline = new Panel
            {
                BackColor = Re4QuadExtremeEditor.src.DarkMode.AccentColor,
                Location = new Point(Layout.ContentMargin, y + title.PreferredHeight + Layout.GapSmall),
                Size = new Size(width, 2)
            };

            return new Control[] { title, underline };
        }

        /// <summary>
        /// Bottom Y of the title+underline pair returned by BuildSectionTitle, so each step
        /// body can start Layout.Gap below it without re-deriving the underline's own offset
        /// math by hand.
        /// </summary>
        private int TitleBottom(Control[] titleControls)
        {
            Control underline = titleControls[1];
            return underline.Location.Y + underline.Height;
        }

        private Panel BuildWelcomeStep()
        {
            Panel panel = new Panel { AutoScroll = true };

            Control[] titleControls = BuildSectionTitle(Lang.GetText(eLang.WelcomeWizardStep1Title), Layout.ContentMargin, fontSize: 14F);
            int bodyY = TitleBottom(titleControls) + Layout.Gap;

            Label body = new Label
            {
                Text = Lang.GetText(eLang.WelcomeWizardStep1Body),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F),
                AutoSize = false,
                Location = new Point(Layout.ContentMargin, bodyY),
                Size = new Size(ContentWidth, 240)
            };
            FitHeight(body);

            panel.Controls.AddRange(titleControls);
            panel.Controls.Add(body);
            return panel;
        }

        // ---- pages made of cards with one setting per row

        /// <summary>A page with a title and an optional hint; "y" is where the first card goes.</summary>
        private Panel NewPage(string title, string hint, out int y)
        {
            Panel panel = new Panel { AutoScroll = true };
            Control[] titleControls = BuildSectionTitle(title, Layout.ContentMargin);
            panel.Controls.AddRange(titleControls);
            y = TitleBottom(titleControls) + Layout.Gap;
            if (hint != null)
            {
                Label label = new Label { Text = hint, Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F), AutoSize = false, Location = new Point(Layout.ContentMargin, y), Size = new Size(ContentWidth, 20) };
                FitHeight(label);
                panel.Controls.Add(label);
                y = label.Bottom + Layout.GapSmall;
            }
            return panel;
        }

        private PowerLib.WinForms.Controls.XGroupBox NewCard(eLang title)
        {
            return new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.GetText(title),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, FontStyle.Bold),
                Location = new Point(Layout.ContentMargin, 0),
                Size = new Size(ContentWidth, 30),
                Padding = new Padding(12, 8, 12, 10)
            };
        }

        /// <summary>Puts the finished card on the page and moves "y" below it.</summary>
        private void PlaceCard(Panel panel, PowerLib.WinForms.Controls.XGroupBox card, ref int y)
        {
            int bottom = 0;
            foreach (Control c in card.Controls) bottom = Math.Max(bottom, c.Bottom);
            card.Height = bottom + card.Padding.Bottom + 4;
            ShiftBelowTitle(card);
            card.Top = y;
            panel.Controls.Add(card);
            y = card.Bottom + Layout.Gap;
            // the space under the last card
            panel.AutoScrollMinSize = new Size(0, y);
        }

        private static int NextRow(Control card)
        {
            int bottom = 0;
            foreach (Control c in card.Controls) bottom = Math.Max(bottom, c.Bottom);
            return bottom == 0 ? 8 : bottom + 10;
        }

        /// <summary>One row: name and explanation on the left, the control on the right.</summary>
        private T AddRow<T>(Control card, string name, string description, T control) where T : Control
        {
            int y = NextRow(card), right = card.Width - 24;
            int textWidth = right - control.Width - 12 - 3;
            Label title = new Label { Text = name, Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, FontStyle.Bold), AutoSize = false, Location = new Point(3, y), Size = new Size(textWidth, 18) };
            FitHeight(title);
            card.Controls.Add(title);
            if (!string.IsNullOrEmpty(description))
            {
                Label text = new Label { Text = description, Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F), AutoSize = false, Location = new Point(3, title.Bottom), Size = new Size(textWidth, 18) };
                FitHeight(text);
                card.Controls.Add(text);
            }
            control.Location = new Point(right - control.Width, y);
            card.Controls.Add(control);
            return control;
        }

        private Re4QuadExtremeEditor.src.Controls.XToggle AddToggle(Control card, eLang name, eLang? description, bool on)
        {
            return AddRow(card, Lang.GetText(name), description.HasValue ? Lang.GetText(description.Value) : null,
                new Re4QuadExtremeEditor.src.Controls.XToggle { Size = new Size(44, 22), Checked = on });
        }

        /// <summary>A toggle for an item of the View menu; it also starts with the state of that item.</summary>
        private void AddViewOption(Control card, string menuItem, eLang name, eLang? description)
        {
            viewToggles[menuItem] = AddToggle(card, name, description, viewOptionState(menuItem));
        }

        private ComboBox AddCombo(Control card, eLang? label, object[] items, int selected)
        {
            int y = NextRow(card);
            if (label.HasValue)
            {
                Label text = new Label { Text = Lang.GetText(label.Value), Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F), AutoSize = false, Location = new Point(3, y), Size = new Size(card.Width - 30, 18) };
                FitHeight(text);
                card.Controls.Add(text);
                y = text.Bottom + 2;
            }
            ComboBox combo = new ComboBox { Location = new Point(3, y), Size = new Size(card.Width - 30, Layout.FieldHeight), DropDownStyle = ComboBoxStyle.DropDownList, Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F) };
            combo.Items.AddRange(items);
            combo.SelectedIndex = selected;
            card.Controls.Add(combo);
            return combo;
        }

        private Panel BuildLanguageThemeStep()
        {
            int y;
            Panel panel = NewPage(Lang.GetText(eLang.WelcomeWizardStep2Title), null, out y);

            var language = NewCard(eLang.groupBoxLanguage);
            var languages = new List<object> { Lang.GetText(eLang.OptionsUseInternalLanguage) };
            languages.AddRange(Globals.Langs);
            int index = Globals.BackupConfigs.LoadLangTranslation ? languages.IndexOf(new JSON.LangObjForList(Globals.BackupConfigs.LangID, "", "")) : 0;
            comboBoxLanguage = AddCombo(language, null, languages.ToArray(), Math.Max(0, index));
            PlaceCard(panel, language, ref y);

            var look = NewCard(eLang.OptionsGroupBoxUIOptions);
            comboBoxTheme = AddRow(look, Lang.T("Theme"), Lang.T("Colors of all editor windows. Applies when you press Finish."),
                new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F) });
            comboBoxTheme.Items.AddRange(new object[] { Lang.T("Dark"), Lang.T("Light"), Lang.T("Pink") });
            comboBoxTheme.SelectedIndex = !Globals.DarkMode ? 1 : Globals.PinkTheme ? 2 : 0;
            panelSkyColor = AddRow(look, Lang.GetText(eLang.labelSkyColor), Lang.GetText(eLang.OptionsLabelSkyColorDesc),
                new Panel { Size = new Size(64, 24), BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand });
            panelSkyColor.Click += (s, e) =>
            {
                using (ColorDialog dialog = new ColorDialog { Color = panelSkyColor.BackColor, FullOpen = true })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK) panelSkyColor.BackColor = dialog.Color;
                }
            };
            comboBoxTheme.SelectedIndexChanged += (s, e) => panelSkyColor.BackColor = Re4QuadExtremeEditor.src.DarkMode.SkyFor(comboBoxTheme.SelectedIndex, panelSkyColor.BackColor);
            numericGizmoSize = AddRow(look, Lang.GetText(eLang.OptionsLabelGizmoSize), Lang.GetText(eLang.OptionsLabelDescGizmoSize), OptionsForm.NewGizmoSizeBox());
            togglePanelRight = AddToggle(look, eLang.WelcomeWizardPanelRight, eLang.WelcomeWizardPanelRightDesc, Globals.PanelSide == PanelSide.Right);
            PlaceCard(panel, look, ref y);
            return panel;
        }

        private Panel BuildModelsStep()
        {
            int y;
            Panel panel = NewPage(Lang.GetText(eLang.OptionsTabPageLoadModels), Lang.GetText(eLang.WelcomeWizardModelsHint), out y);

            var items = NewCard(eLang.OptionsGroupBoxLoadItaModels);
            comboBoxModelIta = AddCombo(items, eLang.OptionsLabelLoadModelIta, OptionsForm.ItaModelSources, (int)Globals.LoadModelIta);
            PlaceCard(panel, items, ref y);

            var etc = NewCard(eLang.OptionsGroupBoxLoadEtsModels);
            comboBoxModelEts = AddCombo(etc, eLang.OptionsLabelLoadModelEts, OptionsForm.EtsModelSources, (int)Globals.LoadModelEts);
            PlaceCard(panel, etc, ref y);

            var enemies = NewCard(eLang.OptionsGroupBoxLoadEnemyModels);
            comboBoxModelEnemy = AddCombo(enemies, eLang.OptionsLabelLoadModelEnemy, OptionsForm.EnemyModelSources, Globals.LoadModelEnemyBin ? 1 : 0);
            PlaceCard(panel, enemies, ref y);

            var textures = NewCard(eLang.OptionsGroupBoxTextureResolution);
            toggleKeepResolution = AddToggle(textures, eLang.OptionsCheckBoxKeepOriginalImageResolution, eLang.OptionsLabelDescKeepOriginalImageResolution, Globals.KeepOriginalImageResolution);
            PlaceCard(panel, textures, ref y);
            return panel;
        }

        private Panel BuildViewStep()
        {
            int y;
            Panel panel = NewPage(Lang.GetText(eLang.WelcomeWizardStepView), Lang.GetText(eLang.WelcomeWizardViewHint), out y);

            var enemies = NewCard(eLang.toolStripMenuItemSubMenuEnemy);
            AddViewOption(enemies, "toolStripMenuItemPlayEnemyAnimation", eLang.toolStripMenuItemPlayEnemyAnimation, eLang.WelcomeWizardDescEnemyAnimation);
            AddViewOption(enemies, "toolStripMenuItemShowEnemyWeapons", eLang.toolStripMenuItemShowEnemyWeapons, eLang.WelcomeWizardDescEnemyWeapons);
            AddViewOption(enemies, "toolStripMenuItemShowEnemyEffects", eLang.toolStripMenuItemShowEnemyEffects, eLang.WelcomeWizardDescEnemyEffects);
            PlaceCard(panel, enemies, ref y);

            var items = NewCard(eLang.toolStripMenuItemSubMenuItem);
            AddViewOption(items, "toolStripMenuItemItemPositionAtAssociatedObjectLocation", eLang.toolStripMenuItemItemPositionAtAssociatedObjectLocation, eLang.WelcomeWizardDescItemPosition);
            AddViewOption(items, "toolStripMenuItemShowAuraTypeInGame", eLang.toolStripMenuItemShowAuraTypeInGame, eLang.WelcomeWizardDescItemAura);
            PlaceCard(panel, items, ref y);

            var events = NewCard(eLang.toolStripMenuItemSubMenuSpecial);
            AddViewOption(events, "toolStripMenuItemUseMoreSpecialColors", eLang.toolStripMenuItemUseMoreSpecialColors, eLang.WelcomeWizardDescSpecialColors);
            AddViewOption(events, "toolStripMenuItemTriggerZoneCorners", eLang.toolStripMenuItemTriggerZoneCorners, eLang.WelcomeWizardDescCorners);
            if (SldPreview.SaveAllExclusionUnlocked) AddViewOption(events, "toolStripMenuItemBadLocks", eLang.toolStripMenuItemBadLocks, eLang.WelcomeWizardDescBadLocks);
            PlaceCard(panel, events, ref y);

            var lights = NewCard(eLang.toolStripMenuItemSubMenuLightOptions);
            AddViewOption(lights, "toolStripMenuItemShowInGameLight", eLang.toolStripMenuItemShowInGameLight, eLang.WelcomeWizardDescLight);
            AddViewOption(lights, "toolStripMenuItemAnimateLights", eLang.toolStripMenuItemAnimateLights, null);
            AddViewOption(lights, "toolStripMenuItemLitScreenFilter", eLang.toolStripMenuItemLitScreenFilter, eLang.WelcomeWizardDescLitScreen);
            PlaceCard(panel, lights, ref y);

            var effects = NewCard(eLang.toolStripMenuItemSubMenuSmxOptions);
            AddViewOption(effects, "toolStripMenuItemEnableSmxMotion", eLang.toolStripMenuItemEnableSmxMotion, eLang.WelcomeWizardDescSmxMotion);
            PlaceCard(panel, effects, ref y);
            return panel;
        }

        private Panel BuildInterfaceStep()
        {
            int y;
            Panel panel = NewPage(Lang.GetText(eLang.WelcomeWizardStepInterface), null, out y);

            var window = NewCard(eLang.OptionsGroupBoxUIOptions);
            toggleShowFps = AddToggle(window, eLang.WelcomeWizardShowFps, eLang.OptionsLabelDescPerformanceMonitor, Globals.PerformanceMonitorEnabled);
            // on for a new user: without it the choices of the 3D View page would be gone the next time
            toggleSaveView = AddToggle(window, eLang.OptionsCheckBoxSaveShowOptions, eLang.OptionsLabelDescSaveShowOptions, Globals.SaveShowOptions || !Globals.WelcomeShown);
            toggleHideMovePads = AddToggle(window, eLang.OptionsCheckBoxHideMoveCameraPage, eLang.OptionsLabelDescHideMoveCameraPage, Globals.HideMoveCameraPage);
            PlaceCard(panel, window, ref y);

            var selection = NewCard(eLang.OptionsGroupBoxTreeOption);
            toggleAutoMove = AddToggle(selection, eLang.OptionsCheckBoxAutoMoveToObjectOnTreeSelect, eLang.OptionsLabelDescAutoMoveToObject, Globals.AutoMoveToObjectOnTreeSelect);
            toggleSwapClick = AddToggle(selection, eLang.OptionsCheckBoxSelectWithLeftClick, eLang.OptionsLabelDescSelectWithLeftClick, Globals.SelectWithLeftClick);
            PlaceCard(panel, selection, ref y);
            return panel;
        }

        private Panel BuildDeveloperStep()
        {
            int y;
            Panel panel = NewPage(Lang.GetText(eLang.OptionsListBoxSectionDeveloper), Lang.GetText(eLang.OptionsPageDeveloperSubtitle), out y);

            var name = NewCard(eLang.OptionsGroupBoxDeveloperName);
            comboBoxDeveloperName = AddCombo(name, eLang.OptionsLabelDeveloperName, OptionsForm.DeveloperNameChoices(), OptionsForm.DeveloperNameIndex());
            PlaceCard(panel, name, ref y);

            var logs = NewCard(eLang.OptionsGroupBoxDeveloperLogs);
            toggleLogs = AddToggle(logs, eLang.OptionsToggleDeveloperLogs, eLang.OptionsLabelDescDeveloperLogs, Globals.BackupConfigs.DeveloperLogs);
            PlaceCard(panel, logs, ref y);
            return panel;
        }

        private Panel BuildGameFilesStep()
        {
            Panel panel = new Panel { AutoScroll = true };

            Control[] titleControls = BuildSectionTitle(Lang.GetText(eLang.WelcomeWizardStep3Title), Layout.ContentMargin);
            int y = TitleBottom(titleControls) + Layout.Gap;

            Label hint = new Label
            {
                Text = Lang.GetText(eLang.WelcomeWizardStep3Hint),
                AutoSize = false,
                Location = new Point(Layout.ContentMargin, y),
                Size = new Size(ContentWidth, 65)
            };
            FitHeight(hint);
            y += hint.Height + Layout.Gap;

            // Both required paths in one card, same as OptionsForm's groupBoxDiretory (which
            // holds xfile+xscr together rather than as two separate top-level cards).
            PowerLib.WinForms.Controls.XGroupBox cardDiretory = new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.GetText(eLang.groupBoxDiretory),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, FontStyle.Bold),
                Location = new Point(Layout.ContentMargin, y),
                Size = new Size(ContentWidth, 134),
                Padding = new Padding(12, 8, 12, 12)
            };

            const int browseButtonWidth = 32;
            int cardContentWidth = cardDiretory.DisplayRectangle.Width;
            int fieldWidth = cardContentWidth - browseButtonWidth - Layout.GapSmall;

            Label labelXfile = new Label { Text = Lang.GetText(eLang.WelcomeWizardLabelXfile), AutoSize = true, Location = new Point(3, 8) };
            textBoxXfileDiretory = new ReaLTaiizor.Controls.HopeTextBox { Location = new Point(3, 27), Size = new Size(fieldWidth, Layout.FieldHeight), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            PowerLib.WinForms.Controls.XButton buttonXfile = new PowerLib.WinForms.Controls.XButton { Text = "...", Location = new Point(3 + fieldWidth + Layout.GapSmall, 25), Size = new Size(browseButtonWidth, Layout.FieldHeight + 3), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            buttonXfile.Click += (s, e) => BrowseFolder(textBoxXfileDiretory);

            Label labelXscr = new Label { Text = Lang.GetText(eLang.WelcomeWizardLabelXscr), AutoSize = true, Location = new Point(3, 62) };
            textBoxXscrDiretory = new ReaLTaiizor.Controls.HopeTextBox { Location = new Point(3, 81), Size = new Size(fieldWidth, Layout.FieldHeight), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            PowerLib.WinForms.Controls.XButton buttonXscr = new PowerLib.WinForms.Controls.XButton { Text = "...", Location = new Point(3 + fieldWidth + Layout.GapSmall, 79), Size = new Size(browseButtonWidth, Layout.FieldHeight + 3), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            buttonXscr.Click += (s, e) => BrowseFolder(textBoxXscrDiretory);

            cardDiretory.Controls.Add(labelXfile);
            cardDiretory.Controls.Add(textBoxXfileDiretory);
            cardDiretory.Controls.Add(buttonXfile);
            cardDiretory.Controls.Add(labelXscr);
            cardDiretory.Controls.Add(textBoxXscrDiretory);
            cardDiretory.Controls.Add(buttonXscr);

            panel.Controls.AddRange(titleControls);
            panel.Controls.Add(hint);
            ShiftBelowTitle(cardDiretory);
            panel.Controls.Add(cardDiretory);
            return panel;
        }

        private Panel BuildUhdFolderStep()
        {
            Panel panel = new Panel { AutoScroll = true };

            Control[] titleControls = BuildSectionTitle(Lang.GetText(eLang.WelcomeWizardStep4Title), Layout.ContentMargin);
            int y = TitleBottom(titleControls) + Layout.Gap;

            Label hint = new Label
            {
                Text = Lang.GetText(eLang.WelcomeWizardStep4Hint),
                AutoSize = false,
                Location = new Point(Layout.ContentMargin, y),
                Size = new Size(ContentWidth, 45)
            };
            FitHeight(hint);
            y += hint.Height + Layout.Gap;

            PowerLib.WinForms.Controls.XButton buttonFindGame = new PowerLib.WinForms.Controls.XButton { Text = Lang.GetText(eLang.WelcomeWizardFindSteam), Location = new Point(Layout.ContentMargin, y), Size = new Size(ContentWidth, 34) };
            buttonFindGame.Click += (s, e) => FindGameInSteam();
            panel.Controls.Add(buttonFindGame);
            y = buttonFindGame.Bottom + Layout.Gap;

            // Same card treatment as OptionsForm's groupBoxGamePath (which holds this exact
            // field, worded identically, in the main Options window).
            PowerLib.WinForms.Controls.XGroupBox cardGamePath = new PowerLib.WinForms.Controls.XGroupBox
            {
                Text = Lang.GetText(eLang.OptionsGroupBoxGamePath),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, FontStyle.Bold),
                Location = new Point(Layout.ContentMargin, y),
                Size = new Size(ContentWidth, 80),
                Padding = new Padding(12, 8, 12, 12)
            };

            const int browseButtonWidth = 32;
            int fieldWidth = cardGamePath.DisplayRectangle.Width - browseButtonWidth - Layout.GapSmall;

            Label labelUhd = new Label { Text = Lang.GetText(eLang.WelcomeWizardLabelGameFolder), AutoSize = true, Location = new Point(3, 8) };
            textBoxDirectoryUHDRE4 = new ReaLTaiizor.Controls.HopeTextBox { Location = new Point(3, 27), Size = new Size(fieldWidth, Layout.FieldHeight), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            PowerLib.WinForms.Controls.XButton buttonUhd = new PowerLib.WinForms.Controls.XButton { Text = "...", Location = new Point(3 + fieldWidth + Layout.GapSmall, 25), Size = new Size(browseButtonWidth, Layout.FieldHeight + 3), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            buttonUhd.Click += (s, e) => BrowseFolder(textBoxDirectoryUHDRE4);

            cardGamePath.Controls.Add(labelUhd);
            cardGamePath.Controls.Add(textBoxDirectoryUHDRE4);
            cardGamePath.Controls.Add(buttonUhd);

            panel.Controls.AddRange(titleControls);
            panel.Controls.Add(hint);
            ShiftBelowTitle(cardGamePath);
            panel.Controls.Add(cardGamePath);
            return panel;
        }

        private Panel BuildFinishStep()
        {
            Panel panel = new Panel { AutoScroll = true };

            Control[] titleControls = BuildSectionTitle(Lang.GetText(eLang.WelcomeWizardStep5Title), Layout.ContentMargin, fontSize: 14F);
            int y = TitleBottom(titleControls) + Layout.Gap;

            Label body = new Label
            {
                Text = string.Format(Lang.GetText(eLang.WelcomeWizardStep5Body),
                    Lang.GetText(eLang.toolStripMenuItemOptions), Lang.GetText(eLang.toolStripMenuItemMisc)),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F),
                AutoSize = false,
                Location = new Point(Layout.ContentMargin, y),
                Size = new Size(ContentWidth, 70)
            };
            FitHeight(body);
            y += body.Height + Layout.Gap;

            checkBoxForceReloadModels = new ReaLTaiizor.Controls.HopeCheckBox
            {
                Text = Lang.GetText(eLang.checkBoxForceReloadModels),
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(Layout.ContentMargin, y)
            };

            y += checkBoxForceReloadModels.PreferredSize.Height + Layout.Gap * 2;

            Control[] more = BuildSectionTitle(Lang.T("For more tools and guides you can visit this link:"), y, fontSize: 14F);
            y = TitleBottom(more) + Layout.Gap;

            panel.Controls.AddRange(titleControls);
            panel.Controls.Add(body);
            panel.Controls.Add(checkBoxForceReloadModels);
            panel.Controls.AddRange(more);
            AddLink(panel, "Re4UhdModdingHub", "https://github.com/YEMENI-modder/RE4UhdModdingHub", 14F, ref y);
            y += Layout.Gap;
            AddLink(panel, Lang.T("YEMENI's account"), "https://github.com/YEMENI-modder", 9F, ref y);
            AddLink(panel, Lang.T("The original Re4Quad repository (JADERLINK)"), "https://github.com/JADERLINK/Re4QuadExtremeEditor", 9F, ref y);
            AddLink(panel, Lang.T("Player7z's account"), "https://github.com/Player7z", 9F, ref y);
            AddLink(panel, Lang.T("Re4QuadRemake repository"), "https://github.com/YEMENI-modder/Re4QuadRemake", 9F, ref y);
            panel.AutoScrollMinSize = new Size(0, y + Layout.Gap); // the space under the last link
            return panel;
        }

        private void AddLink(Panel panel, string text, string url, float fontSize, ref int y)
        {
            Color color = Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.AccentText : Color.FromArgb(0, 102, 204);
            var link = new LinkLabel
            {
                Text = text, UseMnemonic = false, AutoSize = true, Location = new Point(Layout.ContentMargin, y), LinkColor = color, ActiveLinkColor = color, VisitedLinkColor = color,
                Font = Re4QuadExtremeEditor.src.AppFonts.Inter(fontSize, fontSize > 10F ? FontStyle.Bold : FontStyle.Regular)
            };
            link.LinkClicked += (s, e) => OpenUrl(url);
            panel.Controls.Add(link);
            y += link.PreferredHeight + Layout.GapSmall;
        }

        #endregion

        #region Navigation

        private void ListBoxSteps_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            bool active = e.Index == currentStep;

            // Active row uses the same AccentColor-tinted look in both themes (instead of
            // SystemColors.Highlight in light mode vs a hand-picked gray in dark mode), so the
            // accent bar drawn below and the active list row read as the same design language
            // regardless of theme.
            Color backColor = active
                ? (Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(60) : Color.FromArgb(225, 236, 250))
                : (Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(45) : SystemColors.Window);
            Color foreColor = active
                ? (Globals.DarkMode ? Color.White : Color.FromArgb(20, 20, 20))
                : (Globals.DarkMode ? Color.FromArgb(180, 180, 180) : Color.Gray);

            using (SolidBrush backBrush = new SolidBrush(backColor))
            {
                e.Graphics.FillRectangle(backBrush, e.Bounds);
            }

            if (active)
            {
                using (SolidBrush accentBrush = new SolidBrush(Re4QuadExtremeEditor.src.DarkMode.AccentColor))
                {
                    e.Graphics.FillRectangle(accentBrush, new Rectangle(e.Bounds.X, e.Bounds.Y, 4, e.Bounds.Height));
                }
            }

            TextRenderer.DrawText(
                e.Graphics,
                listBoxSteps.Items[e.Index].ToString(),
                e.Font,
                new Rectangle(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                foreColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }

        private void ShowStep(int index)
        {
            currentStep = index;

            for (int i = 0; i < stepPanels.Length; i++)
            {
                stepPanels[i].Visible = (i == index);
            }

            listBoxSteps.SelectedIndex = index;
            listBoxSteps.Invalidate();

            buttonBack.Enabled = index > 0;
            buttonNext.Text = Lang.GetText(index == stepPanels.Length - 1 ? eLang.WelcomeWizardButtonFinish : eLang.WelcomeWizardButtonNext);
            buttonNext.Invalidate();

            UpdateProgressHeader(index);
            FocusFirstControl(stepPanels[index]);
        }

        /// <summary>
        /// Updates the "Step X of Y" label and the accent fill bar width to match the
        /// current step. Real progress feedback instead of relying solely on the
        /// step list to the right.
        /// </summary>
        private void UpdateProgressHeader(int index)
        {
            labelStepProgress.Text = string.Format(
                Lang.GetText(eLang.WelcomeWizardStepProgressFormat),
                index + 1,
                stepPanels.Length,
                listBoxSteps.Items[index].ToString().Substring(listBoxSteps.Items[index].ToString().IndexOf('.') + 2));

            int fullWidth = panelProgressTrack.Width;
            int fillWidth = stepPanels.Length <= 1
                ? fullWidth
                : (int)(fullWidth * ((index + 1) / (float)stepPanels.Length));
            panelProgressFill.Size = new Size(fillWidth, panelProgressFill.Height);
        }

        /// <summary>
        /// Moves keyboard focus to the first focusable control inside the given step panel.
        /// Without this, focus silently stays on whatever control (or Next button) had it on
        /// the previous step, which is disorienting for keyboard users navigating a wizard.
        /// </summary>
        private void FocusFirstControl(Panel stepPanel)
        {
            foreach (Control child in stepPanel.Controls)
            {
                if (child.CanFocus && child.TabStop)
                {
                    child.Focus();
                    return;
                }
            }
        }

        private void ButtonBack_Click(object sender, EventArgs e)
        {
            if (currentStep > 0)
            {
                ShowStep(currentStep - 1);
            }
        }

        private void ButtonNext_Click(object sender, EventArgs e)
        {
            // Xfile / Xscar are optional: the models and rooms loaders already skip whatever is missing,
            // so no step blocks the wizard any more.

            if (currentStep == stepPanels.Length - 1)
            {
                SaveAndFinish();
                return;
            }

            ShowStep(currentStep + 1);
        }

        #endregion

        #region Load / Save

        private void LoadCurrentValues()
        {
            panelSkyColor.BackColor = Globals.SkyColor;

            textBoxXfileDiretory.Text = Globals.xfileDiretory;
            textBoxXscrDiretory.Text = Globals.xscrDiretory;

            textBoxDirectoryUHDRE4.Text = Globals.DirectoryUHDRE4;
        }

        private void FindGameInSteam()
        {
            Cursor = Cursors.WaitCursor;
            string game = SteamGameFinder.Find();
            Cursor = Cursors.Default;
            if (game != null) textBoxDirectoryUHDRE4.Text = game + "\\";
            else MessageBox.Show(Lang.GetText(eLang.WelcomeWizardSteamNotFound), Lang.GetText(eLang.WelcomeWizardStep4Title), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BrowseFolder(ReaLTaiizor.Controls.HopeTextBox target)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                if (Directory.Exists(target.Text))
                {
                    dialog.SelectedPath = target.Text;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    string path = dialog.SelectedPath;
                    if (path.Length > 0 && path[path.Length - 1] != '\\')
                    {
                        path += "\\";
                    }
                    target.Text = path;
                }
            }
        }

        private void SaveAndFinish()
        {
            Configs config = Globals.BackupConfigs;
            string oldLanguage = config.LoadLangTranslation ? config.LangID : "";

            // language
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

            // theme
            Globals.DarkMode = comboBoxTheme.SelectedIndex != 1;
            config.PinkTheme = Globals.PinkTheme = comboBoxTheme.SelectedIndex == 2;
            Globals.BackupConfigs.DarkMode = Globals.DarkMode;

            // look
            config.SkyColor = Globals.SkyColor = panelSkyColor.BackColor;
            config.GizmoSize = Gizmo.SizePercent = (int)numericGizmoSize.Value;
            PanelSide side = togglePanelRight.Checked ? PanelSide.Right : PanelSide.Left;
            PanelSideChanged = side != Globals.PanelSide;
            config.PanelSide = Globals.PanelSide = side;

            // models
            var ita = (LoadModelItaMode)comboBoxModelIta.SelectedIndex;
            var ets = (LoadModelEtsMode)comboBoxModelEts.SelectedIndex;
            bool enemyBin = comboBoxModelEnemy.SelectedIndex == 1;
            ModelSourcesChanged = ita != Globals.LoadModelIta || ets != Globals.LoadModelEts || enemyBin != Globals.LoadModelEnemyBin || toggleKeepResolution.Checked != Globals.KeepOriginalImageResolution;
            config.LoadModelIta = Globals.LoadModelIta = ita;
            config.LoadModelEts = Globals.LoadModelEts = ets;
            config.LoadModelEnemyBin = Globals.LoadModelEnemyBin = enemyBin;
            config.KeepOriginalImageResolution = Globals.KeepOriginalImageResolution = toggleKeepResolution.Checked;

            // window
            config.PerformanceMonitorEnabled = Globals.PerformanceMonitorEnabled = toggleShowFps.Checked;
            config.SaveShowOptions = Globals.SaveShowOptions = toggleSaveView.Checked;
            config.HideMoveCameraPage = Globals.HideMoveCameraPage = toggleHideMovePads.Checked;
            config.AutoMoveToObjectOnTreeSelect = Globals.AutoMoveToObjectOnTreeSelect = toggleAutoMove.Checked;
            config.SelectWithLeftClick = Globals.SelectWithLeftClick = toggleSwapClick.Checked;
            ViewOptions = new Dictionary<string, bool>();
            foreach (var pair in viewToggles) ViewOptions[pair.Key] = pair.Value.Checked;

            // developer
            config.DeveloperLogs = toggleLogs.Checked;
            bool nameChanged = OptionsForm.SetDeveloperName(comboBoxDeveloperName.SelectedIndex);
            RestartNeeded = nameChanged || oldLanguage != (config.LoadLangTranslation ? config.LangID : "");

            string oldFolders = Globals.xfileDiretory + "|" + Globals.xscrDiretory + "|" + Globals.DirectoryUHDRE4;

            // xfile / xscr
            string xfile = textBoxXfileDiretory.Text;
            string xscr = textBoxXscrDiretory.Text;
            if (xfile.Length > 0 && xfile[xfile.Length - 1] != '\\') xfile += "\\";
            if (xscr.Length > 0 && xscr[xscr.Length - 1] != '\\') xscr += "\\";
            Globals.xfileDiretory = xfile;
            Globals.xscrDiretory = xscr;
            Globals.BackupConfigs.xfileDiretory = xfile;
            Globals.BackupConfigs.xscrDiretory = xscr;

            // RE4 UHD folder (optional)
            string uhd = textBoxDirectoryUHDRE4.Text;
            if (!string.IsNullOrEmpty(uhd) && uhd[uhd.Length - 1] != '\\') uhd += "\\";
            Globals.DirectoryUHDRE4 = uhd;
            Globals.BackupConfigs.DirectoryUHDRE4 = uhd;

            FoldersChanged = oldFolders != xfile + "|" + xscr + "|" + uhd;
            ForceReloadModelsRequested = checkBoxForceReloadModels != null && checkBoxForceReloadModels.Checked;

            // mark as shown so it doesn't pop up again automatically
            Globals.BackupConfigs.WelcomeShown = Globals.WelcomeShown = true;

            JSON.ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, Globals.BackupConfigs);

            DialogResult = DialogResult.OK;
            Close();
        }

        private void OpenUrl(string url)
        {
            try { System.Diagnostics.Process.Start("explorer.exe", url); } catch (Exception) { }
        }

        #endregion
    }
}
