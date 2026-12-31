using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    internal sealed class RoomBank
    {
        internal static RoomBank Bound { get; private set; }

        internal static readonly string[] FileTypes = { "AEV", "ITA", "ESL" };

        internal string Room { get; }
        internal byte Number { get; }
        internal string Caption => $"{Room} / {Number:X2}";
        internal SpecialNodeGroup Events { get; private set; } = new SpecialNodeGroup { Group = GroupType.AEV, Name = Consts.NodeAEV };
        internal SpecialNodeGroup Items { get; private set; } = new SpecialNodeGroup { Group = GroupType.ITA, Name = Consts.NodeITA };
        internal EnemyNodeGroup Enemies { get; private set; } = new EnemyNodeGroup { Group = GroupType.ESL, Name = Consts.NodeESL };
        internal ExtraNodeGroup ExtrasNode { get; private set; } = new ExtraNodeGroup { Group = GroupType.EXTRAS, Name = Consts.NodeEXTRAS };
        private FileSpecialGroup events;
        private FileSpecialGroup items;
        private FileEnemyEslGroup enemies;
        private ExtraGroup extras = new ExtraGroup();
        private string eventPath, itemPath, enemyPath;

        internal RoomBank(string room, byte number)
        {
            Room = room;
            Number = number;
            foreach (var root in Roots)
            {
                root.NodeFont = Globals.TreeNodeFontText;
                root.Text = $"{root.Group}  {Caption}";
            }
            Events.ForeColor = Globals.NodeColorAEV;
            Items.ForeColor = Globals.NodeColorITA;
            Enemies.ForeColor = Globals.NodeColorESL;
            ExtrasNode.ForeColor = Globals.NodeColorEXTRAS;
            ExtrasNode.MoveMethods = extras.MoveMethods;
            ExtrasNode.DisplayMethods = extras.DisplayMethods;
        }

        internal TreeNodeGroup[] Roots => new TreeNodeGroup[] { Events, Items, Enemies, ExtrasNode };
        internal bool HasFiles => events != null || items != null || enemies != null;
        internal string PathOf(string type) => type == "AEV" ? eventPath : type == "ITA" ? itemPath : enemyPath;
        internal object FileOf(string type) => type == "AEV" ? (object)events : type == "ITA" ? items : (object)enemies;
        internal bool Owns(object file) => ReferenceEquals(file, events) || ReferenceEquals(file, items) ||
            ReferenceEquals(file, enemies) || ReferenceEquals(file, extras);

        internal static RoomBank CaptureCurrent()
        {
            var bank = new RoomBank("", 0)
            {
                Events = DataBase.NodeAEV,
                Items = DataBase.NodeITA,
                Enemies = DataBase.NodeESL,
                ExtrasNode = DataBase.NodeEXTRAS
            };
            bank.Capture();
            return bank;
        }

        internal void Capture()
        {
            events = DataBase.FileAEV;
            items = DataBase.FileITA;
            enemies = DataBase.FileESL;
            extras = DataBase.Extras;
            eventPath = Globals.FilePathAEV;
            itemPath = Globals.FilePathITA;
            enemyPath = Globals.FilePathESL;
        }

        internal void Bind()
        {
            Bound = string.IsNullOrEmpty(Room) ? null : this;
            DataBase.NodeAEV = Events;
            DataBase.NodeITA = Items;
            DataBase.NodeESL = Enemies;
            DataBase.NodeEXTRAS = ExtrasNode;
            DataBase.FileAEV = events;
            DataBase.FileITA = items;
            DataBase.FileESL = enemies;
            DataBase.Extras = extras;
            Globals.FilePathAEV = eventPath;
            Globals.FilePathITA = itemPath;
            Globals.FilePathESL = enemyPath;
        }

        internal void LoadMember(string type, string path, FileStream input, FileInfo info)
        {
            if (Number != 0 && type == "ESL")
                FileManager.LoadFileESL(input, info, true);
            else if (type == "ESL") FileManager.LoadFileESL(input, info);
            else if (type == "AEV") FileManager.LoadFileAEV_UHD(input, info);
            else FileManager.LoadFileITA_UHD(input, info);
            if (type == "AEV") Globals.FilePathAEV = path;
            else if (type == "ITA") Globals.FilePathITA = path;
            else Globals.FilePathESL = path;
            Capture();
        }

        internal static Action<FileStream> Writer(string type)
        {
            if (type == "AEV") return FileManager.SaveFileAEV;
            if (type == "ITA") return FileManager.SaveFileITA;
            return FileManager.SaveFileESL;
        }

        internal IEnumerable<string> Validate(bool numberedAdapter)
        {
            if (Number == 0) yield break;
            var admitted = new HashSet<int>();
            foreach (var file in new[] { events, items })
            {
                if (file == null) continue;
                bool ita = ReferenceEquals(file, items);
                var seen = new HashSet<int>();
                string type = ita ? "ITA" : "AEV";
                byte[] header = file.StartFile;
                bool legal = header != null && header.Length == 16 &&
                    BitConverter.ToUInt32(header, 0) == (ita ? 0x415449u : 0x564541u) &&
                    BitConverter.ToUInt16(header, 4) == (ita ? 0x105 : 0x104) && file.Lines.Count <= 256;
                if (!legal) yield return Lang.T("{0}: numbered banks require a UHD header and at most 256 records.", type);
                if (!ValidPadding(file.EndFile))
                {
                    legal = false;
                    yield return Lang.T("{0}: invalid numbered-bank padding.", type);
                }
                foreach (byte[] line in file.Lines.Values)
                {
                    byte kind = line[0x35];
                    int index = line[0x36] + (ita ? 128 : 0);
                    if (line[0x44] >= 16 || (line[0x34] & 4) != 0 || kind >= 22 || index > 255 || IsBankZeroExtension(line))
                    {
                        legal = false;
                        yield return Lang.T("{0} {1:X2}: the numbered loader rejects these fields or this patch signature.", type, line[0x36]);
                    }
                    if (!seen.Add(index) || admitted.Contains(index))
                    {
                        legal = false;
                        yield return Lang.T("{0} {1:X2}: runtime index {2:X2} collides after the ITA remap.", type, line[0x36], index);
                    }
                    if (!ita && kind == 4 && !numberedAdapter)
                        yield return Lang.T("AEV {0:X2}: Type 04 needs the numbered AEV-ESL adapter.", line[0x36]);
                }
                if (legal) admitted.UnionWith(seen);
            }

            if (enemies == null) yield break;
            ushort roomId = ushort.Parse(Utils.ExtractRoomNumber(Room), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            foreach (var entry in enemies.Lines)
            {
                byte[] line = entry.Value;
                if (line[1] < 0x10 || line[1] > 0x4F || BitConverter.ToUInt16(line, 0x18) != roomId)
                    yield return Lang.T("ESL {0:X2}: check the enemy family and room number.", entry.Key);
            }
        }

        private static bool ValidPadding(byte[] data)
        {
            if (data == null) return true;
            if (data.Length > 31) return false;
            int index = 0;
            while (index < data.Length && data[index] == 0xCD) index++;
            while (index < data.Length && data[index] == 0) index++;
            return index == data.Length;
        }

        private static bool IsBankZeroExtension(byte[] line)
        {
            uint marker = BitConverter.ToUInt32(line, 0x8C);
            switch (line[0x35])
            {
                case 2: return marker == 0x44465341 || marker == 0x31444653;
                case 9: return marker == 0x314D4143;
                case 13: return marker == 0x31535445 || marker == 0x314B4F4C || marker == 0x324B4F4C;
                case 15: return (marker & 0xFFFFFF) == 0x4D4E41 && line[0x8F] >= '1' && line[0x8F] <= '6';
                default: return false;
            }
        }

        internal static IEnumerable<(byte Bank, string Type, string Path)> Discover(string game, string room, string nativeEsl)
        {
            string side = Path.Combine(game, "BIO4", "SideLoad");
            string roomDir = Path.Combine(side, "Room", room);
            foreach (string type in FileTypes)
            {
                string directory = type == "ESL" ? Path.Combine(side, "ESL") : roomDir;
                var found = new SortedDictionary<byte, string>();
                if (Directory.Exists(directory))
                    foreach (string file in Directory.EnumerateFiles(directory).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!Path.GetExtension(file).Equals("." + type, StringComparison.OrdinalIgnoreCase)) continue;
                        string name = Path.GetFileNameWithoutExtension(file);
                        string key = type == "ESL" && name.StartsWith(room + "_", StringComparison.OrdinalIgnoreCase) && name.Length == room.Length + 3
                            ? name.Substring(room.Length + 1) : type != "ESL" && name.Length == 4 && name.StartsWith("00", StringComparison.Ordinal)
                            ? name.Substring(2) : null;
                        if (key != null && byte.TryParse(key, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte bank))
                            found[bank] = file;
                    }

                if (!found.ContainsKey(0))
                {
                    string fallback = null;
                    if (type == "ESL") fallback = nativeEsl;
                    else
                    {
                        string global = Path.Combine(side, "Room", "Global", "0000." + type);
                        fallback = File.Exists(global) ? global : Utils.ResolveRoomFilePath(game, LoadRoomDllVersion.WithoutAnyDLL, room, type);
                    }
                    if (!string.IsNullOrEmpty(fallback) && File.Exists(fallback)) found.Add(0, fallback);
                }

                foreach (var pair in found) yield return (pair.Key, type, pair.Value);
            }
        }
    }
}
