using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Preset
{
    /// <summary>What happened when a preset was used.</summary>
    public class PresetResult
    {
        /// <summary>The objects that were created or changed.</summary>
        public readonly List<Object3D> Objects = new List<Object3D>();
        /// <summary>One line of text per preset object that could not be used.</summary>
        public readonly List<string> Problems = new List<string>();
    }

    /// <summary>
    /// The logic of the Preset system, without any UI: create a preset from tree objects, add a preset
    /// to the loaded files, or write it over existing objects.
    ///
    /// Every raw write goes through the same AddNewLineID / SetLine methods Duplicate Object uses, so the index lists of
    /// the files stay correct. An added object always keeps the free index AddNewLineID gave it.
    /// </summary>
    public static partial class PresetService
    {
        // GetObjPostion_ToMove_General works in game units; the camera / render space is 100 times smaller, for every format.
        private const float RenderToGame = 100f;

        /// <summary>The file types a preset can hold, in the order they are listed in the Preset window.</summary>
        public static readonly GroupType[] FileTypes =
        {
            GroupType.ESL, GroupType.ETS, GroupType.ITA, GroupType.AEV, GroupType.AVL, GroupType.OSD, GroupType.SLD, GroupType.ANM,
            GroupType.DSE, GroupType.FSE, GroupType.ESE, GroupType.SAR, GroupType.EAR, GroupType.EMI, GroupType.LIT_ENTRYS,
            GroupType.EFF, GroupType.CAM, GroupType.RTP, GroupType.SMX, GroupType.SAT, GroupType.EAT
        };

        // EFF tables 0-6 are left out: they are lists of the textures and models stored inside one EFF file.
        // SHD, SMD and BLK too: their lines only point at models / blocks of their own file.
        private static readonly GroupType[] SupportedTypes =
        {
            GroupType.ESL, GroupType.ETS, GroupType.ITA, GroupType.AEV, GroupType.AVL, GroupType.OSD, GroupType.SLD, GroupType.ANM,
            GroupType.DSE, GroupType.FSE, GroupType.ESE, GroupType.SAR, GroupType.EAR, GroupType.EMI, GroupType.LIT_ENTRYS,
            GroupType.EFF_Table7_Effect_0, GroupType.EFF_Table8_Effect_1, GroupType.EFF_EffectEntry, GroupType.EFF_Table9,
            GroupType.CAM, GroupType.CAM_ZONE, GroupType.RTP, GroupType.SMX, GroupType.SAT, GroupType.EAT
        };

        public static bool IsSupported(GroupType type)
        {
            return Array.IndexOf(SupportedTypes, type) >= 0;
        }

        private static bool IsEff(GroupType type)
        {
            return type == GroupType.EFF_Table7_Effect_0 || type == GroupType.EFF_Table8_Effect_1
                || type == GroupType.EFF_EffectEntry || type == GroupType.EFF_Table9;
        }

        /// <summary>The entry of FileTypes an object type belongs to.</summary>
        public static GroupType FileTypeOf(GroupType type)
        {
            if (IsEff(type)) return GroupType.EFF;
            return type == GroupType.CAM_ZONE ? GroupType.CAM : type;
        }

        /// <summary>File extension shown on the badges ("LIT" for LIT_ENTRYS).</summary>
        public static string ShortName(GroupType type)
        {
            type = FileTypeOf(type);
            if (type == GroupType.LIT_ENTRYS) return "LIT";
            return type == GroupType.NULL ? "?" : type.ToString();
        }

        #region format table

        private static TreeNodeGroup NodeOf(GroupType type)
        {
            switch (type)
            {
                case GroupType.ESL: return DataBase.NodeESL;
                case GroupType.ETS: return DataBase.NodeETS;
                case GroupType.ITA: return DataBase.NodeITA;
                case GroupType.AEV: return DataBase.NodeAEV;
                case GroupType.AVL: return DataBase.NodeAVL;
                case GroupType.DSE: return DataBase.NodeDSE;
                case GroupType.FSE: return DataBase.NodeFSE;
                case GroupType.ESE: return DataBase.NodeESE;
                case GroupType.SAR: return DataBase.NodeSAR;
                case GroupType.EAR: return DataBase.NodeEAR;
                case GroupType.EMI: return DataBase.NodeEMI;
                case GroupType.LIT_ENTRYS: return DataBase.NodeLIT_Entrys;
                case GroupType.OSD: return DataBase.NodeOSD;
                case GroupType.SLD: return DataBase.NodeSLD;
                case GroupType.ANM: return DataBase.NodeANM;
                case GroupType.SMX: return DataBase.NodeSMX;
                case GroupType.SAT: return DataBase.NodeSAT;
                case GroupType.EAT: return DataBase.NodeEAT;
                case GroupType.RTP: return DataBase.NodeRTP;
                case GroupType.EFF_Table7_Effect_0: return DataBase.NodeEFF_Table7_Effect_0;
                case GroupType.EFF_Table8_Effect_1: return DataBase.NodeEFF_Table8_Effect_1;
                case GroupType.EFF_EffectEntry: return DataBase.NodeEFF_EffectEntry;
                case GroupType.EFF_Table9: return DataBase.NodeEFF_Table9;
                default: return null;
            }
        }

        /// <summary>True when a file of this format is open, so presets can be added to it.</summary>
        public static bool IsLoaded(GroupType type)
        {
            switch (FileTypeOf(type))
            {
                case GroupType.OSD: return DataBase.FileOSD != null;
                case GroupType.SLD: return DataBase.FileSLD != null;
                case GroupType.ANM: return DataBase.FileANM != null;
                case GroupType.SMX: return DataBase.FileSMX != null;
                case GroupType.SAT: return DataBase.FileSAT != null;
                case GroupType.EAT: return DataBase.FileEAT != null;
                case GroupType.RTP: return DataBase.FileRTP != null;
                case GroupType.CAM: return DataBase.FileCAM != null;
                case GroupType.EFF: return DataBase.FileEFF != null;
                case GroupType.ESL: return DataBase.FileESL != null;
                case GroupType.ETS: return DataBase.FileETS != null;
                case GroupType.ITA: return DataBase.FileITA != null;
                case GroupType.AEV: return DataBase.FileAEV != null;
                case GroupType.AVL: return DataBase.FileAVL != null;
                case GroupType.DSE: return DataBase.FileDSE != null;
                case GroupType.FSE: return DataBase.FileFSE != null;
                case GroupType.ESE: return DataBase.FileESE != null;
                case GroupType.SAR: return DataBase.FileSAR != null;
                case GroupType.EAR: return DataBase.FileEAR != null;
                case GroupType.EMI: return DataBase.FileEMI != null;
                case GroupType.LIT_ENTRYS: return DataBase.FileLIT != null;
                default: return false;
            }
        }

        /// <summary>Layout of the lines in the file that is open now. Lines of different layouts must never be mixed.</summary>
        private static string VariantOf(GroupType type)
        {
            switch (type)
            {
                case GroupType.ETS: return DataBase.FileETS.GetRe4Version.ToString();
                case GroupType.ITA: return DataBase.FileITA.GetRe4Version.ToString();
                case GroupType.AEV: return DataBase.FileAEV.GetRe4Version.ToString();
                case GroupType.EMI: return DataBase.FileEMI.GetRe4Version.ToString();
                case GroupType.ESE: return DataBase.FileESE.GetRe4Version.ToString();
                case GroupType.LIT_ENTRYS: return DataBase.FileLIT.GetRe4Version.ToString();
                case GroupType.AVL: return DataBase.FileAVL.V8 ? "V8" : "V1";
                default: return IsEff(type) ? DataBase.FileEFF.Endian.ToString() : "";
            }
        }

        private static int LimitOf(GroupType type)
        {
            switch (type)
            {
                case GroupType.ITA: return Consts.ItemAmountLimit;
                case GroupType.AVL: return Consts.AmountLimitAVL;
                case GroupType.DSE: return Consts.AmountLimitDSE;
                case GroupType.FSE: return Consts.AmountLimitFSE;
                case GroupType.ESE: return Consts.AmountLimitESE;
                case GroupType.SAR: return Consts.AmountLimitSAR;
                case GroupType.EAR: return Consts.AmountLimitEAR;
                case GroupType.EMI: return Consts.AmountLimitEMI;
                case GroupType.LIT_ENTRYS: return Consts.AmountLimitLIT_Entrys;
                case GroupType.OSD: return 1000;
                case GroupType.SLD: return 1; // a SLD file holds exactly one object
                case GroupType.SMX: return Consts.AmountLimitSMX;
                case GroupType.ANM: return File_ANM_Group.MaxRecords;
                case GroupType.SAT:
                case GroupType.EAT: return Consts.AmountLimitCollision;
                case GroupType.EFF_Table7_Effect_0:
                case GroupType.EFF_Table8_Effect_1: return Consts.AmountLimitEFF_Table7and8;
                case GroupType.EFF_Table9: return Consts.AmountLimitEFF_Table9_entry;
                default: return 10000;
            }
        }

        private static byte[] GetLine(GroupType type, ushort id)
        {
            byte[] line = null;
            switch (type)
            {
                case GroupType.ESL: line = DataBase.NodeESL.PropertyMethods.ReturnLine(id); break;
                case GroupType.ETS: line = DataBase.NodeETS.PropertyMethods.ReturnLine(id); break;
                case GroupType.ITA: line = DataBase.NodeITA.PropertyMethods.ReturnLine(id); break;
                case GroupType.AEV: line = DataBase.NodeAEV.PropertyMethods.ReturnLine(id); break;
                case GroupType.AVL: line = DataBase.NodeAVL.PropertyMethods.ReturnLine(id); break;
                case GroupType.DSE: line = DataBase.NodeDSE.PropertyMethods.ReturnLine(id); break;
                case GroupType.FSE: line = DataBase.NodeFSE.PropertyMethods.ReturnLine(id); break;
                case GroupType.ESE: line = DataBase.NodeESE.PropertyMethods.ReturnLine(id); break;
                case GroupType.SAR: line = DataBase.NodeSAR.PropertyMethods.ReturnLine(id); break;
                case GroupType.EAR: line = DataBase.NodeEAR.PropertyMethods.ReturnLine(id); break;
                case GroupType.EMI: line = DataBase.NodeEMI.PropertyMethods.ReturnLine(id); break;
                case GroupType.LIT_ENTRYS: line = DataBase.NodeLIT_Entrys.PropertyMethods.ReturnLine(id); break;
                case GroupType.OSD: line = DataBase.FileOSD.Lines[id].ToBytes(); break;
                case GroupType.SLD: line = DataBase.FileSLD.Lines[id]; break;
                case GroupType.ANM: line = DataBase.FileANM.Lines[id]; break;
                case GroupType.SMX: line = DataBase.NodeSMX.PropertyMethods.ReturnLine(id); break;
                case GroupType.SAT: line = DataBase.FileSAT.Lines[id]; break;
                case GroupType.EAT: line = DataBase.FileEAT.Lines[id]; break;
                case GroupType.EFF_Table7_Effect_0:
                case GroupType.EFF_Table8_Effect_1: line = EffGroupNode(type).PropertyMethods.ReturnLine(id); break;
                case GroupType.EFF_EffectEntry: line = DataBase.NodeEFF_EffectEntry.PropertyMethods.ReturnLine(id); break;
                case GroupType.EFF_Table9: line = DataBase.NodeEFF_Table9.PropertyMethods.ReturnLine(id); break;
            }
            return line == null ? null : (byte[])line.Clone();
        }

        private static void SetLine(GroupType type, ushort id, byte[] line)
        {
            switch (type)
            {
                case GroupType.ESL: DataBase.NodeESL.PropertyMethods.SetLine(id, line); break;
                case GroupType.ETS: DataBase.NodeETS.PropertyMethods.SetLine(id, line); break;
                case GroupType.ITA: DataBase.NodeITA.PropertyMethods.SetLine(id, line); break;
                case GroupType.AEV: DataBase.NodeAEV.PropertyMethods.SetLine(id, line); break;
                case GroupType.AVL: DataBase.NodeAVL.PropertyMethods.SetLine(id, line); break;
                case GroupType.DSE: DataBase.NodeDSE.PropertyMethods.SetLine(id, line); break;
                case GroupType.FSE: DataBase.NodeFSE.PropertyMethods.SetLine(id, line); break;
                case GroupType.ESE: DataBase.NodeESE.PropertyMethods.SetLine(id, line); break;
                case GroupType.SAR: DataBase.NodeSAR.PropertyMethods.SetLine(id, line); break;
                case GroupType.EAR: DataBase.NodeEAR.PropertyMethods.SetLine(id, line); break;
                case GroupType.EMI: DataBase.NodeEMI.PropertyMethods.SetLine(id, line); break;
                case GroupType.LIT_ENTRYS: DataBase.NodeLIT_Entrys.PropertyMethods.SetLine(id, line); break;
                case GroupType.OSD: DataBase.FileOSD.Lines[id] = OsdEntry.FromBytes(line); break;
                case GroupType.SLD: DataBase.FileSLD.Lines[id] = line; break;
                case GroupType.ANM: DataBase.FileANM.Lines[id] = line; break;
                case GroupType.SMX: DataBase.NodeSMX.PropertyMethods.SetLine(id, line); break;
                case GroupType.SAT:
                case GroupType.EAT: SetCollisionLine(type, id, line); break;
                case GroupType.EFF_Table7_Effect_0:
                case GroupType.EFF_Table8_Effect_1: EffGroupNode(type).PropertyMethods.SetLine(id, line); break;
                case GroupType.EFF_EffectEntry: DataBase.NodeEFF_EffectEntry.PropertyMethods.SetLine(id, line); break;
                case GroupType.EFF_Table9: DataBase.NodeEFF_Table9.PropertyMethods.SetLine(id, line); break;
            }
        }

        // Offset of the FirstIndex byte. SetLine of these formats copies the bytes without updating the index list,
        // so the byte that is already in the target line has to stay.
        private static int FirstIndexOffset(GroupType type)
        {
            switch (type)
            {
                case GroupType.FSE: return 0x02;
                case GroupType.SAR:
                case GroupType.EAR: return 0x00;
                case GroupType.ESE: return DataBase.FileESE.GetRe4Version == Re4Version.UHD ? 0x01 : 0x11;
                default: return -1;
            }
        }

        // The number other files use to point at the object
        private static int LinkIndexOf(GroupType type, ushort id)
        {
            switch (type)
            {
                case GroupType.ESL: return id;
                case GroupType.ETS: return DataBase.NodeETS.PropertyMethods.ReturnETS_ID(id);
                case GroupType.ITA:
                case GroupType.AEV: return ((SpecialNodeGroup)NodeOf(type)).PropertyMethods.ReturnSpecialIndex(id);
                case GroupType.SMX: return DataBase.FileSMX.Entries[id].UseSMXID;
                case GroupType.ANM: return File_ANM_Group.U16(DataBase.FileANM.Lines[id], File_ANM_Group.ID);
                default: return -1;
            }
        }

        #endregion

        #region create

        /// <summary>The tree objects of the list that can be saved in a preset, in tree order.</summary>
        public static List<Object3D> FilterSupported(IEnumerable<TreeNode> nodes)
        {
            if (nodes == null) return new List<Object3D>();
            return nodes.OfType<Object3D>().Where(o => o.Parent is TreeNodeGroup && IsSupported(o.Group))
                .OrderBy(o => Array.IndexOf(SupportedTypes, o.Group)).ThenBy(o => o.Index).ToList();
        }

        // "[07] 0x01: Enable - 0x1500: Don Jose - R100 - Associated = ..." : the slot number and the associated event
        // only mean something in the room it was saved from
        private static string CleanLabel(string text)
        {
            int associated = text.IndexOf(" - Associated = ", StringComparison.Ordinal);
            if (associated > 0) text = text.Substring(0, associated);
            int slotEnd = text.StartsWith("[", StringComparison.Ordinal) ? text.IndexOf("] ", StringComparison.Ordinal) : -1;
            return slotEnd > 0 ? text.Substring(slotEnd + 2) : text;
        }

        public static PresetEntry CreateFromObjects(IEnumerable<Object3D> objects)
        {
            PresetEntry preset = new PresetEntry
            {
                FormatVersion = PresetEntry.CurrentFormatVersion,
                CreatedDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)
            };

            bool hexNames = Globals.TreeNodeRenderHexValues;
            Globals.TreeNodeRenderHexValues = false; // labels must be readable even when the tree shows raw bytes
            try
            {
                List<Object3D> list = WithWholeEffGroups(objects);
                AddCamEntries(preset, list);
                AddRoutePoints(preset, list);
                foreach (Object3D obj in list)
                {
                    if (obj.Group == GroupType.CAM || obj.Group == GroupType.CAM_ZONE || obj.Group == GroupType.RTP) continue;

                    PresetObject item = new PresetObject
                    {
                        FileFormat = obj.Group.ToString(),
                        Variant = VariantOf(obj.Group),
                        Label = CleanLabel(obj.AltText),
                        SourceIndex = LinkIndexOf(obj.Group, obj.ObjLineRef)
                    };
                    if (IsEff(obj.Group)) SetEffSource(item, obj);
                    item.SetBytes(GetLine(obj.Group, obj.ObjLineRef));
                    preset.Objects.Add(item);
                }
            }
            finally
            {
                Globals.TreeNodeRenderHexValues = hexNames;
            }
            return preset;
        }

        #endregion

        #region add

        /// <summary>
        /// Creates every object of the preset in the open files. With a camera, the whole group is moved in front of it
        /// (the distances between the objects stay the same); with null the saved coordinates are used.
        /// The caller wraps this in UndoManager.Track.
        /// </summary>
        public static PresetResult Add(PresetEntry preset, Camera camera)
        {
            PresetResult result = new PresetResult();
            var links = new Dictionary<KeyValuePair<GroupType, int>, int>(); // (type, saved index) -> new index
            ushort lightGroup = SelectedLightGroup();
            var effGroups = new Dictionary<KeyValuePair<GroupType, int>, ushort>(); // saved Effect Group / path -> new one
            var camEntries = new List<ushort>();

            foreach (PresetObject item in preset.Objects)
            {
                if (item.GetGroupType() == GroupType.RTP) continue; // added together below, because of their links
                GroupType type = item.GetGroupType();
                string problem = CheckTarget(item, type);
                if (problem == null && type == GroupType.CAM)
                {
                    int entry = AddCamEntry(item);
                    if (entry >= 0) camEntries.Add((ushort)entry);
                    else problem = Lang.GetText(eLang.PresetProblemLimit);
                }
                else if (problem == null)
                {
                    Object3D added = AddOne(item, type, lightGroup, out problem);
                    if (added != null)
                    {
                        result.Objects.Add(added);
                        if (IsEff(type)) PlaceInEffGroup(item, added, effGroups);
                        if (item.SourceIndex >= 0)
                        {
                            links[new KeyValuePair<GroupType, int>(type, item.SourceIndex)] = LinkIndexOf(type, added.ObjLineRef);
                        }
                    }
                }
                if (problem != null) result.Problems.Add(ShortName(type) + ": " + problem);
            }

            AddRoute(preset, result);
            foreach (Object3D obj in result.Objects) FixLinks(obj, links);
            if (camera != null) MoveGroupInFrontOf(result.Objects, camEntries, camera);
            // the CAM tree is rebuilt on every change, so its nodes are looked up only now
            result.Objects.AddRange(DataBase.NodeCAM_Zone.Nodes.Cast<Object3D>().Where(o => camEntries.Contains(o.ObjLineRef)));
            RefreshAfter(result.Objects);
            return result;
        }

        // null when the object can be written to the file that is open
        private static string CheckTarget(PresetObject item, GroupType type)
        {
            if (!IsSupported(type)) return Lang.GetText(eLang.PresetProblemUnsupported);
            if (!IsLoaded(type)) return Lang.GetText(eLang.PresetProblemNotLoaded);
            if (!string.IsNullOrEmpty(item.Variant) && item.Variant != VariantOf(type))
            {
                return string.Format(Lang.GetText(eLang.PresetProblemVersion), item.Variant, VariantOf(type));
            }
            return null;
        }

        private static Object3D AddOne(PresetObject item, GroupType type, ushort lightGroup, out string problem)
        {
            problem = null;
            if (type == GroupType.ESL) return AddEnemy(item, out problem);

            TreeNodeGroup group = NodeOf(type);
            if (group.Nodes.Count >= LimitOf(type))
            {
                problem = Lang.GetText(eLang.PresetProblemLimit);
                return null;
            }

            NodeChangeAmountMethods amount = ((Interfaces.INodeChangeAmount)group).ChangeAmountMethods;
            ushort id = amount.AddNewLineID();
            byte[] blank = GetLine(type, id);
            byte[] line = item.BuildLine(blank);
            if (!FitsIn(type, line, blank))
            {
                amount.RemoveLineID(id);
                problem = Lang.GetText(eLang.PresetProblemDamaged);
                return null;
            }

            int linkIndex = LinkIndexOf(type, id); // the free index the new line got
            WriteLine(type, id, line, blank);
            if (type == GroupType.ETS)
            {
                DataBase.NodeETS.PropertyMethods.SetETS_ID(id, (ushort)linkIndex);
            }
            else if (type == GroupType.SMX)
            {
                DataBase.FileSMX.Entries[id].UseSMXID = (byte)linkIndex; // the game takes the first record with an ID
            }
            else if (type == GroupType.ANM)
            {
                File_ANM_Group.Set16(DataBase.FileANM.Lines[id], File_ANM_Group.ID, (ushort)linkIndex);
            }
            else if (type == GroupType.ITA || type == GroupType.AEV)
            {
                SpecialMethods methods = ((SpecialNodeGroup)group).PropertyMethods;
                methods.SetSpecialIndex(id, (byte)linkIndex);
                if (methods.GetSpecialType(id) == SpecialType.T03_Items) SetFreeSecondIndex(type, methods, id);
            }

            Object3D node = Object3D.CreateNewInstance(type, id);
            group.Nodes.Add(node);
            group.Expand();

            if (type == GroupType.ITA || type == GroupType.AEV)
            {
                DataBase.Extras.AddExtrasForObj(node, Utils.GroupTypeToSpecialFileFormat(type));
            }
            else if (type == GroupType.LIT_ENTRYS)
            {
                DataBase.NodeLIT_Entrys.PropertyMethods.SetGroupOrderID(id, lightGroup);
            }
            return node;
        }

        /// <summary>New enemies go behind the last one, not into the first unused slot.</summary>
        internal static bool AfterTheLast;

        // An ESL file has a fixed number of slots, so an enemy is written into the first unused one
        private static Object3D AddEnemy(PresetObject item, out string problem)
        {
            problem = null;
            List<Object3D> slots = DataBase.NodeESL.Nodes.Cast<Object3D>().ToList();
            if (AfterTheLast)
            {
                int last = slots.FindLastIndex(node => GetLine(GroupType.ESL, node.ObjLineRef).Take(3).Any(b => b != 0));
                slots = slots.Skip(last + 1).Concat(slots.Take(last + 1)).ToList();
            }
            foreach (Object3D node in slots)
            {
                byte[] old = GetLine(GroupType.ESL, node.ObjLineRef);
                // disabled enemies are often switched on later by an event: only a slot without an enemy ID is free
                if (old == null || old[0x00] != 0 || old[0x01] != 0 || old[0x02] != 0) continue;

                byte[] line = item.BuildLine(old);
                if (!FitsIn(GroupType.ESL, line, old))
                {
                    problem = Lang.GetText(eLang.PresetProblemDamaged);
                    return null;
                }
                SetLine(GroupType.ESL, node.ObjLineRef, line);
                // the enemy must belong to the room being edited, not to the one it was saved from
                if (Globals.RenderEnemyFromDefinedRoom != 0)
                {
                    DataBase.NodeESL.PropertyMethods.SetRoomID(node.ObjLineRef, Globals.RenderEnemyFromDefinedRoom);
                }
                DataBase.NodeESL.Expand();
                return node;
            }
            problem = Lang.GetText(eLang.PresetProblemNoEnemySlot);
            return null;
        }

        private static bool FitsIn(GroupType type, byte[] line, byte[] current)
        {
            if (line == null || line.Length == 0 || current == null) return false;
            if (type == GroupType.OSD) return OsdEntry.FromBytes(line) != null;
            // AVL V8 entries have a variable length
            return line.Length == current.Length || (type == GroupType.AVL && DataBase.FileAVL.V8);
        }

        private static void WriteLine(GroupType type, ushort id, byte[] line, byte[] current)
        {
            int indexOffset = FirstIndexOffset(type);
            if (indexOffset >= 0) line[indexOffset] = current[indexOffset];
            SetLine(type, id, line);
        }

        // Second Index identifies a pickup, two items must not share it
        private static void SetFreeSecondIndex(GroupType type, SpecialMethods methods, ushort id)
        {
            var file = type == GroupType.ITA ? DataBase.FileITA : DataBase.FileAEV;
            ushort own = methods.ReturnSecundIndex(id);
            var used = file.SecundIndexList.Where(x => x.Key != own || x.Value.Any(line => line != id)).Select(x => x.Key).ToList();
            ushort max = used.Count > 0 ? used.Max() : (ushort)0;
            methods.SetSecundIndex(id, max == ushort.MaxValue ? max : (ushort)(max + 1));
        }

        // new lights go to the Light Group of the selected LIT object (group 0 when nothing of LIT is selected)
        private static ushort SelectedLightGroup()
        {
            if (DataBase.FileLIT == null || DataBase.SelectedNodes == null) return 0;
            foreach (Object3D obj in DataBase.SelectedNodes.Values.OfType<Object3D>())
            {
                if (obj.Group == GroupType.LIT_ENTRYS) return DataBase.NodeLIT_Entrys.PropertyMethods.GetGroupOrderID(obj.ObjLineRef);
                if (obj.Group == GroupType.LIT_GROUPS) return DataBase.NodeLIT_Groups.PropertyMethods.GetGroupOrderID(obj.ObjLineRef);
            }
            return 0;
        }

        // Objects of the preset that point at each other keep pointing at each other: an event attached to an enemy or
        // an EtcModel, and a lock / Discard Item / SLD attached to an event. Links to objects outside the preset are left as they were saved.
        private static void FixLinks(Object3D obj, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            int newIndex;
            if (obj.Group == GroupType.AEV) FixAnimationEvent(obj.ObjLineRef, links);
            if (obj.Group == GroupType.AEV || obj.Group == GroupType.ITA)
            {
                SpecialMethods methods = ((SpecialNodeGroup)obj.Parent).PropertyMethods;
                GroupType target;
                switch (methods.GetRefInteractionType(obj.ObjLineRef))
                {
                    case RefInteractionType.Enemy:
                    case RefInteractionType.TakeIdFromESL: target = GroupType.ESL; break;
                    case RefInteractionType.EtcModel: target = GroupType.ETS; break;
                    default: return;
                }
                var key = new KeyValuePair<GroupType, int>(target, methods.ReturnRefInteractionIndex(obj.ObjLineRef));
                if (links.TryGetValue(key, out newIndex) && newIndex <= byte.MaxValue)
                {
                    methods.SetRefInteractionIndex(obj.ObjLineRef, (byte)newIndex);
                }
            }
            else if (obj.Group == GroupType.OSD)
            {
                FixOsdLinks(DataBase.FileOSD.Lines[obj.ObjLineRef], links);
            }
            else if (obj.Group == GroupType.ANM)
            {
                FixAnmLinks(DataBase.FileANM.Lines[obj.ObjLineRef], links);
            }
            else if (obj.Group == GroupType.SLD)
            {
                FixSldLinks(DataBase.FileSLD.Lines[obj.ObjLineRef], links);
            }
            else if (obj.Group == GroupType.AVL)
            {
                NewAge_AVL_Methods methods = DataBase.NodeAVL.PropertyMethods;
                var key = new KeyValuePair<GroupType, int>(GroupType.AEV, methods.ReturnAevNumber(obj.ObjLineRef));
                if (links.TryGetValue(key, out newIndex)) methods.SetAevNumber(obj.ObjLineRef, (byte)newIndex);
            }
        }

        #endregion

        #region position

        // Center of the object in game units, false when it has no position (DSE, AVL)
        private static bool TryGetCenter(Object3D obj, out Vector3 center)
        {
            center = Vector3.Zero;
            // these have no coordinates, but answer with zeros
            if (obj.Group == GroupType.DSE || obj.Group == GroupType.AVL || obj.Group == GroupType.OSD || obj.Group == GroupType.SMX || obj.Group == GroupType.ANM) return false;
            if (obj.Group == GroupType.EFF_EffectEntry)
            {
                center = EffEntryPosition(obj);
                return true;
            }

            Vector3[] pos = obj.GetObjPostion_ToMove_General();
            if (pos == null || pos.Length == 0) return false;
            if (pos.Length > 6 && pos[0] == Vector3.Zero)
            {
                // an event whose zone is switched off has no place of its own
                if (pos[1] == Vector3.Zero && pos[2] == Vector3.Zero && pos[3] == Vector3.Zero && pos[4] == Vector3.Zero) return false;
                center = new Vector3(pos[6].X, pos[5].Y, pos[6].Z);
                return true;
            }
            center = pos[0];
            return true;
        }

        private static void MoveGroupInFrontOf(List<Object3D> objects, List<ushort> camEntries, Camera camera)
        {
            List<Vector3> centers = new List<Vector3>();
            foreach (Object3D obj in objects)
            {
                Vector3 c;
                if (TryGetCenter(obj, out c)) centers.Add(c);
            }
            centers.AddRange(camEntries.Select(CamEntryCenter));
            if (centers.Count == 0) return;

            // same distance as "Move to the Camera"
            Vector3 front = camera.Front.LengthSquared < 0.0001f ? -Vector3.UnitZ : Vector3.Normalize(camera.Front);
            Vector3 target = (camera.Position + front * 50f) * RenderToGame;
            Vector3 middle = centers.Aggregate(Vector3.Zero, (sum, c) => sum + c) / centers.Count;

            foreach (Object3D obj in objects)
            {
                // the position of an Effect Entry is relative to its group, which moves
                if (obj.Group == GroupType.EFF_EffectEntry && HasEffGroupHeader(obj)) continue;
                Shift(obj, target - middle);
            }
            foreach (ushort entry in camEntries) ShiftCamEntry(entry, target - middle);
        }

        private static void Shift(Object3D obj, Vector3 delta)
        {
            if (obj.Group == GroupType.SLD)
            {
                ShiftSld(DataBase.FileSLD.Lines[obj.ObjLineRef], delta);
                return;
            }
            Vector3[] pos = obj.GetObjPostion_ToMove_General();
            if (pos == null || pos.Length == 0) return;
            obj.SetObjPostion_ToMove_General(ShiftPoints(pos, delta));

            if (obj.Group != GroupType.AEV && obj.Group != GroupType.ITA) return;
            SpecialMethods methods = ((SpecialNodeGroup)obj.Parent).PropertyMethods;
            ushort id = obj.ObjLineRef;
            SpecialType type = methods.GetSpecialType(id);

            // the setter above moves only the model of an item: its pickup zone has to follow
            if (type == SpecialType.T03_Items) ShiftZone(methods, id, delta);

            // ladder ends, Ashley hiding places, etc. are in this room and move along; a warp door destination is in another room
            if (type == SpecialType.T01_WarpDoor) return;
            foreach (ushort extraId in DataBase.Extras.GetExtraIDs(id, Utils.GroupTypeToSpecialFileFormat(obj.Group)))
            {
                Vector3[] extraPos = DataBase.Extras.MoveMethods.GetObjPostion_ToMove_General(extraId);
                if (extraPos == null) continue;
                DataBase.Extras.MoveMethods.SetObjPostion_ToMove_General(extraId, ShiftPoints(extraPos, delta));
            }
        }

        // [5] is not a point: it holds radius, floor height and zone height (see Object3D.GetObjPostion_ToMove_General)
        private static Vector3[] ShiftPoints(Vector3[] pos, Vector3 delta)
        {
            Vector3[] result = (Vector3[])pos.Clone();
            for (int i = 0; i < result.Length; i++)
            {
                result[i] += i == 5 ? new Vector3(0, delta.Y, 0) : delta;
            }
            return result;
        }

        private static void ShiftZone(SpecialMethods m, ushort id, Vector3 delta)
        {
            m.SetTriggerZoneTrueY(id, m.ReturnTriggerZoneTrueY(id) + delta.Y);
            m.SetTriggerZoneCorner0_X(id, m.ReturnTriggerZoneCorner0_X(id) + delta.X);
            m.SetTriggerZoneCorner0_Z(id, m.ReturnTriggerZoneCorner0_Z(id) + delta.Z);
            m.SetTriggerZoneCorner1_X(id, m.ReturnTriggerZoneCorner1_X(id) + delta.X);
            m.SetTriggerZoneCorner1_Z(id, m.ReturnTriggerZoneCorner1_Z(id) + delta.Z);
            m.SetTriggerZoneCorner2_X(id, m.ReturnTriggerZoneCorner2_X(id) + delta.X);
            m.SetTriggerZoneCorner2_Z(id, m.ReturnTriggerZoneCorner2_Z(id) + delta.Z);
            m.SetTriggerZoneCorner3_X(id, m.ReturnTriggerZoneCorner3_X(id) + delta.X);
            m.SetTriggerZoneCorner3_Z(id, m.ReturnTriggerZoneCorner3_Z(id) + delta.Z);
        }

        #endregion

        #region replace

        /// <summary>
        /// The selected objects this preset can be written over. A format counts only when the preset has exactly one
        /// object of it, otherwise it would not be clear which one to use.
        /// </summary>
        public static List<Object3D> GetReplaceTargets(PresetEntry preset, IEnumerable<TreeNode> selected)
        {
            var single = new HashSet<GroupType>(preset.Objects.GroupBy(o => o.GetGroupType()).Where(g => g.Count() == 1 && CanReplace(g.Key)).Select(g => g.Key));
            return FilterSupported(selected).Where(o => single.Contains(o.Group)).ToList();
        }

        /// <summary>
        /// Writes the preset over existing objects. They keep their index (so other files still point at them) and, for
        /// enemies, their room; with keepPosition also their place and rotation.
        /// The caller wraps this in UndoManager.Track.
        /// </summary>
        public static PresetResult Replace(PresetEntry preset, List<Object3D> targets, bool keepPosition)
        {
            PresetResult result = new PresetResult();
            foreach (Object3D obj in targets)
            {
                GroupType type = obj.Group;
                ushort id = obj.ObjLineRef;
                PresetObject item = preset.Objects.First(o => o.GetGroupType() == type);

                byte[] current = GetLine(type, id);
                string problem = CheckTarget(item, type);
                byte[] line = problem == null ? item.BuildLine(current) : null;
                if (problem == null && !FitsIn(type, line, current)) problem = Lang.GetText(eLang.PresetProblemDamaged);
                if (problem != null)
                {
                    problem = ShortName(type) + ": " + problem;
                    if (!result.Problems.Contains(problem)) result.Problems.Add(problem);
                    continue;
                }

                Vector3 oldCenter;
                bool hadPosition = TryGetCenter(obj, out oldCenter);
                Vector3[] oldRotation = keepPosition ? obj.GetObjRotarionAngles_ToMove() : null;
                int linkIndex = LinkIndexOf(type, id);

                if (type == GroupType.ESL)
                {
                    ushort room = DataBase.NodeESL.PropertyMethods.ReturnRoomID(id);
                    SetLine(type, id, line);
                    DataBase.NodeESL.PropertyMethods.SetRoomID(id, room);
                }
                else if (type == GroupType.ITA || type == GroupType.AEV)
                {
                    ReplaceSpecial(obj, line, (byte)linkIndex);
                }
                else if (type == GroupType.OSD)
                {
                    byte aev = DataBase.FileOSD.Lines[id].Aev;
                    SetLine(type, id, line);
                    DataBase.FileOSD.Lines[id].Aev = aev;
                }
                else if (type == GroupType.ANM)
                {
                    foreach (int link in new[] { File_ANM_Group.Next, File_ANM_Group.Parallel })
                    {
                        if (File_ANM_Group.U32(line, link) == linkIndex) File_ANM_Group.Set32(line, link, 0); // it would start itself
                    }
                    SetLine(type, id, line);
                    File_ANM_Group.Set16(DataBase.FileANM.Lines[id], File_ANM_Group.ID, (ushort)linkIndex);
                }
                else if (type == GroupType.SMX)
                {
                    SetLine(type, id, line);
                    DataBase.FileSMX.Entries[id].UseSMXID = (byte)linkIndex;
                }
                else if (type == GroupType.AVL)
                {
                    byte aev = DataBase.NodeAVL.PropertyMethods.ReturnAevNumber(id);
                    SetLine(type, id, line);
                    DataBase.NodeAVL.PropertyMethods.SetAevNumber(id, aev);
                }
                else
                {
                    WriteLine(type, id, line, current);
                    if (type == GroupType.ETS) DataBase.NodeETS.PropertyMethods.SetETS_ID(id, (ushort)linkIndex);
                }

                Vector3 newCenter;
                if (keepPosition && hadPosition && TryGetCenter(obj, out newCenter))
                {
                    // zones have no angle of their own (it is part of the corners), so only point objects get it back
                    Vector3[] pos = obj.GetObjPostion_ToMove_General();
                    // (a collision face has its angle in its vertices)
                    if (pos.Length == 1 && oldRotation != null && type != GroupType.SAT && type != GroupType.EAT) obj.SetObjRotarionAngles_ToMove(oldRotation);
                    Shift(obj, oldCenter - newCenter);
                }
                result.Objects.Add(obj);
            }
            RefreshAfter(result.Objects);
            return result;
        }

        private static void ReplaceSpecial(Object3D obj, byte[] line, byte index)
        {
            SpecialMethods methods = ((SpecialNodeGroup)obj.Parent).PropertyMethods;
            SpecialFileFormat format = Utils.GroupTypeToSpecialFileFormat(obj.Group);
            ushort id = obj.ObjLineRef;
            bool wasItem = methods.GetSpecialType(id) == SpecialType.T03_Items;
            ushort secondIndex = wasItem ? methods.ReturnSecundIndex(id) : (ushort)0;

            DataBase.Extras.RemoveObj(id, format);
            SetLine(obj.Group, id, line);
            methods.SetSpecialIndex(id, index);
            if (methods.GetSpecialType(id) == SpecialType.T03_Items)
            {
                if (wasItem) methods.SetSecundIndex(id, secondIndex);
                else SetFreeSecondIndex(obj.Group, methods, id);
            }
            DataBase.Extras.AddExtrasForObj(obj, format);
        }

        #endregion
    }
}
