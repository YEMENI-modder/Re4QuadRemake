using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>Something that cannot be done, with a text for the user.</summary>
    public sealed class MapException : Exception
    {
        public MapException(eLang text, params object[] values) : base(string.Format(Lang.GetText(text), values)) { }
    }

    /// <summary>
    /// Changes of the open SMD that a map needs besides moving the lines. Every method checks first and changes afterwards, so a refused one leaves
    /// the file as it was. The caller wraps it in UndoManager.Track. Positions are in game units (1000 = 1 meter).
    /// </summary>
    internal static class MapTools
    {
        public const float Meter = 1000f;

        public static File_SMD_Group File { get { return DataBase.FileSMD; } }

        #region lines and models

        /// <summary>From the model to the room, in game units.</summary>
        public static Matrix4 MatrixOf(File_SMD_Group f, ushort id)
        {
            return Matrix4.CreateScale(f.GetScale(id)) * f.GetAngle(id) * Matrix4.CreateTranslation(f.GetPosition(id) * 100f);
        }

        public static IEnumerable<ushort> UsersOf(File_SMD_Group f, int model)
        {
            return f.Lines.Keys.Where(id => !f.IsShared(id) && f.GetModelNumber(id) == model).ToList();
        }

        /// <summary>The model of a line. Refuses lines that have none.</summary>
        public static SmdMesh MeshOf(File_SMD_Group f, ushort id)
        {
            if (f.IsShared(id)) throw new MapException(eLang.MapErrorShared, id);
            SmdMesh mesh = SmdEditor.MeshOf(f.GetModel(id));
            if (mesh == null) throw new MapException(eLang.MapErrorNoModel, id, f.GetModelNumber(id));
            return mesh;
        }

        /// <summary>Needed before a change that makes the file be written new.</summary>
        public static void CheckWritable(File_SMD_Group f)
        {
            if (f == null) throw new MapException(eLang.MapErrorNoFile);
            if (f.HasMotions) throw new MapException(eLang.MapErrorMotions);
            if (f.Damaged) throw new MapException(eLang.MapErrorDamaged);
        }

        private static void CheckRoom(File_SMD_Group f, int newModels)
        {
            if (f.Models.Count + newModels > File_SMD_Group.MaxModels) throw new MapException(eLang.MapErrorTooManyModels, File_SMD_Group.MaxModels, f.Models.Count, newModels);
        }

        private static byte[] Bytes(SmdMesh mesh)
        {
            try { return mesh.Encode(); }
            catch (NotSupportedException) { throw new MapException(eLang.MapErrorFixedModel); }
        }

        public static void SetMesh(File_SMD_Group f, int model, SmdMesh mesh)
        {
            CheckWritable(f);
            f.Models[model].Bin = Bytes(mesh);
            f.ModelsChanged = true;
        }

        public static int AddModel(File_SMD_Group f, SmdMesh mesh)
        {
            CheckWritable(f);
            CheckRoom(f, 1);
            f.Models.Add(new SmdModel { Bin = Bytes(mesh) });
            f.ModelsChanged = true;
            return f.Models.Count - 1;
        }

        /// <summary>New line at the end of the file and of the tree.</summary>
        /// <param name="position">Null = the one of "like".</param>
        /// <param name="like">Line whose other values are copied, or null.</param>
        public static Object3D AddLine(File_SMD_Group f, int model, Vector3? position, byte[] like = null)
        {
            ushort id = f.ChangeAmountMethods.AddNewLineID();
            if (like != null)
            {
                byte[] line = (byte[])like.Clone();
                // only one object can be the one that the program of the game moves
                if ((line[File_SMD_Group.OffType] & File_SMD_Group.TypeScripted) != 0) { line[File_SMD_Group.OffType] = 8; line[File_SMD_Group.OffSmx] = 0xFE; }
                f.Lines[id] = line;
            }
            f.Lines[id][File_SMD_Group.OffBin] = (byte)model;
            if (position.HasValue) { f.SetFloat(id, 0, position.Value.X); f.SetFloat(id, 4, position.Value.Y); f.SetFloat(id, 8, position.Value.Z); }
            Object3D node = Object3D.CreateNewInstance(GroupType.SMD, id);
            DataBase.NodeSMD.Nodes.Add(node);
            return node;
        }

        /// <summary>A copy that uses the same model.</summary>
        public static Object3D Duplicate(File_SMD_Group f, ushort id) { return AddLine(f, f.GetModelNumber(id), null, f.Lines[id]); }

        public static Object3D AddObject(File_SMD_Group f, SmdMesh mesh, Vector3 position)
        {
            return AddLine(f, AddModel(f, mesh), position);
        }

        /// <summary>Gives the line a model of its own when others use the same one. Returns the number of the model.</summary>
        public static int MakeUnique(File_SMD_Group f, ushort id)
        {
            CheckWritable(f);
            MeshOf(f, id);
            int model = f.GetModelNumber(id);
            if (UsersOf(f, model).Count() < 2) return model;
            CheckRoom(f, 1);
            f.Models.Add(new SmdModel { Bin = f.Models[model].Bin });
            f.Lines[id][File_SMD_Group.OffBin] = (byte)(f.Models.Count - 1);
            f.ModelsChanged = true;
            return f.Models.Count - 1;
        }

        public static void RemoveLine(File_SMD_Group f, ushort id)
        {
            f.ChangeAmountMethods.RemoveLineID(id);
            Object3D node = DataBase.NodeSMD.Nodes.Cast<Object3D>().FirstOrDefault(n => n.ObjLineRef == id);
            if (node != null) node.Remove();
        }

        #endregion

        #region shape and pivot

        /// <summary>Moves the point that the line stands on and turns around, without moving the object in the room (nor the other lines with this model).</summary>
        public static void SetPivot(File_SMD_Group f, ushort id, Vector3 local)
        {
            CheckWritable(f);
            SmdMesh mesh = MeshOf(f, id).Clone();
            int model = f.GetModelNumber(id);
            mesh.Each(v => { v.Position -= local; return v; });
            SetMesh(f, model, mesh);
            foreach (ushort user in UsersOf(f, model))
            {
                Vector3 p = Vector3.TransformPosition(local, MatrixOf(f, user));
                f.SetFloat(user, 0, p.X); f.SetFloat(user, 4, p.Y); f.SetFloat(user, 8, p.Z);
            }
        }

        /// <summary>Puts rotation and scale of the line into its model; the line then has rotation 0 and scale 1 and looks the same.</summary>
        public static void ApplyTransform(File_SMD_Group f, ushort id)
        {
            CheckWritable(f);
            SmdMesh mesh = MeshOf(f, id).Clone();
            mesh.Transform(Matrix4.CreateScale(f.GetScale(id)) * f.GetAngle(id));
            byte[] bin = Bytes(mesh);
            f.Models[MakeUnique(f, id)].Bin = bin;
            f.ModelsChanged = true;
            for (int i = 0; i < 3; i++) { f.SetFloat(id, 0x0C + i * 4, 0f); f.SetFloat(id, 0x18 + i * 4, 1f); }
        }

        /// <summary>Splits an object; the first piece stays in the line. Returns the lines of the others.</summary>
        public static List<Object3D> Separate(File_SMD_Group f, ushort id, bool byMaterial)
        {
            CheckWritable(f);
            SmdMesh mesh = MeshOf(f, id);
            List<SmdMesh> pieces = byMaterial ? mesh.ByMaterial() : mesh.LooseParts();
            if (pieces.Count < 2) throw new MapException(eLang.MapErrorOnePiece, id);
            CheckRoom(f, pieces.Count);
            List<byte[]> bins = pieces.Select(Bytes).ToList();
            f.Models[MakeUnique(f, id)].Bin = bins[0];
            f.ModelsChanged = true;
            byte[] line = f.Lines[id];
            var added = new List<Object3D>();
            foreach (byte[] bin in bins.Skip(1))
            {
                f.Models.Add(new SmdModel { Bin = bin });
                added.Add(AddLine(f, f.Models.Count - 1, null, line));
            }
            return added;
        }

        /// <summary>Makes one object of several, in the line of the first one.</summary>
        public static void Join(File_SMD_Group f, IList<ushort> ids)
        {
            CheckWritable(f);
            if (ids.Count < 2) throw new MapException(eLang.MapErrorJoinTwo);
            foreach (ushort id in ids.Skip(1)) if (f.IsScripted(id)) throw new MapException(eLang.MapErrorScripted, id);
            SmdMesh all = MeshOf(f, ids[0]).Clone();
            Matrix4 back = Matrix4.Invert(MatrixOf(f, ids[0]));
            foreach (ushort id in ids.Skip(1))
            {
                SmdMesh mesh = MeshOf(f, id).Clone();
                mesh.Transform(MatrixOf(f, id) * back);
                all.Add(mesh);
            }
            byte[] bin = Bytes(all);
            f.Models[MakeUnique(f, ids[0])].Bin = bin;
            f.ModelsChanged = true;
            foreach (ushort id in ids.Skip(1)) RemoveLine(f, id);
        }

        /// <summary>Removes every line but those that the program of the game needs (it stops when they are missing).</summary>
        public static int KeepOnlyScripted(File_SMD_Group f)
        {
            List<ushort> order = DataBase.NodeSMD.Nodes.Cast<Object3D>().Select(n => n.ObjLineRef).ToList();
            var keep = new HashSet<ushort>();
            for (int i = 0; i < order.Count; i++)
            {
                if (!f.IsScripted(order[i])) continue;
                // a chain: the next line belongs to this one
                int j = i;
                keep.Add(order[j]);
                while (j + 1 < order.Count && (f.GetByte(order[j], File_SMD_Group.OffType) & File_SMD_Group.TypeChain) != 0) keep.Add(order[++j]);
            }
            List<ushort> gone = order.Where(id => !keep.Contains(id)).ToList();
            foreach (ushort id in gone) RemoveLine(f, id);
            return gone.Count;
        }

        #endregion

        #region textures

        private static string sharedOf;
        private static int shared;

        /// <summary>
        /// Textures of the second SMD of the room (r105_004.SMD -> the next number in the same folder): the game puts them into the same
        /// 248 places as those of the map. -1 when the file is not there.
        /// </summary>
        public static int SharedTextures()
        {
            string path = Globals.FilePathSMD ?? "";
            if (path == sharedOf) return shared;
            sharedOf = path;
            shared = -1;
            try
            {
                var own = Regex.Match(System.IO.Path.GetFileNameWithoutExtension(path), @"^(.*?)(\d+)$");
                string folder = System.IO.Path.GetDirectoryName(path);
                if (!own.Success || string.IsNullOrEmpty(folder)) return shared;
                string next = System.IO.Directory.GetFiles(folder)
                    .Where(p => p.EndsWith(".SMD", StringComparison.OrdinalIgnoreCase))
                    .Select(p => new { Path = p, Name = Regex.Match(System.IO.Path.GetFileNameWithoutExtension(p), @"^(.*?)(\d+)$") })
                    .Where(p => p.Name.Success && p.Name.Groups[1].Value.Equals(own.Groups[1].Value, StringComparison.OrdinalIgnoreCase) && long.Parse(p.Name.Groups[2].Value) > long.Parse(own.Groups[2].Value))
                    .OrderBy(p => long.Parse(p.Name.Groups[2].Value)).Select(p => p.Path).FirstOrDefault();
                if (next == null) return shared;
                using (var stream = System.IO.File.OpenRead(next))
                {
                    File_SMD_Group other = File_SMD_Group.Load(stream, new System.IO.FileInfo(next));
                    if (other != null && other.TextureLists.Count > 0) shared = other.TextureLists[0].Count;
                }
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OverflowException) { }
            return shared;
        }

        /// <summary>Number of a texture in the list of the materials; it is added when it is not there.</summary>
        public static byte TextureNumber(File_SMD_Group f, SmdTexture texture)
        {
            CheckWritable(f);
            if (f.TextureLists.Count == 0) f.TextureLists.Add(new List<SmdTexture>());
            List<SmdTexture> list = f.TextureLists[0];
            int at = list.FindIndex(t => t.PackId == texture.PackId && t.ImageId == texture.ImageId && t.Format == texture.Format);
            if (at >= 0) return (byte)at;
            int most = File_SMD_Group.MaxTextures - Math.Max(0, SharedTextures());
            if (list.Count >= most) throw new MapException(eLang.MapErrorTooManyTextures, most);
            list.Add(texture);
            f.ModelsChanged = true;
            return (byte)(list.Count - 1);
        }

        /// <summary>Puts an image into the pack of the map and into the list of the materials.</summary>
        public static byte AddImage(File_SMD_Group f, byte[] image, uint format)
        {
            TexturePack pack = EditablePack(f);
            int before = pack.Images.Count, number = pack.Add(image);
            if (pack.Images.Count != before) MapTextures.Forget();
            System.Drawing.Size size = TexturePack.SizeOf(image);
            return TextureNumber(f, new SmdTexture { PackId = pack.Id, ImageId = (uint)number, Format = format, Width = (ushort)size.Width, Height = (ushort)size.Height });
        }

        /// <summary>The pack that new images of this map go into: the open one, the one in the folder of the game, or a new one for a map that has no textures.</summary>
        public static TexturePack EditablePack(File_SMD_Group f)
        {
            uint id = f.MainPackId;
            if (MapTextures.Pack != null && (MapTextures.Pack.Id == id || !f.TextureLists.Any(l => l.Count > 0))) return MapTextures.Pack;
            if (MapTextures.Pack != null && MapTextures.Pack.Changed) throw new MapException(eLang.MapErrorOtherPack, MapTextures.Pack.Id.ToString("X8"), id.ToString("X8"));
            TexturePack pack = OpenMaps.WaitingPack(id);
            if (pack != null) { MapTextures.SetPack(pack); return pack; }
            string path = ItmModels.ResolveImagePackHDFile(id);
            if (path != null)
            {
                try { pack = TexturePack.Load(path); }
                catch (Exception ex) { throw new MapException(eLang.MapErrorPackRead, path, ex.Message); }
            }
            else
            {
                if (f.TextureLists.Any(l => l.Any(t => t.PackId == id))) throw new MapException(eLang.MapErrorPackMissing, TexturePack.FileName(id));
                pack = new TexturePack { Id = id };
            }
            MapTextures.SetPack(pack);
            return pack;
        }

        #endregion

        #region collision

        /// <summary>Collision faces for objects: their own triangles, or a box around each one.</summary>
        public static int AddCollision(File_SMD_Group f, IEnumerable<ushort> ids, bool eat, bool box, byte blue, byte green, byte red)
        {
            File_Collision_Group target = eat ? DataBase.FileEAT : DataBase.FileSAT;
            NewAge_Collision_NodeGroup nodes = eat ? DataBase.NodeEAT : DataBase.NodeSAT;
            var corners = new List<Vector3>();
            foreach (ushort id in ids)
            {
                SmdMesh mesh = MeshOf(f, id).Clone();
                if (box)
                {
                    Vector3 low, high;
                    mesh.Bounds(out low, out high);
                    mesh = MapShapes.Make(MapShape.Box, high.X - low.X, high.Y - low.Y, high.Z - low.Z, 1, Meter, 0);
                    mesh.Transform(Matrix4.CreateTranslation((low.X + high.X) / 2, low.Y, (low.Z + high.Z) / 2));
                }
                mesh.Transform(MatrixOf(f, id));
                foreach (SmdPart part in mesh.Parts)
                {
                    for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                    {
                        if (SmdMesh.FaceNormal(part, i).Length < 0.01f) continue; // no area
                        for (int c = 0; c < 3; c++) corners.Add(part.Vertices[i + c].Position);
                    }
                }
            }
            int count = corners.Count / 3;
            // the file has 16 bit counts, also for the edges (up to 3 for each face)
            const int most = ushort.MaxValue / 3;
            if (count + target.Lines.Count > most) throw new MapException(eLang.MapErrorTooMuchCollision, count + target.Lines.Count, most);
            var added = new List<System.Windows.Forms.TreeNode>();
            for (int i = 0; i < count; i++)
            {
                ushort id = target.ChangeAmountMethods.AddNewLineID();
                Vector3 a = corners[i * 3], b = corners[i * 3 + 1], c = corners[i * 3 + 2];
                target.SetVertex(id, File_Collision_Group.OffA, a);
                target.SetVertex(id, File_Collision_Group.OffB, b);
                target.SetVertex(id, File_Collision_Group.OffC, c);
                target.SetVertex(id, File_Collision_Group.OffN, File_Collision_Group.NormalFromWinding(a, b, c));
                target.SetByte(id, File_Collision_Group.OffBlue, blue);
                target.SetByte(id, File_Collision_Group.OffGreen, green);
                target.SetByte(id, File_Collision_Group.OffRed, red);
                added.Add(Object3D.CreateNewInstance(eat ? GroupType.EAT : GroupType.SAT, id));
            }
            nodes.Nodes.AddRange(added.ToArray());
            return count;
        }

        #endregion

        #region other maps

        /// <summary>
        /// Copies the lines of another file with their models and textures. All of them get the next free numbers of this map:
        /// line and BIN at the end, images at the end of the pack and of the TPL. The SMX ID is always 254 (no entry): the code of the
        /// room finds objects by that number, so a new number could be one it means something else with.
        /// </summary>
        /// <param name="ownPack">Images go into the pack of this map, otherwise the materials keep using the pack of the other one.</param>
        /// <param name="otherPack">Open pack of the other map, or null to take the one in the folder of the game.</param>
        public static List<Object3D> ImportFrom(File_SMD_Group f, File_SMD_Group other, IEnumerable<ushort> ids, bool ownPack, TexturePack otherPack = null)
        {
            CheckWritable(f);
            var wanted = ids.Where(id => other.GetModel(id) != null).ToList();
            var meshes = new Dictionary<int, SmdMesh>();
            var lists = new Dictionary<int, List<SmdTexture>>();
            foreach (ushort id in wanted)
            {
                int n = other.GetModelNumber(id);
                if (meshes.ContainsKey(n)) continue;
                meshes.Add(n, MeshOf(other, id));
                lists.Add(n, other.GetTextures(id));
            }
            if (meshes.Count == 0) throw new MapException(eLang.MapErrorNothingToImport);
            CheckRoom(f, meshes.Count);

            // textures first: they can be refused
            var used = new List<SmdTexture>();
            foreach (var pair in meshes)
            {
                List<SmdTexture> list = lists[pair.Key];
                foreach (int n in pair.Value.Parts.SelectMany(p => p.TextureSlots().Select(s => (int)p.Material[s])).Where(n => n < list.Count).Distinct().OrderBy(n => n)) if (!used.Contains(list[n])) used.Add(list[n]);
            }
            TexturePack mine = ownPack ? EditablePack(f) : null;
            var now = new Dictionary<SmdTexture, SmdTexture>();
            var numbers = new Dictionary<SmdTexture, byte>();
            int images = mine == null ? 0 : mine.Images.Count;
            foreach (SmdTexture texture in used)
            {
                SmdTexture copy = texture.Clone();
                if (mine != null)
                {
                    TexturePack from = otherPack != null && otherPack.Id == texture.PackId ? otherPack : MapTextures.PackOf(texture.PackId);
                    if (from == null) throw new MapException(eLang.MapErrorPackMissing, TexturePack.FileName(texture.PackId));
                    TexturePack.Entry image = from == mine || texture.ImageId >= from.Images.Count ? null : from.Images[(int)texture.ImageId];
                    if (image != null)
                    {
                        copy.ImageId = (uint)mine.Add(image.Read());
                        copy.PackId = mine.Id;
                    }
                }
                now.Add(texture, copy);
            }
            if (mine != null && mine.Images.Count != images) MapTextures.Forget();
            foreach (var pair in now) numbers.Add(pair.Key, TextureNumber(f, pair.Value));

            var models = new Dictionary<int, int>();
            foreach (var pair in meshes)
            {
                SmdMesh mesh = pair.Value.Clone();
                List<SmdTexture> list = lists[pair.Key];
                foreach (SmdPart part in mesh.Parts)
                {
                    foreach (int slot in part.TextureSlots().ToList()) if (part.Material[slot] < list.Count) part.Material[slot] = numbers[list[part.Material[slot]]];
                }
                models.Add(pair.Key, AddModel(f, mesh));
            }
            var added = new List<Object3D>();
            foreach (ushort id in wanted)
            {
                byte[] line = (byte[])other.Lines[id].Clone();
                line[File_SMD_Group.OffTpl] = 0;
                line[File_SMD_Group.OffMotion] = 0xFF;
                line[File_SMD_Group.OffSmx] = File_SMD_Group.NoSmx;
                line[File_SMD_Group.OffType] = 8;
                added.Add(AddLine(f, models[other.GetModelNumber(id)], null, line));
            }
            return added;
        }

        /// <summary>Takes lines out of the open map. Their models and textures stay until Clean Map.</summary>
        public static void RemoveLines(File_SMD_Group f, IEnumerable<ushort> ids) { foreach (ushort id in ids.ToList()) RemoveLine(f, id); }

        #endregion
    }
}
