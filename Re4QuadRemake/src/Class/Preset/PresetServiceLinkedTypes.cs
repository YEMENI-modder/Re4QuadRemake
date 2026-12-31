using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Preset
{
    // The formats whose objects are not one independent line: CAM (trigger + camera), RTP (points + links), EFF (groups +
    // entries), and the ones with references of their own (OSD, SLD, SAT / EAT).
    public static partial class PresetService
    {
        public static bool CanReplace(GroupType type)
        {
            return type != GroupType.CAM && type != GroupType.CAM_ZONE && type != GroupType.RTP
                && type != GroupType.EFF_Table7_Effect_0 && type != GroupType.EFF_Table8_Effect_1;
        }

        // Views that are built from the raw data and do not notice a change by themselves
        private static void RefreshAfter(List<Object3D> objects)
        {
            var types = new HashSet<GroupType>(objects.Select(o => o.Group));
            if (types.Contains(GroupType.LIT_ENTRYS)) DataBase.NodeLIT_Entrys.OnMoveNode();
            if (types.Contains(GroupType.EFF_EffectEntry)) DataBase.NodeEFF_EffectEntry.OnMoveNode();
            if (types.Contains(GroupType.EFF_Table9)) DataBase.NodeEFF_Table9.OnMoveNode();
            if (types.Contains(GroupType.SMX)) FileManager.ApplySmxToRoom();
            if (types.Contains(GroupType.SAT)) DataBase.FileSAT.Touch();
            if (types.Contains(GroupType.EAT)) DataBase.FileEAT.Touch();
        }

        #region CAM

        // A trigger and each keyframe of its camera are separate tree objects, but they are one thing in the file
        private static void AddCamEntries(PresetEntry preset, List<Object3D> objects)
        {
            var entries = new SortedSet<ushort>();
            foreach (Object3D obj in objects)
            {
                if (obj.Group == GroupType.CAM_ZONE) entries.Add(obj.ObjLineRef);
                else if (obj.Group == GroupType.CAM)
                {
                    int entry = DataBase.FileCAM.EntryOfCamNode(obj.ObjLineRef);
                    if (entry >= 0) entries.Add((ushort)entry);
                }
            }

            foreach (ushort entry in entries)
            {
                CamZoneRecord zone = DataBase.FileCAM.Zones[entry];
                CamCameraRecord camera = null;
                if (zone.CameraIndex >= 0) DataBase.FileCAM.Cameras.TryGetValue((ushort)zone.CameraIndex, out camera);
                preset.Objects.Add(new PresetObject
                {
                    FileFormat = GroupType.CAM.ToString(),
                    Variant = "",
                    Label = CleanLabel(DataBase.FileCAM.ZoneDisplayMethods.GetNodeText(entry)),
                    CamZone = zone.Clone(),
                    Camera = camera?.Clone()
                });
            }
        }

        private static int AddCamEntry(PresetObject item)
        {
            return item.CamZone == null ? -1 : DataBase.FileCAM.AddEntry(item.CamZone, item.Camera);
        }

        private static Vector3 CamEntryCenter(ushort entry)
        {
            CamZoneRecord zone = DataBase.FileCAM.Zones[entry];
            if (zone.Points.Count == 0) return Vector3.Zero;
            return new Vector3(zone.Points.Average(p => p.X), zone.Bottom, zone.Points.Average(p => p.Z));
        }

        private static void ShiftCamEntry(ushort entry, Vector3 delta)
        {
            CamZoneRecord zone = DataBase.FileCAM.Zones[entry];
            foreach (CamVector p in zone.Points)
            {
                p.X += delta.X;
                p.Z += delta.Z;
            }
            zone.Bottom += delta.Y;

            CamCameraRecord camera;
            if (zone.CameraIndex < 0 || !DataBase.FileCAM.Cameras.TryGetValue((ushort)zone.CameraIndex, out camera)) return;
            // the keyframes of these types are offsets from the player, not places in the room:
            // 1 = behind the player, 5 = locked rotation at the player, 8 = over the shoulder
            if (camera.CamType == 1 || camera.CamType == 5 || camera.CamType == 8) return;
            foreach (CamVector p in camera.Positions.Concat(camera.Targets))
            {
                p.X += delta.X;
                p.Y += delta.Y;
                p.Z += delta.Z;
            }
        }

        #endregion

        #region RTP

        private static void AddRoutePoints(PresetEntry preset, List<Object3D> objects)
        {
            List<ushort> ids = objects.Where(o => o.Group == GroupType.RTP).Select(o => o.ObjLineRef).ToList();
            foreach (ushort id in ids)
            {
                PresetObject item = new PresetObject
                {
                    FileFormat = GroupType.RTP.ToString(),
                    Variant = "",
                    Label = DataBase.FileRTP.DisplayMethods.GetNodeText(id),
                    SourceIndex = id,
                    // links that leave the selection cannot be kept
                    Links = DataBase.FileRTP.GetNodeEntries(id).Where(x => ids.Contains(x.TargetNode))
                        .Select(x => new PresetRouteLink { Target = x.TargetNode, Distance = x.Distance }).ToList()
                };
                item.SetBytes(DataBase.FileRTP.Nodes[id].Raw);
                preset.Objects.Add(item);
            }
        }

        private static void AddRoute(PresetEntry preset, PresetResult result)
        {
            List<PresetObject> items = preset.Objects.Where(o => o.GetGroupType() == GroupType.RTP).ToList();
            if (items.Count == 0) return;

            string problem = CheckTarget(items[0], GroupType.RTP);
            int first = -1;
            if (problem == null)
            {
                List<byte[]> lines = items.Select(o => o.BuildLine(null)).ToList();
                if (lines.Any(l => l == null || l.Length != 16))
                {
                    problem = Lang.GetText(eLang.PresetProblemDamaged);
                }
                else
                {
                    var points = lines.Select(l => new Vector3(BitConverter.ToSingle(l, 0), BitConverter.ToSingle(l, 4), BitConverter.ToSingle(l, 8))).ToList();
                    var links = items.Select(o => (o.Links ?? new List<PresetRouteLink>())
                        .Select(x => new KeyValuePair<int, ushort>(items.FindIndex(t => t.SourceIndex == x.Target), x.Distance))
                        .Where(x => x.Key >= 0)
                        .Select(x => new RtpDistanceEntry { TargetNode = (ushort)x.Key, Distance = x.Value }).ToList()).ToList();
                    first = DataBase.FileRTP.AddNetwork(points, links);
                    if (first < 0) problem = Lang.GetText(eLang.PresetProblemLimit);
                }
            }
            if (problem != null)
            {
                result.Problems.Add("RTP: " + problem);
                return;
            }
            result.Objects.AddRange(DataBase.NodeRTP.Nodes.Cast<Object3D>().Where(o => o.ObjLineRef >= first));
        }

        #endregion

        #region EFF

        private static NewAge_EFF_EffectGroup_NodeGroup EffGroupNode(GroupType type)
        {
            return type == GroupType.EFF_Table7_Effect_0 ? DataBase.NodeEFF_Table7_Effect_0 : DataBase.NodeEFF_Table8_Effect_1;
        }

        private static GroupType EffGroupTypeOf(byte table)
        {
            return table == (byte)EffectEntryTableID.Table7 ? GroupType.EFF_Table7_Effect_0 : GroupType.EFF_Table8_Effect_1;
        }

        private static KeyValuePair<GroupType, int> EffGroupKey(Object3D obj)
        {
            if (obj.Group == GroupType.EFF_Table9) return new KeyValuePair<GroupType, int>(obj.Group, DataBase.NodeEFF_Table9.PropertyMethods.GetGroupOrderID(obj.ObjLineRef));
            if (obj.Group != GroupType.EFF_EffectEntry) return new KeyValuePair<GroupType, int>(obj.Group, EffGroupNode(obj.Group).PropertyMethods.GetEntryOrderID(obj.ObjLineRef));
            var methods = DataBase.NodeEFF_EffectEntry.PropertyMethods;
            return new KeyValuePair<GroupType, int>(EffGroupTypeOf(methods.GetTableID(obj.ObjLineRef)), methods.GetGroupOrderID(obj.ObjLineRef));
        }

        // A selected Effect Group brings all its entries. Selected entries bring only the header of their group,
        // because their position is relative to it.
        private static List<Object3D> WithWholeEffGroups(IEnumerable<Object3D> objects)
        {
            List<Object3D> list = objects.ToList();
            if (!list.Any(o => IsEff(o.Group) && o.Group != GroupType.EFF_Table9)) return list;

            var whole = new HashSet<KeyValuePair<GroupType, int>>(list.Where(o => o.Group == GroupType.EFF_Table7_Effect_0 || o.Group == GroupType.EFF_Table8_Effect_1).Select(EffGroupKey));
            var used = new HashSet<KeyValuePair<GroupType, int>>(whole.Concat(list.Where(o => o.Group == GroupType.EFF_EffectEntry).Select(EffGroupKey)));
            var selected = new HashSet<int>(list.Select(o => o.HashCodeID));

            var headers = DataBase.NodeEFF_Table7_Effect_0.Nodes.Cast<Object3D>().Concat(DataBase.NodeEFF_Table8_Effect_1.Nodes.Cast<Object3D>()).Where(o => used.Contains(EffGroupKey(o)));
            var entries = DataBase.NodeEFF_EffectEntry.Nodes.Cast<Object3D>().Where(o => selected.Contains(o.HashCodeID) || whole.Contains(EffGroupKey(o)));
            List<Object3D> result = list.Where(o => !IsEff(o.Group) || o.Group == GroupType.EFF_Table9).ToList();
            result.AddRange(headers);
            result.AddRange(entries);
            return result;
        }

        private static void SetEffSource(PresetObject item, Object3D obj)
        {
            item.SourceGroup = EffGroupKey(obj).Value;
            if (obj.Group == GroupType.EFF_EffectEntry) item.SourceTable = DataBase.NodeEFF_EffectEntry.PropertyMethods.GetTableID(obj.ObjLineRef);
        }

        // Every group / path of the preset becomes a new one, it is never mixed with what the file already has
        private static void PlaceInEffGroup(PresetObject item, Object3D added, Dictionary<KeyValuePair<GroupType, int>, ushort> groups)
        {
            GroupType type = added.Group;
            GroupType groupType = type == GroupType.EFF_EffectEntry ? EffGroupTypeOf(item.SourceTable) : type;
            ushort id = added.ObjLineRef;

            if (type == GroupType.EFF_EffectEntry) DataBase.NodeEFF_EffectEntry.PropertyMethods.SetTableID(id, item.SourceTable);

            var key = new KeyValuePair<GroupType, int>(groupType, item.SourceGroup);
            ushort group;
            if (!groups.TryGetValue(key, out group))
            {
                group = FirstFreeEffGroup(groupType, id);
                groups.Add(key, group);
            }

            if (type == GroupType.EFF_EffectEntry) DataBase.NodeEFF_EffectEntry.PropertyMethods.SetGroupOrderID(id, group);
            else if (type == GroupType.EFF_Table9) DataBase.NodeEFF_Table9.PropertyMethods.SetGroupOrderID(id, group);
            else EffGroupNode(type).PropertyMethods.SetEntryOrderID(id, group);
        }

        // one above everything in use, ignoring the object that is being placed
        private static ushort FirstFreeEffGroup(GroupType groupType, ushort ignoreId)
        {
            File_EFFBLOB_Group file = DataBase.FileEFF;
            IEnumerable<int> used;
            if (groupType == GroupType.EFF_Table9)
            {
                used = file._Table9.Table9Lines.Where(x => x.Key != ignoreId).Select(x => (int)x.Value.GroupOrderID);
            }
            else
            {
                bool table7 = groupType == GroupType.EFF_Table7_Effect_0;
                EffectEntryTableID table = table7 ? EffectEntryTableID.Table7 : EffectEntryTableID.Table8;
                used = file._TableEffectGroups[table].Table_Effect_Group.Where(x => x.Key != ignoreId).Select(x => (int)x.Value.OrderID)
                    .Concat(file._TableEffectEntry.EffectEntry.Where(x => x.Key != ignoreId && x.Value.TableID == table).Select(x => (int)x.Value.GroupOrderID));
            }
            return (ushort)(used.DefaultIfEmpty(-1).Max() + 1);
        }

        private static bool HasEffGroupHeader(Object3D entry)
        {
            var key = EffGroupKey(entry);
            return EffGroupNode(key.Key).PropertyMethods != null
                && DataBase.FileEFF._TableEffectGroups[key.Key == GroupType.EFF_Table7_Effect_0 ? EffectEntryTableID.Table7 : EffectEntryTableID.Table8].GetExistGroupID((ushort)key.Value);
        }

        // in the room, not relative to the group, whatever the View option says
        private static Vector3 EffEntryPosition(Object3D entry)
        {
            bool old = Globals.EFF_Use_Group_Position;
            Globals.EFF_Use_Group_Position = true;
            try { return entry.GetObjPosition_ToCamera() * RenderToGame; }
            finally { Globals.EFF_Use_Group_Position = old; }
        }

        #endregion

        #region SAT / EAT, OSD, SLD

        private static void SetCollisionLine(GroupType type, ushort id, byte[] line)
        {
            File_Collision_Group file = type == GroupType.SAT ? DataBase.FileSAT : DataBase.FileEAT;
            // a block this file does not have would be lost when saving
            if (line[File_Collision_Group.OffBlock] >= file.BlockCount) line[File_Collision_Group.OffBlock] = 0;
            file.Lines[id] = line;
        }

        private static byte NewAevIndex(byte index, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            int newIndex;
            return links.TryGetValue(new KeyValuePair<GroupType, int>(GroupType.AEV, index), out newIndex) ? (byte)newIndex : index;
        }

        private static void FixOsdLinks(OsdEntry entry, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            entry.Aev = NewAevIndex(entry.Aev, links);
            entry.Success = entry.Success.ConvertAll(x => NewAevIndex(x, links));
            entry.Fail = entry.Fail.ConvertAll(x => NewAevIndex(x, links));
        }

        private static void FixSldLinks(byte[] line, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            var offsets = new List<int> { 0x0A, 0x0E, 0x4A }; // barrier, respawn and move AEV
            if (line[0x10] != 4) offsets.AddRange(Enumerable.Range(0, Math.Min((int)line[0x56], File_SLD_Group.MaxAev)).Select(i => File_SLD_Group.FixedSize + 2 * i));
            foreach (int offset in offsets)
            {
                ushort index = File_SLD_Group.GetU16(line, offset);
                if (index <= byte.MaxValue) File_SLD_Group.SetU16(line, offset, NewAevIndex((byte)index, links));
            }
        }

        // Type 0F: the animation it starts, the event it controls and the OPEN event of a CLOSE one
        private static void FixAnimationEvent(ushort id, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            if (DataBase.FileAEV.GetRe4Version != Re4Version.UHD) return;
            byte[] line = DataBase.FileAEV.Lines[id];
            if (line[0x35] != 0x0F || System.Text.Encoding.ASCII.GetString(line, 0x8C, 4) != "ANM6") return;
            int animation;
            if (links.TryGetValue(new KeyValuePair<GroupType, int>(GroupType.ANM, File_ANM_Group.U16(line, 0x6A)), out animation)) File_ANM_Group.Set16(line, 0x6A, (ushort)animation);
            if (line[0x76] != 0) line[0x78] = NewAevIndex(line[0x78], links);
            if (File_ANM_Group.U16(line, 0x70) <= byte.MaxValue) line[0x70] = NewAevIndex(line[0x70], links);
        }

        private static void FixAnmLinks(byte[] record, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            foreach (int offset in new[] { File_ANM_Group.Next, File_ANM_Group.Parallel, File_ANM_Group.LoopStart })
            {
                uint old = File_ANM_Group.U32(record, offset);
                int animation;
                if (old == 0) continue;
                // a link to a record that did not come along would play something else here
                File_ANM_Group.Set32(record, offset, links.TryGetValue(new KeyValuePair<GroupType, int>(GroupType.ANM, (int)old), out animation) ? (uint)animation : 0);
            }
            FixAttachments(record, File_ANM_Group.AevCount, File_ANM_Group.AevList, GroupType.AEV, links);
            FixAttachments(record, File_ANM_Group.ItaCount, File_ANM_Group.ItaList, GroupType.ITA, links);
        }

        private static void FixAttachments(byte[] record, int count, int list, GroupType type, Dictionary<KeyValuePair<GroupType, int>, int> links)
        {
            for (int i = 0; i < File_ANM_Group.U16(record, count); i++)
            {
                int index;
                if (links.TryGetValue(new KeyValuePair<GroupType, int>(type, File_ANM_Group.U16(record, list + 4 * i)), out index)) File_ANM_Group.Set16(record, list + 4 * i, (ushort)index);
            }
        }

        private static void ShiftSld(byte[] line, Vector3 delta)
        {
            Action<int> shift = offset =>
            {
                BitConverter.GetBytes(BitConverter.ToSingle(line, offset) + delta.X).CopyTo(line, offset);
                BitConverter.GetBytes(BitConverter.ToSingle(line, offset + 4) + delta.Y).CopyTo(line, offset + 4);
                BitConverter.GetBytes(BitConverter.ToSingle(line, offset + 8) + delta.Z).CopyTo(line, offset + 8);
            };
            shift(0x14);
            // the target of the moving types follows, unless it is already stored relative to the start
            bool moves = line[0x10] >= 1 && line[0x10] <= 3;
            if (moves && line[0x12] != 1) shift(0x2C);
        }

        #endregion
    }
}
