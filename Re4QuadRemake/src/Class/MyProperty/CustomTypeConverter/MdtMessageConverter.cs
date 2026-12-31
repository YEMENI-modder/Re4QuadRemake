using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter
{
    /// <summary>
    /// Number of a message (byte or ushort, hex) as a list of the messages in the open MDT; other numbers can be typed.
    /// Without an MDT it is only the number, like before.
    /// </summary>
    public class MdtMessageConverter : HexNumberTypeConverter
    {
        /// <summary>False when the number belongs to the common messages of the game, not to the MDT of the room.</summary>
        private static bool UsesRoom(ITypeDescriptorContext context)
        {
            if (DataBase.FileMDT == null) return false;
            var special = context == null ? null : context.Instance as SpecialProperty;
            return special == null || !special.UsesCommonMessages;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return UsesRoom(context); }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            bool small = context != null && context.PropertyDescriptor != null && context.PropertyDescriptor.PropertyType == typeof(byte);
            var values = new List<object> { small ? (object)byte.MaxValue : ushort.MaxValue };
            int count = DataBase.FileMDT == null ? 0 : Math.Min(DataBase.FileMDT.Count, small ? 255 : 65535);
            for (int i = 0; i < count; i++) values.Add(small ? (object)(byte)i : (ushort)i);
            return new StandardValuesCollection(values);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            object number = base.ConvertTo(context, culture, value, destinationType);
            if (destinationType != typeof(string) || !(value is byte || value is ushort) || !UsesRoom(context)) return number;
            int id = Convert.ToInt32(value);
            return number + " - " + (id == (value is byte ? 0xFF : 0xFFFF) ? Lang.T("None") : DataBase.FileMDT.Label(id));
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return base.ConvertFrom(context, culture, AnmChoice.Head(value));
        }
    }
}
