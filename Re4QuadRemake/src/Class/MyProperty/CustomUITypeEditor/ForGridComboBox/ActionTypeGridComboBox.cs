using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>
    /// Dropdown for the ESL "Action" field (ESL_HX03), listing all 0x00-0x3F documented
    /// action behaviors from ListBoxProperty.ActionTypeList. Same pattern as
    /// SpecialTypeGridComboBox.
    /// </summary>
    class ActionTypeGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context)
        {
            DataList = ListBoxProperty.ActionTypeList.Values.ToArray();
        }

        protected override object GetDataObjectSelected(ITypeDescriptorContext context)
        {
            return SelectedDataObject;
        }

        protected override void onStart()
        {
        }

    }
}
