using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using SimpleEndianBinaryIO;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class.Re4Eff
{
    // =====================================================================================
    //  EFF "Show in Game" - part 2
    //
    //    * EffPaths      : Table 9 paths for the ESP type 0x06 (cEsp06, esp06_CommonMove, PathGetPos)
    //    * EffMesh       : Espgen 0x42/0x45 (water surface, wave equation) and Espgen 0x43 (sand) meshes
    //    * EffScreen     : copy of the already drawn scene, used by water refraction, shimmer (0x0F),
    //                      radial blur (0x18), spread glow (0x45) and the bloom filter (0x46)
    //  The drawing code of these lives in EffInGame (partial class, EffInGame.cs / this file).
    // =====================================================================================

    // ---------------------------------------------------------------------------------- paths

    internal sealed class EffPath
    {
        public Vector3[] Pts = new Vector3[0];
        public float[] Cum = new float[0];     // accumulated length of every point
        public float Length;                   // PathGetLength
    }

    internal static class EffPaths
    {
        private static object lastFile;
        private static readonly Dictionary<int, EffPath> cache = new Dictionary<int, EffPath>();

        public static void Reset() { cache.Clear(); lastFile = null; }

        /// <summary>EspGetPathAddr: the path id is searched in Table 3, the same position in Table 9 is the path.
        /// (the "owner" byte selects the EFF of the room / of the core in the game, here only the open EFF is used)</summary>
        public static EffPath Get(int owner, int pathId)
        {
            File_EFFBLOB_Group f = DataBase.FileEFF;
            if (f == null) return null;
            if (!object.ReferenceEquals(lastFile, f)) { cache.Clear(); lastFile = f; }
            int key = pathId & 0xFFFF;
            EffPath p;
            if (cache.TryGetValue(key, out p)) return p;
            p = null;
            try { p = Build(f, pathId); } catch { p = null; }
            cache[key] = p;
            return p;
        }

        private static EffPath Build(File_EFFBLOB_Group f, int pathId)
        {
            Endianness e = f.Endian;
            var ids = f._Table3.TableLines.Values.OrderBy(x => x.OrderID).ToList();
            int idx = -1;
            for (int i = 0; i < ids.Count; i++)
            {
                byte[] l = ids[i].Line;
                if (l != null && l.Length >= 2 && EndianBitConverter.ToUInt16(l, 0, e) == pathId) { idx = i; break; }
            }
            if (idx < 0) return null;

            var groups = f._Table9.Table9Lines.Values.Select(x => (int)x.GroupOrderID).Distinct().OrderBy(x => x).ToList();
            if (idx >= groups.Count) return null;
            int gid = groups[idx];
            var lines = f._Table9.Table9Lines.Values.Where(x => x.GroupOrderID == gid).OrderBy(x => x.EntryOrderID).ToList();
            if (lines.Count < 2) return null;

            EffPath p = new EffPath();
            p.Pts = new Vector3[lines.Count];
            p.Cum = new float[lines.Count];
            for (int i = 0; i < lines.Count; i++)
            {
                byte[] l = lines[i].Line;
                p.Pts[i] = new Vector3(EndianBitConverter.ToSingle(l, 0, e), EndianBitConverter.ToSingle(l, 4, e), EndianBitConverter.ToSingle(l, 8, e));
                if (i > 0) p.Cum[i] = p.Cum[i - 1] + (p.Pts[i] - p.Pts[i - 1]).Length;
            }
            p.Length = p.Cum[lines.Count - 1];
            return p.Length > 0.0001f ? p : null;
        }

        /// <summary>PathGetPos: false when dist is outside 0..length</summary>
        public static bool GetPos(EffPath p, float dist, out Vector3 pos)
        {
            pos = Vector3.Zero;
            if (p == null || p.Pts.Length < 2) return false;
            if (dist < 0f || dist >= p.Length) return false;
            int lo = 0;
            while (lo + 1 < p.Cum.Length && p.Cum[lo + 1] <= dist) lo++;
            int hi = Math.Min(lo + 1, p.Pts.Length - 1);
            float seg = p.Cum[hi] - p.Cum[lo];
            float t = seg > 1e-6f ? (dist - p.Cum[lo]) / seg : 0f;
            pos = p.Pts[lo] + (p.Pts[hi] - p.Pts[lo]) * t;
            return true;
        }
    }

    // ---------------------------------------------------------------------------------- noise

    internal static class EffNoise
    {
        private static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
        private static float Sm(float t) { return t * t * (3f - 2f * t); }

        /// <summary>smooth value noise 0..1 (replaces the animated water noise texture 0xFE of the game)</summary>
        public static float Noise3(float x, float y, float z)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y), zi = (int)Math.Floor(z);
            float xf = Sm(x - xi), yf = Sm(y - yi), zf = Sm(z - zi);
            float c000 = Hash(xi, yi, zi), c100 = Hash(xi + 1, yi, zi), c010 = Hash(xi, yi + 1, zi), c110 = Hash(xi + 1, yi + 1, zi);
            float c001 = Hash(xi, yi, zi + 1), c101 = Hash(xi + 1, yi, zi + 1), c011 = Hash(xi, yi + 1, zi + 1), c111 = Hash(xi + 1, yi + 1, zi + 1);
            float a = c000 + (c100 - c000) * xf, b = c010 + (c110 - c010) * xf;
            float c = c001 + (c101 - c001) * xf, d = c011 + (c111 - c011) * xf;
            float e0 = a + (b - a) * yf, e1 = c + (d - c) * yf;
            return e0 + (e1 - e0) * zf;
        }
    }

    // ---------------------------------------------------------------------------------- water / sand mesh

    internal sealed class EffMesh
    {
        public bool IsSand;
        public EffGroupRun Run;              // the effect group that created this mesh (picking in Show In Game)
        public int W, H;                     // cells (vertices = (W+1)*(H+1))
        public float Size;                   // game units per cell
        public float YScale;                 // world height scale of one local unit
        public Vector3 Pos;                  // game units
        public Matrix4 Rot = Matrix4.Identity;
        public int WType;                    // water: Work8[0]
        public float PrmA = 0.05f, PrmDmp = 0.95f;
        public byte[] Color = new byte[] { 255, 255, 255, 255 };
        public Vector4 Amb = new Vector4(1, 1, 1, 1);
        public int TexId;                    // sand texture / water specular texture
        public int ReflType;
        public int Pow1, Pow2;
        public int Div = 1;                  // sand: tiling

        private float[] cur, prev, hgt;
        private Vector3[] nor;
        private float[] vtx;
        private int vao, vbo, ebo, idxCount;
        private int frame;
        private float time;
        private bool uploaded;

        public static EffMesh Create(EffGroupRun g, byte[] l, int ctrl, Random rng)
        {
            EffMesh m = new EffMesh();
            m.IsSand = ctrl == 0x43;
            Vector3 pos = new Vector3(BitConverter.ToSingle(l, 0x0C), BitConverter.ToSingle(l, 0x10), BitConverter.ToSingle(l, 0x14));
            Vector3 ang = new Vector3(BitConverter.ToSingle(l, 0x58), BitConverter.ToSingle(l, 0x5C), BitConverter.ToSingle(l, 0x60)) * 0.017444445f;
            Matrix4 er = Matrix4.CreateRotationZ(ang.Z) * Matrix4.CreateRotationX(ang.X) * Matrix4.CreateRotationY(ang.Y);
            m.Rot = er * g.Rot;
            m.Pos = EffMath.Xform(pos, g.Rot) + g.Offset;
            m.Size = BitConverter.ToSingle(l, 0x88);
            if (m.Size <= 0f) m.Size = 100f;
            m.Color = new byte[] { l[0x9C], l[0x9D], l[0x9E], l[0x9F] };
            m.Amb = new Vector4(
                Clamp01(BitConverter.ToSingle(l, 0xA0)), Clamp01(BitConverter.ToSingle(l, 0xA4)),
                Clamp01(BitConverter.ToSingle(l, 0xA8)), Clamp01(BitConverter.ToSingle(l, 0xAC)));
            m.TexId = l[2];

            if (m.IsSand)
            {
                // Espgen43_SetFreeWork / SetSandWork : width/height = Work32[0]/[1] (default 0x40, max 0x100)
                int w = BitConverter.ToInt32(l, 0xCC), h = BitConverter.ToInt32(l, 0xD0);
                m.W = w <= 0 ? 0x40 : Math.Min(w, 0x100);
                m.H = h <= 0 ? 0x40 : Math.Min(h, 0x100);
                m.YScale = m.Size * (BitConverter.ToSingle(l, 0x94) + 1f);
                m.Div = 1 << Math.Min((int)l[0xC8], 6);
                m.Init(rng, 0.15f);
            }
            else
            {
                // Espgen42/45_SetFreeWork / SetWaterWork : width = FC, height = FD, 8 aligned, max 0xB8, default 0x40
                int w = l[0xFC], h = l[0xFD];
                if (w == 0) w = 0x40; if (w > 0xB8) w = 0xB8;
                if (h == 0) h = 0x40; if (h > 0xB8) h = 0xB8;
                w -= w & 7; h -= h & 7;
                if (w < 8) w = 8; if (h < 8) h = 8;
                m.W = w; m.H = h;
                float ratio = 1f - l[0xFD] / 255f;
                if (ratio <= 0f) ratio = 0.0001f;
                m.YScale = (m.Size * 0.05f + 100f) * ratio;
                m.WType = l[0xC8];
                if (m.WType == 2)
                {
                    m.PrmA = 0.5f - l[0xC9] * 0.005f;
                    if (m.PrmA > 0.5f) m.PrmA = 0.5f;
                    if (m.PrmA < 0f) m.PrmA = 0f;
                    m.PrmDmp = 0.99f - l[0xCA] * 0.001f;
                }
                m.ReflType = l[0xCB];
                m.Pow1 = BitConverter.ToUInt16(l, 0xCC);
                m.Pow2 = BitConverter.ToUInt16(l, 0xD0);
                m.Init(rng, 0f);
            }
            return m;
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        private void Init(Random rng, float randHeight)
        {
            int n = (W + 1) * (H + 1);
            cur = new float[n]; prev = new float[n]; hgt = new float[n];
            nor = new Vector3[n];
            vtx = new float[n * 8];
            for (int i = 0; i < n; i++)
            {
                nor[i] = Vector3.UnitY;
                if (randHeight > 0f) hgt[i] = ((float)rng.NextDouble() * 2f - 1f) * randHeight;
            }
            if (IsSand) CalcNormals();
        }

        private float Forcing(int x, int y)
        {
            // the game reads (byte of the animated noise texture 0xFE) - 80; here a zero centered smooth noise
            float n = EffNoise.Noise3(x * 0.18f, y * 0.18f, time * 0.35f);
            return (n - 0.5f) * 200f;
        }

        /// <summary>one game tick (Espgen42_Move00 / Espgen45 wave equation)</summary>
        public void Step()
        {
            frame++; time += 1f;
            if (IsSand) return;                       // Espgen43_Move00 only rebuilds the normals
            int sw = W + 1;
            if (WType == 1)
            {
                // legacy: velocity buffer (prev) + height (cur)
                for (int y = 1; y < H; y++)
                {
                    for (int x = 1; x < W; x++)
                    {
                        int i = y * sw + x;
                        float f = Forcing(x, y);
                        float lap = cur[i - 1] + cur[i + 1] + cur[i - sw] + cur[i + sw] - cur[i] * 4f + prev[i];
                        prev[i] = lap;
                        cur[i] = lap * 0.04f + f * 0.0001f + cur[i];
                        prev[i] *= 0.92f;
                        hgt[i] = f * 0.0018f + cur[i];
                    }
                }
            }
            else
            {
                float a = PrmA, d = PrmDmp;
                float k = 2f - a * 4f;
                for (int y = 1; y < H; y++)
                {
                    for (int x = 1; x < W; x++)
                    {
                        int i = y * sw + x;
                        float nv = (cur[i - 1] + cur[i + 1] + cur[i - sw] + cur[i + sw]) * a + cur[i] * k - prev[i];
                        nv += Forcing(x, y) * 0.0002f;
                        nv *= d;
                        prev[i] = nv;
                        hgt[i] = nv;
                    }
                }
                float[] t = cur; cur = prev; prev = t;
            }
            CalcNormals();
        }

        private void CalcNormals()
        {
            int sw = W + 1;
            for (int y = 1; y < H; y++)
            {
                for (int x = 1; x < W; x++)
                {
                    int i = y * sw + x;
                    Vector3 n = new Vector3(hgt[i - 1] - hgt[i + 1], 2f, hgt[i - sw] - hgt[i + sw]);
                    n.Normalize();
                    nor[i] = n;
                }
            }
        }

        public void Upload()
        {
            int sw = W + 1;
            int n = sw * (H + 1);
            float tile = Div;
            for (int y = 0; y <= H; y++)
            {
                for (int x = 0; x <= W; x++)
                {
                    int i = y * sw + x;
                    Vector3 lp = new Vector3((x - (W >> 1)) * Size, hgt[i] * YScale, (y - (H >> 1)) * Size);
                    Vector3 wp = (EffMath.Xform(lp, Rot) + Pos) / 100f;
                    Vector3 wn = EffMath.Xform(nor[i], Rot);
                    if (wn.LengthSquared > 1e-9f) wn.Normalize();
                    int o = i * 8;
                    vtx[o] = wp.X; vtx[o + 1] = wp.Y; vtx[o + 2] = wp.Z;
                    vtx[o + 3] = wn.X; vtx[o + 4] = wn.Y; vtx[o + 5] = wn.Z;
                    // SetSandWork: u = x/W * Div mirrored between 0..1 (triangle wave)
                    vtx[o + 6] = Tri((float)x / W * tile);
                    vtx[o + 7] = Tri((float)y / H * tile);
                }
            }
            if (vao == 0)
            {
                vao = GL.GenVertexArray(); vbo = GL.GenBuffer(); ebo = GL.GenBuffer();
                uint[] idx = new uint[W * H * 6];
                int k = 0;
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        uint i0 = (uint)(y * sw + x), i1 = i0 + 1, i2 = (uint)((y + 1) * sw + x), i3 = i2 + 1;
                        idx[k++] = i0; idx[k++] = i1; idx[k++] = i2;
                        idx[k++] = i1; idx[k++] = i3; idx[k++] = i2;
                    }
                }
                idxCount = idx.Length;
                GL.BindVertexArray(vao);
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, ebo);
                GL.BufferData(BufferTarget.ElementArrayBuffer, idx.Length * sizeof(uint), idx, BufferUsageHint.StaticDraw);
                GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
                GL.BufferData(BufferTarget.ArrayBuffer, vtx.Length * sizeof(float), vtx, BufferUsageHint.DynamicDraw);
                int st = 8 * sizeof(float);
                GL.EnableVertexAttribArray(0); GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, st, 0);
                GL.EnableVertexAttribArray(1); GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, st, 3 * sizeof(float));
                GL.EnableVertexAttribArray(2); GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, st, 6 * sizeof(float));
                GL.BindVertexArray(0);
                uploaded = true;
            }
            else
            {
                GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, vtx.Length * sizeof(float), vtx);
            }
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }

        private static float Tri(float v)
        {
            v = v % 2f; if (v < 0f) v += 2f;
            return v > 1f ? 2f - v : v;
        }

        public void Draw()
        {
            Upload();
            if (!uploaded) return;
            GL.BindVertexArray(vao);
            GL.DrawElements(PrimitiveType.Triangles, idxCount, DrawElementsType.UnsignedInt, 0);
            GL.BindVertexArray(0);
        }

        public void Delete()
        {
            try
            {
                if (vao != 0) { GL.DeleteVertexArray(vao); GL.DeleteBuffer(vbo); GL.DeleteBuffer(ebo); vao = 0; }
            }
            catch { }
        }
    }

    // ---------------------------------------------------------------------------------- scene copy

    internal static class EffScreen
    {
        public static int Tex = 0;
        private static int texW = 0, texH = 0;
        public static bool Valid = false;

        /// <summary>copies the current frame buffer (the scene that was already drawn) into Tex</summary>
        public static void Capture(int x, int y, int w, int h)
        {
            Valid = false;
            if (w < 8 || h < 8) return;
            if (Tex == 0) Tex = GL.GenTexture();
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, Tex);
            if (texW != w || texH != h)
            {
                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, w, h, 0, PixelFormat.Rgba, PixelType.UnsignedByte, IntPtr.Zero);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
                texW = w; texH = h;
            }
            GL.CopyTexSubImage2D(TextureTarget.Texture2D, 0, 0, 0, x, y, w, h);
            Valid = true;
        }
    }

    // ---------------------------------------------------------------------------------- partial EffInGame : shaders and mesh drawing

    internal static partial class EffInGame
    {
        private static Shader meshWaterShader, meshSandShader, fxShader;
        private static int whiteTex = 0;

        private const string MeshVert =
            "#version 330 core\n" +
            "layout(location = 0) in vec3 aPos; layout(location = 1) in vec3 aNor; layout(location = 2) in vec2 aUv;\n" +
            "uniform mat4 view; uniform mat4 projection;\n" +
            "out vec3 vNor; out vec3 vNorV; out vec2 vUv;\n" +
            "void main(){\n" +
            "  gl_Position = vec4(aPos, 1.0) * view * projection;\n" +
            "  vNor = aNor; vNorV = (vec4(aNor, 0.0) * view).xyz; vUv = aUv;\n" +
            "}\n";

        private const string WaterFrag =
            "#version 330 core\n" +
            "in vec3 vNor; in vec3 vNorV; in vec2 vUv; out vec4 FragColor;\n" +
            "uniform sampler2D uScene; uniform sampler2D uSpec;\n" +
            "uniform vec4 uVp; uniform vec4 uVpO; uniform vec4 uTint; uniform vec4 uAmb;\n" +
            "uniform float uWarp; uniform float uRefl; uniform float uHasSpec; uniform float uHasScene;\n" +
            "void main(){\n" +
            "  vec3 n = normalize(vNor);\n" +
            "  vec2 suv = (gl_FragCoord.xy - uVpO.xy) / uVp.xy;\n" +
            "  vec3 sc = vec3(0.35, 0.45, 0.5);\n" +
            "  if (uHasScene > 0.5) sc = texture(uScene, clamp(suv + vec2(n.x, n.z) * uWarp, 0.001, 0.999)).rgb;\n" +
            "  vec3 col = sc * uTint.rgb * (uRefl > 0.5 ? 2.0 : 1.0);\n" +
            "  float ndl = clamp(dot(n, normalize(vec3(0.3, 1.0, 0.2))), 0.0, 1.0);\n" +
            "  vec3 ras = uAmb.rgb * (0.4 + 0.6 * ndl);\n" +
            "  vec2 muv = vec2(vNorV.x + 0.5, vNorV.y * -0.5 + 0.5);\n" +
            "  float sa = uHasSpec > 0.5 ? texture(uSpec, clamp(muv, 0.0, 1.0)).a : pow(ndl, 24.0) * 0.6;\n" +
            "  col += ras * sa;\n" +
            "  FragColor = vec4(col, uAmb.a);\n" +
            "}\n";

        private const string SandFrag =
            "#version 330 core\n" +
            "in vec3 vNor; in vec3 vNorV; in vec2 vUv; out vec4 FragColor;\n" +
            "uniform sampler2D uTex; uniform vec4 uColor; uniform vec4 uAmb;\n" +
            "void main(){\n" +
            "  vec3 n = normalize(vNor);\n" +
            "  float ndl = clamp(dot(n, normalize(vec3(0.3, 1.0, 0.2))), 0.0, 1.0);\n" +
            "  vec3 ras = uColor.rgb * clamp(uAmb.rgb * 0.5 + vec3(0.55 * ndl), 0.0, 1.0);\n" +
            "  vec4 t = texture(uTex, vUv);\n" +
            "  FragColor = vec4(clamp(ras * t.rgb * 2.0, 0.0, 1.0), uColor.a);\n" +
            "}\n";

        // effects that sample the scene copy. Vertex shader = the sprite one (Vert in EffInGame.cs)
        private const string FxFrag =
            "#version 330 core\n" +
            "in vec2 vUv; out vec4 FragColor;\n" +
            "uniform sampler2D uTex; uniform sampler2D uScene;\n" +
            "uniform vec4 uVp; uniform vec4 uVpO; uniform vec4 uColor; uniform int uMode; uniform float uPow;\n" +
            "uniform vec4 uCenter2v; uniform float uUseMask;\n" +
            "void main(){\n" +
            "  vec2 uC2 = uCenter2v.xy; vec4 m = vec4(1.0);\n" +
            "  if (uUseMask > 0.5) m = texture(uTex, clamp(vUv, 0.0, 1.0));\n" +
            "  vec2 suv = (gl_FragCoord.xy - uVpO.xy) / uVp.xy;\n" +
            "  if (uMode == 0) {\n" +                      // shimmer / heat haze: the sprite colors are the distortion
            "    vec2 off = (m.rg - 0.5) * uPow * m.a;\n" +
            "    vec3 sc = texture(uScene, clamp(suv + off, 0.001, 0.999)).rgb;\n" +
            "    FragColor = vec4(sc, m.a * uColor.a);\n" +
            "  } else if (uMode == 1) {\n" +               // radial (zoom) blur
            "    vec3 acc = vec3(0.0);\n" +
            "    for (int i = 0; i < 12; i++) {\n" +
            "      float k = float(i) / 12.0;\n" +
            "      acc += texture(uScene, clamp(uC2 + (suv - uC2) * (1.0 - uPow * k), 0.001, 0.999)).rgb;\n" +
            "    }\n" +
            "    FragColor = vec4(acc / 12.0, m.a * uColor.a);\n" +
            "  } else if (uMode == 2) {\n" +               // spread: the screen copy is drawn bigger and bigger, additive
            "    vec3 acc = vec3(0.0);\n" +
            "    for (int i = 0; i < 12; i++) {\n" +
            "      float k = float(i + 1) / 12.0;\n" +
            "      acc += texture(uScene, clamp(uC2 + (suv - uC2) * (1.0 - uPow * k), 0.001, 0.999)).rgb;\n" +
            "    }\n" +
            "    FragColor = vec4(acc / 12.0 * uColor.rgb * uColor.a, 1.0);\n" +
            "  } else {\n" +                               // bloom: blurred copy added back
            "    vec3 acc = vec3(0.0); float wsum = 0.0;\n" +
            "    for (int ix = -3; ix <= 3; ix++) for (int iy = -3; iy <= 3; iy++) {\n" +
            "      float w = 1.0 / (1.0 + float(ix * ix + iy * iy));\n" +
            "      vec3 s = texture(uScene, clamp(suv + vec2(float(ix), float(iy)) * uPow / uVp.xy, 0.001, 0.999)).rgb;\n" +
            "      s = max(s - vec3(0.45), vec3(0.0));\n" +
            "      acc += s * w; wsum += w;\n" +
            "    }\n" +
            "    FragColor = vec4(acc / wsum * 2.0 * uColor.rgb * uColor.a, 1.0);\n" +
            "  }\n" +
            "}\n";

        private static void EnsureGLExtra()
        {
            if (meshWaterShader == null) meshWaterShader = new Shader(MeshVert, WaterFrag);
            if (meshSandShader == null) meshSandShader = new Shader(MeshVert, SandFrag);
            if (fxShader == null) fxShader = new Shader(Vert, FxFrag);
            if (whiteTex == 0)
            {
                whiteTex = GL.GenTexture();
                GL.ActiveTexture(TextureUnit.Texture0);
                GL.BindTexture(TextureTarget.Texture2D, whiteTex);
                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, 1, 1, 0, PixelFormat.Rgba, PixelType.UnsignedByte, new byte[] { 255, 255, 255, 255 });
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
            }
        }

        private static int FirstTex(EffAnim a)
        {
            if (a == null || a.Fallback || a.Tex == null || a.Tex.Length == 0) return 0;
            return a.Tex[0];
        }

        private static void DrawMeshes(Matrix4 view, Matrix4 projection)
        {
            var meshes = EffSim.Meshes;
            if (meshes.Count == 0) return;
            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.DepthMask(true);
            GL.Disable(EnableCap.CullFace);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            for (int i = 0; i < meshes.Count; i++)
            {
                EffMesh m = meshes[i];
                if (!m.IsSand)
                {
                    meshWaterShader.Use();
                    meshWaterShader.SetMatrix4("view", view);
                    meshWaterShader.SetMatrix4("projection", projection);
                    meshWaterShader.SetInt("uScene", 0);
                    meshWaterShader.SetInt("uSpec", 1);
                    meshWaterShader.SetVector4("uTint", new Vector4(m.Color[0] / 255f, m.Color[1] / 255f, m.Color[2] / 255f, 1f));
                    meshWaterShader.SetVector4("uAmb", new Vector4(m.Amb.X, m.Amb.Y, m.Amb.Z, m.Amb.W > 0.01f ? m.Amb.W : 1f));
                    meshWaterShader.SetVector4("uVp", new Vector4(vpW, vpH, 0f, 0f));
                    meshWaterShader.SetVector4("uVpO", new Vector4(vpX, vpY, 0f, 0f));
                    meshWaterShader.SetFloat("uWarp", (m.Pow1 * 0.001f + 0.01f) * 2f);
                    meshWaterShader.SetFloat("uRefl", m.ReflType > 0 ? 1f : 0f);
                    meshWaterShader.SetFloat("uHasScene", EffScreen.Valid ? 1f : 0f);
                    EffAnim sa = EffTextureLibrary.Get(m.Run, m.TexId, false);
                    int spec = FirstTex(sa);
                    meshWaterShader.SetFloat("uHasSpec", spec != 0 ? 1f : 0f);
                    GL.ActiveTexture(TextureUnit.Texture0);
                    GL.BindTexture(TextureTarget.Texture2D, EffScreen.Valid ? EffScreen.Tex : whiteTex);
                    GL.ActiveTexture(TextureUnit.Texture1);
                    GL.BindTexture(TextureTarget.Texture2D, spec != 0 ? spec : whiteTex);
                    GL.ActiveTexture(TextureUnit.Texture0);
                }
                else
                {
                    meshSandShader.Use();
                    meshSandShader.SetMatrix4("view", view);
                    meshSandShader.SetMatrix4("projection", projection);
                    meshSandShader.SetInt("uTex", 0);
                    meshSandShader.SetVector4("uColor", new Vector4(m.Color[0] / 255f, m.Color[1] / 255f, m.Color[2] / 255f, m.Color[3] == 0 ? 1f : m.Color[3] / 255f));
                    meshSandShader.SetVector4("uAmb", new Vector4(m.Amb.X, m.Amb.Y, m.Amb.Z, m.Amb.W));
                    EffAnim ta = EffTextureLibrary.Get(m.Run, m.TexId, false);
                    int t = FirstTex(ta);
                    GL.ActiveTexture(TextureUnit.Texture0);
                    GL.BindTexture(TextureTarget.Texture2D, t != 0 ? t : whiteTex);
                }
                m.Draw();
            }
            GL.DepthMask(false);
            shader.Use();
        }
    }
}
