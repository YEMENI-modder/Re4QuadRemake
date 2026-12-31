using System;
using System.ComponentModel;
using System.Globalization;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter
{
    /// <summary>
    /// plain float converter that accepts both "." and "," decimal separators
    /// </summary>
    public class CAM_FloatTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            if (sourceType == typeof(string)) return true;
            return base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string)
            {
                string text = ((string)value).Trim().Replace(",", ".");
                float f;
                if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out f))
                {
                    return f;
                }
                return 0f;
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is float)
            {
                return ((float)value).ToString("0.####", CultureInfo.InvariantCulture);
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>
    /// hex/dec display converter, same behavior as the AVL one (name kept for
    /// compatibility with property files ported from the NewAge fork)
    /// </summary>
    public class CAM_HexDecTypeConverter : AVL_HexDecTypeConverter
    {
    }
}
