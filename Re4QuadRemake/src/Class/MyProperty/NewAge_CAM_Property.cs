using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    [DefaultProperty(nameof(InternalLineID))]
    public class NewAge_CAM_Property : GenericProperty, IInternalID
    {
        public override Type GetClassType()
        {
            return typeof(NewAge_CAM_Property);
        }

        private const GroupType groupType = GroupType.CAM;

        private ushort InternalID = ushort.MaxValue;

        private NewAge_CAM_Methods Methods = null;
        private UpdateMethods updateMethods = null;

        public ushort GetInternalID()
        {
            return InternalID;
        }

        public GroupType GetGroupType()
        {
            return groupType;
        }

        private void SetPropertyTexts()
        {
            ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", "52"));
        }

        public NewAge_CAM_Property(NewAge_CAM_Property prop, bool ForMultiSelection = false)
        {
            NewAge_CAM_PropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, ForMultiSelection);
        }

        public NewAge_CAM_Property(ushort InternalID, UpdateMethods updateMethods, NewAge_CAM_Methods Methods, bool ForMultiSelection = false) : base()
        {
            NewAge_CAM_PropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void NewAge_CAM_PropertyConstructor(ushort InternalID, UpdateMethods updateMethods, NewAge_CAM_Methods Methods, bool ForMultiSelection = false)
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            this.Methods = Methods;

            if (!ForMultiSelection)
            {
                SetThis(this);
            }

            SetPropertyTexts();
            ApplyTypeVisibility();
        }

        /// <summary>Some values only exist for one type.</summary>
        private void ApplyTypeVisibility()
        {
            byte type = Methods.ReturnCamType(InternalID);
            ChangePropertyIsBrowsable(nameof(CAM_SlopeFollow), type == 8);
            ChangePropertyIsBrowsable(nameof(CAM_FlagAimToo), type == 8);
            ChangePropertyIsBrowsable(nameof(CAM_FlagAimOnly), type == 8);
            ChangePropertyIsBrowsable(nameof(CAM_TimeFrame), type == 6);
            ChangePropertyIsBrowsable(nameof(CAM_SwapKeyframe), type != 8 && Methods.ReturnKeyframeCount(InternalID) > 1);
            ApplyPlayer7zVisibility();
        }

        #region Category Ids
        private const int CategoryID0_InternalLineID = 0;
        private const int CategoryID2_LineArray = 2;
        private const int CategoryID3_CAM = 3;
        private const int CategoryID4_Keyframe = 4;
        private const int CategoryID5_Player7z = 5;
        #endregion

        [CustomCategory(aLang.NewAge_InternalLineIDCategory)]
        [CustomDisplayName(aLang.NewAge_InternalLineIDDisplayName)]
        [CustomDescription(aLang.NewAge_InternalLineIDDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1, CategoryID0_InternalLineID)]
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
        [DynamicTypeDescriptor.Id(8, CategoryID2_LineArray)]
        public byte[] Line
        {
            get => Methods.ReturnLine(InternalID);
            set
            {
                int len = Methods.ReturnLine(InternalID).Length;
                byte[] insert = value.Take(len).ToArray();
                byte[] _set = new byte[len];
                insert.CopyTo(_set, 0);
                Methods.SetLine(InternalID, _set);
                RefreshPlayer7z();
            }
        }

        #region CAM header values

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Check_DisplayName)]
        [CustomDescription(aLang.CAM_Check_Description)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x10, CategoryID3_CAM)]
        public string CAM_Check { get => Methods.ReturnCheck(InternalID) ?? Lang.GetAttributeText(aLang.CAM_CheckOk); }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_CamId_DisplayName)]
        [CustomDescription(aLang.CAM_CamId_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x100, CategoryID3_CAM)]
        public byte CAM_CamId
        {
            get => Methods.ReturnCamId(InternalID);
            set { Methods.SetCamId(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Type_DisplayName)]
        [CustomDescription(aLang.CAM_Type_Description)]
        [TypeConverter(typeof(CAM_TypeDropdownConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x200, CategoryID3_CAM)]
        public byte CAM_Type
        {
            get => Methods.ReturnCamType(InternalID);
            set { Methods.SetCamType(InternalID, value); ApplyTypeVisibility(); updateMethods.UpdatePropertyGrid(); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Flags_DisplayName)]
        [CustomDescription(aLang.CAM_Flags_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x300, CategoryID3_CAM)]
        public byte CAM_Flags
        {
            get => Methods.ReturnFlags(InternalID);
            set { Methods.SetFlags(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Distance_DisplayName)]
        [CustomDescription(aLang.CAM_Distance_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x400, CategoryID3_CAM)]
        public float CAM_Distance
        {
            get => Methods.ReturnDistance(InternalID);
            set { Methods.SetDistance(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Unk021_DisplayName)]
        [CustomDescription(aLang.CAM_Unk021_Description)]
        [TypeConverter(typeof(CAM_HexDecTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x500, CategoryID3_CAM)]
        public byte CAM_Unk021
        {
            get => Methods.ReturnUnk021(InternalID);
            set { Methods.SetUnk021(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Unk025_DisplayName)]
        [CustomDescription(aLang.CAM_Unk025_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x3F0, CategoryID3_CAM)]
        public float CAM_Unk025
        {
            get => BitConverter.ToSingle(BitConverter.GetBytes(Methods.ReturnUnk025(InternalID)), 0);
            set { Methods.SetUnk025(InternalID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0)); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Unk027_DisplayName)]
        [CustomDescription(aLang.CAM_Unk027_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x410, CategoryID3_CAM)]
        public float CAM_Unk027
        {
            get => Methods.ReturnUnk027(InternalID);
            set { Methods.SetUnk027(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_SlopeFollow_DisplayName)]
        [CustomDescription(aLang.CAM_SlopeFollow_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x420, CategoryID3_CAM)]
        public float CAM_SlopeFollow
        {
            get { byte[] raw = Methods.ReturnRaw12(InternalID); return raw.Length < 4 ? 0f : BitConverter.ToSingle(raw, 0); }
            set
            {
                byte[] raw = Methods.ReturnRaw12(InternalID);
                if (raw.Length < 4) { return; }
                BitConverter.GetBytes(value).CopyTo(raw, 0);
                Methods.SetRaw12(InternalID, raw);
            }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_Raw12_DisplayName)]
        [CustomDescription(aLang.CAM_Raw12_Description)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x800, CategoryID3_CAM)]
        public byte[] CAM_Raw12
        {
            get => Methods.ReturnRaw12(InternalID);
            set
            {
                int len = 12;
                byte[] insert = value.Take(len).ToArray();
                byte[] _set = new byte[len];
                insert.CopyTo(_set, 0);
                Methods.SetRaw12(InternalID, _set);
                RefreshPlayer7z();
            }
        }

        #endregion

        #region Player7z camera controls
        // "Camera Playback-Visibility Controls v1.1-R": the patch reads the 12 bytes at +0x14 of a Type 6 camera that carries its marker.

        private const byte P7zMarker = 0xDE, P7zCamType = 6;
        private const int P7zAttachedLights = 2, P7zShowItems = 3, P7zShowEffects = 6, P7zCharacter = 7, P7zShowEnemies = 8, P7zRunEnemyAI = 9, P7zShowLeon = 10, P7zShowCompanions = 11;

        private byte GetP7z(int index)
        {
            byte[] raw = Methods.ReturnRaw12(InternalID);
            return raw.Length > index ? raw[index] : (byte)0;
        }

        private void SetP7z(int index, byte value)
        {
            byte[] raw = Methods.ReturnRaw12(InternalID);
            if (raw.Length <= index) { return; }
            raw[index] = value;
            Methods.SetRaw12(InternalID, raw);
        }

        private void ApplyPlayer7zVisibility()
        {
            bool available = SldPreview.SaveAllExclusionUnlocked && Methods.ReturnCamType(InternalID) == P7zCamType;
            ChangePropertyIsBrowsable(nameof(P7zCam_Enabled), available);
            bool fields = available && P7zCam_Enabled;
            foreach (string name in new[] { nameof(P7zCam_AttachedLights), nameof(P7zCam_ShowItems), nameof(P7zCam_ShowEffects), nameof(P7zCam_Character),
                nameof(P7zCam_ShowEnemies), nameof(P7zCam_RunEnemyAI), nameof(P7zCam_ShowLeon), nameof(P7zCam_ShowCompanions) })
            {
                ChangePropertyIsBrowsable(name, fields);
            }
        }

        private void RefreshPlayer7z()
        {
            if (!SldPreview.SaveAllExclusionUnlocked) { return; }
            ApplyPlayer7zVisibility();
            updateMethods.UpdatePropertyGrid();
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_Enabled_DisplayName)]
        [CustomDescription(aLang.P7zCam_Enabled_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2000, CategoryID5_Player7z)]
        public bool P7zCam_Enabled
        {
            get => GetP7z(0) == P7zMarker && GetP7z(1) == P7zMarker;
            set
            {
                if (value == P7zCam_Enabled) { return; }
                byte[] raw = Methods.ReturnRaw12(InternalID);
                if (raw.Length != 12) { return; }
                raw[0] = raw[1] = value ? P7zMarker : (byte)0;
                if (value)
                {
                    // the original file can hold anything here; [4] and [5] are reserved and stay as they are
                    foreach (int i in new[] { P7zShowItems, P7zShowEnemies, P7zShowLeon, P7zShowCompanions }) { if (raw[i] > 3) raw[i] = 0; }
                    if (raw[P7zAttachedLights] > 1) raw[P7zAttachedLights] = 0;
                    if (raw[P7zShowEffects] > 6) raw[P7zShowEffects] = 0;
                    if (raw[P7zRunEnemyAI] > 2) raw[P7zRunEnemyAI] = 0;
                    if (raw[P7zCharacter] == 3 || raw[P7zCharacter] > 4) { raw[P7zCharacter] = 0; }
                }
                Methods.SetRaw12(InternalID, raw);
                RefreshPlayer7z();
            }
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_Character_DisplayName)]
        [CustomDescription(aLang.P7zCam_Character_Description)]
        [TypeConverter(typeof(P7zCamCharacterConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2001, CategoryID5_Player7z)]
        public byte P7zCam_Character
        {
            get => GetP7z(P7zCharacter);
            set => SetP7z(P7zCharacter, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_ShowLeon_DisplayName)]
        [CustomDescription(aLang.P7zCam_ShowLeon_Description)]
        [TypeConverter(typeof(P7zCamShowConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2002, CategoryID5_Player7z)]
        public byte P7zCam_ShowLeon
        {
            get => GetP7z(P7zShowLeon);
            set => SetP7z(P7zShowLeon, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_ShowCompanions_DisplayName)]
        [CustomDescription(aLang.P7zCam_ShowCompanions_Description)]
        [TypeConverter(typeof(P7zCamShowConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2003, CategoryID5_Player7z)]
        public byte P7zCam_ShowCompanions
        {
            get => GetP7z(P7zShowCompanions);
            set => SetP7z(P7zShowCompanions, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_ShowEnemies_DisplayName)]
        [CustomDescription(aLang.P7zCam_ShowEnemies_Description)]
        [TypeConverter(typeof(P7zCamShowConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2004, CategoryID5_Player7z)]
        public byte P7zCam_ShowEnemies
        {
            get => GetP7z(P7zShowEnemies);
            set => SetP7z(P7zShowEnemies, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_RunEnemyAI_DisplayName)]
        [CustomDescription(aLang.P7zCam_RunEnemyAI_Description)]
        [TypeConverter(typeof(P7zCamRunConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2005, CategoryID5_Player7z)]
        public byte P7zCam_RunEnemyAI
        {
            get => GetP7z(P7zRunEnemyAI);
            set => SetP7z(P7zRunEnemyAI, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_ShowEffects_DisplayName)]
        [CustomDescription(aLang.P7zCam_ShowEffects_Description)]
        [TypeConverter(typeof(P7zCamEffectsConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2006, CategoryID5_Player7z)]
        public byte P7zCam_ShowEffects
        {
            get => GetP7z(P7zShowEffects);
            set => SetP7z(P7zShowEffects, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_RunEffects_DisplayName)]
        [CustomDescription(aLang.P7zCam_RunEffects_Description)]
        [TypeConverter(typeof(P7zCamAttachedLightsConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2007, CategoryID5_Player7z)]
        public byte P7zCam_AttachedLights
        {
            get => GetP7z(P7zAttachedLights);
            set => SetP7z(P7zAttachedLights, value);
        }

        [CustomCategory(aLang.P7zCam_Category)]
        [CustomDisplayName(aLang.P7zCam_ShowItems_DisplayName)]
        [CustomDescription(aLang.P7zCam_ShowItems_Description)]
        [TypeConverter(typeof(P7zCamShowConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(false)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x2008, CategoryID5_Player7z)]
        public byte P7zCam_ShowItems
        {
            get => GetP7z(P7zShowItems);
            set => SetP7z(P7zShowItems, value);
        }

        #endregion

        #region flags

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_FlagOffset_DisplayName)]
        [CustomDescription(aLang.CAM_Flags_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x310, CategoryID3_CAM)]
        public bool CAM_FlagOffset
        {
            get => (Methods.ReturnFlags(InternalID) & 1) != 0;
            set { Methods.SetFlags(InternalID, SetBit(Methods.ReturnFlags(InternalID), 1, value)); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_FlagAimToo_DisplayName)]
        [CustomDescription(aLang.CAM_Flags_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x311, CategoryID3_CAM)]
        public bool CAM_FlagAimToo
        {
            get => (Methods.ReturnFlags(InternalID) & 16) != 0;
            set { Methods.SetFlags(InternalID, SetBit(Methods.ReturnFlags(InternalID), 16, value)); }
        }

        [CustomCategory(aLang.NewAge_CAM_Category)]
        [CustomDisplayName(aLang.CAM_FlagAimOnly_DisplayName)]
        [CustomDescription(aLang.CAM_Flags_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x312, CategoryID3_CAM)]
        public bool CAM_FlagAimOnly
        {
            get => (Methods.ReturnFlags(InternalID) & 32) != 0;
            set { Methods.SetFlags(InternalID, SetBit(Methods.ReturnFlags(InternalID), 32, value)); }
        }

        private static byte SetBit(byte b, int bit, bool on)
        {
            return on ? (byte)(b | bit) : (byte)(b & ~bit);
        }

        #endregion

        #region keyframes

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_KeyframeCount_DisplayName)]
        [CustomDescription(aLang.CAM_KeyframeCount_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1000, CategoryID4_Keyframe)]
        public int CAM_KeyframeCount
        {
            get => Methods.ReturnKeyframeCount(InternalID);
            set { Methods.SetKeyframeCount(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_SelectedKeyframe_DisplayName)]
        [CustomDescription(aLang.CAM_SelectedKeyframe_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x1001, CategoryID4_Keyframe)]
        public int CAM_SelectedKeyframe
        {
            get => Methods.ReturnSelectedKeyframe(InternalID);
            set { updateMethods.SelectCamKeyframe?.Invoke(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [SldName("Swap Keyframe Index")]
        [SldDescription("Enter another zero-based index to swap its position, direction, FOV and roll with this keyframe. Timeline times stay in their original slots.")]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x1002, CategoryID4_Keyframe)]
        public int CAM_SwapKeyframe
        {
            get => Methods.ReturnSelectedKeyframe(InternalID);
            set
            {
                if (Methods.SwapKeyframes(InternalID, value))
                    updateMethods.SelectCamKeyframe?.Invoke(InternalID, value);
            }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_PosX_DisplayName)]
        [CustomDescription(aLang.CAM_Pos_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1010, CategoryID4_Keyframe)]
        public float CAM_PosX
        {
            get => Methods.ReturnPosX(InternalID);
            set { Methods.SetPosX(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_PosY_DisplayName)]
        [CustomDescription(aLang.CAM_Pos_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1011, CategoryID4_Keyframe)]
        public float CAM_PosY
        {
            get => Methods.ReturnPosY(InternalID);
            set { Methods.SetPosY(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_PosZ_DisplayName)]
        [CustomDescription(aLang.CAM_Pos_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1012, CategoryID4_Keyframe)]
        public float CAM_PosZ
        {
            get => Methods.ReturnPosZ(InternalID);
            set { Methods.SetPosZ(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_TargetX_DisplayName)]
        [CustomDescription(aLang.CAM_Target_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1020, CategoryID4_Keyframe)]
        public float CAM_TargetX
        {
            get => Methods.ReturnTargetX(InternalID);
            set { Methods.SetTargetX(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_TargetY_DisplayName)]
        [CustomDescription(aLang.CAM_Target_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1021, CategoryID4_Keyframe)]
        public float CAM_TargetY
        {
            get => Methods.ReturnTargetY(InternalID);
            set { Methods.SetTargetY(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_TargetZ_DisplayName)]
        [CustomDescription(aLang.CAM_Target_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1022, CategoryID4_Keyframe)]
        public float CAM_TargetZ
        {
            get => Methods.ReturnTargetZ(InternalID);
            set { Methods.SetTargetZ(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_Zoom_DisplayName)]
        [CustomDescription(aLang.CAM_Zoom_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1030, CategoryID4_Keyframe)]
        public float CAM_Zoom
        {
            get => Methods.ReturnZoom(InternalID);
            set { Methods.SetZoom(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_Fov_DisplayName)]
        [CustomDescription(aLang.CAM_Fov_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1040, CategoryID4_Keyframe)]
        public float CAM_Fov
        {
            get => Methods.ReturnFov(InternalID);
            set { Methods.SetFov(InternalID, value); }
        }

        [CustomCategory(aLang.NewAge_CAMKeys_Category)]
        [CustomDisplayName(aLang.CAM_TimeFrame_DisplayName)]
        [CustomDescription(aLang.CAM_TimeFrame_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(0x1050, CategoryID4_Keyframe)]
        public ushort CAM_TimeFrame
        {
            get => Methods.ReturnTimeFrame(InternalID);
            set { Methods.SetTimeFrame(InternalID, value); }
        }

        #endregion
    }

    // CAM_HexDecTypeConverter already defined in RTP_SharedTypeConverters.cs (identical implementation) - not duplicated here
}
