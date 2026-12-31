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
    /// <summary>Property grid of one SAT / EAT face (three vertices + status bytes).</summary>
    [DefaultProperty(nameof(PROP_A_X))]
    public class NewAge_Collision_Property : NewFormatPropertyBase
    {
        private readonly bool isEat;
        public override Type GetClassType() { return typeof(NewAge_Collision_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return (isEat ? DataBase.FileEAT : DataBase.FileSAT)?.Lines; } }
        protected override GroupType Group { get { return isEat ? GroupType.EAT : GroupType.SAT; } }

        public NewAge_Collision_Property(ushort InternalID, UpdateMethods updateMethods, bool isEat) : base()
        {
            this.isEat = isEat;
            Init(InternalID, updateMethods);
        }

        protected override void SetFloatType(bool IsHex) { }

        private File_Collision_Group File { get { return isEat ? DataBase.FileEAT : DataBase.FileSAT; } }

        public bool IsEat { get { return isEat; } }

        private void Edited()
        {
            File_Collision_Group f = File;
            if (f != null)
            {
                f.Touch();
                if (!isEatFlagEdit) f.RefreshNormalKeepSide(InternalID);
            }
            isEatFlagEdit = false;
            updateMethods.UpdateOrbitCamera();
            updateMethods.UpdateGL();
            updateMethods.UpdateTreeViewObjs();
        }
        private bool isEatFlagEdit = false;

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_A_X_Name)]
        [CustomDescription(aLang.Col_VertexA_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(20, 1)]
        public float PROP_A_X
        {
            get => F(0);
            set { SetF(0, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_A_Y_Name)]
        [CustomDescription(aLang.Col_VertexA_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(25, 1)]
        public float PROP_A_Y
        {
            get => F(4);
            set { SetF(4, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_A_Z_Name)]
        [CustomDescription(aLang.Col_VertexA_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(30, 1)]
        public float PROP_A_Z
        {
            get => F(8);
            set { SetF(8, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_B_X_Name)]
        [CustomDescription(aLang.Col_VertexB_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(40, 1)]
        public float PROP_B_X
        {
            get => F(12);
            set { SetF(12, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_B_Y_Name)]
        [CustomDescription(aLang.Col_VertexB_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(45, 1)]
        public float PROP_B_Y
        {
            get => F(16);
            set { SetF(16, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_B_Z_Name)]
        [CustomDescription(aLang.Col_VertexB_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(50, 1)]
        public float PROP_B_Z
        {
            get => F(20);
            set { SetF(20, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_C_X_Name)]
        [CustomDescription(aLang.Col_VertexC_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(60, 1)]
        public float PROP_C_X
        {
            get => F(24);
            set { SetF(24, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_C_Y_Name)]
        [CustomDescription(aLang.Col_VertexC_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(65, 1)]
        public float PROP_C_Y
        {
            get => F(28);
            set { SetF(28, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Vertices)]
        [CustomDisplayName(aLang.Col_C_Z_Name)]
        [CustomDescription(aLang.Col_VertexC_Desc)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(70, 1)]
        public float PROP_C_Z
        {
            get => F(32);
            set { SetF(32, value); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Flags)]
        [CustomDisplayName(aLang.Col_Preset_Name)]
        [CustomDescription(aLang.Col_Preset_Desc)]
        [TypeConverter(typeof(CollisionPresetGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(79, 1)]
        public ByteObjForListBox PROP_Preset
        {
            get => SldByteGridComboBox.Get(isEat ? CollisionFlagLists.EatPresetList : CollisionFlagLists.SatPresetList, CollisionFlagLists.FindPreset(isEat, B(48), B(49), B(50)));
            set
            {
                if (value == null || value.ID == CollisionFlagLists.PresetCustom) return;
                CollisionFlagLists.Preset[] list = isEat ? CollisionFlagLists.EatPresets : CollisionFlagLists.SatPresets;
                if (value.ID >= list.Length) return;
                SetB(48, list[value.ID].Blue); SetB(49, list[value.ID].Green); SetB(50, list[value.ID].Red);
                isEatFlagEdit = true; Edited();
            }
        }

        [CustomCategory(aLang.Col_Cat_Flags)]
        [CustomDisplayName(aLang.Col_Blue_Name)]
        [CustomDescription(aLang.Col_Blue_Desc)]
        [TypeConverter(typeof(CollisionBlueGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(80, 1)]
        public ByteObjForListBox PROP_Blue
        {
            get => SldByteGridComboBox.Get((isEat ? CollisionFlagLists.EatBlue : CollisionFlagLists.SatBlue), B(48));
            set { SetB(48, value.ID); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Flags)]
        [CustomDisplayName(aLang.Col_Green_Name)]
        [CustomDescription(aLang.Col_Green_Desc)]
        [TypeConverter(typeof(CollisionGreenGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(81, 1)]
        public ByteObjForListBox PROP_Green
        {
            get => SldByteGridComboBox.Get((isEat ? CollisionFlagLists.EatGreen : CollisionFlagLists.SatGreen), B(49));
            set { SetB(49, value.ID); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Flags)]
        [CustomDisplayName(aLang.Col_Red_Name)]
        [CustomDescription(aLang.Col_Red_Desc)]
        [TypeConverter(typeof(CollisionRedGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(82, 1)]
        public ByteObjForListBox PROP_Red
        {
            get => SldByteGridComboBox.Get((isEat ? CollisionFlagLists.EatRed : CollisionFlagLists.SatRed), B(50));
            set { SetB(50, value.ID); Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Flags)]
        [CustomDisplayName(aLang.Col_Flags_Name)]
        [CustomDescription(aLang.Col_Flags_Desc)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(90, 0)]
        public byte[] PROP_Flags
        {
            get => A(0x30, 3);
            set { if (value == null) return; SetA(0x30, 3, value); isEatFlagEdit = true; Edited(); }
        }

        [CustomCategory(aLang.Col_Cat_Flags)]
        [CustomDisplayName(aLang.Col_Block_Name)]
        [CustomDescription(aLang.Col_Block_Desc)]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(95, 1)]
        public byte PROP_Block
        {
            get => B(0x33);
            set { SetB(0x33, value); isEatFlagEdit = true; Edited(); }
        }
    }
}
