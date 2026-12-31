using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>The three corners of the selected SAT / EAT faces: which one is under the mouse, moving them, and snapping them to the corners of other faces.</summary>
    public static class CollisionCorners
    {
        /// <summary>More selected faces than this show no corners.</summary>
        private const int MostFaces = 100;
        private const float HitPixels = 13f, SnapPixels = 14f;
        /// <summary>Corners this close (game units) are the same place, like when the file is saved.</summary>
        private const float Same = 0.02f;

        private static readonly int[] Offsets = { File_Collision_Group.OffA, File_Collision_Group.OffB, File_Collision_Group.OffC };

        /// <summary>The corner that a drag snapped to, in view units. Null when it is free.</summary>
        public static Vector3? SnappedTo { get; private set; }

        public static bool IsFace(Object3D obj) { return obj != null && (obj.Group == GroupType.SAT || obj.Group == GroupType.EAT); }
        private static File_Collision_Group FileOf(GroupType group) { return group == GroupType.EAT ? DataBase.FileEAT : DataBase.FileSAT; }

        /// <summary>In view units. Null when the face does not exist.</summary>
        public static Vector3[] Of(Object3D face)
        {
            File_Collision_Group file = FileOf(face.Group);
            return file == null || !file.Lines.ContainsKey(face.ObjLineRef) ? null : Offsets.Select(o => file.GetVertex(face.ObjLineRef, o) / 100f).ToArray();
        }

        private static bool Shown(GroupType group) { return group == GroupType.EAT ? Globals.RenderFileEAT : Globals.RenderFileSAT; }

        /// <summary>The selected faces whose corners can be seen and moved.</summary>
        public static List<Object3D> Faces()
        {
            var none = new List<Object3D>();
            if (!Globals.CollisionShowCorners || DataBase.SelectedNodes == null) return none;
            List<Object3D> faces = DataBase.SelectedNodes.Values.OfType<Object3D>().Where(o => IsFace(o) && Shown(o.Group) && !DataBase.HiddenNodes.ContainsKey(o.GetHashCode())).ToList();
            return faces.Count > MostFaces ? none : faces;
        }

        /// <summary>The corner under the mouse; of several the one nearest to the camera.</summary>
        internal static bool Hit(Gizmo view, float mx, float my, out Object3D face, out int corner)
        {
            face = null;
            corner = -1;
            float best = float.MaxValue;
            foreach (Object3D obj in Faces())
            {
                Vector3[] points = Of(obj);
                for (int i = 0; points != null && i < 3; i++)
                {
                    Vector2 pixel;
                    if (!view.Project(points[i], out pixel)) continue;
                    float away = (pixel - new Vector2(mx, my)).Length;
                    if (away > HitPixels) continue;
                    // a chosen face wins, so that Ctrl adds the corners of the same one
                    float value = (float)Math.Round(away / 4) * 10000f + (view.Eye - points[i]).Length - (SubSelection.CornersOf(obj) != 0 ? 5000f : 0f);
                    if (value < best) { best = value; face = obj; corner = i; }
                }
            }
            return face != null;
        }

        /// <summary>Every corner of the faces that can be seen.</summary>
        private static IEnumerable<Vector3> AllCorners()
        {
            foreach (TreeNodeGroup group in new TreeNodeGroup[] { DataBase.NodeSAT, DataBase.NodeEAT })
            {
                File_Collision_Group file = group == null ? null : FileOf(group.Group);
                if (file == null || !Shown(group.Group)) continue;
                foreach (Object3D face in group.Nodes)
                {
                    if (DataBase.HiddenNodes.ContainsKey(face.GetHashCode()) || !file.Lines.ContainsKey(face.ObjLineRef)) continue;
                    foreach (int offset in Offsets) yield return file.GetVertex(face.ObjLineRef, offset);
                }
            }
        }

        /// <summary>Corners that move together, with the bytes their faces had at the start.</summary>
        internal sealed class Drag
        {
            private sealed class Member { public File_Collision_Group File; public ushort Id; public byte[] Old; public int Corners; }

            private readonly List<Member> members = new List<Member>();
            private readonly List<Vector3> others; // what can be snapped to
            public readonly Vector3 Start;          // of the first chosen corner

            public Drag(Object3D face, int mask)
            {
                File_Collision_Group file = FileOf(face.Group);
                List<Vector3> chosen = Enumerable.Range(0, 3).Where(i => (mask & 1 << i) != 0).Select(i => file.GetVertex(face.ObjLineRef, Offsets[i])).ToList();
                Start = chosen[0];

                IEnumerable<Object3D> faces = Faces();
                if (Globals.CollisionMoveConnected) faces = new TreeNodeGroup[] { DataBase.NodeSAT, DataBase.NodeEAT }.Where(g => FileOf(g.Group) != null && Shown(g.Group)).SelectMany(g => g.Nodes.Cast<Object3D>()).Where(o => !DataBase.HiddenNodes.ContainsKey(o.GetHashCode()));
                foreach (Object3D obj in faces.Concat(new[] { face }))
                {
                    File_Collision_Group f = FileOf(obj.Group);
                    if (!f.Lines.ContainsKey(obj.ObjLineRef) || members.Any(m => m.File == f && m.Id == obj.ObjLineRef)) continue;
                    int same = 0;
                    if (obj == face) same = mask;
                    else for (int i = 0; i < 3; i++) { Vector3 v = f.GetVertex(obj.ObjLineRef, Offsets[i]); if (chosen.Any(c => (c - v).LengthSquared < Same * Same)) same |= 1 << i; }
                    if (same != 0) members.Add(new Member { File = f, Id = obj.ObjLineRef, Old = (byte[])f.Lines[obj.ObjLineRef].Clone(), Corners = same });
                }
                // the place it comes from only counts when a face that stays is there
                var moving = new Dictionary<Vector3, int>();
                foreach (Member m in members) for (int i = 0; i < 3; i++) if ((m.Corners & 1 << i) != 0) { Vector3 v = m.File.GetVertex(m.Id, Offsets[i]); int n; moving.TryGetValue(v, out n); moving[v] = n + 1; }
                others = AllCorners().Where(v => { int n; if (!moving.TryGetValue(v, out n) || n == 0) return true; moving[v] = n - 1; return false; }).Distinct().ToList();
            }

            /// <summary>The corner to snap to for a place on the screen.</summary>
            private bool Near(Gizmo view, Vector2 pixel, out Vector3 found)
            {
                found = Vector3.Zero;
                float best = float.MaxValue;
                foreach (Vector3 v in others)
                {
                    Vector2 p;
                    if (!view.Project(v / 100f, out p)) continue;
                    float away = (p - pixel).Length;
                    if (away > SnapPixels) continue;
                    float value = away + (v - Start).Length * 1e-4f; // of two behind each other the one nearer to where the corner was
                    if (value < best) { best = value; found = v; }
                }
                return best < float.MaxValue;
            }

            /// <summary>The corner of another face that is nearest in the room.</summary>
            public bool Nearest(Vector3 at, Vector3[] not, out Vector3 found)
            {
                var list = others.Where(v => !not.Any(n => (n - v).LengthSquared < Same * Same)).OrderBy(v => (v - at).LengthSquared).Take(1).ToList();
                found = list.Count == 0 ? at : list[0];
                return list.Count > 0;
            }

            /// <param name="along">The arrow that is pulled, or null for a free movement.</param>
            public void Move(Gizmo view, Vector3 delta, Vector3? along, bool snap)
            {
                Vector3 raw = delta * 100f, target;
                Vector2 pixel;
                SnappedTo = null;
                if (snap && view.Project((Start + raw) / 100f, out pixel) && Near(view, pixel, out target))
                {
                    // an arrow keeps its direction: the corner goes level with the other one
                    raw = along.HasValue ? along.Value * Vector3.Dot(target - Start, along.Value) : target - Start;
                    SnappedTo = target / 100f;
                }
                Write(raw);
            }

            public void Write(Vector3 raw)
            {
                foreach (Member m in members)
                {
                    m.File.Lines[m.Id] = (byte[])m.Old.Clone();
                    for (int i = 0; i < 3; i++) if ((m.Corners & 1 << i) != 0) m.File.SetVertex(m.Id, Offsets[i], m.File.GetVertex(m.Id, Offsets[i]) + raw);
                    m.File.RefreshNormalLike(m.Id, m.Old);
                }
            }
        }

        public static void EndSnap() { SnappedTo = null; }

        /// <summary>Moves the chosen corners of a face to the nearest corners of other faces. Returns how many moved.</summary>
        public static int ToNearest(Object3D face)
        {
            int mask = SubSelection.CornersOf(face), moved = 0;
            File_Collision_Group file = FileOf(face.Group);
            for (int i = 0; i < 3; i++)
            {
                if ((mask & 1 << i) == 0) continue;
                Vector3 at = file.GetVertex(face.ObjLineRef, Offsets[i]);
                // two corners of a face in one place would be no face
                Vector3[] own = Enumerable.Range(0, 3).Where(k => k != i).Select(k => file.GetVertex(face.ObjLineRef, Offsets[k])).ToArray();
                var drag = new Drag(face, 1 << i);
                Vector3 target;
                if (!drag.Nearest(at, own, out target) || (target - at).Length < Same) continue;
                drag.Write(target - at);
                moved++;
            }
            return moved;
        }
    }
}
