using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>One corner of a triangle, in the units of the BIN.</summary>
    public struct SmdVertex
    {
        public Vector3 Position;
        /// <summary>Length 1, or zero when the model has none.</summary>
        public Vector3 Normal;
        public Vector2 UV;
        public byte R, G, B, A;
        public ushort Weight;
        /// <summary>Index in the BIN it was read from, -1 for a new one.</summary>
        public int Source;
    }

    /// <summary>One material of a model with its triangles (three vertices each).</summary>
    public sealed class SmdPart
    {
        public const int MaterialSize = 24;
        // offsets inside Material
        public const int Flag = 11, Diffuse = 12, Bump = 13, Opacity = 14, Specular = 15, SpecularR = 16, SpecularG = 17, SpecularB = 18, SpecularScale = 21, CustomSpecular = 23;
        public const byte FlagBump = 0x01, FlagSpecular = 0x02, FlagOpacity = 0x04, FlagCustomSpecular = 0x10, NoTexture = 0xFF;

        public byte[] Material = NewMaterial(NoTexture);
        public List<SmdVertex> Vertices = new List<SmdVertex>();

        public int TriangleCount { get { return Vertices.Count / 3; } }

        public static byte[] NewMaterial(byte diffuse)
        {
            byte[] m = new byte[MaterialSize];
            m[Diffuse] = diffuse;
            m[Bump] = m[Opacity] = m[Specular] = m[CustomSpecular] = NoTexture;
            return m;
        }

        public SmdPart Clone() { return new SmdPart { Material = (byte[])Material.Clone(), Vertices = new List<SmdVertex>(Vertices) }; }

        /// <summary>Every place of the material that holds a number of a TPL texture and is in use.</summary>
        public IEnumerable<int> TextureSlots()
        {
            yield return Diffuse;
            if ((Material[Flag] & FlagBump) != 0) yield return Bump;
            if ((Material[Flag] & FlagOpacity) != 0) yield return Opacity;
            if ((Material[Flag] & FlagCustomSpecular) != 0) yield return CustomSpecular;
        }
    }

    /// <summary>
    /// A BIN model of the UHD game that can be changed. Encode writes only the changed values into the original bytes when the triangles
    /// are still the same ones, and builds a new file otherwise (layout of the SMD tools: bones, weights, positions, normals, colors, UV, materials).
    /// </summary>
    public sealed class SmdMesh
    {
        private const float NormalLength = 545460800000f; // what the files have together with the flag 0x2000
        private const int HeaderSize = 0x60;
        private const ushort FlagColors = 0x4000, FlagsNew = 0xA000;
        private const int MaxInList = 65532; // vertices of one triangle list: 16 bit, divisible by 3

        public List<SmdPart> Parts = new List<SmdPart>();
        public bool HasColors;

        private byte[] source;   // null = new model
        private byte[] bones;    // 16 bytes each
        private byte[] weights;  // 8 bytes each

        public byte[] BoneBytes { get { return bones; } }
        public byte[] WeightBytes { get { return weights; } }

        public SmdMesh()
        {
            bones = new byte[16]; bones[1] = 0xFF;
            weights = new byte[] { 0, 0, 0, 1, 100, 0, 0, 0 };
        }

        public int TriangleCount { get { return Parts.Sum(p => p.TriangleCount); } }

        public SmdMesh Clone()
        {
            var copy = (SmdMesh)MemberwiseClone();
            copy.Parts = Parts.Select(p => p.Clone()).ToList();
            return copy;
        }

        #region read

        private static uint U32(byte[] b, int at) { return BitConverter.ToUInt32(b, at); }
        private static ushort U16(byte[] b, int at) { return BitConverter.ToUInt16(b, at); }
        private static float F(byte[] b, long at) { return BitConverter.ToSingle(b, checked((int)at)); }

        /// <summary>Null when these bytes are not a model of the PC game.</summary>
        public static SmdMesh Decode(byte[] bin)
        {
            int end;
            return Decode(bin, 0, out end);
        }

        /// <param name="end">Where the model ends (rounded up to 16), -1 when it has data of an unknown size.</param>
        public static SmdMesh Decode(byte[] file, int start, out int end)
        {
            end = -1;
            if (start < 0 || start + 0x40 > file.Length) return null;
            uint header = U32(file, start);
            if (header != 0x60 && header != 0x50 && header != 0x40) return null;
            try { return Read(file, start, out end); }
            catch (Exception ex) when (ex is ArgumentException || ex is IndexOutOfRangeException || ex is OverflowException) { end = -1; return null; }
        }

        private static SmdMesh Read(byte[] file, int start, out int end)
        {
            var mesh = new SmdMesh();
            int colorAt = (int)U32(file, start + 0x0C), uvAt = (int)U32(file, start + 0x10), weightAt = (int)U32(file, start + 0x14);
            int weightCount = Math.Max((int)file[start + 0x18], (int)U16(file, start + 0x2A)), boneCount = file[start + 0x19], materials = U16(file, start + 0x1A);
            int materialAt = (int)U32(file, start + 0x1C), positionAt = (int)U32(file, start + 0x30), normalAt = (int)U32(file, start + 0x34);
            bool longHeader = U32(file, start) >= 0x50;
            int indexAt = longHeader ? (int)U32(file, start + 0x48) : 0, index2At = longHeader ? (int)U32(file, start + 0x4C) : 0;
            mesh.HasColors = (U16(file, start + 0x22) & FlagColors) != 0 && colorAt != 0;

            int boneAt = (int)U32(file, start);
            mesh.bones = Slice(file, start + boneAt, boneCount * 16);
            if (weightAt != 0 && weightCount > 0 && weightCount <= 255) mesh.weights = Slice(file, start + weightAt, weightCount * 8);

            int next = 0; // vertices are not shared: the order of the triangles is the order of the lists
            int at = start + materialAt;
            for (int m = 0; m < materials; m++)
            {
                var part = new SmdPart { Material = Slice(file, at, SmdPart.MaterialSize) };
                int size = checked((int)U32(file, at + 24)), strips = checked((int)U32(file, at + 32)), strip = at + 36;
                var corners = new List<int>();
                for (int s = 0; s < strips; s++, strip += 4)
                {
                    int kind = U16(file, strip), count = U16(file, strip + 2);
                    AddTriangles(corners, kind, count, next);
                    next += count;
                }
                foreach (int i in corners) part.Vertices.Add(new SmdVertex { Source = i });
                mesh.Parts.Add(part);
                at += 32 + size;
            }

            long last = at;
            foreach (SmdPart part in mesh.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    int n = part.Vertices[i].Source;
                    var v = new SmdVertex { Source = n, A = 255, R = 255, G = 255, B = 255 };
                    long p = (long)start + positionAt + n * 12L;
                    v.Position = new Vector3(F(file, p), F(file, p + 4), F(file, p + 8));
                    p = (long)start + normalAt + n * 12L;
                    v.Normal = Unit(new Vector3d(F(file, p), F(file, p + 4), F(file, p + 8)));
                    p = (long)start + uvAt + n * 8L;
                    v.UV = new Vector2(F(file, p), F(file, p + 4));
                    if (mesh.HasColors)
                    {
                        p = (long)start + colorAt + n * 4L;
                        v.A = file[p]; v.R = file[p + 1]; v.G = file[p + 2]; v.B = file[p + 3];
                    }
                    if (indexAt != 0) v.Weight = U16(file, checked(start + indexAt + n * 2));
                    part.Vertices[i] = v;
                }
            }

            Action<int, long> grow = (offset, size) => { if (offset != 0) last = Math.Max(last, (long)start + offset + size); };
            grow(positionAt, next * 12L); grow(normalAt, next * 12L); grow(uvAt, next * 8L); grow(colorAt, next * 4L);
            grow(indexAt, next * 2L); grow(index2At, next * 2L); grow(weightAt, weightCount * (weightCount > 255 ? 12L : 8L)); grow(boneAt, boneCount * 16L);
            if (longHeader)
            {
                int pairs = (int)U32(file, start + 0x40), adjacent = (int)U32(file, start + 0x44);
                if (pairs != 0) grow(pairs, 4 + U32(file, start + pairs) * 8L);
                if (adjacent != 0)
                {
                    int a = start + adjacent;
                    grow(adjacent, 4 + (long)(file[a] << 24 | file[a + 1] << 16 | file[a + 2] << 8 | file[a + 3]) * 2);
                }
            }
            last = start + (last - start + 15) / 16 * 16;
            if (last > file.Length) last = file.Length;
            end = U32(file, start + 0x2C) != 0 ? -1 : (int)last; // the size of the morph data is not known
            mesh.source = null;
            return mesh;
        }

        /// <summary>Remembers the bytes the model came from, so that Encode can keep them.</summary>
        internal SmdMesh From(byte[] bin) { source = bin; return this; }

        private static byte[] Slice(byte[] file, int at, int size)
        {
            byte[] b = new byte[size];
            Array.Copy(file, at, b, 0, size);
            return b;
        }

        private static Vector3 Unit(Vector3d v)
        {
            double length = v.Length;
            return length > 0 && !double.IsNaN(length) && !double.IsInfinity(length) ? new Vector3((float)(v.X / length), (float)(v.Y / length), (float)(v.Z / length)) : Vector3.Zero;
        }

        private static void AddTriangles(List<int> corners, int kind, int count, int a)
        {
            Action<int, int, int> add = (x, y, z) => { corners.Add(a + x); corners.Add(a + y); corners.Add(a + z); };
            if (kind == 5) { for (int i = 0; i + 2 < count; i += 3) add(i, i + 1, i + 2); }
            else if (kind == 6)
            {
                for (int i = 0; i + 2 < count; i++) { if ((i & 1) == 0) add(i, i + 1, i + 2); else add(i + 2, i + 1, i); }
            }
            else if (kind == 7) { for (int i = 2; i < count; i++) add(0, i - 1, i); }
            else if (kind == 8) { for (int i = 0; i + 3 < count; i += 4) { add(i, i + 1, i + 2); add(i, i + 2, i + 3); } }
        }

        #endregion

        #region write

        /// <summary>False: the shape of this model can only be kept as it is (morphs, or bones in a form that is not known). UV, colors and materials can still change.</summary>
        public bool CanRebuild
        {
            get
            {
                if (source == null) return true;
                bool longHeader = U32(source, 0) >= 0x50;
                return U32(source, 0x2C) == 0 && U16(source, 0x2A) <= 255 && !(longHeader && (U32(source, 0x40) != 0 || U32(source, 0x44) != 0));
            }
        }

        public byte[] Encode()
        {
            byte[] patched = source == null ? null : Patch();
            if (patched != null) return patched;
            if (!CanRebuild) throw new NotSupportedException();
            return Build();
        }

        /// <summary>The original bytes with the new values. Null when the triangles changed, or when two triangles want different values for a corner they share in the file.</summary>
        private byte[] Patch()
        {
            SmdMesh old = Decode(source);
            if (old == null || old.Parts.Count != Parts.Count) return null;
            int colorAt = (int)U32(source, 0x0C);
            if (HasColors && colorAt == 0) return null;

            byte[] bin = (byte[])source.Clone();
            int uvAt = (int)U32(bin, 0x10), positionAt = (int)U32(bin, 0x30), normalAt = (int)U32(bin, 0x34), material = (int)U32(bin, 0x1C);
            var seen = new Dictionary<int, SmdVertex>();
            for (int p = 0; p < Parts.Count; p++)
            {
                List<SmdVertex> now = Parts[p].Vertices, before = old.Parts[p].Vertices;
                if (now.Count != before.Count) return null;
                Parts[p].Material.CopyTo(bin, material);
                material += 32 + (int)U32(bin, material + 24);
                for (int i = 0; i < now.Count; i++)
                {
                    SmdVertex v = now[i], o = before[i];
                    if (v.Source != o.Source || v.Weight != o.Weight) return null;
                    SmdVertex other;
                    if (seen.TryGetValue(v.Source, out other)) { if (!Same(v, other)) return null; continue; }
                    seen.Add(v.Source, v);
                    if (v.Position != o.Position) Put(bin, positionAt + v.Source * 12, v.Position);
                    if (v.Normal != o.Normal) Put(bin, normalAt + v.Source * 12, v.Normal * NormalLength);
                    if (v.UV != o.UV) { Put(bin, uvAt + v.Source * 8, v.UV.X); Put(bin, uvAt + v.Source * 8 + 4, v.UV.Y); }
                    if (HasColors) { int c = colorAt + v.Source * 4; bin[c] = v.A; bin[c + 1] = v.R; bin[c + 2] = v.G; bin[c + 3] = v.B; }
                }
            }
            int flags = U16(bin, 0x22);
            BitConverter.GetBytes((ushort)(HasColors ? flags | FlagColors : flags & ~FlagColors)).CopyTo(bin, 0x22);
            return bin;
        }

        private static bool Same(SmdVertex a, SmdVertex b)
        {
            return a.Position == b.Position && a.Normal == b.Normal && a.UV == b.UV && a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;
        }

        private static void Put(byte[] b, int at, float v) { BitConverter.GetBytes(v).CopyTo(b, at); }
        private static void Put(byte[] b, int at, uint v) { BitConverter.GetBytes(v).CopyTo(b, at); }
        private static void Put(byte[] b, int at, Vector3 v) { Put(b, at, v.X); Put(b, at + 4, v.Y); Put(b, at + 8, v.Z); }
        private static int Up(int size) { return (size + 15) / 16 * 16; }

        private byte[] Build()
        {
            List<SmdPart> parts = Parts.Where(p => p.TriangleCount > 0).ToList();
            int count = parts.Sum(p => p.TriangleCount * 3);
            int bone = HeaderSize, weight = bone + bones.Length + 16, position = weight + Up(weights.Length), index = position + Up(count * 12), normal = index + Up(count * 2);
            int color = normal + Up(count * 12), uv = color + (HasColors ? Up(count * 4) : 0), material = uv + Up(count * 8);
            int size = material + parts.Sum(p => 32 + Up(4 + 4 * Lists(p)));

            byte[] b = new byte[Up(size)];
            Put(b, 0x00, (uint)bone);
            if (HasColors) Put(b, 0x0C, (uint)color);
            Put(b, 0x10, (uint)uv);
            Put(b, 0x14, (uint)weight);
            b[0x18] = (byte)(weights.Length / 8);
            b[0x19] = (byte)(bones.Length / 16);
            BitConverter.GetBytes((ushort)parts.Count).CopyTo(b, 0x1A);
            Put(b, 0x1C, (uint)material);
            BitConverter.GetBytes((ushort)(FlagsNew | (HasColors ? FlagColors : 0))).CopyTo(b, 0x22);
            BitConverter.GetBytes((ushort)(weights.Length / 8)).CopyTo(b, 0x2A);
            Put(b, 0x30, (uint)position);
            Put(b, 0x34, (uint)normal);
            byte[] shortCount = BitConverter.GetBytes((ushort)Math.Min(count, ushort.MaxValue));
            shortCount.CopyTo(b, 0x38); shortCount.CopyTo(b, 0x3A);
            Put(b, 0x3C, 0x20010801);
            Put(b, 0x48, (uint)index);
            Put(b, 0x4C, (uint)index);
            bones.CopyTo(b, bone);
            weights.CopyTo(b, weight);

            int n = 0;
            foreach (SmdPart part in parts)
            {
                part.Material.CopyTo(b, material);
                int left = part.TriangleCount * 3, lists = Lists(part), block = Up(4 + 4 * lists);
                Put(b, material + 24, (uint)block);
                Put(b, material + 28, (uint)left);
                Put(b, material + 32, (uint)lists);
                for (int i = 0; i < lists; i++)
                {
                    int now = Math.Min(left, MaxInList);
                    BitConverter.GetBytes((ushort)5).CopyTo(b, material + 36 + i * 4);
                    BitConverter.GetBytes((ushort)now).CopyTo(b, material + 38 + i * 4);
                    left -= now;
                }
                material += 32 + block;

                for (int i = 0; i < part.TriangleCount * 3; i++, n++)
                {
                    SmdVertex v = part.Vertices[i];
                    Put(b, position + n * 12, v.Position);
                    Put(b, normal + n * 12, v.Normal * NormalLength);
                    Put(b, uv + n * 8, v.UV.X); Put(b, uv + n * 8 + 4, v.UV.Y);
                    BitConverter.GetBytes((ushort)Math.Min((int)v.Weight, weights.Length / 8 - 1)).CopyTo(b, index + n * 2);
                    if (HasColors) { int c = color + n * 4; b[c] = v.A; b[c + 1] = v.R; b[c + 2] = v.G; b[c + 3] = v.B; }
                }
            }
            return b;
        }

        private static int Lists(SmdPart part) { return Math.Max(1, (part.TriangleCount * 3 + MaxInList - 1) / MaxInList); }

        #endregion

        #region changes

        /// <summary>Changes every vertex.</summary>
        public void Each(Func<SmdVertex, SmdVertex> change)
        {
            foreach (SmdPart part in Parts) for (int i = 0; i < part.Vertices.Count; i++) part.Vertices[i] = change(part.Vertices[i]);
        }

        /// <summary>Moves the points with a matrix (row vectors, like the lines of the SMD). A mirroring matrix also turns the triangles around.</summary>
        public void Transform(Matrix4 matrix)
        {
            Matrix3 m = new Matrix3(matrix);
            float det = m.Determinant;
            Matrix3 forNormals = Math.Abs(det) < 1e-20f ? m : Matrix3.Transpose(Matrix3.Invert(m));
            Each(v =>
            {
                v.Position = Vector3.TransformPosition(v.Position, matrix);
                if (v.Normal != Vector3.Zero)
                {
                    v.Normal = Unit((Vector3d)new Vector3(Vector3.Dot(v.Normal, forNormals.Column0), Vector3.Dot(v.Normal, forNormals.Column1), Vector3.Dot(v.Normal, forNormals.Column2)));
                }
                return v;
            });
            if (det < 0) Flip(false);
        }

        /// <summary>Turns the triangles around.</summary>
        public void Flip(bool normalsToo)
        {
            foreach (SmdPart part in Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    SmdVertex v = part.Vertices[i];
                    part.Vertices[i] = part.Vertices[i + 2];
                    part.Vertices[i + 2] = v;
                }
            }
            if (normalsToo) Each(v => { v.Normal = -v.Normal; return v; });
        }

        /// <summary>New normals. Faces that meet at less than this angle look like one round surface, 0 = every face is flat.</summary>
        public void MakeNormals(float smoothDegrees)
        {
            double limit = Math.Cos(MathHelper.DegreesToRadians(Math.Max(0f, Math.Min(180f, smoothDegrees)))) - 1e-4;
            var around = new Dictionary<Vector3, List<Vector3>>(); // point -> faces (length = 2 x area)
            foreach (SmdPart part in Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vector3 face = FaceNormal(part, i);
                    for (int c = 0; c < 3; c++)
                    {
                        List<Vector3> faces;
                        if (!around.TryGetValue(part.Vertices[i + c].Position, out faces)) around.Add(part.Vertices[i + c].Position, faces = new List<Vector3>());
                        faces.Add(face);
                    }
                }
            }
            foreach (SmdPart part in Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vector3 own = FaceNormal(part, i), unit = Unit((Vector3d)own);
                    for (int c = 0; c < 3; c++)
                    {
                        SmdVertex v = part.Vertices[i + c];
                        Vector3d sum = Vector3d.Zero;
                        if (smoothDegrees > 0f) foreach (Vector3 f in around[v.Position]) if (Vector3.Dot(Unit((Vector3d)f), unit) >= limit) sum += (Vector3d)f;
                        v.Normal = sum == Vector3d.Zero ? unit : Unit(sum);
                        part.Vertices[i + c] = v;
                    }
                }
            }
        }

        public static Vector3 FaceNormal(SmdPart part, int first)
        {
            Vector3 a = part.Vertices[first].Position;
            return Vector3.Cross(part.Vertices[first + 1].Position - a, part.Vertices[first + 2].Position - a);
        }

        /// <summary>Adds the triangles of another model; equal materials become one.</summary>
        public void Add(SmdMesh other)
        {
            foreach (SmdPart part in other.Parts)
            {
                SmdPart same = Parts.FirstOrDefault(p => p.Material.SequenceEqual(part.Material));
                if (same == null) { same = new SmdPart { Material = (byte[])part.Material.Clone() }; Parts.Add(same); }
                same.Vertices.AddRange(part.Vertices.Select(v => { v.Source = -1; v.Weight = 0; return v; }));
            }
            HasColors |= other.HasColors;
        }

        public void Bounds(out Vector3 low, out Vector3 high)
        {
            low = new Vector3(float.MaxValue); high = new Vector3(float.MinValue);
            foreach (SmdPart part in Parts) foreach (SmdVertex v in part.Vertices) { low = Vector3.ComponentMin(low, v.Position); high = Vector3.ComponentMax(high, v.Position); }
            if (low.X > high.X) low = high = Vector3.Zero;
        }

        /// <summary>One model for each group of triangles that touch each other.</summary>
        public List<SmdMesh> LooseParts()
        {
            var ids = new Dictionary<Vector3, int>();
            var parent = new List<int>();
            Func<int, int> root = i => { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; };
            Func<Vector3, int> id = p => { int i; if (!ids.TryGetValue(p, out i)) { ids.Add(p, i = parent.Count); parent.Add(i); } return i; };
            foreach (SmdPart part in Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    int a = root(id(part.Vertices[i].Position));
                    parent[root(id(part.Vertices[i + 1].Position))] = a;
                    parent[root(id(part.Vertices[i + 2].Position))] = root(a);
                }
            }
            var result = new Dictionary<int, SmdMesh>();
            foreach (SmdPart part in Parts)
            {
                var mine = new Dictionary<int, SmdPart>();
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    int group = root(ids[part.Vertices[i].Position]);
                    SmdMesh mesh;
                    if (!result.TryGetValue(group, out mesh)) result.Add(group, mesh = Empty());
                    SmdPart target;
                    if (!mine.TryGetValue(group, out target)) { mine.Add(group, target = new SmdPart { Material = (byte[])part.Material.Clone() }); mesh.Parts.Add(target); }
                    target.Vertices.Add(part.Vertices[i]); target.Vertices.Add(part.Vertices[i + 1]); target.Vertices.Add(part.Vertices[i + 2]);
                }
            }
            return result.Values.ToList();
        }

        /// <summary>One model for each material.</summary>
        public List<SmdMesh> ByMaterial()
        {
            return Parts.Where(p => p.TriangleCount > 0).Select(p => { SmdMesh m = Empty(); m.Parts.Add(p.Clone()); return m; }).ToList();
        }

        /// <summary>A model with only these triangles. They are counted through all materials, in order.</summary>
        public SmdMesh Take(Func<int, bool> keep)
        {
            SmdMesh mesh = Empty();
            int face = 0;
            foreach (SmdPart part in Parts)
            {
                var copy = new SmdPart { Material = (byte[])part.Material.Clone() };
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3, face++)
                    if (keep(face)) copy.Vertices.AddRange(new[] { part.Vertices[i], part.Vertices[i + 1], part.Vertices[i + 2] });
                if (copy.Vertices.Count > 0) mesh.Parts.Add(copy);
            }
            return mesh;
        }

        /// <summary>The same bones and weights without triangles.</summary>
        private SmdMesh Empty() { return new SmdMesh { HasColors = HasColors, bones = bones, weights = weights }; }

        #endregion
    }
}
