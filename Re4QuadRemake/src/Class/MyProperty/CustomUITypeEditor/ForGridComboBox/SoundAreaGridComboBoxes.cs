using System.Collections.Generic;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    // Lists for the ESE / FSE / SAR / EAR fields. The names come from the language file, so they are built when they are needed.

    public abstract class LangByteGridComboBox : SldByteGridComboBox
    {
        /// <summary>One text per value, starting at 0.</summary>
        protected static Dictionary<byte, ByteObjForListBox> MakeLang(params aLang[] items)
        {
            string[] texts = new string[items.Length];
            for (int i = 0; i < items.Length; i++) texts[i] = Lang.GetAttributeText(items[i]);
            return Make(texts);
        }
    }

    public class AreaOnOffGridComboBox : LangByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items { get { return MakeLang(aLang.Area_Off, aLang.Area_On); } }
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class EseBankGridComboBox : LangByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items { get { return MakeLang(aLang.ESE_Bank_Core, aLang.ESE_Bank_Player, aLang.ESE_Bank_Weapon, aLang.ESE_Bank_Bgm1, aLang.ESE_Bank_Bgm2, aLang.ESE_Bank_Foot, aLang.ESE_Bank_Room, aLang.ESE_Bank_Door, aLang.ESE_Bank_Enemy); } }
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class FseTypeGridComboBox : LangByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items { get { return MakeLang(aLang.FSE_Type_Floor, aLang.FSE_Type_Mute, aLang.FSE_Type_Music, aLang.FSE_Type_Indoor); } }
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class FseFootEffectGridComboBox : LangByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items { get { return MakeLang(aLang.FSE_Effect_None, aLang.FSE_Effect_1, aLang.FSE_Effect_2, aLang.FSE_Effect_3, aLang.FSE_Effect_4); } }
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class FseStreamGridComboBox : LangByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items { get { return MakeLang(aLang.FSE_Stream_Stop, aLang.FSE_Stream_Play); } }
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }
}
