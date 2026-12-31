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
    public class NewAge_LIT_Entry_Property : BaseProperty, IInternalID
    {
        private const GroupType groupType = GroupType.LIT_ENTRYS;

        private ushort InternalID = ushort.MaxValue;
        private Re4Version version = Re4Version.NULL;

        private NewAge_LIT_Entry_Methods Methods = null;

        public override Type GetClassType()
        {
            return typeof(NewAge_LIT_Entry_Property);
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
            ChangePropertyIsBrowsable(nameof(LIT_RangeRadius), !IsHex);
            ChangePropertyIsBrowsable(nameof(LIT_Intensity), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionX), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionY), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionZ), !IsHex);
            ChangePropertyIsBrowsable(nameof(LIT_RangeRadius_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(LIT_Intensity_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionX_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionY_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionZ_Hex), IsHex);
        }

        void SetPropertyId()
        {
            if (version == Re4Version.V2007PS2)
            {
                ChangePropertyId(nameof(PROP_PositionX), 0x1000);
                ChangePropertyId(nameof(PROP_PositionY), 0x1400);
                ChangePropertyId(nameof(PROP_PositionZ), 0x1800);
                ChangePropertyId(nameof(PROP_PositionX_Hex), 0x1001);
                ChangePropertyId(nameof(PROP_PositionY_Hex), 0x1401);
                ChangePropertyId(nameof(PROP_PositionZ_Hex), 0x1801);
                ChangePropertyId(nameof(LIT_RangeRadius), 0x0400);
                ChangePropertyId(nameof(LIT_RangeRadius_Hex), 0x0401);
                ChangePropertyId(nameof(LIT_ColorRGB), 0x0800);
                ChangePropertyId(nameof(LIT_ColorAlfa), 0x0B00);
                ChangePropertyId(nameof(LIT_Intensity), 0x0C00);
                ChangePropertyId(nameof(LIT_Intensity_Hex), 0x0C01);
            }
            else
            {
                ChangePropertyId(nameof(PROP_PositionX), 0x0400);
                ChangePropertyId(nameof(PROP_PositionY), 0x0800);
                ChangePropertyId(nameof(PROP_PositionZ), 0x0C00);
                ChangePropertyId(nameof(PROP_PositionX_Hex), 0x0401);
                ChangePropertyId(nameof(PROP_PositionY_Hex), 0x0801);
                ChangePropertyId(nameof(PROP_PositionZ_Hex), 0x0C01);
                ChangePropertyId(nameof(LIT_RangeRadius), 0x1000);
                ChangePropertyId(nameof(LIT_RangeRadius_Hex), 0x1001);
                ChangePropertyId(nameof(LIT_ColorRGB), 0x1400);
                ChangePropertyId(nameof(LIT_ColorAlfa), 0x1700);
                ChangePropertyId(nameof(LIT_Intensity), 0x1800);
                ChangePropertyId(nameof(LIT_Intensity_Hex), 0x1801);
            }
        }

        private void SetPropertyTexts()
        {
            //Line
            if (version == Re4Version.UHD)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "300"));
            }
            else if (version == Re4Version.V2007PS2)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "112"));
            }
        }

        public NewAge_LIT_Entry_Property(NewAge_LIT_Entry_Property prop, bool ForMultiSelection = false)
        {
            NewAge_ESE_PropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, ForMultiSelection);
        }

        public NewAge_LIT_Entry_Property(ushort InternalID, UpdateMethods updateMethods, NewAge_LIT_Entry_Methods Methods, bool ForMultiSelection = false) : base()
        {
            NewAge_ESE_PropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void NewAge_ESE_PropertyConstructor(ushort InternalID, UpdateMethods updateMethods, NewAge_LIT_Entry_Methods Methods, bool ForMultiSelection = false)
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
            SetPropertyId();
            SetPropertyTexts();
            UpdateParamVisibility();
        }



        #region Category Ids
        private const int CategoryID_InternalLineID = 0;
        private const int CategoryID_Order = 1;
        private const int CategoryID_LineArray = 2;
        private const int CategoryID_LIT_Light_Metadata = 3;
        private const int CategoryID_LIT_Light_Definition = 4;
        private const int CategoryID_LIT_Object_Settings = 5;
        private const int CategoryID_LITP_UnknownData = 200;
        private const int CategoryID_LITP_LightTypeParameters = 100;
        private const int CategoryID_LITP_LightAttributeParameters = 101;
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
                if (value == null) return;

                //2007ps2
                byte[] _set = new byte[112];
                byte[] insert = value.Take(112).ToArray();

                if (version == Re4Version.UHD)
                {
                    _set = new byte[300];
                    insert = value.Take(300).ToArray();
                }

                byte[] current = Methods.ReturnLine(InternalID) ?? new byte[_set.Length];
                current.CopyTo(_set, 0);
                insert.CopyTo(_set, 0);
                Methods.SetLine(InternalID, _set);

                updateMethods.UpdateMoveObjSelection();
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        #endregion

        #region CategoryID_LIT_Light_Metadata

        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Format_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0000, CategoryID_LIT_Light_Metadata)]
        public byte LIT_0x00
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x00);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x00, value);
            }
        }

        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Type_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0100, CategoryID_LIT_Light_Metadata)]
        public byte LIT_0x01
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x01);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x01, value);
                UpdateParamVisibility();
            }
        }

        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Type_List_DisplayName)]
        [TypeConverter(typeof(LitLightTypeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0101, CategoryID_LIT_Light_Metadata)]
        public ByteObjForListBox LIT_0x01_ListBox
        {
            get => ListBoxProperty.GetOrHex(ListBoxProperty.LitLightTypeList, Methods.ReturnByteFromPosition(InternalID, 0x01));
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x01, value.ID);
                UpdateParamVisibility();
            }
        }

        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Attributes_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0200, CategoryID_LIT_Light_Metadata)]
        public byte LIT_0x02
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x02);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x02, value);
                UpdateParamVisibility();
            }
        }

        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Attributes_List_DisplayName)]
        [TypeConverter(typeof(LitLightAttributeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0201, CategoryID_LIT_Light_Metadata)]
        public ByteObjForListBox LIT_0x02_ListBox
        {
            get => ListBoxProperty.GetOrHex(ListBoxProperty.LitLightAttributeList, Methods.ReturnByteFromPosition(InternalID, 0x02));
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x02, value.ID);
                UpdateParamVisibility();
            }
        }


        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Mask_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0300, CategoryID_LIT_Light_Metadata)]
        public byte LIT_0x03
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x03);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x03, value);
            }
        }

        [CustomCategory(aLang.LIT_Light_Metadata_Category)]
        [CustomDisplayName(aLang.LIT_Light_Mask_List_DisplayName)]
        [CustomDescription(aLang.LIT_Light_Mask_List_Description)]
        [TypeConverter(typeof(LightMaskGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0301, CategoryID_LIT_Light_Metadata)]
        public ByteObjForListBox LIT_0x03_ListBox
        {
            get => ListBoxProperty.LightMaskList[Methods.ReturnByteFromPosition(InternalID, 0x03)];
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x03, value.ID);
            }
        }

        #endregion

        #region LIT_Light_Definition_Category

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_PositionX_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(100, CategoryID_LIT_Light_Definition)]
        public float PROP_PositionX
        {
            get => Methods.ReturnPositionX(InternalID);
            set
            {
                Methods.SetPositionX(InternalID, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_PositionY_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(200, CategoryID_LIT_Light_Definition)]
        public float PROP_PositionY
        {
            get => Methods.ReturnPositionY(InternalID);
            set
            {
                Methods.SetPositionY(InternalID, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }


        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_PositionZ_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(300, CategoryID_LIT_Light_Definition)]
        public float PROP_PositionZ
        {
            get => Methods.ReturnPositionZ(InternalID);
            set
            {
                Methods.SetPositionZ(InternalID, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_PositionX_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(101, CategoryID_LIT_Light_Definition)]
        public uint PROP_PositionX_Hex
        {
            get => Methods.ReturnPositionX_Hex(InternalID);
            set
            {
                Methods.SetPositionX_Hex(InternalID, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_PositionY_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(201, CategoryID_LIT_Light_Definition)]
        public uint PROP_PositionY_Hex
        {
            get => Methods.ReturnPositionY_Hex(InternalID);
            set
            {
                Methods.SetPositionY_Hex(InternalID, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_PositionZ_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(301, CategoryID_LIT_Light_Definition)]
        public uint PROP_PositionZ_Hex
        {
            get => Methods.ReturnPositionZ_Hex(InternalID);
            set
            {
                Methods.SetPositionZ_Hex(InternalID, value);
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_RangeRadius_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(400, CategoryID_LIT_Light_Definition)]
        public float LIT_RangeRadius
        {
            get => Methods.ReturnRangeRadius(InternalID);
            set
            {
                Methods.SetRangeRadius(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_RangeRadius_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(401, CategoryID_LIT_Light_Definition)]
        public uint LIT_RangeRadius_Hex
        {
            get => Methods.ReturnRangeRadius_Hex(InternalID);
            set
            {
                Methods.SetRangeRadius_Hex(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_ColorRGB_ByteArray3_DisplayName)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(500, CategoryID_LIT_Light_Definition)]
        public byte[] LIT_ColorRGB
        {
            get => Methods.ReturnColorRGB(InternalID);
            set
            {
                Methods.SetColorRGB(InternalID, GetNewByteArrayValue(value));
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_ColorAlfa_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(600, CategoryID_LIT_Light_Definition)]
        public byte LIT_ColorAlfa
        {
            get => Methods.ReturnColorAlfa(InternalID);
            set
            {
                Methods.SetColorAlfa(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_Intensity_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(700, CategoryID_LIT_Light_Definition)]
        public float LIT_Intensity
        {
            get => Methods.ReturnIntensity(InternalID);
            set
            {
                Methods.SetIntensity(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Light_Definition_Category)]
        [CustomDisplayName(aLang.LIT_Intensity_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(701, CategoryID_LIT_Light_Definition)]
        public uint LIT_Intensity_Hex
        {
            get => Methods.ReturnIntensity_Hex(InternalID);
            set
            {
                Methods.SetIntensity_Hex(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        #endregion

        #region CategoryID_LIT_Object_Settings

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_Parent_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1000, CategoryID_LIT_Object_Settings)]
        public byte LIT_0x1C
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1C);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1C, value);
                UpdateParentIdVisibility();
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_Parent_List_DisplayName)]
        [TypeConverter(typeof(LitParentGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x1001, CategoryID_LIT_Object_Settings)]
        public ByteObjForListBox LIT_0x1C_ListBox
        {
            get => ListBoxProperty.GetOrHex(ListBoxProperty.LitParentList, Methods.ReturnByteFromPosition(InternalID, 0x1C));
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1C, value.ID);
                UpdateParentIdVisibility();
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_Subgroup_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1100, CategoryID_LIT_Object_Settings)]
        public byte LIT_0x1D
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1D);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1D, value);
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_Flag_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1200, CategoryID_LIT_Object_Settings)]
        public byte LIT_0x1E
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1E);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1E, value);
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_Priority_Byte_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1300, CategoryID_LIT_Object_Settings)]
        public byte LIT_0x1F
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1F);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1F, value);
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_ParentID_Ushort_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1400, CategoryID_LIT_Object_Settings)]
        public ushort LIT_0x20
        {
            get => Methods.ReturnUshortFromPosition(InternalID, 0x20);
            set
            {
                Methods.SetUshortFromPosition(InternalID, 0x20, value);
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_ParentID_List_DisplayName)]
        [CustomDescription(aLang.LIT_ParentID_List_Description)]
        [TypeConverter(typeof(LitParentIdEtsGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x1401, CategoryID_LIT_Object_Settings)]
        public UshortObjForListBox LIT_0x20_ListBox
        {
            get
            {
                ushort id = Methods.ReturnUshortFromPosition(InternalID, 0x20);
                UshortObjForListBox found = LitParentIdEtsGridComboBox.BuildEtsList().FirstOrDefault(x => x.ID == id);
                return found ?? new UshortObjForListBox(id, id.ToString("X4"));
            }
            set
            {
                Methods.SetUshortFromPosition(InternalID, 0x20, value.ID);
            }
        }

        [CustomCategory(aLang.LIT_Object_Settings_Category)]
        [CustomDisplayName(aLang.LIT_PartNumber_Ushort_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1500, CategoryID_LIT_Object_Settings)]
        public ushort LIT_0x22
        {
            get => Methods.ReturnUshortFromPosition(InternalID, 0x22);
            set
            {
                Methods.SetUshortFromPosition(InternalID, 0x22, value);
            }
        }

        #endregion

        #region order

        [CustomCategory(aLang.LIT_Entry_Order_Category)]
        [CustomDisplayName(aLang.LIT_Entry_GroupOrderID_Ushort_DisplayName)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2, CategoryID_Order)]
        public ushort LIT_Group_GroupOrderID
        {
            get => Methods.GetGroupOrderID(InternalID);
            set
            {
                Methods.SetGroupOrderID(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.LIT_Entry_Order_Category)]
        [CustomDisplayName(aLang.LIT_Entry_EntryOrderID_Ushort_DisplayName)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3, CategoryID_Order)]
        public ushort LIT_Entry_EntryOrderID
        {
            get => Methods.GetEntryOrderID(InternalID);
        }

        #endregion

        #region LIT parameters (merged from the LIT tool)

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_DirX_Name)]
        [CustomDescription(aLang.LITP_E_T_DirX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16384, CategoryID_LITP_LightTypeParameters)]
        public float T_DirX { get => GetF(0x2C); set { SetF(0x2C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_DirY_Name)]
        [CustomDescription(aLang.LITP_E_T_DirY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16484, CategoryID_LITP_LightTypeParameters)]
        public float T_DirY { get => GetF(0x30); set { SetF(0x30, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_DirZ_Name)]
        [CustomDescription(aLang.LITP_E_T_DirZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16584, CategoryID_LITP_LightTypeParameters)]
        public float T_DirZ { get => GetF(0x34); set { SetF(0x34, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_ParX_Name)]
        [CustomDescription(aLang.LITP_E_T_ParX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16684, CategoryID_LITP_LightTypeParameters)]
        public float T_ParX { get => GetF(0x2C); set { SetF(0x2C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_ParY_Name)]
        [CustomDescription(aLang.LITP_E_T_ParY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16784, CategoryID_LITP_LightTypeParameters)]
        public float T_ParY { get => GetF(0x30); set { SetF(0x30, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_ParZ_Name)]
        [CustomDescription(aLang.LITP_E_T_ParZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16884, CategoryID_LITP_LightTypeParameters)]
        public float T_ParZ { get => GetF(0x34); set { SetF(0x34, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_Smooth_Name)]
        [CustomDescription(aLang.LITP_E_T_Smooth_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16984, CategoryID_LITP_LightTypeParameters)]
        public float T_Smooth { get => GetF(0x2C); set { SetF(0x2C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CutOff_Name)]
        [CustomDescription(aLang.LITP_E_T_CutOff_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17084, CategoryID_LITP_LightTypeParameters)]
        public float T_CutOff { get => GetF(0x38); set { SetF(0x38, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_SpotEdge_Name)]
        [CustomDescription(aLang.LITP_E_T_SpotEdge_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17184, CategoryID_LITP_LightTypeParameters)]
        public float T_SpotEdge { get => GetF(0x3C); set { SetF(0x3C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CA0_Name)]
        [CustomDescription(aLang.LITP_E_T_CA0_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17284, CategoryID_LITP_LightTypeParameters)]
        public float T_CA0 { get => GetF(0x38); set { SetF(0x38, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CA1_Name)]
        [CustomDescription(aLang.LITP_E_T_CA1_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17384, CategoryID_LITP_LightTypeParameters)]
        public float T_CA1 { get => GetF(0x3C); set { SetF(0x3C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CA2_Name)]
        [CustomDescription(aLang.LITP_E_T_CA2_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17484, CategoryID_LITP_LightTypeParameters)]
        public float T_CA2 { get => GetF(0x40); set { SetF(0x40, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CK0_Name)]
        [CustomDescription(aLang.LITP_E_T_CK0_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17584, CategoryID_LITP_LightTypeParameters)]
        public float T_CK0 { get => GetF(0x44); set { SetF(0x44, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CK1_Name)]
        [CustomDescription(aLang.LITP_E_T_CK1_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17684, CategoryID_LITP_LightTypeParameters)]
        public float T_CK1 { get => GetF(0x48); set { SetF(0x48, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_T_CK2_Name)]
        [CustomDescription(aLang.LITP_E_T_CK2_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17784, CategoryID_LITP_LightTypeParameters)]
        public float T_CK2 { get => GetF(0x4C); set { SetF(0x4C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_FlickColor_Name)]
        [CustomDescription(aLang.LITP_E_A_FlickColor_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(SelectColorUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17884, CategoryID_LITP_LightAttributeParameters)]
        public byte[] A_FlickColor { get => GetBytes(0x6C, 3); set { SetBytes(0x6C, GetNewByteArrayValue(value), 3); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_FlickAlpha_Name)]
        [CustomDescription(aLang.LITP_E_A_FlickAlpha_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(17984, CategoryID_LITP_LightAttributeParameters)]
        public byte A_FlickAlpha { get => GetB(0x6F); set { SetB(0x6F, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_FlickAmount_Name)]
        [CustomDescription(aLang.LITP_E_A_FlickAmount_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18084, CategoryID_LITP_LightAttributeParameters)]
        public uint A_FlickAmount { get => GetU32(0x70); set { SetU32(0x70, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_WaveCenter_Name)]
        [CustomDescription(aLang.LITP_E_A_WaveCenter_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18184, CategoryID_LITP_LightAttributeParameters)]
        public float A_WaveCenter { get => GetF(0x6C); set { SetF(0x6C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_WaveRange_Name)]
        [CustomDescription(aLang.LITP_E_A_WaveRange_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18284, CategoryID_LITP_LightAttributeParameters)]
        public float A_WaveRange { get => GetF(0x70); set { SetF(0x70, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_WaveSpeed_Name)]
        [CustomDescription(aLang.LITP_E_A_WaveSpeed_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18384, CategoryID_LITP_LightAttributeParameters)]
        public float A_WaveSpeed { get => GetF(0x74); set { SetF(0x74, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_WaveAngle_Name)]
        [CustomDescription(aLang.LITP_E_A_WaveAngle_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18484, CategoryID_LITP_LightAttributeParameters)]
        public float A_WaveAngle { get => GetF(0x78); set { SetF(0x78, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_RotX_Name)]
        [CustomDescription(aLang.LITP_E_A_RotX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18584, CategoryID_LITP_LightAttributeParameters)]
        public float A_RotX { get => GetF(0x6C); set { SetF(0x6C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_RotY_Name)]
        [CustomDescription(aLang.LITP_E_A_RotY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18684, CategoryID_LITP_LightAttributeParameters)]
        public float A_RotY { get => GetF(0x70); set { SetF(0x70, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_RotZ_Name)]
        [CustomDescription(aLang.LITP_E_A_RotZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18784, CategoryID_LITP_LightAttributeParameters)]
        public float A_RotZ { get => GetF(0x74); set { SetF(0x74, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShadowType_Name)]
        [CustomDescription(aLang.LITP_E_A_ShadowType_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18884, CategoryID_LITP_LightAttributeParameters)]
        public byte A_ShadowType { get => GetB(0x6E); set { SetB(0x6E, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShadowFlags_Name)]
        [CustomDescription(aLang.LITP_E_A_ShadowFlags_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(18984, CategoryID_LITP_LightAttributeParameters)]
        public byte A_ShadowFlags { get => GetB(0x6F); set { SetB(0x6F, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShadowData_Name)]
        [CustomDescription(aLang.LITP_E_A_ShadowData_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19084, CategoryID_LITP_LightAttributeParameters)]
        public byte[] A_ShadowData { get => GetBytes(0x70, 8); set { SetBytes(0x70, GetNewByteArrayValue(value), 8); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_PathIndex_Name)]
        [CustomDescription(aLang.LITP_E_A_PathIndex_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19184, CategoryID_LITP_LightAttributeParameters)]
        public byte A_PathIndex { get => GetB(0x78); set { SetB(0x78, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_PathFlags_Name)]
        [CustomDescription(aLang.LITP_E_A_PathFlags_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19284, CategoryID_LITP_LightAttributeParameters)]
        public byte A_PathFlags { get => GetB(0x79); set { SetB(0x79, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_FadeStart_Name)]
        [CustomDescription(aLang.LITP_E_A_FadeStart_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19384, CategoryID_LITP_LightAttributeParameters)]
        public float A_FadeStart { get => GetF(0x6C); set { SetF(0x6C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_FadeSpeed_Name)]
        [CustomDescription(aLang.LITP_E_A_FadeSpeed_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19484, CategoryID_LITP_LightAttributeParameters)]
        public float A_FadeSpeed { get => GetF(0x70); set { SetF(0x70, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShineX_Name)]
        [CustomDescription(aLang.LITP_E_A_ShineX_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19584, CategoryID_LITP_LightAttributeParameters)]
        public float A_ShineX { get => GetF(0x6C); set { SetF(0x6C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShineY_Name)]
        [CustomDescription(aLang.LITP_E_A_ShineY_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19684, CategoryID_LITP_LightAttributeParameters)]
        public float A_ShineY { get => GetF(0x70); set { SetF(0x70, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShineZ_Name)]
        [CustomDescription(aLang.LITP_E_A_ShineZ_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19784, CategoryID_LITP_LightAttributeParameters)]
        public float A_ShineZ { get => GetF(0x74); set { SetF(0x74, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_ShineSpeed_Name)]
        [CustomDescription(aLang.LITP_E_A_ShineSpeed_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19884, CategoryID_LITP_LightAttributeParameters)]
        public float A_ShineSpeed { get => GetF(0x78); set { SetF(0x78, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_OutDelay_Name)]
        [CustomDescription(aLang.LITP_E_A_OutDelay_Desc)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19934, CategoryID_LITP_LightAttributeParameters)]
        public byte A_OutDelay { get => GetB(0x6C); set { SetB(0x6C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_TgtType_Name)]
        [CustomDescription(aLang.LITP_E_A_TgtType_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(19984, CategoryID_LITP_LightAttributeParameters)]
        public byte A_TgtType { get => GetB(0x6C); set { SetB(0x6C, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_TgtEm_Name)]
        [CustomDescription(aLang.LITP_E_A_TgtEm_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20084, CategoryID_LITP_LightAttributeParameters)]
        public byte A_TgtEm { get => GetB(0x6D); set { SetB(0x6D, value); } }

        [CustomCategory(aLang.LITP_E_Cat_LightAttributeParameters)]
        [CustomDisplayName(aLang.LITP_E_A_TgtPart_Name)]
        [CustomDescription(aLang.LITP_E_A_TgtPart_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(20184, CategoryID_LITP_LightAttributeParameters)]
        public byte A_TgtPart { get => GetB(0x6E); set { SetB(0x6E, value); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_HitRadius_Name)]
        [CustomDescription(aLang.LITP_E_U_HitRadius_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16384, CategoryID_LITP_UnknownData)]
        public ushort U_HitRadius { get => GetU16(0x24); set { SetU16(0x24, value); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_Dummy26_Name)]
        [CustomDescription(aLang.LITP_E_U_Dummy26_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16484, CategoryID_LITP_UnknownData)]
        public ushort U_Dummy26 { get => GetU16(0x26); set { SetU16(0x26, value); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_Dummy28_Name)]
        [CustomDescription(aLang.LITP_E_U_Dummy28_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16584, CategoryID_LITP_UnknownData)]
        public uint U_Dummy28 { get => GetU32(0x28); set { SetU32(0x28, value); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_TypeUnused_Name)]
        [CustomDescription(aLang.LITP_E_U_TypeUnused_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16684, CategoryID_LITP_UnknownData)]
        public byte[] U_TypeUnused { get => GetBytes(0x50, 28); set { SetBytes(0x50, GetNewByteArrayValue(value), 28); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_AttrRaw_Name)]
        [CustomDescription(aLang.LITP_E_U_AttrRaw_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16784, CategoryID_LITP_UnknownData)]
        public byte[] U_AttrRaw { get => GetBytes(0x6C, 16); set { SetBytes(0x6C, GetNewByteArrayValue(value), 16); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_AttrUnused_Name)]
        [CustomDescription(aLang.LITP_E_U_AttrUnused_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16884, CategoryID_LITP_UnknownData)]
        public byte[] U_AttrUnused { get => GetBytes(0x7C, 112); set { SetBytes(0x7C, GetNewByteArrayValue(value), 112); } }

        [CustomCategory(aLang.LITP_E_Cat_UnknownData)]
        [CustomDisplayName(aLang.LITP_E_U_Tail_Name)]
        [CustomDescription(aLang.LITP_E_U_Tail_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(16984, CategoryID_LITP_UnknownData)]
        public byte[] U_Tail { get => GetBytes(0xEC, 64); set { SetBytes(0xEC, GetNewByteArrayValue(value), 64); } }


        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_RotYaw_Name)]
        [CustomDescription(aLang.LITP_E_RotYaw_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x3000, CategoryID_LITP_LightTypeParameters)]
        public float RotYaw { get => GetDirYaw(); set { SetDirAngles(value, GetDirPitch()); } }

        [CustomCategory(aLang.LITP_E_Cat_LightTypeParameters)]
        [CustomDisplayName(aLang.LITP_E_RotPitch_Name)]
        [CustomDescription(aLang.LITP_E_RotPitch_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x3001, CategoryID_LITP_LightTypeParameters)]
        public float RotPitch { get => GetDirPitch(); set { SetDirAngles(GetDirYaw(), value); } }

        /// <summary>Direction vector (0x2C..0x34) as angles: yaw 0 = +Z, 90 = +X; pitch +90 = up (sky), -90 = down.</summary>
        private float GetDirYaw()
        {
            return (float)(Math.Atan2(GetF(0x2C), GetF(0x34)) * 180.0 / Math.PI);
        }

        private float GetDirPitch()
        {
            double x = GetF(0x2C), y = GetF(0x30), z = GetF(0x34);
            double len = Math.Sqrt(x * x + y * y + z * z);
            if (len < 1e-9) { return 0f; }
            double s = y / len; if (s > 1) { s = 1; } if (s < -1) { s = -1; }
            return (float)(Math.Asin(s) * 180.0 / Math.PI);
        }

        private void SetDirAngles(float yawDeg, float pitchDeg)
        {
            double yaw = yawDeg * Math.PI / 180.0, pitch = pitchDeg * Math.PI / 180.0;
            float x = (float)(Math.Cos(pitch) * Math.Sin(yaw));
            float y = (float)Math.Sin(pitch);
            float z = (float)(Math.Cos(pitch) * Math.Cos(yaw));
            byte[] d = new byte[12];
            Array.Copy(BitConverter.GetBytes(x), 0, d, 0, 4);
            Array.Copy(BitConverter.GetBytes(y), 0, d, 4, 4);
            Array.Copy(BitConverter.GetBytes(z), 0, d, 8, 4);
            PutRaw(0x2C, d);
        }
        #endregion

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

        /// <summary>Shows only the parameters that belong to the current Light Type (byte 0x01) and Light Attribute (byte 0x02).</summary>
        /// <summary>The Parent ID list only appears when Parent is 03 (ETS) and an ETS file is open.</summary>
        private void UpdateParentIdVisibility()
        {
            bool show = Methods.ReturnByteFromPosition(InternalID, 0x1C) == 0x03 && DataBase.FileETS != null;
            ChangePropertyIsBrowsable(nameof(LIT_0x20_ListBox), show);
            updateMethods.UpdatePropertyGrid();
        }

        private void UpdateParamVisibility()
        {
            ChangePropertyIsBrowsable(nameof(LIT_0x20_ListBox), Methods.ReturnByteFromPosition(InternalID, 0x1C) == 0x03 && DataBase.FileETS != null);

            if (version != Re4Version.UHD)
            {
                ChangePropertyIsBrowsable(nameof(U_HitRadius), false);
                ChangePropertyIsBrowsable(nameof(U_Dummy26), false);
                ChangePropertyIsBrowsable(nameof(U_Dummy28), false);
                ChangePropertyIsBrowsable(nameof(U_TypeUnused), false);
                ChangePropertyIsBrowsable(nameof(U_AttrRaw), false);
                ChangePropertyIsBrowsable(nameof(U_AttrUnused), false);
                ChangePropertyIsBrowsable(nameof(U_Tail), false);
                ChangePropertyIsBrowsable(nameof(RotYaw), false);
                ChangePropertyIsBrowsable(nameof(RotPitch), false);
                ChangePropertyIsBrowsable(nameof(T_DirX), false);
                ChangePropertyIsBrowsable(nameof(T_DirY), false);
                ChangePropertyIsBrowsable(nameof(T_DirZ), false);
                ChangePropertyIsBrowsable(nameof(T_ParX), false);
                ChangePropertyIsBrowsable(nameof(T_ParY), false);
                ChangePropertyIsBrowsable(nameof(T_ParZ), false);
                ChangePropertyIsBrowsable(nameof(T_Smooth), false);
                ChangePropertyIsBrowsable(nameof(T_CutOff), false);
                ChangePropertyIsBrowsable(nameof(T_SpotEdge), false);
                ChangePropertyIsBrowsable(nameof(T_CA0), false);
                ChangePropertyIsBrowsable(nameof(T_CA1), false);
                ChangePropertyIsBrowsable(nameof(T_CA2), false);
                ChangePropertyIsBrowsable(nameof(T_CK0), false);
                ChangePropertyIsBrowsable(nameof(T_CK1), false);
                ChangePropertyIsBrowsable(nameof(T_CK2), false);
                ChangePropertyIsBrowsable(nameof(A_FlickColor), false);
                ChangePropertyIsBrowsable(nameof(A_FlickAlpha), false);
                ChangePropertyIsBrowsable(nameof(A_FlickAmount), false);
                ChangePropertyIsBrowsable(nameof(A_WaveCenter), false);
                ChangePropertyIsBrowsable(nameof(A_WaveRange), false);
                ChangePropertyIsBrowsable(nameof(A_WaveSpeed), false);
                ChangePropertyIsBrowsable(nameof(A_WaveAngle), false);
                ChangePropertyIsBrowsable(nameof(A_RotX), false);
                ChangePropertyIsBrowsable(nameof(A_RotY), false);
                ChangePropertyIsBrowsable(nameof(A_RotZ), false);
                ChangePropertyIsBrowsable(nameof(A_ShadowType), false);
                ChangePropertyIsBrowsable(nameof(A_ShadowFlags), false);
                ChangePropertyIsBrowsable(nameof(A_ShadowData), false);
                ChangePropertyIsBrowsable(nameof(A_PathIndex), false);
                ChangePropertyIsBrowsable(nameof(A_PathFlags), false);
                ChangePropertyIsBrowsable(nameof(A_FadeStart), false);
                ChangePropertyIsBrowsable(nameof(A_FadeSpeed), false);
                ChangePropertyIsBrowsable(nameof(A_ShineX), false);
                ChangePropertyIsBrowsable(nameof(A_ShineY), false);
                ChangePropertyIsBrowsable(nameof(A_ShineZ), false);
                ChangePropertyIsBrowsable(nameof(A_ShineSpeed), false);
                ChangePropertyIsBrowsable(nameof(A_OutDelay), false);
                ChangePropertyIsBrowsable(nameof(A_TgtType), false);
                ChangePropertyIsBrowsable(nameof(A_TgtEm), false);
                ChangePropertyIsBrowsable(nameof(A_TgtPart), false);
                return;
            }
            byte t = GetB(0x01);
            byte a = GetB(0x02);
            ChangePropertyIsBrowsable(nameof(RotYaw), t == 3 || t == 4 || t == 6);
            ChangePropertyIsBrowsable(nameof(RotPitch), t == 3 || t == 4 || t == 6);
            ChangePropertyIsBrowsable(nameof(T_DirX), t == 3 || t == 4 || t == 6);
            ChangePropertyIsBrowsable(nameof(T_DirY), t == 3 || t == 4 || t == 6);
            ChangePropertyIsBrowsable(nameof(T_DirZ), t == 3 || t == 4 || t == 6);
            ChangePropertyIsBrowsable(nameof(T_ParX), t == 5);
            ChangePropertyIsBrowsable(nameof(T_ParY), t == 5);
            ChangePropertyIsBrowsable(nameof(T_ParZ), t == 5);
            ChangePropertyIsBrowsable(nameof(T_Smooth), t == 2 || t == 7);
            ChangePropertyIsBrowsable(nameof(T_CutOff), t == 3 || t == 6);
            ChangePropertyIsBrowsable(nameof(T_SpotEdge), t == 3 || t == 6);
            ChangePropertyIsBrowsable(nameof(T_CA0), t == 4);
            ChangePropertyIsBrowsable(nameof(T_CA1), t == 4);
            ChangePropertyIsBrowsable(nameof(T_CA2), t == 4);
            ChangePropertyIsBrowsable(nameof(T_CK0), t == 4);
            ChangePropertyIsBrowsable(nameof(T_CK1), t == 4);
            ChangePropertyIsBrowsable(nameof(T_CK2), t == 4);
            ChangePropertyIsBrowsable(nameof(A_FlickColor), a == 1);
            ChangePropertyIsBrowsable(nameof(A_FlickAlpha), a == 1);
            ChangePropertyIsBrowsable(nameof(A_FlickAmount), a == 1);
            ChangePropertyIsBrowsable(nameof(A_WaveCenter), a == 2);
            ChangePropertyIsBrowsable(nameof(A_WaveRange), a == 2);
            ChangePropertyIsBrowsable(nameof(A_WaveSpeed), a == 2);
            ChangePropertyIsBrowsable(nameof(A_WaveAngle), a == 2);
            ChangePropertyIsBrowsable(nameof(A_RotX), a == 3);
            ChangePropertyIsBrowsable(nameof(A_RotY), a == 3);
            ChangePropertyIsBrowsable(nameof(A_RotZ), a == 3);
            ChangePropertyIsBrowsable(nameof(A_ShadowType), a == 4);
            ChangePropertyIsBrowsable(nameof(A_ShadowFlags), a == 4);
            ChangePropertyIsBrowsable(nameof(A_ShadowData), a == 4);
            ChangePropertyIsBrowsable(nameof(A_PathIndex), a == 5);
            ChangePropertyIsBrowsable(nameof(A_PathFlags), a == 5);
            ChangePropertyIsBrowsable(nameof(A_FadeStart), a == 6);
            ChangePropertyIsBrowsable(nameof(A_FadeSpeed), a == 6);
            ChangePropertyIsBrowsable(nameof(A_ShineX), a == 7);
            ChangePropertyIsBrowsable(nameof(A_ShineY), a == 7);
            ChangePropertyIsBrowsable(nameof(A_ShineZ), a == 7);
            ChangePropertyIsBrowsable(nameof(A_ShineSpeed), a == 7);
            ChangePropertyIsBrowsable(nameof(A_OutDelay), a == 0x10);
            ChangePropertyIsBrowsable(nameof(A_TgtType), a == 8);
            ChangePropertyIsBrowsable(nameof(A_TgtEm), a == 8);
            ChangePropertyIsBrowsable(nameof(A_TgtPart), a == 8);
        }
    }
}
