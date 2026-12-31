using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>
    /// GridComboBox for a property that stays a plain byte (no companion "_ListBox" property): the dropdown offers the
    /// entries of a list built from the files that are loaded right now ("XX: AltText"), and the value stored in the
    /// property is the raw byte. A value that is not in the list is still shown and can still be typed as hex.
    /// The list is rebuilt on every call because AEV / ESL / ETS entries change while the user edits.
    /// </summary>
    public abstract class RawByteGridComboBox : GridComboBox
    {
        private readonly HexNumberTypeConverter hex = new HexNumberTypeConverter();

        protected abstract List<ByteObjForListBox> BuildList(ITypeDescriptorContext context);

        protected override void RetrieveDataList(ITypeDescriptorContext context)
        {
            DataList = BuildList(context);
        }

        protected override object GetDataObjectSelected(ITypeDescriptorContext context)
        {
            ByteObjForListBox selected = SelectedDataObject as ByteObjForListBox;
            return selected != null ? (object)selected.ID : null;
        }

        protected override void onStart()
        {
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            // the property is a byte, so the dropdown values are bytes too (their text comes from ConvertTo)
            return new StandardValuesCollection(BuildList(context).Select(x => (object)x.ID).ToArray());
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string text = value as string;
            if (text != null)
            {
                foreach (ByteObjForListBox entry in BuildList(context))
                {
                    if (entry.ToString() == text)
                    {
                        return entry.ID;
                    }
                }
                return hex.ConvertFrom(context, culture, value);   // typed value (hex), same as before
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is byte)
            {
                byte id = (byte)value;
                foreach (ByteObjForListBox entry in BuildList(context))
                {
                    if (entry.ID == id)
                    {
                        return entry.ToString();
                    }
                }
                return hex.ConvertTo(context, culture, value, destinationType);
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }

        protected static List<ByteObjForListBox> FromGroup(TreeNodeGroup group)
        {
            List<ByteObjForListBox> list = new List<ByteObjForListBox>();
            if (group == null) return list;
            foreach (Object3D item in group.Nodes)
            {
                byte lineId = (byte)item.ObjLineRef;
                list.Add(new ByteObjForListBox(lineId, lineId.ToString("D2") + ": " + item.AltText));
            }
            return list;
        }
    }

    /// <summary>What an ANM record can carry along, by the Index field of the event (not by its place in the file).</summary>
    public class AnmAevIndexGridComboBox : RawByteGridComboBox
    {
        protected override List<ByteObjForListBox> BuildList(ITypeDescriptorContext context) { return FromIndex(DataBase.NodeAEV); }

        protected static List<ByteObjForListBox> FromIndex(SpecialNodeGroup group)
        {
            var list = new List<ByteObjForListBox>();
            if (group == null || group.PropertyMethods == null) return list;
            foreach (Object3D item in group.Nodes)
            {
                // the node text begins with the index: "[0F] ..."
                byte index = group.PropertyMethods.ReturnSpecialIndex(item.ObjLineRef);
                if (list.All(x => x.ID != index)) list.Add(new ByteObjForListBox(index, item.AltText));
            }
            return list;
        }
    }

    public class AnmItaIndexGridComboBox : AnmAevIndexGridComboBox
    {
        protected override List<ByteObjForListBox> BuildList(ITypeDescriptorContext context) { return FromIndex(DataBase.NodeITA); }
    }

    /// <summary>AEV number of AVL / OSD: the AEV events that are loaded (it only ever refers to an AEV).</summary>
    public class AevNumberGridComboBox : RawByteGridComboBox
    {
        protected override List<ByteObjForListBox> BuildList(ITypeDescriptorContext context)
        {
            return FromGroup(DataBase.NodeAEV);
        }
    }

    /// <summary>RefInteractionIndex: the ESL or ETS entries that are loaded, according to the RefInteractionType of the object.</summary>
    public class RefInteractionIndexGridComboBox : RawByteGridComboBox
    {
        protected override List<ByteObjForListBox> BuildList(ITypeDescriptorContext context)
        {
            SpecialProperty special = context != null ? context.Instance as SpecialProperty : null;
            if (special == null) return new List<ByteObjForListBox>();

            switch ((RefInteractionType)special.RefInteractionType)
            {
                case RefInteractionType.Enemy:
                case RefInteractionType.TakeIdFromESL:
                    return FromGroup(DataBase.NodeESL);
                case RefInteractionType.EtcModel:
                    return FromGroup(DataBase.NodeETS);
                default:
                    // RefInteractionType.Disable (0) or AnotherValue (0xFF): nothing to reference
                    return new List<ByteObjForListBox>();
            }
        }
    }
}
