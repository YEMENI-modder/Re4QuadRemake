using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter
{
    /// <summary>
    /// The AEV that makes an ITA entry appear: both hold the same "XX EA" (ITA QO at 0x58, AEV TQ at 0x98).
    /// The value is XX, 0 = none, and NewLink + the line of a Type 06 event that has no ID yet (it gets a free one).
    /// </summary>
    public class SnakeAevConverter : TypeConverter
    {
        public const int NewLink = 0x100;
        public const byte Mark = 0xEA;

        private static IEnumerable<KeyValuePair<ushort, byte[]>> Events()
        {
            return DataBase.FileAEV == null ? new KeyValuePair<ushort, byte[]>[0] : DataBase.FileAEV.Lines.Where(l => l.Value.Length == 156).OrderBy(l => l.Value[0x36]).ToArray();
        }

        private static string Name(ushort line) { return DataBase.FileAEV.DisplayMethods.GetNodeText(line); }

        /// <summary>The first ID that no event and no item uses.</summary>
        public static byte FreeId()
        {
            var used = new HashSet<byte>(Events().Where(l => l.Value[0x99] == Mark).Select(l => l.Value[0x98]));
            if (DataBase.FileITA != null) used.UnionWith(DataBase.FileITA.Lines.Values.Where(l => l[0x59] == Mark).Select(l => l[0x58]));
            return (byte)Enumerable.Range(1, 254).FirstOrDefault(id => !used.Contains((byte)id));
        }

        private static string Describe(int value)
        {
            if (value == 0) return "00 - " + Lang.T("None");
            if (value >= NewLink) return Lang.T("New link") + ": " + Name((ushort)(value - NewLink));
            string[] names = Events().Where(l => l.Value[0x99] == Mark && l.Value[0x98] == value).Select(l => Name(l.Key)).ToArray();
            return value.ToString("X2") + " - " + (names.Length == 0 ? Lang.T("(no AEV with this ID)") : string.Join(" + ", names));
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            var values = new List<int> { 0 };
            values.AddRange(Events().Where(l => l.Value[0x99] == Mark && l.Value[0x98] != 0).Select(l => (int)l.Value[0x98]).Distinct());
            values.AddRange(Events().Where(l => l.Value[0x35] == 0x06 && l.Value[0x98] == 0 && l.Value[0x99] == 0).Select(l => NewLink + l.Key));
            return new StandardValuesCollection(values);
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) { return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType); }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            return destinationType == typeof(string) && value is int ? Describe((int)value) : base.ConvertTo(context, culture, value, destinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string text = value as string;
            if (text == null) return base.ConvertFrom(context, culture, value);
            text = text.Trim();
            foreach (int choice in GetStandardValues(context)) if (Describe(choice) == text) return choice;
            // a typed ID: 14, 0x14 or 14EA
            string head = text.Split(' ')[0].ToUpperInvariant();
            if (head.StartsWith("0X")) head = head.Substring(2);
            if (head.Length == 4 && head.EndsWith("EA")) head = head.Substring(0, 2);
            byte id;
            if (head.Length <= 2 && byte.TryParse(head, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out id)) return (int)id;
            throw new FormatException(Lang.T("Type the ID as two hex digits, like 14."));
        }
    }
}
