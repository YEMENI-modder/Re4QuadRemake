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
    public class NewAge_FSE_Property : BaseTriggerZoneProperty, IInternalID
    {
        public override Type GetClassType()
        {
            return typeof(NewAge_FSE_Property);
        }

        private const GroupType groupType = GroupType.FSE;

        private ushort InternalID = ushort.MaxValue;

        private NewAge_FSE_Methods Methods = null;
        private LineBytes bytes = null;

        public override ushort GetInternalID()
        {
            return InternalID;
        }

        public override GroupType GetGroupType()
        {
            return groupType;
        }

        protected override BaseTriggerZoneMethods GetTriggerZoneMethods()
        {
            return Methods;
        }

        protected override void SetFloatType(bool IsHex)
        {
            SetTriggerZoneFloatType(Globals.PropertyGridUseHexFloat);

        }

        private void SetPropertyTexts() 
        {
            ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "132"));
        }

        public NewAge_FSE_Property(NewAge_FSE_Property prop, bool ForMultiSelection = false)
        {
            NewAge_FSE_PropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, ForMultiSelection);
        }

        public NewAge_FSE_Property(ushort InternalID, UpdateMethods updateMethods, NewAge_FSE_Methods Methods, bool ForMultiSelection = false) : base()
        {
            NewAge_FSE_PropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void NewAge_FSE_PropertyConstructor(ushort InternalID, UpdateMethods updateMethods, NewAge_FSE_Methods Methods, bool ForMultiSelection = false)
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            this.Methods = Methods;
            bytes = new LineBytes(() => Methods.ReturnLine(InternalID), line => Methods.SetLine(InternalID, line));

            if (!ForMultiSelection)
            {
                SetThis(this);
            }

            SetFloatType(Globals.PropertyGridUseHexFloat);
            SetTriggerZoneDescription(0x14);
            SetPropertyTexts();
            ApplyVisibility();
        }

        // the bytes from 0x44 on mean something different in each zone type
        private void ApplyVisibility()
        {
            byte type = bytes.Byte(0x01);
            foreach (string name in new string[] { nameof(FootSoundSet), nameof(FootEffectNumber), nameof(FootEffect), nameof(ShellSound), nameof(UsePlayerSteps), nameof(UseEnemySteps), nameof(UseShells) })
            {
                ChangePropertyIsBrowsable(name, type == 0);
            }
            foreach (string name in new string[] { nameof(Bgm1Change), nameof(Bgm1UseVolume), nameof(Bgm1Volume), nameof(Bgm1Fade), nameof(Bgm2Change), nameof(Bgm2UseVolume), nameof(Bgm2Volume), nameof(Bgm2Fade), nameof(StreamChange), nameof(StreamAction), nameof(StreamBank), nameof(StreamNumber), nameof(StreamFade) })
            {
                ChangePropertyIsBrowsable(name, type == 2);
            }
        }


        #region Category Ids
        private const int CategoryID_InternalLineID = 1;
        private const int CategoryID_LineArray = 2;
        private const int CategoryID_FSE = 11;
        private const int CategoryID_Floor = 12;
        private const int CategoryID_Music = 13;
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

                byte[] _set = new byte[132];
                byte[] insert = value.Take(132).ToArray();
                byte[] current = Methods.ReturnLine(InternalID) ?? new byte[132];
                current.CopyTo(_set, 0);
                insert.CopyTo(_set, 0);
                Methods.SetLine(InternalID, _set);

                updateMethods.UpdateMoveObjSelection();
                updateMethods.UpdateOrbitCamera();
                updateMethods.UpdateGL();
            }
        }

        #endregion

        #region game fields (from bio4.exe 1.0.6)

        [CustomCategory(aLang.FSE_Zone_Category)]
        [CustomDisplayName(aLang.FSE_Enabled_DisplayName)]
        [CustomDescription(aLang.FSE_Enabled_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3000, CategoryID_FSE)]
        public ByteObjForListBox Enabled
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x00, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x00, 0, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Zone_Category)]
        [CustomDisplayName(aLang.FSE_ZoneTypeNumber_DisplayName)]
        [CustomDescription(aLang.FSE_ZoneTypeNumber_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3010, CategoryID_FSE)]
        public byte ZoneTypeNumber
        {
            get => bytes.Byte(0x01);
            set
            {
                bytes.Set(0x01, value);
                ApplyVisibility();
                updateMethods.UpdatePropertyGrid();
            }
        }

        [CustomCategory(aLang.FSE_Zone_Category)]
        [CustomDisplayName(aLang.FSE_ZoneType_DisplayName)]
        [CustomDescription(aLang.FSE_ZoneType_Description)]
        [TypeConverter(typeof(FseTypeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3011, CategoryID_FSE)]
        public ByteObjForListBox ZoneType
        {
            get => SldByteGridComboBox.Get(FseTypeGridComboBox.Items, bytes.Byte(0x01));
            set
            {
                if (value == null) return;
                bytes.Set(0x01, value.ID);
                ApplyVisibility();
                updateMethods.UpdatePropertyGrid();
            }
        }

        [CustomCategory(aLang.FSE_Zone_Category)]
        [CustomDisplayName(aLang.FSE_Number_DisplayName)]
        [CustomDescription(aLang.FSE_Number_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3020, CategoryID_FSE)]
        public byte Number
        {
            get => bytes.Byte(0x02);
            set
            {
                bytes.Set(0x02, value);
            }
        }

        [CustomCategory(aLang.FSE_Zone_Category)]
        [CustomDisplayName(aLang.FSE_Group_DisplayName)]
        [CustomDescription(aLang.FSE_Group_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3030, CategoryID_FSE)]
        public byte Group
        {
            get => bytes.Byte(0x03);
            set
            {
                bytes.Set(0x03, value);
            }
        }

        [CustomCategory(aLang.FSE_Zone_Category)]
        [CustomDisplayName(aLang.FSE_Priority_DisplayName)]
        [CustomDescription(aLang.FSE_Priority_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3040, CategoryID_FSE)]
        public int Priority
        {
            get => bytes.Int(0x04);
            set
            {
                bytes.Set(0x04, value);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_FootSoundSet_DisplayName)]
        [CustomDescription(aLang.FSE_FootSoundSet_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4000, CategoryID_Floor)]
        public byte FootSoundSet
        {
            get => bytes.Byte(0x44);
            set
            {
                bytes.Set(0x44, value);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_FootEffectNumber_DisplayName)]
        [CustomDescription(aLang.FSE_FootEffectNumber_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4010, CategoryID_Floor)]
        public byte FootEffectNumber
        {
            get => bytes.Byte(0x45);
            set
            {
                bytes.Set(0x45, value);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_FootEffect_DisplayName)]
        [CustomDescription(aLang.FSE_FootEffect_Description)]
        [TypeConverter(typeof(FseFootEffectGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4011, CategoryID_Floor)]
        public ByteObjForListBox FootEffect
        {
            get => SldByteGridComboBox.Get(FseFootEffectGridComboBox.Items, bytes.Byte(0x45));
            set
            {
                if (value == null) return;
                bytes.Set(0x45, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_ShellSound_DisplayName)]
        [CustomDescription(aLang.FSE_ShellSound_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4020, CategoryID_Floor)]
        public byte ShellSound
        {
            get => bytes.Byte(0x46);
            set
            {
                bytes.Set(0x46, value);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_UsePlayerSteps_DisplayName)]
        [CustomDescription(aLang.FSE_UsePlayerSteps_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4030, CategoryID_Floor)]
        public ByteObjForListBox UsePlayerSteps
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x47, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x47, 0, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_UseEnemySteps_DisplayName)]
        [CustomDescription(aLang.FSE_UseEnemySteps_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4040, CategoryID_Floor)]
        public ByteObjForListBox UseEnemySteps
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x47, 1));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x47, 1, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Floor_Category)]
        [CustomDisplayName(aLang.FSE_UseShells_DisplayName)]
        [CustomDescription(aLang.FSE_UseShells_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4050, CategoryID_Floor)]
        public ByteObjForListBox UseShells
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x47, 2));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x47, 2, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm1Change_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm1Change_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5100, CategoryID_Music)]
        public ByteObjForListBox Bgm1Change
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x44, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x44, 0, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm1UseVolume_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm1UseVolume_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5101, CategoryID_Music)]
        public ByteObjForListBox Bgm1UseVolume
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x45, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x45, 0, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm1Volume_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm1Volume_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5102, CategoryID_Music)]
        public sbyte Bgm1Volume
        {
            get => bytes.Sbyte(0x46);
            set
            {
                bytes.Set(0x46, value);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm1Fade_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm1Fade_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5103, CategoryID_Music)]
        public int Bgm1Fade
        {
            get => bytes.Int(0x48);
            set
            {
                bytes.Set(0x48, value);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm2Change_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm2Change_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5200, CategoryID_Music)]
        public ByteObjForListBox Bgm2Change
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x44, 1));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x44, 1, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm2UseVolume_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm2UseVolume_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5201, CategoryID_Music)]
        public ByteObjForListBox Bgm2UseVolume
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x45, 1));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x45, 1, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm2Volume_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm2Volume_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5202, CategoryID_Music)]
        public sbyte Bgm2Volume
        {
            get => bytes.Sbyte(0x47);
            set
            {
                bytes.Set(0x47, value);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_Bgm2Fade_DisplayName)]
        [CustomDescription(aLang.FSE_Bgm2Fade_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5203, CategoryID_Music)]
        public int Bgm2Fade
        {
            get => bytes.Int(0x4C);
            set
            {
                bytes.Set(0x4C, value);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_StreamChange_DisplayName)]
        [CustomDescription(aLang.FSE_StreamChange_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5300, CategoryID_Music)]
        public ByteObjForListBox StreamChange
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x44, 4));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x44, 4, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_StreamAction_DisplayName)]
        [CustomDescription(aLang.FSE_StreamAction_Description)]
        [TypeConverter(typeof(FseStreamGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5301, CategoryID_Music)]
        public ByteObjForListBox StreamAction
        {
            get => SldByteGridComboBox.Get(FseStreamGridComboBox.Items, bytes.Bit(0x45, 4));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x45, 4, value.ID);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_StreamBank_DisplayName)]
        [CustomDescription(aLang.FSE_StreamBank_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5302, CategoryID_Music)]
        public ushort StreamBank
        {
            get => bytes.Ushort(0x50);
            set
            {
                bytes.Set(0x50, value);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_StreamNumber_DisplayName)]
        [CustomDescription(aLang.FSE_StreamNumber_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5303, CategoryID_Music)]
        public ushort StreamNumber
        {
            get => bytes.Ushort(0x52);
            set
            {
                bytes.Set(0x52, value);
            }
        }

        [CustomCategory(aLang.FSE_Music_Category)]
        [CustomDisplayName(aLang.FSE_StreamFade_DisplayName)]
        [CustomDescription(aLang.FSE_StreamFade_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(5304, CategoryID_Music)]
        public int StreamFade
        {
            get => bytes.Int(0x54);
            set
            {
                bytes.Set(0x54, value);
            }
        }

        #endregion
    }
}
