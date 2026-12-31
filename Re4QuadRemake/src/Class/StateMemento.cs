using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Records the content of every mutable object reachable from a file object (byte arrays,
    /// dictionaries, lists and the fields of the project's own classes) WITHOUT cloning the
    /// objects themselves, so restoring writes the old content back into the same instances and
    /// delegates / tree nodes keep working. Used by UndoManager.
    /// </summary>
    internal sealed class StateMemento
    {
        public enum Kind { Array, Dictionary, List, Set, Fields, Nodes }

        public sealed class Record
        {
            public object Target;
            public object File;
            public Kind Kind;
            public object[] Values;   // Array/List/Set: items. Dictionary: key, value, ... Fields: field values
            public byte[] Bytes;      // byte[] targets (not boxed)
            public FieldInfo[] Fields;
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
            int IEqualityComparer<object>.GetHashCode(object o) { return RuntimeHelpers.GetHashCode(o); }
        }

        // big arrays that did not change (the models at the end of an SMD) are kept only once
        private static readonly ConditionalWeakTable<byte[], byte[]> lastBigCopy = new ConditionalWeakTable<byte[], byte[]>();

        private readonly Dictionary<object, Record> records = new Dictionary<object, Record>(new ReferenceComparer());
        private object capturingFile;
        private readonly HashSet<object> stopAt = new HashSet<object>(new ReferenceComparer());

        /// <param name="roots">file objects to record</param>
        /// <param name="nodeGroups">tree groups whose child order is recorded</param>
        /// <param name="otherFiles">file objects that must not be followed from the roots</param>
        public static StateMemento Capture(IEnumerable<object> roots, IEnumerable<TreeNode> nodeGroups, IEnumerable<object> otherFiles)
        {
            var memento = new StateMemento();
            foreach (object file in otherFiles) memento.stopAt.Add(file);
            foreach (object root in roots) memento.stopAt.Add(root);
            foreach (object root in roots)
            {
                memento.capturingFile = root;
                memento.stopAt.Remove(root);
                memento.Visit(root);
                memento.stopAt.Add(root);
            }
            foreach (TreeNode group in nodeGroups)
            {
                memento.records[group] = new Record { Target = group, Kind = Kind.Nodes, Values = group.Nodes.Cast<object>().ToArray() };
            }
            return memento;
        }

        private void Visit(object o)
        {
            if (o == null) return;
            Type type = o.GetType();
            if (type.IsPrimitive || type.IsEnum || o is string || o is Delegate) return;
            if (o is TreeNode || o is Component || o is IDisposable) return;
            if (stopAt.Contains(o)) return;

            if (type.IsValueType)
            {
                // structs are copied with their container; only follow the references inside them
                // (the EFF tables keep their lines in tuples)
                if (type.Assembly == typeof(StateMemento).Assembly || type.FullName.StartsWith("System.ValueTuple"))
                {
                    foreach (FieldInfo field in AllFields(type)) Visit(field.GetValue(o));
                }
                return;
            }
            if (records.ContainsKey(o)) return;

            var bytes = o as byte[];
            if (bytes != null)
            {
                records[o] = new Record { Target = o, File = capturingFile, Kind = Kind.Array, Bytes = Copy(bytes) };
                return;
            }

            var array = o as Array;
            if (array != null)
            {
                if (array.Rank != 1) return;
                var items = array.Cast<object>().ToArray();
                records[o] = new Record { Target = o, File = capturingFile, Kind = Kind.Array, Values = items };
                foreach (object item in items) Visit(item);
                return;
            }

            var dictionary = o as IDictionary;
            if (dictionary != null)
            {
                var pairs = new List<object>(dictionary.Count * 2);
                foreach (DictionaryEntry entry in dictionary) { pairs.Add(entry.Key); pairs.Add(entry.Value); }
                records[o] = new Record { Target = o, File = capturingFile, Kind = Kind.Dictionary, Values = pairs.ToArray() };
                foreach (object item in pairs) Visit(item);
                return;
            }

            var list = o as IList;
            if (list != null)
            {
                var items = list.Cast<object>().ToArray();
                records[o] = new Record { Target = o, File = capturingFile, Kind = Kind.List, Values = items };
                foreach (object item in items) Visit(item);
                return;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(HashSet<>))
            {
                var items = ((IEnumerable)o).Cast<object>().ToArray();
                records[o] = new Record { Target = o, File = capturingFile, Kind = Kind.Set, Values = items };
                return;
            }

            if (type.Assembly != typeof(StateMemento).Assembly) return;

            FieldInfo[] fields = AllFields(type);
            var values = new object[fields.Length];
            for (int i = 0; i < fields.Length; i++) values[i] = fields[i].GetValue(o);
            records[o] = new Record { Target = o, File = capturingFile, Kind = Kind.Fields, Values = values, Fields = fields };
            foreach (object value in values) Visit(value);
            // a readonly field cannot be set back, but what is inside it changes: "Lines { get; }" of SAT, SHD, SMD, OSD...
            foreach (FieldInfo field in AllFields(type, true)) Visit(field.GetValue(o));
        }

        private static readonly Dictionary<Type, FieldInfo[]>[] knownFields = { new Dictionary<Type, FieldInfo[]>(), new Dictionary<Type, FieldInfo[]>() };

        // asked once for every line of a file, so it is remembered
        private static FieldInfo[] AllFields(Type type, bool readOnlyOnes = false)
        {
            var known = knownFields[readOnlyOnes ? 1 : 0];
            FieldInfo[] fields;
            if (!known.TryGetValue(type, out fields)) known.Add(type, fields = FindFields(type, readOnlyOnes));
            return fields;
        }

        private static FieldInfo[] FindFields(Type type, bool readOnlyOnes)
        {
            var result = new List<FieldInfo>();
            for (Type t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
            {
                result.AddRange(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    // render caches compare "Revision" to know when to rebuild, so it never goes back
                    .Where(f => f.IsInitOnly == readOnlyOnes && f.Name != "Revision"));
            }
            return result.ToArray();
        }

        private static byte[] Copy(byte[] source)
        {
            if (source.Length < 65536) return (byte[])source.Clone();

            byte[] known;
            if (lastBigCopy.TryGetValue(source, out known) && SameBytes(known, source)) return known;
            var copy = (byte[])source.Clone();
            lastBigCopy.Remove(source);
            lastBigCopy.Add(source, copy);
            return copy;
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static bool Same(Record a, Record b)
        {
            if (a.Bytes != null) return SameBytes(a.Bytes, b.Bytes);
            if (a.Values.Length != b.Values.Length) return false;
            for (int i = 0; i < a.Values.Length; i++)
            {
                object x = a.Values[i], y = b.Values[i];
                if (ReferenceEquals(x, y)) continue;
                // boxed values and strings compare by content, objects by reference
                if (x == null || y == null || !(x is ValueType || x is string) || !x.Equals(y)) return false;
            }
            return true;
        }

        /// <summary>The records that differ between two captures of the same roots.</summary>
        public static void Diff(StateMemento before, StateMemento after, List<Record> oldRecords, List<Record> newRecords)
        {
            foreach (var pair in before.records)
            {
                Record now;
                if (after.records.TryGetValue(pair.Key, out now) && !Same(pair.Value, now))
                {
                    oldRecords.Add(pair.Value);
                    newRecords.Add(now);
                }
            }
        }

        public static void Restore(IEnumerable<Record> list)
        {
            foreach (Record r in list)
            {
                if (r.Bytes != null)
                {
                    Array.Copy(r.Bytes, (byte[])r.Target, r.Bytes.Length);
                }
                else if (r.Kind == Kind.Array)
                {
                    var array = (Array)r.Target;
                    for (int i = 0; i < r.Values.Length; i++) array.SetValue(r.Values[i], i);
                }
                else if (r.Kind == Kind.Dictionary)
                {
                    var dictionary = (IDictionary)r.Target;
                    dictionary.Clear();
                    for (int i = 0; i < r.Values.Length; i += 2) dictionary.Add(r.Values[i], r.Values[i + 1]);
                }
                else if (r.Kind == Kind.List)
                {
                    var target = (IList)r.Target;
                    target.Clear();
                    foreach (object item in r.Values) target.Add(item);
                }
                else if (r.Kind == Kind.Set)
                {
                    Type type = r.Target.GetType();
                    type.GetMethod("Clear").Invoke(r.Target, null);
                    MethodInfo add = type.GetMethod("Add");
                    foreach (object item in r.Values) add.Invoke(r.Target, new[] { item });
                }
                else if (r.Kind == Kind.Fields)
                {
                    for (int i = 0; i < r.Fields.Length; i++) r.Fields[i].SetValue(r.Target, r.Values[i]);
                }
                else // Nodes
                {
                    var group = (TreeNode)r.Target;
                    RestoreChildren(group, r.Values);
                }
            }
        }

        private static void RestoreChildren(TreeNode group, object[] snapshot)
        {
            // Object3D equality uses the line ID, which may have been reused by a different row.
            var wanted = new HashSet<object>(snapshot, new ReferenceComparer());
            bool expanded = group.IsExpanded;
            for (int i = group.Nodes.Count - 1; i >= 0; i--)
            {
                if (!wanted.Contains(group.Nodes[i])) group.Nodes.RemoveAt(i);
            }

            for (int i = 0; i < snapshot.Length; i++)
            {
                var node = (TreeNode)snapshot[i];
                if (i < group.Nodes.Count && ReferenceEquals(node, group.Nodes[i])) continue;
                bool childExpanded = node.IsExpanded;
                node.Remove();
                group.Nodes.Insert(i, node);
                if (childExpanded) node.Expand();
            }
            if (expanded && !group.IsExpanded && group.Nodes.Count > 0) group.Expand();
        }
    }
}
