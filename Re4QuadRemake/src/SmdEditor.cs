using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using NewAgeTheRender;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Edit Map Mode: draws the lines of the open SMD file one by one (each line = its BIN model with the line's
    /// own position / angle / scale) so a line can be picked, moved, rotated, scaled or deleted.
    /// RoomSmdLoader cannot be used for this: it merges every line into pre-transformed room meshes.
    /// A model is built when its bytes change (SmdModel.Bin is only ever replaced), so edits, undo and redo show up by themselves.
    /// Compared to the room loader the SMX draw order and lighting are missing, the point is to see and place the objects.
    /// </summary>
    public static class SmdEditor
    {
        /// <summary>What a model looks like on the screen; made again when its bytes or an image changed.</summary>
        private sealed class Shown
        {
            public Model3D Model;
            public int Revision;
            public bool Colors, Blend;
        }

        public static string LoadError;
        private static readonly Dictionary<byte[], Shown> shown = new Dictionary<byte[], Shown>(); // arrays compare by reference
        private static readonly Dictionary<int, Model3D> models = new Dictionary<int, Model3D>();
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<byte[], SmdMesh> meshes = new System.Runtime.CompilerServices.ConditionalWeakTable<byte[], SmdMesh>();

        private static readonly Vector3 markerBox = new Vector3(0.35f, 0.35f, 0.35f);

        /// <summary>The triangles of a model, or null when it cannot be read. Shared: Clone it before a change.</summary>
        public static SmdMesh MeshOf(SmdModel model)
        {
            if (model == null) return null;
            SmdMesh mesh;
            if (meshes.TryGetValue(model.Bin, out mesh)) return mesh;
            mesh = SmdMesh.Decode(model.Bin);
            if (mesh != null) meshes.Add(model.Bin, mesh.From(model.Bin));
            return mesh;
        }

        public static void Unload()
        {
            foreach (Shown s in shown.Values) { try { s.Model.ClearGL(); } catch (Exception) { } }
            shown.Clear();
            models.Clear();
            ClearMotions();
        }

        /// <summary>Brings "models" up to date with the file: only what changed is built. Needs the GL context.</summary>
        private static void Refresh(File_SMD_Group f)
        {
            MapTextures.Clean();
            var alive = new HashSet<byte[]>(f.Models.Select(m => m.Bin));
            int revision = MapTextures.Revision + f.TextureRevision;
            foreach (byte[] gone in shown.Keys.Where(k => !alive.Contains(k)).ToList())
            {
                shown[gone].Model.ClearGL();
                shown.Remove(gone);
            }
            List<SmdTexture> textures = f.TextureLists.Count == 0 ? new List<SmdTexture>() : f.TextureLists[0];
            for (int i = models.Count; i > f.Models.Count; i--) models.Remove(i - 1);
            for (int i = 0; i < f.Models.Count; i++)
            {
                byte[] bin = f.Models[i].Bin;
                Shown s;
                bool known = shown.TryGetValue(bin, out s);
                if (known && s.Revision != revision)
                {
                    SmdMesh mesh = MeshOf(f.Models[i]);
                    if (mesh != null) s.Model.meshTextureIdGL = mesh.Parts.Where(p => p.TriangleCount > 0).Select(p => MapTextures.Get(p, textures)).ToList();
                    s.Revision = revision;
                }
                if (!known) shown[bin] = s = Build(f.Models[i], i, textures, revision);
                models[i] = s.Model;
            }
        }

        private static Shown Build(SmdModel model, int number, List<SmdTexture> textures, int revision)
        {
            return Build(MeshOf(model) ?? new SmdMesh(), number, textures, revision);
        }

        private static Shown Build(SmdMesh mesh, int number, List<SmdTexture> textures, int revision)
        {
            var data = new List<(float[] vertices, uint[] indices, int textureIdGL)>();
            var normals = new List<float[]>();
            var colors = mesh.HasColors ? new List<float[]>() : null;
            bool blend = false;
            foreach (SmdPart part in mesh.Parts.Where(p => p.TriangleCount > 0))
            {
                int count = part.TriangleCount * 3;
                float[] v = new float[count * 5], n = new float[count * 3], c = mesh.HasColors ? new float[count * 4] : null;
                uint[] order = new uint[count];
                for (int i = 0; i < count; i++)
                {
                    SmdVertex x = part.Vertices[i];
                    v[i * 5] = x.Position.X / 100f; v[i * 5 + 1] = x.Position.Y / 100f; v[i * 5 + 2] = x.Position.Z / 100f; v[i * 5 + 3] = x.UV.X; v[i * 5 + 4] = x.UV.Y;
                    n[i * 3] = x.Normal.X; n[i * 3 + 1] = x.Normal.Y; n[i * 3 + 2] = x.Normal.Z;
                    if (c != null) { c[i * 4] = x.R / 255f; c[i * 4 + 1] = x.G / 255f; c[i * 4 + 2] = x.B / 255f; c[i * 4 + 3] = x.A / 255f; }
                    order[i] = (uint)i;
                }
                data.Add((v, order, MapTextures.Get(part, textures)));
                normals.Add(n);
                if (colors != null) colors.Add(c);
                blend |= (part.Material[SmdPart.Flag] & SmdPart.FlagOpacity) != 0;
            }
            return new Shown { Model = new Model3D("SMD_" + number, data, normals, colors), Revision = revision, Colors = colors != null, Blend = blend };
        }

        private static bool TryGetModel(File_SMD_Group f, ushort id, out Model3D model)
        {
            model = null;
            return !f.IsShared(id) && models.TryGetValue(f.GetBinID(id), out model) && model.meshes.Count > 0;
        }

        /// <summary>True when Drop to ground has a ground in the current mode: the room (normal mode) or the SMD models (Edit Map Mode).</summary>
        public static bool HasGround
        {
            get { return DataBase.SelectedRoom != null || (DataBase.FileSMD != null && models.Count > 0); }
        }

        /// <summary>
        /// Drop to ground for any object: the room mesh in normal mode, the SMD models in Edit Map Mode.
        /// pos and the result are in raw game units (Y of the nearest surface under pos, like Room.DropToGround).
        /// An SMD line never uses itself as ground.
        /// </summary>
        public static float DropToGround(Vector3 pos, Object3D self)
        {
            if (DataBase.SelectedRoom != null) { return DataBase.SelectedRoom.DropToGround(pos); }
            File_SMD_Group f = DataBase.FileSMD;
            if (f == null || models.Count == 0) { return pos.Y; }

            int selfId = (self != null && self.Group == GroupType.SMD) ? self.ObjLineRef : -1;
            float px = pos.X / 100f, pz = pos.Z / 100f;
            float bestY = pos.Y;
            float bestAbs = float.MaxValue;

            foreach (TreeNode node in DataBase.NodeSMD.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(node.GetHashCode())) { continue; }
                ushort id = ((Object3D)node).ObjLineRef;
                if (id == selfId || !f.Lines.ContainsKey(id)) { continue; }
                Model3D model;
                if (!TryGetModel(f, id, out model)) { continue; }

                Vector3 scale = f.GetScale(id);
                Matrix4 rot = f.GetAngle(id);
                Vector3 p = f.GetPosition(id);

                // quick reject: the transformed bounding box must cover pos on X/Z
                Vector3 up = model.UpperBoundary, lo = model.LowerBoundary;
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3((c & 1) == 0 ? lo.X : up.X, (c & 2) == 0 ? lo.Y : up.Y, (c & 4) == 0 ? lo.Z : up.Z);
                    Vector3 w = Vector3.TransformVector(Mul(corner, scale), rot) + p;
                    if (w.X < minX) minX = w.X; if (w.X > maxX) maxX = w.X;
                    if (w.Z < minZ) minZ = w.Z; if (w.Z > maxZ) maxZ = w.Z;
                }
                if (px < minX || px > maxX || pz < minZ || pz > maxZ) { continue; }

                foreach (Model3D.MeshData mesh in model.meshes)
                {
                    float[] v = mesh.vertices;
                    uint[] idx = mesh.indices;
                    for (int t = 0; t + 2 < idx.Length; t += 3)
                    {
                        long i1 = 5L * idx[t], i2 = 5L * idx[t + 1], i3 = 5L * idx[t + 2];
                        if (i1 + 2 >= v.Length || i2 + 2 >= v.Length || i3 + 2 >= v.Length) { continue; }
                        Vector3 a = Vector3.TransformVector(Mul(new Vector3(v[i1], v[i1 + 1], v[i1 + 2]), scale), rot) + p;
                        Vector3 b = Vector3.TransformVector(Mul(new Vector3(v[i2], v[i2 + 1], v[i2 + 2]), scale), rot) + p;
                        Vector3 cc = Vector3.TransformVector(Mul(new Vector3(v[i3], v[i3 + 1], v[i3 + 2]), scale), rot) + p;
                        float y;
                        if (HeightAt(a, b, cc, px, pz, out y))
                        {
                            float yRaw = y * 100f;
                            float abs = Math.Abs(pos.Y - yRaw);
                            if (abs < bestAbs) { bestAbs = abs; bestY = yRaw; }
                        }
                    }
                }
            }
            return bestY;
        }

        /// <summary>See SceneRay.</summary>
        internal static void Raycast(Vector3 origin, Vector3 direction, ICollection<TreeNode> ignore, ref float distance)
        {
            File_SMD_Group f = DataBase.FileSMD;
            if (f == null || models.Count == 0) { return; }
            foreach (TreeNode node in DataBase.NodeSMD.Nodes)
            {
                ushort id = ((Object3D)node).ObjLineRef;
                Model3D model;
                if (DataBase.HiddenNodes.ContainsKey(node.GetHashCode()) || ignore.Contains(node) || !f.Lines.ContainsKey(id) || !TryGetModel(f, id, out model)) { continue; }

                Vector3 scale = f.GetScale(id), p = f.GetPosition(id);
                Matrix4 rot = f.GetAngle(id);
                foreach (Model3D.MeshData mesh in model.meshes)
                {
                    float[] v = mesh.vertices;
                    uint[] idx = mesh.indices;
                    for (int t = 0; t + 2 < idx.Length; t += 3)
                    {
                        long i1 = 5L * idx[t], i2 = 5L * idx[t + 1], i3 = 5L * idx[t + 2];
                        if (i1 + 2 >= v.Length || i2 + 2 >= v.Length || i3 + 2 >= v.Length) { continue; }
                        SceneRay.Triangle(origin, direction,
                            Vector3.TransformVector(Mul(new Vector3(v[i1], v[i1 + 1], v[i1 + 2]), scale), rot) + p,
                            Vector3.TransformVector(Mul(new Vector3(v[i2], v[i2 + 1], v[i2 + 2]), scale), rot) + p,
                            Vector3.TransformVector(Mul(new Vector3(v[i3], v[i3 + 1], v[i3 + 2]), scale), rot) + p, ref distance);
                    }
                }
            }
        }

        private static Vector3 Mul(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X * b.X, a.Y * b.Y, a.Z * b.Z);
        }

        /// <summary>Barycentric height of triangle abc at (x,z); false when (x,z) is outside it (or it is vertical).</summary>
        private static bool HeightAt(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y)
        {
            y = 0f;
            float det = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
            if (Math.Abs(det) < 1e-9f) { return false; }
            float l1 = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / det;
            float l2 = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / det;
            float l3 = 1f - l1 - l2;
            if (l1 < 0f || l2 < 0f || l3 < 0f) { return false; }
            y = l1 * a.Y + l2 * b.Y + l3 * c.Y;
            return true;
        }

        #region Play Type 09 / 0D Motions

        /// <summary>Where a line is drawn: vertex * Scale * Rotation + Position.</summary>
        private struct Drawn
        {
            public Vector3 Scale, Position;
            public Matrix4 Rotation;
        }

        /// <summary>The motion of a model with several bones needs a copy of the model.</summary>
        private sealed class Skinned { public byte[] Bin; public Model3D Model; }

        private static readonly Dictionary<ushort, Drawn> moving = new Dictionary<ushort, Drawn>(); // lines that are not in their place now
        private static readonly Dictionary<ushort, Skinned> skinned = new Dictionary<ushort, Skinned>();
        private static readonly Dictionary<ushort, KeyValuePair<byte[], Class.Anim.SmdAnimator>> animators = new Dictionary<ushort, KeyValuePair<byte[], Class.Anim.SmdAnimator>>();
        private static File_SMD_Group motionsOf;

        private static void ClearMotions()
        {
            moving.Clear();
            animators.Clear();
            foreach (Skinned s in skinned.Values) { try { s.Model.ClearGL(); } catch (Exception) { } }
            skinned.Clear();
            motionsOf = null;
        }

        private static Drawn PlaceOf(File_SMD_Group f, ushort id)
        {
            Drawn place;
            return moving.TryGetValue(id, out place) ? place : new Drawn { Scale = f.GetScale(id), Rotation = f.GetAngle(id), Position = f.GetPosition(id) };
        }

        /// <summary>
        /// The object the room code gets for a work number (SMX ID) is the first line with that number, and with Type 0D the lines
        /// after it that belong to the same group. Line -> work number.
        /// </summary>
        public static Dictionary<ushort, int> WorkNumbers(File_SMD_Group f)
        {
            var result = new Dictionary<ushort, int>();
            var used = new HashSet<int>();
            int group = -1;
            foreach (TreeNode node in DataBase.NodeSMD.Nodes)
            {
                ushort id = ((Object3D)node).ObjLineRef;
                byte[] line;
                if (!f.Lines.TryGetValue(id, out line)) continue;
                int work = line[File_SMD_Group.OffSmx];
                bool first = work < 0xFA && used.Add(work);
                if (group >= 0) result[id] = group;
                else if (first) result[id] = work;
                group = (line[File_SMD_Group.OffType] & File_SMD_Group.TypeChain) != 0 && result.ContainsKey(id) ? result[id] : -1;
            }
            return result;
        }

        /// <summary>How many lines have a motion that can be shown.</summary>
        public static int CountMotions(int room)
        {
            File_SMD_Group f = DataBase.FileSMD;
            if (f == null) return 0;
            Dictionary<ushort, int> works = WorkNumbers(f);
            int count = 0;
            foreach (ushort id in f.Lines.Keys)
            {
                int work;
                SmdMotion.Place place = new SmdMotion.Place();
                if (AnimatorOf(f, id) != null || works.TryGetValue(id, out work) && SmdMotion.HasClips(room, work) || SmdMotion.TrySmx(SmxRecord(f, id), 1, ref place)) count++;
            }
            return count;
        }

        private static byte[] SmxRecord(File_SMD_Group f, ushort id)
        {
            if (DataBase.FileSMX == null) return null;
            var entry = DataBase.FileSMX.Entries.FirstOrDefault(e => e.UseSMXID == f.Lines[id][File_SMD_Group.OffSmx]);
            return entry == null ? null : entry.Raw;
        }

        private static Class.Anim.SmdAnimator AnimatorOf(File_SMD_Group f, ushort id)
        {
            SmdModel model = f.GetModel(id);
            if (model == null || f.Lines[id][File_SMD_Group.OffMotion] == 0xFF) return null;
            KeyValuePair<byte[], Class.Anim.SmdAnimator> known;
            if (animators.TryGetValue(id, out known) && known.Key == model.Bin) return known.Value;
            Class.Anim.SmdAnimator animator = null;
            try
            {
                byte[] motion = f.GetMotion(id);
                SmdMesh mesh = MeshOf(model);
                if (motion != null && mesh != null) animator = new Class.Anim.SmdAnimator(mesh, motion);
            }
            catch (System.IO.InvalidDataException) { }
            catch (ArgumentException) { }
            animators[id] = new KeyValuePair<byte[], Class.Anim.SmdAnimator>(model.Bin, animator);
            return animator;
        }

        private static void UpdateMotions(File_SMD_Group f)
        {
            if (motionsOf != f) { ClearMotions(); motionsOf = f; }
            moving.Clear();
            if (!Globals.PlaySmdMotion || SmdParts.On) return; // Edit Parts works on the model in its place
            int room = (int)MainForm.RoomOfOpenMap();
            double now = SmdMotion.Now;
            Dictionary<ushort, int> works = WorkNumbers(f);
            foreach (ushort id in f.Lines.Keys)
            {
                Vector3 angles = f.GetAngles(id);
                var place = new SmdMotion.Place { Position = f.GetPosition(id) * 100f, Angles = angles, Scale = f.GetScale(id), Part = Matrix4.Identity };
                bool moves = false;

                Class.Anim.SmdAnimator animator = AnimatorOf(f, id);
                Model3D model;
                if (animator != null && TryGetModel(f, id, out model))
                {
                    Vector3 move, turn;
                    Class.Anim.Mat[] bones = animator.At(now, out move, out turn);
                    place.Position += Vector3.TransformVector(move, SmdMotion.Rotation(angles));
                    place.Angles += turn;
                    if (bones.Length == 1) place.Part = Class.Anim.SmdAnimator.ToMatrix4(bones[0]);
                    else if (bones.Length > 1) animator.Skin(MeshOf(f.GetModel(id)), SkinnedModel(f, id), bones);
                    moves = true;
                }
                int work;
                if (works.TryGetValue(id, out work) && SmdMotion.TryRoomCode(room, work, now, ref place)) moves = true;
                else if (SmdMotion.TrySmx(SmxRecord(f, id), now, ref place)) moves = true;
                if (!moves) continue;

                Matrix4 rotation = SmdMotion.Rotation(place.Angles);
                moving[id] = new Drawn
                {
                    Scale = place.Scale,
                    Rotation = place.Part.ClearTranslation() * rotation,
                    Position = (place.Position + Vector3.TransformVector(Mul(place.Part.ExtractTranslation(), place.Scale), rotation)) / 100f
                };
            }
        }

        private static Model3D SkinnedModel(File_SMD_Group f, ushort id)
        {
            byte[] bin = f.GetModel(id).Bin;
            Skinned s;
            if (skinned.TryGetValue(id, out s) && s.Bin == bin)
            {
                Model3D now;
                if (models.TryGetValue(f.GetBinID(id), out now)) s.Model.meshTextureIdGL = now.meshTextureIdGL;
                return s.Model;
            }
            if (s != null) s.Model.ClearGL();
            skinned[id] = s = new Skinned { Bin = bin, Model = Build(MeshOf(f.GetModel(id)), -1, f.TextureLists.Count == 0 ? new List<SmdTexture>() : f.TextureLists[0], 0).Model };
            return s.Model;
        }

        #endregion

        /// <summary>Every frame (GL context current): the model of each visible line.</summary>
        public static void RenderModels(Matrix4 view)
        {
            File_SMD_Group f = DataBase.FileSMD;
            if (f == null || !Globals.RenderFileSMD) { return; }
            try { Refresh(f); }
            catch (Exception ex) { LoadError = ex.Message; }
            if (models.Count == 0) { return; }
            try { UpdateMotions(f); }
            catch (Exception ex) { LoadError = ex.Message; }

            try
            {
                // see-through models last, or they would hide what is behind them
                foreach (TreeNode node in DataBase.NodeSMD.Nodes.Cast<TreeNode>().OrderBy(n => IsBlended(f, ((Object3D)n).ObjLineRef) ? 1 : 0))
                {
                    if (DataBase.HiddenNodes.ContainsKey(node.GetHashCode())) { continue; }
                    ushort id = ((Object3D)node).ObjLineRef;
                    if (!f.Lines.ContainsKey(id)) { continue; }
                    Model3D model;
                    if (!TryGetModel(f, id, out model)) { continue; }

                    DataBase.ShaderObjs.Use();
                    Drawn place = PlaceOf(f, id);
                    DataBase.ShaderObjs.SetVector3("mScale", place.Scale);
                    DataBase.ShaderObjs.SetMatrix4("mRotation", place.Rotation);
                    DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                    DataBase.ShaderObjs.SetVector3("mPosition", place.Position);
                    Class.Re4Lit.LitObjectLighting.ClearContext();
                    bool colors = f.GetModel(id) != null && shown[f.GetModel(id).Bin].Colors;
                    DataBase.ShaderObjs.SetInt("vertexColorOn", colors ? 1 : 0);
                    bool blended = colors || IsBlended(f, id);
                    if (blended) { GL.Enable(EnableCap.Blend); GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha); GL.Enable(EnableCap.AlphaTest); GL.AlphaFunc(AlphaFunction.Greater, 0.02f); }
                    DataBase.ShaderObjs.Start();
                    Model3D rest, part;
                    Matrix4 moved;
                    if (SmdParts.TryGetDragged(id, m => Build(m, -1, f.TextureLists.Count == 0 ? new List<SmdTexture>() : f.TextureLists[0], 0).Model, out rest, out part, out moved))
                    {
                        // Edit Parts: only a piece of the model follows the mouse
                        if (rest.meshes.Count > 0) ModelGroup.RenderModelDirect(rest);
                        DataBase.ShaderObjs.SetMatrix4("view", moved * view);
                        ModelGroup.RenderModelDirect(part);
                        DataBase.ShaderObjs.SetMatrix4("view", view);
                    }
                    else ModelGroup.RenderModelDirect(moving.ContainsKey(id) && skinned.ContainsKey(id) ? skinned[id].Model : model);
                    if (blended) { GL.Disable(EnableCap.Blend); GL.Disable(EnableCap.AlphaTest); }
                }
            }
            catch (Exception) { }
            finally
            {
                DataBase.ShaderObjs.SetInt("vertexColorOn", 0);
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            }
        }

        private static bool IsBlended(File_SMD_Group f, ushort id)
        {
            SmdModel model = f.GetModel(id);
            Shown s;
            return model != null && shown.TryGetValue(model.Bin, out s) && s.Blend;
        }

        /// <summary>
        /// Selection boxes. Visible pass: only the selected lines (and the lines without a model, as a small marker).
        /// Pick pass (toSelect): a solid box over every visible line, colored with the line id and the group id 28.
        /// </summary>
        public static void RenderBoxes(bool toSelect)
        {
            File_SMD_Group f = DataBase.FileSMD;
            if (f == null) { return; }

            foreach (TreeNode node in DataBase.NodeSMD.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(node.GetHashCode())) { continue; }
                ushort id = ((Object3D)node).ObjLineRef;
                if (!f.Lines.ContainsKey(id)) { continue; }

                Model3D model;
                bool hasModel = TryGetModel(f, id, out model);
                bool selected = DataBase.SelectedNodes.ContainsKey(node.GetHashCode());
                if (!toSelect && hasModel && !selected) { continue; }

                Vector3 upper = hasModel ? model.UpperBoundary : markerBox;
                Vector3 lower = hasModel ? model.LowerBoundary : -markerBox;

                Vector4 color;
                if (toSelect)
                {
                    byte[] partColor = BitConverter.GetBytes(id);
                    color = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)28 / 255, 1f);
                }
                else
                {
                    color = selected ? Globals.GL_ColorSelected : Globals.GL_ColorSMD;
                }

                DataBase.ShaderBoundingBox.Use();
                Drawn place = PlaceOf(f, id);
                DataBase.ShaderBoundingBox.SetVector3("mScale", place.Scale);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", place.Rotation);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", place.Position);
                DataBase.ShaderBoundingBox.SetVector4("mColor", color);
                DataBase.ShaderBoundingBox.Start();
                if (toSelect && hasModel && !Globals.UseOldGL) { model.DrawShape(); } // the box of a floor or wall would cover everything in the room
                else if (toSelect) { BoundingBox.draw_solid(upper, lower); }
                else { BoundingBox.draw(upper, lower); }
            }
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
        }
    }
}
