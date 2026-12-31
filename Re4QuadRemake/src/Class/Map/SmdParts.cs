using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using NewAgeTheRender;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>What one click takes.</summary>
    internal enum SmdPartKind { Piece, Surface, Texture, Face }

    /// <summary>
    /// Edit Parts: some triangles of the SMD models are chosen in the 3D view (click or box) and moved, turned, scaled, copied, separated
    /// or deleted, without the rest of the model. Triangles are counted through all materials of a model, in order.
    /// The mouse is in MainForm.Parts.cs, the handles in GizmoTool.
    /// </summary>
    internal static class SmdParts
    {
        /// <summary>The mode is on.</summary>
        public static bool On;
        public static SmdPartKind Kind = SmdPartKind.Piece;
        /// <summary>The box also takes what is hidden behind something.</summary>
        public static bool Through = true;
        /// <summary>The triangles beside the chosen ones stay attached to them.</summary>
        public static bool Stretch;

        public static bool Active { get { return On && Globals.EditMapMode && DataBase.FileSMD != null && Globals.RenderFileSMD; } }

        #region chosen triangles

        private sealed class Chosen
        {
            public HashSet<int> Faces;
            public byte[] Bin;      // the model they were chosen in
            public int Triangles;
        }

        private static File_SMD_Group file;
        private static readonly Dictionary<ushort, Chosen> chosen = new Dictionary<ushort, Chosen>();
        private static int version;

        /// <summary>Undo and other tools exchange models: the choice stays as long as the triangles can be the same ones.</summary>
        private static Dictionary<ushort, Chosen> Current()
        {
            File_SMD_Group f = DataBase.FileSMD;
            if (!ReferenceEquals(file, f)) { file = f; chosen.Clear(); version++; }
            foreach (ushort id in chosen.Keys.ToList())
            {
                Chosen c = chosen[id];
                byte[] bin = f.Lines.ContainsKey(id) && !f.IsShared(id) && f.GetModel(id) != null ? f.GetModel(id).Bin : null;
                if (ReferenceEquals(bin, c.Bin)) continue;
                SmdMesh mesh = bin == null ? null : SmdEditor.MeshOf(f.GetModel(id));
                version++;
                if (mesh != null && mesh.TriangleCount == c.Triangles) c.Bin = bin;
                else chosen.Remove(id);
            }
            return chosen;
        }

        public static int Count { get { return Active ? Current().Values.Sum(c => c.Faces.Count) : 0; } }

        /// <summary>The lines that have chosen triangles.</summary>
        public static List<ushort> Lines { get { return Current().Keys.ToList(); } }

        public static ICollection<int> FacesOf(ushort id) { Chosen c; return Current().TryGetValue(id, out c) ? (ICollection<int>)c.Faces : new int[0]; }

        public static void Clear() { chosen.Clear(); version++; }

        public static void Set(ushort id, IEnumerable<int> faces)
        {
            var set = new HashSet<int>(faces);
            Current();
            version++;
            if (set.Count == 0) { chosen.Remove(id); return; }
            SmdModel model = DataBase.FileSMD.GetModel(id);
            chosen[id] = new Chosen { Faces = set, Bin = model.Bin, Triangles = SmdEditor.MeshOf(model).TriangleCount };
        }

        /// <summary>add (Ctrl): beside what is already chosen, or taken away when all of it already was.</summary>
        private static void Choose(Dictionary<ushort, List<int>> found, bool add)
        {
            if (!add) Clear();
            bool away = add && found.Count > 0 && found.All(x => x.Value.All(FacesOf(x.Key).Contains));
            foreach (var x in found) Set(x.Key, away ? FacesOf(x.Key).Except(x.Value) : FacesOf(x.Key).Concat(x.Value));
        }

        #endregion

        #region finding triangles

        /// <summary>A model as plain lists; what belongs together is found when it is needed.</summary>
        private sealed class Shape
        {
            public Vector3[] Points;    // 3 for each triangle
            public int[] Part;          // number of the material, for each triangle
            public Vector3 Low, High;
            private Dictionary<Vector3, List<int>> around;

            public Shape(SmdMesh mesh)
            {
                Points = mesh.Parts.SelectMany(p => p.Vertices.Take(p.TriangleCount * 3)).Select(v => v.Position).ToArray();
                Part = mesh.Parts.SelectMany((p, i) => Enumerable.Repeat(i, p.TriangleCount)).ToArray();
                mesh.Bounds(out Low, out High);
            }

            public Dictionary<Vector3, List<int>> Around
            {
                get
                {
                    if (around != null) return around;
                    around = new Dictionary<Vector3, List<int>>();
                    for (int i = 0; i < Points.Length; i++)
                    {
                        List<int> faces;
                        if (!around.TryGetValue(Points[i], out faces)) around.Add(Points[i], faces = new List<int>());
                        faces.Add(i / 3);
                    }
                    return around;
                }
            }

            public Vector3 Normal(int face)
            {
                Vector3 n = Vector3.Cross(Points[face * 3 + 1] - Points[face * 3], Points[face * 3 + 2] - Points[face * 3]);
                return n.LengthSquared > 0 ? n / n.Length : Vector3.Zero;
            }

            private bool ShareEdge(int a, int b)
            {
                int same = 0;
                for (int i = 0; i < 3; i++) if (Points[a * 3 + i] == Points[b * 3] || Points[a * 3 + i] == Points[b * 3 + 1] || Points[a * 3 + i] == Points[b * 3 + 2]) same++;
                return same >= 2;
            }

            /// <summary>The triangles that a click on this one takes.</summary>
            public List<int> Grow(int first, SmdPartKind kind)
            {
                var result = new List<int> { first };
                if (kind == SmdPartKind.Face) return result;
                var seen = new HashSet<int> { first };
                double limit = Math.Cos(MathHelper.DegreesToRadians(SurfaceAngle));
                for (int i = 0; i < result.Count; i++)
                {
                    int face = result[i];
                    Vector3 normal = Normal(face);
                    for (int c = 0; c < 3; c++)
                    {
                        foreach (int next in Around[Points[face * 3 + c]])
                        {
                            if (seen.Contains(next)) continue;
                            if (kind == SmdPartKind.Texture && Part[next] != Part[first]) continue;
                            if (kind == SmdPartKind.Surface)
                            {
                                // both sides of a thin sheet and faces that are drawn the other way round count as the same surface
                                Vector3 other = Normal(next);
                                if (other != Vector3.Zero && normal != Vector3.Zero && Math.Abs(Vector3.Dot(normal, other)) < limit || !ShareEdge(face, next)) continue;
                            }
                            seen.Add(next);
                            result.Add(next);
                        }
                    }
                }
                return result;
            }
        }

        private const float SurfaceAngle = 20f; // between two triangles of one surface
        private static readonly ConditionalWeakTable<SmdMesh, Shape> shapes = new ConditionalWeakTable<SmdMesh, Shape>();

        private static Shape ShapeOf(File_SMD_Group f, ushort id)
        {
            SmdMesh mesh = f.IsShared(id) ? null : SmdEditor.MeshOf(f.GetModel(id));
            return mesh == null ? null : shapes.GetValue(mesh, m => new Shape(m));
        }

        private static IEnumerable<Object3D> Visible()
        {
            File_SMD_Group f = DataBase.FileSMD;
            return DataBase.NodeSMD.Nodes.Cast<Object3D>().Where(n => !DataBase.HiddenNodes.ContainsKey(n.GetHashCode()) && f.Lines.ContainsKey(n.ObjLineRef) && ShapeOf(f, n.ObjLineRef) != null);
        }

        private static bool TryInvert(Matrix4 m, out Matrix4 inverse)
        {
            inverse = Matrix4.Identity;
            if (Math.Abs(m.Determinant) < 1e-12f) return false;
            inverse = Matrix4.Invert(m);
            return true;
        }

        /// <summary>The triangle that is seen under the mouse. Origin and direction in view units (game units / 100).</summary>
        public static bool Hit(Vector3 origin, Vector3 direction, out ushort line, out int face)
        {
            line = 0;
            face = -1;
            float best = float.MaxValue;
            foreach (Object3D node in Visible())
            {
                Matrix4 back;
                if (!TryInvert(MapTools.MatrixOf(DataBase.FileSMD, node.ObjLineRef), out back)) continue;
                Shape shape = ShapeOf(DataBase.FileSMD, node.ObjLineRef);
                Vector3 o = Vector3.TransformPosition(origin * 100f, back), d = Vector3.TransformVector(direction * 100f, back);
                if (!Crosses(shape.Low, shape.High, o, d, best)) continue;
                for (int i = 0; i < shape.Part.Length; i++)
                {
                    Vector3 a = shape.Points[i * 3], ab = shape.Points[i * 3 + 1] - a, ac = shape.Points[i * 3 + 2] - a, p = Vector3.Cross(d, ac);
                    float det = Vector3.Dot(ab, p);
                    if (det == 0f) continue;
                    Vector3 s = o - a;
                    float u = Vector3.Dot(s, p) / det;
                    if (!(u >= 0f && u <= 1f)) continue;
                    Vector3 q = Vector3.Cross(s, ab);
                    float v = Vector3.Dot(d, q) / det, t = Vector3.Dot(ac, q) / det;
                    if (!(v >= 0f && u + v <= 1f) || t <= 0f || t >= best) continue;
                    best = t;
                    line = node.ObjLineRef;
                    face = i;
                }
            }
            return face >= 0;
        }

        private static bool Crosses(Vector3 low, Vector3 high, Vector3 o, Vector3 d, float limit)
        {
            float near = 0f, far = limit;
            for (int i = 0; i < 3; i++)
            {
                float pad = (high[i] - low[i]) * 1e-4f + 1e-3f;
                if (Math.Abs(d[i]) < 1e-20f) { if (o[i] < low[i] - pad || o[i] > high[i] + pad) return false; continue; }
                float a = (low[i] - pad - o[i]) / d[i], b = (high[i] + pad - o[i]) / d[i];
                near = Math.Max(near, Math.Min(a, b));
                far = Math.Min(far, Math.Max(a, b));
            }
            return near <= far;
        }

        /// <summary>A click. Returns the line that was hit, or null.</summary>
        public static ushort? Click(Vector3 origin, Vector3 direction, bool add)
        {
            ushort line;
            int face;
            if (!Hit(origin, direction, out line, out face)) { if (!add) Clear(); return null; }
            Choose(new Dictionary<ushort, List<int>> { { line, ShapeOf(DataBase.FileSMD, line).Grow(face, Kind) } }, add);
            return line;
        }

        /// <summary>
        /// Every triangle whose middle is inside the box, given in the coordinates of the screen (-1..1).
        /// "seen" answers for a place on the screen and its distance whether it is in front; null = everything is.
        /// Only the objects that are selected in the tree are looked at, or all of them when none is.
        /// </summary>
        public static void Box(Vector2 low, Vector2 high, Matrix4 view, Matrix4 projection, Func<Vector2, float, bool> seen, bool add)
        {
            var found = new Dictionary<ushort, List<int>>();
            List<Object3D> all = Visible().ToList(), selected = all.Where(n => DataBase.SelectedNodes.ContainsKey(n.GetHashCode())).ToList();
            foreach (Object3D node in selected.Count > 0 ? selected : all)
            {
                Shape shape = ShapeOf(DataBase.FileSMD, node.ObjLineRef);
                Matrix4 toScreen = MapTools.MatrixOf(DataBase.FileSMD, node.ObjLineRef) * Matrix4.CreateScale(0.01f) * view * projection;
                var faces = new List<int>();
                for (int i = 0; i < shape.Part.Length; i++)
                {
                    Vector4 p = Vector4.Transform(new Vector4((shape.Points[i * 3] + shape.Points[i * 3 + 1] + shape.Points[i * 3 + 2]) / 3f, 1f), toScreen);
                    if (p.W < 1e-3f) continue;
                    var at = new Vector2(p.X / p.W, p.Y / p.W);
                    if (at.X < low.X || at.X > high.X || at.Y < low.Y || at.Y > high.Y || seen != null && !seen(at, p.W)) continue;
                    faces.Add(i);
                }
                if (faces.Count > 0) found.Add(node.ObjLineRef, faces);
            }
            Choose(found, add);
        }

        #endregion

        #region changes

        /// <summary>Middle of what is chosen, in view units.</summary>
        public static bool TryGetCenter(out Vector3 center)
        {
            center = Vector3.Zero;
            if (Count == 0) return false;
            Vector3 low = new Vector3(float.MaxValue), high = new Vector3(float.MinValue);
            float[] t = Triangles();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var p = new Vector3(t[i], t[i + 1], t[i + 2]);
                low = Vector3.ComponentMin(low, p);
                high = Vector3.ComponentMax(high, p);
            }
            center = (low + high) / 2f;
            return true;
        }

        /// <summary>Direction of the handles for "Local": the first object.</summary>
        public static Matrix3 Orientation { get { return new Matrix3(DataBase.FileSMD.GetAngle(Lines[0])); } }

        private static Vector3[] Positions(SmdMesh mesh, ICollection<int> faces)
        {
            Shape shape = shapes.GetValue(mesh, m => new Shape(m));
            return faces.SelectMany(f => new[] { shape.Points[f * 3], shape.Points[f * 3 + 1], shape.Points[f * 3 + 2] }).ToArray();
        }

        /// <summary>A copy of the model with the chosen triangles changed by this matrix (points of the model).</summary>
        private static SmdMesh Changed(SmdMesh source, ICollection<int> faces, Matrix4 matrix)
        {
            SmdMesh mesh = source.Clone();
            HashSet<Vector3> attached = Stretch ? new HashSet<Vector3>(Positions(source, faces)) : null;
            Matrix3 forNormals = Matrix3.Transpose(Matrix3.Invert(new Matrix3(matrix)));
            int face = 0;
            foreach (SmdPart part in mesh.Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3, face++)
                {
                    bool own = faces.Contains(face);
                    if (!own && attached == null) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        SmdVertex v = part.Vertices[i + c];
                        if (!own && !attached.Contains(v.Position)) continue;
                        v.Position = Vector3.TransformPosition(v.Position, matrix);
                        if (own && v.Normal != Vector3.Zero)
                        {
                            var n = new Vector3(Vector3.Dot(v.Normal, forNormals.Column0), Vector3.Dot(v.Normal, forNormals.Column1), Vector3.Dot(v.Normal, forNormals.Column2));
                            if (n.LengthSquared > 0) v.Normal = n / n.Length;
                        }
                        part.Vertices[i + c] = v;
                    }
                }
            }
            return mesh;
        }

        /// <summary>Everything that could stop a change, before anything is changed.</summary>
        private static void Check(bool newModels)
        {
            File_SMD_Group f = DataBase.FileSMD;
            MapTools.CheckWritable(f);
            int more = 0;
            foreach (ushort id in Lines)
            {
                if (!MapTools.MeshOf(f, id).CanRebuild) throw new MapException(eLang.MapErrorFixedModel);
                if (newModels || MapTools.UsersOf(f, f.GetModelNumber(id)).Count() > 1) more++;
            }
            if (f.Models.Count + more > File_SMD_Group.MaxModels) throw new MapException(eLang.MapErrorTooManyModels, File_SMD_Group.MaxModels, f.Models.Count, more);
        }

        /// <summary>Another line can use the same model: only this one changes.</summary>
        private static void SetMesh(File_SMD_Group f, ushort id, SmdMesh mesh) { MapTools.SetMesh(f, MapTools.MakeUnique(f, id), mesh); }

        public static void Delete()
        {
            File_SMD_Group f = DataBase.FileSMD;
            Check(false);
            List<ushort> lines = Lines, whole = lines.Where(id => FacesOf(id).Count == MapTools.MeshOf(f, id).TriangleCount).ToList();
            foreach (ushort id in whole) if (f.IsScripted(id)) throw new MapException(eLang.MapErrorScripted, id);
            foreach (ushort id in lines)
            {
                ICollection<int> faces = FacesOf(id);
                if (whole.Contains(id)) MapTools.RemoveLine(f, id);
                else SetMesh(f, id, MapTools.MeshOf(f, id).Take(i => !faces.Contains(i)));
            }
            Clear();
        }

        /// <summary>The chosen triangles become objects of their own, one for each object they were in. Returns them.</summary>
        public static List<Object3D> Separate()
        {
            File_SMD_Group f = DataBase.FileSMD;
            Check(true);
            var result = new List<Object3D>();
            foreach (ushort id in Lines)
            {
                ICollection<int> faces = FacesOf(id);
                SmdMesh mesh = MapTools.MeshOf(f, id);
                if (faces.Count == mesh.TriangleCount) { result.Add(DataBase.NodeSMD.Nodes.Cast<Object3D>().First(n => n.ObjLineRef == id)); continue; }
                SmdMesh piece = mesh.Take(faces.Contains), rest = mesh.Take(i => !faces.Contains(i));
                SetMesh(f, id, rest);
                result.Add(MapTools.AddLine(f, MapTools.AddModel(f, piece), null, f.Lines[id]));
            }
            Clear();
            return result;
        }

        /// <summary>A second one in the same place and the same object; the new one is chosen.</summary>
        public static void Copy()
        {
            File_SMD_Group f = DataBase.FileSMD;
            Check(false);
            Stretch = false; // the first one is in the same place and would come along
            foreach (ushort id in Lines)
            {
                ICollection<int> faces = FacesOf(id);
                SmdMesh mesh = MapTools.MeshOf(f, id).Clone();
                var added = new List<int>();
                int before = 0, now = 0;
                foreach (SmdPart part in mesh.Parts)
                {
                    int own = part.TriangleCount;
                    var more = new List<SmdVertex>();
                    for (int i = 0; i < own; i++)
                    {
                        if (!faces.Contains(before + i)) continue;
                        added.Add(now + own + more.Count / 3);
                        for (int c = 0; c < 3; c++) { SmdVertex v = part.Vertices[i * 3 + c]; v.Source = -1; more.Add(v); }
                    }
                    part.Vertices.AddRange(more);
                    before += own;
                    now += part.TriangleCount;
                }
                SetMesh(f, id, mesh);
                Set(id, added);
            }
        }

        #endregion

        #region dragging

        private sealed class Dragged
        {
            public SmdMesh Mesh;
            public ICollection<int> Faces;
            public Matrix4 ToRoom, Back;
            public Model3D Rest, Part;
            public HashSet<int> Shown;      // the triangles in Part
        }

        private static Dictionary<ushort, Dragged> dragged;
        private static Matrix4 change = Matrix4.Identity;       // in the room, view units

        public static bool Dragging { get { return dragged != null; } }

        /// <summary>Throws a MapException when these models cannot be changed.</summary>
        public static void BeginDrag()
        {
            Check(false);
            change = Matrix4.Identity;
            var list = new Dictionary<ushort, Dragged>();
            foreach (ushort id in Lines)
            {
                var d = new Dragged { Mesh = MapTools.MeshOf(DataBase.FileSMD, id), Faces = FacesOf(id), ToRoom = MapTools.MatrixOf(DataBase.FileSMD, id) };
                if (!TryInvert(d.ToRoom, out d.Back)) continue;
                d.Shown = new HashSet<int>(d.Faces);
                if (Stretch)
                {
                    Shape shape = shapes.GetValue(d.Mesh, m => new Shape(m));
                    foreach (Vector3 p in Positions(d.Mesh, d.Faces)) d.Shown.UnionWith(shape.Around[p]);
                }
                list.Add(id, d);
            }
            dragged = list;
        }

        /// <summary>From where the drag began, in view units.</summary>
        public static void Drag(Matrix4 matrix)
        {
            change = matrix;
            if (Stretch) foreach (Dragged d in dragged.Values) if (d.Part != null) { d.Part.ClearGL(); d.Part = null; } // its shape is another one now
        }

        private static Matrix4 InModel(Dragged d) { return d.ToRoom * Matrix4.CreateScale(0.01f) * change * Matrix4.CreateScale(100f) * d.Back; }

        /// <summary>Writes the change. The caller tracks it for Ctrl+Z.</summary>
        public static void EndDrag()
        {
            if (dragged == null) return;
            Dictionary<ushort, Dragged> list = dragged;
            dragged = null;
            Matrix4 matrix = change;
            foreach (Dragged d in list.Values) { if (d.Rest != null) d.Rest.ClearGL(); if (d.Part != null) d.Part.ClearGL(); }
            if (matrix == Matrix4.Identity) return;
            foreach (var x in list) SetMesh(DataBase.FileSMD, x.Key, Changed(x.Value.Mesh, x.Value.Faces, InModel(x.Value)));
            version++;
        }

        /// <summary>
        /// While dragging, a model is drawn as two: what stays and what moves. Building the whole file again for every step of the mouse would be slow.
        /// False when this line is not dragged.
        /// </summary>
        public static bool TryGetDragged(ushort id, Func<SmdMesh, Model3D> build, out Model3D rest, out Model3D part, out Matrix4 moved)
        {
            rest = part = null;
            moved = Matrix4.Identity;
            Dragged d;
            if (dragged == null || !dragged.TryGetValue(id, out d)) return false;
            if (d.Rest == null) d.Rest = build(d.Mesh.Take(i => !d.Shown.Contains(i)));
            if (d.Part == null) d.Part = build((Stretch ? Changed(d.Mesh, d.Faces, InModel(d)) : d.Mesh).Take(d.Shown.Contains));
            if (!Stretch) moved = change;
            rest = d.Rest;
            part = d.Part;
            return true;
        }

        #endregion

        #region drawing

        private static readonly Vector4 Fill = new Vector4(1f, 0.55f, 0.05f, 0.38f), Edge = new Vector4(1f, 0.72f, 0.2f, 1f), Behind = new Vector4(1f, 0.55f, 0.05f, 0.12f);
        private const int MostWithEdges = 6000;
        private static float[] triangles = new float[0], edges = new float[0];
        private static int trianglesVersion = -1;
        private static long trianglesPlace;

        /// <summary>The chosen triangles in the room, view units.</summary>
        private static float[] Triangles()
        {
            Dictionary<ushort, Chosen> now = Current();
            long place = 17;
            foreach (ushort id in now.Keys) place = place * 31 + MapTools.MatrixOf(DataBase.FileSMD, id).GetHashCode();
            if (trianglesVersion == version && trianglesPlace == place) return triangles;
            var t = new List<float>();
            var e = new List<float>();
            bool lines = now.Values.Sum(c => c.Faces.Count) <= MostWithEdges;
            foreach (var x in now)
            {
                Matrix4 m = MapTools.MatrixOf(DataBase.FileSMD, x.Key);
                Vector3[] points = Positions(SmdEditor.MeshOf(DataBase.FileSMD.GetModel(x.Key)), x.Value.Faces).Select(p => Vector3.TransformPosition(p, m) / 100f).ToArray();
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 p = points[i], next = points[i % 3 == 2 ? i - 2 : i + 1];
                    t.Add(p.X); t.Add(p.Y); t.Add(p.Z);
                    if (lines) { e.Add(p.X); e.Add(p.Y); e.Add(p.Z); e.Add(next.X); e.Add(next.Y); e.Add(next.Z); }
                }
            }
            triangles = t.ToArray();
            edges = e.ToArray();
            trianglesVersion = version;
            trianglesPlace = place;
            return triangles;
        }

        /// <summary>Over the finished picture: what is chosen, also through walls but weaker.</summary>
        public static void Render(Matrix4 view, Matrix4 projection)
        {
            if (Globals.UseOldGL || Count == 0) return;
            float[] t = Triangles();
            // a little nearer than the model, or both would flicker
            CamZoneRender.SetupView((dragged != null ? change : Matrix4.Identity) * view * Matrix4.CreateScale(0.999f), projection);
            GL.Disable(EnableCap.DepthTest);
            CamZoneRender.DrawTrianglesTransparent(t, Behind);
            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Lequal);
            CamZoneRender.DrawTrianglesTransparent(t, Fill);
            CamZoneRender.DrawLines(edges, Edge);
            DataBase.ShaderBoundingBox.Use();
        }

        /// <summary>The box that is being drawn with the mouse, corners in -1..1.</summary>
        #endregion
    }
}
