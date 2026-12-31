using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    public class SelectColorUITypeEditor : UITypeEditor
    {
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
        {
            // DropDown style = the same native arrow button GridComboBox properties show; EditValue opens the color dialog.
            return UITypeEditorEditStyle.DropDown;
        }

        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            if (provider == null) return value;
            var editorService = (IWindowsFormsEditorService)provider.GetService(typeof(IWindowsFormsEditorService));
            if (editorService == null) return value;

            Color initialColor = Color.White;
            // The LIT color properties are byte[] (R, G, B[, extra bytes]); a plain Color is also accepted.
            byte[] sourceBytes = value as byte[];
            if (value is Color c) initialColor = c;
            else if (sourceBytes != null && sourceBytes.Length >= 3)
                initialColor = Color.FromArgb(sourceBytes[0], sourceBytes[1], sourceBytes[2]);

            using (var dlg = new ColorDialog())
            {
                dlg.Color = initialColor;
                dlg.FullOpen = true;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    if (sourceBytes != null)
                    {
                        // Return the same type the property uses (byte[]), keeping any bytes after RGB.
                        byte[] result = (byte[])sourceBytes.Clone();
                        if (result.Length < 3) result = new byte[3];
                        result[0] = dlg.Color.R;
                        result[1] = dlg.Color.G;
                        result[2] = dlg.Color.B;
                        return result;
                    }
                    return dlg.Color;
                }
            }
            return value;
        }
    }
}
