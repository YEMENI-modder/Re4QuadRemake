using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using DataBase = Re4QuadExtremeEditor.src.DataBase;
using Globals = Re4QuadExtremeEditor.src.Globals;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter
{
    /// <summary>
    /// camera type dropdown: values 0-8 with game behavior names;
    /// manual entry accepted: "0x.." = hex, bare digits = decimal,
    /// values above 255 are clamped (no silent byte wrap-around)
    /// </summary>
    public class CAM_TypeDropdownConverter : AVL_HexDecTypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            // real values, not texts: the .NET property grid stores the chosen item as it is
            return new StandardValuesCollection(Enumerable.Range(0, File_CAM_Group.CamTypeNames.Length).Select(i => (byte)i).ToArray());
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            object parsed = CAM_ManualByteParser.Parse(value);
            if (parsed != null)
            {
                return parsed;
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value != null && IsNumeric(value.GetType()))
            {
                ulong v = ToUlong(value);
                string name = v < (ulong)File_CAM_Group.CamTypeNames.Length ? File_CAM_Group.CamTypeNames[v] : null;
                return FormatValue(v, value.GetType(), name);
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>Base of the small lists of Player7z's camera options; other numbers can be typed and are kept.</summary>
    public abstract class P7zCamValueConverter : AVL_HexDecTypeConverter
    {
        protected abstract SortedDictionary<byte, aLang> Values { get; }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            // real values, not texts: the .NET property grid stores the chosen item as it is
            return new StandardValuesCollection(Values.Keys.ToArray());
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return CAM_ManualByteParser.Parse(value) ?? base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is byte)
            {
                aLang name;
                if (!Values.TryGetValue((byte)value, out name)) name = aLang.P7zCam_Value_Unknown;
                return FormatValue((byte)value, typeof(byte), Lang.GetAttributeText(name));
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    public class P7zCamShowConverter : P7zCamValueConverter
    {
        private static readonly SortedDictionary<byte, aLang> values = new SortedDictionary<byte, aLang>
        { { 0, aLang.P7zCam_Value_Default }, { 1, aLang.P7zCam_Value_Visible }, { 2, aLang.P7zCam_Value_Hidden }, { 3, aLang.P7zCam_Value_Frozen } };
        protected override SortedDictionary<byte, aLang> Values { get { return values; } }
    }

    /// <summary>What the game does with a line of the SMD.</summary>
    public class SMD_TypeConverter : P7zCamValueConverter
    {
        private static readonly SortedDictionary<byte, aLang> values = new SortedDictionary<byte, aLang>
        { { 0x08, aLang.SMD_Type_08 }, { 0x09, aLang.SMD_Type_09 }, { 0x0C, aLang.SMD_Type_0C }, { 0x0D, aLang.SMD_Type_0D }, { 0x10, aLang.SMD_Type_10 } };
        protected override SortedDictionary<byte, aLang> Values { get { return values; } }
    }

    public class P7zCamEffectsConverter : AVL_HexDecTypeConverter
    {
        private static readonly string[] Names = { "Native visibility and playback", "Visible (native playback)",
            "Hidden (native playback)", "Visible and Frozen", "Visible and Playing (AEV-EFF-EAR)", "Hidden and Playing (AEV-EFF-EAR)", "Hidden and Frozen (AEV-EFF-EAR)" };
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => true;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
            => new StandardValuesCollection(Enumerable.Range(0, Names.Length).Select(i => (byte)i).ToArray());
        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
            => CAM_ManualByteParser.Parse(value) ?? base.ConvertFrom(context, culture, value);
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
            => destinationType == typeof(string) && value is byte b
                ? FormatValue(b, typeof(byte), b < Names.Length ? Lang.T(Names[b]) : null)
                : base.ConvertTo(context, culture, value, destinationType);
    }

    public class P7zCamAttachedLightsConverter : P7zCamValueConverter
    {
        private static readonly SortedDictionary<byte, aLang> values = new SortedDictionary<byte, aLang>
        { { 0, aLang.P7zCam_Value_Default }, { 1, aLang.P7zCam_Value_KeepAttachedLights } };
        protected override SortedDictionary<byte, aLang> Values { get { return values; } }
    }

    public class P7zCamRunConverter : P7zCamValueConverter
    {
        private static readonly SortedDictionary<byte, aLang> values = new SortedDictionary<byte, aLang>
        { { 0, aLang.P7zCam_Value_Default }, { 1, aLang.P7zCam_Value_On }, { 2, aLang.P7zCam_Value_Off } };
        protected override SortedDictionary<byte, aLang> Values { get { return values; } }
    }

    public class P7zCamCharacterConverter : P7zCamValueConverter
    {
        private static readonly SortedDictionary<byte, aLang> values = new SortedDictionary<byte, aLang>
        { { 0, aLang.P7zCam_Value_Default }, { 1, aLang.P7zCam_Value_Playback }, { 2, aLang.P7zCam_Value_Off }, { 4, aLang.P7zCam_Value_Movement } };
        protected override SortedDictionary<byte, aLang> Values { get { return values; } }
    }

    /// <summary>Upgrade level of a weapon preset: the list ends with the Exclusive, one above the normal maximum.</summary>
    public class P7zWeaponLevelConverter : AVL_HexDecTypeConverter
    {
        private readonly byte max;
        public P7zWeaponLevelConverter() : this(6) { }
        public P7zWeaponLevelConverter(byte max) { this.max = max; }

        private string Text(byte level)
        {
            string name = level == 0 ? Lang.GetAttributeText(aLang.P7zWeapon_Value_Native) : level > max ? Lang.GetAttributeText(aLang.P7zWeapon_Value_Exclusive)
                : level == max ? Lang.GetAttributeText(aLang.P7zWeapon_Value_Max) : null;
            return name == null ? level.ToString() : level + " - " + name;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(Enumerable.Range(0, max + 2).Select(i => (byte)i).ToArray());
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            int number;
            return P7zWeaponAmmoConverter.TryNumber(value, byte.MaxValue, out number) ? (byte)number : base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            return destinationType == typeof(string) && value is byte ? Text((byte)value) : base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>Item Amount of a weapon preset, always decimal: 0 = full, 1..8191 = rounds, 8192 and more = empty.</summary>
    public class P7zWeaponAmmoConverter : AVL_HexDecTypeConverter
    {
        /// <summary>The decimal number a text begins with ("6 - Maximum").</summary>
        internal static bool TryNumber(object value, int limit, out int number)
        {
            number = 0;
            string s = value as string;
            if (s == null) return false;
            s = s.Trim();
            int end = 0;
            while (end < s.Length && s[end] >= '0' && s[end] <= '9') end++;
            return end > 0 && (end == s.Length || s[end] == ' ') && int.TryParse(s.Substring(0, end), out number) && number <= limit;
        }

        private static string Text(ushort amount)
        {
            return amount + " - " + Lang.GetAttributeText(amount == 0 ? aLang.P7zWeapon_Value_Full : amount >= Player7zHelp.EmptyWeaponAmount ? aLang.P7zWeapon_Value_Empty : aLang.P7zWeapon_Value_Rounds);
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(new ushort[] { 0, Player7zHelp.EmptyWeaponAmount });
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            int number;
            return TryNumber(value, ushort.MaxValue, out number) ? (ushort)number : base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            return destinationType == typeof(string) && value is ushort ? Text((ushort)value) : base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>
    /// trigger/link type dropdown with the values observed in original files;
    /// manual entry accepted: "0x.." = hex, bare digits = decimal,
    /// values above 255 are clamped (no silent byte wrap-around)
    /// </summary>
    public class CAM_TriggerTypeDropdownConverter : AVL_HexDecTypeConverter
    {
        private static readonly ushort[] Known = new ushort[]
        {
            0x00, 0x01, 0x03, 0x04, 0x23, 0x3B, 0x41, 0x43, 0x63, 0x81, 0x83
        };

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(Known.Select(v => (byte)v).ToArray());
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            object parsed = CAM_ManualByteParser.Parse(value);
            if (parsed != null)
            {
                return parsed;
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value != null && IsNumeric(value.GetType()))
            {
                ulong v = ToUlong(value);
                string name = DescribeTrigger((byte)v);
                return FormatValue(v, value.GetType(), name);
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }

        private static readonly string[] FlagNames = { "Normal", "Battle", "Event", "Door", "Once", "Ahead", "Direct", "Keep Lights" };

        private static string DescribeTrigger(byte v)
        {
            switch (v)
            {
                case 0x00: return Lang.GetAttributeText(aLang.ZN_Trigger_Never);
                case 0x01: return Lang.GetAttributeText(aLang.ZN_Trigger_Calm);
                case 0x03: return Lang.GetAttributeText(aLang.ZN_Trigger_Walk);
                case 0x04: return Lang.GetAttributeText(aLang.ZN_Trigger_Event);
                case 0x23: return Lang.GetAttributeText(aLang.ZN_Trigger_WalkAhead);
                default: return string.Join(" + ", FlagNames.Where((n, i) => (v & 1 << i) != 0).Select(Lang.T));
            }
        }
    }

    /// <summary>Who can walk into a camera zone.</summary>
    public class CAM_CharactersConverter : P7zCamValueConverter
    {
        private static readonly SortedDictionary<byte, aLang> values = new SortedDictionary<byte, aLang>
        {
            { 0x01, aLang.ZN_Who_1 }, { 0x03, aLang.ZN_Who_3 }, { 0x04, aLang.ZN_Who_4 }, { 0x07, aLang.ZN_Who_7 }, { 0x08, aLang.ZN_Who_8 },
            { 0x10, aLang.ZN_Who_10 }, { 0x20, aLang.ZN_Who_20 }, { 0x40, aLang.ZN_Who_40 }, { 0x7F, aLang.ZN_Who_7F }
        };
        protected override SortedDictionary<byte, aLang> Values { get { return values; } }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is byte && !values.ContainsKey((byte)value))
            {
                byte v = (byte)value;
                string name = v == 0 ? Lang.GetAttributeText(aLang.ZN_Who_0)
                    : string.Join(" + ", Enumerable.Range(0, 7).Where(i => (v & 1 << i) != 0).Select(i => i == 1 ? Lang.T("Leon With Ashley") : Lang.GetAttributeText(values[(byte)(1 << i)])));
                return FormatValue(v, typeof(byte), name);
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>
    /// manual numeric entry shared by the CAM dropdown converters:
    /// <para>strips a pasted "value - name" suffix back to the raw number;</para>
    /// <para>"0x"/"#" prefix = hexadecimal; bare digits = ALWAYS decimal</para>
    /// <para>(predictable, independent of the global HEX/DEC view mode);</para>
    /// <para>returns null when the text is not plain numeric (falls back to base)</para>
    /// </summary>
    internal static class CAM_ManualByteParser
    {
        public static object Parse(object value)
        {
            if (!(value is string))
            {
                return null;
            }
            string text = ((string)value).Trim();
            int dash = text.IndexOf(" - ", StringComparison.Ordinal);
            if (dash >= 0)
            {
                text = text.Substring(0, dash).Trim();
            }
            if (text.Length == 0)
            {
                return null;
            }

            bool hex;
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                hex = true;
                text = text.Substring(2);
            }
            else if (text.StartsWith("#"))
            {
                hex = true;
                text = text.Substring(1);
            }
            else
            {
                hex = false;
            }

            if (text.Length == 0 || (hex && text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }
            foreach (char c in text)
            {
                if (!(hex ? Uri.IsHexDigit(c) : char.IsDigit(c)))
                {
                    return null;
                }
            }

            ulong v;
            try
            {
                v = Convert.ToUInt64(text, hex ? 16 : 10);
            }
            catch (Exception)
            {
                return null;
            }
            // clamp instead of the silent byte wrap-around the base does
            if (v > 255)
            {
                v = 255;
            }
            return (byte)v;
        }
    }

    /// <summary>
    /// zone-to-camera link dropdown listing the loaded cameras
    /// </summary>
    public class CAM_LinkedCameraConverter : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            var cameras = DataBase.FileCAM?.Cameras;
            return new StandardValuesCollection(cameras == null ? new int[0] : cameras.Keys.OrderBy(k => k).Select(k => (int)k).ToArray());
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            if (sourceType == typeof(string)) return true;
            return base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string)
            {
                string text = ((string)value).Trim();
                if (text.StartsWith("r") || text.StartsWith("R"))
                {
                    text = text.Substring(1);
                    int sp = text.IndexOf(' ');
                    if (sp >= 0) text = text.Substring(0, sp);
                }
                else if (text.StartsWith("No", StringComparison.OrdinalIgnoreCase))
                {
                    return -1;
                }
                int parsed;
                string hexSource = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? text.Substring(2) : text;
                if (int.TryParse(hexSource, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed))
                {
                    return parsed;
                }
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                {
                    return parsed;
                }
                return -1;
            }
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is int)
            {
                int idx = (int)value;
                if (idx < 0)
                {
                    return "None";
                }
                try
                {
                    if (DataBase.FileCAM != null && DataBase.FileCAM.Cameras != null
                        && DataBase.FileCAM.Cameras.ContainsKey((ushort)idx))
                    {
                        CamCameraRecord c = DataBase.FileCAM.Cameras[(ushort)idx];
                        string typeName = c.CamType < File_CAM_Group.CamTypeNames.Length
                            ? File_CAM_Group.CamTypeNames[c.CamType] : "?";
                        return "r" + idx.ToString("X3")
                            + " ID:" + c.CamId
                            + " Keys:" + c.Positions.Count
                            + " [" + typeName + "]";
                    }
                }
                catch (Exception)
                {
                }
                return "r" + idx.ToString("X3");
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    // CAM_FloatTypeConverter already defined in RTP_SharedTypeConverters.cs (identical implementation) - not duplicated here

    /// <summary>
    /// SMX float converter: displays 9 decimal places (e.g. 0.000000000) matching JADERLINK idxsmx format.
    /// Accepts both "." and "," decimal separators.
    /// </summary>
    public class SMX_FloatTypeConverter : TypeConverter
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
                return ((float)value).ToString("0.000000000", CultureInfo.InvariantCulture);
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
