using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SimpleEndianBinaryIO;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Preset
{
    /// <summary>
    /// Effect entries that go to the .EFF of another room, with what they use of their own file: textures (Tables 0, 5, 6),
    /// models (Tables 4, 10), paths (Tables 3, 9) and the Table 7 groups they start. Something the other file already has is used
    /// from there; when its number means something else in the other file, the copy gets a free number.
    /// </summary>
    internal sealed class EffTransfer
    {
        private const int EffectId = 0x01, PictureId = 0x02, Owner = 0xC8, Number = 0xC9; // in the line of an Effect Entry
        private const byte FirstModel = 0xFC, PathFollower = 0x06, GroupStarter = 0x0C, OwnerRoom = 1;

        private sealed class Picture { public byte[] Id, Size, Tpl; }
        private sealed class Model { public byte[] Id, Bin, Tpl; }
        private sealed class Route { public byte[] Id; public List<byte[]> Points; }

        private readonly Dictionary<byte, Picture> pictures = new Dictionary<byte, Picture>();
        private readonly Dictionary<byte, Model> models = new Dictionary<byte, Model>();
        private readonly Dictionary<byte, Route> routes = new Dictionary<byte, Route>();
        private readonly PresetEntry preset;

        private static bool IsEntry(PresetObject item) { return item.GetGroupType() == GroupType.EFF_EffectEntry; }
        private static ushort IdOf(byte[] line) { return EndianBitConverter.ToUInt16(line, 0, DataBase.FileEFF.Endian); }

        /// <summary>The Table 7 groups that the entries of this list start, and the ones those start.</summary>
        public static List<Object3D> WithStartedGroups(List<Object3D> objects)
        {
            File_EFFBLOB_Group file = DataBase.FileEFF;
            if (file == null) return objects;
            var result = new List<Object3D>(objects);
            for (int i = 0; i < result.Count; i++)
            {
                Object3D obj = result[i];
                IEnumerable<byte[]> lines = null;
                if (obj.Group == GroupType.EFF_EffectEntry) lines = new[] { file._TableEffectEntry.EffectEntry[obj.ObjLineRef].Line };
                else if (file.TryGetEffectGroup(obj, out EffectEntryTableID table, out ushort order))
                    lines = file._TableEffectEntry.EffectEntry.Values.Where(e => e.TableID == table && e.GroupOrderID == order).Select(e => e.Line);
                if (lines == null) continue;
                foreach (byte started in lines.Where(l => l[EffectId] == GroupStarter && l[Owner] == OwnerRoom).Select(l => l[Number]).Distinct().ToList())
                {
                    Object3D group = DataBase.NodeEFF_Table7_Effect_0.Nodes.Cast<Object3D>().FirstOrDefault(o => file._Table7_Effect0_Group.Table_Effect_Group[o.ObjLineRef].OrderID == started);
                    if (group != null && !result.Contains(group)) result.Add(group);
                }
            }
            return result;
        }

        /// <summary>Call it while the room that the entries come from is active.</summary>
        public EffTransfer(PresetEntry preset)
        {
            this.preset = preset;
            File_EFFBLOB_Group file = DataBase.FileEFF;
            foreach (PresetObject item in preset.Objects.Where(IsEntry))
            {
                byte[] line = item.BuildLine(null);
                byte picture = line[PictureId];
                if (line[EffectId] >= FirstModel)
                {
                    foreach (var row in file._Table4.TableLines.Values.Where(r => IdOf(r.Line) == picture && r.OrderID < file.Table10Bin.Length && r.OrderID < file.Table10Tpl.Length).Take(1))
                        models[picture] = new Model { Id = Copy(row.Line), Bin = file.Table10Bin[row.OrderID], Tpl = Copy(file.Table10Tpl[row.OrderID]) };
                }
                else
                {
                    foreach (var row in file._Table0.TableLines.Values.Where(r => IdOf(r.Line) == picture && r.OrderID < file.Table5Tpl.Length).Take(1))
                    {
                        byte[] size = file._Table6.TableLines.Values.Where(r => r.OrderID == row.OrderID).Select(r => r.Line).FirstOrDefault();
                        if (size != null) pictures[picture] = new Picture { Id = Copy(row.Line), Size = Copy(size), Tpl = Copy(file.Table5Tpl[row.OrderID]) };
                    }
                }
                if (line[EffectId] == PathFollower)
                {
                    Route route = RouteOf(file, line[Number]);
                    if (route != null) routes[line[Number]] = route;
                }
            }
        }

        private static byte[] Copy(byte[] data) { return data == null ? null : (byte[])data.Clone(); }
        private static bool Same(byte[] a, byte[] b) { return a != null && b != null && a.SequenceEqual(b); }

        // the position of a path number in Table 3 is the position of the path in Table 9
        private static Route RouteOf(File_EFFBLOB_Group file, byte id)
        {
            var ids = file._Table3.TableLines.Values.OrderBy(r => r.OrderID).ToList();
            int at = ids.FindIndex(r => IdOf(r.Line) == id);
            var groups = file._Table9.Table9Lines.Values.Select(r => r.GroupOrderID).Distinct().OrderBy(g => g).ToList();
            if (at < 0 || at >= groups.Count) return null;
            return new Route { Id = Copy(ids[at].Line), Points = file._Table9.Table9Lines.Values.Where(r => r.GroupOrderID == groups[at]).OrderBy(r => r.EntryOrderID).Select(r => Copy(r.Line)).ToList() };
        }

        #region pictures of the room packs

        private IEnumerable<byte[]> Tpls() { return pictures.Values.Select(p => p.Tpl).Concat(models.Values.Select(m => m.Tpl)).Where(t => t != null); }

        /// <summary>Where the pack number and the picture number of every image of a TPL are.</summary>
        private static IEnumerable<int> References(byte[] tpl)
        {
            if (tpl.Length < 12) yield break;
            uint count = BitConverter.ToUInt32(tpl, 4), table = BitConverter.ToUInt32(tpl, 8);
            for (uint i = 0; i < count && table + i * 8 + 8 <= tpl.Length; i++)
            {
                uint header = BitConverter.ToUInt32(tpl, (int)(table + i * 8));
                if (header + 12L > tpl.Length) continue;
                uint at = BitConverter.ToUInt32(tpl, (int)header + 8);
                if (at + 8L <= tpl.Length) yield return (int)at;
            }
        }

        /// <summary>The images that are in the pack of a room (4400XXXX) other than this one.</summary>
        public int CountRoomPictures(uint targetPack)
        {
            return Tpls().SelectMany(t => References(t).Select(at => Key(t, at))).Where(k => IsOtherRoom(k.Item1, targetPack)).Distinct().Count();
        }

        private static Tuple<uint, uint> Key(byte[] tpl, int at) { return Tuple.Create(BitConverter.ToUInt32(tpl, at), BitConverter.ToUInt32(tpl, at + 4)); }
        private static bool IsOtherRoom(uint pack, uint target) { return (pack & 0xFFFF0000) == TexturePack.RoomPrefix && pack != target; }

        /// <summary>The pack of a room that can be written, null when there is none.</summary>
        public static string WritablePack(uint id)
        {
            return PackFiles.All(id).FirstOrDefault(p => p.EndsWith(".pack", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".pack.lfs", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Adds the images to the pack of the other room (a .bak of it is kept) and lets the copied textures use them. Throws when the pack cannot be written.</summary>
        public void CopyRoomPictures(string packPath)
        {
            var sources = new Dictionary<uint, List<TexturePack>>();
            var numbers = new Dictionary<Tuple<uint, uint>, int>();
            using (TexturePack target = TexturePack.Load(packPath))
            {
                try
                {
                    foreach (byte[] tpl in Tpls())
                        foreach (int at in References(tpl))
                        {
                            var key = Key(tpl, at);
                            if (!IsOtherRoom(key.Item1, target.Id) || numbers.ContainsKey(key)) continue;
                            if (!sources.TryGetValue(key.Item1, out List<TexturePack> packs)) sources.Add(key.Item1, packs = PackFiles.All(key.Item1).Select(OpenPack).Where(p => p != null).ToList());
                            TexturePack.Entry image = packs.Where(p => key.Item2 < p.Images.Count).Select(p => p.Images[(int)key.Item2]).FirstOrDefault(e => e != null);
                            if (image != null) numbers.Add(key, target.Add(image.Read()));
                        }
                    if (target.Changed)
                    {
                        if (!File.Exists(packPath + ".bak")) File.Copy(packPath, packPath + ".bak");
                        target.SaveTo(packPath);
                    }
                }
                finally { foreach (TexturePack pack in sources.Values.SelectMany(p => p)) pack.Dispose(); }

                foreach (byte[] tpl in Tpls())
                    foreach (int at in References(tpl).ToList())
                    {
                        if (!numbers.TryGetValue(Key(tpl, at), out int number)) continue;
                        BitConverter.GetBytes(target.Id).CopyTo(tpl, at);
                        BitConverter.GetBytes(number).CopyTo(tpl, at + 4);
                    }
            }
        }

        private static TexturePack OpenPack(string path)
        {
            try { return TexturePack.Load(path); }
            catch (Exception) { return null; } // .yz2
        }

        #endregion

        /// <summary>Call it in the room that gets the entries, before PresetService.Add: adds what the entries need and changes their numbers.</summary>
        public void Bring()
        {
            File_EFFBLOB_Group file = DataBase.FileEFF;
            var pictureIds = pictures.ToDictionary(p => p.Key, p => Bring(file, p.Key, p.Value));
            var modelIds = models.ToDictionary(p => p.Key, p => Bring(file, p.Key, p.Value));
            var routeIds = routes.ToDictionary(p => p.Key, p => Bring(file, p.Key, p.Value));
            foreach (PresetObject item in preset.Objects.Where(IsEntry))
            {
                byte[] line = item.BuildLine(null);
                byte id;
                if ((line[EffectId] >= FirstModel ? modelIds : pictureIds).TryGetValue(line[PictureId], out id)) line[PictureId] = id;
                if (line[EffectId] == PathFollower && routeIds.TryGetValue(line[Number], out id)) line[Number] = id;
                item.SetBytes(line);
            }
        }

        /// <summary>The same number when it is free, else the first free one after the highest of the file.</summary>
        private static byte FreeId(IEnumerable<ushort> used, byte wanted)
        {
            var ids = new HashSet<int>(used.Select(u => (int)u));
            if (!ids.Contains(wanted)) return wanted;
            int highest = ids.Where(i => i < 0xFC).DefaultIfEmpty(0).Max();
            foreach (int id in Enumerable.Range(highest + 1, 0xFB - highest < 0 ? 0 : 0xFB - highest).Concat(Enumerable.Range(1, 0xFA))) if (!ids.Contains(id)) return (byte)id;
            throw new InvalidDataException(Lang.T("The EFF of the other map has no free numbers left."));
        }

        /// <summary>What the entries of the file use. A number that is not in its own table is one of the core EFF, which a new row would hide.</summary>
        private static IEnumerable<ushort> UsedIds(File_EFFBLOB_Group file, bool models)
        {
            return file._TableEffectEntry.EffectEntry.Values.Where(e => e.Line[EffectId] >= FirstModel == models).Select(e => (ushort)e.Line[PictureId]);
        }

        private static byte[] WithId(byte[] line, byte id)
        {
            line = Copy(line);
            EndianBitConverter.GetBytes((ushort)id, DataBase.FileEFF.Endian).CopyTo(line, 0);
            return line;
        }

        private static void AddRow(File_EFFBLOB_Group.EffTableBase table, byte[] line, ushort order)
        {
            ushort id = table.ChangeAmountMethods.AddNewLineID();
            table.Methods.SetLine(id, line);
            table.Methods.SetEntryOrderID(id, order);
        }

        private static ushort NextOrder(int files, params File_EFFBLOB_Group.EffTableBase[] tables)
        {
            return (ushort)Math.Max(files, tables.SelectMany(t => t.TableLines.Values).Select(r => r.OrderID + 1).DefaultIfEmpty(0).Max());
        }

        private static byte[][] WithFile(byte[][] files, int at, byte[] data)
        {
            byte[][] result = Enumerable.Range(0, at + 1).Select(i => i < files.Length ? files[i] : new byte[0]).ToArray(); // the old array belongs to the undo step
            result[at] = data;
            return result;
        }

        private static byte Bring(File_EFFBLOB_Group file, byte id, Picture picture)
        {
            foreach (var row in file._Table0.TableLines.Values.Where(r => r.OrderID < file.Table5Tpl.Length))
            {
                if (IdOf(row.Line) > byte.MaxValue || !Same(file.Table5Tpl[row.OrderID], picture.Tpl)) continue;
                if (file._Table6.TableLines.Values.Any(r => r.OrderID == row.OrderID && Same(r.Line, picture.Size))) return (byte)IdOf(row.Line);
            }
            id = FreeId(file._Table0.TableLines.Values.Select(r => IdOf(r.Line)).Concat(UsedIds(file, false)), id);
            ushort order = NextOrder(file.Table5Tpl.Length, file._Table0, file._Table6);
            AddRow(file._Table0, WithId(picture.Id, id), order);
            AddRow(file._Table6, picture.Size, order);
            file.Table5Tpl = WithFile(file.Table5Tpl, order, picture.Tpl);
            return id;
        }

        private static byte Bring(File_EFFBLOB_Group file, byte id, Model model)
        {
            foreach (var row in file._Table4.TableLines.Values.Where(r => r.OrderID < file.Table10Bin.Length && r.OrderID < file.Table10Tpl.Length))
                if (IdOf(row.Line) <= byte.MaxValue && Same(file.Table10Bin[row.OrderID], model.Bin) && Same(file.Table10Tpl[row.OrderID], model.Tpl)) return (byte)IdOf(row.Line);
            id = FreeId(file._Table4.TableLines.Values.Select(r => IdOf(r.Line)).Concat(UsedIds(file, true)), id);
            ushort order = NextOrder(Math.Max(file.Table10Bin.Length, file.Table10Tpl.Length), file._Table4);
            AddRow(file._Table4, WithId(model.Id, id), order);
            file.Table10Bin = WithFile(file.Table10Bin, order, model.Bin);
            file.Table10Tpl = WithFile(file.Table10Tpl, order, model.Tpl);
            return id;
        }

        private static byte Bring(File_EFFBLOB_Group file, byte id, Route route)
        {
            Route old = RouteOf(file, id);
            if (old != null && old.Points.Count == route.Points.Count && old.Points.Zip(route.Points, Same).All(s => s)) return id;
            int groups = file._Table9.Table9Lines.Values.Select(r => r.GroupOrderID).Distinct().Count();
            if (groups != file._Table3.TableLines.Count) throw new InvalidDataException(Lang.T("Tables 3 and 9 of the EFF of the other map do not have the same number of paths."));
            id = FreeId(file._Table3.TableLines.Values.Select(r => IdOf(r.Line)), id);
            ushort group = (ushort)file._Table9.Table9Lines.Values.Select(r => r.GroupOrderID + 1).DefaultIfEmpty(0).Max();
            AddRow(file._Table3, WithId(route.Id, id), NextOrder(0, file._Table3));
            for (ushort i = 0; i < route.Points.Count; i++)
            {
                ushort line = file._Table9.ChangeAmountMethods.AddNewLineID();
                file._Table9.Table9Lines[line] = (Copy(route.Points[i]), i, group);
                DataBase.NodeEFF_Table9.Nodes.Add(Object3D.CreateNewInstance(GroupType.EFF_Table9, line));
            }
            return id;
        }

        /// <summary>Call it after PresetService.Add had no problems. The groups have their new numbers now.</summary>
        public void Finish(List<Object3D> added)
        {
            File_EFFBLOB_Group file = DataBase.FileEFF;
            var groups = new Dictionary<int, ushort>(); // Table 7: old number -> new one
            var sources = preset.Objects.Where(o => o.GetGroupType() == GroupType.EFF_Table7_Effect_0 || o.GetGroupType() == GroupType.EFF_Table8_Effect_1).ToList();
            var results = added.Where(o => o.Group == GroupType.EFF_Table7_Effect_0 || o.Group == GroupType.EFF_Table8_Effect_1).ToList();
            for (int i = 0; i < sources.Count && i < results.Count; i++)
            {
                if (!file.TryGetEffectGroup(results[i], out EffectEntryTableID table, out ushort order)) continue;
                if (table == EffectEntryTableID.Table7) groups[sources[i].SourceGroup] = order;
                // every Table 8 group has a row here; the EAR zones of the other room are not the ones it came from
                else if (file._Table2.FindEarRow(order) == null) file._Table2.SetEarRow(order, ushort.MaxValue);
            }
            foreach (Object3D entry in added.Where(o => o.Group == GroupType.EFF_EffectEntry))
            {
                byte[] line = file._TableEffectEntry.EffectEntry[entry.ObjLineRef].Line;
                if (line[EffectId] == GroupStarter && line[Owner] == OwnerRoom && groups.TryGetValue(line[Number], out ushort now) && now <= byte.MaxValue) line[Number] = (byte)now;
            }
            // rows without a node in the tree yet
            AddNodes(DataBase.NodeEFF_Table0, file._Table0, GroupType.EFF_Table0);
            AddNodes(DataBase.NodeEFF_Table2, file._Table2, GroupType.EFF_Table2);
            AddNodes(DataBase.NodeEFF_Table3, file._Table3, GroupType.EFF_Table3);
            AddNodes(DataBase.NodeEFF_Table4, file._Table4, GroupType.EFF_Table4);
            AddNodes(DataBase.NodeEFF_Table6, file._Table6, GroupType.EFF_Table6);
            Re4Eff.EffTextureLibrary.Reset();
            EffTable4LinkedModels.Clear();
        }

        private static void AddNodes(TreeNodeGroup group, File_EFFBLOB_Group.EffTableBase table, GroupType type)
        {
            var known = new HashSet<ushort>(group.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef));
            foreach (ushort id in table.TableLines.Keys.Where(id => !known.Contains(id)).ToList()) group.Nodes.Add(Object3D.CreateNewInstance(type, id));
        }
    }
}
