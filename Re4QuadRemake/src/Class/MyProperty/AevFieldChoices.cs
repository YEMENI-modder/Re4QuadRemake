using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    internal static class AevFieldChoices
    {
        private static readonly string[] SoundSources = { "0000 - Room / Map", "0100 - Core", "0200 - Native BGM stream" };
        private static readonly string[] ReservedSoundSources = SoundSources.Concat(new[] { "0300 - Reserved (silent)", "0400 - Reserved (silent)" }).ToArray();
        private static readonly string[] Replay = { "0000 - Prevent overlap", "0100 - Restart sound", "0200 - Allow overlap" };
        private static readonly string[] Chain = { "00000000 - Stop / no chain", "FB000000 - Forward", "FA000000 - Backward", "FF000000 - Continue" };

        private static readonly Dictionary<string, string[]> Choices = new Dictionary<string, string[]>
        {
            ["02Sfd.HK"] = new[] { "0000 - One-time saved action", "0100 - Repeatable" },
            ["02Sfd.TM"] = new[] { "41534644 - ASFD" },
            ["07.RJ"] = new[] { "0000 - Manual inventory", "0100 - Automatic inventory", "0200 - Direct unlock", "0300 - Keyless unlock" },
            ["07.RK"] = new[] { "0000 - Consume one item", "0100 - Keep required item" },
            ["07.RL"] = Replay, ["07.RP"] = ReservedSoundSources,
            ["09Cam1.HM"] = new[] { "0000 - Default (90 ticks)", "FFFF - Follow camera timeline" },
            ["09Cam1.HN"] = Replay,
            ["09Cam1.HR"] = new[] { "0000 - One Time", "0100 - Repeated Prompt" },
            ["09Cam1.RP"] = ReservedSoundSources, ["09Cam1.TL"] = Chain,
            ["09Cam1.TM"] = new[] { "43414D31 - CAM1" },
            ["09Cam1.TN"] = new[] { "00000000 - At camera start", "01000000 - After camera finishes" },
            ["0F.HM"] = new[] { "0000 - Complete motion duration" },
            ["0F.HR"] = Replay,
            ["0F.RH"] = new[] { "0000 - One-time saved action", "0100 - Repeatable" },
            ["0F.RK"] = new[] { "0000 - Immediate", "FFFF - Sequence endpoint" },
            ["0F.RL"] = new[] { "0000 - Fixed start", "0100 - Relative / one-way graph", "0200 - Open", "0300 - Close" },
            ["0F.RM"] = new[] { "FFFF - No Open link" },
            ["0F.RN"] = new[] { "0000 - Leave loot accessible", "0100 - Hide loot when closed" },
            ["0F.RP"] = SoundSources,
            ["0F.RQ"] = new[] { "0000 - Ordinary motion", "0100 - Start / Restart", "0200 - Stop / Freeze", "0300 - Start / Resume", "0400 - Pause / Freeze" },
            ["0F.TL"] = Chain, ["0F.TM"] = new[] { "414E4D36 - ANM6" },
            ["0C.HK"] = new[] { "0000 - Open (no event)" },
            ["0C.HL"] = new[] { "0000 - Open", "0100 - Set", "0200 - Clear" },
            ["0C.TM"] = new[] { "57494D31 - WIM1" },
            ["0CMer1.TM"] = new[] { "4D455231 - MER1 (legacy)" },
            ["0DEts.HH"] = new[] { "0100 - Show", "0200 - Hide", "0300 - Toggle", "0400 - Spawn", "0500 - Check / Display MDT entry" },
            ["0DEts.HL"] = new[] { "0000 - Leave unchanged", "0100 - Initially hidden", "0200 - Initially shown", "0300 - Defer construction" },
            ["0DEts.HM"] = new[] { "0000 - Ordinary", "0100 - Deferred creation (Spawn only)" },
            ["0DEts.HN"] = new[] { "0000 - Once per room setup", "0100 - Repeatable" },
            ["0DEts.HR"] = new[] { "0000 - Current room setup" },
            ["0DEts.RH"] = new[] { "0100 - Version 1" },
            ["0DEts.RJ"] = new[] { "0300 - ETM 03", "0D00 - ETM 0D", "1100 - ETM 11 (barrel family)", "FFFF - Accept native ETS type" },
            ["0DEts.RL"] = new[] { "0000 - Room MDT", "0100 - Core MDT" },
            ["0DEts.TM"] = new[] { "45545331 - ETS1" },
            ["0DLock3.HH"] = new[] { "0000 - Padlock", "0100 - Chain (native weapon breaks)", "0101 - Chain (weapon HP)" },
            ["0DLock3.HR"] = new[] { "0000 - Auto at room entry", "0100 - Triggered creation" },
            ["0DLock3.RH"] = new[] { "0100 - Attach" },
            ["0DLock3.RM"] = new[] { "0000 - Native scale (1.0x)" },
            ["0DLock3.RN"] = new[] { "0000 - Native starting HP" },
            ["0DLock3.RP"] = new[] { "0000 - Cosmetic kick", "0100 - Kick wear (stops at 1 HP)" },
            ["0DLock3.TL"] = new[] { "00000000 - None / end", "FB000000 - Guide chain leader", "FF000000 - Continue" },
            ["0DLock3.TM"] = new[] { "4C4F4B33 - LOK3" },
        };

        public static Func<string[]> ForField(string layout, string field, string name, bool chain)
        {
            if (layout == "04" && field == "HH") return () => new[]
            {
                "0000 - Legacy ESL Group (1B, BE 00/40)",
                "4553 - Marked ESL Group (0A, BE 20/60)"
            };
            if (layout == "0DEts" && field == "HK") return () => EtsEntries(false);
            if (layout == "0DLock3")
            {
                if (field == "HK") return () => EtsEntries(!chain);
                if (field == "HM") return () => chain ? new[] { "0000 - Inherit shared HP" } : new[] { "0000 - Right", "0100 - Left" };
                if (field == "HN") return () => chain ? new[] { "0000 - Inherit shared HP" } : new[] { "0000 - Weak", "0100 - Robust" };
                if (field == "RQ") return () => new[] { chain ? "0000 - Inherit shared HP" : "0000 - Reserved" };
            }
            if (layout == "0F" && field == "RJ") return AnimationIds;
            if (layout == "0DLock3" && field == "RP" && chain) return () => new[] { "0000 - Reserved" };
            if (layout == "0C" && field == "HH")
                return () => MerchantFile.Read().Select(m => Raw(m.Id) + " - Merchant " + m.Id).ToArray();
            if (Choices.TryGetValue(layout + "." + field, out string[] values)) return () => values;
            if ((layout == "07" && (field == "HK" || field == "HL")) || ((layout == "09Cam1" || layout == "0F") && field == "HH"))
                return () => new[] { "FFFF - Disabled" }.Concat(DataBase.FileMDT == null ? new[] { "0000 - Entry 0" } : Messages()).ToArray();
            if (layout == "0DEts" && field == "RK") return Messages;
            if ((layout == "07" && (field == "HR" || field == "RH")) || ((layout == "09Cam1" || layout == "0F") && field == "HL"))
                return CamChoices.Raw;
            if ((layout == "07" && "HK HL HM HN HR RH".Split(' ').Contains(field))
                || ((layout == "09Cam1" || layout == "0F") && "HH HK HL".Split(' ').Contains(field))
                || (layout == "0F" && field == "HN"))
                return () => new[] { "FFFF - Disabled", "0000 - Entry 0" };
            if ((layout == "09Cam1" || layout == "0F") && field == "TH")
                return () => new[] { "00000000 - No completion master" };
            if ((layout == "07" || layout == "09Cam1" || layout == "0F" || layout == "0DEts" ||
                layout == "0C" || layout == "0DLock3") && (name.StartsWith("Reserved") || name.StartsWith("Runtime State")))
                return () => new[] { field[0] == 'T' ? "00000000" : "0000" };
            return null;
        }

        public static bool Split(string layout, string field, bool chain)
        {
            switch (layout)
            {
                case "02Sfd": return field == "HH";
                case "07": return "HH HK HL HM HN HR RH".Split(' ').Contains(field);
                case "09Cam1": return "HH HK HL HM TH".Split(' ').Contains(field);
                case "0F": return "HH HK HL HM HN RJ RK RM TG TH".Split(' ').Contains(field);
                case "0C": return field == "HH" || field == "HK";
                case "0DEts": return field == "HK" || field == "RK";
                case "0DLock3": return "HK HL RJ RK RL RM RN".Split(' ').Contains(field) ||
                    (chain && "HM HN RQ".Split(' ').Contains(field));
                default: return false;
            }
        }

        /// <summary>The messages of the open MDT.</summary>
        internal static string[] Messages()
        {
            var file = DataBase.FileMDT;
            return file == null ? new string[0] : Enumerable.Range(0, file.Count).Select(i => Raw((ushort)i) + " - " + file.Label(i)).ToArray();
        }

        private static string[] AnimationIds()
        {
            var values = new List<string> { "0000 - Separate playback command" };
            if (DataBase.FileANM != null)
                foreach (var record in DataBase.FileANM.Lines.Values)
                {
                    ushort id = File_ANM_Group.U16(record, File_ANM_Group.ID);
                    if (id > 0) values.Add(Raw(id) + " - " + File_ANM_Group.Label(record));
                }
            return values.ToArray();
        }

        private static string[] EtsEntries(bool allowArea)
        {
            var entries = new List<string>();
            if (allowArea) entries.Add("FFFF - Find padlock door in zone");
            var group = DataBase.NodeETS;
            if (group?.PropertyMethods?.ReturnRe4Version() == Enums.Re4Version.UHD)
            {
                foreach (Object3D node in group.Nodes.OfType<Object3D>())
                {
                    ushort id = group.PropertyMethods.ReturnETS_ID(node.ObjLineRef);
                    if (id <= 63) entries.Add(Raw(id) + " - ETS " + id.ToString("X2") + " " + node.AltText);
                }
            }
            return entries.ToArray();
        }

        private static string Raw(ushort value) => BitConverter.ToString(BitConverter.GetBytes(value)).Replace("-", "");
    }

    internal sealed class AevTriggerTypeConverter : ByteArrayTypeConverter
    {
        private static readonly Dictionary<byte, string> Names = new Dictionary<byte, string>
        {
            [0x81] = "Auto trigger on touch",
            [0x89] = "One-time trigger with prompt",
            [0x09] = "Repeated trigger with prompt",
            [0x08] = "Prompt with message (default)"
        };

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => true;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => false;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) => new StandardValuesCollection(Names.Keys.ToArray());
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is byte trigger)
                return trigger.ToString("X2") + (Names.TryGetValue(trigger, out string name) ? " - " + Lang.T(name) : "");
            return base.ConvertTo(context, culture, value, destinationType);
        }
        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string text)
            {
                string hex = text.Trim().Split(' ')[0];
                if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hex = hex.Substring(2);
                return byte.Parse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            }
            return base.ConvertFrom(context, culture, value);
        }
    }

    internal sealed class AevFieldConverter : ByteArrayTypeConverter
    {
        private readonly Func<string[]> choices;
        private readonly int width;
        private readonly bool signed;
        private readonly bool showDecimal;
        public AevFieldConverter(int width, Func<string[]> choices, bool signed, bool showDecimal)
        {
            this.width = width;
            this.choices = choices;
            this.signed = signed;
            this.showDecimal = showDecimal;
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => choices != null && choices().Length != 0;

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => false;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            return new StandardValuesCollection((choices?.Invoke() ?? Array.Empty<string>())
                .Select(o => HexDecimalValue.ParseHex(o.Substring(0, width * 2), width, true)).ToArray());
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType != typeof(string) || !(value is byte[] bytes))
                return base.ConvertTo(context, culture, value, destinationType);

            string hex = HexDecimalValue.FormatHex(bytes, true);
            string label = choices?.Invoke().FirstOrDefault(o => o.StartsWith(hex + " - ", StringComparison.Ordinal));
            string display = showDecimal && Globals.BackupConfigs?.UseSplitHexDecimal != false ? hex + " (" + HexDecimalValue.FormatDecimal(bytes, signed) + ")" : hex;
            return display + (label == null ? "" : " - " + Lang.T(label.Substring(hex.Length + 3)));
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (!(value is string text)) return base.ConvertFrom(context, culture, value);
            text = text.Trim();
            int digits = width * 2;
            if (text.Length > digits && (text[digits] == ' ' || text[digits] == '(') &&
                !text.StartsWith("d:", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                text = text.Substring(0, digits);
            if (text.StartsWith("d:", StringComparison.OrdinalIgnoreCase))
                return HexDecimalValue.ParseDecimal(text.Substring(2), width, signed);
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return HexDecimalValue.ParseHex(text.Substring(2), width, false);
            if (text.Length == digits && text.All(Uri.IsHexDigit))
                return HexDecimalValue.ParseHex(text, width, true);
            return HexDecimalValue.ParseDecimal(text, width, signed);
        }
    }
}
