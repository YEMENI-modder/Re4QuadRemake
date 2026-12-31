using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    // GridComboBox lists for the LIT fog / light fields, the AEV-ITA "Active type" byte and the Snake "Is Enable" field.

    public class LitFogTypeGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = ListBoxProperty.LitFogTypeList.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }

    public class LitLightTypeGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = ListBoxProperty.LitLightTypeList.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }

    public class LitLightAttributeGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = ListBoxProperty.LitLightAttributeList.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }

    public class LitParentGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = ListBoxProperty.LitParentList.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }

    public class AevActiveTypeGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = ListBoxProperty.AevActiveTypeList.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }

    public class SnakeIsEnableGridComboBox : GridComboBox
    {
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = ListBoxProperty.SnakeIsEnableList.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }

    /// <summary>
    /// LIT Parent ID (ushort at +0x20) when Parent is 03: the ETS objects of the open ETS file, so the light can be tied to one quickly.
    /// The list changes with the open file, so it is rebuilt every time.
    /// </summary>
    public class LitParentIdEtsGridComboBox : GridComboBox
    {
        protected override bool RefreshDataListEveryTime { get { return true; } }

        protected override void RetrieveDataList(ITypeDescriptorContext context)
        {
            DataList = BuildEtsList();
        }

        public static UshortObjForListBox[] BuildEtsList()
        {
            var list = new List<UshortObjForListBox>();
            var ets = DataBase.FileETS;
            if (ets != null && ets.Lines != null)
            {
                foreach (ushort id in ets.Lines.Keys.OrderBy(k => k))
                {
                    string text;
                    try { text = ets.GetNodeText(id); } catch (Exception) { text = null; }
                    list.Add(new UshortObjForListBox(id, id.ToString("X4") + (string.IsNullOrEmpty(text) ? "" : ": " + text)));
                }
            }
            return list.ToArray();
        }

        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
    }
}
