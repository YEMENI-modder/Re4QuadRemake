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
    public class NewAge_SHD_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_SHD_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileSHD?.Lines; } }
        protected override GroupType Group { get { return GroupType.SHD; } }

        public NewAge_SHD_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
        }

        protected override void SetFloatType(bool IsHex)
        {
            ChangePropertyIsBrowsable(nameof(PROP_PositionX), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionX_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionY), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionY_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionZ), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionZ_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_AngleX), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_AngleX_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_AngleY), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_AngleY_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_AngleZ), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_AngleZ_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_ScaleX), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_ScaleX_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_ScaleY), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_ScaleY_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_ScaleZ), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_ScaleZ_Hex), IsHex);
        }

        [CustomCategory(aLang.NF_Cat_Raw)]
        [CustomDisplayName(aLang.NF_SHD_Line_Name)]
        [CustomDescription(aLang.NF_SHD_Line_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, 72);
            set
            {
                if (value == null) return;
                SetA(0, 72, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Position)]
        [CustomDisplayName(aLang.NF_SHD_PositionX_Name)]
        [CustomDescription(aLang.NF_SHD_PositionX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(20, 1)]
        public float PROP_PositionX
        {
            get => F(0);
            set
            {
                SetF(0, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Position)]
        [CustomDisplayName(aLang.NF_SHD_PositionX_HexName)]
        [CustomDescription(aLang.NF_SHD_PositionX_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(21, 1)]
        public uint PROP_PositionX_Hex
        {
            get => U(0);
            set
            {
                SetU(0, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Position)]
        [CustomDisplayName(aLang.NF_SHD_PositionY_Name)]
        [CustomDescription(aLang.NF_SHD_PositionY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(30, 1)]
        public float PROP_PositionY
        {
            get => F(4);
            set
            {
                SetF(4, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Position)]
        [CustomDisplayName(aLang.NF_SHD_PositionY_HexName)]
        [CustomDescription(aLang.NF_SHD_PositionY_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(31, 1)]
        public uint PROP_PositionY_Hex
        {
            get => U(4);
            set
            {
                SetU(4, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Position)]
        [CustomDisplayName(aLang.NF_SHD_PositionZ_Name)]
        [CustomDescription(aLang.NF_SHD_PositionZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(40, 1)]
        public float PROP_PositionZ
        {
            get => F(8);
            set
            {
                SetF(8, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Position)]
        [CustomDisplayName(aLang.NF_SHD_PositionZ_HexName)]
        [CustomDescription(aLang.NF_SHD_PositionZ_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(41, 1)]
        public uint PROP_PositionZ_Hex
        {
            get => U(8);
            set
            {
                SetU(8, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Angle)]
        [CustomDisplayName(aLang.NF_SHD_AngleX_Name)]
        [CustomDescription(aLang.NF_SHD_AngleX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(50, 2)]
        public float PROP_AngleX
        {
            get => F(12);
            set
            {
                SetF(12, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Angle)]
        [CustomDisplayName(aLang.NF_SHD_AngleX_HexName)]
        [CustomDescription(aLang.NF_SHD_AngleX_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(51, 2)]
        public uint PROP_AngleX_Hex
        {
            get => U(12);
            set
            {
                SetU(12, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Angle)]
        [CustomDisplayName(aLang.NF_SHD_AngleY_Name)]
        [CustomDescription(aLang.NF_SHD_AngleY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(60, 2)]
        public float PROP_AngleY
        {
            get => F(16);
            set
            {
                SetF(16, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Angle)]
        [CustomDisplayName(aLang.NF_SHD_AngleY_HexName)]
        [CustomDescription(aLang.NF_SHD_AngleY_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(61, 2)]
        public uint PROP_AngleY_Hex
        {
            get => U(16);
            set
            {
                SetU(16, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Angle)]
        [CustomDisplayName(aLang.NF_SHD_AngleZ_Name)]
        [CustomDescription(aLang.NF_SHD_AngleZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(70, 2)]
        public float PROP_AngleZ
        {
            get => F(20);
            set
            {
                SetF(20, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Angle)]
        [CustomDisplayName(aLang.NF_SHD_AngleZ_HexName)]
        [CustomDescription(aLang.NF_SHD_AngleZ_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(71, 2)]
        public uint PROP_AngleZ_Hex
        {
            get => U(20);
            set
            {
                SetU(20, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Scale)]
        [CustomDisplayName(aLang.NF_SHD_ScaleX_Name)]
        [CustomDescription(aLang.NF_SHD_ScaleX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(80, 3)]
        public float PROP_ScaleX
        {
            get => F(24);
            set
            {
                SetF(24, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Scale)]
        [CustomDisplayName(aLang.NF_SHD_ScaleX_HexName)]
        [CustomDescription(aLang.NF_SHD_ScaleX_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(81, 3)]
        public uint PROP_ScaleX_Hex
        {
            get => U(24);
            set
            {
                SetU(24, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Scale)]
        [CustomDisplayName(aLang.NF_SHD_ScaleY_Name)]
        [CustomDescription(aLang.NF_SHD_ScaleY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(90, 3)]
        public float PROP_ScaleY
        {
            get => F(28);
            set
            {
                SetF(28, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Scale)]
        [CustomDisplayName(aLang.NF_SHD_ScaleY_HexName)]
        [CustomDescription(aLang.NF_SHD_ScaleY_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(91, 3)]
        public uint PROP_ScaleY_Hex
        {
            get => U(28);
            set
            {
                SetU(28, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Scale)]
        [CustomDisplayName(aLang.NF_SHD_ScaleZ_Name)]
        [CustomDescription(aLang.NF_SHD_ScaleZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(100, 3)]
        public float PROP_ScaleZ
        {
            get => F(32);
            set
            {
                SetF(32, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Scale)]
        [CustomDisplayName(aLang.NF_SHD_ScaleZ_HexName)]
        [CustomDescription(aLang.NF_SHD_ScaleZ_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(101, 3)]
        public uint PROP_ScaleZ_Hex
        {
            get => U(32);
            set
            {
                SetU(32, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Model)]
        [CustomDisplayName(aLang.NF_SHD_ModelIndex_Name)]
        [CustomDescription(aLang.NF_SHD_ModelIndex_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(110, 4)]
        public byte PROP_ModelIndex
        {
            get => B(36);
            set
            {
                SetB(36, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Model)]
        [CustomDisplayName(aLang.NF_SHD_TplFileId_Name)]
        [CustomDescription(aLang.NF_SHD_TplFileId_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(120, 4)]
        public byte PROP_TplFileId
        {
            get => B(37);
            set
            {
                SetB(37, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Model)]
        [CustomDisplayName(aLang.NF_SHD_FixedFF_Name)]
        [CustomDescription(aLang.NF_SHD_FixedFF_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(130, 4)]
        public byte PROP_FixedFF
        {
            get => B(38);
            set
            {
                SetB(38, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Model)]
        [CustomDisplayName(aLang.NF_SHD_SmxId_Name)]
        [CustomDescription(aLang.NF_SHD_SmxId_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(140, 4)]
        public byte PROP_SmxId
        {
            get => B(39);
            set
            {
                SetB(39, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.NF_Cat_Model)]
        [CustomDisplayName(aLang.NF_SHD_ObjectStatus_Name)]
        [CustomDescription(aLang.NF_SHD_ObjectStatus_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(150, 4)]
        public uint PROP_ObjectStatus
        {
            get => U(68);
            set
            {
                SetU(68, value);
                updateMethods.UpdateGL();
            }
        }

    }
}
