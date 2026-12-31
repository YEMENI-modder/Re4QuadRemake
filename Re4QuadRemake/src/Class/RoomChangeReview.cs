using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.CustomDelegates;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    internal static class RoomChangeReview
    {
        internal sealed class Change
        {
            public string Action { get; set; }
            public string Entry { get; set; }
            public Object3D Node { get; set; }
        }

        private sealed class Row
        {
            public string Caption;
            public byte[] Bytes;
            public string Placement;
        }

        private sealed class Baseline
        {
            public Dictionary<int, Row> Rows;
        }

        private static readonly ConditionalWeakTable<object, Baseline> baselines = new ConditionalWeakTable<object, Baseline>();

        private static IEnumerable<Object3D> Nodes(GroupType group) => UndoManager.FileTreeRoots()
            .Where(item => item.Group == group).SelectMany(item => item.Node.Nodes.OfType<Object3D>());

        private static Dictionary<int, Row> ReadRows(GroupType group)
        {
            var result = new Dictionary<int, Row>();
            foreach (var list in Nodes(group).GroupBy(node => node.Parent))
            {
                object methods = list.Key.GetType().GetProperty("PropertyMethods")?.GetValue(list.Key, null);
                var read = methods?.GetType().GetField("ReturnLine")?.GetValue(methods) as ReturnByteArray;

                foreach (var node in list)
                {
                    byte[] line = read?.Invoke(node.ObjLineRef);
                    string placement = null;
                    if (node.Group == GroupType.EFF_EffectEntry &&
                        DataBase.FileEFF._TableEffectEntry.EffectEntry.TryGetValue(node.ObjLineRef, out var entry))
                        placement = Lang.T("Table {0} / Group {1} / Entry {2}", (byte)entry.TableID, entry.GroupOrderID, entry.EntryOrderID);
                    string caption = node.AltText;
                    result[node.HashCodeID] = new Row
                    {
                        Caption = caption,
                        Bytes = line == null ? null : (byte[])line.Clone(),
                        Placement = placement
                    };
                }
            }
            return result;
        }

        public static void Begin(GroupType group, object file)
        {
            if (file == null || baselines.TryGetValue(file, out _)) return;
            try { baselines.Add(file, new Baseline { Rows = ReadRows(group) }); }
            catch (Exception ex) { Program.LogError(ex, "Capture room changes"); }
        }

        public static void Saved(GroupType group, object file)
        {
            if (file == null || !baselines.TryGetValue(file, out var baseline)) return;
            try { baseline.Rows = ReadRows(group); }
            catch (Exception ex) { Program.LogError(ex, "Refresh saved room baseline"); }
        }

        public static IEnumerable<Change> Changes(GroupType group, object file)
        {
            if (file == null || !baselines.TryGetValue(file, out var baseline)) return Enumerable.Empty<Change>();
            var current = ReadRows(group);
            var nodes = Nodes(group).ToDictionary(node => node.HashCodeID);
            var changes = new List<Change>();
            foreach (var pair in current)
            {
                var row = pair.Value;
                string action = null;
                if (!baseline.Rows.TryGetValue(pair.Key, out var old)) action = Lang.T("Added");
                else if (old.Placement != row.Placement || (old.Bytes != null && row.Bytes != null
                    ? !old.Bytes.SequenceEqual(row.Bytes) : !string.Equals(old.Caption, row.Caption, StringComparison.Ordinal))) action = Lang.T("Edited");

                if (action != null)
                {
                    string detail = row.Placement == null ? row.Caption : row.Placement + "  " + row.Caption;
                    if (old?.Placement != null && old.Placement != row.Placement) detail += "  (" + old.Placement + " → " + row.Placement + ")";
                    if (old?.Bytes != null && row.Bytes != null && old.Bytes.Length == row.Bytes.Length)
                    {
                        var offsets = Enumerable.Range(0, row.Bytes.Length).Where(i => old.Bytes[i] != row.Bytes[i]).ToArray();
                        if (offsets.Length != 0)
                            detail += "  " + string.Join(", ", offsets.Take(8).Select(i => $"{i:X2}: {old.Bytes[i]:X2} → {row.Bytes[i]:X2}"));
                        if (offsets.Length > 8) detail += Lang.T(" and {0} more bytes", offsets.Length - 8);
                    }
                    changes.Add(new Change { Action = action, Entry = detail, Node = nodes[pair.Key] });
                }
            }
            foreach (var pair in baseline.Rows)
                if (!current.ContainsKey(pair.Key))
                    changes.Add(new Change { Action = Lang.T("Deleted"), Entry = pair.Value.Caption });
            return changes;
        }
    }
}
