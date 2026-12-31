using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>
    /// Key ID dropdown for AVL locks - reuses the same item list already built
    /// for ITA/AEV (ListBoxProperty.ItemsList) instead of a separate AVL-only
    /// name table, so it always matches what the rest of the editor calls each item.
    /// </summary>
    public class AVLKeyIdGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context)
        {
            DataList = ListBoxProperty.ItemsList.Values.ToArray();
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
