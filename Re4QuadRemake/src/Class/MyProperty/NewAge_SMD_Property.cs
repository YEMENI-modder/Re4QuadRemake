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
    /// <summary>Property grid of one SMD line: edits the raw 0x48 line bytes (see File_SMD_Group for the layout).</summary>
    [DefaultProperty(nameof(Line))]
    public class NewAge_SMD_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_SMD_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileSMD?.Lines; } }
        protected override GroupType Group { get { return GroupType.SMD; } }

        public NewAge_SMD_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
        }

        protected override void SetFloatType(bool IsHex) { }

        [CustomCategory(aLang.SMD_CatRaw), CustomDisplayName(aLang.SMD_Line_DisplayName), CustomDescription(aLang.SMD_Line_Description)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, File_SMD_Group.EntrySize);
            set
            {
                if (value == null) return;
                SetA(0, File_SMD_Group.EntrySize, value);
                updateMethods.UpdatePropertyGrid();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.SMD_CatPosition), CustomDisplayName(aLang.SMD_PositionX_DisplayName), CustomDescription(aLang.SMD_Position_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(40, 3)]
        public float PROP_PositionX
        {
            get => F(0x00);
            set { SetF(0x00, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatPosition), CustomDisplayName(aLang.SMD_PositionY_DisplayName), CustomDescription(aLang.SMD_Position_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(41, 3)]
        public float PROP_PositionY
        {
            get => F(0x04);
            set { SetF(0x04, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatPosition), CustomDisplayName(aLang.SMD_PositionZ_DisplayName), CustomDescription(aLang.SMD_Position_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(42, 3)]
        public float PROP_PositionZ
        {
            get => F(0x08);
            set { SetF(0x08, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatAngle), CustomDisplayName(aLang.SMD_AngleX_DisplayName), CustomDescription(aLang.SMD_Angle_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(50, 4)]
        public float PROP_AngleX
        {
            get => F(0x0C);
            set { SetF(0x0C, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatAngle), CustomDisplayName(aLang.SMD_AngleY_DisplayName), CustomDescription(aLang.SMD_Angle_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(51, 4)]
        public float PROP_AngleY
        {
            get => F(0x10);
            set { SetF(0x10, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatAngle), CustomDisplayName(aLang.SMD_AngleZ_DisplayName), CustomDescription(aLang.SMD_Angle_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(52, 4)]
        public float PROP_AngleZ
        {
            get => F(0x14);
            set { SetF(0x14, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatScale), CustomDisplayName(aLang.SMD_ScaleX_DisplayName), CustomDescription(aLang.SMD_Scale_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(60, 5)]
        public float PROP_ScaleX
        {
            get => F(0x18);
            set { SetF(0x18, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatScale), CustomDisplayName(aLang.SMD_ScaleY_DisplayName), CustomDescription(aLang.SMD_Scale_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(61, 5)]
        public float PROP_ScaleY
        {
            get => F(0x1C);
            set { SetF(0x1C, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatScale), CustomDisplayName(aLang.SMD_ScaleZ_DisplayName), CustomDescription(aLang.SMD_Scale_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(62, 5)]
        public float PROP_ScaleZ
        {
            get => F(0x20);
            set { SetF(0x20, value); updateMethods.UpdateOrbitCamera(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatModel), CustomDisplayName(aLang.SMD_BinId_DisplayName), CustomDescription(aLang.SMD_BinId_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(20, 1)]
        public byte PROP_BinID
        {
            get => B(File_SMD_Group.OffBin);
            set { SetB(File_SMD_Group.OffBin, value); updateMethods.UpdatePropertyGrid(); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatModel), CustomDisplayName(aLang.SMD_TplId_DisplayName), CustomDescription(aLang.SMD_TplId_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(21, 1)]
        public byte PROP_TplID
        {
            get => B(File_SMD_Group.OffTpl);
            set { SetB(File_SMD_Group.OffTpl, value); updateMethods.UpdatePropertyGrid(); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatModel), CustomDisplayName(aLang.SMD_MotionId_DisplayName), CustomDescription(aLang.SMD_MotionId_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(22, 1)]
        public byte PROP_MotionID
        {
            get => B(File_SMD_Group.OffMotion);
            set { SetB(File_SMD_Group.OffMotion, value); updateMethods.UpdatePropertyGrid(); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatModel), CustomDisplayName(aLang.SMD_SmxId_DisplayName), CustomDescription(aLang.SMD_SmxId_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(23, 1)]
        public byte PROP_SmxId
        {
            get => B(File_SMD_Group.OffSmx);
            set { SetB(File_SMD_Group.OffSmx, value); updateMethods.UpdatePropertyGrid(); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatModel), CustomDisplayName(aLang.SMD_Type_DisplayName), CustomDescription(aLang.SMD_Type_Description)]
        [TypeConverter(typeof(SMD_TypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(24, 1)]
        public byte PROP_Mode
        {
            get => B(File_SMD_Group.OffType);
            set { SetB(File_SMD_Group.OffType, value); updateMethods.UpdatePropertyGrid(); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatModel), CustomDisplayName(aLang.SMD_Info_DisplayName), CustomDescription(aLang.SMD_Info_Description)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(25, 1)]
        public string PROP_ModelInfo
        {
            get
            {
                File_SMD_Group file = DataBase.FileSMD;
                Map.SmdMesh mesh = file == null ? null : SmdEditor.MeshOf(file.GetModel(InternalID));
                if (mesh == null) return Lang.GetAttributeText(aLang.SMD_Info_None);
                return string.Format(Lang.GetAttributeText(aLang.SMD_Info_Text), mesh.TriangleCount, mesh.Parts.Count, System.Linq.Enumerable.Count(Map.MapTools.UsersOf(file, file.GetModelNumber(InternalID))));
            }
        }

        [CustomCategory(aLang.SMD_CatUnused), CustomDisplayName(aLang.SMD_Unused1_DisplayName), CustomDescription(aLang.SMD_Unused_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(31, 2)]
        public byte PROP_StateUnknown1
        {
            get => B(0x45);
            set { SetB(0x45, value); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatUnused), CustomDisplayName(aLang.SMD_Unused2_DisplayName), CustomDescription(aLang.SMD_Unused_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(32, 2)]
        public byte PROP_StateUnknown2
        {
            get => B(0x46);
            set { SetB(0x46, value); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }

        [CustomCategory(aLang.SMD_CatUnused), CustomDisplayName(aLang.SMD_Unused3_DisplayName), CustomDescription(aLang.SMD_Unused_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(33, 2)]
        public byte PROP_StateUnknown3
        {
            get => B(0x47);
            set { SetB(0x47, value); updateMethods.UpdateTreeViewObjs(); updateMethods.UpdateGL(); }
        }
    }
}
