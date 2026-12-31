using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Generic position/rotation/scale undo (Ctrl+Z) that works across every object type (ESL,
    /// ITA, AEV, EAR, SAR, EMI, ESE, DSE, FSE, LIT, EtcModel, EFFBLOB...) without needing per-type
    /// logic, because it operates purely through the same NodeMoveMethods contract that
    /// MoveObj.cs already uses to drag objects around (GetObjPostion_ToMove_General /
    /// GetObjRotarionAngles_ToMove / GetObjScale_ToMove and their Set counterparts).
    ///
    /// Usage: BeginTransaction() right before a drag/property-edit starts (mouse down, or before
    /// applying a PropertyGrid change), then CommitTransaction() right after it ends (mouse up,
    /// or after the PropertyGrid change is applied). If nothing actually changed, no undo entry
    /// is pushed. Undo() pops the most recent entry and restores every object's saved values.
    /// </summary>
    public static class UndoManager
    {
        private const int MaxUndoDepth = 100;

        private sealed class FileRevision
        {
            public int Current;
            public int Saved;
        }

        private static readonly ConditionalWeakTable<object, FileRevision> fileRevisions = new ConditionalWeakTable<object, FileRevision>();
        private static int nextRevision;

        public static string UndoAction => undoStack.Count == 0 ? null : undoStack.Peek().Name;
        public static string RedoAction => redoStack.Count == 0 ? null : redoStack.Peek().Name;

        public static bool IsUnsaved(GroupType group)
        {
            object file = FileOf(group);
            return file != null && fileRevisions.TryGetValue(file, out var revision) && revision.Current != revision.Saved;
        }

        public static void MarkSaved(GroupType group)
        {
            object file = FileOf(group);
            if (file != null && fileRevisions.TryGetValue(file, out var revision)) revision.Saved = revision.Current;
            RoomChangeReview.Saved(group, file);
        }

        internal static IEnumerable<GroupType> UnsavedGroups()
        {
            return ((GroupType[])Enum.GetValues(typeof(GroupType))).Where(IsUnsaved);
        }

        internal static int UnsavedRevision(object file)
        {
            return file != null && fileRevisions.TryGetValue(file, out var revision) && revision.Current != revision.Saved
                ? revision.Current : 0;
        }

        internal static int CurrentRevision(GroupType group)
        {
            object file = FileOf(group);
            return file != null && fileRevisions.TryGetValue(file, out var revision) ? revision.Current : 0;
        }

        internal static void MarkRecovered(GroupType group)
        {
            object file = FileOf(group);
            if (file != null) fileRevisions.GetValue(file, _ => new FileRevision()).Current = ++nextRevision;
        }

        public static IEnumerable<(GroupType Group, TreeNode Node)> FileTreeRoots()
        {
            foreach (GroupType group in (GroupType[])Enum.GetValues(typeof(GroupType)))
                foreach (TreeNode node in NodesOf(group))
                    if (node != null) yield return (group, node);
        }

        private static void RecordRevisions(UndoEntry entry, IEnumerable<object> files)
        {
            entry.Revisions = new List<(FileRevision, int, int)>();
            foreach (object file in files.Where(file => file != null).Distinct())
            {
                var revision = fileRevisions.GetValue(file, _ => new FileRevision());
                int old = revision.Current;
                revision.Current = ++nextRevision;
                entry.Revisions.Add((revision, old, revision.Current));
            }
        }

        private static void RestoreRevisions(UndoEntry entry, bool redo)
        {
            if (entry.Revisions == null) return;
            foreach (var value in entry.Revisions)
                value.File.Current = redo ? value.After : value.Before;
        }

        private class ObjectSnapshot
        {
            public MoveObj.ObjKey Key;
            public Object3D Node;
            public Vector3[] Position;
            public Vector3[] Rotation;
            public Vector3[] Scale;
        }

        private class UndoEntry
        {
            public List<ObjectSnapshot> Before;
            public Dictionary<string, object> Files;
            public string Name;
            public List<(FileRevision File, int Before, int After)> Revisions;
            // Set for a "Clear" entry: temp .re4qrp holding every loaded file as it was before
            // the Clear (restored through FilesRestoreHook). Before is null for such entries.
            public string FilesSnapshot;
            // Set for delete / duplicate / add / property edits (see Track).
            public StateChange State;
        }

        private sealed class StateChange
        {
            public List<StateMemento.Record> Old = new List<StateMemento.Record>();
            public List<StateMemento.Record> New = new List<StateMemento.Record>();
            public Dictionary<string, object> Files;   // file instances the change belongs to
            public HashSet<GroupType> Groups;
        }

        internal static Func<Func<bool>, bool> RestoreUiHook;
        internal static Func<IEnumerable<object>, bool> ActivateFilesHook;
        /// <summary>Called after it, with the affected groups; the flag says whether tree nodes changed.</summary>
        public static Action<ICollection<GroupType>, bool> AfterStateRestoreHook;

        private static bool tracking;

        private sealed class Tracker : IDisposable
        {
            private readonly HashSet<GroupType> groups;
            private readonly Dictionary<string, object> files;
            private readonly StateMemento before;
            private readonly string name;

            public Tracker(HashSet<GroupType> groups, string name)
            {
                this.groups = groups;
                this.name = name;
                files = CurrentFiles(groups);
                foreach (GroupType group in groups) RoomChangeReview.Begin(group, FileOf(group));
                before = Capture(groups, files);
                tracking = true;
            }

            public void Dispose()
            {
                tracking = false;
                var change = new StateChange { Files = files, Groups = groups };
                // a file replaced or closed during the operation cannot be restored this way
                if (!SameFiles(files)) return;
                StateMemento.Diff(before, Capture(groups, files), change.Old, change.New);
                if (change.Old.Count == 0) return;
                var entry = new UndoEntry { State = change, Name = name ?? Lang.T("Edit properties") };
                RecordRevisions(entry, change.Old.Select(record => record.File));
                undoStack.Push(entry);
                TrimUndoStack();
                redoStack.Clear();
            }
        }

        /// <summary>
        /// Wrap a change in "using (UndoManager.Track(groups))" to make it one Ctrl+Z step.
        /// Returns null (nothing tracked) when already inside another tracked change.
        /// </summary>
        public static IDisposable Track(IEnumerable<GroupType> groups, string name = null)
        {
            if (tracking) return null;
            var set = Normalize(groups);
            if (CurrentFiles(set).Count == 0) return null;
            try { return new Tracker(set, name); }
            catch (Exception) { return null; }   // never block the edit itself
        }

        /// <summary>The newest step, to find out whether a change made one.</summary>
        internal static object Latest { get { return undoStack.Count == 0 ? null : undoStack.Peek(); } }

        /// <summary>Tracks the files of the selected tree objects.</summary>
        public static IDisposable TrackSelected(string name = null)
        {
            if (DataBase.SelectedNodes == null) return null;
            var groups = DataBase.SelectedNodes.Values.OfType<Object3D>().Select(o => o.Group).Distinct().ToList();
            if (groups.Contains(GroupType.ITA) && !groups.Contains(GroupType.AEV)) groups.Add(GroupType.AEV); // AEV ID Linked can give the event its ID
            return Track(groups, name);
        }

        /// <summary>Tracks every loaded file (used by "Add New", where the type is chosen later).</summary>
        public static IDisposable TrackAll(string name = null)
        {
            return Track((GroupType[])Enum.GetValues(typeof(GroupType)), name);
        }

        // several tree groups can live in one file: map them to one key per file
        private static HashSet<GroupType> Normalize(IEnumerable<GroupType> groups)
        {
            var result = new HashSet<GroupType>();
            foreach (GroupType g in groups)
            {
                if (g == GroupType.EXTRAS) { result.Add(GroupType.ITA); result.Add(GroupType.AEV); }
                else if (g == GroupType.BLK_AREA || g == GroupType.BLK_VOLUME) result.Add(GroupType.BLK_CONNECT);
                else if (g == GroupType.LIT_GROUPS || g == GroupType.LIT_ENTRYS) result.Add(GroupType.LIT);
                else if (g == GroupType.CAM_ZONE) result.Add(GroupType.CAM);
                else if (g >= GroupType.EFF_Table0 && g <= GroupType.EFF_EffectEntry_ForAdd_Table8 || g == GroupType.EFF) result.Add(GroupType.EFF);
                else result.Add(g);
            }
            return result;
        }

        internal static object FileOf(GroupType group)
        {
            switch (group)
            {
                case GroupType.ESL: return DataBase.FileESL;
                case GroupType.ETS: return DataBase.FileETS;
                case GroupType.ITA: return DataBase.FileITA;
                case GroupType.AEV: return DataBase.FileAEV;
                case GroupType.DSE: return DataBase.FileDSE;
                case GroupType.FSE: return DataBase.FileFSE;
                case GroupType.SAR: return DataBase.FileSAR;
                case GroupType.EAR: return DataBase.FileEAR;
                case GroupType.EMI: return DataBase.FileEMI;
                case GroupType.ESE: return DataBase.FileESE;
                case GroupType.SHD: return DataBase.FileSHD;
                case GroupType.SLD: return DataBase.FileSLD;
                case GroupType.ANM: return DataBase.FileANM;
                case GroupType.MDT: return DataBase.FileMDT;
                case GroupType.SAT: return DataBase.FileSAT;
                case GroupType.EAT: return DataBase.FileEAT;
                case GroupType.SMD: return DataBase.FileSMD;
                case GroupType.OSD: return DataBase.FileOSD;
                case GroupType.BLK_CONNECT: return DataBase.FileBLK;
                case GroupType.AVL: return DataBase.FileAVL;
                case GroupType.SMX: return DataBase.FileSMX;
                case GroupType.RTP: return DataBase.FileRTP;
                case GroupType.CAM: return DataBase.FileCAM;
                case GroupType.LIT: return DataBase.FileLIT;
                case GroupType.EFF: return DataBase.FileEFF;
                default: return null;
            }
        }

        private static IEnumerable<TreeNode> NodesOf(GroupType group)
        {
            switch (group)
            {
                case GroupType.ESL: return new TreeNode[] { DataBase.NodeESL };
                case GroupType.ETS: return new TreeNode[] { DataBase.NodeETS };
                case GroupType.ITA: return new TreeNode[] { DataBase.NodeITA };
                case GroupType.AEV: return new TreeNode[] { DataBase.NodeAEV };
                case GroupType.DSE: return new TreeNode[] { DataBase.NodeDSE };
                case GroupType.FSE: return new TreeNode[] { DataBase.NodeFSE };
                case GroupType.SAR: return new TreeNode[] { DataBase.NodeSAR };
                case GroupType.EAR: return new TreeNode[] { DataBase.NodeEAR };
                case GroupType.EMI: return new TreeNode[] { DataBase.NodeEMI };
                case GroupType.ESE: return new TreeNode[] { DataBase.NodeESE };
                case GroupType.SHD: return new TreeNode[] { DataBase.NodeSHD };
                case GroupType.SLD: return new TreeNode[] { DataBase.NodeSLD };
                case GroupType.ANM: return new TreeNode[] { DataBase.NodeANM };
                case GroupType.MDT: return new TreeNode[] { DataBase.NodeMDT };
                case GroupType.SAT: return new TreeNode[] { DataBase.NodeSAT };
                case GroupType.EAT: return new TreeNode[] { DataBase.NodeEAT };
                case GroupType.SMD: return new TreeNode[] { DataBase.NodeSMD };
                case GroupType.OSD: return new TreeNode[] { DataBase.NodeOSD };
                case GroupType.BLK_CONNECT: return new TreeNode[] { DataBase.NodeBLKConnect, DataBase.NodeBLKArea, DataBase.NodeBLKVolume };
                case GroupType.AVL: return new TreeNode[] { DataBase.NodeAVL };
                case GroupType.SMX: return new TreeNode[] { DataBase.NodeSMX };
                case GroupType.RTP: return new TreeNode[] { DataBase.NodeRTP };
                case GroupType.CAM: return new TreeNode[] { DataBase.NodeCAM, DataBase.NodeCAM_Zone };
                case GroupType.LIT: return new TreeNode[] { DataBase.NodeLIT_Groups, DataBase.NodeLIT_Entrys };
                case GroupType.EFF:
                    return new TreeNode[] { DataBase.NodeEFF_Table0, DataBase.NodeEFF_Table1, DataBase.NodeEFF_Table2,
                        DataBase.NodeEFF_Table3, DataBase.NodeEFF_Table4, DataBase.NodeEFF_Table6, DataBase.NodeEFF_Table7_Effect_0,
                        DataBase.NodeEFF_Table8_Effect_1, DataBase.NodeEFF_EffectEntry, DataBase.NodeEFF_Table9 };
                default: return new TreeNode[0];
            }
        }

        private static Dictionary<string, object> CurrentFiles(IEnumerable<GroupType> groups)
        {
            var result = new Dictionary<string, object>();
            foreach (GroupType g in groups)
            {
                object file = FileOf(g);
                if (file == null) continue;
                result[g.ToString()] = file;
                // AEV/ITA edits also move entries in the "extras" list
                if ((g == GroupType.ITA || g == GroupType.AEV) && DataBase.Extras != null) result["EXTRAS"] = DataBase.Extras;
            }
            return result;
        }

        private static bool SameFiles(Dictionary<string, object> files)
        {
            return files.All(f => ReferenceEquals(f.Value,
                f.Key == "EXTRAS" ? (object)DataBase.Extras : FileOf((GroupType)Enum.Parse(typeof(GroupType), f.Key))));
        }

        private static bool RestoreFileContext(Dictionary<string, object> files) =>
            SameFiles(files) || (ActivateFilesHook?.Invoke(files.Values) == true && SameFiles(files));

        private static StateMemento Capture(ICollection<GroupType> groups, Dictionary<string, object> files)
        {
            var nodes = groups.SelectMany(NodesOf).ToList();
            if (files.ContainsKey("EXTRAS")) nodes.Add(DataBase.NodeEXTRAS);
            var others = ((GroupType[])Enum.GetValues(typeof(GroupType))).Select(FileOf).Where(f => f != null).ToList();
            if (DataBase.Extras != null) others.Add(DataBase.Extras);
            return StateMemento.Capture(files.Values, nodes.Where(n => n != null), others);
        }

        private static void ApplyState(StateChange change, List<StateMemento.Record> records)
        {
            bool nodesChanged = records.Any(r => r.Kind == StateMemento.Kind.Nodes);
            StateMemento.Restore(records);
            AfterStateRestoreHook?.Invoke(change.Groups, nodesChanged);
        }

        private static void TrimUndoStack()
        {
            if (undoStack.Count <= MaxUndoDepth) return;
            UndoEntry[] arr = undoStack.ToArray();   // newest first
            undoStack.Clear();
            for (int i = MaxUndoDepth - 1; i >= 0; i--) undoStack.Push(arr[i]);
        }

        /// <summary>Saves the currently loaded files to a temp snapshot and returns its path (set by MainForm).</summary>
        public static Func<string> FilesSnapshotHook;
        /// <summary>Replaces the currently loaded files with the given snapshot (set by MainForm).</summary>
        public static Action<string> FilesRestoreHook;

        /// <summary>
        /// Registers a "Clear" as an undoable step: snapshotPath holds the files as they were
        /// BEFORE the Clear. Ctrl+Z brings them back, Ctrl+Shift+Z clears again.
        /// </summary>
        public static void PushFilesSnapshot(string snapshotPath)
        {
            if (string.IsNullOrEmpty(snapshotPath)) return;
            undoStack.Push(new UndoEntry { FilesSnapshot = snapshotPath, Name = Lang.T("Clear files") });
            redoStack.Clear();
        }

        // Undo/Redo of a Clear entry: swap the current files with the stored snapshot, and
        // return the entry for the opposite stack (holding what was just replaced).
        private static UndoEntry SwapFilesSnapshot(UndoEntry entry)
        {
            string current = null;
            try { current = FilesSnapshotHook?.Invoke(); } catch (Exception) { }
            try { FilesRestoreHook?.Invoke(entry.FilesSnapshot); } catch (Exception) { }
            try { System.IO.File.Delete(entry.FilesSnapshot); } catch (Exception) { }
            return current == null ? null : new UndoEntry { FilesSnapshot = current, Name = entry.Name };
        }

        private static readonly Stack<UndoEntry> undoStack = new Stack<UndoEntry>();
        private static readonly Stack<UndoEntry> redoStack = new Stack<UndoEntry>();

        // snapshot currently being built by BeginTransaction, waiting for CommitTransaction/CancelTransaction
        private static List<ObjectSnapshot> pendingBefore;
        private static IDisposable pendingFiles;

        /// <summary>
        /// Call right before a change to the selected objects' position/rotation/scale begins
        /// (e.g. on mouse-down while dragging a gizmo, or right before applying a manual
        /// PropertyGrid edit that touches coordinates).
        /// </summary>
        /// <param name="wholeFiles">The change also writes something that is not position, rotation or size.</param>
        public static void BeginTransaction(bool wholeFiles = false)
        {
            EndPendingFiles();
            // a camera target is not part of the snapshot, so with a chosen camera box the whole files are compared
            pendingFiles = SubSelection.CamNode == null && !wholeFiles ? null : TrackSelected(Lang.T("Transform selection"));
            pendingBefore = pendingFiles == null ? CaptureSnapshot() : null;
            if (pendingBefore != null)
                foreach (GroupType group in Normalize(pendingBefore.Select(snapshot => snapshot.Key.Group)))
                    RoomChangeReview.Begin(group, FileOf(group));
        }

        private static void EndPendingFiles()
        {
            IDisposable files = pendingFiles;
            pendingFiles = null;
            files?.Dispose();
        }

        /// <summary>
        /// Call right after the change finishes (e.g. on mouse-up). Compares the "before" state
        /// captured by BeginTransaction() against the current ("after") state; if anything
        /// actually moved/rotated/scaled, pushes an undo entry. Safe to call even if
        /// BeginTransaction() was never called (does nothing in that case).
        /// </summary>
        public static void CommitTransaction()
        {
            EndPendingFiles();
            if (pendingBefore == null || pendingBefore.Count == 0)
            {
                pendingBefore = null;
                return;
            }

            bool changed = false;
            foreach (ObjectSnapshot snap in pendingBefore)
            {
                if (snap.Node == null) continue;

                Vector3[] curPos = SafeGetPosition(snap.Node);
                Vector3[] curRot = SafeGetRotation(snap.Node);
                Vector3[] curScale = SafeGetScale(snap.Node);

                if (!VectorArraysEqual(snap.Position, curPos) ||
                    !VectorArraysEqual(snap.Rotation, curRot) ||
                    !VectorArraysEqual(snap.Scale, curScale))
                {
                    changed = true;
                    break;
                }
            }

            if (changed)
            {
                var entry = new UndoEntry { Before = pendingBefore, Name = Lang.T("Transform selection"),
                    Files = CurrentFiles(Normalize(pendingBefore.Select(snapshot => snapshot.Key.Group))) };
                RecordRevisions(entry, Normalize(pendingBefore.Select(snapshot => snapshot.Key.Group)).Select(FileOf));
                undoStack.Push(entry);
                TrimUndoStack();

                // a fresh change invalidates whatever redo history existed before it,
                // same as Ctrl+Z/Ctrl+Shift+Z behaves in every standard editor
                redoStack.Clear();
            }

            pendingBefore = null;
        }

        /// <summary>
        /// Discards the pending transaction without pushing an undo entry (e.g. if the drag was
        /// cancelled, or nothing was actually selected).
        /// </summary>
        public static void CancelTransaction()
        {
            EndPendingFiles();
            pendingBefore = null;
        }

        /// <summary>
        /// Restores the most recent undo entry, moving/rotating/scaling every affected object
        /// back to its previous values. Before applying it, captures the objects' CURRENT
        /// values and pushes them onto the redo stack, so Ctrl+Shift+Z can bring the change
        /// back. Returns true if something was undone.
        /// </summary>
        public static bool Undo() => RestoreUiHook == null ? UndoCore() : RestoreUiHook(UndoCore);

        /// <summary>The last Undo / Redo only changed positions, angles or sizes.</summary>
        internal static bool OnlyMoved { get; private set; }

        private static bool UndoCore()
        {
            OnlyMoved = false;
            if (undoStack.Count == 0) return false;

            UndoEntry entry = undoStack.Pop();

            if (entry.State != null)
            {
                // the file was closed or reloaded since: drop the step and undo the one before it
                if (!RestoreFileContext(entry.State.Files)) return UndoCore();
                ApplyState(entry.State, entry.State.Old);
                RestoreRevisions(entry, false);
                redoStack.Push(entry);
                return true;
            }

            if (entry.FilesSnapshot != null)
            {
                UndoEntry opposite = SwapFilesSnapshot(entry);
                if (opposite != null) redoStack.Push(opposite);
                return true;
            }

            if (entry.Files != null && !RestoreFileContext(entry.Files)) return UndoCore();

            // snapshot current ("after") values before we overwrite them, so Redo can restore
            // this exact state later
            List<ObjectSnapshot> redoSnapshot = new List<ObjectSnapshot>();
            foreach (ObjectSnapshot snap in entry.Before)
            {
                if (snap.Node == null) continue;

                redoSnapshot.Add(new ObjectSnapshot
                {
                    Key = snap.Key,
                    Node = snap.Node,
                    Position = SafeGetPosition(snap.Node),
                    Rotation = SafeGetRotation(snap.Node),
                    Scale = SafeGetScale(snap.Node)
                });
            }
            if (redoSnapshot.Count > 0)
            {
                redoStack.Push(new UndoEntry { Before = redoSnapshot, Name = entry.Name, Revisions = entry.Revisions, Files = entry.Files });
            }

            ApplySnapshot(entry.Before);
            OnlyMoved = true;
            RestoreRevisions(entry, false);

            return true;
        }

        /// <summary>
        /// Re-applies the most recently undone change (Ctrl+Shift+Z). Before applying it,
        /// captures the objects' current values back onto the undo stack, so Undo can revert
        /// it again if needed. Returns true if something was redone.
        /// </summary>
        public static bool Redo() => RestoreUiHook == null ? RedoCore() : RestoreUiHook(RedoCore);

        private static bool RedoCore()
        {
            OnlyMoved = false;
            if (redoStack.Count == 0) return false;

            UndoEntry entry = redoStack.Pop();

            if (entry.State != null)
            {
                if (!RestoreFileContext(entry.State.Files)) return RedoCore();
                ApplyState(entry.State, entry.State.New);
                RestoreRevisions(entry, true);
                undoStack.Push(entry);
                return true;
            }

            if (entry.FilesSnapshot != null)
            {
                UndoEntry opposite = SwapFilesSnapshot(entry);
                if (opposite != null) undoStack.Push(opposite);
                return true;
            }

            if (entry.Files != null && !RestoreFileContext(entry.Files)) return RedoCore();
            List<ObjectSnapshot> undoSnapshot = new List<ObjectSnapshot>();
            foreach (ObjectSnapshot snap in entry.Before)
            {
                if (snap.Node == null) continue;

                undoSnapshot.Add(new ObjectSnapshot
                {
                    Key = snap.Key,
                    Node = snap.Node,
                    Position = SafeGetPosition(snap.Node),
                    Rotation = SafeGetRotation(snap.Node),
                    Scale = SafeGetScale(snap.Node)
                });
            }
            if (undoSnapshot.Count > 0)
            {
                undoStack.Push(new UndoEntry { Before = undoSnapshot, Name = entry.Name, Revisions = entry.Revisions, Files = entry.Files });
            }

            ApplySnapshot(entry.Before);
            OnlyMoved = true;
            RestoreRevisions(entry, true);

            return true;
        }

        private static bool Differs(Vector3[] wanted, Func<Vector3[]> read)
        {
            try
            {
                Vector3[] now = read();
                if (now == null || now.Length != wanted.Length) return true;
                for (int i = 0; i < now.Length; i++)
                {
                    float tolerance = 1e-5f * Math.Max(1f, wanted[i].Length);
                    if (!((now[i] - wanted[i]).Length <= tolerance)) return true;
                }
                return false;
            }
            catch (Exception) { return true; }
        }

        private static void ApplySnapshot(List<ObjectSnapshot> snapshots)
        {
            foreach (ObjectSnapshot snap in snapshots)
            {
                if (snap.Node == null) continue;

                if (snap.Position != null)
                {
                    try { snap.Node.SetObjPostion_ToMove_General(snap.Position); } catch (Exception) { }
                }
                // only what differs: writing the angle or size of a trigger zone rebuilds its corners as a rectangle, which
                // would undo the exact corners restored above
                if (snap.Rotation != null && Differs(snap.Rotation, snap.Node.GetObjRotarionAngles_ToMove))
                {
                    try { snap.Node.SetObjRotarionAngles_ToMove(snap.Rotation); } catch (Exception) { }
                }
                if (snap.Scale != null && Differs(snap.Scale, snap.Node.GetObjScale_ToMove))
                {
                    try { snap.Node.SetObjScale_ToMove(snap.Scale); } catch (Exception) { }
                }
            }
        }

        public static void Clear()
        {
            undoStack.Clear();
            redoStack.Clear();
            pendingBefore = null;
        }

        /// <summary>Takes all steps out, for a map that waits while another one is edited (OpenMaps).</summary>
        internal static object TakeHistory()
        {
            var history = new[] { undoStack.ToArray(), redoStack.ToArray() }; // newest first
            Clear();
            return history;
        }

        internal static void SetHistory(object history)
        {
            Clear();
            var stacks = history as UndoEntry[][];
            if (stacks == null) return;
            foreach (UndoEntry e in stacks[0].Reverse()) undoStack.Push(e);
            foreach (UndoEntry e in stacks[1].Reverse()) redoStack.Push(e);
        }

        private static List<ObjectSnapshot> CaptureSnapshot()
        {
            List<ObjectSnapshot> list = new List<ObjectSnapshot>();

            if (DataBase.SelectedNodes == null) return list;

            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (item is Object3D obj && obj.Parent is TreeNodeGroup)
                {
                    list.Add(new ObjectSnapshot
                    {
                        Key = new MoveObj.ObjKey(obj.ObjLineRef, obj.Group),
                        Node = obj,
                        Position = SafeGetPosition(obj),
                        Rotation = SafeGetRotation(obj),
                        Scale = SafeGetScale(obj)
                    });
                }
            }

            return list;
        }

        private static Vector3[] SafeGetPosition(Object3D obj)
        {
            try { return CloneArray(obj.GetObjPostion_ToMove_General()); } catch (Exception) { return null; }
        }

        private static Vector3[] SafeGetRotation(Object3D obj)
        {
            try { return CloneArray(obj.GetObjRotarionAngles_ToMove()); } catch (Exception) { return null; }
        }

        private static Vector3[] SafeGetScale(Object3D obj)
        {
            try { return CloneArray(obj.GetObjScale_ToMove()); } catch (Exception) { return null; }
        }

        private static Vector3[] CloneArray(Vector3[] arr)
        {
            return arr == null ? null : (Vector3[])arr.Clone();
        }

        private static bool VectorArraysEqual(Vector3[] a, Vector3[] b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            if (a.Length != b.Length) return false;

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }
    }
}
