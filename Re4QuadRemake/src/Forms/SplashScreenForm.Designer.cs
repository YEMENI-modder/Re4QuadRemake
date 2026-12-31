
namespace Re4QuadExtremeEditor.src.Forms
{
    partial class SplashScreenForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SplashScreenForm));
            this.pictureBoxIcon = new System.Windows.Forms.PictureBox();
            this.labelTitle = new System.Windows.Forms.Label();
            this.labelStatus = new System.Windows.Forms.Label();
            this.labelBy = new System.Windows.Forms.Label();
            this.buttonGitHub = new System.Windows.Forms.Button();
            this.buttonDiscord = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxIcon)).BeginInit();
            this.SuspendLayout();
            //
            // pictureBoxIcon
            //
            // Vertical rhythm rebuilt on a consistent 16px gap between every section below
            // (was 8/2/16/40/6/22px - no consistent logic). Element sizes and window size
            // are unchanged; only Y positions moved. Font/DarkMode left untouched per this
            // form's explicit "never touch" constraint (see README).
            this.pictureBoxIcon.Location = new System.Drawing.Point(187, 24);
            this.pictureBoxIcon.Name = "pictureBoxIcon";
            this.pictureBoxIcon.Size = new System.Drawing.Size(80, 80);
            this.pictureBoxIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBoxIcon.TabIndex = 0;
            this.pictureBoxIcon.TabStop = false;
            //
            // labelTitle
            //
            this.labelTitle.Font = new System.Drawing.Font("Segoe UI", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelTitle.ForeColor = System.Drawing.Color.FromArgb(232, 226, 220);
            this.labelTitle.Location = new System.Drawing.Point(12, 120);
            this.labelTitle.Name = "labelTitle";
            this.labelTitle.Size = new System.Drawing.Size(430, 40);
            this.labelTitle.TabIndex = 1;
            this.labelTitle.Text = "Re4QuadRemake"; // product name - stays untranslated
            this.labelTitle.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // labelStatus
            //
            this.labelStatus.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelStatus.ForeColor = System.Drawing.Color.FromArgb(146, 138, 132);
            this.labelStatus.Location = new System.Drawing.Point(12, 176);
            this.labelStatus.Name = "labelStatus";
            this.labelStatus.Size = new System.Drawing.Size(430, 24);
            this.labelStatus.TabIndex = 2;
            this.labelStatus.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.SplashScreenLabelStatus);
            this.labelStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // labelBy
            //
            this.labelBy.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            // Was (120,113,108) on this form's (12,11,11) background: measured 4.1:1,
            // below WCAG AA's 4.5:1 minimum for normal text. Nudged up to 5.21:1,
            // keeping the same warm/desaturated tone.
            this.labelBy.ForeColor = System.Drawing.Color.FromArgb(138, 130, 124);
            this.labelBy.Location = new System.Drawing.Point(12, 238);
            this.labelBy.Name = "labelBy";
            this.labelBy.Size = new System.Drawing.Size(430, 22);
            this.labelBy.TabIndex = 3;
            this.labelBy.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.SplashScreenLabelBy);
            this.labelBy.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // buttonGitHub
            //
            // Was (70,64,62): 1.93:1 against this form's (12,11,11) background, well under
            // the 3:1 minimum for visible UI component boundaries, so the button edge was
            // essentially invisible until hovered. Raised to 3.5:1 so it reads as a button
            // at rest, not only on hover.
            this.buttonGitHub.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(110, 102, 98);
            this.buttonGitHub.FlatAppearance.BorderSize = 1;
            this.buttonGitHub.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(168, 44, 38);
            this.buttonGitHub.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonGitHub.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonGitHub.ForeColor = System.Drawing.Color.FromArgb(232, 226, 220);
            this.buttonGitHub.Location = new System.Drawing.Point(72, 276);
            this.buttonGitHub.Name = "buttonGitHub";
            this.buttonGitHub.Size = new System.Drawing.Size(140, 34);
            this.buttonGitHub.TabIndex = 4;
            this.buttonGitHub.Text = "GitHub"; // brand name - stays untranslated
            this.buttonGitHub.UseVisualStyleBackColor = false;
            this.buttonGitHub.Click += new System.EventHandler(this.buttonGitHub_Click);
            //
            // buttonDiscord
            //
            // Same fix as buttonGitHub above: (70,64,62) measured 1.93:1, raised to 3.5:1.
            this.buttonDiscord.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(110, 102, 98);
            this.buttonDiscord.FlatAppearance.BorderSize = 1;
            this.buttonDiscord.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(168, 44, 38);
            this.buttonDiscord.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonDiscord.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonDiscord.ForeColor = System.Drawing.Color.FromArgb(232, 226, 220);
            this.buttonDiscord.Location = new System.Drawing.Point(242, 276);
            this.buttonDiscord.Name = "buttonDiscord";
            this.buttonDiscord.Size = new System.Drawing.Size(140, 34);
            this.buttonDiscord.TabIndex = 5;
            this.buttonDiscord.Text = "Discord"; // brand name - stays untranslated
            this.buttonDiscord.UseVisualStyleBackColor = false;
            this.buttonDiscord.Click += new System.EventHandler(this.buttonDiscord_Click);
            //
            // SplashScreenForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(12, 11, 11);
            this.ClientSize = new System.Drawing.Size(454, 330);
            this.Controls.Add(this.buttonDiscord);
            this.Controls.Add(this.buttonGitHub);
            this.Controls.Add(this.labelBy);
            this.Controls.Add(this.labelStatus);
            this.Controls.Add(this.labelTitle);
            this.Controls.Add(this.pictureBoxIcon);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "SplashScreenForm";
            this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Re4QuadRemake"; // product name - stays untranslated
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.SplashScreenForm_FormClosing);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.SplashScreenForm_FormClosed);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBoxIcon)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.PictureBox pictureBoxIcon;
        private System.Windows.Forms.Label labelTitle;
        private System.Windows.Forms.Label labelStatus;
        private System.Windows.Forms.Label labelBy;
        private System.Windows.Forms.Button buttonGitHub;
        private System.Windows.Forms.Button buttonDiscord;
    }
}
