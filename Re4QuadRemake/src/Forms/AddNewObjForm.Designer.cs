
namespace Re4QuadExtremeEditor.src.Forms
{
    partial class AddNewObjForm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddNewObjForm));
            this.labelTypeInfo = new System.Windows.Forms.Label();
            this.comboBoxType = new System.Windows.Forms.ComboBox();
            this.numericUpDownAmount = new System.Windows.Forms.NumericUpDown();
            this.labelAmountInfo = new System.Windows.Forms.Label();
            this.buttonCancel = new PowerLib.WinForms.Controls.XButton();
            this.buttonOK = new PowerLib.WinForms.Controls.XButton();
            this.buttonCustom = new PowerLib.WinForms.Controls.XButton();
            this.propertyGridCustom = new System.Windows.Forms.PropertyGrid();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownAmount)).BeginInit();
            this.SuspendLayout();
            // 
            // labelTypeInfo
            // 
            this.labelTypeInfo.AutoSize = true;
            this.labelTypeInfo.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelTypeInfo.Location = new System.Drawing.Point(11, 7);
            this.labelTypeInfo.Name = "labelTypeInfo";
            this.labelTypeInfo.Size = new System.Drawing.Size(267, 16);
            this.labelTypeInfo.TabIndex = 0;
            this.labelTypeInfo.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelTypeInfo);
            // 
            // comboBoxType
            // 
            this.comboBoxType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBoxType.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.comboBoxType.Font = Re4QuadExtremeEditor.src.AppFonts.JetBrainsMono(9F);
            this.comboBoxType.FormattingEnabled = true;
            this.comboBoxType.Location = new System.Drawing.Point(10, 28);
            this.comboBoxType.Name = "comboBoxType";
            this.comboBoxType.Size = new System.Drawing.Size(632, 23);
            this.comboBoxType.TabIndex = 1;
            this.comboBoxType.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.comboBoxType_DrawItem);
            // 
            // numericUpDownAmount
            // 
            this.numericUpDownAmount.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.numericUpDownAmount.Location = new System.Drawing.Point(10, 57);
            this.numericUpDownAmount.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numericUpDownAmount.Name = "numericUpDownAmount";
            this.numericUpDownAmount.Size = new System.Drawing.Size(61, 21);
            this.numericUpDownAmount.TabIndex = 2;
            this.numericUpDownAmount.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            // 
            // labelAmountInfo
            // 
            this.labelAmountInfo.AutoSize = true;
            this.labelAmountInfo.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.labelAmountInfo.Location = new System.Drawing.Point(77, 60);
            this.labelAmountInfo.Name = "labelAmountInfo";
            this.labelAmountInfo.Size = new System.Drawing.Size(164, 16);
            this.labelAmountInfo.TabIndex = 3;
            this.labelAmountInfo.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.labelAmountInfo);
            // 
            // buttonCancel
            // 
            this.buttonCancel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonCancel.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonCancel.Location = new System.Drawing.Point(552, 57);
            this.buttonCancel.Name = "buttonCancel";
            this.buttonCancel.Size = new System.Drawing.Size(90, 23);
            this.buttonCancel.TabIndex = 6;
            this.buttonCancel.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.buttonCancel);
            this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
            // 
            // buttonOK
            // 
            this.buttonOK.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonOK.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonOK.Location = new System.Drawing.Point(460, 57);
            this.buttonOK.Name = "buttonOK";
            this.buttonOK.Size = new System.Drawing.Size(90, 23);
            this.buttonOK.TabIndex = 5;
            this.buttonOK.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.Designer_AddNewObjForm_buttonOK);
            this.buttonOK.Click += new System.EventHandler(this.buttonOK_Click);
            // 
            // buttonCustom
            // 
            this.buttonCustom.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.buttonCustom.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.buttonCustom.Location = new System.Drawing.Point(364, 57);
            this.buttonCustom.Name = "buttonCustom";
            this.buttonCustom.Size = new System.Drawing.Size(90, 23);
            this.buttonCustom.TabIndex = 7;
            this.buttonCustom.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.buttonCustom);
            this.buttonCustom.Click += new System.EventHandler(this.buttonCustom_Click);
            // 
            // propertyGridCustom
            // 
            this.propertyGridCustom.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.propertyGridCustom.Font = Re4QuadExtremeEditor.src.AppFonts.JetBrainsMono(8.25F);
            this.propertyGridCustom.PropertySort = System.Windows.Forms.PropertySort.Categorized;
            this.propertyGridCustom.PropertySortChanged += new System.EventHandler(this.propertyGridCustom_PropertySortChanged);
            this.propertyGridCustom.Location = new System.Drawing.Point(10, 90);
            this.propertyGridCustom.Name = "propertyGridCustom";
            this.propertyGridCustom.Size = new System.Drawing.Size(632, 260);
            this.propertyGridCustom.TabIndex = 9;
            this.propertyGridCustom.Visible = false;
            // 
            // AddNewObjForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(654, 89);
            this.MinimumSize = new System.Drawing.Size(670, 128);
            this.Controls.Add(this.propertyGridCustom);
            this.Controls.Add(this.buttonCustom);
            this.Controls.Add(this.buttonOK);
            this.Controls.Add(this.buttonCancel);
            this.Controls.Add(this.labelAmountInfo);
            this.Controls.Add(this.numericUpDownAmount);
            this.Controls.Add(this.comboBoxType);
            this.Controls.Add(this.labelTypeInfo);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Font = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Name = "AddNewObjForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.AddNewObjForm);
            this.TopMost = true;
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.AddNewObjForm_KeyDown);
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDownAmount)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label labelTypeInfo;
        private System.Windows.Forms.ComboBox comboBoxType;
        private System.Windows.Forms.NumericUpDown numericUpDownAmount;
        private System.Windows.Forms.Label labelAmountInfo;
        private PowerLib.WinForms.Controls.XButton buttonCancel;
        private PowerLib.WinForms.Controls.XButton buttonOK;
        private PowerLib.WinForms.Controls.XButton buttonCustom;
        private System.Windows.Forms.PropertyGrid propertyGridCustom;
    }
}