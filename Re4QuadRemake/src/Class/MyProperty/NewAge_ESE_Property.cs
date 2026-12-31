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
    public class NewAge_ESE_Property : BaseProperty, IInternalID
    {
        public override Type GetClassType()
        {
            return typeof(NewAge_ESE_Property);
        }

        private const GroupType groupType = GroupType.ESE;

        private ushort InternalID = ushort.MaxValue;
        private Re4Version version = Re4Version.NULL;

        private NewAge_ESE_Methods Methods = null;
        private LineBytes bytes = null;

        public ushort GetInternalID()
        {
            return InternalID;
        }

        public GroupType GetGroupType()
        {
            return groupType;
        }

        protected override void SetFloatType(bool IsHex)
        {
            ChangePropertyIsBrowsable(nameof(PROP_PositionX), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionY), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionZ), !IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionX_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionY_Hex), IsHex);
            ChangePropertyIsBrowsable(nameof(PROP_PositionZ_Hex), IsHex);
        }

        private void SetPropertyTexts()
        {
            if (version == Re4Version.V2007PS2)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "48"));
            }
            else if (version == Re4Version.UHD)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "44"));
            }
        }

        public NewAge_ESE_Property(NewAge_ESE_Property prop, bool ForMultiSelection = false)
        {
            NewAge_ESE_PropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, ForMultiSelection);
        }

        public NewAge_ESE_Property(ushort InternalID, UpdateMethods updateMethods, NewAge_ESE_Methods Methods, bool ForMultiSelection = false) : base()
        {
            NewAge_ESE_PropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void NewAge_ESE_PropertyConstructor(ushort InternalID, UpdateMethods updateMethods, NewAge_ESE_Methods Methods, bool ForMultiSelection = false)
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            this.Methods = Methods;
            bytes = new LineBytes(() => Methods.ReturnLine(InternalID), line => Methods.SetLine(InternalID, line));
            version = Methods.ReturnRe4Version();

            if (!ForMultiSelection)
            {
                SetThis(this);
            }

            SetFloatType(Globals.PropertyGridUseHexFloat);
            SetPropertyTexts();
            ApplyVisibility();
        }

        // only the UHD layout is known
        private void ApplyVisibility()
        {
            bool uhd = version == Re4Version.UHD;
            foreach (string name in new string[] { nameof(Enabled), nameof(Number), nameof(Everywhere), nameof(BankNumber), nameof(Bank), nameof(SoundNumber), nameof(PlayCount), nameof(StartDelay), nameof(Interval), nameof(RandomBase), nameof(RandomRange) })
            {
                ChangePropertyIsBrowsable(name, uhd);
            }
        }


        #region Category Ids
        private const int CategoryID_InternalLineID = 1;
        private const int CategoryID_LineArray = 2;
        private const int CategoryID_Position = 3;
        private const int CategoryID_ESE = 4;
        private const int CategoryID_Repeat = 5;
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
        [DynamicTypeDescriptor.Id(8, CategoryID_LineArray)]
        public byte[] Line
        {
            get => Methods.ReturnLine(InternalID);
            set
            {
                if (value == null) return;

                //2007ps2
                byte[] _set = new byte[48];
                byte[] insert = value.Take(48).ToArray();

                if (version == Re4Version.UHD)
                {
                    _set = new byte[44];
                    insert = value.Take(44).ToArray();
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

        #region position

        [CustomCategory(aLang.ESE_Position_Category)]
        [CustomDisplayName(aLang.ESE_PositionX_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1900, CategoryID_Position)]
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

        [CustomCategory(aLang.ESE_Position_Category)]
        [CustomDisplayName(aLang.ESE_PositionY_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2000, CategoryID_Position)]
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


        [CustomCategory(aLang.ESE_Position_Category)]
        [CustomDisplayName(aLang.ESE_PositionZ_Float_DisplayName)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2100, CategoryID_Position)]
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

        [CustomCategory(aLang.ESE_Position_Category)]
        [CustomDisplayName(aLang.ESE_PositionX_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(1000, CategoryID_Position)]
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

        [CustomCategory(aLang.ESE_Position_Category)]
        [CustomDisplayName(aLang.ESE_PositionY_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(1100, CategoryID_Position)]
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

        [CustomCategory(aLang.ESE_Position_Category)]
        [CustomDisplayName(aLang.ESE_PositionZ_Hex_DisplayName)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(1200, CategoryID_Position)]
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

        #endregion

        #region game fields (from bio4.exe 1.0.6)

        [CustomCategory(aLang.ESE_Sound_Category)]
        [CustomDisplayName(aLang.ESE_Enabled_DisplayName)]
        [CustomDescription(aLang.ESE_Enabled_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3000, CategoryID_ESE)]
        public ByteObjForListBox Enabled
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x00, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x00, 0, value.ID);
            }
        }

        [CustomCategory(aLang.ESE_Sound_Category)]
        [CustomDisplayName(aLang.ESE_Number_DisplayName)]
        [CustomDescription(aLang.ESE_Number_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3010, CategoryID_ESE)]
        public byte Number
        {
            get => bytes.Byte(0x01);
            set
            {
                bytes.Set(0x01, value);
            }
        }

        [CustomCategory(aLang.ESE_Sound_Category)]
        [CustomDisplayName(aLang.ESE_Everywhere_DisplayName)]
        [CustomDescription(aLang.ESE_Everywhere_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3020, CategoryID_ESE)]
        public ByteObjForListBox Everywhere
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x02, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x02, 0, value.ID);
            }
        }

        [CustomCategory(aLang.ESE_Sound_Category)]
        [CustomDisplayName(aLang.ESE_BankNumber_DisplayName)]
        [CustomDescription(aLang.ESE_BankNumber_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3030, CategoryID_ESE)]
        public ushort BankNumber
        {
            get => bytes.Ushort(0x10);
            set
            {
                bytes.Set(0x10, value);
            }
        }

        [CustomCategory(aLang.ESE_Sound_Category)]
        [CustomDisplayName(aLang.ESE_Bank_DisplayName)]
        [CustomDescription(aLang.ESE_Bank_Description)]
        [TypeConverter(typeof(EseBankGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3031, CategoryID_ESE)]
        public ByteObjForListBox Bank
        {
            get => SldByteGridComboBox.Get(EseBankGridComboBox.Items, bytes.Byte(0x10));
            set
            {
                if (value == null) return;
                bytes.Set(0x10, (ushort)value.ID);
            }
        }

        [CustomCategory(aLang.ESE_Sound_Category)]
        [CustomDisplayName(aLang.ESE_SoundNumber_DisplayName)]
        [CustomDescription(aLang.ESE_SoundNumber_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3040, CategoryID_ESE)]
        public ushort SoundNumber
        {
            get => bytes.Ushort(0x14);
            set
            {
                bytes.Set(0x14, value);
            }
        }

        [CustomCategory(aLang.ESE_Repeat_Category)]
        [CustomDisplayName(aLang.ESE_PlayCount_DisplayName)]
        [CustomDescription(aLang.ESE_PlayCount_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4000, CategoryID_Repeat)]
        public short PlayCount
        {
            get => bytes.Short(0x1E);
            set
            {
                bytes.Set(0x1E, value);
            }
        }

        [CustomCategory(aLang.ESE_Repeat_Category)]
        [CustomDisplayName(aLang.ESE_StartDelay_DisplayName)]
        [CustomDescription(aLang.ESE_StartDelay_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4010, CategoryID_Repeat)]
        public ushort StartDelay
        {
            get => bytes.Ushort(0x1A);
            set
            {
                bytes.Set(0x1A, value);
            }
        }

        [CustomCategory(aLang.ESE_Repeat_Category)]
        [CustomDisplayName(aLang.ESE_Interval_DisplayName)]
        [CustomDescription(aLang.ESE_Interval_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4020, CategoryID_Repeat)]
        public ushort Interval
        {
            get => bytes.Ushort(0x18);
            set
            {
                bytes.Set(0x18, value);
            }
        }

        [CustomCategory(aLang.ESE_Repeat_Category)]
        [CustomDisplayName(aLang.ESE_RandomBase_DisplayName)]
        [CustomDescription(aLang.ESE_RandomBase_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4030, CategoryID_Repeat)]
        public ushort RandomBase
        {
            get => bytes.Ushort(0x20);
            set
            {
                bytes.Set(0x20, value);
            }
        }

        [CustomCategory(aLang.ESE_Repeat_Category)]
        [CustomDisplayName(aLang.ESE_RandomRange_DisplayName)]
        [CustomDescription(aLang.ESE_RandomRange_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4040, CategoryID_Repeat)]
        public ushort RandomRange
        {
            get => bytes.Ushort(0x22);
            set
            {
                bytes.Set(0x22, value);
            }
        }

        #endregion
    }
}
