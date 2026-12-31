using System;
using System.ComponentModel;
using System.Drawing.Design;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{

    [DefaultProperty(nameof(Line))]
    public class NewAge_BLK_Connect_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_BLK_Connect_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileBLK?.Connect; } }
        protected override GroupType Group { get { return GroupType.BLK_CONNECT; } }

        public NewAge_BLK_Connect_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
        }

        protected override void SetFloatType(bool IsHex)
        {
        }

        [CustomCategory(aLang.NF_Cat_Raw)]
        [CustomDisplayName(aLang.NF_BLKC_Line_Name)]
        [CustomDescription(aLang.NF_BLKC_Line_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, 12);
            set
            {
                if (value == null) return;
                SetA(0, 12, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_BlockInfo)]
        [CustomDisplayName(aLang.NF_BLKC_Flags_Name)]
        [CustomDescription(aLang.NF_BLKC_Flags_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(20, 1)]
        public byte PROP_Flags
        {
            get => B(0);
            set
            {
                SetB(0, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_BlockInfo)]
        [CustomDisplayName(aLang.NF_BLKC_Unknown01_Name)]
        [CustomDescription(aLang.NF_BLKC_Unknown01_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(30, 1)]
        public byte[] PROP_Unknown01
        {
            get => A(1, 3);
            set
            {
                if (value == null) return;
                SetA(1, 3, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_BlockInfo)]
        [CustomDisplayName(aLang.NF_BLKC_Neighbors_Name)]
        [CustomDescription(aLang.NF_BLKC_Neighbors_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(40, 1)]
        public byte[] PROP_Neighbors
        {
            get => A(4, 8);
            set
            {
                if (value == null) return;
                SetA(4, 8, value);
                updateMethods.UpdateGL();
            }
        }

    }

    [DefaultProperty(nameof(Line))]
    public class NewAge_BLK_Area_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_BLK_Area_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileBLK?.AreaInfo; } }
        protected override GroupType Group { get { return GroupType.BLK_AREA; } }

        public NewAge_BLK_Area_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
        }

        protected override void SetFloatType(bool IsHex)
        {
        }

        [CustomCategory(aLang.NF_Cat_Raw)]
        [CustomDisplayName(aLang.NF_BLKA_Line_Name)]
        [CustomDescription(aLang.NF_BLKA_Line_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, 20);
            set
            {
                if (value == null) return;
                SetA(0, 20, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_AreaInfo)]
        [CustomDisplayName(aLang.NF_BLKA_Flags_Name)]
        [CustomDescription(aLang.NF_BLKA_Flags_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(20, 1)]
        public byte PROP_Flags
        {
            get => B(0);
            set
            {
                SetB(0, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_AreaInfo)]
        [CustomDisplayName(aLang.NF_BLKA_BlockIndex_Name)]
        [CustomDescription(aLang.NF_BLKA_BlockIndex_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(30, 1)]
        public byte PROP_BlockIndex
        {
            get => B(1);
            set
            {
                SetB(1, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_AreaInfo)]
        [CustomDisplayName(aLang.NF_BLKA_Unknown02_Name)]
        [CustomDescription(aLang.NF_BLKA_Unknown02_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(40, 1)]
        public byte[] PROP_Unknown02
        {
            get => A(2, 2);
            set
            {
                if (value == null) return;
                SetA(2, 2, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_AreaInfo)]
        [CustomDisplayName(aLang.NF_BLKA_AddBlocks_Name)]
        [CustomDescription(aLang.NF_BLKA_AddBlocks_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(50, 1)]
        public byte[] PROP_AddBlocks
        {
            get => A(4, 8);
            set
            {
                if (value == null) return;
                SetA(4, 8, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_AreaInfo)]
        [CustomDisplayName(aLang.NF_BLKA_RemoveBlocks_Name)]
        [CustomDescription(aLang.NF_BLKA_RemoveBlocks_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(60, 1)]
        public byte[] PROP_RemoveBlocks
        {
            get => A(12, 8);
            set
            {
                if (value == null) return;
                SetA(12, 8, value);
                updateMethods.UpdateGL();
            }
        }

    }

    [DefaultProperty(nameof(Line))]
    public class NewAge_BLK_Volume_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_BLK_Volume_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileBLK?.Volume; } }
        protected override GroupType Group { get { return GroupType.BLK_VOLUME; } }

        public NewAge_BLK_Volume_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
        }

        protected override void SetFloatType(bool IsHex)
        {
            ChangePropertyIsBrowsable(nameof(PROP_Floor), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_Floor_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_Height), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_Height_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX0), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX0_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ0), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ0_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX1), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX1_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ1), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ1_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX2), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX2_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ2), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ2_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX3), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadX3_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ3), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_QuadZ3_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_Radius), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_Radius_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_CenterX), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_CenterX_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_CenterZ), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_CenterZ_Hex), IsHex);
        }

        [CustomCategory(aLang.NF_Cat_Raw)]
        [CustomDisplayName(aLang.NF_BLKV_Line_Name)]
        [CustomDescription(aLang.NF_BLKV_Line_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, 56);
            set
            {
                if (value == null) return;
                SetA(0, 56, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Type_Name)]
        [CustomDescription(aLang.NF_BLKV_Type_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(20, 1)]
        public byte PROP_Type
        {
            get => B(5);
            set
            {
                SetB(5, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Flags_Name)]
        [CustomDescription(aLang.NF_BLKV_Flags_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(30, 1)]
        public byte PROP_Flags
        {
            get => B(52);
            set
            {
                SetB(52, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_AreaNo_Name)]
        [CustomDescription(aLang.NF_BLKV_AreaNo_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(40, 1)]
        public byte PROP_AreaNo
        {
            get => B(54);
            set
            {
                SetB(54, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Priority_Name)]
        [CustomDescription(aLang.NF_BLKV_Priority_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(50, 1)]
        public byte PROP_Priority
        {
            get => B(55);
            set
            {
                SetB(55, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Floor_Name)]
        [CustomDescription(aLang.NF_BLKV_Floor_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(60, 1)]
        public float PROP_Floor
        {
            get => F(8);
            set
            {
                SetF(8, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Floor_HexName)]
        [CustomDescription(aLang.NF_BLKV_Floor_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(61, 1)]
        public uint PROP_Floor_Hex
        {
            get => U(8);
            set
            {
                SetU(8, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Height_Name)]
        [CustomDescription(aLang.NF_BLKV_Height_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(70, 1)]
        public float PROP_Height
        {
            get => F(12);
            set
            {
                SetF(12, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Volume)]
        [CustomDisplayName(aLang.NF_BLKV_Height_HexName)]
        [CustomDescription(aLang.NF_BLKV_Height_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(71, 1)]
        public uint PROP_Height_Hex
        {
            get => U(12);
            set
            {
                SetU(12, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX0_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadX0_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(80, 2)]
        public float PROP_QuadX0
        {
            get => F(20);
            set
            {
                SetF(20, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX0_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadX0_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(81, 2)]
        public uint PROP_QuadX0_Hex
        {
            get => U(20);
            set
            {
                SetU(20, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ0_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadZ0_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(90, 2)]
        public float PROP_QuadZ0
        {
            get => F(24);
            set
            {
                SetF(24, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ0_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadZ0_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(91, 2)]
        public uint PROP_QuadZ0_Hex
        {
            get => U(24);
            set
            {
                SetU(24, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX1_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadX1_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(100, 2)]
        public float PROP_QuadX1
        {
            get => F(28);
            set
            {
                SetF(28, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX1_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadX1_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(101, 2)]
        public uint PROP_QuadX1_Hex
        {
            get => U(28);
            set
            {
                SetU(28, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ1_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadZ1_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(110, 2)]
        public float PROP_QuadZ1
        {
            get => F(32);
            set
            {
                SetF(32, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ1_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadZ1_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(111, 2)]
        public uint PROP_QuadZ1_Hex
        {
            get => U(32);
            set
            {
                SetU(32, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX2_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadX2_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(120, 2)]
        public float PROP_QuadX2
        {
            get => F(36);
            set
            {
                SetF(36, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX2_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadX2_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(121, 2)]
        public uint PROP_QuadX2_Hex
        {
            get => U(36);
            set
            {
                SetU(36, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ2_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadZ2_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(130, 2)]
        public float PROP_QuadZ2
        {
            get => F(40);
            set
            {
                SetF(40, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ2_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadZ2_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(131, 2)]
        public uint PROP_QuadZ2_Hex
        {
            get => U(40);
            set
            {
                SetU(40, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX3_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadX3_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(140, 2)]
        public float PROP_QuadX3
        {
            get => F(44);
            set
            {
                SetF(44, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadX3_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadX3_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(141, 2)]
        public uint PROP_QuadX3_Hex
        {
            get => U(44);
            set
            {
                SetU(44, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ3_Name)]
        [CustomDescription(aLang.NF_BLKV_QuadZ3_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(150, 2)]
        public float PROP_QuadZ3
        {
            get => F(48);
            set
            {
                SetF(48, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeQuad)]
        [CustomDisplayName(aLang.NF_BLKV_QuadZ3_HexName)]
        [CustomDescription(aLang.NF_BLKV_QuadZ3_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(151, 2)]
        public uint PROP_QuadZ3_Hex
        {
            get => U(48);
            set
            {
                SetU(48, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeCyl)]
        [CustomDisplayName(aLang.NF_BLKV_Radius_Name)]
        [CustomDescription(aLang.NF_BLKV_Radius_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(160, 3)]
        public float PROP_Radius
        {
            get => F(16);
            set
            {
                SetF(16, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeCyl)]
        [CustomDisplayName(aLang.NF_BLKV_Radius_HexName)]
        [CustomDescription(aLang.NF_BLKV_Radius_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(161, 3)]
        public uint PROP_Radius_Hex
        {
            get => U(16);
            set
            {
                SetU(16, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeCyl)]
        [CustomDisplayName(aLang.NF_BLKV_CenterX_Name)]
        [CustomDescription(aLang.NF_BLKV_CenterX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(170, 3)]
        public float PROP_CenterX
        {
            get => F(20);
            set
            {
                SetF(20, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeCyl)]
        [CustomDisplayName(aLang.NF_BLKV_CenterX_HexName)]
        [CustomDescription(aLang.NF_BLKV_CenterX_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(171, 3)]
        public uint PROP_CenterX_Hex
        {
            get => U(20);
            set
            {
                SetU(20, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeCyl)]
        [CustomDisplayName(aLang.NF_BLKV_CenterZ_Name)]
        [CustomDescription(aLang.NF_BLKV_CenterZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(180, 3)]
        public float PROP_CenterZ
        {
            get => F(24);
            set
            {
                SetF(24, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_ShapeCyl)]
        [CustomDisplayName(aLang.NF_BLKV_CenterZ_HexName)]
        [CustomDescription(aLang.NF_BLKV_CenterZ_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(181, 3)]
        public uint PROP_CenterZ_Hex
        {
            get => U(24);
            set
            {
                SetU(24, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

    }
}
