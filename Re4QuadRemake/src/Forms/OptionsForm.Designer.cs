
namespace Re4QuadExtremeEditor.src.Forms
{
    partial class OptionsForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(OptionsForm));
            this.listBoxSections = new System.Windows.Forms.ListBox();
            this.panelSidebar = new System.Windows.Forms.Panel();
            this.labelSidebarTitle = new System.Windows.Forms.Label();
            this.panelTabHost = new System.Windows.Forms.Panel();
            this.panelPages = new System.Windows.Forms.Panel();

            // ---- Paths page ----
            this.tabPageDiretory = new System.Windows.Forms.Panel();
            this.labelPagePathsTitle = new System.Windows.Forms.Label();
            this.labelPagePathsSubtitle = new System.Windows.Forms.Label();
            this.groupBoxDiretory = new PowerLib.WinForms.Controls.XGroupBox();
            this.labelxfile = new System.Windows.Forms.Label();
            this.textBoxXfileDiretory = new ReaLTaiizor.Controls.HopeTextBox();
            this.buttonXfileDiretory = new PowerLib.WinForms.Controls.XButton();
            this.labelxscr = new System.Windows.Forms.Label();
            this.textBoxXscrDiretory = new ReaLTaiizor.Controls.HopeTextBox();
            this.buttonXscrDiretory = new PowerLib.WinForms.Controls.XButton();
            this.linkLabelMissingXfileXscar = new System.Windows.Forms.LinkLabel();
            this.groupBoxGamePath = new PowerLib.WinForms.Controls.XGroupBox();
            this.labelGamePath = new System.Windows.Forms.Label();
            this.textBoxDirectoryUHDRE4 = new ReaLTaiizor.Controls.HopeTextBox();
            this.buttonDirectoryUHDRE4 = new PowerLib.WinForms.Controls.XButton();

            // ---- General page ----
            this.tabPageOthers = new System.Windows.Forms.Panel();
            this.labelPageGeneralTitle = new System.Windows.Forms.Label();
            this.labelPageGeneralSubtitle = new System.Windows.Forms.Label();
            this.groupBoxLanguage = new PowerLib.WinForms.Controls.XGroupBox();
            this.comboBoxLanguage = new System.Windows.Forms.ComboBox();
            this.labelLanguageWarning = new System.Windows.Forms.Label();
            this.groupBoxColors = new PowerLib.WinForms.Controls.XGroupBox();
            this.panelSkyColor = new System.Windows.Forms.Panel();
            this.labelSkyColor = new System.Windows.Forms.Label();
            this.labelSkyColorDesc = new System.Windows.Forms.Label();
            this.groupBoxUIOptions = new PowerLib.WinForms.Controls.XGroupBox();
            this.toggleDarkMode = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelToggleDarkMode = new System.Windows.Forms.Label();
            this.labelDescDarkMode = new System.Windows.Forms.Label();
            this.panelRowSepUI1 = new System.Windows.Forms.Panel();
            this.togglePerformanceMonitor = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelTogglePerformanceMonitor = new System.Windows.Forms.Label();
            this.labelDescPerformanceMonitor = new System.Windows.Forms.Label();
            this.panelRowSepUI2 = new System.Windows.Forms.Panel();
            this.toggleHideMoveCameraPage = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelToggleHideMoveCameraPage = new System.Windows.Forms.Label();
            this.labelDescHideMoveCameraPage = new System.Windows.Forms.Label();
            this.panelRowSepUI3 = new System.Windows.Forms.Panel();
            this.toggleSaveShowOptions = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelToggleSaveShowOptions = new System.Windows.Forms.Label();
            this.labelDescSaveShowOptions = new System.Windows.Forms.Label();
            this.groupBoxTreeOption = new PowerLib.WinForms.Controls.XGroupBox();
            this.toggleAutoMoveToObjectOnTreeSelect = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelToggleAutoMoveToObjectOnTreeSelect = new System.Windows.Forms.Label();
            this.labelDescAutoMoveToObject = new System.Windows.Forms.Label();
            this.panelRowSepTree1 = new System.Windows.Forms.Panel();
            this.toggleSelectWithLeftClick = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelToggleSelectWithLeftClick = new System.Windows.Forms.Label();
            this.labelDescSelectWithLeftClick = new System.Windows.Forms.Label();
            this.groupBoxPanelSide = new PowerLib.WinForms.Controls.XGroupBox();
            this.radioButtonPanelSideLeft = new PowerLib.WinForms.Controls.XRadioButton();
            this.radioButtonPanelSideRight = new PowerLib.WinForms.Controls.XRadioButton();
            this.labelDescPanelSide = new System.Windows.Forms.Label();

            // ---- Numbers page ----
            this.tabPageNumbers = new System.Windows.Forms.Panel();
            this.labelPageNumbersTitle = new System.Windows.Forms.Label();
            this.labelPageNumbersSubtitle = new System.Windows.Forms.Label();
            this.groupBoxItemRotations = new PowerLib.WinForms.Controls.XGroupBox();
            this.checkBoxDisableItemRotations = new ReaLTaiizor.Controls.HopeCheckBox();
            this.checkBoxIgnoreRotationForZeroXYZ = new ReaLTaiizor.Controls.HopeCheckBox();
            this.checkBoxIgnoreRotationForZisNotGreaterThanZero = new ReaLTaiizor.Controls.HopeCheckBox();
            this.labelitemRotationOrderText = new System.Windows.Forms.Label();
            this.comboBoxItemRotationOrder = new System.Windows.Forms.ComboBox();
            this.labelItemExtraCalculation = new System.Windows.Forms.Label();
            this.labelMultiplier = new System.Windows.Forms.Label();
            this.numericUpDownMultiplier = new System.Windows.Forms.NumericUpDown();
            this.labelDivider = new System.Windows.Forms.Label();
            this.numericUpDownDivider = new System.Windows.Forms.NumericUpDown();
            this.groupBoxFloatStyle = new PowerLib.WinForms.Controls.XGroupBox();
            this.groupBoxInputFractionalSymbol = new PowerLib.WinForms.Controls.XGroupBox();
            this.radioButtonAcceptsCommaAndPeriod = new PowerLib.WinForms.Controls.XRadioButton();
            this.radioButtonOnlyAcceptComma = new PowerLib.WinForms.Controls.XRadioButton();
            this.radioButtonOnlyAcceptPeriod = new PowerLib.WinForms.Controls.XRadioButton();
            this.groupBoxOutputFractionalSymbol = new PowerLib.WinForms.Controls.XGroupBox();
            this.radioButtonOutputComma = new PowerLib.WinForms.Controls.XRadioButton();
            this.radioButtonOutputPeriod = new PowerLib.WinForms.Controls.XRadioButton();
            this.groupBoxFractionalPart = new PowerLib.WinForms.Controls.XGroupBox();
            this.buttonFrationalMinus = new PowerLib.WinForms.Controls.XButton();
            this.labelFrationalAmount = new System.Windows.Forms.Label();
            this.buttonFrationalPlus = new PowerLib.WinForms.Controls.XButton();

            // ---- Models page ----
            this.tabPageLoadModels = new System.Windows.Forms.Panel();
            this.labelPageModelsTitle = new System.Windows.Forms.Label();
            this.labelPageModelsSubtitle = new System.Windows.Forms.Label();
            this.groupBoxLoadItaModels = new PowerLib.WinForms.Controls.XGroupBox();
            this.labelLoadModelIta = new System.Windows.Forms.Label();
            this.comboBoxLoadModelIta = new System.Windows.Forms.ComboBox();
            this.groupBoxLoadEtsModels = new PowerLib.WinForms.Controls.XGroupBox();
            this.labelLoadModelEts = new System.Windows.Forms.Label();
            this.comboBoxLoadModelEts = new System.Windows.Forms.ComboBox();
            this.groupBoxTextureResolution = new PowerLib.WinForms.Controls.XGroupBox();
            this.toggleKeepOriginalImageResolution = new Re4QuadExtremeEditor.src.Controls.XToggle();
            this.labelToggleKeepOriginalImageResolution = new System.Windows.Forms.Label();
            this.labelDescKeepOriginalImageResolution = new System.Windows.Forms.Label();
            this.checkBoxForceReloadModels = new ReaLTaiizor.Controls.HopeCheckBox();

            // ---- Footer / shared ----
            this.panelFooter = new System.Windows.Forms.Panel();
            this.panelFooterSeparator = new System.Windows.Forms.Panel();
            this.buttonCancel = new PowerLib.WinForms.Controls.XButton();
            this.buttonOK = new PowerLib.WinForms.Controls.XButton();
            this.folderBrowserDialogDiretory = new System.Windows.Forms.FolderBrowserDialog();
            this.colorDialogColors = new System.Windows.Forms.ColorDialog();

            this.panelSidebar.SuspendLayout();
            this.panelTabHost.SuspendLayout();
            this.panelPages.SuspendLayout();
            this.tabPageDiretory.SuspendLayout();
            this.groupBoxDiretory.SuspendLayout();
            this.groupBoxGamePath.SuspendLayout();
            this.tabPageOthers.SuspendLayout();
            this.groupBoxLanguage.SuspendLayout();
            this.groupBoxColors.SuspendLayout();
            this.groupBoxUIOptions.SuspendLayout();
            this.groupBoxTreeOption.SuspendLayout();
            this.groupBoxPanelSide.SuspendLayout();
            this.tabPageNumbers.SuspendLayout();
            this.groupBoxItemRotations.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownDivider)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownMultiplier)).BeginInit();
            this.groupBoxFloatStyle.SuspendLayout();
            this.groupBoxInputFractionalSymbol.SuspendLayout();
            this.groupBoxOutputFractionalSymbol.SuspendLayout();
            this.groupBoxFractionalPart.SuspendLayout();
            this.tabPageLoadModels.SuspendLayout();
            this.groupBoxLoadItaModels.SuspendLayout();
            this.groupBoxLoadEtsModels.SuspendLayout();
            this.groupBoxTextureResolution.SuspendLayout();
            this.panelFooter.SuspendLayout();
            this.SuspendLayout();
            //
            // panelSidebar  (left navigation rail — holds title + listBoxSections)
            //
            this.panelSidebar.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelSidebar.Controls.Add(this.listBoxSections);
            this.panelSidebar.Controls.Add(this.labelSidebarTitle);
            this.panelSidebar.Location = new System.Drawing.Point(0, 0);
            this.panelSidebar.Name = "panelSidebar";
            this.panelSidebar.Size = new System.Drawing.Size(210, 471);
            this.panelSidebar.TabIndex = 0;
            //
            // labelSidebarTitle
            //
            this.labelSidebarTitle.AutoSize = false;
            this.labelSidebarTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.labelSidebarTitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelSidebarTitle.Height = 54;
            this.labelSidebarTitle.Location = new System.Drawing.Point(0, 0);
            this.labelSidebarTitle.Name = "labelSidebarTitle";
            this.labelSidebarTitle.Padding = new System.Windows.Forms.Padding(20, 18, 10, 0);
            this.labelSidebarTitle.Size = new System.Drawing.Size(210, 54);
            this.labelSidebarTitle.TabIndex = 0;
            this.labelSidebarTitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsForm);
            //
            // listBoxSections
            //
            this.listBoxSections.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.listBoxSections.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listBoxSections.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.listBoxSections.FormattingEnabled = true;
            this.listBoxSections.IntegralHeight = false;
            this.listBoxSections.ItemHeight = 42;
            // Items are populated in OptionsForm.cs (constructor) via Lang.GetText, not
            // hardcoded here, so the section names follow the selected language. See
            // eLang.OptionsListBoxSectionDirectory/Other/LoadModels/Numbers and
            // OptionsForm.StartUpdateTranslation for the live-language-switch update.
            this.listBoxSections.Location = new System.Drawing.Point(0, 54);
            this.listBoxSections.Name = "listBoxSections";
            this.listBoxSections.Size = new System.Drawing.Size(210, 417);
            this.listBoxSections.TabIndex = 1;
            // SelectedIndex is set in OptionsForm.cs's constructor, after the Items are
            // populated there via Lang.GetText - setting it here (before any Items exist,
            // since InitializeComponent runs first) throws InvalidArgument on an empty list.
            this.listBoxSections.SelectedIndexChanged += new System.EventHandler(this.listBoxSections_SelectedIndexChanged);
            //
            // panelTabHost
            //
            this.panelTabHost.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelTabHost.Controls.Add(this.panelPages);
            this.panelTabHost.Location = new System.Drawing.Point(210, 0);
            this.panelTabHost.Name = "panelTabHost";
            this.panelTabHost.Size = new System.Drawing.Size(582, 471);
            this.panelTabHost.TabIndex = 1;
            //
            // panelPages
            //
            this.panelPages.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelPages.Controls.Add(this.tabPageDiretory);
            this.panelPages.Controls.Add(this.tabPageOthers);
            this.panelPages.Controls.Add(this.tabPageNumbers);
            this.panelPages.Controls.Add(this.tabPageLoadModels);
            // Plain Panel host (was a TabControl whose tab headers were hidden by oversizing/
            // offsetting it): TabControl/TabPage kept painting the native visual-style page
            // background, which ignored BackColor and broke Dark Mode colors. Panels honor
            // BackColor/ForeColor, so DarkMode.Apply themes them like everything else - the
            // "tabPage" name prefix is what DarkMode.cs matches on, so every page panel below
            // keeps that prefix even though none of them are TabPages anymore.
            this.panelPages.Location = new System.Drawing.Point(0, 0);
            this.panelPages.Name = "panelPages";
            this.panelPages.Size = new System.Drawing.Size(582, 471);
            this.panelPages.TabIndex = 0;
            //
            // ===================== PAGE: Paths =====================
            //
            this.tabPageDiretory.AutoScroll = true;
            this.tabPageDiretory.Controls.Add(this.groupBoxDiretory);
            this.tabPageDiretory.Controls.Add(this.groupBoxGamePath);
            this.tabPageDiretory.Controls.Add(this.labelPagePathsSubtitle);
            this.tabPageDiretory.Controls.Add(this.labelPagePathsTitle);
            this.tabPageDiretory.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tabPageDiretory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabPageDiretory.Name = "tabPageDiretory";
            this.tabPageDiretory.Padding = new System.Windows.Forms.Padding(28, 24, 28, 24);
            this.tabPageDiretory.TabIndex = 0;
            this.tabPageDiretory.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.tabPageDiretory);
            //
            // labelPagePathsTitle
            //
            this.labelPagePathsTitle.AutoSize = true;
            this.labelPagePathsTitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPagePathsTitle.Location = new System.Drawing.Point(28, 24);
            this.labelPagePathsTitle.Name = "labelPagePathsTitle";
            this.labelPagePathsTitle.Size = new System.Drawing.Size(140, 25);
            this.labelPagePathsTitle.TabIndex = 0;
            this.labelPagePathsTitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.tabPageDiretory);
            //
            // labelPagePathsSubtitle
            //
            this.labelPagePathsSubtitle.AutoSize = true;
            this.labelPagePathsSubtitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPagePathsSubtitle.Location = new System.Drawing.Point(29, 53);
            this.labelPagePathsSubtitle.Name = "labelPagePathsSubtitle";
            this.labelPagePathsSubtitle.Size = new System.Drawing.Size(300, 15);
            this.labelPagePathsSubtitle.TabIndex = 1;
            this.labelPagePathsSubtitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsPagePathsSubtitle);
            //
            // groupBoxDiretory  (card)
            //
            this.groupBoxDiretory.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxDiretory.Controls.Add(this.labelxfile);
            this.groupBoxDiretory.Controls.Add(this.textBoxXfileDiretory);
            this.groupBoxDiretory.Controls.Add(this.buttonXfileDiretory);
            this.groupBoxDiretory.Controls.Add(this.labelxscr);
            this.groupBoxDiretory.Controls.Add(this.textBoxXscrDiretory);
            this.groupBoxDiretory.Controls.Add(this.buttonXscrDiretory);
            this.groupBoxDiretory.Controls.Add(this.linkLabelMissingXfileXscar);
            this.groupBoxDiretory.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxDiretory.Location = new System.Drawing.Point(28, 88);
            this.groupBoxDiretory.Name = "groupBoxDiretory";
            this.groupBoxDiretory.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxDiretory.Size = new System.Drawing.Size(498, 200);
            this.groupBoxDiretory.TabIndex = 2;
            this.groupBoxDiretory.TabStop = false;
            this.groupBoxDiretory.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxDiretory);
            //
            // labelxfile
            //
            this.labelxfile.AutoSize = true;
            this.labelxfile.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelxfile.Location = new System.Drawing.Point(3, 10);
            this.labelxfile.Name = "labelxfile";
            this.labelxfile.Size = new System.Drawing.Size(93, 13);
            this.labelxfile.TabIndex = 0;
            this.labelxfile.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelxfile);
            //
            // textBoxXfileDiretory
            //
            this.textBoxXfileDiretory.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxXfileDiretory.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.textBoxXfileDiretory.Hint = "C:\\RE4\\xfile\\";
            this.textBoxXfileDiretory.Location = new System.Drawing.Point(3, 29);
            this.textBoxXfileDiretory.MaxLength = 3000;
            this.textBoxXfileDiretory.Name = "textBoxXfileDiretory";
            this.textBoxXfileDiretory.Size = new System.Drawing.Size(434, 26);
            this.textBoxXfileDiretory.TabIndex = 1;
            //
            // buttonXfileDiretory
            //
            this.buttonXfileDiretory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonXfileDiretory.Location = new System.Drawing.Point(443, 29);
            this.buttonXfileDiretory.Name = "buttonXfileDiretory";
            this.buttonXfileDiretory.RoundedRectangleCornerRadius = 6;
            this.buttonXfileDiretory.Size = new System.Drawing.Size(32, 26);
            this.buttonXfileDiretory.TabIndex = 2;
            this.buttonXfileDiretory.Text = "...";
            this.buttonXfileDiretory.Click += new System.EventHandler(this.buttonXfileDiretory_Click);
            //
            // labelxscr
            //
            this.labelxscr.AutoSize = true;
            this.labelxscr.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelxscr.Location = new System.Drawing.Point(3, 64);
            this.labelxscr.Name = "labelxscr";
            this.labelxscr.Size = new System.Drawing.Size(92, 13);
            this.labelxscr.TabIndex = 3;
            this.labelxscr.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelxscr);
            //
            // textBoxXscrDiretory
            //
            this.textBoxXscrDiretory.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxXscrDiretory.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.textBoxXscrDiretory.Hint = "C:\\RE4\\xscr\\";
            this.textBoxXscrDiretory.Location = new System.Drawing.Point(3, 83);
            this.textBoxXscrDiretory.MaxLength = 3000;
            this.textBoxXscrDiretory.Name = "textBoxXscrDiretory";
            this.textBoxXscrDiretory.Size = new System.Drawing.Size(434, 26);
            this.textBoxXscrDiretory.TabIndex = 4;
            //
            // buttonXscrDiretory
            //
            this.buttonXscrDiretory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonXscrDiretory.Location = new System.Drawing.Point(443, 83);
            this.buttonXscrDiretory.Name = "buttonXscrDiretory";
            this.buttonXscrDiretory.RoundedRectangleCornerRadius = 6;
            this.buttonXscrDiretory.Size = new System.Drawing.Size(32, 26);
            this.buttonXscrDiretory.TabIndex = 5;
            this.buttonXscrDiretory.Text = "...";
            this.buttonXscrDiretory.Click += new System.EventHandler(this.buttonXscrDiretory_Click);
            //
            // linkLabelMissingXfileXscar
            //
            this.linkLabelMissingXfileXscar.AutoSize = true;
            this.linkLabelMissingXfileXscar.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.linkLabelMissingXfileXscar.Location = new System.Drawing.Point(3, 122);
            this.linkLabelMissingXfileXscar.Name = "linkLabelMissingXfileXscar";
            this.linkLabelMissingXfileXscar.Size = new System.Drawing.Size(220, 13);
            this.linkLabelMissingXfileXscar.TabIndex = 6;
            this.linkLabelMissingXfileXscar.TabStop = true;
            this.linkLabelMissingXfileXscar.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLinkLabelMissingXfileXscar);
            this.linkLabelMissingXfileXscar.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.linkLabelMissingXfileXscar_LinkClicked);
            //
            // groupBoxGamePath  (card)
            //
            this.groupBoxGamePath.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxGamePath.Controls.Add(this.labelGamePath);
            this.groupBoxGamePath.Controls.Add(this.textBoxDirectoryUHDRE4);
            this.groupBoxGamePath.Controls.Add(this.buttonDirectoryUHDRE4);
            this.groupBoxGamePath.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxGamePath.Location = new System.Drawing.Point(28, 304);
            this.groupBoxGamePath.Name = "groupBoxGamePath";
            this.groupBoxGamePath.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxGamePath.Size = new System.Drawing.Size(498, 110);
            this.groupBoxGamePath.TabIndex = 3;
            this.groupBoxGamePath.TabStop = false;
            this.groupBoxGamePath.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxGamePath);
            //
            // labelGamePath
            //
            this.labelGamePath.AutoSize = true;
            this.labelGamePath.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelGamePath.Location = new System.Drawing.Point(3, 10);
            this.labelGamePath.Name = "labelGamePath";
            this.labelGamePath.Size = new System.Drawing.Size(200, 13);
            this.labelGamePath.TabIndex = 0;
            this.labelGamePath.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelGamePath);
            //
            // textBoxDirectoryUHDRE4
            //
            this.textBoxDirectoryUHDRE4.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.textBoxDirectoryUHDRE4.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.textBoxDirectoryUHDRE4.Hint = "";
            this.textBoxDirectoryUHDRE4.Location = new System.Drawing.Point(3, 29);
            this.textBoxDirectoryUHDRE4.MaxLength = 3000;
            this.textBoxDirectoryUHDRE4.Name = "textBoxDirectoryUHDRE4";
            this.textBoxDirectoryUHDRE4.Size = new System.Drawing.Size(434, 26);
            this.textBoxDirectoryUHDRE4.TabIndex = 1;
            //
            // buttonDirectoryUHDRE4
            //
            this.buttonDirectoryUHDRE4.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonDirectoryUHDRE4.Location = new System.Drawing.Point(443, 29);
            this.buttonDirectoryUHDRE4.Name = "buttonDirectoryUHDRE4";
            this.buttonDirectoryUHDRE4.RoundedRectangleCornerRadius = 6;
            this.buttonDirectoryUHDRE4.Size = new System.Drawing.Size(32, 26);
            this.buttonDirectoryUHDRE4.TabIndex = 2;
            this.buttonDirectoryUHDRE4.Text = "...";
            this.buttonDirectoryUHDRE4.Click += new System.EventHandler(this.buttonDirectoryUHDRE4_Click);
            //
            // ===================== PAGE: General =====================
            //
            this.tabPageOthers.AutoScroll = true;
            this.tabPageOthers.Controls.Add(this.groupBoxPanelSide);
            this.tabPageOthers.Controls.Add(this.groupBoxTreeOption);
            this.tabPageOthers.Controls.Add(this.groupBoxUIOptions);
            this.tabPageOthers.Controls.Add(this.groupBoxColors);
            this.tabPageOthers.Controls.Add(this.groupBoxLanguage);
            this.tabPageOthers.Controls.Add(this.labelPageGeneralSubtitle);
            this.tabPageOthers.Controls.Add(this.labelPageGeneralTitle);
            this.tabPageOthers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabPageOthers.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tabPageOthers.Name = "tabPageOthers";
            this.tabPageOthers.Visible = false;
            this.tabPageOthers.Padding = new System.Windows.Forms.Padding(28, 24, 28, 24);
            this.tabPageOthers.TabIndex = 1;
            this.tabPageOthers.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.tabPageOthers);
            //
            // labelPageGeneralTitle
            //
            this.labelPageGeneralTitle.AutoSize = true;
            this.labelPageGeneralTitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPageGeneralTitle.Location = new System.Drawing.Point(28, 24);
            this.labelPageGeneralTitle.Name = "labelPageGeneralTitle";
            this.labelPageGeneralTitle.Size = new System.Drawing.Size(140, 25);
            this.labelPageGeneralTitle.TabIndex = 0;
            this.labelPageGeneralTitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.tabPageOthers);
            //
            // labelPageGeneralSubtitle
            //
            this.labelPageGeneralSubtitle.AutoSize = true;
            this.labelPageGeneralSubtitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPageGeneralSubtitle.Location = new System.Drawing.Point(29, 53);
            this.labelPageGeneralSubtitle.Name = "labelPageGeneralSubtitle";
            this.labelPageGeneralSubtitle.Size = new System.Drawing.Size(300, 15);
            this.labelPageGeneralSubtitle.TabIndex = 1;
            this.labelPageGeneralSubtitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsPageGeneralSubtitle);
            //
            // groupBoxLanguage  (card)
            //
            this.groupBoxLanguage.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxLanguage.Controls.Add(this.comboBoxLanguage);
            this.groupBoxLanguage.Controls.Add(this.labelLanguageWarning);
            this.groupBoxLanguage.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxLanguage.Location = new System.Drawing.Point(28, 88);
            this.groupBoxLanguage.Name = "groupBoxLanguage";
            this.groupBoxLanguage.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxLanguage.Size = new System.Drawing.Size(498, 96);
            this.groupBoxLanguage.TabIndex = 2;
            this.groupBoxLanguage.TabStop = false;
            this.groupBoxLanguage.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxLanguage);
            //
            // comboBoxLanguage
            //
            this.comboBoxLanguage.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.comboBoxLanguage.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxLanguage.FormattingEnabled = true;
            this.comboBoxLanguage.Location = new System.Drawing.Point(3, 10);
            this.comboBoxLanguage.Name = "comboBoxLanguage";
            this.comboBoxLanguage.Size = new System.Drawing.Size(466, 23);
            this.comboBoxLanguage.TabIndex = 0;
            //
            // labelLanguageWarning
            //
            this.labelLanguageWarning.AutoSize = true;
            this.labelLanguageWarning.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelLanguageWarning.Location = new System.Drawing.Point(3, 41);
            this.labelLanguageWarning.Name = "labelLanguageWarning";
            this.labelLanguageWarning.Size = new System.Drawing.Size(327, 13);
            this.labelLanguageWarning.TabIndex = 1;
            this.labelLanguageWarning.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelLanguageWarning);
            //
            // groupBoxColors  (card)
            //
            this.groupBoxColors.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxColors.Controls.Add(this.panelSkyColor);
            this.groupBoxColors.Controls.Add(this.labelSkyColor);
            this.groupBoxColors.Controls.Add(this.labelSkyColorDesc);
            this.groupBoxColors.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxColors.Location = new System.Drawing.Point(28, 200);
            this.groupBoxColors.Name = "groupBoxColors";
            this.groupBoxColors.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxColors.Size = new System.Drawing.Size(498, 100);
            this.groupBoxColors.TabIndex = 3;
            this.groupBoxColors.TabStop = false;
            this.groupBoxColors.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxColors);
            //
            // panelSkyColor
            //
            this.panelSkyColor.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panelSkyColor.Cursor = System.Windows.Forms.Cursors.Hand;
            this.panelSkyColor.Location = new System.Drawing.Point(3, 10);
            this.panelSkyColor.Name = "panelSkyColor";
            this.panelSkyColor.Size = new System.Drawing.Size(44, 44);
            this.panelSkyColor.TabIndex = 0;
            this.panelSkyColor.Click += new System.EventHandler(this.panelSkyColor_Click);
            //
            // labelSkyColor
            //
            this.labelSkyColor.AutoSize = true;
            this.labelSkyColor.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelSkyColor.Location = new System.Drawing.Point(59, 11);
            this.labelSkyColor.Name = "labelSkyColor";
            this.labelSkyColor.Size = new System.Drawing.Size(61, 13);
            this.labelSkyColor.TabIndex = 1;
            this.labelSkyColor.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelSkyColor);
            //
            // labelSkyColorDesc
            //
            this.labelSkyColorDesc.AutoSize = true;
            this.labelSkyColorDesc.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelSkyColorDesc.Location = new System.Drawing.Point(59, 29);
            this.labelSkyColorDesc.Name = "labelSkyColorDesc";
            this.labelSkyColorDesc.Size = new System.Drawing.Size(300, 13);
            this.labelSkyColorDesc.TabIndex = 2;
            this.labelSkyColorDesc.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelSkyColorDesc);
            //
            // groupBoxUIOptions  (card — toggle rows)
            //
            this.groupBoxUIOptions.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxUIOptions.Controls.Add(this.toggleDarkMode);
            this.groupBoxUIOptions.Controls.Add(this.labelToggleDarkMode);
            this.groupBoxUIOptions.Controls.Add(this.labelDescDarkMode);
            this.groupBoxUIOptions.Controls.Add(this.panelRowSepUI1);
            this.groupBoxUIOptions.Controls.Add(this.togglePerformanceMonitor);
            this.groupBoxUIOptions.Controls.Add(this.labelTogglePerformanceMonitor);
            this.groupBoxUIOptions.Controls.Add(this.labelDescPerformanceMonitor);
            this.groupBoxUIOptions.Controls.Add(this.panelRowSepUI2);
            this.groupBoxUIOptions.Controls.Add(this.toggleHideMoveCameraPage);
            this.groupBoxUIOptions.Controls.Add(this.labelToggleHideMoveCameraPage);
            this.groupBoxUIOptions.Controls.Add(this.labelDescHideMoveCameraPage);
            this.groupBoxUIOptions.Controls.Add(this.panelRowSepUI3);
            this.groupBoxUIOptions.Controls.Add(this.toggleSaveShowOptions);
            this.groupBoxUIOptions.Controls.Add(this.labelToggleSaveShowOptions);
            this.groupBoxUIOptions.Controls.Add(this.labelDescSaveShowOptions);
            this.groupBoxUIOptions.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxUIOptions.Location = new System.Drawing.Point(28, 316);
            this.groupBoxUIOptions.Name = "groupBoxUIOptions";
            this.groupBoxUIOptions.Padding = new System.Windows.Forms.Padding(16, 8, 16, 10);
            this.groupBoxUIOptions.Size = new System.Drawing.Size(498, 294);
            this.groupBoxUIOptions.TabIndex = 4;
            this.groupBoxUIOptions.TabStop = false;
            this.groupBoxUIOptions.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxUIOptions);
            //
            // toggleDarkMode
            //
            // XToggle (unlike the old HopeToggle) respects whatever Size it's given, so
            // Location.X is set to right-align its 44px width within the card's ~466px
            // content width (groupBoxUIOptions's ClientSize minus its Padding).
            this.toggleDarkMode.Location = new System.Drawing.Point(422, 8);
            this.toggleDarkMode.Name = "toggleDarkMode";
            this.toggleDarkMode.Size = new System.Drawing.Size(44, 22);
            this.toggleDarkMode.TabIndex = 0;
            //
            // labelToggleDarkMode
            //
            this.labelToggleDarkMode.AutoSize = true;
            this.labelToggleDarkMode.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelToggleDarkMode.Location = new System.Drawing.Point(3, 10);
            this.labelToggleDarkMode.Name = "labelToggleDarkMode";
            this.labelToggleDarkMode.Size = new System.Drawing.Size(70, 14);
            this.labelToggleDarkMode.TabIndex = 1;
            this.labelToggleDarkMode.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxDarkMode);
            //
            // labelDescDarkMode
            //
            this.labelDescDarkMode.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescDarkMode.Location = new System.Drawing.Point(3, 27);
            this.labelDescDarkMode.Name = "labelDescDarkMode";
            this.labelDescDarkMode.Size = new System.Drawing.Size(420, 28);
            this.labelDescDarkMode.TabIndex = 2;
            this.labelDescDarkMode.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescDarkMode);
            //
            // panelRowSepUI1
            //
            this.panelRowSepUI1.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelRowSepUI1.Location = new System.Drawing.Point(3, 62);
            this.panelRowSepUI1.Name = "panelRowSepUI1";
            this.panelRowSepUI1.Size = new System.Drawing.Size(479, 1);
            this.panelRowSepUI1.TabIndex = 3;
            //
            // togglePerformanceMonitor
            //
            this.togglePerformanceMonitor.Location = new System.Drawing.Point(422, 71);
            this.togglePerformanceMonitor.Name = "togglePerformanceMonitor";
            this.togglePerformanceMonitor.Size = new System.Drawing.Size(44, 22);
            this.togglePerformanceMonitor.TabIndex = 4;
            //
            // labelTogglePerformanceMonitor
            //
            this.labelTogglePerformanceMonitor.AutoSize = true;
            this.labelTogglePerformanceMonitor.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelTogglePerformanceMonitor.Location = new System.Drawing.Point(3, 73);
            this.labelTogglePerformanceMonitor.Name = "labelTogglePerformanceMonitor";
            this.labelTogglePerformanceMonitor.Size = new System.Drawing.Size(120, 14);
            this.labelTogglePerformanceMonitor.TabIndex = 5;
            this.labelTogglePerformanceMonitor.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxPerformanceMonitor);
            //
            // labelDescPerformanceMonitor
            //
            this.labelDescPerformanceMonitor.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescPerformanceMonitor.Location = new System.Drawing.Point(3, 90);
            this.labelDescPerformanceMonitor.Name = "labelDescPerformanceMonitor";
            this.labelDescPerformanceMonitor.Size = new System.Drawing.Size(420, 28);
            this.labelDescPerformanceMonitor.TabIndex = 6;
            this.labelDescPerformanceMonitor.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescPerformanceMonitor);
            //
            // panelRowSepUI2
            //
            this.panelRowSepUI2.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelRowSepUI2.Location = new System.Drawing.Point(3, 125);
            this.panelRowSepUI2.Name = "panelRowSepUI2";
            this.panelRowSepUI2.Size = new System.Drawing.Size(479, 1);
            this.panelRowSepUI2.TabIndex = 7;
            //
            // toggleHideMoveCameraPage
            //
            this.toggleHideMoveCameraPage.Location = new System.Drawing.Point(422, 134);
            this.toggleHideMoveCameraPage.Name = "toggleHideMoveCameraPage";
            this.toggleHideMoveCameraPage.Size = new System.Drawing.Size(44, 22);
            this.toggleHideMoveCameraPage.TabIndex = 8;
            //
            // labelToggleHideMoveCameraPage
            //
            this.labelToggleHideMoveCameraPage.AutoSize = true;
            this.labelToggleHideMoveCameraPage.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelToggleHideMoveCameraPage.Location = new System.Drawing.Point(3, 136);
            this.labelToggleHideMoveCameraPage.Name = "labelToggleHideMoveCameraPage";
            this.labelToggleHideMoveCameraPage.Size = new System.Drawing.Size(150, 14);
            this.labelToggleHideMoveCameraPage.TabIndex = 9;
            this.labelToggleHideMoveCameraPage.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxHideMoveCameraPage);
            //
            // labelDescHideMoveCameraPage
            //
            this.labelDescHideMoveCameraPage.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescHideMoveCameraPage.Location = new System.Drawing.Point(3, 153);
            this.labelDescHideMoveCameraPage.Name = "labelDescHideMoveCameraPage";
            this.labelDescHideMoveCameraPage.Size = new System.Drawing.Size(420, 28);
            this.labelDescHideMoveCameraPage.TabIndex = 10;
            this.labelDescHideMoveCameraPage.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescHideMoveCameraPage);
            //
            // panelRowSepUI3
            //
            this.panelRowSepUI3.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelRowSepUI3.Location = new System.Drawing.Point(3, 189);
            this.panelRowSepUI3.Name = "panelRowSepUI3";
            this.panelRowSepUI3.Size = new System.Drawing.Size(479, 1);
            this.panelRowSepUI3.TabIndex = 11;
            //
            // toggleSaveShowOptions
            //
            this.toggleSaveShowOptions.Location = new System.Drawing.Point(422, 198);
            this.toggleSaveShowOptions.Name = "toggleSaveShowOptions";
            this.toggleSaveShowOptions.Size = new System.Drawing.Size(44, 22);
            this.toggleSaveShowOptions.TabIndex = 12;
            //
            // labelToggleSaveShowOptions
            //
            this.labelToggleSaveShowOptions.AutoSize = true;
            this.labelToggleSaveShowOptions.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelToggleSaveShowOptions.Location = new System.Drawing.Point(3, 200);
            this.labelToggleSaveShowOptions.Name = "labelToggleSaveShowOptions";
            this.labelToggleSaveShowOptions.Size = new System.Drawing.Size(150, 14);
            this.labelToggleSaveShowOptions.TabIndex = 13;
            this.labelToggleSaveShowOptions.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxSaveShowOptions);
            //
            // labelDescSaveShowOptions
            //
            this.labelDescSaveShowOptions.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescSaveShowOptions.Location = new System.Drawing.Point(3, 217);
            this.labelDescSaveShowOptions.Name = "labelDescSaveShowOptions";
            this.labelDescSaveShowOptions.Size = new System.Drawing.Size(420, 28);
            this.labelDescSaveShowOptions.TabIndex = 14;
            this.labelDescSaveShowOptions.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescSaveShowOptions);
            //
            // groupBoxTreeOption  (card — toggle rows)
            //
            this.groupBoxTreeOption.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxTreeOption.Controls.Add(this.toggleAutoMoveToObjectOnTreeSelect);
            this.groupBoxTreeOption.Controls.Add(this.labelToggleAutoMoveToObjectOnTreeSelect);
            this.groupBoxTreeOption.Controls.Add(this.labelDescAutoMoveToObject);
            this.groupBoxTreeOption.Controls.Add(this.panelRowSepTree1);
            this.groupBoxTreeOption.Controls.Add(this.toggleSelectWithLeftClick);
            this.groupBoxTreeOption.Controls.Add(this.labelToggleSelectWithLeftClick);
            this.groupBoxTreeOption.Controls.Add(this.labelDescSelectWithLeftClick);
            this.groupBoxTreeOption.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxTreeOption.Location = new System.Drawing.Point(28, 626);
            this.groupBoxTreeOption.Name = "groupBoxTreeOption";
            this.groupBoxTreeOption.Padding = new System.Windows.Forms.Padding(16, 8, 16, 10);
            this.groupBoxTreeOption.Size = new System.Drawing.Size(498, 160);
            this.groupBoxTreeOption.TabIndex = 5;
            this.groupBoxTreeOption.TabStop = false;
            this.groupBoxTreeOption.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxTreeOption);
            //
            // toggleAutoMoveToObjectOnTreeSelect
            //
            this.toggleAutoMoveToObjectOnTreeSelect.Location = new System.Drawing.Point(422, 8);
            this.toggleAutoMoveToObjectOnTreeSelect.Name = "toggleAutoMoveToObjectOnTreeSelect";
            this.toggleAutoMoveToObjectOnTreeSelect.Size = new System.Drawing.Size(44, 22);
            this.toggleAutoMoveToObjectOnTreeSelect.TabIndex = 0;
            //
            // labelToggleAutoMoveToObjectOnTreeSelect
            //
            this.labelToggleAutoMoveToObjectOnTreeSelect.AutoSize = true;
            this.labelToggleAutoMoveToObjectOnTreeSelect.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelToggleAutoMoveToObjectOnTreeSelect.Location = new System.Drawing.Point(3, 10);
            this.labelToggleAutoMoveToObjectOnTreeSelect.Name = "labelToggleAutoMoveToObjectOnTreeSelect";
            this.labelToggleAutoMoveToObjectOnTreeSelect.Size = new System.Drawing.Size(200, 14);
            this.labelToggleAutoMoveToObjectOnTreeSelect.TabIndex = 1;
            this.labelToggleAutoMoveToObjectOnTreeSelect.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxAutoMoveToObjectOnTreeSelect);
            //
            // labelDescAutoMoveToObject
            //
            this.labelDescAutoMoveToObject.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescAutoMoveToObject.Location = new System.Drawing.Point(3, 27);
            this.labelDescAutoMoveToObject.Name = "labelDescAutoMoveToObject";
            this.labelDescAutoMoveToObject.Size = new System.Drawing.Size(420, 28);
            this.labelDescAutoMoveToObject.TabIndex = 2;
            this.labelDescAutoMoveToObject.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescAutoMoveToObject);
            //
            // panelRowSepTree1
            //
            this.panelRowSepTree1.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelRowSepTree1.Location = new System.Drawing.Point(3, 62);
            this.panelRowSepTree1.Name = "panelRowSepTree1";
            this.panelRowSepTree1.Size = new System.Drawing.Size(479, 1);
            this.panelRowSepTree1.TabIndex = 3;
            //
            // toggleSelectWithLeftClick
            //
            this.toggleSelectWithLeftClick.Location = new System.Drawing.Point(422, 71);
            this.toggleSelectWithLeftClick.Name = "toggleSelectWithLeftClick";
            this.toggleSelectWithLeftClick.Size = new System.Drawing.Size(44, 22);
            this.toggleSelectWithLeftClick.TabIndex = 4;
            //
            // labelToggleSelectWithLeftClick
            //
            this.labelToggleSelectWithLeftClick.AutoSize = true;
            this.labelToggleSelectWithLeftClick.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelToggleSelectWithLeftClick.Location = new System.Drawing.Point(3, 73);
            this.labelToggleSelectWithLeftClick.Name = "labelToggleSelectWithLeftClick";
            this.labelToggleSelectWithLeftClick.Size = new System.Drawing.Size(150, 14);
            this.labelToggleSelectWithLeftClick.TabIndex = 5;
            this.labelToggleSelectWithLeftClick.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxSelectWithLeftClick);
            //
            // labelDescSelectWithLeftClick
            //
            this.labelDescSelectWithLeftClick.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescSelectWithLeftClick.Location = new System.Drawing.Point(3, 90);
            this.labelDescSelectWithLeftClick.Name = "labelDescSelectWithLeftClick";
            this.labelDescSelectWithLeftClick.Size = new System.Drawing.Size(420, 28);
            this.labelDescSelectWithLeftClick.TabIndex = 6;
            this.labelDescSelectWithLeftClick.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescSelectWithLeftClick);
            //
            // groupBoxPanelSide  (card)
            //
            this.groupBoxPanelSide.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxPanelSide.Controls.Add(this.radioButtonPanelSideLeft);
            this.groupBoxPanelSide.Controls.Add(this.radioButtonPanelSideRight);
            this.groupBoxPanelSide.Controls.Add(this.labelDescPanelSide);
            this.groupBoxPanelSide.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxPanelSide.Location = new System.Drawing.Point(28, 802);
            this.groupBoxPanelSide.Name = "groupBoxPanelSide";
            this.groupBoxPanelSide.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxPanelSide.Size = new System.Drawing.Size(498, 120);
            this.groupBoxPanelSide.TabIndex = 6;
            this.groupBoxPanelSide.TabStop = false;
            this.groupBoxPanelSide.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxPanelSide);
            //
            // radioButtonPanelSideLeft
            //
            this.radioButtonPanelSideLeft.AutoSize = true;
            this.radioButtonPanelSideLeft.Checked = true;
            this.radioButtonPanelSideLeft.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.radioButtonPanelSideLeft.Location = new System.Drawing.Point(3, 10);
            this.radioButtonPanelSideLeft.Name = "radioButtonPanelSideLeft";
            this.radioButtonPanelSideLeft.Size = new System.Drawing.Size(120, 19);
            this.radioButtonPanelSideLeft.TabIndex = 0;
            this.radioButtonPanelSideLeft.TabStop = true;
            this.radioButtonPanelSideLeft.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsRadioButtonPanelSideLeft);
            this.radioButtonPanelSideLeft.UseVisualStyleBackColor = true;
            //
            // radioButtonPanelSideRight
            //
            this.radioButtonPanelSideRight.AutoSize = true;
            this.radioButtonPanelSideRight.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.radioButtonPanelSideRight.Location = new System.Drawing.Point(150, 10);
            this.radioButtonPanelSideRight.Name = "radioButtonPanelSideRight";
            this.radioButtonPanelSideRight.Size = new System.Drawing.Size(60, 19);
            this.radioButtonPanelSideRight.TabIndex = 1;
            this.radioButtonPanelSideRight.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsRadioButtonPanelSideRight);
            this.radioButtonPanelSideRight.UseVisualStyleBackColor = true;
            //
            // labelDescPanelSide
            //
            this.labelDescPanelSide.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescPanelSide.Location = new System.Drawing.Point(3, 34);
            this.labelDescPanelSide.Name = "labelDescPanelSide";
            this.labelDescPanelSide.Size = new System.Drawing.Size(466, 36);
            this.labelDescPanelSide.TabIndex = 9;
            this.labelDescPanelSide.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescPanelSide);
            //
            // ===================== PAGE: Numbers =====================
            //
            this.tabPageNumbers.AutoScroll = true;
            this.tabPageNumbers.Controls.Add(this.groupBoxFloatStyle);
            this.tabPageNumbers.Controls.Add(this.groupBoxItemRotations);
            this.tabPageNumbers.Controls.Add(this.labelPageNumbersSubtitle);
            this.tabPageNumbers.Controls.Add(this.labelPageNumbersTitle);
            this.tabPageNumbers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabPageNumbers.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tabPageNumbers.Name = "tabPageNumbers";
            this.tabPageNumbers.Visible = false;
            this.tabPageNumbers.Padding = new System.Windows.Forms.Padding(28, 24, 28, 24);
            this.tabPageNumbers.TabIndex = 2;
            this.tabPageNumbers.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsListBoxSectionNumbers);
            //
            // labelPageNumbersTitle
            //
            this.labelPageNumbersTitle.AutoSize = true;
            this.labelPageNumbersTitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPageNumbersTitle.Location = new System.Drawing.Point(28, 24);
            this.labelPageNumbersTitle.Name = "labelPageNumbersTitle";
            this.labelPageNumbersTitle.Size = new System.Drawing.Size(140, 25);
            this.labelPageNumbersTitle.TabIndex = 0;
            this.labelPageNumbersTitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsListBoxSectionNumbers);
            //
            // labelPageNumbersSubtitle
            //
            this.labelPageNumbersSubtitle.AutoSize = true;
            this.labelPageNumbersSubtitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPageNumbersSubtitle.Location = new System.Drawing.Point(29, 53);
            this.labelPageNumbersSubtitle.Name = "labelPageNumbersSubtitle";
            this.labelPageNumbersSubtitle.Size = new System.Drawing.Size(300, 15);
            this.labelPageNumbersSubtitle.TabIndex = 1;
            this.labelPageNumbersSubtitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsPageNumbersSubtitle);
            //
            // groupBoxItemRotations  (card)
            //
            this.groupBoxItemRotations.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxItemRotations.Controls.Add(this.checkBoxDisableItemRotations);
            this.groupBoxItemRotations.Controls.Add(this.checkBoxIgnoreRotationForZeroXYZ);
            this.groupBoxItemRotations.Controls.Add(this.checkBoxIgnoreRotationForZisNotGreaterThanZero);
            this.groupBoxItemRotations.Controls.Add(this.labelitemRotationOrderText);
            this.groupBoxItemRotations.Controls.Add(this.comboBoxItemRotationOrder);
            this.groupBoxItemRotations.Controls.Add(this.labelItemExtraCalculation);
            this.groupBoxItemRotations.Controls.Add(this.labelMultiplier);
            this.groupBoxItemRotations.Controls.Add(this.numericUpDownMultiplier);
            this.groupBoxItemRotations.Controls.Add(this.labelDivider);
            this.groupBoxItemRotations.Controls.Add(this.numericUpDownDivider);
            this.groupBoxItemRotations.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxItemRotations.Location = new System.Drawing.Point(28, 88);
            this.groupBoxItemRotations.Name = "groupBoxItemRotations";
            this.groupBoxItemRotations.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxItemRotations.Size = new System.Drawing.Size(498, 282);
            this.groupBoxItemRotations.TabIndex = 2;
            this.groupBoxItemRotations.TabStop = false;
            this.groupBoxItemRotations.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxItemRotations);
            //
            // checkBoxDisableItemRotations
            //
            this.checkBoxDisableItemRotations.Location = new System.Drawing.Point(3, 10);
            this.checkBoxDisableItemRotations.Name = "checkBoxDisableItemRotations";
            this.checkBoxDisableItemRotations.TabIndex = 0;
            this.checkBoxDisableItemRotations.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.checkBoxDisableItemRotations);
            //
            // checkBoxIgnoreRotationForZeroXYZ
            //
            this.checkBoxIgnoreRotationForZeroXYZ.Location = new System.Drawing.Point(3, 34);
            this.checkBoxIgnoreRotationForZeroXYZ.Name = "checkBoxIgnoreRotationForZeroXYZ";
            this.checkBoxIgnoreRotationForZeroXYZ.TabIndex = 1;
            this.checkBoxIgnoreRotationForZeroXYZ.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.checkBoxIgnoreRotationForZeroXYZ);
            //
            // checkBoxIgnoreRotationForZisNotGreaterThanZero
            //
            this.checkBoxIgnoreRotationForZisNotGreaterThanZero.Location = new System.Drawing.Point(3, 58);
            this.checkBoxIgnoreRotationForZisNotGreaterThanZero.Name = "checkBoxIgnoreRotationForZisNotGreaterThanZero";
            this.checkBoxIgnoreRotationForZisNotGreaterThanZero.TabIndex = 2;
            this.checkBoxIgnoreRotationForZisNotGreaterThanZero.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.checkBoxIgnoreRotationForZisNotGreaterThanZero);
            //
            // labelitemRotationOrderText
            //
            this.labelitemRotationOrderText.AutoSize = true;
            this.labelitemRotationOrderText.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelitemRotationOrderText.Location = new System.Drawing.Point(3, 94);
            this.labelitemRotationOrderText.Name = "labelitemRotationOrderText";
            this.labelitemRotationOrderText.Size = new System.Drawing.Size(94, 13);
            this.labelitemRotationOrderText.TabIndex = 3;
            this.labelitemRotationOrderText.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelitemRotationOrderText);
            //
            // comboBoxItemRotationOrder
            //
            this.comboBoxItemRotationOrder.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.comboBoxItemRotationOrder.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxItemRotationOrder.FormattingEnabled = true;
            this.comboBoxItemRotationOrder.Location = new System.Drawing.Point(3, 113);
            this.comboBoxItemRotationOrder.Name = "comboBoxItemRotationOrder";
            this.comboBoxItemRotationOrder.Size = new System.Drawing.Size(466, 21);
            this.comboBoxItemRotationOrder.TabIndex = 4;
            //
            // labelItemExtraCalculation
            //
            this.labelItemExtraCalculation.AutoSize = true;
            this.labelItemExtraCalculation.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelItemExtraCalculation.Location = new System.Drawing.Point(3, 146);
            this.labelItemExtraCalculation.Name = "labelItemExtraCalculation";
            this.labelItemExtraCalculation.Size = new System.Drawing.Size(321, 13);
            this.labelItemExtraCalculation.TabIndex = 5;
            this.labelItemExtraCalculation.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelItemExtraCalculation);
            //
            // labelMultiplier
            //
            this.labelMultiplier.AutoSize = true;
            this.labelMultiplier.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelMultiplier.Location = new System.Drawing.Point(3, 165);
            this.labelMultiplier.Name = "labelMultiplier";
            this.labelMultiplier.Size = new System.Drawing.Size(62, 13);
            this.labelMultiplier.TabIndex = 6;
            this.labelMultiplier.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelMultiplier);
            //
            // numericUpDownMultiplier
            //
            this.numericUpDownMultiplier.DecimalPlaces = 9;
            this.numericUpDownMultiplier.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numericUpDownMultiplier.Location = new System.Drawing.Point(3, 184);
            this.numericUpDownMultiplier.Maximum = new decimal(new int[] {
            1000000000,
            0,
            0,
            0});
            this.numericUpDownMultiplier.Minimum = new decimal(new int[] {
            1000000000,
            0,
            0,
            -2147483648});
            this.numericUpDownMultiplier.Name = "numericUpDownMultiplier";
            this.numericUpDownMultiplier.Size = new System.Drawing.Size(225, 20);
            this.numericUpDownMultiplier.TabIndex = 7;
            this.numericUpDownMultiplier.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            //
            // labelDivider
            //
            this.labelDivider.AutoSize = true;
            this.labelDivider.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDivider.Location = new System.Drawing.Point(244, 165);
            this.labelDivider.Name = "labelDivider";
            this.labelDivider.Size = new System.Drawing.Size(51, 13);
            this.labelDivider.TabIndex = 8;
            this.labelDivider.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelDivider);
            //
            // numericUpDownDivider
            //
            this.numericUpDownDivider.DecimalPlaces = 9;
            this.numericUpDownDivider.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.numericUpDownDivider.Location = new System.Drawing.Point(244, 184);
            this.numericUpDownDivider.Maximum = new decimal(new int[] {
            1000000000,
            0,
            0,
            0});
            this.numericUpDownDivider.Minimum = new decimal(new int[] {
            1000000000,
            0,
            0,
            -2147483648});
            this.numericUpDownDivider.Name = "numericUpDownDivider";
            this.numericUpDownDivider.Size = new System.Drawing.Size(225, 20);
            this.numericUpDownDivider.TabIndex = 9;
            this.numericUpDownDivider.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            //
            // groupBoxFloatStyle  (card, contains two sub group boxes + fractional part)
            //
            this.groupBoxFloatStyle.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxFloatStyle.Controls.Add(this.groupBoxInputFractionalSymbol);
            this.groupBoxFloatStyle.Controls.Add(this.groupBoxOutputFractionalSymbol);
            this.groupBoxFloatStyle.Controls.Add(this.groupBoxFractionalPart);
            this.groupBoxFloatStyle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxFloatStyle.Location = new System.Drawing.Point(28, 384);
            this.groupBoxFloatStyle.Name = "groupBoxFloatStyle";
            this.groupBoxFloatStyle.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxFloatStyle.Size = new System.Drawing.Size(498, 232);
            this.groupBoxFloatStyle.TabIndex = 3;
            this.groupBoxFloatStyle.TabStop = false;
            this.groupBoxFloatStyle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxFloatStyle);
            //
            // groupBoxInputFractionalSymbol
            //
            this.groupBoxInputFractionalSymbol.Controls.Add(this.radioButtonAcceptsCommaAndPeriod);
            this.groupBoxInputFractionalSymbol.Controls.Add(this.radioButtonOnlyAcceptComma);
            this.groupBoxInputFractionalSymbol.Controls.Add(this.radioButtonOnlyAcceptPeriod);
            this.groupBoxInputFractionalSymbol.Location = new System.Drawing.Point(3, 10);
            this.groupBoxInputFractionalSymbol.Name = "groupBoxInputFractionalSymbol";
            this.groupBoxInputFractionalSymbol.Size = new System.Drawing.Size(241, 116);
            this.groupBoxInputFractionalSymbol.TabIndex = 0;
            this.groupBoxInputFractionalSymbol.TabStop = false;
            this.groupBoxInputFractionalSymbol.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxInputFractionalSymbol);
            //
            // radioButtonAcceptsCommaAndPeriod
            //
            this.radioButtonAcceptsCommaAndPeriod.AutoSize = true;
            this.radioButtonAcceptsCommaAndPeriod.Location = new System.Drawing.Point(13, 42);
            this.radioButtonAcceptsCommaAndPeriod.Name = "radioButtonAcceptsCommaAndPeriod";
            this.radioButtonAcceptsCommaAndPeriod.Size = new System.Drawing.Size(178, 17);
            this.radioButtonAcceptsCommaAndPeriod.TabIndex = 0;
            this.radioButtonAcceptsCommaAndPeriod.TabStop = true;
            this.radioButtonAcceptsCommaAndPeriod.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.radioButtonAcceptsCommaAndPeriod);
            this.radioButtonAcceptsCommaAndPeriod.UseVisualStyleBackColor = true;
            this.radioButtonAcceptsCommaAndPeriod.CheckedChanged += new System.EventHandler(this.radioButtonAcceptsCommaAndPeriod_CheckedChanged);
            //
            // radioButtonOnlyAcceptComma
            //
            this.radioButtonOnlyAcceptComma.AutoSize = true;
            this.radioButtonOnlyAcceptComma.Location = new System.Drawing.Point(13, 65);
            this.radioButtonOnlyAcceptComma.Name = "radioButtonOnlyAcceptComma";
            this.radioButtonOnlyAcceptComma.Size = new System.Drawing.Size(136, 17);
            this.radioButtonOnlyAcceptComma.TabIndex = 1;
            this.radioButtonOnlyAcceptComma.TabStop = true;
            this.radioButtonOnlyAcceptComma.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.radioButtonOnlyAcceptComma);
            this.radioButtonOnlyAcceptComma.UseVisualStyleBackColor = true;
            this.radioButtonOnlyAcceptComma.CheckedChanged += new System.EventHandler(this.radioButtonOnlyAcceptComma_CheckedChanged);
            //
            // radioButtonOnlyAcceptPeriod
            //
            this.radioButtonOnlyAcceptPeriod.AutoSize = true;
            this.radioButtonOnlyAcceptPeriod.Location = new System.Drawing.Point(13, 88);
            this.radioButtonOnlyAcceptPeriod.Name = "radioButtonOnlyAcceptPeriod";
            this.radioButtonOnlyAcceptPeriod.Size = new System.Drawing.Size(130, 17);
            this.radioButtonOnlyAcceptPeriod.TabIndex = 2;
            this.radioButtonOnlyAcceptPeriod.TabStop = true;
            this.radioButtonOnlyAcceptPeriod.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.Designer_OptionsForm_radioButtonOnlyAcceptPeriod);
            this.radioButtonOnlyAcceptPeriod.UseVisualStyleBackColor = true;
            this.radioButtonOnlyAcceptPeriod.CheckedChanged += new System.EventHandler(this.radioButtonOnlyAcceptPeriod_CheckedChanged);
            //
            // groupBoxOutputFractionalSymbol
            //
            this.groupBoxOutputFractionalSymbol.Controls.Add(this.radioButtonOutputComma);
            this.groupBoxOutputFractionalSymbol.Controls.Add(this.radioButtonOutputPeriod);
            this.groupBoxOutputFractionalSymbol.Location = new System.Drawing.Point(250, 10);
            this.groupBoxOutputFractionalSymbol.Name = "groupBoxOutputFractionalSymbol";
            this.groupBoxOutputFractionalSymbol.Size = new System.Drawing.Size(223, 116);
            this.groupBoxOutputFractionalSymbol.TabIndex = 1;
            this.groupBoxOutputFractionalSymbol.TabStop = false;
            this.groupBoxOutputFractionalSymbol.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.groupBoxOutputFractionalSymbol);
            //
            // radioButtonOutputComma
            //
            this.radioButtonOutputComma.AutoSize = true;
            this.radioButtonOutputComma.Location = new System.Drawing.Point(14, 42);
            this.radioButtonOutputComma.Name = "radioButtonOutputComma";
            this.radioButtonOutputComma.Size = new System.Drawing.Size(103, 17);
            this.radioButtonOutputComma.TabIndex = 0;
            this.radioButtonOutputComma.TabStop = true;
            this.radioButtonOutputComma.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.radioButtonOutputComma);
            this.radioButtonOutputComma.UseVisualStyleBackColor = true;
            //
            // radioButtonOutputPeriod
            //
            this.radioButtonOutputPeriod.AutoSize = true;
            this.radioButtonOutputPeriod.Location = new System.Drawing.Point(14, 65);
            this.radioButtonOutputPeriod.Name = "radioButtonOutputPeriod";
            this.radioButtonOutputPeriod.Size = new System.Drawing.Size(103, 17);
            this.radioButtonOutputPeriod.TabIndex = 1;
            this.radioButtonOutputPeriod.TabStop = true;
            this.radioButtonOutputPeriod.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.radioButtonOutputPeriod);
            this.radioButtonOutputPeriod.UseVisualStyleBackColor = true;
            //
            // groupBoxFractionalPart
            //
            this.groupBoxFractionalPart.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxFractionalPart.Controls.Add(this.buttonFrationalMinus);
            this.groupBoxFractionalPart.Controls.Add(this.labelFrationalAmount);
            this.groupBoxFractionalPart.Controls.Add(this.buttonFrationalPlus);
            this.groupBoxFractionalPart.Location = new System.Drawing.Point(3, 132);
            this.groupBoxFractionalPart.Name = "groupBoxFractionalPart";
            this.groupBoxFractionalPart.Size = new System.Drawing.Size(470, 60);
            this.groupBoxFractionalPart.TabIndex = 2;
            this.groupBoxFractionalPart.TabStop = false;
            this.groupBoxFractionalPart.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.Designer_OptionsForm_groupBoxFractionalPart);
            //
            // buttonFrationalMinus
            //
            this.buttonFrationalMinus.Location = new System.Drawing.Point(14, 24);
            this.buttonFrationalMinus.Name = "buttonFrationalMinus";
            this.buttonFrationalMinus.RoundedRectangleCornerRadius = 6;
            this.buttonFrationalMinus.Size = new System.Drawing.Size(36, 25);
            this.buttonFrationalMinus.TabIndex = 0;
            this.buttonFrationalMinus.Text = "<<";
            this.buttonFrationalMinus.Click += new System.EventHandler(this.buttonFrationalMinus_Click);
            //
            // labelFrationalAmount
            //
            this.labelFrationalAmount.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelFrationalAmount.Location = new System.Drawing.Point(60, 24);
            this.labelFrationalAmount.Name = "labelFrationalAmount";
            this.labelFrationalAmount.Size = new System.Drawing.Size(350, 25);
            this.labelFrationalAmount.TabIndex = 1;
            this.labelFrationalAmount.Text = "9";
            this.labelFrationalAmount.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // buttonFrationalPlus
            //
            this.buttonFrationalPlus.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonFrationalPlus.Location = new System.Drawing.Point(420, 24);
            this.buttonFrationalPlus.Name = "buttonFrationalPlus";
            this.buttonFrationalPlus.RoundedRectangleCornerRadius = 6;
            this.buttonFrationalPlus.Size = new System.Drawing.Size(36, 25);
            this.buttonFrationalPlus.TabIndex = 2;
            this.buttonFrationalPlus.Text = ">>";
            this.buttonFrationalPlus.Click += new System.EventHandler(this.buttonFrationalPlus_Click);
            //
            // ===================== PAGE: Models =====================
            //
            this.tabPageLoadModels.AutoScroll = true;
            this.tabPageLoadModels.Controls.Add(this.groupBoxLoadItaModels);
            this.tabPageLoadModels.Controls.Add(this.groupBoxLoadEtsModels);
            this.tabPageLoadModels.Controls.Add(this.groupBoxTextureResolution);
            this.tabPageLoadModels.Controls.Add(this.labelPageModelsSubtitle);
            this.tabPageLoadModels.Controls.Add(this.labelPageModelsTitle);
            this.tabPageLoadModels.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabPageLoadModels.Name = "tabPageLoadModels";
            this.tabPageLoadModels.Visible = false;
            this.tabPageLoadModels.Padding = new System.Windows.Forms.Padding(28, 24, 28, 24);
            this.tabPageLoadModels.TabIndex = 3;
            this.tabPageLoadModels.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsTabPageLoadModels);
            //
            // labelPageModelsTitle
            //
            this.labelPageModelsTitle.AutoSize = true;
            this.labelPageModelsTitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPageModelsTitle.Location = new System.Drawing.Point(28, 24);
            this.labelPageModelsTitle.Name = "labelPageModelsTitle";
            this.labelPageModelsTitle.Size = new System.Drawing.Size(140, 25);
            this.labelPageModelsTitle.TabIndex = 0;
            this.labelPageModelsTitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsTabPageLoadModels);
            //
            // labelPageModelsSubtitle
            //
            this.labelPageModelsSubtitle.AutoSize = true;
            this.labelPageModelsSubtitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelPageModelsSubtitle.Location = new System.Drawing.Point(29, 53);
            this.labelPageModelsSubtitle.Name = "labelPageModelsSubtitle";
            this.labelPageModelsSubtitle.Size = new System.Drawing.Size(300, 15);
            this.labelPageModelsSubtitle.TabIndex = 1;
            this.labelPageModelsSubtitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsPageModelsSubtitle);
            //
            // groupBoxLoadItaModels  (card)
            //
            this.groupBoxLoadItaModels.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxLoadItaModels.Controls.Add(this.labelLoadModelIta);
            this.groupBoxLoadItaModels.Controls.Add(this.comboBoxLoadModelIta);
            this.groupBoxLoadItaModels.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxLoadItaModels.Location = new System.Drawing.Point(28, 88);
            this.groupBoxLoadItaModels.Name = "groupBoxLoadItaModels";
            this.groupBoxLoadItaModels.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxLoadItaModels.Size = new System.Drawing.Size(498, 90);
            this.groupBoxLoadItaModels.TabIndex = 2;
            this.groupBoxLoadItaModels.TabStop = false;
            this.groupBoxLoadItaModels.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxLoadItaModels);
            //
            // labelLoadModelIta
            //
            this.labelLoadModelIta.AutoSize = true;
            this.labelLoadModelIta.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelLoadModelIta.Location = new System.Drawing.Point(3, 10);
            this.labelLoadModelIta.Name = "labelLoadModelIta";
            this.labelLoadModelIta.Size = new System.Drawing.Size(120, 15);
            this.labelLoadModelIta.TabIndex = 0;
            this.labelLoadModelIta.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelLoadModelIta);
            //
            // comboBoxLoadModelIta
            //
            this.comboBoxLoadModelIta.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.comboBoxLoadModelIta.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxLoadModelIta.FormattingEnabled = true;
            this.comboBoxLoadModelIta.Location = new System.Drawing.Point(3, 29);
            this.comboBoxLoadModelIta.Name = "comboBoxLoadModelIta";
            this.comboBoxLoadModelIta.Size = new System.Drawing.Size(466, 23);
            this.comboBoxLoadModelIta.TabIndex = 1;
            //
            // groupBoxLoadEtsModels  (card)
            //
            this.groupBoxLoadEtsModels.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxLoadEtsModels.Controls.Add(this.labelLoadModelEts);
            this.groupBoxLoadEtsModels.Controls.Add(this.comboBoxLoadModelEts);
            this.groupBoxLoadEtsModels.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxLoadEtsModels.Location = new System.Drawing.Point(28, 190);
            this.groupBoxLoadEtsModels.Name = "groupBoxLoadEtsModels";
            this.groupBoxLoadEtsModels.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxLoadEtsModels.Size = new System.Drawing.Size(498, 90);
            this.groupBoxLoadEtsModels.TabIndex = 3;
            this.groupBoxLoadEtsModels.TabStop = false;
            this.groupBoxLoadEtsModels.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxLoadEtsModels);
            //
            // labelLoadModelEts
            //
            this.labelLoadModelEts.AutoSize = true;
            this.labelLoadModelEts.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelLoadModelEts.Location = new System.Drawing.Point(3, 10);
            this.labelLoadModelEts.Name = "labelLoadModelEts";
            this.labelLoadModelEts.Size = new System.Drawing.Size(120, 15);
            this.labelLoadModelEts.TabIndex = 0;
            this.labelLoadModelEts.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelLoadModelEts);
            //
            // comboBoxLoadModelEts
            //
            this.comboBoxLoadModelEts.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.comboBoxLoadModelEts.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxLoadModelEts.FormattingEnabled = true;
            this.comboBoxLoadModelEts.Location = new System.Drawing.Point(3, 29);
            this.comboBoxLoadModelEts.Name = "comboBoxLoadModelEts";
            this.comboBoxLoadModelEts.Size = new System.Drawing.Size(466, 23);
            this.comboBoxLoadModelEts.TabIndex = 1;
            //
            // groupBoxTextureResolution  (card — toggle row)
            //
            this.groupBoxTextureResolution.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBoxTextureResolution.Controls.Add(this.toggleKeepOriginalImageResolution);
            this.groupBoxTextureResolution.Controls.Add(this.labelToggleKeepOriginalImageResolution);
            this.groupBoxTextureResolution.Controls.Add(this.labelDescKeepOriginalImageResolution);
            this.groupBoxTextureResolution.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.groupBoxTextureResolution.Location = new System.Drawing.Point(28, 296);
            this.groupBoxTextureResolution.Name = "groupBoxTextureResolution";
            this.groupBoxTextureResolution.Padding = new System.Windows.Forms.Padding(16, 8, 16, 16);
            this.groupBoxTextureResolution.Size = new System.Drawing.Size(498, 112);
            this.groupBoxTextureResolution.TabIndex = 4;
            this.groupBoxTextureResolution.TabStop = false;
            this.groupBoxTextureResolution.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsGroupBoxTextureResolution);
            //
            // toggleKeepOriginalImageResolution
            //
            this.toggleKeepOriginalImageResolution.Location = new System.Drawing.Point(422, 8);
            this.toggleKeepOriginalImageResolution.Name = "toggleKeepOriginalImageResolution";
            this.toggleKeepOriginalImageResolution.Size = new System.Drawing.Size(44, 22);
            this.toggleKeepOriginalImageResolution.TabIndex = 0;
            //
            // labelToggleKeepOriginalImageResolution
            //
            this.labelToggleKeepOriginalImageResolution.AutoSize = true;
            this.labelToggleKeepOriginalImageResolution.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelToggleKeepOriginalImageResolution.Location = new System.Drawing.Point(3, 10);
            this.labelToggleKeepOriginalImageResolution.Name = "labelToggleKeepOriginalImageResolution";
            this.labelToggleKeepOriginalImageResolution.Size = new System.Drawing.Size(200, 14);
            this.labelToggleKeepOriginalImageResolution.TabIndex = 1;
            this.labelToggleKeepOriginalImageResolution.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsCheckBoxKeepOriginalImageResolution);
            //
            // labelDescKeepOriginalImageResolution
            //
            this.labelDescKeepOriginalImageResolution.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelDescKeepOriginalImageResolution.Location = new System.Drawing.Point(3, 27);
            this.labelDescKeepOriginalImageResolution.Name = "labelDescKeepOriginalImageResolution";
            this.labelDescKeepOriginalImageResolution.Size = new System.Drawing.Size(405, 44);
            this.labelDescKeepOriginalImageResolution.TabIndex = 2;
            this.labelDescKeepOriginalImageResolution.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsLabelDescKeepOriginalImageResolution);
            //
            // ===================== Footer =====================
            //
            this.panelFooter.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelFooter.Controls.Add(this.panelFooterSeparator);
            this.panelFooter.Controls.Add(this.checkBoxForceReloadModels);
            this.panelFooter.Controls.Add(this.buttonOK);
            this.panelFooter.Controls.Add(this.buttonCancel);
            this.panelFooter.Location = new System.Drawing.Point(0, 471);
            this.panelFooter.Name = "panelFooter";
            this.panelFooter.Size = new System.Drawing.Size(792, 65);
            this.panelFooter.TabIndex = 2;
            //
            // panelFooterSeparator
            //
            this.panelFooterSeparator.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelFooterSeparator.Location = new System.Drawing.Point(0, 0);
            this.panelFooterSeparator.Name = "panelFooterSeparator";
            this.panelFooterSeparator.Size = new System.Drawing.Size(792, 1);
            this.panelFooterSeparator.TabIndex = 0;
            //
            // checkBoxForceReloadModels
            //
            this.checkBoxForceReloadModels.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.checkBoxForceReloadModels.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.checkBoxForceReloadModels.Location = new System.Drawing.Point(12, 21);
            this.checkBoxForceReloadModels.Name = "checkBoxForceReloadModels";
            this.checkBoxForceReloadModels.TabIndex = 1;
            this.checkBoxForceReloadModels.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.checkBoxForceReloadModels);
            //
            // buttonOK
            //
            this.buttonOK.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonOK.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonOK.Location = new System.Drawing.Point(601, 18);
            this.buttonOK.Name = "buttonOK";
            this.buttonOK.RoundedRectangleCornerRadius = 6;
            this.buttonOK.Size = new System.Drawing.Size(90, 28);
            this.buttonOK.TabIndex = 2;
            this.buttonOK.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.Options_buttonOK);
            this.buttonOK.Click += new System.EventHandler(this.buttonOK_Click);
            //
            // buttonCancel
            //
            this.buttonCancel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonCancel.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonCancel.Location = new System.Drawing.Point(695, 18);
            this.buttonCancel.Name = "buttonCancel";
            this.buttonCancel.RoundedRectangleCornerRadius = 6;
            this.buttonCancel.Size = new System.Drawing.Size(90, 28);
            this.buttonCancel.TabIndex = 3;
            this.buttonCancel.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.Options_buttonCancel);
            this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
            //
            // folderBrowserDialogDiretory
            //
            this.folderBrowserDialogDiretory.RootFolder = System.Environment.SpecialFolder.MyComputer;
            this.folderBrowserDialogDiretory.ShowNewFolderButton = false;
            //
            // colorDialogColors
            //
            this.colorDialogColors.FullOpen = true;
            this.colorDialogColors.SolidColorOnly = true;
            //
            // OptionsForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            // None: Font-based scaling against the old (6,13) base stretched every hand-set pixel
            // value by the wider Inter font and made ClientSize/MinimumSize/cards disagree.
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(792, 536);
            this.Controls.Add(this.panelTabHost);
            this.Controls.Add(this.panelSidebar);
            this.Controls.Add(this.panelFooter);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.SizableToolWindow;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(800, 560);
            this.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Name = "OptionsForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OptionsForm);
            this.TopMost = true;
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.OptionsForm_KeyDown);
            this.panelSidebar.ResumeLayout(false);
            this.panelTabHost.ResumeLayout(false);
            this.panelPages.ResumeLayout(false);
            this.tabPageDiretory.ResumeLayout(false);
            this.tabPageDiretory.PerformLayout();
            this.groupBoxDiretory.ResumeLayout(false);
            this.groupBoxDiretory.PerformLayout();
            this.groupBoxGamePath.ResumeLayout(false);
            this.groupBoxGamePath.PerformLayout();
            this.tabPageOthers.ResumeLayout(false);
            this.tabPageOthers.PerformLayout();
            this.groupBoxLanguage.ResumeLayout(false);
            this.groupBoxLanguage.PerformLayout();
            this.groupBoxColors.ResumeLayout(false);
            this.groupBoxColors.PerformLayout();
            this.groupBoxUIOptions.ResumeLayout(false);
            this.groupBoxUIOptions.PerformLayout();
            this.groupBoxTreeOption.ResumeLayout(false);
            this.groupBoxTreeOption.PerformLayout();
            this.groupBoxPanelSide.ResumeLayout(false);
            this.groupBoxPanelSide.PerformLayout();
            this.tabPageNumbers.ResumeLayout(false);
            this.tabPageNumbers.PerformLayout();
            this.groupBoxItemRotations.ResumeLayout(false);
            this.groupBoxItemRotations.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownDivider)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownMultiplier)).EndInit();
            this.groupBoxFloatStyle.ResumeLayout(false);
            this.groupBoxInputFractionalSymbol.ResumeLayout(false);
            this.groupBoxInputFractionalSymbol.PerformLayout();
            this.groupBoxOutputFractionalSymbol.ResumeLayout(false);
            this.groupBoxOutputFractionalSymbol.PerformLayout();
            this.groupBoxFractionalPart.ResumeLayout(false);
            this.groupBoxFractionalPart.PerformLayout();
            this.tabPageLoadModels.ResumeLayout(false);
            this.tabPageLoadModels.PerformLayout();
            this.groupBoxLoadItaModels.ResumeLayout(false);
            this.groupBoxLoadItaModels.PerformLayout();
            this.groupBoxLoadEtsModels.ResumeLayout(false);
            this.groupBoxLoadEtsModels.PerformLayout();
            this.groupBoxTextureResolution.ResumeLayout(false);
            this.groupBoxTextureResolution.PerformLayout();
            this.panelFooter.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelSidebar;
        private System.Windows.Forms.Label labelSidebarTitle;
        private System.Windows.Forms.ListBox listBoxSections;
        private System.Windows.Forms.Panel panelTabHost;
        private System.Windows.Forms.Panel panelPages;

        private System.Windows.Forms.Panel tabPageDiretory;
        private System.Windows.Forms.Label labelPagePathsTitle;
        private System.Windows.Forms.Label labelPagePathsSubtitle;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxDiretory;
        private System.Windows.Forms.Label labelxfile;
        private ReaLTaiizor.Controls.HopeTextBox textBoxXfileDiretory;
        private PowerLib.WinForms.Controls.XButton buttonXfileDiretory;
        private System.Windows.Forms.Label labelxscr;
        private ReaLTaiizor.Controls.HopeTextBox textBoxXscrDiretory;
        private PowerLib.WinForms.Controls.XButton buttonXscrDiretory;
        private System.Windows.Forms.LinkLabel linkLabelMissingXfileXscar;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxGamePath;
        private System.Windows.Forms.Label labelGamePath;
        private ReaLTaiizor.Controls.HopeTextBox textBoxDirectoryUHDRE4;
        private PowerLib.WinForms.Controls.XButton buttonDirectoryUHDRE4;

        private System.Windows.Forms.Panel tabPageOthers;
        private System.Windows.Forms.Label labelPageGeneralTitle;
        private System.Windows.Forms.Label labelPageGeneralSubtitle;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxLanguage;
        private System.Windows.Forms.ComboBox comboBoxLanguage;
        private System.Windows.Forms.Label labelLanguageWarning;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxColors;
        private System.Windows.Forms.Panel panelSkyColor;
        private System.Windows.Forms.Label labelSkyColor;
        private System.Windows.Forms.Label labelSkyColorDesc;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxUIOptions;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleDarkMode;
        private System.Windows.Forms.Label labelToggleDarkMode;
        private System.Windows.Forms.Label labelDescDarkMode;
        private System.Windows.Forms.Panel panelRowSepUI1;
        private Re4QuadExtremeEditor.src.Controls.XToggle togglePerformanceMonitor;
        private System.Windows.Forms.Label labelTogglePerformanceMonitor;
        private System.Windows.Forms.Label labelDescPerformanceMonitor;
        private System.Windows.Forms.Panel panelRowSepUI2;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleHideMoveCameraPage;
        private System.Windows.Forms.Label labelToggleHideMoveCameraPage;
        private System.Windows.Forms.Label labelDescHideMoveCameraPage;
        private System.Windows.Forms.Panel panelRowSepUI3;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleSaveShowOptions;
        private System.Windows.Forms.Label labelToggleSaveShowOptions;
        private System.Windows.Forms.Label labelDescSaveShowOptions;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxTreeOption;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleAutoMoveToObjectOnTreeSelect;
        private System.Windows.Forms.Label labelToggleAutoMoveToObjectOnTreeSelect;
        private System.Windows.Forms.Label labelDescAutoMoveToObject;
        private System.Windows.Forms.Panel panelRowSepTree1;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleSelectWithLeftClick;
        private System.Windows.Forms.Label labelToggleSelectWithLeftClick;
        private System.Windows.Forms.Label labelDescSelectWithLeftClick;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxPanelSide;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonPanelSideLeft;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonPanelSideRight;
        private System.Windows.Forms.Label labelDescPanelSide;

        private System.Windows.Forms.Panel tabPageNumbers;
        private System.Windows.Forms.Label labelPageNumbersTitle;
        private System.Windows.Forms.Label labelPageNumbersSubtitle;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxItemRotations;
        private ReaLTaiizor.Controls.HopeCheckBox checkBoxDisableItemRotations;
        private ReaLTaiizor.Controls.HopeCheckBox checkBoxIgnoreRotationForZeroXYZ;
        private ReaLTaiizor.Controls.HopeCheckBox checkBoxIgnoreRotationForZisNotGreaterThanZero;
        private System.Windows.Forms.Label labelitemRotationOrderText;
        private System.Windows.Forms.ComboBox comboBoxItemRotationOrder;
        private System.Windows.Forms.Label labelItemExtraCalculation;
        private System.Windows.Forms.Label labelMultiplier;
        private System.Windows.Forms.NumericUpDown numericUpDownMultiplier;
        private System.Windows.Forms.Label labelDivider;
        private System.Windows.Forms.NumericUpDown numericUpDownDivider;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxFloatStyle;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxInputFractionalSymbol;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonAcceptsCommaAndPeriod;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonOnlyAcceptComma;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonOnlyAcceptPeriod;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxOutputFractionalSymbol;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonOutputComma;
        private PowerLib.WinForms.Controls.XRadioButton radioButtonOutputPeriod;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxFractionalPart;
        private PowerLib.WinForms.Controls.XButton buttonFrationalMinus;
        private System.Windows.Forms.Label labelFrationalAmount;
        private PowerLib.WinForms.Controls.XButton buttonFrationalPlus;

        private System.Windows.Forms.Panel tabPageLoadModels;
        private System.Windows.Forms.Label labelPageModelsTitle;
        private System.Windows.Forms.Label labelPageModelsSubtitle;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxLoadItaModels;
        private System.Windows.Forms.Label labelLoadModelIta;
        private System.Windows.Forms.ComboBox comboBoxLoadModelIta;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxLoadEtsModels;
        private System.Windows.Forms.Label labelLoadModelEts;
        private System.Windows.Forms.ComboBox comboBoxLoadModelEts;
        private PowerLib.WinForms.Controls.XGroupBox groupBoxTextureResolution;
        private Re4QuadExtremeEditor.src.Controls.XToggle toggleKeepOriginalImageResolution;
        private System.Windows.Forms.Label labelToggleKeepOriginalImageResolution;
        private System.Windows.Forms.Label labelDescKeepOriginalImageResolution;

        private System.Windows.Forms.Panel panelFooter;
        private System.Windows.Forms.Panel panelFooterSeparator;
        private PowerLib.WinForms.Controls.XButton buttonCancel;
        private PowerLib.WinForms.Controls.XButton buttonOK;
        private ReaLTaiizor.Controls.HopeCheckBox checkBoxForceReloadModels;
        private System.Windows.Forms.FolderBrowserDialog folderBrowserDialogDiretory;
        private System.Windows.Forms.ColorDialog colorDialogColors;
    }
}
