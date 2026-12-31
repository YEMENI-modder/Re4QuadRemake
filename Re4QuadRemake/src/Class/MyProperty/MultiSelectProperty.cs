using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>
    /// What the PropertyGrid shows when several objects are selected: the row that opens the multi select editor and how many
    /// objects of each list are selected. The rows depend on the selection, so they are described here (ICustomTypeDescriptor).
    /// </summary>
    public class MultiSelectProperty : GenericProperty, ICustomTypeDescriptor
    {
        private readonly PropertyDescriptorCollection rows;

        public MultiSelectProperty(List<TreeNode> selecteds, UpdateMethods updateMethods)
        {
            List<Object3D> nodes = selecteds.OfType<Object3D>().Where(n => n.Parent != null).ToList();
            List<MultiSelectGroup> groups = MultiSelectGroup.FromNodes(nodes);

            var list = new List<PropertyDescriptor>();
            if (groups.Count > 0)
            {
                string text = string.Format(Lang.GetAttributeText(aLang.MultiSelectInfoValueText), groups.Sum(g => g.Nodes.Count));
                list.Add(new Row("MultiSelectInfo", Lang.GetAttributeText(aLang.MultiSelectInfoDisplayName),
                    Lang.GetAttributeText(aLang.MultiSelectInfoDescription), new MultiSelectObjInfoToProperty(text, nodes, updateMethods),
                    new EditorAttribute(typeof(MultiSelectUITypeEditor), typeof(UITypeEditor))));
            }
            foreach (MultiSelectGroup group in groups)
            {
                list.Add(new Row("Count_" + group.Type, group.Title, "", group.Nodes.Count));
            }
            rows = new PropertyDescriptorCollection(list.ToArray(), true);
        }

        private sealed class Row : PropertyDescriptor
        {
            private readonly string displayName;
            private readonly object value;

            public Row(string name, string displayName, string description, object value, params Attribute[] extra)
                : base(name, new Attribute[]
                {
                    new CategoryAttribute(Lang.GetAttributeText(aLang.MultiSelectCategory)),
                    new DescriptionAttribute(description), BrowsableAttribute.Yes
                }.Concat(extra).ToArray())
            {
                this.displayName = displayName;
                this.value = value;
            }

            public override string DisplayName { get { return displayName; } }
            public override Type ComponentType { get { return typeof(MultiSelectProperty); } }
            public override Type PropertyType { get { return value.GetType(); } }
            // the grid is sure to show the "..." button only on a writable row; its text cannot be typed (no string converter)
            public override bool IsReadOnly { get { return !(value is MultiSelectObjInfoToProperty); } }
            public override object GetValue(object component) { return value; }
            public override void SetValue(object component, object newValue) { }
            public override bool CanResetValue(object component) { return false; }
            public override void ResetValue(object component) { }
            public override bool ShouldSerializeValue(object component) { return false; }
        }

        PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties() { return rows; }
        PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties(Attribute[] attributes) { return rows; }
        object ICustomTypeDescriptor.GetPropertyOwner(PropertyDescriptor pd) { return this; }
        AttributeCollection ICustomTypeDescriptor.GetAttributes() { return AttributeCollection.Empty; }
        string ICustomTypeDescriptor.GetClassName() { return null; }
        string ICustomTypeDescriptor.GetComponentName() { return null; }
        TypeConverter ICustomTypeDescriptor.GetConverter() { return new TypeConverter(); }
        EventDescriptor ICustomTypeDescriptor.GetDefaultEvent() { return null; }
        PropertyDescriptor ICustomTypeDescriptor.GetDefaultProperty() { return null; }
        object ICustomTypeDescriptor.GetEditor(Type editorBaseType) { return null; }
        EventDescriptorCollection ICustomTypeDescriptor.GetEvents() { return EventDescriptorCollection.Empty; }
        EventDescriptorCollection ICustomTypeDescriptor.GetEvents(Attribute[] attributes) { return EventDescriptorCollection.Empty; }
    }
}
