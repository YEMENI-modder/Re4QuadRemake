namespace Re4QuadExtremeEditor.src.Controls
{
    partial class OrientationControl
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.flowLayoutPanelBar = new System.Windows.Forms.FlowLayoutPanel();
            this.labelGizmoMode = new System.Windows.Forms.Label();
            this.comboBoxGizmoMode = new System.Windows.Forms.ComboBox();
            this.labelBarSeparator = new System.Windows.Forms.Label();
            this.labelOrientationTitle = new System.Windows.Forms.Label();
            this.comboBoxOrientation = new System.Windows.Forms.ComboBox();
            this.flowLayoutPanelBar.SuspendLayout();
            this.SuspendLayout();
            // 
            // flowLayoutPanelBar
            // 
            // One dedicated row (see MainForm: it sits on top of panelControls, above the
            // Move/Camera pads): "Gizmo Mode : [combo] | Transform Orientation : [combo]".
            // A FlowLayoutPanel instead of hand-placed pixel positions, so the row follows
            // whatever width the embedded Inter font and the current language give each label,
            // and a hidden item (the orientation half while the VIEW tool is active) simply
            // collapses instead of leaving a gap.
            this.flowLayoutPanelBar.AutoScroll = false;
            this.flowLayoutPanelBar.BackColor = System.Drawing.Color.Transparent;
            this.flowLayoutPanelBar.Controls.Add(this.labelGizmoMode);
            this.flowLayoutPanelBar.Controls.Add(this.comboBoxGizmoMode);
            this.flowLayoutPanelBar.Controls.Add(this.labelBarSeparator);
            this.flowLayoutPanelBar.Controls.Add(this.labelOrientationTitle);
            this.flowLayoutPanelBar.Controls.Add(this.comboBoxOrientation);
            this.flowLayoutPanelBar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowLayoutPanelBar.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
            this.flowLayoutPanelBar.Location = new System.Drawing.Point(0, 0);
            this.flowLayoutPanelBar.Name = "flowLayoutPanelBar";
            this.flowLayoutPanelBar.Padding = new System.Windows.Forms.Padding(8, 3, 8, 3);
            this.flowLayoutPanelBar.Size = new System.Drawing.Size(520, 34);
            this.flowLayoutPanelBar.TabIndex = 0;
            this.flowLayoutPanelBar.WrapContents = false;
            // 
            // labelGizmoMode
            // 
            this.labelGizmoMode.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.labelGizmoMode.AutoSize = true;
            this.labelGizmoMode.BackColor = System.Drawing.Color.Transparent;
            this.labelGizmoMode.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold);
            this.labelGizmoMode.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.labelGizmoMode.Name = "labelGizmoMode";
            this.labelGizmoMode.TabIndex = 0;
            this.labelGizmoMode.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.OrientationControlLabelGizmoMode);
            // 
            // comboBoxGizmoMode
            // 
            // Index order matches MainForm.SetBlenderTool / GizmoModeComboBox_SelectedIndexChanged.
            // SelectedIndex is set here, before MainForm subscribes to SelectedIndexChanged, so
            // building the control doesn't trigger a tool switch.
            this.comboBoxGizmoMode.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.comboBoxGizmoMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxGizmoMode.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold);
            this.comboBoxGizmoMode.FormattingEnabled = true;
            this.comboBoxGizmoMode.Items.AddRange(new object[] {
            "VIEW",
            "MOVE",
            "Rotation",
            "Scale"});
            this.comboBoxGizmoMode.Margin = new System.Windows.Forms.Padding(0, 0, 0, 0);
            this.comboBoxGizmoMode.Name = "comboBoxGizmoMode";
            this.comboBoxGizmoMode.Size = new System.Drawing.Size(116, 22);
            this.comboBoxGizmoMode.TabIndex = 1;
            this.comboBoxGizmoMode.TabStop = false;
            this.comboBoxGizmoMode.SelectedIndex = 0;
            // 
            // labelBarSeparator
            // 
            this.labelBarSeparator.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.labelBarSeparator.AutoSize = true;
            this.labelBarSeparator.BackColor = System.Drawing.Color.Transparent;
            this.labelBarSeparator.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold);
            this.labelBarSeparator.Margin = new System.Windows.Forms.Padding(12, 0, 12, 0);
            this.labelBarSeparator.Name = "labelBarSeparator";
            this.labelBarSeparator.TabIndex = 2;
            this.labelBarSeparator.Text = "|";
            this.labelBarSeparator.Visible = false;
            // 
            // labelOrientationTitle
            // 
            this.labelOrientationTitle.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.labelOrientationTitle.AutoSize = true;
            this.labelOrientationTitle.BackColor = System.Drawing.Color.Transparent;
            this.labelOrientationTitle.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold);
            this.labelOrientationTitle.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.labelOrientationTitle.Name = "labelOrientationTitle";
            this.labelOrientationTitle.TabIndex = 3;
            this.labelOrientationTitle.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.AdvertisingLabelOrientationTitle);
            this.labelOrientationTitle.Visible = false;
            // 
            // comboBoxOrientation
            // 
            this.comboBoxOrientation.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.comboBoxOrientation.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxOrientation.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold);
            this.comboBoxOrientation.FormattingEnabled = true;
            this.comboBoxOrientation.Items.AddRange(new object[] {
            "Local",
            "Global"});
            this.comboBoxOrientation.Margin = new System.Windows.Forms.Padding(0, 0, 0, 0);
            this.comboBoxOrientation.Name = "comboBoxOrientation";
            this.comboBoxOrientation.Size = new System.Drawing.Size(96, 22);
            this.comboBoxOrientation.TabIndex = 4;
            this.comboBoxOrientation.TabStop = false;
            this.comboBoxOrientation.Visible = false;
            // 
            // OrientationControl
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.Transparent;
            this.Controls.Add(this.flowLayoutPanelBar);
            this.Name = "OrientationControl";
            this.Size = new System.Drawing.Size(520, 34);
            this.flowLayoutPanelBar.ResumeLayout(false);
            this.flowLayoutPanelBar.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelBar;
        private System.Windows.Forms.Label labelGizmoMode;
        private System.Windows.Forms.Label labelBarSeparator;
        private System.Windows.Forms.Label labelOrientationTitle;
        private System.Windows.Forms.ComboBox comboBoxOrientation;
        private System.Windows.Forms.ComboBox comboBoxGizmoMode;
    }
}
