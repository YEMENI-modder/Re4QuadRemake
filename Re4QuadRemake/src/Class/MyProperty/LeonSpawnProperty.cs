using System;
using System.ComponentModel;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>PropertyGrid view of Leon's first-map spawn (position + facing angle).</summary>
    [DefaultProperty(nameof(InternalLineID))]
    public class LeonSpawnProperty : GenericProperty, IInternalID
    {
        public override Type GetClassType()
        {
            return typeof(LeonSpawnProperty);
        }

        private const GroupType groupType = GroupType.LEON_SPAWN;

        private ushort InternalID = LeonSpawnGroup.NodeId;
        private LeonSpawnGroup Data = null;
        private UpdateMethods updateMethods = null;

        public ushort GetInternalID()
        {
            return InternalID;
        }

        public GroupType GetGroupType()
        {
            return groupType;
        }

        public LeonSpawnProperty(ushort InternalID, UpdateMethods updateMethods, LeonSpawnGroup Data) : base()
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            this.Data = Data;
            SetThis(this);
        }

        #region Category Ids
        private const int CategoryID0_InternalLineID = 0;
        private const int CategoryID1_Spawn = 1;
        #endregion

        [CustomCategory(aLang.NewAge_InternalLineIDCategory)]
        [CustomDisplayName(aLang.NewAge_InternalLineIDDisplayName)]
        [CustomDescription(aLang.NewAge_InternalLineIDDescription)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1, CategoryID0_InternalLineID)]
        public string InternalLineID { get => GetInternalID().ToString(); }

        [CustomCategory(aLang.NewAge_LeonSpawn_Category)]
        [CustomDisplayName(aLang.LeonSpawn_PosX_DisplayName)]
        [CustomDescription(aLang.LeonSpawn_Pos_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x100, CategoryID1_Spawn)]
        public float LeonSpawn_PosX
        {
            get => Data.PosX;
            set { Data.PosX = value; }
        }

        [CustomCategory(aLang.NewAge_LeonSpawn_Category)]
        [CustomDisplayName(aLang.LeonSpawn_PosY_DisplayName)]
        [CustomDescription(aLang.LeonSpawn_Pos_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x200, CategoryID1_Spawn)]
        public float LeonSpawn_PosY
        {
            get => Data.PosY;
            set { Data.PosY = value; }
        }

        [CustomCategory(aLang.NewAge_LeonSpawn_Category)]
        [CustomDisplayName(aLang.LeonSpawn_PosZ_DisplayName)]
        [CustomDescription(aLang.LeonSpawn_Pos_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x300, CategoryID1_Spawn)]
        public float LeonSpawn_PosZ
        {
            get => Data.PosZ;
            set { Data.PosZ = value; }
        }

        [CustomCategory(aLang.NewAge_LeonSpawn_Category)]
        [CustomDisplayName(aLang.LeonSpawn_AngleY_DisplayName)]
        [CustomDescription(aLang.LeonSpawn_AngleY_Description)]
        [TypeConverter(typeof(CAM_FloatTypeConverter))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x400, CategoryID1_Spawn)]
        public float LeonSpawn_AngleY
        {
            get => Data.AngleY;
            set { Data.AngleY = value; }
        }
    }
}
