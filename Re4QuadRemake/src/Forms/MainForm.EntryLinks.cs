using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor
{
    internal sealed class LinkedEntryRow : TreeNode, NsMultiselectTreeView.IAltNode
    {
        public Object3D Target { get; }
        public string Role { get; }
        public bool LockPart { get; }
        public string AltText => LockPart ? Role : Lang.T(Role) + "  " + Target.AltText;
        public Color AltForeColor => Target.AltForeColor;

        public LinkedEntryRow(Object3D target, string role, bool lockPart = false)
        {
            Target = target;
            Role = role;
            LockPart = lockPart;
            Text = AltText;
        }
    }

    public partial class MainForm
    {
        private bool linkedEntriesDirty = true;
        private TreeNode[] watchedLinkRoots;
        private int[] watchedLinkCounts;
        private TreeNode[] watchedLinkEnds;

        private void InitLinkedEntries()
        {
            watchedLinkRoots = new TreeNode[]
            {
                DataBase.NodeAEV, DataBase.NodeITA, DataBase.NodeESL, DataBase.NodeETS,
                DataBase.NodeCAM, DataBase.NodeCAM_Zone, DataBase.NodeEAR, DataBase.NodeEFF_Table2,
                DataBase.NodeEFF_Table7_Effect_0, DataBase.NodeEFF_Table8_Effect_1, DataBase.NodeEFF_EffectEntry
            };
            watchedLinkCounts = new int[watchedLinkRoots.Length];
            watchedLinkEnds = new TreeNode[watchedLinkRoots.Length];
            treeViewObjs.NodeMouseDoubleClick += (sender, e) =>
            {
                if (e.Node is LinkedEntryRow row && !row.LockPart) NavigateToLinkedEntry(row.Target);
            };
        }

        public void InvalidateLinkedEntries()
        {
            linkedEntriesDirty = true;
            glControl?.Invalidate();
        }

        private void NavigateToLinkedEntry(Object3D target)
        {
            RevealBankForNode(target);
            if (target?.TreeView != treeViewObjs) return;
            treeViewObjs.ToSelectSingleNode(target);
            target.EnsureVisible();
        }

        private TreeNode EffectEntryTreeRow(Object3D entry)
        {
            var file = DataBase.FileEFF;
            if (entry.Group != GroupType.EFF_EffectEntry || file == null ||
                !file.TryGetEffectGroup(entry, out var table, out ushort order)) return entry;

            var root = table == EffectEntryTableID.Table7 ? DataBase.NodeEFF_Table7_Effect_0 : DataBase.NodeEFF_Table8_Effect_1;
            ushort id = file._TableEffectGroups[table].Get_InternalID_From_GroupOrderID(order);
            TreeNode group = root.Nodes[id.ToString()];
            if (group == null) return entry;
            var linked = group.Nodes.OfType<LinkedEntryRow>().FirstOrDefault(row => ReferenceEquals(row.Target, entry));
            if (linked == null) return entry;
            group.Expand();
            return linked;
        }

        private void EditRoomEntryLinks(Object3D node)
        {
            if (node?.TreeView != treeViewObjs || (node.Group != GroupType.AEV && node.Group != GroupType.ITA)) return;
            bool aev = node.Group == GroupType.AEV;
            var file = aev ? DataBase.FileAEV : DataBase.FileITA;
            if (file == null || !file.Lines.TryGetValue(node.ObjLineRef, out var line)) return;
            if (aev && line.Length == 156)
            {
                if (line[0x35] == 4)
                {
                    AssignType04Enemies(node, line);
                    return;
                }
                bool isLock = BadLock.IsLock(line);
                if (isLock || (line[0x35] == 0x0D && MarkerIs(line, "ETS1")))
                {
                    var targets = Objects(DataBase.NodeETS)
                        .Select(target => (Id: DataBase.NodeETS.PropertyMethods.ReturnETS_ID(target.ObjLineRef), Caption: target.AltText))
                        .Where(target => target.Id <= 63).GroupBy(target => target.Id).Select(target => target.First()).ToList();
                    if (isLock && (line[0x5C] == 0 || line[0x5C] == 0x81))
                        targets.Insert(0, (ushort.MaxValue, Lang.T("FFFF - Find padlock door in zone")));
                    EditEventLinkWord(node, line, 0x5E, Lang.T("Edit AEV ETS target"), targets);
                    return;
                }
                if ((line[0x35] == 9 && MarkerIs(line, "CAM1")) || (line[0x35] == 0x0F && MarkerIs(line, "ANM6")))
                {
                    var targets = Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter.CamChoices.Playable().Where(camera => camera.Id < 0xFF).ToList();
                    targets.Insert(0, (ushort.MaxValue, Lang.T("FFFF - No camera")));
                    EditEventLinkWord(node, line, 0x60, Lang.T("Edit AEV camera target"), targets);
                    return;
                }
            }

            var methods = file.Methods;
            ushort id = node.ObjLineRef;
            var current = methods.GetRefInteractionType(id);
            if (current != RefInteractionType.Disable && current != RefInteractionType.Enemy && current != RefInteractionType.EtcModel)
            {
                ShowEditStatus(Lang.T("This entry uses a specialized reference. Edit it in Properties."));
                return;
            }

            var choices = new List<(RefInteractionType Type, byte Id, string Caption)>();
            foreach (var target in Objects(DataBase.NodeETS))
            {
                ushort targetId = DataBase.NodeETS.PropertyMethods.ReturnETS_ID(target.ObjLineRef);
                if (targetId < 255 && !choices.Any(choice => choice.Type == RefInteractionType.EtcModel && choice.Id == targetId))
                    choices.Add((RefInteractionType.EtcModel, (byte)targetId, $"ETS {targetId:X2}  {target.AltText}"));
            }
            string path = aev ? Globals.FilePathAEV : Globals.FilePathITA;
            if (NumberedRoomBank(path, false) == NumberedRoomBank(Globals.FilePathESL, true) &&
                SameKnownRoom(path, false, Globals.FilePathESL, true))
                foreach (var target in Objects(DataBase.NodeESL).Where(target => target.ObjLineRef < 255))
                    choices.Add((RefInteractionType.Enemy, (byte)target.ObjLineRef, $"ESL {target.ObjLineRef:X2}  {target.AltText}"));

            byte currentId = methods.ReturnRefInteractionIndex(id);
            int selected = choices.FindIndex(choice => choice.Type == current && choice.Id == currentId);
            using (var dialog = new RoomChoiceDialog(Lang.T("Edit parent link"),
                choices.Select(choice => choice.Caption).ToArray(), selected < 0 ? Array.Empty<int>() : new[] { selected },
                picks => picks.Length == 0 ? Lang.T("Check one target. Apply with no target to clear the parent link.")
                    : Lang.T("Set the parent link to {0}.", choices[picks[0]].Caption), allowEmpty: true, maximumChoices: 1))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var picks = dialog.Chosen;
                using (UndoManager.Track(new[] { node.Group }, Lang.T("Edit parent link")))
                {
                    var kind = picks.Length == 0 ? RefInteractionType.Disable : choices[picks[0]].Type;
                    byte target = picks.Length == 0 ? (byte)0 : choices[picks[0]].Id;
                    methods.SetRefInteractionType(id, (byte)RefInteractionType.Disable);
                    methods.SetRefInteractionIndex(id, target);
                    methods.SetRefInteractionType(id, (byte)kind);
                }
            }

            InvalidateLinkedEntries();
            UpdatePropertyGrid();
            ShowEditStatus(Lang.T("Updated parent link"));
        }

        private void EditEventLinkWord(Object3D node, byte[] line, int offset, string title, List<(ushort Id, string Caption)> targets)
        {
            if (targets.Count == 0)
            {
                ShowEditStatus(Lang.T("Open the corresponding room file to choose a target."));
                return;
            }

            int selected = targets.FindIndex(target => target.Id == BitConverter.ToUInt16(line, offset));
            using (var dialog = new RoomChoiceDialog(title, targets.Select(target => target.Caption).ToArray(),
                selected < 0 ? Array.Empty<int>() : new[] { selected },
                choices => choices.Length == 0 ? Lang.T("Check one target.") :
                    Lang.T("Set the target to {0:X4} in the AEV record.", targets[choices[0]].Id), maximumChoices: 1))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                using (UndoManager.Track(new[] { GroupType.AEV }, title))
                    BitConverter.GetBytes(targets[dialog.Chosen[0]].Id).CopyTo(line, offset);
            }
            InvalidateLinkedEntries();
            UpdatePropertyGrid();
            ShowEditStatus(title);
        }

        private void AssignType04Enemies(Object3D node, byte[] trigger)
        {
            bool marked = trigger[0x5C] == 0x45 && trigger[0x5D] == 0x53;
            bool legacy = trigger[0x5C] == 0 && trigger[0x5D] == 0;
            if ((!marked && !legacy) || trigger[0x5F] != 0 || DataBase.FileESL == null ||
                NumberedRoomBank(Globals.FilePathAEV, false) != NumberedRoomBank(Globals.FilePathESL, true) ||
                !SameKnownRoom(Globals.FilePathAEV, false, Globals.FilePathESL, true))
            {
                ShowEditStatus(Lang.T("Open the matching ESL bank and use a supported Type 04 HH/HK before assigning enemies."));
                return;
            }

            int offset = marked ? 0x0A : 0x1B;
            byte number = trigger[0x5E];
            var file = DataBase.FileESL;
            int? room = DataBase.SelectedRoom?.GetRoomInfo.RoomId;
            var enemies = Objects(DataBase.NodeESL).Where(enemy => file.Lines.TryGetValue(enemy.ObjLineRef, out var line) &&
                line.Length == 32 && (Utils.IsDelayedEslSpawn(line[0]) || line[0] == 1 || line[0] == 0x41) &&
                (!room.HasValue || file.Methods.ReturnRoomID(enemy.ObjLineRef) == room)).ToArray();
            if (enemies.Length == 0)
            {
                ShowEditStatus(Lang.T("The matching ESL bank has no eligible enemies."));
                return;
            }

            byte Flags(byte previous) => (byte)((previous & 0x40) | (marked ? 0x20 : 0));
            string[] labels = enemies.Select(enemy =>
            {
                var old = file.Lines[enemy.ObjLineRef];
                return $"BE {old[0]:X2} → {Flags(old[0]):X2}, {offset:X2} {old[offset]:X2} → {number:X2}   {enemy.AltText}";
            }).ToArray();
            using (var dialog = new RoomChoiceDialog(Lang.T("Assign Type 04 enemies"), labels,
                Enumerable.Range(0, enemies.Length).Where(i => MatchesEnemyTrigger(trigger, file.Lines[enemies[i].ObjLineRef])),
                picks => Lang.T("Assign {0} checked enemies to group {1:X2} at ESL byte {2:X2}. The rows above preview each BE and group byte change.", picks.Length, number, offset)))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                using (UndoManager.Track(new[] { GroupType.ESL }, Lang.T("Assign Type 04 enemy group")))
                {
                    foreach (int i in dialog.Chosen)
                    {
                        byte[] line = file.Lines[enemies[i].ObjLineRef];
                        line[0] = Flags(line[0]);
                        line[offset] = number;
                    }
                }
                ShowEditStatus(Lang.T("Assigned {0} enemies to Type 04 group {1:X2}", dialog.Chosen.Length, number));
            }
            InvalidateLinkedEntries();
            treeViewObjs.Invalidate();
        }

        private static IEnumerable<Object3D> Objects(TreeNode root) => root.Nodes.OfType<Object3D>();

        internal static int NumberedRoomBank(string path, bool enemy)
        {
            var bound = RoomBank.Bound;
            if (bound != null && !string.IsNullOrEmpty(path) &&
                (enemy ? path == Globals.FilePathESL : path == Globals.FilePathAEV || path == Globals.FilePathITA))
                return bound.Number;
            string name = Path.GetFileNameWithoutExtension(Re4LfsConverter.PlainPath(path));
            if (string.IsNullOrEmpty(name)) return 0;
            if (enemy)
            {
                if (name.Length != 7 || (name[0] != 'r' && name[0] != 'R') || name[4] != '_') return 0;
                name = name.Substring(5);
            }
            else if (name.Length != 4) return 0;
            return byte.TryParse(name, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte bank) ? bank : 0;
        }

        private static string RoomPathKey(string path, bool enemy)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var bound = RoomBank.Bound;
            if (bound != null && (enemy ? path == Globals.FilePathESL : path == Globals.FilePathAEV || path == Globals.FilePathITA))
                return bound.Room;
            string name = Path.GetFileNameWithoutExtension(Re4LfsConverter.PlainPath(path));
            if (enemy && name.Length >= 4 && IsRoomKey(name.Substring(0, 4))) return name.Substring(0, 4);
            var folder = Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(folder))
            {
                string key = Path.GetFileName(folder);
                if (IsRoomKey(key)) return key;
                folder = Path.GetDirectoryName(folder);
            }
            return null;
        }

        private static bool IsRoomKey(string name) => name.Length == 4 && (name[0] == 'r' || name[0] == 'R') &&
            int.TryParse(name.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);

        private static bool SameKnownRoom(string first, bool firstEnemy, string second, bool secondEnemy)
        {
            string a = RoomPathKey(first, firstEnemy);
            string b = RoomPathKey(second, secondEnemy);
            return a == null || b == null || string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The event waits for an enemy of another room, so its number is not one of the enemies here.</summary>
        internal static bool RemoteEnemy(byte[] line, int? room)
        {
            int linked = FileSpecialGroup.LinkedRoom(line);
            return linked != 0 && linked != room;
        }

        internal static bool MatchesEnemyTrigger(byte[] trigger, byte[] enemy)
        {
            if (trigger.Length != 156 || enemy.Length != 32 || trigger[0x35] != 4 || trigger[0x5F] != 0) return false;
            if (trigger[0x5C] == 0x45 && trigger[0x5D] == 0x53)
                return (enemy[0] == 0x20 || enemy[0] == 0x60) && enemy[0x0A] == trigger[0x5E];
            return trigger[0x5C] == 0 && trigger[0x5D] == 0 &&
                (enemy[0] == 0x00 || enemy[0] == 0x40) && enemy[0x1B] == trigger[0x5E];
        }

        private void RefreshLinkedEntries()
        {
            if (watchedLinkRoots == null) return;
            if (!ReferenceEquals(watchedLinkRoots[0], DataBase.NodeAEV))
            {
                watchedLinkRoots[0] = DataBase.NodeAEV;
                watchedLinkRoots[1] = DataBase.NodeITA;
                watchedLinkRoots[2] = DataBase.NodeESL;
                linkedEntriesDirty = true;
            }
            for (int i = 0; i < watchedLinkRoots.Length; i++)
            {
                int count = watchedLinkRoots[i].Nodes.Count;
                TreeNode end = watchedLinkRoots[i].LastNode;
                if (watchedLinkCounts[i] != count || !ReferenceEquals(watchedLinkEnds[i], end))
                    linkedEntriesDirty = true;
                watchedLinkCounts[i] = count;
                watchedLinkEnds[i] = end;
            }
            if (!linkedEntriesDirty) return;
            linkedEntriesDirty = false;

            var links = new Dictionary<Object3D, List<(Object3D Target, string Role, bool Lock)>>();
            void Add(Object3D from, Object3D to, string role, bool lockPart = false)
            {
                if (from == null || to == null) return;
                if (!links.TryGetValue(from, out var rows))
                    links.Add(from, rows = new List<(Object3D, string, bool)>());
                if (!rows.Any(row => row.Target == to && row.Role == role && row.Lock == lockPart))
                    rows.Add((to, role, lockPart));
            }
            void Connect(Object3D from, Object3D to, string role, string reverse)
            {
                Add(from, to, role);
                Add(to, from, reverse);
            }

            var enemies = Objects(DataBase.NodeESL).ToDictionary(node => node.ObjLineRef);
            var events = Objects(DataBase.NodeAEV).ToArray();
            var items = Objects(DataBase.NodeITA).ToArray();
            var itemIndices = items.ToLookup(node => DataBase.FileITA.Methods.ReturnSpecialIndex(node.ObjLineRef));
            var eventIndices = events.ToLookup(node => DataBase.FileAEV.Methods.ReturnSpecialIndex(node.ObjLineRef));
            var zonesByCameraId = Objects(DataBase.NodeCAM_Zone).Select(zone => (Zone: zone, Camera: CameraOf(zone)))
                .Where(item => item.Camera != null).ToLookup(item => (ushort)item.Camera.CamId, item => item.Zone);
            var ets = Objects(DataBase.NodeETS).ToDictionary(node => node.ObjLineRef);
            int aevBank = NumberedRoomBank(Globals.FilePathAEV, false);
            int itaBank = NumberedRoomBank(Globals.FilePathITA, false);
            int eslBank = NumberedRoomBank(Globals.FilePathESL, true);
            bool eventEnemies = aevBank == eslBank && SameKnownRoom(Globals.FilePathAEV, false, Globals.FilePathESL, true);
            bool itemEnemies = itaBank == eslBank && SameKnownRoom(Globals.FilePathITA, false, Globals.FilePathESL, true);
            bool sameEventItemBank = aevBank == itaBank && SameKnownRoom(Globals.FilePathAEV, false, Globals.FilePathITA, false);
            int? roomId = DataBase.SelectedRoom?.GetRoomInfo.RoomId;

            void AttachEts(Object3D from, ushort id, string reverse)
            {
                if (id == ushort.MaxValue || DataBase.FileETS == null ||
                    !DataBase.FileETS.ETS_ID_List.TryGetValue(id, out var targets)) return;
                foreach (ushort target in targets)
                    if (ets.TryGetValue(target, out var row)) Connect(from, row, "ETS", reverse);
            }

            void AttachCamera(Object3D from, ushort id)
            {
                Object3D zone = zonesByCameraId[id].FirstOrDefault();
                if (zone != null) Connect(from, zone, "CAM", "AEV");
            }

            void ConnectInteraction(Object3D node, bool item)
            {
                var methods = item ? DataBase.FileITA.Methods : DataBase.FileAEV.Methods;
                ushort id = methods.ReturnRefInteractionIndex(node.ObjLineRef);
                string from = item ? "ITA" : "AEV";
                var kind = methods.GetRefInteractionType(node.ObjLineRef);
                if (kind == RefInteractionType.EtcModel) AttachEts(node, id, from);
                else if (kind == RefInteractionType.Enemy && !(!item && RemoteEnemy(DataBase.FileAEV.Lines[node.ObjLineRef], roomId)) && (item ? itemEnemies : eventEnemies) &&
                    enemies.TryGetValue(id, out var enemy)) Connect(node, enemy, "ESL", from);
            }

            var pickupEvents = events.Where(node => DataBase.FileAEV.Lines.TryGetValue(node.ObjLineRef, out var line) &&
                    line.Length == 156 && line[0x99] == 0xEE)
                .ToLookup(node => DataBase.FileAEV.Lines[node.ObjLineRef][0x98]);
            var enemyItems = items.Where(node => DataBase.FileITA.Lines.TryGetValue(node.ObjLineRef, out var line) &&
                    line.Length == 156 && line[0x46] == 3 && DataBase.FileITA.Methods.ReturnItemNumber(node.ObjLineRef) == 0x1000)
                .ToLookup(node => DataBase.FileITA.Lines[node.ObjLineRef][0x47]);
            var spawnEvents = events.Where(node => DataBase.FileAEV.Lines.TryGetValue(node.ObjLineRef, out var line) &&
                    line.Length == 156 && line[0x99] == 0xEA)
                .ToLookup(node => DataBase.FileAEV.Lines[node.ObjLineRef][0x98]);
            foreach (var item in items)
            {
                ConnectInteraction(item, true);
                if (DataBase.FileITA.Lines.TryGetValue(item.ObjLineRef, out var own) && own.Length == 156 && DataBase.FileITA.Methods.GetSpecialType(item.ObjLineRef) == SpecialType.T03_Items)
                {
                    // killed one after the other: an entry that waits for an enemy of the ITA with an ID of its own (Ref Interaction 03)
                    if (own[0x46] == 1)
                        foreach (var enemy in enemyItems[own[0x47]]) if (enemy != item) Connect(item, enemy, "ITA enemy condition", "ITA death condition");
                    // what the enemy drops: the high byte of its Item Aura is the Special Index of a hidden item
                    int drop = DataBase.FileITA.Methods.ReturnItemAuraType(item.ObjLineRef) >> 8;
                    if (drop != 0 && DataBase.FileITA.Methods.ReturnItemNumber(item.ObjLineRef) == 0x1000)
                        foreach (var target in itemIndices[(byte)drop])
                            if (target != item && DataBase.FileITA.Methods.ReturnUnknown_KG(target.ObjLineRef) == 2) Connect(item, target, "ITA item it drops", "ITA enemy that drops it");
                }
                if (!sameEventItemBank || !DataBase.FileITA.Lines.TryGetValue(item.ObjLineRef, out var line) || line.Length != 156) continue;
                if (line[0x59] == 0xEE && itaBank == 0)
                    foreach (var target in pickupEvents[line[0x58]]) Connect(item, target, "AEV pickup", "ITA pickup");
                if (line[0x59] == 0xEA)
                    foreach (var target in spawnEvents[line[0x58]]) Connect(item, target, "AEV spawner", "ITA spawn");
            }

            foreach (var node in events)
            {
                ConnectInteraction(node, false);
                if (!DataBase.FileAEV.Lines.TryGetValue(node.ObjLineRef, out var line) || line.Length != 156) continue;
                if (sameEventItemBank && line[0x46] == 1 && !RemoteEnemy(line, roomId))
                    foreach (var enemy in enemyItems[line[0x47]]) Connect(node, enemy, "ITA enemy condition", "AEV death condition");

                if (line[0x35] == 4 && eventEnemies && DataBase.FileESL != null)
                {
                    foreach (var enemy in enemies.Values)
                        if ((!roomId.HasValue || DataBase.FileESL.Methods.ReturnRoomID(enemy.ObjLineRef) == roomId) &&
                            MatchesEnemyTrigger(line, DataBase.FileESL.Lines[enemy.ObjLineRef]))
                            Connect(node, enemy, "ESL spawn", "AEV group trigger");
                }

                string marker = System.Text.Encoding.ASCII.GetString(line, 0x8C, 4);
                if (BadLock.IsLock(line))
                {
                    Add(node, node, Lang.T(line[0x5C] == 0 || line[0x5C] == 0x81 ? "Padlock" : "Chains"), true);
                    ushort door = BitConverter.ToUInt16(line, 0x5E);
                    if (door != ushort.MaxValue) AttachEts(node, door, "AEV lock");
                    else if (BadLock.TryDoor(node.ObjLineRef, line, out ushort matchedDoor) && ets.TryGetValue(matchedDoor, out var target))
                        Connect(node, target, "ETS door in zone", "AEV lock");
                }
                else if (line[0x35] == 0x0D && marker == "ETS1")
                {
                    AttachEts(node, BitConverter.ToUInt16(line, 0x5E), "AEV ETS control");
                }

                if ((line[0x35] == 9 && marker == "CAM1") || (line[0x35] == 0x0F && marker == "ANM6"))
                    AttachCamera(node, BitConverter.ToUInt16(line, 0x60));
                if (line[0x35] == 0x05 && line[0x60] != 0 && line[0x60] != 0xFF)
                    AttachCamera(node, (ushort)(line[0x60] - 1));
                if (line[0x35] == 0x07)
                {
                    AttachCamera(node, BitConverter.ToUInt16(line, 0x66));
                    AttachCamera(node, BitConverter.ToUInt16(line, 0x68));
                }
                if (line[0x35] == 0x0F && marker == "ANM6" && sameEventItemBank)
                {
                    ushort id = BitConverter.ToUInt16(line, 0x64);
                    if (id <= byte.MaxValue)
                        foreach (var target in itemIndices[(byte)id]) Connect(node, target, "ITA reveal/hide", "AEV animation");
                }
                if (marker == "CAM1" || marker == "ANM6")
                {
                    uint master = BitConverter.ToUInt32(line, 0x7C);
                    if (master > 0 && master <= byte.MaxValue)
                        foreach (var target in eventIndices[(byte)master])
                            if (target != node) Connect(node, target, "AEV completion master", "AEV follower");
                }
            }

            var eff = DataBase.FileEFF;
            if (eff != null)
            {
                var effectEntries = Objects(DataBase.NodeEFF_EffectEntry)
                    .Where(node => eff._TableEffectEntry.EffectEntry.ContainsKey(node.ObjLineRef))
                    .OrderBy(node => eff._TableEffectEntry.EffectEntry[node.ObjLineRef].EntryOrderID)
                    .ToLookup(node =>
                    {
                        var entry = eff._TableEffectEntry.EffectEntry[node.ObjLineRef];
                        return (entry.TableID, entry.GroupOrderID);
                    });
                var earAreas = Objects(DataBase.NodeEAR).ToLookup(node => (ushort)DataBase.FileEAR.Lines[node.ObjLineRef][2]);
                var earRows = Objects(DataBase.NodeEFF_Table2).ToDictionary(node => node.ObjLineRef);
                foreach (var group in Objects(DataBase.NodeEFF_Table7_Effect_0).Concat(Objects(DataBase.NodeEFF_Table8_Effect_1)))
                {
                    if (!eff.TryGetEffectGroup(group, out var table, out ushort order)) continue;
                    foreach (var entry in effectEntries[(table, order)]) Add(group, entry, "EFF");
                    if (table != EffectEntryTableID.Table8 || !(eff._Table2.FindEarRow(order) is ushort id)) continue;
                    if (earRows.TryGetValue(id, out var row)) Connect(group, row, "Table 2 EAR", "Effect group");
                    foreach (var area in earAreas[eff._Table2.Methods2.ReturnEarLinkID(id)]) Connect(group, area, "EAR area", "EFF group");
                }
            }

            bool expanded = Globals.BackupConfigs?.AutoExpandLinkedEntries == true;
            TreeNode topRow = treeViewObjs.TopNode;
            TreeNode topParent = topRow?.Parent;
            treeViewObjs.BeginUpdate();
            try
            {
                foreach (var owner in watchedLinkRoots.SelectMany(Objects))
                {
                    links.TryGetValue(owner, out var children);
                    var current = owner.Nodes.OfType<LinkedEntryRow>().ToArray();
                    if (current.Length == 0 && children == null) continue;
                    bool wasExpanded = owner.IsExpanded;
                    UpdateLinkedRows(owner, current, children);
                    if ((wasExpanded || expanded) && children != null && !owner.IsExpanded) owner.Expand();
                }

                if (treeViewObjs.SelectedNodes.Values.OfType<LinkedEntryRow>().Any(row => row.TreeView == null))
                {
                    var survivingSelection = new Dictionary<int, TreeNode>();
                    foreach (var selected in treeViewObjs.SelectedNodes.Values)
                    {
                        TreeNode row = selected is LinkedEntryRow link && link.TreeView == null ? link.Target : selected;
                        if (row.TreeView == treeViewObjs) survivingSelection[row.GetHashCode()] = row;
                    }
                    treeViewObjs.SelectedNodes = survivingSelection;
                }

                TreeNode scrollRow = topRow?.TreeView == treeViewObjs ? topRow : topParent;
                if (scrollRow?.TreeView == treeViewObjs && treeViewObjs.TopNode != scrollRow)
                    treeViewObjs.TopNode = scrollRow;
            }
            finally { treeViewObjs.EndUpdate(); }
        }

        private static void UpdateLinkedRows(Object3D owner, LinkedEntryRow[] current,
            List<(Object3D Target, string Role, bool Lock)> children)
        {
            if (children == null)
            {
                foreach (var row in current) row.Remove();
                return;
            }

            var rowsByLink = current.ToDictionary(row => (row.Target.HashCodeID, row.Role, row.LockPart));
            var desired = new List<LinkedEntryRow>(children.Count);
            foreach (var child in children)
            {
                var key = (child.Target.HashCodeID, child.Role, child.Lock);
                if (rowsByLink.TryGetValue(key, out var row) && ReferenceEquals(row.Target, child.Target))
                {
                    rowsByLink.Remove(key);
                    desired.Add(row);
                }
                else desired.Add(new LinkedEntryRow(child.Target, child.Role, child.Lock));
            }

            foreach (var row in rowsByLink.Values) row.Remove();
            int first = owner.Nodes.Count - current.Length + rowsByLink.Count;
            for (int i = 0; i < desired.Count; i++)
            {
                var row = desired[i];
                int index = first + i;
                if (row.Parent == owner && row.Index == index) continue;
                if (row.Parent != null) row.Remove();
                owner.Nodes.Insert(index, row);
            }
        }
    }
}
