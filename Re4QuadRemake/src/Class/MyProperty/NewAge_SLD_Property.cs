using System;
using System.ComponentModel;
using System.Drawing.Design;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>Plain-text category / name / description attributes (the SLD grid is not part of the translation tables).</summary>
    public class SldCategoryAttribute : TextCategoryAttribute
    {
        public SldCategoryAttribute(string text) : base(text) { }
        protected override string CurrentText { get { return base.CurrentText.PadRight(1000); } }
    }

    /// <summary>Category without the padding, for grids that sort by its number.</summary>
    public class TextCategoryAttribute : LangCategoryAttribute
    {
        private readonly string text;
        public TextCategoryAttribute(string text) : base(text) { this.text = text; }
        protected override string CurrentText { get { return Lang.T(text); } }
    }

    public class SldNameAttribute : DisplayNameAttribute
    {
        private readonly string text;
        public SldNameAttribute(string text) { this.text = text; }
        public override string DisplayName { get { return Lang.T(text); } }
    }

    public class SldDescriptionAttribute : DescriptionAttribute
    {
        private readonly string text;
        public SldDescriptionAttribute(string text) { this.text = text; }
        public override string Description { get { return Lang.T(text); } }
    }

    /// <summary>
    /// Property grid of the SLD (Slide System) file: edits the raw file bytes of the single entry.
    /// Fields that do not apply to the current SLD Type (Swing vs the other types) are hidden.
    /// </summary>
    [DefaultProperty(nameof(Line))]
    public class NewAge_SLD_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_SLD_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileSLD?.Lines; } }
        protected override GroupType Group { get { return GroupType.SLD; } }

        private const float DegToRad = (float)(Math.PI / 180.0);
        private const float RadToDeg = (float)(180.0 / Math.PI);

        public NewAge_SLD_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
            ApplyTypeVisibility();
        }

        protected override void SetFloatType(bool IsHex) { }

        private ushort U16(int off) { byte[] r = Raw; return r == null ? (ushort)0 : File_SLD_Group.GetU16(r, off); }
        private void SetU16(int off, ushort v) { byte[] r = Raw; if (r != null) File_SLD_Group.SetU16(r, off, v); }
        private float Rad(int off) { return F(off) * DegToRad; }
        private void SetRad(int off, float v) { SetF(off, v * RadToDeg); }

        private static readonly string[] SwingOnlyProps = { "PROP_SwingMode", "PROP_SwingSpeed", "PROP_SwingRange", "PROP_SwingDamping" };
        private static readonly string[] AllProps = {
            "PROP_Type", "PROP_Source", "PROP_MoveMode", "PROP_WhatMove", "PROP_StartPosX", "PROP_StartPosY", "PROP_StartPosZ", "PROP_StartRotX", "PROP_StartRotY", "PROP_StartRotZ", "PROP_TargetPosX", "PROP_TargetPosY", "PROP_TargetPosZ", "PROP_TargetRotX", "PROP_TargetRotY", "PROP_TargetRotZ", "PROP_Duration", "PROP_Repeat", "PROP_SaveState", "PROP_Delay", "PROP_AevActiveType", "PROP_RespawnAev", "PROP_AevIndex", "PROP_Barrier", "PROP_BarrierAev", "PROP_BarrierFollow", "PROP_Message", "PROP_Camera", "PROP_Sound", "PROP_SwingMode", "PROP_SwingSpeed", "PROP_SwingRange", "PROP_SwingDamping", "PROP_AevList"
        };
        private static readonly string[] SwingShownProps = { "PROP_Barrier", "PROP_BarrierAev", "PROP_BarrierFollow", "PROP_SaveState", "PROP_Sound", "PROP_Source", "PROP_StartPosX", "PROP_StartPosY", "PROP_StartPosZ", "PROP_StartRotX", "PROP_StartRotY", "PROP_StartRotZ", "PROP_SwingDamping", "PROP_SwingMode", "PROP_SwingRange", "PROP_SwingSpeed", "PROP_Type", "PROP_Comment" };

        /// <summary>Hides the fields that do not belong to the current SLD Type.</summary>
        private void ApplyTypeVisibility()
        {
            bool swing = B(0x10) == 4;
            foreach (string n in AllProps)
            {
                bool show;
                if (swing) { show = Array.IndexOf(SwingShownProps, n) >= 0; }
                else { show = Array.IndexOf(SwingOnlyProps, n) < 0; }
                ChangePropertyIsBrowsable(n, show);
            }
            ChangePropertyIsBrowsable("PROP_Comment", true);
        }

        /// <summary>Type change: the swing fields and the AEV list share the same bytes, so the shared area is reset.</summary>
        private void OnTypeChanged(byte oldType, byte newType)
        {
            if ((oldType == 4) == (newType == 4)) return;
            byte[] r = Raw;
            if (r == null) return;
            for (int i = File_SLD_Group.FixedSize; i < File_SLD_Group.RawSize; i++) r[i] = 0;
            r[0x56] = 0;
            if (newType == 4)
            {
                BitConverter.GetBytes(1.0f).CopyTo(r, 0x58);   // speed
                BitConverter.GetBytes(20.0f).CopyTo(r, 0x5C);  // range
            }
        }

        [SldCategory("Raw"), SldName("Line (raw bytes)"), SldDescription("The raw bytes of the file (header + fixed block + AEV list area)")]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, File_SLD_Group.RawSize);
            set
            {
                if (value == null) return;
                SetA(0, File_SLD_Group.RawSize, value);
                ApplyTypeVisibility();
                updateMethods.UpdatePropertyGrid();
                updateMethods.UpdateGL();
            }
        }

        [SldCategory("Raw"), SldName("Header comment (byte +3)"), SldDescription("Free byte in the header (the 4th byte after the SLD signature)")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(11, 0)]
        public byte PROP_Comment
        {
            get => B(3);
            set { SetB(3, value); }
        }

        [SldCategory("General"), SldName("SLD Type"), SldDescription("00 Respawn, 01 Move, 02 Mix (one AEV), 03 Mix (respawn AEV + move AEV), 04 Swing")]
        [TypeConverter(typeof(SldTypeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20, 1)]
        public ByteObjForListBox PROP_Type
        {
            get => SldByteGridComboBox.Get(SldTypeGridComboBox.Items, B(0x10));
            set { byte old = B(0x10); SetB(0x10, value.ID); OnTypeChanged(old, value.ID); ApplyTypeVisibility(); updateMethods.UpdatePropertyGrid(); updateMethods.UpdateGL(); }
        }

        [SldCategory("General"), SldName("POS / ROT source"), SldDescription("00 file pos+rot, 01 BIN pos+rot, 02 pos from BIN rot from file, 03 rot from BIN pos from file")]
        [TypeConverter(typeof(SldSourceGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(21, 1)]
        public ByteObjForListBox PROP_Source
        {
            get => SldByteGridComboBox.Get(SldSourceGridComboBox.Items, B(0x11));
            set { SetB(0x11, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("General"), SldName("Move mode"), SldDescription("00 absolute (start to target), 01 relative (target = amount added to start)")]
        [TypeConverter(typeof(SldMoveModeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(22, 1)]
        public ByteObjForListBox PROP_MoveMode
        {
            get => SldByteGridComboBox.Get(SldMoveModeGridComboBox.Items, B(0x12));
            set { SetB(0x12, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("General"), SldName("What move"), SldDescription("00 position + rotation, 01 position only, 02 rotation only")]
        [TypeConverter(typeof(SldWhatMoveGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(23, 1)]
        public ByteObjForListBox PROP_WhatMove
        {
            get => SldByteGridComboBox.Get(SldWhatMoveGridComboBox.Items, B(0x13));
            set { SetB(0x13, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("Start"), SldName("Start Position X"), SldDescription("Start position (game units)")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(24, 2)]
        public float PROP_StartPosX
        {
            get => F(0x14);
            set { SetF(0x14, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [SldCategory("Start"), SldName("Start Position Y"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(25, 2)]
        public float PROP_StartPosY
        {
            get => F(0x18);
            set { SetF(0x18, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [SldCategory("Start"), SldName("Start Position Z"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(26, 2)]
        public float PROP_StartPosZ
        {
            get => F(0x1C);
            set { SetF(0x1C, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [SldCategory("Start"), SldName("Start Rotation X (radians)"), SldDescription("Shown in radians like ETS; saved in degrees in the file")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(27, 2)]
        public float PROP_StartRotX
        {
            get => Rad(0x20);
            set { SetRad(0x20, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Start"), SldName("Start Rotation Y (radians)"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(28, 2)]
        public float PROP_StartRotY
        {
            get => Rad(0x24);
            set { SetRad(0x24, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Start"), SldName("Start Rotation Z (radians)"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(29, 2)]
        public float PROP_StartRotZ
        {
            get => Rad(0x28);
            set { SetRad(0x28, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Target"), SldName("Target Position X"), SldDescription("Relative mode: amount added to the start")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(30, 3)]
        public float PROP_TargetPosX
        {
            get => F(0x2C);
            set { SetF(0x2C, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Target"), SldName("Target Position Y"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(31, 3)]
        public float PROP_TargetPosY
        {
            get => F(0x30);
            set { SetF(0x30, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Target"), SldName("Target Position Z"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(32, 3)]
        public float PROP_TargetPosZ
        {
            get => F(0x34);
            set { SetF(0x34, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Target"), SldName("Target Rotation X (radians)"), SldDescription("Radians; relative mode: added to the start rotation")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(33, 3)]
        public float PROP_TargetRotX
        {
            get => Rad(0x38);
            set { SetRad(0x38, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Target"), SldName("Target Rotation Y (radians)"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(34, 3)]
        public float PROP_TargetRotY
        {
            get => Rad(0x3C);
            set { SetRad(0x3C, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Target"), SldName("Target Rotation Z (radians)"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(35, 3)]
        public float PROP_TargetRotZ
        {
            get => Rad(0x40);
            set { SetRad(0x40, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Movement"), SldName("Duration (seconds)"), SldDescription("")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(36, 4)]
        public float PROP_Duration
        {
            get => F(0x44);
            set { SetF(0x44, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Movement"), SldName("Repeat"), SldDescription("00 once, 01 go and return, 02..FE number of times, FF forever")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(37, 4)]
        public byte PROP_Repeat
        {
            get => B(0x48);
            set { SetB(0x48, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Movement"), SldName("Save state"), SldDescription("00 the state is saved when you leave the room and return, 01 starts again")]
        [TypeConverter(typeof(SldSaveStateGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(38, 4)]
        public ByteObjForListBox PROP_SaveState
        {
            get => SldByteGridComboBox.Get(SldSaveStateGridComboBox.Items, B(0x49));
            set { SetB(0x49, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("Movement"), SldName("Delay (seconds)"), SldDescription("Delay after touching the AEV")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(39, 4)]
        public float PROP_Delay
        {
            get => F(0x4C);
            set { SetF(0x4C, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("AEV"), SldName("AEV Active Type"), SldDescription("00 touch the AEV and it moves, 01 you must stay inside the AEV (leaving stops the model in place). Types 01/02/03 only; ignored if AEV = FFFF")]
        [TypeConverter(typeof(SldAevActiveGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(40, 5)]
        public ByteObjForListBox PROP_AevActiveType
        {
            get => SldByteGridComboBox.Get(SldAevActiveGridComboBox.Items, B(0xD));
            set { SetB(0xD, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("AEV"), SldName("Respawn AEV INDEX"), SldDescription("Type 03 only: the AEV that makes the model appear (FFFF = immediately)")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(41, 5)]
        public ushort PROP_RespawnAev
        {
            get => U16(0xE);
            set { SetU16(0xE, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("AEV"), SldName("AEV INDEX"), SldDescription("Type 00/02: shows the model (02 also moves it). Type 01/03: moves it. FFFF = immediately")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(42, 5)]
        public ushort PROP_AevIndex
        {
            get => U16(0x4A);
            set { SetU16(0x4A, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Barrier"), SldName("Barrier"), SldDescription("00 the barrier AEV below is enabled and follows the model, 01 no barrier")]
        [TypeConverter(typeof(SldBarrierGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(43, 6)]
        public ByteObjForListBox PROP_Barrier
        {
            get => SldByteGridComboBox.Get(SldBarrierGridComboBox.Items, B(0x50));
            set { SetB(0x50, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("Barrier"), SldName("Barrier AEV INDEX"), SldDescription("Index of the barrier-type AEV you place by hand where the model is; FFFF = none")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(44, 6)]
        public ushort PROP_BarrierAev
        {
            get => U16(0xA);
            set { SetU16(0xA, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Barrier"), SldName("Barrier follow"), SldDescription("00 position + rotation of the model, 01 position only")]
        [TypeConverter(typeof(SldBarrierFollowGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(45, 6)]
        public ByteObjForListBox PROP_BarrierFollow
        {
            get => SldByteGridComboBox.Get(SldBarrierFollowGridComboBox.Items, B(0xC));
            set { SetB(0xC, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("Extras"), SldName("Message"), SldDescription("FFFF = none")]
        [TypeConverter(typeof(MdtMessageConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(46, 7)]
        public ushort PROP_Message
        {
            get => U16(0x51);
            set { SetU16(0x51, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Extras"), SldName("Camera"), SldDescription("FF = none")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(47, 7)]
        public byte PROP_Camera
        {
            get => B(0x53);
            set { SetB(0x53, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Extras"), SldName("Sound"), SldDescription("FFFF = none (0 in AVL = sound source)")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(48, 7)]
        public ushort PROP_Sound
        {
            get => U16(0x54);
            set { SetU16(0x54, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Swing"), SldName("Swing mode"), SldDescription("00 Z left/right, 01 X forward/back, 02 Y, 03 X+Y, 04 X+Z, 05 Z+Y, 06 X+Z+Y")]
        [TypeConverter(typeof(SldSwingModeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(49, 8)]
        public ByteObjForListBox PROP_SwingMode
        {
            get => SldByteGridComboBox.Get(SldSwingModeGridComboBox.Items, B(0x57));
            set { SetB(0x57, value.ID); updateMethods.UpdateGL(); }
        }

        [SldCategory("Swing"), SldName("Swing Speed (cycles/second)"), SldDescription("0.5 = a full cycle every two seconds; negative reverses")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(50, 8)]
        public float PROP_SwingSpeed
        {
            get => F(0x58);
            set { SetF(0x58, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Swing"), SldName("Swing Range (degrees)"), SldDescription("Maximum tilt to each side, e.g. 20")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(51, 8)]
        public float PROP_SwingRange
        {
            get => F(0x5C);
            set { SetF(0x5C, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("Swing"), SldName("Swing Damping"), SldDescription("0 = forever, 0.2 = calms down slowly, 1 = quickly")]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(52, 8)]
        public float PROP_SwingDamping
        {
            get => F(0x60);
            set { SetF(0x60, value); updateMethods.UpdateGL(); }
        }

        [SldCategory("AEV"), SldName("AEV List"), SldDescription("AEV indexes activated when the movement starts (max 16, each 00..FF). Types other than Swing")]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(53, 5)]
        public byte[] PROP_AevList
        {
            get
            {
                int count = Math.Min((int)B(0x56), File_SLD_Group.MaxAev);
                byte[] res = new byte[count];
                byte[] r = Raw;
                if (r != null) { for (int i = 0; i < count; i++) res[i] = r[File_SLD_Group.FixedSize + 2 * i]; }
                return res;
            }
            set
            {
                byte[] r = Raw;
                if (r == null || value == null || B(0x10) == 4) return;
                int count = Math.Min(value.Length, File_SLD_Group.MaxAev);
                for (int i = File_SLD_Group.FixedSize; i < File_SLD_Group.RawSize; i++) r[i] = 0;
                for (int i = 0; i < count; i++) { r[File_SLD_Group.FixedSize + 2 * i] = value[i]; }
                r[0x56] = (byte)count;
                updateMethods.UpdateGL();
            }
        }
    }
}
