using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomCollection;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{

    [DefaultProperty("Order")]
    [TypeConverter(typeof(GenericConverter))]
    public class EnemyProperty : GenericProperty, IInternalID, IEnemyEquipment
    {
        private ushort InternalID = ushort.MaxValue;
        private GroupType groupType = GroupType.ESL;

        private EnemyMethods Methods = null;
        private UpdateMethods updateMethods = null;

        public ushort GetInternalID()
        {
            return InternalID;
        }

        public GroupType GetGroupType()
        {
            return groupType;
        }

        public EnemyProperty(EnemyProperty prop) 
        {
            EnemyPropertyConstructor(prop.InternalID, prop.updateMethods, prop.Methods, false);
        }

        public EnemyProperty(ushort InternalID, UpdateMethods updateMethods, EnemyMethods Methods, bool ForMultiSelection = false) : base()
        {
            EnemyPropertyConstructor(InternalID, updateMethods, Methods, ForMultiSelection);
        }

        private void EnemyPropertyConstructor(ushort InternalID, UpdateMethods updateMethods, EnemyMethods Methods, bool ForMultiSelection = false)
        {
            this.InternalID = InternalID;
            this.Methods = Methods;
            this.updateMethods = updateMethods;

            if (!ForMultiSelection)
            {
                SetThis(this);
                RefreshSpeedScaleVisibility(Methods.ReturnOffset0x00Enable(InternalID));
            }
           
            if (SldPreview.SaveAllExclusionUnlocked)
            {
                ChangePropertyName("ESL_HX0A", Lang.T("P7z: Marked AEV Group (0A, BE 20/60)"));
                ChangePropertyName("ESL_HX1B", Lang.T("P7z: AEV Group (1B, BE 00/40)"));
                ChangePropertyName("ESL_HX1C", Lang.T("P7z: Motion % low (1C)"));
                ChangePropertyName("ESL_HX1D", Lang.T("P7z: Motion % high (1D)"));
                ChangePropertyName("ESL_HX1E", Lang.T("P7z: Scale % low (1E)"));
                ChangePropertyName("ESL_HX1F", Lang.T("P7z: Scale % high (1F)"));
            }

            // ForMultiSelection // a remover
            ChangePropertyIsBrowsable("Category_OrderCategory", false);
            ChangePropertyIsBrowsable("Category_AssociatedSpecialEventCategory", false);
            ChangePropertyIsBrowsable("Category_LineArrayCategory", false);
            ChangePropertyIsBrowsable("Category_EnemyCategory", false);
        }

        #region Category Ids
        private const int CategoryID0_Order = 0;
        private const int CategoryID1_AssociatedSpecialEvent = 1;
        private const int CategoryID2_LineArray = 2;
        private const int CategoryID3_Enemy = 3;
        #endregion


        #region Category property

        [CustomCategory(aLang.Enemy_OrderCategory)]
        [DisplayName("")]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(0, CategoryID0_Order)]
        public string Category_OrderCategory { get => Lang.GetAttributeText(aLang.Enemy_OrderCategory); set { } }

        [CustomCategory(aLang.Enemy_AssociatedSpecialEventCategory)]
        [DisplayName("")]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(2, CategoryID1_AssociatedSpecialEvent)]
        public string Category_AssociatedSpecialEventCategory { get => Lang.GetAttributeText(aLang.Enemy_AssociatedSpecialEventCategory); set { } }

        [CustomCategory(aLang.Enemy_LineArrayCategory)]
        [DisplayName("")]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(7, CategoryID2_LineArray)]
        public string Category_LineArrayCategory { get => Lang.GetAttributeText(aLang.Enemy_LineArrayCategory); set { } }


        [CustomCategory(aLang.EnemyCategory)]
        [DisplayName("")]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(false)]
        [DynamicTypeDescriptor.Id(9, CategoryID3_Enemy)]
        public string Category_EnemyCategory { get => Lang.GetAttributeText(aLang.EnemyCategory); set { } }

        #endregion

        #region parte1

        [CustomCategory(aLang.Enemy_OrderCategory)]
        [CustomDisplayName(aLang.Enemy_OrderDisplayName)]
        [CustomDescription(aLang.Enemy_OrderDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1, CategoryID0_Order)]
        public string Order { get => "0x" + GetInternalID().ToString("X2"); }

        [CustomCategory(aLang.Enemy_AssociatedSpecialEventCategory)]
        [CustomDisplayName(aLang.Enemy_AssociatedSpecialEventTypeDisplayName)]
        [CustomDescription(aLang.Enemy_AssociatedSpecialEventTypeDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(3, CategoryID1_AssociatedSpecialEvent)]
        public string AssociatedSpecialEventType { get { return DataBase.Extras.AssociatedSpecialEventType(RefInteractionType.Enemy, InternalID); } }

        [CustomCategory(aLang.Enemy_AssociatedSpecialEventCategory)]
        [CustomDisplayName(aLang.Enemy_AssociatedSpecialEventFromSpecialIndexDisplayName)]
        [CustomDescription(aLang.Enemy_AssociatedSpecialEventFromSpecialIndexFromDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(4, CategoryID1_AssociatedSpecialEvent)]
        public string AssociatedSpecialEventFromSpecialIndex { get { return DataBase.Extras.AssociatedSpecialEventFromSpecialIndex(RefInteractionType.Enemy, InternalID); } }

        [CustomCategory(aLang.Enemy_AssociatedSpecialEventCategory)]
        [CustomDisplayName(aLang.Enemy_AssociatedSpecialEventObjNameDisplayName)]
        [CustomDescription(aLang.Enemy_AssociatedSpecialEventObjNameDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(5, CategoryID1_AssociatedSpecialEvent)]
        public string AssociatedSpecialEventObjName { get { return DataBase.Extras.AssociatedSpecialEventObjName(RefInteractionType.Enemy, InternalID); } }    

        [CustomCategory(aLang.Enemy_AssociatedSpecialEventCategory)]
        [CustomDisplayName(aLang.Enemy_AssociatedSpecialEventFromFileDisplayName)]
        [CustomDescription(aLang.Enemy_AssociatedSpecialEventFromFileFromDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(6, CategoryID1_AssociatedSpecialEvent)]
        public string AssociatedSpecialEventFromFile { get { return DataBase.Extras.AssociatedSpecialEventFromFile(RefInteractionType.Enemy, InternalID); } }


        [CustomCategory(aLang.Enemy_LineArrayCategory)]
        [CustomDisplayName(aLang.Enemy_LineArrayDisplayName)]
        [CustomDescription(aLang.Enemy_LineArrayDescription)]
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
                byte[] _set = new byte[32];
                byte[] insert = value.Take(32).ToArray();
                byte[] current = Methods.ReturnLine(InternalID) ?? new byte[32];
                current.CopyTo(_set, 0);
                insert.CopyTo(_set, 0);
                Methods.SetLine(InternalID, _set);
                updateMethods.UpdateGL();
            } 
        }


        #endregion


        #region  // propriedades do imimigo

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_ENABLE_Byte_Name)]
        [CustomDescription(aLang.ESL_ENABLE_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(100, CategoryID3_Enemy)]
        public byte ESL_ENABLE
        {
            get => Methods.ReturnOffset0x00Enable(InternalID);
            set
            {
                Methods.SetOffset0x00Enable(InternalID, value);
                RefreshSpeedScaleVisibility(value);
                updateMethods.UpdateGL();
            }
        }

        /// <summary>
        /// "Speed Enemy" / "Scale Enemy" only have effect in-game when ENABLE is 0x40 or 0x41 —
        /// in that case they're shown and the raw HX1C-1F bytes they cover are hidden (since
        /// editing them directly would silently conflict with the % values). Otherwise (ENABLE
        /// is anything else, e.g. 0x00 or 0x01) it's the opposite: HX1C-1F show normally and
        /// Speed/Scale are hidden, since the % interpretation doesn't apply. Exactly one of the
        /// two representations is ever visible at a time.
        /// </summary>
        private void RefreshSpeedScaleVisibility(byte enableValue)
        {
            bool showSpeedScale = enableValue == 0x40 || enableValue == 0x41 || enableValue == 0x60;
            ChangePropertyIsBrowsable(nameof(ESL_SpeedEnemy), showSpeedScale);
            ChangePropertyIsBrowsable(nameof(ESL_ScaleEnemy), showSpeedScale);
            ChangePropertyIsBrowsable(nameof(ESL_HX1C), !showSpeedScale);
            ChangePropertyIsBrowsable(nameof(ESL_HX1D), !showSpeedScale);
            ChangePropertyIsBrowsable(nameof(ESL_HX1E), !showSpeedScale);
            ChangePropertyIsBrowsable(nameof(ESL_HX1F), !showSpeedScale);
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_ENABLE_List_Name)]
        [CustomDescription(aLang.ESL_ENABLE_Byte_Description)]
        [TypeConverter(typeof(EnemyEnableGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(200, CategoryID3_Enemy)]
        public ByteObjForListBox ESL_ENABLE_ListBox
        {
            get
            {
                byte v = Methods.ReturnOffset0x00Enable(InternalID);
                if (ListBoxProperty.EnemyEnableList.ContainsKey(v))
                {
                    return ListBoxProperty.EnemyEnableList[v];
                }
                else
                {
                    return new ByteObjForListBox(0xFF, "XX: " + Lang.GetAttributeText(aLang.ListBoxAnotherValue));
                }
            }
            set
            {
                if (value.ID < 0xFF)
                {
                    Methods.SetOffset0x00Enable(InternalID, value.ID);
                    RefreshSpeedScaleVisibility(value.ID);
                    updateMethods.UpdateGL();
                }
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_ENEMY_ID_UshotUnflip_Name)]
        [CustomDescription(aLang.ESL_ENEMY_ID_UshotUnflip_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(300, CategoryID3_Enemy)]
        public ushort ESL_ENEMY_ID
        {
            get => Methods.ReturnEnemyID(InternalID);
            set
            {
                Methods.SetEnemyID(InternalID, value);
                updateMethods.UpdateGL();
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_ENEMY_ID_List_Name)]
        [CustomDescription(aLang.ESL_ENEMY_ID_UshotUnflip_Description)]
        [TypeConverter(typeof(EnemyIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(400, CategoryID3_Enemy)]
        public UshortObjForListBox ESL_ENEMY_ID_ListBox
        {
            get
            {
                ushort v = Methods.ReturnEnemyID(InternalID);
                string sv = v.ToString("X4");
                string svff = sv[0].ToString() + sv[1].ToString() + "FF";
                ushort vff = ushort.Parse(svff, System.Globalization.NumberStyles.HexNumber);
                if (ListBoxProperty.EnemiesList.ContainsKey(v))
                {
                    return ListBoxProperty.EnemiesList[v];
                }
                else if (DataBase.EnemiesIDs.ContainsKey(vff) && vff != 0xFFFF)
                {
                    return new UshortObjForListBox(vff, sv[0].ToString() + sv[1].ToString() + "XX: " + DataBase.EnemiesIDs[vff].Description);
                }
                else
                {
                    return new UshortObjForListBox(0xFFFF, "XXXX: " + Lang.GetAttributeText(aLang.ListBoxUnknownEnemy));
                }
            }
            set
            {
                if (value.ID < 0xFFFF)
                {
                    Methods.SetEnemyID(InternalID, value.ID);
                    updateMethods.UpdateGL();
                }
            }
        }




        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX03_Byte_Name)]
        [CustomDescription(aLang.ESL_HX03_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(500, CategoryID3_Enemy)]
        public byte ESL_HX03
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x03);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x03, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX03_ActionList_Name)]
        [TypeConverter(typeof(ActionTypeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(550, CategoryID3_Enemy)]
        public ByteObjForListBox ESL_HX03_ActionList
        {
            get
            {
                byte v = Methods.ReturnByteFromPosition(InternalID, 0x03);
                if (ListBoxProperty.ActionTypeList.ContainsKey(v))
                {
                    return ListBoxProperty.ActionTypeList[v];
                }
                else
                {
                    return new ByteObjForListBox(v, v.ToString("X2") + ": Unknown");
                }
            }
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x03, value.ID);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX04_Byte_Name)]
        [CustomDescription(aLang.ESL_HX04_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(600, CategoryID3_Enemy)]
        public byte ESL_HX04
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x04);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x04, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX05_Byte_Name)]
        [CustomDescription(aLang.ESL_HX05_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(700, CategoryID3_Enemy)]
        public byte ESL_HX05
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x05);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x05, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_Equip1_List_Name)]
        [CustomDescription(aLang.ESL_HX05_Byte_Description)]
        [TypeConverter(typeof(EnemyEquip1GridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(750, CategoryID3_Enemy)]
        public ByteObjForListBox ESL_HX05_List
        {
            get => EquipValue(5);
            set => SetEquip(5, value);
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX06_Byte_Name)]
        [CustomDescription(aLang.ESL_HX06_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(800, CategoryID3_Enemy)]
        public byte ESL_HX06
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x06);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x06, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_Equip2_List_Name)]
        [CustomDescription(aLang.ESL_HX06_Byte_Description)]
        [TypeConverter(typeof(EnemyEquip2GridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(850, CategoryID3_Enemy)]
        public ByteObjForListBox ESL_HX06_List
        {
            get => EquipValue(6);
            set => SetEquip(6, value);
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX07_Byte_Name)]
        [CustomDescription(aLang.ESL_HX07_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(900, CategoryID3_Enemy)]
        public byte ESL_HX07
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x07);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x07, value);
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_Weapon_List_Name)]
        [CustomDescription(aLang.ESL_HX07_Byte_Description)]
        [TypeConverter(typeof(EnemyWeaponGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(950, CategoryID3_Enemy)]
        public ByteObjForListBox ESL_HX07_List
        {
            get => EquipValue(7);
            set => SetEquip(7, value);
        }

        [Browsable(false)]
        public ushort EquipmentEnemy { get { return ESL_ENEMY_ID; } }

        public byte GetEquipByte(int offset)
        {
            return Methods.ReturnByteFromPosition(InternalID, (byte)offset);
        }

        private ByteObjForListBox EquipValue(int offset)
        {
            byte v = GetEquipByte(offset);
            foreach (var o in EmEquip.Options(ESL_ENEMY_ID, offset))
            {
                if (o.Key == v) return new ByteObjForListBox(v, o.Value);
            }
            return new ByteObjForListBox(v, v.ToString("X2") + " : Other");
        }

        private void SetEquip(int offset, ByteObjForListBox value)
        {
            if (value == null) return;
            Methods.SetByteFromPosition(InternalID, (byte)offset, value.ID);
            updateMethods.UpdateGL();
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_EnemyLifeAmount_Short_Name)]
        [CustomDescription(aLang.ESL_EnemyLifeAmount_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1000, CategoryID3_Enemy)]
        public short ESL_LIFE
        {
            get => Methods.ReturnLife(InternalID);
            set
            {
                Methods.SetLife(InternalID, value);
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX0A_Byte_Name)]
        [CustomDescription(aLang.ESL_HX0A_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1100, CategoryID3_Enemy)]
        public byte ESL_HX0A
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x0A);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x0A, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX0B_Byte_Name)]
        [CustomDescription(aLang.ESL_HX0B_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1200, CategoryID3_Enemy)]
        public byte ESL_HX0B
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x0B);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x0B, value);
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_PositionX_Short_Name)]
        [CustomDescription(aLang.ESL_PositionX_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1300, CategoryID3_Enemy)]
        public short ESL_PositionX
        {
            get => Methods.ReturnPositionX(InternalID);
            set
            {
                Methods.SetPositionX(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_PositionY_Short_Name)]
        [CustomDescription(aLang.ESL_PositionY_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1400, CategoryID3_Enemy)]
        public short ESL_PositionY
        {
            get => Methods.ReturnPositionY(InternalID);
            set
            {
                Methods.SetPositionY(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_PositionZ_Short_Name)]
        [CustomDescription(aLang.ESL_PositionZ_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1500, CategoryID3_Enemy)]
        public short ESL_PositionZ
        {
            get => Methods.ReturnPositionZ(InternalID);
            set
            {
                Methods.SetPositionZ(InternalID, value);
                updateMethods.UpdateGL();
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_AngleX_Short_Name)]
        [CustomDescription(aLang.ESL_AngleX_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1600, CategoryID3_Enemy)]
        public short ESL_RotationX
        {
            get => Methods.ReturnRotationX(InternalID);
            set
            {
                Methods.SetRotationX(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_AngleY_Short_Name)]
        [CustomDescription(aLang.ESL_AngleY_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1700, CategoryID3_Enemy)]
        public short ESL_RotationY
        {
            get => Methods.ReturnRotationY(InternalID);
            set
            {
                Methods.SetRotationY(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_AngleZ_Short_Name)]
        [CustomDescription(aLang.ESL_AngleZ_Short_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNegativeNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1800, CategoryID3_Enemy)]
        public short ESL_RotationZ
        {
            get => Methods.ReturnRotationZ(InternalID);
            set
            {
                Methods.SetRotationZ(InternalID, value);
                updateMethods.UpdateGL();
            }
        }


        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_ROOM_ID_Ushort_Name)]
        [CustomDescription(aLang.ESL_ROOM_ID_Ushort_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(1900, CategoryID3_Enemy)]
        public ushort ESL_ROOM_ID
        {
            get => Methods.ReturnRoomID(InternalID);
            set
            {
                Methods.SetRoomID(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX1A_Byte_Name)]
        [CustomDescription(aLang.ESL_HX1A_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2000, CategoryID3_Enemy)]
        public byte ESL_HX1A
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1A);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1A, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX1B_Byte_Name)]
        [CustomDescription(aLang.ESL_HX1B_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2100, CategoryID3_Enemy)]
        public byte ESL_HX1B
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1B);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1B, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX1C_Byte_Name)]
        [CustomDescription(aLang.ESL_HX1C_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2200, CategoryID3_Enemy)]
        public byte ESL_HX1C
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1C);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1C, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX1D_Byte_Name)]
        [CustomDescription(aLang.ESL_HX1D_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2300, CategoryID3_Enemy)]
        public byte ESL_HX1D
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1D);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1D, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX1E_Byte_Name)]
        [CustomDescription(aLang.ESL_HX1E_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2400, CategoryID3_Enemy)]
        public byte ESL_HX1E
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1E);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1E, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_HX1F_Byte_Name)]
        [CustomDescription(aLang.ESL_HX1F_Byte_Description)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2500, CategoryID3_Enemy)]
        public byte ESL_HX1F
        {
            get => Methods.ReturnByteFromPosition(InternalID, 0x1F);
            set
            {
                Methods.SetByteFromPosition(InternalID, 0x1F, value);
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_SpeedEnemy_Name)]
        [CustomDescription(aLang.ESL_SpeedEnemy_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2600, CategoryID3_Enemy)]
        public ushort ESL_SpeedEnemy
        {
            get => Methods.ReturnSpeedEnemyPercent(InternalID);
            set
            {
                if (value > 999) { value = 999; }
                Methods.SetSpeedEnemyPercent(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        [CustomCategory(aLang.EnemyCategory)]
        [CustomDisplayName(aLang.ESL_ScaleEnemy_Name)]
        [CustomDescription(aLang.ESL_ScaleEnemy_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(2700, CategoryID3_Enemy)]
        public ushort ESL_ScaleEnemy
        {
            get => Methods.ReturnScaleEnemyPercent(InternalID);
            set
            {
                if (value > 999) { value = 999; }
                Methods.SetScaleEnemyPercent(InternalID, value);
                updateMethods.UpdateGL();
            }
        }

        #endregion


        #region Search Methods

        public ushort ReturnUshortFirstSearchSelect() 
        {
            ushort v = Methods.ReturnEnemyID(InternalID);
            string sv = v.ToString("X4");
            string svff = sv[0].ToString() + sv[1].ToString() + "00";
            ushort vff = ushort.Parse(svff, System.Globalization.NumberStyles.HexNumber);
            if (ListBoxProperty.EnemiesList.ContainsKey(v))
            {
                return v;
            }
            else if (ListBoxProperty.EnemiesList.ContainsKey(vff))
            {
                return vff;
            }
            return v;
        }

        public void Searched(object obj) 
        {
            if (obj is UshortObjForListBox ushortObj)
            {
                Methods.SetEnemyID(InternalID, ushortObj.ID);
                updateMethods.UpdateTreeViewObjs();
                updateMethods.UpdatePropertyGrid();
                updateMethods.UpdateGL();
            }
        }

        #endregion
    }


}
