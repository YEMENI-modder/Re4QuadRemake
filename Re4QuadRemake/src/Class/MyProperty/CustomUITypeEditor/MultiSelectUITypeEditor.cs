using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    public class MultiSelectUITypeEditor : UITypeEditor
    {
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            if (value is MultiSelectObjInfoToProperty info)
            {
                using (MultiSelectEditorForm editor = new MultiSelectEditorForm(info))
                {
                    editor.ShowDialog(Form.ActiveForm);
                }
            }
            return value;
        }

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
        {
            return UITypeEditorEditStyle.Modal;
        }
    }
}
