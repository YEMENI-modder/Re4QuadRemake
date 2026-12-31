using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using NewAgeTheRender;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>One of the maps that are open at once. While it is not the active one, its files, tree entries and undo steps wait here.</summary>
    internal sealed class OpenMap
    {
        public string Name = "";

        internal readonly Dictionary<FieldInfo, object> Values = new Dictionary<FieldInfo, object>(); // files and paths
        internal readonly List<KeyValuePair<TreeNodeGroup, Dictionary<FieldInfo, object>>> Groups = new List<KeyValuePair<TreeNodeGroup, Dictionary<FieldInfo, object>>>();
        internal readonly Dictionary<TreeNodeGroup, TreeNode[]> Nodes = new Dictionary<TreeNodeGroup, TreeNode[]>();
        internal Dictionary<int, TreeNode> Hidden = new Dictionary<int, TreeNode>();
        internal TexturePack WaitingPack;
        internal object History;
        internal readonly HashSet<TreeNodeGroup> Expanded = new HashSet<TreeNodeGroup>();

        // kept here by the main window
        internal object Banks, Camera;
        internal string RecoveryPath, RecoveryRevision;

        /// <summary>The 3D model of the room (normal mode).</summary>
        public Room Room { get { return Active ? DataBase.SelectedRoom : Get("SelectedRoom") as Room; } }
        internal object StoredFile(string type) { return Get("File" + type); }

        public bool Active { get { return ReferenceEquals(this, OpenMaps.Active); } }
        public File_SMD_Group Smd { get { return Active ? DataBase.FileSMD : Get("FileSMD") as File_SMD_Group; } }
        public File_SMX_Group Smx { get { return Active ? DataBase.FileSMX : Get("FileSMX") as File_SMX_Group; } }
        public TexturePack Pack { get { return Active ? MapTextures.Pack : WaitingPack; } }

        internal string StoredPath(string field) => Get(field) as string;

        private object Get(string name) { return Values.Where(v => v.Key.Name == name).Select(v => v.Value).FirstOrDefault(); }
        public override string ToString() { return Name; }
    }

    /// <summary>
    /// The whole program works on the files in DataBase, so only one map is active; changing to another one exchanges all of them at once.
    /// The caller clears the selection before.
    /// </summary>
    internal static class OpenMaps
    {
        // every format: File... in DataBase, FilePath... in Globals
        private static readonly string[] AllFormats =
        {
            "ESL", "ETS", "ITA", "AEV", "DSE", "CAM", "FSE", "SAR", "EAR", "ESE", "EMI", "SHD", "SAT", "EAT", "SLD", "SMD", "OSD", "ANM", "MDT", "BLK", "AVL", "SMX", "RTP", "LIT", "EFF"
        };

        // the formats of Edit Map Mode
        internal static readonly string[] Formats = { "SMD", "SMX", "SAT", "EAT", "SLD", "RTP", "LIT", "EFF" };

        private static readonly List<OpenMap> maps = new List<OpenMap> { new OpenMap() };

        public static OpenMap Active { get; private set; } = maps[0];
        public static IList<OpenMap> All { get { return maps; } }
        public static IEnumerable<OpenMap> Others { get { return maps.Where(m => m != Active); } }

        private static IEnumerable<FieldInfo> StateFields()
        {
            yield return typeof(DataBase).GetField("SelectedRoom");
            yield return typeof(DataBase).GetField("Extras");
            foreach (string format in AllFormats)
            {
                yield return typeof(DataBase).GetField("File" + format);
                yield return typeof(Globals).GetField("FilePath" + (format == "EFF" ? "EFFBLOB" : format));
            }
        }

        private static IEnumerable<TreeNodeGroup> StateGroups()
        {
            // the nodes of a SideLoading bank are not in here: the main window goes back to the ordinary ones before a map changes
            return typeof(DataBase).GetFields(BindingFlags.Static | BindingFlags.Public).Where(f => typeof(TreeNodeGroup).IsAssignableFrom(f.FieldType) && f.Name != "NodeLeonSpawn")
                .Select(f => (TreeNodeGroup)f.GetValue(null)).Where(n => n != null);
        }

        /// <summary>The values that a group of the tree has from the file it shows (methods and so on), not those of the TreeNode itself.</summary>
        private static IEnumerable<FieldInfo> GroupFields(TreeNodeGroup group)
        {
            for (Type t = group.GetType(); t != typeof(TreeNode); t = t.BaseType)
                foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!field.IsInitOnly) yield return field;
        }

        private static void Park()
        {
            OpenMap map = Active;
            map.Values.Clear(); map.Groups.Clear(); map.Nodes.Clear(); map.Expanded.Clear();
            foreach (FieldInfo field in StateFields()) map.Values.Add(field, field.GetValue(null));
            foreach (TreeNodeGroup group in StateGroups())
            {
                map.Groups.Add(new KeyValuePair<TreeNodeGroup, Dictionary<FieldInfo, object>>(group, GroupFields(group).ToDictionary(f => f, f => f.GetValue(group))));
                map.Nodes.Add(group, group.Nodes.Cast<TreeNode>().ToArray());
                if (group.IsExpanded) map.Expanded.Add(group);
            }
            map.Hidden = new Dictionary<int, TreeNode>(DataBase.HiddenNodes); // by number, so the same key means another object in another map
            map.WaitingPack = MapTextures.Pack;
            map.History = UndoManager.TakeHistory();
        }

        /// <summary>Makes this map the one that is seen and edited.</summary>
        public static void Activate(OpenMap map)
        {
            if (map == Active) return;
            Park();
            Unpark(map);
        }

        private static void Unpark(OpenMap map)
        {
            // the rows first: Windows may draw one while the files change below it
            foreach (var group in map.Groups) group.Key.Nodes.Clear();
            foreach (var value in map.Values) value.Key.SetValue(null, value.Value);
            foreach (var group in map.Groups)
            {
                foreach (var value in group.Value) value.Key.SetValue(group.Key, value.Value);
                group.Key.Nodes.AddRange(map.Nodes[group.Key]);
                if (map.Expanded.Contains(group.Key)) group.Key.Expand();
            }
            DataBase.HiddenNodes.Clear();
            foreach (var hidden in map.Hidden) DataBase.HiddenNodes.Add(hidden.Key, hidden.Value);
            Active = map;
            MapTextures.SetPack(map.WaitingPack);
            UndoManager.SetHistory(map.History);
            map.Values.Clear(); map.Groups.Clear(); map.Nodes.Clear();
            map.WaitingPack = null; map.History = null;
            Redraw();
        }

        /// <summary>What the 3D view keeps for each file number.</summary>
        private static void Redraw()
        {
            CollisionRender.Forget();
            SldPreview.Unload();
            if (DataBase.FileSLD != null) SldPreview.LoadModelNextTo(Globals.FilePathSLD);
        }

        /// <summary>A new empty map, which becomes the active one.</summary>
        public static OpenMap Add()
        {
            Park();
            // first out of the way, the methods below would empty the lists of the map that waits
            // The rows go before the files: removing one makes Windows draw the next ones, and their texts read the files (DataBase.Extras)
            foreach (TreeNodeGroup group in StateGroups()) group.Nodes.Clear();
            foreach (FieldInfo field in StateFields()) field.SetValue(null, null);
            Utils.StartExtraGroup();
            FileManager.ClearSMD(); FileManager.ClearSMX(); FileManager.ClearSAT(); FileManager.ClearEAT();
            FileManager.ClearSLD(); FileManager.ClearRTP(); FileManager.ClearLIT(); FileManager.ClearEFF();
            FileManager.ClearESL(); FileManager.ClearETS(); FileManager.ClearITA(); FileManager.ClearAEV(); FileManager.ClearDSE();
            FileManager.ClearCAM(); FileManager.ClearFSE(); FileManager.ClearSAR(); FileManager.ClearEAR(); FileManager.ClearESE();
            FileManager.ClearEMI(); FileManager.ClearSHD(); FileManager.ClearOSD(); FileManager.ClearANM(); FileManager.ClearBLK(); FileManager.ClearAVL();
            DataBase.HiddenNodes.Clear();
            var map = new OpenMap();
            maps.Add(map);
            Active = map;
            MapTextures.SetPack(null);
            CollisionRender.Forget();
            return map;
        }

        /// <summary>Closes the active map (its files must be cleared already) and goes to "next", or to the last one.</summary>
        public static void CloseActive(OpenMap next = null)
        {
            UndoManager.Clear();
            OpenMap gone = Active;
            if (maps.Count == 1)
            {
                maps[0] = Active = new OpenMap();
                MapTextures.SetPack(null);
                return;
            }
            maps.Remove(gone);
            Unpark(next ?? maps[maps.Count - 1]);
        }

        /// <summary>A waiting map still shows this room: its buffers must stay in the graphics memory.</summary>
        public static bool IsWaiting(Room room) { return room != null && Others.Any(m => ReferenceEquals(m.Room, room)); }

        #region packs

        /// <summary>The pack of a waiting map: two maps can use the same file and must not write it over each other.</summary>
        public static TexturePack WaitingPack(uint id) { return Others.Select(m => m.WaitingPack).FirstOrDefault(p => p != null && p.Id == id); }
        public static bool PackIsWaiting(TexturePack pack) { return Others.Any(m => ReferenceEquals(m.WaitingPack, pack)); }
        public static void ReplacePack(TexturePack old, TexturePack now) { foreach (OpenMap m in Others) if (ReferenceEquals(m.WaitingPack, old)) m.WaitingPack = now; }

        #endregion
    }
}
