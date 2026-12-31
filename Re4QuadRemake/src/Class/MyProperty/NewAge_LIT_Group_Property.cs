using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Drawing.Design;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomCollection;


namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    [DefaultProperty(nameof(InternalLineID))]
    public class NewAge_LIT_Group_Property : BaseProperty, IInternalID
    {
        private const GroupType groupType = GroupType.LIT_GROUPS;

        private ushort InternalID = ushort.MaxValue;
        private Re4Version version = Re4Version.NULL;

        private NewAge_LIT_Group_Methods Methods = null;

        public override Type GetClassType()
        {
            return typeof(NewAge_LIT_Group_Property);
        }

        public GroupType GetGroupType()
        {
            return groupType;
        }

        public ushort GetInternalID()
        {
            return InternalID;
        }

        protected override void SetFloatType(bool IsHex)
        {
        }

        private void SetPropertyTexts()
        {
            //Line
            if (version == Re4Version.UHD)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "260"));
            }
            else if (version == Re4Version.V2007PS2)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "100"));
            }
        }

        public NewAge_LIT_Group_Property(NewAge_LIT_Group_Property prop, bool ForMultiSelection = false)
        {
            NewAge_ESE_PropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, ForMultiSelection);
        }

        public NewAge_LIT_Group_Property(ushort InternalID, UpdateMethods updateMethods, NewAge_LIT_Group_Methods Methods, bool ForMultiSelection = false) : base()
        {
            NewAge_ESE_PropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void NewAge_ESE_PropertyConstructor(ushort InternalID, UpdateMethods updateMethods, NewAge_LIT_Group_Methods Methods, bool ForMultiSelection = false)
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            this.Methods = Methods;
            version = Methods.ReturnRe4Version();

            if (!ForMultiSelection)
            {
                SetThis(this);
            }

            SetFloatType(Globals.PropertyGridUseHexFloat);
            SetPropertyTexts();
            UpdateParamVisibility();
        }



        #region Category Ids
        private const int CategoryID_LineArray = 0;
        private const int CategoryID_Order = 1;
        private const int CategoryID_InternalLineID = 2;
        private const int CategoryID_LITP_UnknownData = 200;
        private const int CategoryID_LITP_ScrollLighting = 100;
        private const int CategoryID_LITP_Fog = 101;
        private const int CategoryID_LITP_FocusAndBlur = 102;
        private const int CategoryID_LITP_LightTuning = 103;
        private const int CategoryID_LITP_Scale = 104;
        private const int CategoryID_LITP_Wind = 105;
        private const int CategoryID_LITP_PostProcessing = 106;
        private const int CategoryID_LITP_AmbientColors = 107;
        #endregion


        #region firt propertys

        [CustomCategory(aLang.NewAge_InternalLineIDCategory)]
        [CustomDisplayName(aLang.NewAge_InternalLineIDDisplayName)]
        [CustomDescription(aLang.NewAge_InternalLineIDDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1, CategoryID_InternalLineID)]
        public string InternalLineID { get => GetInternalID().ToString(); }


        [CustomCategory(aLang.NewAge_LineArrayCategory)]
        [CustomDisplayName(aLang.NewAge_LineArrayDisplayName)]
        [CustomDescription(aLang.NewAge_LineArrayDescription)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4, CategoryID_LineArray)]
        public byte[] Line
        {
            get => Methods.ReturnLine(InternalID);
            set
            {
                //2007ps2
                byte[] _set = new byte[100];
                byte[] insert = value.Take(100).ToArray();

                if (version == Re4Version.UHD)
                {
                    _set = new byte[260];
                    insert = value.Take(260).ToArray();
                }

                Line.CopyTo(_set, 0);
                insert.CopyTo(_set, 0);
                _set[0x4] = 0;
                _set[0x5] = 0;
                _set[0x6] = 0;
                _set[0x7] = 0;
                Methods.SetLine(InternalID, _set);

                updateMethods.UpdateMoveObjSelection();
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        #endregion

        #region order

        [CustomCategory(aLang.LIT_Group_Order_Category)]
        [CustomDisplayName(aLang.LIT_Group_GroupOrderID_Ushort_DisplayName)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3, CategoryID_Order)]
        public ushort LIT_Group_GroupOrderID
        {
            get => Methods.GetGroupOrderID(InternalID);
            set
            {
                Methods.SetGroupOrderID(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Group_Order_Category)]
        [CustomDisplayName(aLang.LIT_Group_LIT_GetEntryCountInGroup_Int_DisplayName)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(2, CategoryID_Order)]
        public int LIT_GetEntryCountInGroup
        {
            get => Methods.GetEntryCountInGroup(InternalID);
        }

        #endregion


        #region LIT parameters (merged from the LIT tool)

        [CustomCategory(aLang.LITP_G_Cat_ScrollLighting)]
        [CustomDisplayName(aLang.LITP_G_ScrollColor_Name)]
        [CustomDescription(aLang.LITP_G_ScrollColor_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16384, CategoryID_LITP_ScrollLighting)]
        public byte[] ScrollColor { get => GetBytes(0x0, 3); set { SetBytes(0x0, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_ScrollLighting)]
        [CustomDisplayName(aLang.LITP_G_ScrollAlpha_Name)]
        [CustomDescription(aLang.LITP_G_ScrollAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16484, CategoryID_LITP_ScrollLighting)]
        public byte ScrollAlpha { get => GetB(0x3); set { SetB(0x3, value); } }

        [CustomCategory(aLang.LITP_G_Cat_ScrollLighting)]
        [CustomDisplayName(aLang.LITP_G_LightCount_Name)]
        [CustomDescription(aLang.LITP_G_LightCount_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16584, CategoryID_LITP_ScrollLighting)]
        // Raw bytes 4..7 hold a manual value: 0 = automatic (the number of entries connected to this group, shown here
        // and written by SaveFileLIT); any other value is written to the file as typed.
        public uint LightCount
        {
            get { uint manual = GetU32(0x4); return manual != 0 ? manual : (uint)Methods.GetEntryCountInGroup(InternalID); }
            set { SetU32(0x4, value == (uint)Methods.GetEntryCountInGroup(InternalID) ? 0u : value); }
        }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_FogType_Name)]
        [CustomDescription(aLang.LITP_G_FogType_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16684, CategoryID_LITP_Fog)]
        public byte FogType { get => GetB(0x8); set { SetB(0x8, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LIT_FogType_List_DisplayName)]
        [CustomDescription(aLang.LITP_G_FogType_Desc)]
        [TypeConverter(typeof(LitFogTypeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16685, CategoryID_LITP_Fog)]
        public ByteObjForListBox FogType_ListBox
        {
            get => ListBoxProperty.GetOrHex(ListBoxProperty.LitFogTypeList, GetB(0x8));
            set { SetB(0x8, value.ID); }
        }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_FogStart_Name)]
        [CustomDescription(aLang.LITP_G_FogStart_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16784, CategoryID_LITP_Fog)]
        public float FogStart { get => GetF(0xC); set { SetF(0xC, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_FogEnd_Name)]
        [CustomDescription(aLang.LITP_G_FogEnd_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16884, CategoryID_LITP_Fog)]
        public float FogEnd { get => GetF(0x10); set { SetF(0x10, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_FogColor_Name)]
        [CustomDescription(aLang.LITP_G_FogColor_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16984, CategoryID_LITP_Fog)]
        public byte[] FogColor { get => GetBytes(0x14, 3); set { SetBytes(0x14, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_FogAlpha_Name)]
        [CustomDescription(aLang.LITP_G_FogAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17084, CategoryID_LITP_Fog)]
        public byte FogAlpha { get => GetB(0x17); set { SetB(0x17, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_MirrorFogType_Name)]
        [CustomDescription(aLang.LITP_G_MirrorFogType_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17184, CategoryID_LITP_Fog)]
        public byte MirrorFogType { get => GetB(0x18); set { SetB(0x18, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LIT_MirrorFogType_List_DisplayName)]
        [CustomDescription(aLang.LITP_G_MirrorFogType_Desc)]
        [TypeConverter(typeof(LitFogTypeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17185, CategoryID_LITP_Fog)]
        public ByteObjForListBox MirrorFogType_ListBox
        {
            get => ListBoxProperty.GetOrHex(ListBoxProperty.LitFogTypeList, GetB(0x18));
            set { SetB(0x18, value.ID); }
        }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_MirrorFogStart_Name)]
        [CustomDescription(aLang.LITP_G_MirrorFogStart_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17284, CategoryID_LITP_Fog)]
        public float MirrorFogStart { get => GetF(0x1C); set { SetF(0x1C, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_MirrorFogEnd_Name)]
        [CustomDescription(aLang.LITP_G_MirrorFogEnd_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17384, CategoryID_LITP_Fog)]
        public float MirrorFogEnd { get => GetF(0x20); set { SetF(0x20, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_MirrorFogColor_Name)]
        [CustomDescription(aLang.LITP_G_MirrorFogColor_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17484, CategoryID_LITP_Fog)]
        public byte[] MirrorFogColor { get => GetBytes(0x24, 3); set { SetBytes(0x24, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_Fog)]
        [CustomDisplayName(aLang.LITP_G_MirrorFogAlpha_Name)]
        [CustomDescription(aLang.LITP_G_MirrorFogAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17584, CategoryID_LITP_Fog)]
        public byte MirrorFogAlpha { get => GetB(0x27); set { SetB(0x27, value); } }

        [CustomCategory(aLang.LITP_G_Cat_FocusAndBlur)]
        [CustomDisplayName(aLang.LITP_G_FocusDistance_Name)]
        [CustomDescription(aLang.LITP_G_FocusDistance_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17684, CategoryID_LITP_FocusAndBlur)]
        public uint FocusDistance { get => GetU32(0x28); set { SetU32(0x28, value); } }

        [CustomCategory(aLang.LITP_G_Cat_FocusAndBlur)]
        [CustomDisplayName(aLang.LITP_G_FocusLevel_Name)]
        [CustomDescription(aLang.LITP_G_FocusLevel_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17784, CategoryID_LITP_FocusAndBlur)]
        public byte FocusLevel { get => GetB(0x2D); set { SetB(0x2D, value); } }

        [CustomCategory(aLang.LITP_G_Cat_FocusAndBlur)]
        [CustomDisplayName(aLang.LITP_G_FocusMode_Name)]
        [CustomDescription(aLang.LITP_G_FocusMode_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17884, CategoryID_LITP_FocusAndBlur)]
        public byte FocusMode { get => GetB(0x2E); set { SetB(0x2E, value); } }

        [CustomCategory(aLang.LITP_G_Cat_FocusAndBlur)]
        [CustomDisplayName(aLang.LITP_G_BlurRate_Name)]
        [CustomDescription(aLang.LITP_G_BlurRate_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17984, CategoryID_LITP_FocusAndBlur)]
        public byte BlurRate { get => GetB(0x2F); set { SetB(0x2F, value); } }

        [CustomCategory(aLang.LITP_G_Cat_LightTuning)]
        [CustomDisplayName(aLang.LITP_G_TuningTarget_Name)]
        [CustomDescription(aLang.LITP_G_TuningTarget_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18084, CategoryID_LITP_LightTuning)]
        public byte TuningTarget { get => GetB(0x30); set { SetB(0x30, value); } }

        [CustomCategory(aLang.LITP_G_Cat_LightTuning)]
        [CustomDisplayName(aLang.LITP_G_TuningLight_Name)]
        [CustomDescription(aLang.LITP_G_TuningLight_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18184, CategoryID_LITP_LightTuning)]
        public byte[] TuningLight { get => GetBytes(0x34, 3); set { SetBytes(0x34, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_LightTuning)]
        [CustomDisplayName(aLang.LITP_G_TuningAmbient_Name)]
        [CustomDescription(aLang.LITP_G_TuningAmbient_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18284, CategoryID_LITP_LightTuning)]
        public byte[] TuningAmbient { get => GetBytes(0x38, 3); set { SetBytes(0x38, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_LightTuning)]
        [CustomDisplayName(aLang.LITP_G_TuningEffect_Name)]
        [CustomDescription(aLang.LITP_G_TuningEffect_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18384, CategoryID_LITP_LightTuning)]
        public byte[] TuningEffect { get => GetBytes(0x3C, 3); set { SetBytes(0x3C, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_Scale)]
        [CustomDisplayName(aLang.LITP_G_ModelTevScale_Name)]
        [CustomDescription(aLang.LITP_G_ModelTevScale_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18484, CategoryID_LITP_Scale)]
        public byte ModelTevScale { get => GetB(0x40); set { SetB(0x40, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Scale)]
        [CustomDisplayName(aLang.LITP_G_PlayerTevScale_Name)]
        [CustomDescription(aLang.LITP_G_PlayerTevScale_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18584, CategoryID_LITP_Scale)]
        public byte PlayerTevScale { get => GetB(0x41); set { SetB(0x41, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Scale)]
        [CustomDisplayName(aLang.LITP_G_FarPlay_Name)]
        [CustomDescription(aLang.LITP_G_FarPlay_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18684, CategoryID_LITP_Scale)]
        public float FarPlay { get => GetF(0x44); set { SetF(0x44, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Scale)]
        [CustomDisplayName(aLang.LITP_G_Hokan_Name)]
        [CustomDescription(aLang.LITP_G_Hokan_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18784, CategoryID_LITP_Scale)]
        public byte Hokan { get => GetB(0x48); set { SetB(0x48, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Wind)]
        [CustomDisplayName(aLang.LITP_G_WindDirection_Name)]
        [CustomDescription(aLang.LITP_G_WindDirection_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18884, CategoryID_LITP_Wind)]
        public byte WindDirection { get => GetB(0xEC); set { SetB(0xEC, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Wind)]
        [CustomDisplayName(aLang.LITP_G_WindPower_Name)]
        [CustomDescription(aLang.LITP_G_WindPower_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18984, CategoryID_LITP_Wind)]
        public byte WindPower { get => GetB(0xED); set { SetB(0xED, value); } }

        [CustomCategory(aLang.LITP_G_Cat_Wind)]
        [CustomDisplayName(aLang.LITP_G_WindFrequency_Name)]
        [CustomDescription(aLang.LITP_G_WindFrequency_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19084, CategoryID_LITP_Wind)]
        public byte WindFrequency { get => GetB(0xEE); set { SetB(0xEE, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_BlurType_Name)]
        [CustomDescription(aLang.LITP_G_BlurType_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19184, CategoryID_LITP_PostProcessing)]
        public byte BlurType { get => GetB(0xF0); set { SetB(0xF0, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_BlurPower_Name)]
        [CustomDescription(aLang.LITP_G_BlurPower_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19284, CategoryID_LITP_PostProcessing)]
        public byte BlurPower { get => GetB(0xF1); set { SetB(0xF1, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_MinLod_Name)]
        [CustomDescription(aLang.LITP_G_MinLod_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19384, CategoryID_LITP_PostProcessing)]
        public byte MinLod { get => GetB(0xF2); set { SetB(0xF2, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_MaxLod_Name)]
        [CustomDescription(aLang.LITP_G_MaxLod_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19484, CategoryID_LITP_PostProcessing)]
        public byte MaxLod { get => GetB(0xF3); set { SetB(0xF3, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_Aniso_Name)]
        [CustomDescription(aLang.LITP_G_Aniso_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19584, CategoryID_LITP_PostProcessing)]
        public byte Aniso { get => GetB(0xF4); set { SetB(0xF4, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_ContrastLevel_Name)]
        [CustomDescription(aLang.LITP_G_ContrastLevel_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19684, CategoryID_LITP_PostProcessing)]
        public byte ContrastLevel { get => GetB(0xF5); set { SetB(0xF5, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_ContrastPower_Name)]
        [CustomDescription(aLang.LITP_G_ContrastPower_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19784, CategoryID_LITP_PostProcessing)]
        public byte ContrastPower { get => GetB(0xF6); set { SetB(0xF6, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_ContrastBias_Name)]
        [CustomDescription(aLang.LITP_G_ContrastBias_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19884, CategoryID_LITP_PostProcessing)]
        public byte ContrastBias { get => GetB(0xF7); set { SetB(0xF7, value); } }

        [CustomCategory(aLang.LITP_G_Cat_PostProcessing)]
        [CustomDisplayName(aLang.LITP_G_LodBias_Name)]
        [CustomDescription(aLang.LITP_G_LodBias_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19984, CategoryID_LITP_PostProcessing)]
        public byte LodBias { get => GetB(0xF8); set { SetB(0xF8, value); } }

        [CustomCategory(aLang.LITP_G_Cat_AmbientColors)]
        [CustomDisplayName(aLang.LITP_G_AmbientEm_Name)]
        [CustomDescription(aLang.LITP_G_AmbientEm_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20084, CategoryID_LITP_AmbientColors)]
        public byte[] AmbientEm { get => GetBytes(0xFC, 3); set { SetBytes(0xFC, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_AmbientColors)]
        [CustomDisplayName(aLang.LITP_G_AmbientEmAlpha_Name)]
        [CustomDescription(aLang.LITP_G_AmbientEmAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20184, CategoryID_LITP_AmbientColors)]
        public byte AmbientEmAlpha { get => GetB(0xFF); set { SetB(0xFF, value); } }

        [CustomCategory(aLang.LITP_G_Cat_AmbientColors)]
        [CustomDisplayName(aLang.LITP_G_AmbientEsp_Name)]
        [CustomDescription(aLang.LITP_G_AmbientEsp_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20284, CategoryID_LITP_AmbientColors)]
        public byte[] AmbientEsp { get => GetBytes(0x100, 3); set { SetBytes(0x100, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_AmbientColors)]
        [CustomDisplayName(aLang.LITP_G_AmbientEspAlpha_Name)]
        [CustomDescription(aLang.LITP_G_AmbientEspAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20384, CategoryID_LITP_AmbientColors)]
        public byte AmbientEspAlpha { get => GetB(0x103); set { SetB(0x103, value); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_Pad09_Name)]
        [CustomDescription(aLang.LITP_G_U_Pad09_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16384, CategoryID_LITP_UnknownData)]
        public byte[] U_Pad09 { get => GetBytes(0x9, 3); set { SetBytes(0x9, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_Pad19_Name)]
        [CustomDescription(aLang.LITP_G_U_Pad19_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16484, CategoryID_LITP_UnknownData)]
        public byte[] U_Pad19 { get => GetBytes(0x19, 3); set { SetBytes(0x19, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_Pad31_Name)]
        [CustomDescription(aLang.LITP_G_U_Pad31_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16584, CategoryID_LITP_UnknownData)]
        public byte[] U_Pad31 { get => GetBytes(0x31, 3); set { SetBytes(0x31, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_TuneLightAlpha_Name)]
        [CustomDescription(aLang.LITP_G_U_TuneLightAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16684, CategoryID_LITP_UnknownData)]
        public byte U_TuneLightAlpha { get => GetB(0x37); set { SetB(0x37, value); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_TuneAmbAlpha_Name)]
        [CustomDescription(aLang.LITP_G_U_TuneAmbAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16784, CategoryID_LITP_UnknownData)]
        public byte U_TuneAmbAlpha { get => GetB(0x3B); set { SetB(0x3B, value); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_TuneEspAlpha_Name)]
        [CustomDescription(aLang.LITP_G_U_TuneEspAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16884, CategoryID_LITP_UnknownData)]
        public byte U_TuneEspAlpha { get => GetB(0x3F); set { SetB(0x3F, value); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_Pad42_Name)]
        [CustomDescription(aLang.LITP_G_U_Pad42_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16984, CategoryID_LITP_UnknownData)]
        public byte[] U_Pad42 { get => GetBytes(0x42, 2); set { SetBytes(0x42, GetNewByteArrayValue(value), 2); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_Block49_Name)]
        [CustomDescription(aLang.LITP_G_U_Block49_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17084, CategoryID_LITP_UnknownData)]
        public byte[] U_Block49 { get => GetBytes(0x49, 163); set { SetBytes(0x49, GetNewByteArrayValue(value), 163); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_PadEF_Name)]
        [CustomDescription(aLang.LITP_G_U_PadEF_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17184, CategoryID_LITP_UnknownData)]
        public byte U_PadEF { get => GetB(0xEF); set { SetB(0xEF, value); } }

        [CustomCategory(aLang.LITP_G_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_G_U_PadF9_Name)]
        [CustomDescription(aLang.LITP_G_U_PadF9_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17284, CategoryID_LITP_UnknownData)]
        public byte[] U_PadF9 { get => GetBytes(0xF9, 3); set { SetBytes(0xF9, GetNewByteArrayValue(value), 3); } }

        #endregion

        /// <summary>The LIT tool parameters use the UHD 260 byte layout; the PS2 (100 byte) group does not have them.</summary>
        private void UpdateParamVisibility()
        {
            if (version == Re4Version.UHD) { return; }
            ChangePropertyIsBrowsable(nameof(U_Pad09), false);
            ChangePropertyIsBrowsable(nameof(U_Pad19), false);
            ChangePropertyIsBrowsable(nameof(U_Pad31), false);
            ChangePropertyIsBrowsable(nameof(U_TuneLightAlpha), false);
            ChangePropertyIsBrowsable(nameof(U_TuneAmbAlpha), false);
            ChangePropertyIsBrowsable(nameof(U_TuneEspAlpha), false);
            ChangePropertyIsBrowsable(nameof(U_Pad42), false);
            ChangePropertyIsBrowsable(nameof(U_Block49), false);
            ChangePropertyIsBrowsable(nameof(U_PadEF), false);
            ChangePropertyIsBrowsable(nameof(U_PadF9), false);
            ChangePropertyIsBrowsable(nameof(ScrollColor), false);
            ChangePropertyIsBrowsable(nameof(ScrollAlpha), false);
            ChangePropertyIsBrowsable(nameof(LightCount), false);
            ChangePropertyIsBrowsable(nameof(FogType), false);
            ChangePropertyIsBrowsable(nameof(FogStart), false);
            ChangePropertyIsBrowsable(nameof(FogEnd), false);
            ChangePropertyIsBrowsable(nameof(FogColor), false);
            ChangePropertyIsBrowsable(nameof(FogAlpha), false);
            ChangePropertyIsBrowsable(nameof(MirrorFogType), false);
            ChangePropertyIsBrowsable(nameof(MirrorFogStart), false);
            ChangePropertyIsBrowsable(nameof(MirrorFogEnd), false);
            ChangePropertyIsBrowsable(nameof(MirrorFogColor), false);
            ChangePropertyIsBrowsable(nameof(MirrorFogAlpha), false);
            ChangePropertyIsBrowsable(nameof(FocusDistance), false);
            ChangePropertyIsBrowsable(nameof(FocusLevel), false);
            ChangePropertyIsBrowsable(nameof(FocusMode), false);
            ChangePropertyIsBrowsable(nameof(BlurRate), false);
            ChangePropertyIsBrowsable(nameof(TuningTarget), false);
            ChangePropertyIsBrowsable(nameof(TuningLight), false);
            ChangePropertyIsBrowsable(nameof(TuningAmbient), false);
            ChangePropertyIsBrowsable(nameof(TuningEffect), false);
            ChangePropertyIsBrowsable(nameof(ModelTevScale), false);
            ChangePropertyIsBrowsable(nameof(PlayerTevScale), false);
            ChangePropertyIsBrowsable(nameof(FarPlay), false);
            ChangePropertyIsBrowsable(nameof(Hokan), false);
            ChangePropertyIsBrowsable(nameof(WindDirection), false);
            ChangePropertyIsBrowsable(nameof(WindPower), false);
            ChangePropertyIsBrowsable(nameof(WindFrequency), false);
            ChangePropertyIsBrowsable(nameof(BlurType), false);
            ChangePropertyIsBrowsable(nameof(BlurPower), false);
            ChangePropertyIsBrowsable(nameof(MinLod), false);
            ChangePropertyIsBrowsable(nameof(MaxLod), false);
            ChangePropertyIsBrowsable(nameof(Aniso), false);
            ChangePropertyIsBrowsable(nameof(ContrastLevel), false);
            ChangePropertyIsBrowsable(nameof(ContrastPower), false);
            ChangePropertyIsBrowsable(nameof(ContrastBias), false);
            ChangePropertyIsBrowsable(nameof(LodBias), false);
            ChangePropertyIsBrowsable(nameof(AmbientEm), false);
            ChangePropertyIsBrowsable(nameof(AmbientEmAlpha), false);
            ChangePropertyIsBrowsable(nameof(AmbientEsp), false);
            ChangePropertyIsBrowsable(nameof(AmbientEspAlpha), false);
        }

        #region raw access (LIT parameters)

        private byte[] RawLine() { return Methods.ReturnLine(InternalID); }
        private byte GetB(int o) { return RawLine()[o]; }
        private void PutRaw(int o, byte[] data)
        {
            byte[] l = RawLine();
            Array.Copy(data, 0, l, o, data.Length);
            Methods.SetLine(InternalID, l);
            updateMethods.UpdateGL();
        }
        private void SetB(int o, byte v) { PutRaw(o, new byte[] { v }); }
        private float GetF(int o) { return BitConverter.ToSingle(RawLine(), o); }
        private void SetF(int o, float v) { PutRaw(o, BitConverter.GetBytes(v)); }
        private ushort GetU16(int o) { return BitConverter.ToUInt16(RawLine(), o); }
        private void SetU16(int o, ushort v) { PutRaw(o, BitConverter.GetBytes(v)); }
        private uint GetU32(int o) { return BitConverter.ToUInt32(RawLine(), o); }
        private void SetU32(int o, uint v) { PutRaw(o, BitConverter.GetBytes(v)); }
        private byte[] GetBytes(int o, int n) { byte[] r = new byte[n]; Array.Copy(RawLine(), o, r, 0, n); return r; }
        private void SetBytes(int o, byte[] v, int n)
        {
            if (v == null || v.Length < n) return;
            byte[] d = new byte[n]; Array.Copy(v, d, n); PutRaw(o, d);
        }

        #endregion
    }
}
