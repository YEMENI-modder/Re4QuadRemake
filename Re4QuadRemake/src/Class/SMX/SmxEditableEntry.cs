using System;
using System.Collections.Generic;
using System.ComponentModel;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using System.Drawing;

namespace Re4QuadExtremeEditor.src.Class.SMX
{
    // Names and values follow SMX_Zatarita.c / FieldExplanationNewFields.txt of RE4-SMX-TOOL (JADERLINK) and the decompiled bio4.exe.

    public enum SmxMoveType : byte
    {
        Normal = 0,      // TYPE_NORMAL
        Rotate = 1,      // TYPE_ROTATE   (FREE_ROTATE)
        SwingRot = 2,    // TYPE_SWING_ROT (FREE_SWING)
        SwingPos = 3,    // unused by the game
        BioChamber = 4,  // unused by the game
        Mirror = 15      // unused by the game (the game logs an error)
    }

    public enum SmxOtType : byte
    {
        Normal = 0, Sort = 1, SmdBefore = 2, SmdNormal = 3, SmdAfter = 4, Effect = 5
    }

    public enum SmxCullMode : byte
    {
        Back = 0, Front = 1, NoCull = 2
    }

    [Flags]
    public enum SmxFlags : uint
    {
        None = 0,
        Shadow = 0x01,
        VertexColor = 0x02,
        CastOn = 0x04,
        NoAlpha = 0x08,
        IgnorePointLights = 0x10,
        IgnoreFlashLight = 0x20
    }

    public enum SmxBlend : byte
    {
        Normal = 0, Add = 1, Add2 = 2, Add3 = 3, NoBlend = 4, LockUnknownModel = 5
    }

    /// <summary>
    /// One 144-byte SMX record edited in place. Every property reads/writes the raw bytes directly, so fields the editor does not
    /// know (the "union" area of the other modes, unknown bytes) are kept exactly as they were in the file.
    /// Layout (little endian): 00 ModelNo, 01 Mode, 02 OtType, 03 CullMode, 04 LitSelectMask, 08 Flag, 0C MaterialColor (+0F blend),
    /// 10..83 union (rotate / swing), 84 SpecularColor (+87 blend), 88 TexU, 8C TexV.
    /// </summary>
    public sealed class SmxEditableEntry : ICustomTypeDescriptor
    {
        public const int RecordSize = 144;

        private const string CatGeneral = "1. General";
        private const string CatLight = "2. Light (LIT)";
        private const string CatFlags = "3. Flags";
        private const string CatMaterial = "4. Material";
        private const string CatTexture = "5. Texture movement";
        private const string CatRotate = "6. Mode 1 - Rotate";
        private const string CatSwing = "7. Mode 2 - Swing";

        public byte[] Raw { get; private set; }

        public SmxEditableEntry(byte[] raw)
        {
            Raw = new byte[RecordSize];
            if (raw != null) Array.Copy(raw, Raw, Math.Min(raw.Length, RecordSize));
        }

        /// <summary>A neutral new record: no movement, SMD_NORMAL order, every LIT light on, white material.</summary>
        public static SmxEditableEntry CreateDefault(int id)
        {
            SmxEditableEntry e = new SmxEditableEntry(null);
            e.UseSMXID = (byte)id;
            e.OpacityHierarchy = SmxOtType.SmdNormal;
            e.LightSwitch = 0xFFFFFFFFu;
            e.MaterialColor = Color.White;
            return e;
        }

        public SmxEditableEntry Clone() { return new SmxEditableEntry(Raw); }

        // ---------------------------------------------------------------- raw helpers
        private float F(int o) { return BitConverter.ToSingle(Raw, o); }
        private void F(int o, float v) { Array.Copy(BitConverter.GetBytes(v), 0, Raw, o, 4); }
        private uint U(int o) { return BitConverter.ToUInt32(Raw, o); }
        private void U(int o, uint v) { Array.Copy(BitConverter.GetBytes(v), 0, Raw, o, 4); }

        // ---------------------------------------------------------------- 1. General
        [TextCategory(CatGeneral), SldName("UseSMXID"), SldDescription("ModelNo: the SMX ID of this record (the game rejects IDs of 250 or more).")]
        public byte UseSMXID { get { return Raw[0x00]; } set { Raw[0x00] = value; } }

        [TextCategory(CatGeneral), SldName("Mode"), SldDescription("Movement type. Normal: still. Rotate: spins around the centre of the object. SwingRot: swings (lamps, signs).")]
        public SmxMoveType Mode { get { return (SmxMoveType)Raw[0x01]; } set { Raw[0x01] = (byte)value; } }

        [TextCategory(CatGeneral), SldName("OpacityHierarchy"), SldDescription("Draw order of the objects that use this record (OT_TYPES). Applied when the room is opened.")]
        public SmxOtType OpacityHierarchy { get { return (SmxOtType)Raw[0x02]; } set { Raw[0x02] = (byte)value; } }

        [TextCategory(CatGeneral), SldName("FaceCulling"), SldDescription("Back: normal. Front: inverted faces. NoCull: both sides of the faces are drawn.")]
        public SmxCullMode FaceCulling { get { return (SmxCullMode)Raw[0x03]; } set { Raw[0x03] = (byte)value; } }

        // ---------------------------------------------------------------- 2. Light
        [Editor(typeof(SmxLightSwitchUITypeEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [TypeConverter(typeof(SmxHexUIntConverter))]
        [TextCategory(CatLight), SldName("LightSwitch"), SldDescription("LitSelectMask. Bit n = the LIT light with order number n may light the objects that use this record (press the '...' button to pick the lights).")]
        public uint LightSwitch { get { return U(0x04); } set { U(0x04, value); } }

        public bool GetLightBit(int bit) { return ((LightSwitch >> bit) & 1u) != 0; }
        public void SetLightBit(int bit, bool on)
        {
            uint v = LightSwitch;
            if (on) v |= (1u << bit); else v &= ~(1u << bit);
            LightSwitch = v;
        }

        // ---------------------------------------------------------------- 3. Flags
        [TextCategory(CatFlags), SldName("Flags"), SldDescription("SMX_FLAGS. Bits above 0x20 are kept but unused by the game.")]
        public SmxFlags Flags { get { return (SmxFlags)U(0x08); } set { U(0x08, (uint)value); } }

        // ---------------------------------------------------------------- 4. Material
        [TextCategory(CatMaterial), SldName("MaterialColor"), SldDescription("GX material colour that multiplies the lit surface. Pure black is treated as white by the game.")]
        public Color MaterialColor
        {
            get { return Color.FromArgb(Raw[0x0C], Raw[0x0D], Raw[0x0E]); }
            set { Raw[0x0C] = value.R; Raw[0x0D] = value.G; Raw[0x0E] = value.B; }
        }

        [TextCategory(CatMaterial), SldName("Blending"), SldDescription("BLENDING_TYPES of the material. Only works on textures that already have transparency.")]
        public SmxBlend Blending { get { return (SmxBlend)Raw[0x0F]; } set { Raw[0x0F] = (byte)value; } }

        [TextCategory(CatMaterial), SldName("SpecularColor"), SldDescription("GX specular colour (record offset 0x84).")]
        public Color SpecularColor
        {
            get { return Color.FromArgb(Raw[0x84], Raw[0x85], Raw[0x86]); }
            set { Raw[0x84] = value.R; Raw[0x85] = value.G; Raw[0x86] = value.B; }
        }

        [TextCategory(CatMaterial), SldName("SpecularBlending"), SldDescription("BLENDING_TYPES stored in the alpha byte of the specular colour.")]
        public SmxBlend SpecularBlending { get { return (SmxBlend)Raw[0x87]; } set { Raw[0x87] = (byte)value; } }

        // ---------------------------------------------------------------- 5. Texture movement
        [TextCategory(CatTexture), SldName("TextureMovement U"), SldDescription("Texture scroll speed on U (water, fans...).")]
        public float TextureMovementU { get { return F(0x88); } set { F(0x88, value); } }

        [TextCategory(CatTexture), SldName("TextureMovement V"), SldDescription("Texture scroll speed on V.")]
        public float TextureMovementV { get { return F(0x8C); } set { F(0x8C, value); } }

        // ---------------------------------------------------------------- 6. Mode 1 - Rotate (shares bytes 0x10..0x20 with the swing fields)
        [TextCategory(CatRotate), SldName("RotationSpeed X")] public float RotationSpeedX { get { return F(0x10); } set { F(0x10, value); } }
        [TextCategory(CatRotate), SldName("RotationSpeed Y")] public float RotationSpeedY { get { return F(0x14); } set { F(0x14, value); } }
        [TextCategory(CatRotate), SldName("RotationSpeed Z")] public float RotationSpeedZ { get { return F(0x18); } set { F(0x18, value); } }
        [TextCategory(CatRotate), SldName("Flag (0x1C)"), SldDescription("m_Flag, 0 or 1, meaning unknown.")] public uint RotateFlag1C { get { return U(0x1C); } set { U(0x1C, value); } }
        [TextCategory(CatRotate), SldName("Unknown (0x20)")] public uint RotateUnknown20 { get { return U(0x20); } set { U(0x20, value); } }

        // ---------------------------------------------------------------- 7. Mode 2 - Swing (FREE_SWING)
        [TextCategory(CatSwing), SldName("StartZ")] public float SwingStartZ { get { return F(0x10); } set { F(0x10, value); } }
        [TextCategory(CatSwing), SldName("RangeZ")] public float SwingRangeZ { get { return F(0x14); } set { F(0x14, value); } }
        [TextCategory(CatSwing), SldName("SpeedZ")] public float SwingSpeedZ { get { return F(0x18); } set { F(0x18, value); } }
        [TextCategory(CatSwing), SldName("Time")] public float SwingTime { get { return F(0x1C); } set { F(0x1C, value); } }
        [TextCategory(CatSwing), SldName("StartX")] public float SwingStartX { get { return F(0x20); } set { F(0x20, value); } }
        [TextCategory(CatSwing), SldName("RangeX")] public float SwingRangeX { get { return F(0x24); } set { F(0x24, value); } }
        [TextCategory(CatSwing), SldName("SpeedX")] public float SwingSpeedX { get { return F(0x28); } set { F(0x28, value); } }
        [TextCategory(CatSwing), SldName("StartY")] public float SwingStartY { get { return F(0x2C); } set { F(0x2C, value); } }
        [TextCategory(CatSwing), SldName("RangeY")] public float SwingRangeY { get { return F(0x30); } set { F(0x30, value); } }
        [TextCategory(CatSwing), SldName("SpeedY")] public float SwingSpeedY { get { return F(0x34); } set { F(0x34, value); } }
        [TextCategory(CatSwing), SldName("InitAngX")] public float SwingInitAngX { get { return F(0x38); } set { F(0x38, value); } }
        [TextCategory(CatSwing), SldName("InitAngY")] public float SwingInitAngY { get { return F(0x3C); } set { F(0x3C, value); } }
        [TextCategory(CatSwing), SldName("InitAngZ")] public float SwingInitAngZ { get { return F(0x40); } set { F(0x40, value); } }

        public override string ToString() { return "SMX " + UseSMXID + " (" + Mode + ")"; }

        // ---------------------------------------------------------------- ICustomTypeDescriptor: show only the fields of the current Mode
        public AttributeCollection GetAttributes() { return TypeDescriptor.GetAttributes(this, true); }
        public string GetClassName() { return TypeDescriptor.GetClassName(this, true); }
        public string GetComponentName() { return TypeDescriptor.GetComponentName(this, true); }
        public TypeConverter GetConverter() { return TypeDescriptor.GetConverter(this, true); }
        public EventDescriptor GetDefaultEvent() { return TypeDescriptor.GetDefaultEvent(this, true); }
        public PropertyDescriptor GetDefaultProperty() { return TypeDescriptor.GetDefaultProperty(this, true); }
        public object GetEditor(Type editorBaseType) { return TypeDescriptor.GetEditor(this, editorBaseType, true); }
        public EventDescriptorCollection GetEvents() { return TypeDescriptor.GetEvents(this, true); }
        public EventDescriptorCollection GetEvents(Attribute[] attributes) { return TypeDescriptor.GetEvents(this, attributes, true); }
        public PropertyDescriptorCollection GetProperties() { return GetProperties(null); }
        public object GetPropertyOwner(PropertyDescriptor pd) { return this; }

        public PropertyDescriptorCollection GetProperties(Attribute[] attributes)
        {
            PropertyDescriptorCollection all = TypeDescriptor.GetProperties(this, attributes, true);
            List<PropertyDescriptor> shown = new List<PropertyDescriptor>();
            byte mode = Raw[0x01];
            foreach (PropertyDescriptor pd in all)
            {
                if (pd.Category == CatRotate && mode != 1) continue;
                if (pd.Category == CatSwing && mode != 2) continue;
                shown.Add(pd);
            }
            return new PropertyDescriptorCollection(shown.ToArray());
        }
    }

    /// <summary>Shows a uint as 0xXXXXXXXX and accepts hex (0x prefix or plain) or decimal.</summary>
    public class SmxHexUIntConverter : UInt32Converter
    {
        public override object ConvertTo(ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is uint u) return "0x" + u.ToString("X8");
            return base.ConvertTo(context, culture, value, destinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value)
        {
            string t = value as string;
            if (t != null)
            {
                t = t.Trim();
                uint r;
                if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && uint.TryParse(t.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out r)) return r;
                if (uint.TryParse(t, out r)) return r;
                if (uint.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out r)) return r;
            }
            return base.ConvertFrom(context, culture, value);
        }
    }
}
