using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Conteudo usado nas Listbox/ComboBox
    /// </summary>
    public static class ListBoxProperty
    {
        // listas de objetos a serem selecionados nos list box

        public static Dictionary<ushort, UshortObjForListBox> EnemiesList;
        public static Dictionary<ushort, UshortObjForListBox> ItemsList;
        public static Dictionary<ushort, UshortObjForListBox> EtcmodelsList;

        // EnemyEnableList
        public static Dictionary<byte, ByteObjForListBox> EnemyEnableList;
        // FloatTypeList
        public static Dictionary<bool, BoolObjForListBox> FloatTypeList;
        // SpecialTypeList
        public static Dictionary<SpecialType, ByteObjForListBox> SpecialTypeList;
        // SpecialZoneCategory
        public static Dictionary<byte, ByteObjForListBox> SpecialZoneCategoryList;
        // ItemAuraType
        public static Dictionary<ushort, UshortObjForListBox> ItemAuraTypeList;
        // RefInteractionType
        public static Dictionary<byte, ByteObjForListBox> RefInteractionTypeList;
        // PromptMessage
        public static Dictionary<byte, ByteObjForListBox> PromptMessageList;
        // ActionTypeList (ESL "Action" field, 0x00-0x3F)
        public static Dictionary<byte, ByteObjForListBox> ActionTypeList;
        // SnakeIsEnableList (Snake Option "Is Enable" field, only 00/01/40/41)
        public static Dictionary<byte, ByteObjForListBox> SnakeIsEnableList;
        // LightMaskList (LIT Light Entry, byte at +0x03: which models the light affects)
        public static Dictionary<byte, ByteObjForListBox> LightMaskList;
        // LIT fog / light lists (byte lists, all 256 values so an unknown value still shows)
        /// <summary>The list entry of a value, or (for a value that is not in the list) an entry that just shows the hex value.</summary>
        public static ByteObjForListBox GetOrHex(Dictionary<byte, ByteObjForListBox> list, byte value)
        {
            ByteObjForListBox found;
            return list.TryGetValue(value, out found) ? found : new ByteObjForListBox(value, value.ToString("X2"));
        }

        public static Dictionary<byte, ByteObjForListBox> LitFogTypeList;
        public static Dictionary<byte, ByteObjForListBox> LitLightTypeList;
        public static Dictionary<byte, ByteObjForListBox> LitLightAttributeList;
        public static Dictionary<byte, ByteObjForListBox> LitParentList;
        // AEV / ITA "Active type" (byte 0x34)
        public static Dictionary<byte, ByteObjForListBox> AevActiveTypeList;
    }
}
