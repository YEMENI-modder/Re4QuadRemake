using System.Collections.Generic;
using System.Linq;
using SimpleEndianBinaryIO;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>Which effect groups an EAR area turns on, and the other way round. The link is in Table 2 of the EFF: line N belongs to group N of Table 8 (Effect 1).</summary>
    internal static class EarLinks
    {
        public const ushort Everywhere = 0xFFFF;

        public static string GroupsOf(byte area)
        {
            if (DataBase.FileEFF == null) return Lang.GetAttributeText(aLang.EAR_Linked_NoEff);
            var table = DataBase.FileEFF._Table2;
            List<ushort> groups = table.TableLines.Where(l => l.Value.Line != null && l.Value.Line.Length >= 4 && EndianBitConverter.ToUInt16(l.Value.Line, 2, table.Endian) == area)
                .Select(l => l.Value.OrderID).OrderBy(o => o).ToList();
            return groups.Count == 0 ? Lang.GetAttributeText(aLang.EAR_Linked_None) : "Effect 1: " + string.Join(", ", groups.Select(g => "Group " + g));
        }

        public static string AreasOf(ushort link)
        {
            if (link == Everywhere) return Lang.GetAttributeText(aLang.EAR_Linked_Everywhere);
            if (DataBase.FileEAR == null) return Lang.GetAttributeText(aLang.EAR_Linked_NoEar);
            List<ushort> areas = DataBase.FileEAR.Lines.Where(l => l.Value.Length > 2 && l.Value[2] == link).Select(l => l.Key).OrderBy(k => k).ToList();
            return areas.Count == 0 ? Lang.GetAttributeText(aLang.EAR_Linked_None) : "EAR: " + string.Join(", ", areas);
        }
    }
}
