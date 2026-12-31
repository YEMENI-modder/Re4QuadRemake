using System.Collections.Generic;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>
    /// Dropdowns for the SAT / EAT status bytes (Blue / Green / Red). The lists are the flag combinations
    /// really used by the game (from JADERLINK's RE4-SAT-EAT-TOOL analysis); any other value can be typed
    /// in the raw "Flags (Hex)" property. Flag names are RE4 technical identifiers and are not translated.
    /// </summary>
    public static class CollisionFlagLists
    {
        public static Dictionary<byte, ByteObjForListBox> Make(params object[] pairs)
        {
            var d = new Dictionary<byte, ByteObjForListBox>();
            for (int i = 0; i < pairs.Length; i += 2)
            {
                byte v = (byte)(int)pairs[i];
                d[v] = new ByteObjForListBox(v, v.ToString("X2") + ": " + Lang.T((string)pairs[i + 1]));
            }
            return d;
        }

        public static Dictionary<byte, ByteObjForListBox> SatBlue => Make(
            0x00, "nothing active", 0x04, "NO_EFF_SET", 0x08, "HIDE", 0x10, "DOWN2", 0x20, "FANCE (fence: Jump Over)",
            0x40, "ROUTE_NOHIT", 0x44, "ROUTE_NOHIT + NO_EFF_SET", 0x50, "ROUTE_NOHIT + DOWN2", 0x60, "ROUTE_NOHIT + FANCE (Jump Over)");
        public static Dictionary<byte, ByteObjForListBox> SatGreen => Make(
            0x00, "nothing active", 0x04, "ONLY_SEE_HIT (camera only)", 0x08, "CLIFF", 0x10, "UP2", 0x20, "DOWN",
            0x40, "EM_NOHIT (enemies pass)", 0x80, "SMALL_NOHIT", 0xC0, "SMALL_NOHIT + EM_NOHIT");
        public static Dictionary<byte, ByteObjForListBox> SatRed => Make(
            0x00, "nothing active (normal wall)", 0x04, "FALL_FANCE", 0x08, "JUMPOVER (climb up / ledge)", 0x10, "FALL (Jump Down)", 0x20, "UP",
            0x40, "PL_NOHIT (player passes)", 0x48, "PL_NOHIT + JUMPOVER", 0x50, "PL_NOHIT + FALL", 0x80, "SEE_NOHIT (camera passes)",
            0x88, "SEE_NOHIT + JUMPOVER (Jump Across)", 0x90, "SEE_NOHIT + FALL (Jump Down)", 0xC0, "SEE_NOHIT + PL_NOHIT", 0xC8, "SEE_NOHIT + PL_NOHIT + JUMPOVER");

        public static Dictionary<byte, ByteObjForListBox> EatBlue => Make(
            0x00, "nothing active", 0x01, "SPECIAL", 0x08, "B08", 0x15, "B10 + B04 + SPECIAL", 0x16, "B10 + B04 + B02");
        public static Dictionary<byte, ByteObjForListBox> EatGreen => Make(
            0x00, "nothing active", 0x01, "G01", 0x04, "G04", 0x10, "G10", 0x20, "G20", 0x40, "MIDDLE_NOHIT (default bullet wall)", 0x80, "EFF_BIT1 (water surface reaction)", 0xC0, "EFF_BIT1 + MIDDLE_NOHIT");
        public static Dictionary<byte, ByteObjForListBox> EatRed => Make(
            0x00, "nothing active", 0x01, "R01", 0x10, "R10", 0x20, "R20", 0x40, "SMALL_NOHIT (bullets pass, grenades don't)", 0x80, "EFF_BIT0");

        /// <summary>
        /// Ready-made face types (UHD flag order Blue/Green/Red). Sources: RE4 UHD SAT/EAT tutorial by Mr.Curious (Son of Persia tool)
        /// and the UHD sample collision OBJs. The yellow byte (shared edges) is always automatic.
        /// </summary>
        public class Preset
        {
            public string Name; public byte Blue, Green, Red;
            public Preset(string n, byte b, byte g, byte r) { Name = n; Blue = b; Green = g; Red = r; }
        }

        public static readonly Preset[] SatPresets =
        {
            new Preset("Normal wall (restrictive)", 0x00, 0x00, 0x00),
            new Preset("Jump Down", 0x00, 0x00, 0x90),
            new Preset("Jump Over (fence hop)", 0x20, 0x00, 0x00),
            new Preset("Jump Across (to another platform)", 0x00, 0x00, 0x88),
            new Preset("Climb Up (ledge)", 0x00, 0x00, 0x20),
        };

        public static readonly Preset[] EatPresets =
        {
            new Preset("Normal bullet wall", 0x00, 0x40, 0x00),
            new Preset("Water surface (bullets splash)", 0x00, 0x80, 0x00),
            new Preset("Fence (bullets pass, grenades don't)", 0x00, 0x40, 0x40),
        };

        public const byte PresetCustom = 255;

        public static Dictionary<byte, ByteObjForListBox> PresetList(bool eat)
        {
            var d = new Dictionary<byte, ByteObjForListBox>();
            Preset[] p = eat ? EatPresets : SatPresets;
            for (int i = 0; i < p.Length; i++) d[(byte)i] = new ByteObjForListBox((byte)i, Lang.T(p[i].Name));
            d[PresetCustom] = new ByteObjForListBox(PresetCustom, Lang.T("Custom (see the flags below)"));
            return d;
        }

        public static Dictionary<byte, ByteObjForListBox> SatPresetList => PresetList(false);
        public static Dictionary<byte, ByteObjForListBox> EatPresetList => PresetList(true);

        public static byte FindPreset(bool eat, byte blue, byte green, byte red)
        {
            Preset[] p = eat ? EatPresets : SatPresets;
            for (int i = 0; i < p.Length; i++)
                if (p[i].Blue == blue && p[i].Green == green && p[i].Red == red) return (byte)i;
            return PresetCustom;
        }
    }

    /// <summary>Picks the SAT or EAT list from the property instance being edited.</summary>
    public abstract class CollisionByteGridComboBox : SldByteGridComboBox
    {
        protected abstract Dictionary<byte, ByteObjForListBox> Sat { get; }
        protected abstract Dictionary<byte, ByteObjForListBox> Eat { get; }
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Sat; } }
        protected override bool RefreshDataListEveryTime { get { return true; } }
        protected override void RetrieveDataList(System.ComponentModel.ITypeDescriptorContext context)
        {
            bool eat = context != null && context.Instance is NewAge_Collision_Property p && p.IsEat;
            DataList = (eat ? Eat : Sat).Values.ToArray();
        }
    }

    public class CollisionBlueGridComboBox : CollisionByteGridComboBox { protected override Dictionary<byte, ByteObjForListBox> Sat { get { return CollisionFlagLists.SatBlue; } } protected override Dictionary<byte, ByteObjForListBox> Eat { get { return CollisionFlagLists.EatBlue; } } }
    public class CollisionGreenGridComboBox : CollisionByteGridComboBox { protected override Dictionary<byte, ByteObjForListBox> Sat { get { return CollisionFlagLists.SatGreen; } } protected override Dictionary<byte, ByteObjForListBox> Eat { get { return CollisionFlagLists.EatGreen; } } }
    public class CollisionRedGridComboBox : CollisionByteGridComboBox { protected override Dictionary<byte, ByteObjForListBox> Sat { get { return CollisionFlagLists.SatRed; } } protected override Dictionary<byte, ByteObjForListBox> Eat { get { return CollisionFlagLists.EatRed; } } }
}

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    public class CollisionPresetGridComboBox : CollisionByteGridComboBox
    {
        protected override Dictionary<byte, ByteObjForListBox> Sat { get { return CollisionFlagLists.SatPresetList; } }
        protected override Dictionary<byte, ByteObjForListBox> Eat { get { return CollisionFlagLists.EatPresetList; } }
    }
}
