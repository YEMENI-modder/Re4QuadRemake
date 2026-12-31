using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter
{
    /// <summary>AnimationID as a list of the records in the open ANM file; other numbers can be typed.</summary>
    public class AnmIdConverter : DecNumberTypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            var ids = new List<ushort> { 0 };
            if (DataBase.FileANM != null) ids.AddRange(DataBase.FileANM.Lines.Values.Select(r => File_ANM_Group.U16(r, File_ANM_Group.ID)).OrderBy(id => id).Distinct());
            return new StandardValuesCollection(ids);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType != typeof(string) || !(value is ushort)) return base.ConvertTo(context, culture, value, destinationType);
            ushort id = (ushort)value;
            if (id == 0) return "0 - " + Lang.GetAttributeText(aLang.ANM_None);
            byte[] record = DataBase.FileANM == null ? null : DataBase.FileANM.Find(id);
            return record == null ? id.ToString() : id + " - " + File_ANM_Group.Label(record);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return base.ConvertFrom(context, culture, AnmChoice.Head(value));
        }
    }

    internal static class AnmChoice
    {
        /// <summary>"5 - ANM 5 - SMD 28": only the number in front.</summary>
        public static object Head(object value)
        {
            string text = value as string;
            int dash = text == null ? -1 : text.IndexOf(" - ", StringComparison.Ordinal);
            return dash < 0 ? value : text.Substring(0, dash);
        }
    }

    /// <summary>Work number of an SMD model: the ones of the room that is open.</summary>
    public class AnmModelConverter : DecNumberTypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            var poses = DataBase.SelectedRoom == null ? null : DataBase.SelectedRoom.SmdObjectPoses;
            return new StandardValuesCollection(poses == null ? new byte[0] : poses.Keys.Where(k => k >= 0 && k < 250).OrderBy(k => k).Select(k => (byte)k).ToArray());
        }
    }

    /// <summary>A number of the ANM file that has names. The property is a byte.</summary>
    public abstract class AnmNamesConverter : DecNumberTypeConverter
    {
        private readonly string[] names;
        protected AnmNamesConverter(params string[] names) { this.names = names; }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return true; }
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection(Enumerable.Range(0, names.Length).Select(i => (byte)i).ToArray());
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            return destinationType == typeof(string) && value is byte && (byte)value < names.Length ? names[(byte)value] : base.ConvertTo(context, culture, value, destinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string text = value as string;
            int i = text == null ? -1 : Array.FindIndex(names, n => n.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase));
            return i >= 0 ? (byte)i : base.ConvertFrom(context, culture, value);
        }
    }

    // the names the ANM tool of Player7z uses
    public class AnmTargetConverter : AnmNamesConverter { public AnmTargetConverter() : base("ROOT", "FIRST_CHILD") { } }
    public class AnmMotionConverter : AnmNamesConverter { public AnmMotionConverter() : base("MOVE", "SWING") { } }
    public class AnmLoopConverter : AnmNamesConverter { public AnmLoopConverter() : base("NONE", "RESTART", "ACCUMULATE", "PINGPONG") { } }
    public class AnmCurveConverter : AnmNamesConverter { public AnmCurveConverter() : base("LEGACY", "EXP_IN", "EXP_OUT", "EXP_IN_OUT") { } }
    public class AnmModeConverter : AnmNamesConverter { public AnmModeConverter() : base("POSITION", "TRANSFORM") { } }
    public class AnmPivotConverter : AnmNamesConverter { public AnmPivotConverter() : base("SMD", "SELF") { } }

    /// <summary>Radians, with the degrees behind them: "1.5707963 (90°)". "90°" or "90d" can be typed too.</summary>
    public class AnmAngleConverter : FloatNumberTypeConverter
    {
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            object text = base.ConvertTo(context, culture, value, destinationType);
            return text is string ? text + " (" + ((float)value * 180.0 / Math.PI).ToString("0.##", CultureInfo.InvariantCulture) + "\u00B0)" : text;
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string text = value as string;
            if (text == null) return base.ConvertFrom(context, culture, value);
            int bracket = text.IndexOf('(');
            if (bracket >= 0) text = text.Substring(0, bracket);
            text = text.Trim();
            bool degrees = text.EndsWith("\u00B0") || text.EndsWith("d", StringComparison.OrdinalIgnoreCase);
            object number = base.ConvertFrom(context, culture, text.TrimEnd('\u00B0', 'd', 'D'));
            return degrees && number is float ? (float)((float)number * Math.PI / 180.0) : number;
        }
    }
}
