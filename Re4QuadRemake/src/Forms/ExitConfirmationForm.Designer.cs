namespace Re4QuadExtremeEditor.src.Forms
{
    partial class ExitConfirmationForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.labelMessage = new System.Windows.Forms.Label();
            this.buttonSaveProject = new PowerLib.WinForms.Controls.XButton();
            this.buttonSaveAll = new PowerLib.WinForms.Controls.XButton();
            this.buttonQuitWithoutSaving = new PowerLib.WinForms.Controls.XButton();
            this.buttonCancel = new PowerLib.WinForms.Controls.XButton();
            this.SuspendLayout();
            //
            // labelMessage
            //
            this.labelMessage.AutoSize = false;
            this.labelMessage.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelMessage.Location = new System.Drawing.Point(12, 15);
            this.labelMessage.Name = "labelMessage";
            this.labelMessage.Size = new System.Drawing.Size(340, 40);
            this.labelMessage.TabIndex = 0;
            this.labelMessage.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.ExitConfirmationLabelMessage);
            this.labelMessage.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // buttonSaveProject
            //
            this.buttonSaveProject.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonSaveProject.Location = new System.Drawing.Point(12, 65);
            this.buttonSaveProject.Name = "buttonSaveProject";
            this.buttonSaveProject.Size = new System.Drawing.Size(340, 32);
            this.buttonSaveProject.TabIndex = 1;
            this.buttonSaveProject.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.ExitConfirmationButtonSaveProject);
            //
            // buttonSaveAll
            //
            this.buttonSaveAll.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonSaveAll.Location = new System.Drawing.Point(12, 103);
            this.buttonSaveAll.Name = "buttonSaveAll";
            this.buttonSaveAll.Size = new System.Drawing.Size(340, 32);
            this.buttonSaveAll.TabIndex = 2;
            this.buttonSaveAll.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.ExitConfirmationButtonSaveAll);
            //
            // buttonQuitWithoutSaving
            //
            this.buttonQuitWithoutSaving.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonQuitWithoutSaving.Location = new System.Drawing.Point(12, 141);
            this.buttonQuitWithoutSaving.Name = "buttonQuitWithoutSaving";
            this.buttonQuitWithoutSaving.Size = new System.Drawing.Size(340, 32);
            this.buttonQuitWithoutSaving.TabIndex = 3;
            this.buttonQuitWithoutSaving.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.ExitConfirmationButtonQuitWithoutSaving);
            //
            // buttonCancel
            //
            this.buttonCancel.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonCancel.Location = new System.Drawing.Point(12, 179);
            this.buttonCancel.Name = "buttonCancel";
            this.buttonCancel.Size = new System.Drawing.Size(340, 32);
            this.buttonCancel.TabIndex = 4;
            this.buttonCancel.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.buttonCancel);
            //
            // ExitConfirmationForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(364, 223);
            this.Controls.Add(this.buttonCancel);
            this.Controls.Add(this.buttonQuitWithoutSaving);
            this.Controls.Add(this.buttonSaveAll);
            this.Controls.Add(this.buttonSaveProject);
            this.Controls.Add(this.labelMessage);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Name = "ExitConfirmationForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.ExitConfirmationFormTitle);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label labelMessage;
        private PowerLib.WinForms.Controls.XButton buttonSaveProject;
        private PowerLib.WinForms.Controls.XButton buttonSaveAll;
        private PowerLib.WinForms.Controls.XButton buttonQuitWithoutSaving;
        private PowerLib.WinForms.Controls.XButton buttonCancel;
    }
}
