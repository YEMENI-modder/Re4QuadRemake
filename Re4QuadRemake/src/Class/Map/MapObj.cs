using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>
    /// Wavefront OBJ, for Blender and the SMD tools of JADERLINK: same size (game units / 100), same group names (#SMD_000#SMX_000#TYPE_08#BIN_000#)
    /// and the objects where they stand in the room. The name of a material holds its 24 bytes, so that nothing is lost on the way back.
    /// </summary>
    internal static class MapObj
    {
        private const float Size = 100f;
        private static readonly Regex GroupName = new Regex(@"SMD[_ ](\d+)[#_ ]+SMX[_ ](\d+)[#_ ]+TYPE[_ ]([0-9A-F]+)[#_ ]+BIN[_ ](\d+)", RegexOptions.IgnoreCase);
        private static readonly Regex CopyName = new Regex(@"\.\d{3}$");
        private static readonly Regex MaterialName = new Regex(@"^RE4_([0-9A-F]{48})", RegexOptions.IgnoreCase);
        private static readonly Regex PackImage = new Regex(@"([0-9A-F]{8})[\\/]+(\d{4,})\.\w+$", RegexOptions.IgnoreCase);

        #region write

        public static void Export(File_SMD_Group f, IEnumerable<ushort> ids, string path, bool images)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(path)), name = Path.GetFileNameWithoutExtension(path);
            var materials = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            var c = CultureInfo.InvariantCulture;
            Func<float, string> n = v => ((decimal)Math.Round(float.IsNaN(v) || Math.Abs(v) > 1e9f ? 0 : v, 6)).ToString("0.######", c);
            using (var obj = new StreamWriter(path, false, new UTF8Encoding(false)))
            {
                obj.WriteLine("# Re4QuadRemake");
                obj.WriteLine("mtllib " + name + ".mtl");
                int points = 1, normals = 1, uvs = 1;
                foreach (ushort id in ids)
                {
                    SmdMesh mesh = SmdEditor.MeshOf(f.GetModel(id));
                    if (mesh == null) continue;
                    mesh = mesh.Clone();
                    mesh.Transform(MapTools.MatrixOf(f, id));
                    obj.WriteLine(string.Format(c, "g UHDSCENARIO#SMD_{0:D3}#SMX_{1:D3}#TYPE_{2:X2}#BIN_{3:D3}#", id, f.GetByte(id, File_SMD_Group.OffSmx), f.GetByte(id, File_SMD_Group.OffType), f.GetModelNumber(id)));
                    // corners with the same place are one point, or the model would come apart in Blender
                    var point = new Dictionary<string, int>(); var normal = new Dictionary<string, int>(); var uv = new Dictionary<string, int>();
                    var faces = new StringBuilder();
                    Func<Dictionary<string, int>, string, int, int> number = (known, line, first) =>
                    {
                        int i;
                        if (!known.TryGetValue(line, out i)) { known.Add(line, i = first + known.Count); obj.WriteLine(line); }
                        return i;
                    };
                    foreach (SmdPart part in mesh.Parts.Where(p => p.TriangleCount > 0))
                    {
                        string material = "RE4_" + BitConverter.ToString(part.Material).Replace("-", "");
                        materials[material] = part.Material;
                        faces.Append("usemtl ").Append(material).AppendLine();
                        for (int i = 0; i < part.TriangleCount * 3; i++)
                        {
                            SmdVertex v = part.Vertices[i];
                            string p = "v " + n(v.Position.X / Size) + " " + n(v.Position.Y / Size) + " " + n(v.Position.Z / Size);
                            if (mesh.HasColors) p += " " + n(v.R / 255f) + " " + n(v.G / 255f) + " " + n(v.B / 255f) + " " + n(v.A / 255f);
                            if (i % 3 == 0) faces.Append('f');
                            faces.Append(' ').Append(number(point, p, points)).Append('/')
                                .Append(number(uv, "vt " + n(v.UV.X) + " " + n(1f - v.UV.Y), uvs)).Append('/')
                                .Append(number(normal, "vn " + n(v.Normal.X) + " " + n(v.Normal.Y) + " " + n(v.Normal.Z), normals));
                            if (i % 3 == 2) faces.AppendLine();
                        }
                    }
                    obj.Write(faces.ToString());
                    points += point.Count; normals += normal.Count; uvs += uv.Count;
                }
            }

            List<SmdTexture> list = f.TextureLists.Count == 0 ? new List<SmdTexture>() : f.TextureLists[0];
            var written = new HashSet<string>();
            using (var mtl = new StreamWriter(Path.Combine(folder, name + ".mtl"), false, new UTF8Encoding(false)))
            {
                foreach (var pair in materials)
                {
                    byte[] m = pair.Value;
                    mtl.WriteLine("newmtl " + pair.Key);
                    mtl.WriteLine("Ka 1 1 1");
                    mtl.WriteLine("Kd 1 1 1");
                    mtl.WriteLine("Ks 0 0 0");
                    mtl.WriteLine("d 1");
                    Action<string, int> image = (kind, slot) =>
                    {
                        if (m[slot] >= list.Count) return;
                        string file = FileOf(list[m[slot]], folder, images && written.Add(list[m[slot]].ToString()));
                        mtl.WriteLine(kind + " " + file);
                    };
                    image("map_Kd", SmdPart.Diffuse);
                    if ((m[SmdPart.Flag] & SmdPart.FlagOpacity) != 0) image("map_d", SmdPart.Opacity);
                    if ((m[SmdPart.Flag] & SmdPart.FlagBump) != 0) image("map_Bump", SmdPart.Bump);
                    mtl.WriteLine();
                }
            }
        }

        private static string FileOf(SmdTexture texture, string folder, bool write)
        {
            byte[] image = MapTextures.Bytes(texture);
            string name = texture.PackId.ToString("X8") + "/" + texture.ImageId.ToString("D4") + (image == null || TexturePack.IsDds(image) ? ".dds" : ".tga");
            if (write && image != null)
            {
                Directory.CreateDirectory(Path.Combine(folder, texture.PackId.ToString("X8")));
                File.WriteAllBytes(Path.Combine(folder, name), image);
            }
            return name;
        }

        #endregion

        #region read

        /// <summary>One object of the file, in game units and still where it stands.</summary>
        public sealed class Group
        {
            public string Name = "";
            public readonly Dictionary<string, SmdPart> Parts = new Dictionary<string, SmdPart>(); // by material name
            public bool Colors, NoNormals;
            public int TriangleCount { get { return Parts.Values.Sum(p => p.TriangleCount); } }
        }

        internal sealed class ObjMaterial { public string Diffuse, Opacity; }

        /// <summary>The file, read but not yet in the map.</summary>
        public sealed class Model
        {
            public readonly List<Group> Groups = new List<Group>();
            internal readonly Dictionary<string, ObjMaterial> Materials = new Dictionary<string, ObjMaterial>();
            public string Folder;
            /// <summary>Some names are those of the export.</summary>
            public bool HasMapNames { get { return Groups.Any(g => GroupName.IsMatch(g.Name)); } }
        }

        private static float Number(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        public static Model Read(string path, float scale)
        {
            var model = new Model { Folder = Path.GetDirectoryName(Path.GetFullPath(path)) };
            var points = new List<Vector3>(); var colors = new List<uint>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>();
            char[] space = { ' ', '\t' };
            Group group = null;
            string material = "", name = "";
            bool anyColor = false;
            int row = 0;
            foreach (string raw in File.ReadLines(path))
            {
                row++;
                string line = raw.Trim();
                if (line.Length < 2 || line[0] == '#') continue;
                int cut = line.IndexOfAny(space);
                if (cut < 0) { if (line == "g" || line == "o") { group = null; } continue; }
                string word = line.Substring(0, cut), rest = line.Substring(cut + 1).Trim();
                try
                {
                    switch (word)
                    {
                        case "v":
                            string[] t = rest.Split(space, StringSplitOptions.RemoveEmptyEntries);
                            points.Add(new Vector3(Number(t[0]), Number(t[1]), Number(t[2])) * scale);
                            uint color = 0xFFFFFFFF;
                            if (t.Length >= 6)
                            {
                                anyColor = true;
                                color = Byte(t[3]) | (uint)Byte(t[4]) << 8 | (uint)Byte(t[5]) << 16 | (uint)(t.Length > 6 ? Byte(t[6]) : 255) << 24;
                            }
                            colors.Add(color);
                            break;
                        case "vn":
                            t = rest.Split(space, StringSplitOptions.RemoveEmptyEntries);
                            Vector3 normal = new Vector3(Number(t[0]), Number(t[1]), Number(t[2]));
                            normals.Add(normal.LengthSquared > 0 ? normal.Normalized() : Vector3.Zero);
                            break;
                        case "vt":
                            t = rest.Split(space, StringSplitOptions.RemoveEmptyEntries);
                            uvs.Add(new Vector2(Number(t[0]), t.Length > 1 ? 1f - Number(t[1]) : 0f));
                            break;
                        case "o":
                        case "g":
                            // Blender can write "o" and "g" for the same object: the name of the map wins
                            if (group != null && group.TriangleCount == 0 && GroupName.IsMatch(group.Name) && !GroupName.IsMatch(rest)) break;
                            if (group != null && group.TriangleCount == 0) { group.Name = rest; break; }
                            // the groups of an object that has the name of the map
                            if (word == "g" && group != null && GroupName.IsMatch(name) && !GroupName.IsMatch(rest)) break;
                            model.Groups.Add(group = new Group { Name = rest });
                            name = rest;
                            break;
                        case "usemtl": material = rest; break;
                        case "mtllib": ReadMaterials(model, Path.Combine(model.Folder, rest)); break;
                        case "f":
                            if (group == null) model.Groups.Add(group = new Group { Name = name });
                            SmdPart part;
                            if (!group.Parts.TryGetValue(material, out part)) group.Parts.Add(material, part = new SmdPart());
                            SmdVertex[] corners = rest.Split(space, StringSplitOptions.RemoveEmptyEntries).Select(s =>
                            {
                                string[] i = s.Split('/');
                                int p = Index(i[0], points.Count);
                                uint rgba = colors[p];
                                var v = new SmdVertex { Position = points[p], Source = -1, R = (byte)rgba, G = (byte)(rgba >> 8), B = (byte)(rgba >> 16), A = (byte)(rgba >> 24) };
                                if (i.Length > 1 && i[1].Length > 0) v.UV = uvs[Index(i[1], uvs.Count)];
                                if (i.Length > 2 && i[2].Length > 0) v.Normal = normals[Index(i[2], normals.Count)];
                                else group.NoNormals = true;
                                return v;
                            }).ToArray();
                            for (int i = 2; i < corners.Length; i++) { part.Vertices.Add(corners[0]); part.Vertices.Add(corners[i - 1]); part.Vertices.Add(corners[i]); }
                            break;
                    }
                }
                catch (Exception ex) when (ex is FormatException || ex is ArgumentException || ex is IndexOutOfRangeException || ex is OverflowException) { throw new MapException(eLang.MapErrorObjLine, row, line.Length > 60 ? line.Substring(0, 60) : line); }
            }
            model.Groups.RemoveAll(g => g.TriangleCount == 0);
            foreach (Group g in model.Groups) g.Colors = anyColor && g.Parts.Values.Any(p => p.Vertices.Any(v => (v.R & v.G & v.B & v.A) != 255));
            if (model.Groups.Count == 0) throw new MapException(eLang.MapErrorNothingToImport);
            return model;
        }

        private static byte Byte(string s) { return (byte)Math.Max(0, Math.Min(255, Math.Round(Number(s) * 255))); }

        private static int Index(string s, int count)
        {
            int i = int.Parse(s, CultureInfo.InvariantCulture);
            return i < 0 ? count + i : i - 1;
        }

        private static void ReadMaterials(Model model, string path)
        {
            if (!File.Exists(path)) return;
            ObjMaterial now = null;
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                int cut = line.IndexOfAny(new[] { ' ', '\t' });
                if (cut < 0) continue;
                string word = line.Substring(0, cut).ToLowerInvariant(), rest = line.Substring(cut + 1).Trim();
                if (word == "newmtl") model.Materials[rest] = now = new ObjMaterial();
                else if (now != null && word == "map_kd") now.Diffuse = WithoutOptions(rest);
                else if (now != null && word == "map_d") now.Opacity = WithoutOptions(rest);
            }
        }

        /// <summary>"-s 1 1 1 -bm 1 folder/my file.png" -> "folder/my file.png"</summary>
        private static string WithoutOptions(string s)
        {
            while (s.StartsWith("-"))
            {
                Match m = Regex.Match(s, @"^-(?:o|s|t)(?:\s+-?[\d.]+(?:e-?\d+)?){1,3}\s+|^-mm\s+\S+\s+\S+\s+|^-\w+\s+\S+\s+", RegexOptions.IgnoreCase);
                if (!m.Success) break;
                s = s.Substring(m.Length);
            }
            return s;
        }

        public sealed class Result
        {
            public readonly List<Object3D> Added = new List<Object3D>();
            public int Updated, Same;
            public readonly List<string> MissingImages = new List<string>();
        }

        /// <param name="update">Objects with the name of a line of the map go into that line.</param>
        /// <param name="pivotAtObject">New objects get their pivot in the middle of their bottom, otherwise in the origin of the room.</param>
        public static Result Import(File_SMD_Group f, Model model, bool update, bool pivotAtObject)
        {
            MapTools.CheckWritable(f);
            var result = new Result();
            List<Group> news = model.Groups.Where(g => !update || LineOf(f, g) < 0).ToList();
            if (f.Models.Count + news.Count > File_SMD_Group.MaxModels) throw new MapException(eLang.MapErrorTooManyModels, File_SMD_Group.MaxModels, f.Models.Count, news.Count);

            var materials = new Dictionary<string, byte[]>();
            foreach (string name in model.Groups.SelectMany(g => g.Parts.Keys).Distinct().ToList()) materials.Add(name, MaterialOf(f, model, name, result));

            foreach (Group g in model.Groups)
            {
                var mesh = new SmdMesh { HasColors = g.Colors };
                foreach (var pair in g.Parts)
                {
                    byte[] bytes = materials[pair.Key];
                    SmdPart same = mesh.Parts.FirstOrDefault(p => p.Material.SequenceEqual(bytes));
                    if (same == null) mesh.Parts.Add(new SmdPart { Material = (byte[])bytes.Clone(), Vertices = pair.Value.Vertices });
                    else same.Vertices.AddRange(pair.Value.Vertices);
                }
                if (g.NoNormals) mesh.MakeNormals(30);

                int line = news.Contains(g) ? -1 : LineOf(f, g);
                if (line >= 0)
                {
                    ushort id = (ushort)line;
                    mesh.Transform(Matrix4.Invert(MapTools.MatrixOf(f, id)));
                    SmdMesh old = SmdEditor.MeshOf(f.GetModel(id));
                    if (old != null && Same(old, mesh)) { result.Same++; continue; }
                    int number = f.GetModel(id) == null ? MapTools.AddModel(f, mesh) : MapTools.MakeUnique(f, id);
                    f.Lines[id][File_SMD_Group.OffBin] = (byte)number;
                    MapTools.SetMesh(f, number, mesh);
                    result.Updated++;
                    continue;
                }
                Vector3 pivot = Vector3.Zero;
                if (pivotAtObject)
                {
                    Vector3 low, high;
                    mesh.Bounds(out low, out high);
                    pivot = new Vector3((low.X + high.X) / 2, low.Y, (low.Z + high.Z) / 2);
                    mesh.Each(v => { v.Position -= pivot; return v; });
                }
                Object3D node = MapTools.AddObject(f, mesh, pivot);
                Match m = GroupName.Match(g.Name);
                int smx;
                if (m.Success && int.TryParse(m.Groups[2].Value, out smx) && smx < 250) f.Lines[node.ObjLineRef][File_SMD_Group.OffSmx] = (byte)smx;
                result.Added.Add(node);
            }
            return result;
        }

        /// <summary>The line that a group was exported from, -1 when it is a new object (or a copy that Blender named .001).</summary>
        private static int LineOf(File_SMD_Group f, Group g)
        {
            Match m = GroupName.Match(g.Name);
            ushort id;
            int bin;
            if (!m.Success || CopyName.IsMatch(g.Name) || !ushort.TryParse(m.Groups[1].Value, out id) || !int.TryParse(m.Groups[4].Value, out bin)) return -1;
            return f.Lines.ContainsKey(id) && !f.IsShared(id) && f.GetModelNumber(id) == bin ? id : -1;
        }

        /// <summary>Equal but for the digits that a text file loses.</summary>
        private static bool Same(SmdMesh a, SmdMesh b)
        {
            List<SmdPart> x = a.Parts.Where(p => p.TriangleCount > 0).ToList();
            if (a.HasColors && !b.HasColors) b.HasColors = true; // all white: the text says nothing
            if (a.HasColors != b.HasColors || a.TriangleCount != b.TriangleCount) return false;
            foreach (var group in x.GroupBy(p => BitConverter.ToString(p.Material)))
            {
                List<SmdVertex> v = group.SelectMany(p => p.Vertices).ToList();
                SmdPart other = b.Parts.FirstOrDefault(p => BitConverter.ToString(p.Material) == group.Key);
                if (other == null || other.Vertices.Count != v.Count) return false;
                for (int i = 0; i < v.Count; i++)
                {
                    SmdVertex p = v[i], q = other.Vertices[i];
                    float limit = 0.05f + p.Position.Length * 2e-5f;
                    if ((p.Position - q.Position).Length > limit || (p.UV - q.UV).Length > 1e-4f + p.UV.Length * 1e-5f || (p.Normal - q.Normal).Length > 0.02f) return false;
                    if (a.HasColors && (p.R != q.R || p.G != q.G || p.B != q.B || p.A != q.A)) return false;
                }
            }
            return true;
        }

        private static byte[] MaterialOf(File_SMD_Group f, Model model, string name, Result result)
        {
            List<SmdTexture> list = f.TextureLists.Count == 0 ? new List<SmdTexture>() : f.TextureLists[0];
            byte[] bytes = null;
            Match m = MaterialName.Match(name);
            if (m.Success)
            {
                string hex = m.Groups[1].Value;
                bytes = Enumerable.Range(0, SmdPart.MaterialSize).Select(i => Convert.ToByte(hex.Substring(i * 2, 2), 16)).ToArray();
                // from another map: its texture numbers mean nothing here
                if (new SmdPart { Material = bytes }.TextureSlots().Any(s => bytes[s] != SmdPart.NoTexture && bytes[s] >= list.Count)) bytes = null;
            }
            ObjMaterial material;
            if (!model.Materials.TryGetValue(name, out material) || material.Diffuse == null) return bytes ?? SmdPart.NewMaterial(list.Count > 0 ? (byte)0 : SmdPart.NoTexture);

            Match known = PackImage.Match(material.Diffuse);
            if (bytes != null && known.Success && bytes[SmdPart.Diffuse] < list.Count && IsImage(list[bytes[SmdPart.Diffuse]], known)) return bytes; // as it was exported

            byte[] made = bytes ?? SmdPart.NewMaterial(SmdPart.NoTexture);
            // another texture: its bump and specular maps would not fit
            made[SmdPart.Flag] = (byte)(made[SmdPart.Flag] & ~(SmdPart.FlagBump | SmdPart.FlagCustomSpecular));
            made[SmdPart.Bump] = made[SmdPart.CustomSpecular] = SmdPart.NoTexture;
            int at = known.Success ? list.FindIndex(t => IsImage(t, known)) : -1;
            byte[] image = null;
            if (at >= 0) made[SmdPart.Diffuse] = (byte)at;
            else
            {
                string file = Find(model, material.Diffuse);
                if (file == null)
                {
                    result.MissingImages.Add(material.Diffuse);
                    if (made[SmdPart.Diffuse] == SmdPart.NoTexture && list.Count > 0) made[SmdPart.Diffuse] = 0;
                    return made;
                }
                image = ReadImage(file);
                made[SmdPart.Diffuse] = MapTools.AddImage(f, image, SmdTexture.FormatDiffuse);
            }

            made[SmdPart.Flag] = (byte)(made[SmdPart.Flag] & ~SmdPart.FlagOpacity);
            known = PackImage.Match(material.Opacity ?? "");
            at = known.Success ? list.FindIndex(t => IsImage(t, known)) : -1;
            byte[] mask = null;
            if (at < 0)
            {
                string file = material.Opacity == null ? null : Find(model, material.Opacity);
                if (file != null) { byte[] raw = ReadImage(file); mask = TexturePack.OpacityOf(raw) ?? TexturePack.OpacityFromGray(raw); }
                // a picture with transparent pixels needs no extra map; the alpha of a DDS is often something else
                else if (image != null && !material.Diffuse.EndsWith(".dds", StringComparison.OrdinalIgnoreCase)) mask = TexturePack.OpacityOf(image);
            }
            if (at >= 0 || mask != null)
            {
                made[SmdPart.Opacity] = at >= 0 ? (byte)at : MapTools.AddImage(f, mask, SmdTexture.FormatOpacity);
                made[SmdPart.Flag] |= SmdPart.FlagOpacity;
            }
            return made;
        }

        private static byte[] ReadImage(string file)
        {
            try { return TexturePack.FromFile(file); }
            catch (Exception ex) { throw new MapException(eLang.MapErrorImage, file, ex.Message); }
        }

        private static bool IsImage(SmdTexture texture, Match name)
        {
            return texture.PackId.ToString("X8").Equals(name.Groups[1].Value, StringComparison.OrdinalIgnoreCase) && texture.ImageId.ToString("D4") == name.Groups[2].Value;
        }

        private static string Find(Model model, string name)
        {
            name = name.Replace('\\', '/').Trim('"');
            try
            {
                foreach (string path in new[] { name, Path.Combine(model.Folder, name), Path.Combine(model.Folder, name.Split('/').Last()) }) if (File.Exists(path)) return path;
            }
            catch (ArgumentException) { }
            return null;
        }

        #endregion
    }
}
