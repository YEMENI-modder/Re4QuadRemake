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
    public class NewAge_ESAR_Property : BaseTriggerZoneProperty, IInternalID
    {
        public override Type GetClassType()
        {
            return typeof(NewAge_ESAR_Property);
        }

        private ushort InternalID = ushort.MaxValue;
        private GroupType groupType = GroupType.NULL;
        private EsarFileFormat esarFileFormat = EsarFileFormat.NULL;

        private NewAge_ESAR_Methods Methods = null;
        private LineBytes bytes = null;

        public override ushort GetInternalID()
        {
            return InternalID;
        }

        public override GroupType GetGroupType()
        {
            return groupType;
        }

        public EsarFileFormat GetEsarFileFormat()
        {
            return esarFileFormat;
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
            if (esarFileFormat == EsarFileFormat.EAR)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "152"));
            }
            else if (esarFileFormat == EsarFileFormat.SAR)
            {
                ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "216"));
            }
        }

        public NewAge_ESAR_Property(NewAge_ESAR_Property prop, bool ForMultiSelection = false)
        {
            NewAge_ESAR_PropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, ForMultiSelection);
        }

        public NewAge_ESAR_Property(ushort InternalID, UpdateMethods updateMethods, NewAge_ESAR_Methods Methods, bool ForMultiSelection = false) : base()
        {
            NewAge_ESAR_PropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void NewAge_ESAR_PropertyConstructor(ushort InternalID, UpdateMethods updateMethods, NewAge_ESAR_Methods Methods, bool ForMultiSelection = false)
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            this.Methods = Methods;
            bytes = new LineBytes(() => Methods.ReturnLine(InternalID), line => Methods.SetLine(InternalID, line));

            esarFileFormat = Methods.GetEsarFileFormat();

            switch (esarFileFormat)
            {
                case EsarFileFormat.SAR:
                    groupType = GroupType.SAR;
                    break;
                case EsarFileFormat.EAR:
                    groupType = GroupType.EAR;
                    break;
            }

            if (!ForMultiSelection)
            {
                SetThis(this);
            }

            SetFloatType(Globals.PropertyGridUseHexFloat);
            SetTriggerZoneDescription(0x04);
            SetPropertyTexts();
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            bool sar = esarFileFormat == EsarFileFormat.SAR;
            foreach (string name in new string[] { nameof(LeonLight), nameof(PartnerLight), nameof(EnemyLight), nameof(LightPower) })
            {
                ChangePropertyIsBrowsable(name, sar);
            }
            foreach (string name in new string[] { nameof(AreaNumber), nameof(LinkedEffects), nameof(Indoor) })
            {
                ChangePropertyIsBrowsable(name, !sar);
            }
        }


        #region Category Ids
        private const int CategoryID_InternalLineID = 1;
        private const int CategoryID_LineArray = 2;
        private const int CategoryID_ESAR = 11;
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

                //sar
                byte[] _set = new byte[216];
                byte[] insert = value.Take(216).ToArray();

                if (esarFileFormat == EsarFileFormat.EAR)
                {
                    _set = new byte[152];
                    insert = value.Take(152).ToArray();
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

        #region game fields (from bio4.exe 1.0.6)

        [CustomCategory(aLang.SAR_Category)]
        [CustomDisplayName(aLang.SAR_LeonLight_DisplayName)]
        [CustomDescription(aLang.SAR_LeonLight_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3000, CategoryID_ESAR)]
        public byte LeonLight
        {
            get => bytes.Byte(0x02);
            set
            {
                bytes.Set(0x02, value);
            }
        }

        [CustomCategory(aLang.SAR_Category)]
        [CustomDisplayName(aLang.SAR_PartnerLight_DisplayName)]
        [CustomDescription(aLang.SAR_PartnerLight_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3010, CategoryID_ESAR)]
        public byte PartnerLight
        {
            get => bytes.Byte(0x39);
            set
            {
                bytes.Set(0x39, value);
            }
        }

        [CustomCategory(aLang.SAR_Category)]
        [CustomDisplayName(aLang.SAR_EnemyLight_DisplayName)]
        [CustomDescription(aLang.SAR_EnemyLight_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3020, CategoryID_ESAR)]
        public byte EnemyLight
        {
            get => bytes.Byte(0x03);
            set
            {
                bytes.Set(0x03, value);
            }
        }

        [CustomCategory(aLang.SAR_Category)]
        [CustomDisplayName(aLang.SAR_LightPower_DisplayName)]
        [CustomDescription(aLang.SAR_LightPower_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(3030, CategoryID_ESAR)]
        public sbyte LightPower
        {
            get => bytes.Sbyte(0x38);
            set
            {
                bytes.Set(0x38, value);
            }
        }

        [CustomCategory(aLang.EAR_Category)]
        [CustomDisplayName(aLang.EAR_AreaNumber_DisplayName)]
        [CustomDescription(aLang.EAR_AreaNumber_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(4000, CategoryID_ESAR)]
        public byte AreaNumber
        {
            get => bytes.Byte(0x02);
            set
            {
                bytes.Set(0x02, value);
            }
        }

        [CustomCategory(aLang.EAR_Category)]
        [CustomDisplayName(aLang.EAR_Linked_DisplayName)]
        [CustomDescription(aLang.EAR_Linked_Description)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4005, CategoryID_ESAR)]
        public string LinkedEffects { get => EarLinks.GroupsOf(AreaNumber); }

        [CustomCategory(aLang.EAR_Category)]
        [CustomDisplayName(aLang.EAR_Indoor_DisplayName)]
        [CustomDescription(aLang.EAR_Indoor_Description)]
        [TypeConverter(typeof(AreaOnOffGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4010, CategoryID_ESAR)]
        public ByteObjForListBox Indoor
        {
            get => SldByteGridComboBox.Get(AreaOnOffGridComboBox.Items, bytes.Bit(0x34, 0));
            set
            {
                if (value == null) return;
                bytes.SetBit(0x34, 0, value.ID);
            }
        }

        #endregion
    }
}
