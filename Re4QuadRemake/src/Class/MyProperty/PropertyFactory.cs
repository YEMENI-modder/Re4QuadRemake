using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.MyProperty._EFF_Property;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>
    /// The object shown in the PropertyGrid for a tree node. Used by the main window (one object) and by the multi select
    /// editor (many), so a new format only has to be added here.
    /// </summary>
    public static class PropertyFactory
    {
        /// <summary>Null when the node has no properties. SMX returns its record, every other format a GenericProperty.</summary>
        public static object Create(Object3D node, UpdateMethods updateMethods)
        {
            ushort id = node.ObjLineRef;
            switch (node.Group)
            {
                case GroupType.ESL: return new EnemyProperty(id, updateMethods, ((EnemyNodeGroup)node.Parent).PropertyMethods);
                case GroupType.ETS: return new EtcModelProperty(id, updateMethods, ((EtcModelNodeGroup)node.Parent).PropertyMethods);
                case GroupType.ITA: return new SpecialProperty(id, updateMethods, ((SpecialNodeGroup)node.Parent).PropertyMethods);
                case GroupType.AEV: return new SpecialProperty(id, updateMethods, ((SpecialNodeGroup)node.Parent).PropertyMethods);
                case GroupType.FSE: return new NewAge_FSE_Property(id, updateMethods, DataBase.NodeFSE.PropertyMethods);
                case GroupType.SAR: return new NewAge_ESAR_Property(id, updateMethods, DataBase.NodeSAR.PropertyMethods);
                case GroupType.EAR: return new NewAge_ESAR_Property(id, updateMethods, DataBase.NodeEAR.PropertyMethods);
                case GroupType.OSD: return DataBase.FileOSD == null ? null : new NewAge_OSD_Property(id, updateMethods);
                case GroupType.ANM: return DataBase.FileANM == null ? null : new NewAge_ANM_Property(id, updateMethods);
                case GroupType.MDT: return DataBase.FileMDT == null ? null : new NewAge_MDT_Property(id, updateMethods);
                case GroupType.SMD: return DataBase.FileSMD == null ? null : new NewAge_SMD_Property(id, updateMethods);
                case GroupType.SLD: return DataBase.FileSLD == null ? null : new NewAge_SLD_Property(id, updateMethods);
                case GroupType.SAT: return DataBase.FileSAT == null ? null : new NewAge_Collision_Property(id, updateMethods, false);
                case GroupType.EAT: return DataBase.FileEAT == null ? null : new NewAge_Collision_Property(id, updateMethods, true);
                case GroupType.SHD: return DataBase.FileSHD == null ? null : new NewAge_SHD_Property(id, updateMethods);
                case GroupType.BLK_CONNECT: return DataBase.FileBLK == null ? null : new NewAge_BLK_Connect_Property(id, updateMethods);
                case GroupType.BLK_AREA: return DataBase.FileBLK == null ? null : new NewAge_BLK_Area_Property(id, updateMethods);
                case GroupType.BLK_VOLUME: return DataBase.FileBLK == null ? null : new NewAge_BLK_Volume_Property(id, updateMethods);
                case GroupType.EMI: return new NewAge_EMI_Property(id, updateMethods, DataBase.NodeEMI.PropertyMethods);
                case GroupType.AVL:
                    if (DataBase.FileAVL != null && DataBase.FileAVL.V8) return new NewAge_AVL8_Property(id, updateMethods);
                    return new NewAge_AVL_Property(id, updateMethods, DataBase.NodeAVL.PropertyMethods);
                case GroupType.SMX:
                    // SmxEditableEntry edits its 144 raw bytes in place and describes its own fields (ICustomTypeDescriptor)
                    return DataBase.FileSMX != null && id < DataBase.FileSMX.Entries.Count ? DataBase.FileSMX.Entries[id] : null;
                case GroupType.CAM: return new NewAge_CAM_Property(id, updateMethods, DataBase.NodeCAM.PropertyMethods);
                case GroupType.CAM_ZONE: return new NewAge_CAM_Zone_Property(id, updateMethods, DataBase.NodeCAM_Zone.PropertyMethods);
                case GroupType.LEON_SPAWN: return new LeonSpawnProperty(id, updateMethods, DataBase.NodeLeonSpawn.Data);
                case GroupType.RTP: return new NewAge_RTP_Property(id, updateMethods, DataBase.NodeRTP.PropertyMethods);
                case GroupType.ESE: return new NewAge_ESE_Property(id, updateMethods, DataBase.NodeESE.PropertyMethods);
                case GroupType.DSE: return new NewAge_DSE_Property(id, updateMethods, DataBase.NodeDSE.PropertyMethods);
                case GroupType.LIT_GROUPS: return new NewAge_LIT_Group_Property(id, updateMethods, DataBase.NodeLIT_Groups.PropertyMethods);
                case GroupType.LIT_ENTRYS: return new NewAge_LIT_Entry_Property(id, updateMethods, DataBase.NodeLIT_Entrys.PropertyMethods);
                case GroupType.EFF_Table7_Effect_0: return new NewAge_EFF_EffectGroup_Property(id, GroupType.EFF_Table7_Effect_0, updateMethods, DataBase.NodeEFF_Table7_Effect_0.PropertyMethods);
                case GroupType.EFF_Table8_Effect_1: return new NewAge_EFF_EffectGroup_Property(id, GroupType.EFF_Table8_Effect_1, updateMethods, DataBase.NodeEFF_Table8_Effect_1.PropertyMethods);
                case GroupType.EFF_EffectEntry: return new NewAge_EFF_EffectEntry_Property(id, updateMethods, DataBase.NodeEFF_EffectEntry.PropertyMethods);
                case GroupType.EFF_Table9: return new NewAge_EFF_Table9Entry_Property(id, updateMethods, DataBase.NodeEFF_Table9.PropertyMethods);
                case GroupType.EFF_Table2: return new EFF_Table2_Property(id, updateMethods, DataBase.NodeEFF_Table2.PropertyMethods);
                case GroupType.EFF_Table4: return new EFF_Table4_Property(id, updateMethods, DataBase.NodeEFF_Table4.PropertyMethods);
                case GroupType.EFF_Table0: return new EFF_Table0_Property(id, updateMethods, DataBase.NodeEFF_Table0.PropertyMethods);
                case GroupType.EFF_Table1: return new EFF_Table1_Property(id, updateMethods, DataBase.NodeEFF_Table1.PropertyMethods);
                case GroupType.EFF_Table3: return new EFF_Table3_Property(id, updateMethods, DataBase.NodeEFF_Table3.PropertyMethods);
                case GroupType.EFF_Table6: return new EFF_Table6_Property(id, updateMethods, DataBase.NodeEFF_Table6.PropertyMethods);
                case GroupType.EXTRAS:
                    var extra = DataBase.Extras.AssociationList[id];
                    if (extra.FileFormat == SpecialFileFormat.AEV) return new SpecialProperty(extra.LineID, updateMethods, DataBase.NodeAEV.PropertyMethods, true);
                    if (extra.FileFormat == SpecialFileFormat.ITA) return new SpecialProperty(extra.LineID, updateMethods, DataBase.NodeITA.PropertyMethods, true);
                    return null;
                default: return null;
            }
        }
    }
}
