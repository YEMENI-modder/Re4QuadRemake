// =====================================================================================================
//  Re4LitLighting.cs  -  Resident Evil 4 UHD (bio4.exe 1.0.6) LIT lighting emulation for the Quad editor.
//
//  Everything here is ported from the decompiled bio4.exe (see the function names in the comments),
//  NOT from the earlier Re4Lit analysis file, because that file lit the room like an enemy model.
//  What the game really does with the room (SMD objects = cObjScr, see SmdInit):
//    * every SMD placement is a cModel with cLightInfo.init2(type 2 = bounding box, mask 0x10 = "scroll")
//    * cLightMgr::setModel2   picks the first 8 lights (LIT order) that pass the tests below, PER OBJECT
//    * LightSetModel          loads them into GX, ambient = AmbientScr (LIT +0x00) unless the model data
//                             uses vertex colour as ambient (flag 0x40000000, vertex colour = ambient)
//    * lightSet* functions    attenuation parameters, computed PER OBJECT from the object origin
//    * GX channel equation    colour = material * clamp(ambient + sum(light * diffuse * attenuation))
//    * TEV                    final = texture * colour * (1, 2 or 4)  (model_tev_scale, LIT +0x40)
//
//  Units: game units. Editor mesh vertices are game units / 100.
// =====================================================================================================

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>Fields of the cLightEnv header (0x104 bytes) that matter for lighting the room.</summary>
    internal sealed class LitEnv
    {
        public const int Size = 0x104;

        /// <summary>+0x00 AmbientScr: ambient of room (scroll) objects, RGB 0..255.</summary>
        public byte ScrR, ScrG, ScrB;
        /// <summary>+0x40 model_tev_scale: 0 = x1, 1 = x2, 2 = x4.</summary>
        public byte ModelTevScale;
        /// <summary>+0x08 fog type (GXFogType: 0 none, 2 linear, 4 exp, 5 exp2, 6 reverse exp, 7 reverse exp2).</summary>
        public byte FogType;
        /// <summary>+0x0C / +0x10 fog start and end distance in game units, +0x14 fog colour RGB 0..255.</summary>
        public float FogStart, FogEnd;
        public byte FogR, FogG, FogB;
        /// <summary>+0xFC..+0xFE RGB ("Ambient Enemies And Objects Color"): the game uses it as the ambient of enemies and items (EnableMask 2, 0x20; see lightSetColor / model light setup).</summary>
        public byte ObjAmbR, ObjAmbG, ObjAmbB;
        /// <summary>+0x100 dword the game reads as the light "kind" enable mask (see LitRoomBaker.HonorKindMask).</summary>
        public uint KindMask;
        /// <summary>Screen filters, see LitScreenFilter. +0x28 depth 0..65535, +0x2D strength, +0x2E 0 = near, 1 = far.</summary>
        public uint FocusDepth;
        public byte FocusLevel, FocusMode;
        /// <summary>+0x2F, +0xF0 (0 normal, 1 spread, 2 add), +0xF1.</summary>
        public byte BlurRate, BlurType, BlurPower;
        /// <summary>+0xF5 0..3, +0xF6, +0xF7.</summary>
        public byte ContrastLevel, ContrastPower, ContrastBias;

        public static LitEnv Parse(byte[] raw)
        {
            if (raw == null || raw.Length < Size) throw new ArgumentException("LIT environment block is too small");
            LitEnv e = new LitEnv();
            e.ScrR = raw[0x00]; e.ScrG = raw[0x01]; e.ScrB = raw[0x02];
            e.ModelTevScale = raw[0x40];
            e.FogType = raw[0x08];
            e.FogStart = BitConverter.ToSingle(raw, 0x0C);
            e.FogEnd = BitConverter.ToSingle(raw, 0x10);
            e.FogR = raw[0x14]; e.FogG = raw[0x15]; e.FogB = raw[0x16];
            e.ObjAmbR = raw[0xFC]; e.ObjAmbG = raw[0xFD]; e.ObjAmbB = raw[0xFE];
            e.KindMask = BitConverter.ToUInt32(raw, 0x100);
            e.FocusDepth = BitConverter.ToUInt32(raw, 0x28);
            e.FocusLevel = raw[0x2D]; e.FocusMode = raw[0x2E];
            e.BlurRate = raw[0x2F]; e.BlurType = raw[0xF0]; e.BlurPower = raw[0xF1];
            e.ContrastLevel = raw[0xF5]; e.ContrastPower = raw[0xF6]; e.ContrastBias = raw[0xF7];
            return e;
        }

        public float TevScale
        {
            get { return ModelTevScale == 1 ? 2f : (ModelTevScale == 2 ? 4f : 1f); }
        }
    }

    /// <summary>One cLightWork (0x12C bytes) decoded.</summary>
    internal sealed class LitLight
    {
        public const int Size = 0x12C;

        public byte BeFlag;          // +0x00  (flag & 3) == 3 -> alive
        public byte[] Raw;           // copy of the 0x12C bytes of the entry (attribute parameters at +0x6C.., see LitAnimator)
        public byte Type;            // +0x01  0 const, 1 linear, 2 quadratic, 3 spot, 4 custom, 5 parallel, 6 spot+quad, 7 local ambient
        public byte Id;              // +0x02  4 = shadow light (never lights models)
        public byte EnableMask;      // +0x03  0x10 = lights room (scroll) objects
        public float PX, PY, PZ;     // +0x04
        public float Radius;         // +0x10  0 = reaches everything
        public byte R, G, B, A;      // +0x14
        public float Intensity;      // +0x18
        public byte ParentType;      // +0x1C  0 world, 1 Leon, 2 enemy/SMD object, 3 ETC model (ETS), 4 object
        public byte Attribute;       // +0x1E  bit 0x04 = flashlight light (skipped by objects with SMX IgnoreFlashLight)
        public uint ParentNo;        // +0x20  low 16 bits = ETS id (type 3) / entity id, high 16 bits (+0x22) = part number
        public string ParentNote = "";  // editor-only diagnostics (parent resolving)
        public bool Disabled;        // editor-only: light skipped (its parent does not exist in the editor)
        public byte Kind;            // +0x1D (cLightWork.Kind_1D)
        public float Edge0;          // +0x2C (types 0,1,2,7)
        public float DirX, DirY, DirZ; // +0x2C direction (types 3,4,6), normalised like Light03_Move
        public float CutOff;         // +0x38 cone angle in degrees (types 3,6)
        public float Edge10;         // +0x3C (types 3,5,6)
        public float OffX, OffY, OffZ; // +0x2C parallel light offset (type 5)
        public float CA0, CA1, CA2, CK0, CK1, CK2; // +0x38..+0x4C raw GX attenuation (type 4)

        public bool IsActive { get { return (BeFlag & 3) == 3 && !Disabled; } }

        public static LitLight Parse(byte[] raw)
        {
            if (raw == null || raw.Length < Size) throw new ArgumentException("LIT light block is too small");
            LitLight l = new LitLight();
            l.Raw = (byte[])raw.Clone();
            l.BeFlag = raw[0x00]; l.Type = raw[0x01]; l.Id = raw[0x02]; l.EnableMask = raw[0x03];
            l.PX = F(raw, 0x04); l.PY = F(raw, 0x08); l.PZ = F(raw, 0x0C);
            l.Radius = F(raw, 0x10);
            l.R = raw[0x14]; l.G = raw[0x15]; l.B = raw[0x16]; l.A = raw[0x17];
            l.Intensity = F(raw, 0x18);
            l.ParentType = raw[0x1C]; l.ParentNo = BitConverter.ToUInt32(raw, 0x20);
            l.Attribute = raw[0x1E];
            l.Kind = raw[0x1D];
            l.Edge0 = F(raw, 0x2C);
            l.CutOff = F(raw, 0x38);
            l.Edge10 = F(raw, 0x3C);
            l.OffX = F(raw, 0x2C); l.OffY = F(raw, 0x30); l.OffZ = F(raw, 0x34);
            l.CA0 = F(raw, 0x38); l.CA1 = F(raw, 0x3C); l.CA2 = F(raw, 0x40);
            l.CK0 = F(raw, 0x44); l.CK1 = F(raw, 0x48); l.CK2 = F(raw, 0x4C);

            // Light03_Move: |dir| < 0.9 -> (0,0,1), otherwise normalised.
            float dx = F(raw, 0x2C), dy = F(raw, 0x30), dz = F(raw, 0x34);
            float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 0.9f) { l.DirX = 0f; l.DirY = 0f; l.DirZ = 1f; }
            else { l.DirX = dx / len; l.DirY = dy / len; l.DirZ = dz / len; }
            return l;
        }

        public LitLight Clone() { return (LitLight)MemberwiseClone(); }

        private static float F(byte[] b, int o) { return BitConverter.ToSingle(b, o); }
    }

    /// <summary>One lighting preset of the room (a LIT group / cut): environment + lights in file order.</summary>
    internal sealed class LitCut
    {
        public LitEnv Env;
        public readonly List<LitLight> Lights = new List<LitLight>();
    }

    /// <summary>A mesh handed to the baker. Vertices use the editor layout: pos(3) normal(3) uv(2) colour rgba(4), pos = game units / 100.</summary>
    internal sealed class LitMeshInput
    {
        public float[] Vertices;
        /// <summary>Meshes with the same id >= 0 belong to one SMD placement (one game object). -1 = unknown, the mesh is its own object.</summary>
        public int ObjectId = -1;
        /// <summary>Origin of the object in game units (obj_pos). Only used when HasObjectPos.</summary>
        public bool HasObjectPos;
        public float PX, PY, PZ;
        /// <summary>SMX LightSwitch (LitSelectMask): bit n = LIT light n may light the object.</summary>
        public uint SelectMask = 0xFFFFFFFFu;
        /// <summary>SMX Flags: 0x10 = IgnorePointLights (the object takes no LIT light at all), 0x20 = IgnoreFlashLight.</summary>
        public uint SmxFlags;
        /// <summary>SMX colour (cModelInfo.color_8C), the GX material colour.</summary>
        public float MatR = 1f, MatG = 1f, MatB = 1f;
    }

    internal static class LitRoomBaker
    {
        public const byte RoomEnableMask = 0x10;   // cLightInfo.EnableMask of room objects (SmdInit)
        public const int MaxLightsPerObject = 8;
        private const int Stride = 12;
        private const float PositionScale = 100f;
        private const int ChunkVertices = 4096;

        /// <summary>
        /// The game gates lights with (1 &lt;&lt; Kind) &amp; dword at LIT +0x100. That dword is also what the LIT docs call
        /// "Ambient Effects Color", so it is not certain the room really uses it as a mask; false = every kind is on.
        /// </summary>
        public static bool HonorKindMask = false;

        /// <summary>Debug text of the last bake (written to LOG\LIT.txt by the caller).</summary>
        public static string LastLog = "";

        private struct Gx
        {
            public float PX, PY, PZ;
            public float DX, DY, DZ;
            public float R, G, B;
            public float A0, A1, A2, K0, K1, K2;
        }

        private sealed class ObjectLights
        {
            public Gx[] Sel = new Gx[MaxLightsPerObject];
            public int Count;
            public byte AmbR, AmbG, AmbB;   // register ambient = max(AmbientScr, local ambients)
            public int Candidates;          // lights that passed the cheap tests
        }

        /// <summary>Returns one lit vertex array per input mesh (same order). Alpha is never touched.</summary>
        public static float[][] Bake(LitCut cut, IList<LitMeshInput> meshes, bool force = true)
        {
            // force = false (animation steps): meshes whose lighting did not change are returned as null = keep the GL buffer as it is.
            StringBuilder log = new StringBuilder();
            if (force) log.AppendLine("Re4Lit in-game bake");
            log.AppendLine("AmbientScr=" + cut.Env.ScrR + "," + cut.Env.ScrG + "," + cut.Env.ScrB + "  TevScale=x" + cut.Env.TevScale +
                           "  Fog=type"+cut.Env.FogType+" "+cut.Env.FogStart+".."+cut.Env.FogEnd+" col="+cut.Env.FogR+","+cut.Env.FogG+","+cut.Env.FogB+"  KindMask=0x" + cut.Env.KindMask.ToString("X8") + "  HonorKindMask=" + HonorKindMask);
            log.AppendLine("Lights in cut: " + cut.Lights.Count);
            for (int i = 0; force && i < cut.Lights.Count; i++)
            {
                LitLight l = cut.Lights[i];
                log.AppendLine(string.Format("  L{0}: active={1} type={2} id={3} mask=0x{4:X2} kind={5} pos=({6:0},{7:0},{8:0}) r={9:0} int={10:0.###} col={11:X2}{12:X2}{13:X2}{14:X2}",
                    i, l.IsActive, l.Type, l.Id, l.EnableMask, l.Kind, l.PX, l.PY, l.PZ, l.Radius, l.Intensity, l.R, l.G, l.B, l.A));
            }

            float[][] result = new float[meshes.Count][];

            // group meshes into game objects
            Dictionary<int, List<int>> groups = new Dictionary<int, List<int>>();
            for (int m = 0; m < meshes.Count; m++)
            {
                int key = meshes[m].ObjectId >= 0 ? meshes[m].ObjectId : -1 - m;
                List<int> list;
                if (!groups.TryGetValue(key, out list)) { list = new List<int>(); groups[key] = list; }
                list.Add(m);
            }

            int objCount = 0, objWithLights = 0, zeroNormals = 0, totalVerts = 0, bakedMeshes = 0;
            List<List<int>> groupList = new List<List<int>>(groups.Values);
            object sync = new object();

            // objects are independent: lit in parallel (the per-mesh bounding box / ambient flag are cached)
            Parallel.For(0, groupList.Count, gi =>
            {
                List<int> members = groupList[gi];
                float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
                float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
                foreach (int m in members)
                {
                    MeshCache mc = GetCache(meshes[m].Vertices);
                    if (mc.MinX < minX) minX = mc.MinX; if (mc.MaxX > maxX) maxX = mc.MaxX;
                    if (mc.MinY < minY) minY = mc.MinY; if (mc.MaxY > maxY) maxY = mc.MaxY;
                    if (mc.MinZ < minZ) minZ = mc.MinZ; if (mc.MaxZ > maxZ) maxZ = mc.MaxZ;
                }
                if (minX > maxX)
                {
                    foreach (int m in members) { result[m] = force ? meshes[m].Vertices : null; }
                    return;
                }

                LitMeshInput first = meshes[members[0]];
                float ox, oy, oz;
                if (first.HasObjectPos) { ox = first.PX; oy = first.PY; oz = first.PZ; }
                else { ox = (minX + maxX) * 0.5f; oy = (minY + maxY) * 0.5f; oz = (minZ + maxZ) * 0.5f; }

                ObjectLights ol = SelectLights(cut, first.SelectMask, first.SmxFlags, ox, oy, oz, minX, minY, minZ, maxX, maxY, maxZ);

                int zLocal = 0, vLocal = 0, bLocal = 0;
                foreach (int m in members)
                {
                    LitMeshInput mi = meshes[m];
                    MeshCache mc = GetCache(mi.Vertices);
                    ulong sig = LightSignature(ol, cut.Env, mi);
                    if (!force && mc.Dst != null && mc.Sig == sig) { result[m] = null; continue; }   // nothing changed for this mesh
                    int zn; bool baked;
                    result[m] = ShadeMesh(mi, mc, ol, cut.Env, out zn, out baked);
                    mc.Sig = sig;
                    zLocal += zn; vLocal += mi.Vertices.Length / Stride; if (baked) bLocal++;
                }
                lock (sync)
                {
                    objCount++;
                    if (ol.Count > 0) objWithLights++;
                    zeroNormals += zLocal; totalVerts += vLocal; bakedMeshes += bLocal;
                }
            });

            log.AppendLine("Objects=" + objCount + " (with >=1 light: " + objWithLights + ")  meshes=" + meshes.Count +
                           "  vertices=" + totalVerts + "  zeroNormals=" + zeroNormals + "  meshesUsingVertexColourAmbient=" + bakedMeshes);
            LastLog = log.ToString();
            return result;
        }

        // per vertex-array cache: bounding box, "vertex colours are the ambient" flag, last lit buffer and its signature
        private sealed class MeshCache
        {
            public float MinX = float.MaxValue, MinY = float.MaxValue, MinZ = float.MaxValue;
            public float MaxX = float.MinValue, MaxY = float.MinValue, MaxZ = float.MinValue;
            public bool VtxAmbient;
            public float[] Dst;
            public ulong Sig;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<float[], MeshCache> meshCache =
            new System.Runtime.CompilerServices.ConditionalWeakTable<float[], MeshCache>();

        private static MeshCache GetCache(float[] v)
        {
            lock (meshCache)
            {
                MeshCache mc;
                if (meshCache.TryGetValue(v, out mc)) return mc;
                mc = new MeshCache();
                for (int i = 0; i + 2 < v.Length; i += Stride)
                {
                    float x = v[i] * PositionScale, y = v[i + 1] * PositionScale, z = v[i + 2] * PositionScale;
                    if (x < mc.MinX) mc.MinX = x; if (x > mc.MaxX) mc.MaxX = x;
                    if (y < mc.MinY) mc.MinY = y; if (y > mc.MaxY) mc.MaxY = y;
                    if (z < mc.MinZ) mc.MinZ = z; if (z > mc.MaxZ) mc.MaxZ = z;
                }
                int count = v.Length / Stride;
                for (int i = 0; i < count && !mc.VtxAmbient; i++)
                {
                    int o = i * Stride + 8;
                    if (v[o] < 0.999f || v[o + 1] < 0.999f || v[o + 2] < 0.999f) mc.VtxAmbient = true;
                }
                meshCache.Add(v, mc);
                return mc;
            }
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct FloatBits
        {
            [System.Runtime.InteropServices.FieldOffset(0)] public float F;
            [System.Runtime.InteropServices.FieldOffset(0)] public uint U;
        }

        private static ulong Mix(ulong h, float f) { FloatBits fb = new FloatBits(); fb.F = f; return (h ^ fb.U) * 1099511628211UL; }

        // everything that decides the colours of a mesh besides its vertices
        private static ulong LightSignature(ObjectLights ol, LitEnv env, LitMeshInput mesh)
        {
            ulong h = 14695981039346656037UL;
            h = Mix(h, ol.Count); h = Mix(h, ol.AmbR); h = Mix(h, ol.AmbG); h = Mix(h, ol.AmbB);
            h = Mix(h, env.TevScale); h = Mix(h, mesh.MatR); h = Mix(h, mesh.MatG); h = Mix(h, mesh.MatB);
            for (int i = 0; i < ol.Count; i++)
            {
                Gx g = ol.Sel[i];
                h = Mix(h, g.PX); h = Mix(h, g.PY); h = Mix(h, g.PZ); h = Mix(h, g.DX); h = Mix(h, g.DY); h = Mix(h, g.DZ);
                h = Mix(h, g.R); h = Mix(h, g.G); h = Mix(h, g.B);
                h = Mix(h, g.A0); h = Mix(h, g.A1); h = Mix(h, g.A2); h = Mix(h, g.K0); h = Mix(h, g.K1); h = Mix(h, g.K2);
            }
            return h;
        }

        // ------------------------------------------------------------------------------------------
        //  cLightMgr::setModel2 for a room object (bounding-box hit mode) + the lightSet* functions
        // ------------------------------------------------------------------------------------------
        private static ObjectLights SelectLights(LitCut cut, uint selectMask, uint smxFlags, float ox, float oy, float oz,
                                                 float minX, float minY, float minZ, float maxX, float maxY, float maxZ)
        {
            ObjectLights ol = new ObjectLights();
            byte lr = 0, lg = 0, lb = 0;
            int slots = 0;

            // SMX IgnorePointLights: the game computes 0 light slots for the object (see the model light setup: slots =
            // ~(be_flag >> 12) & 8), so no light and no local ambient reaches it; only the screen ambient is left.
            bool ignoreAll = (smxFlags & 0x10u) != 0;
            bool ignoreFlash = (smxFlags & 0x20u) != 0;

            for (int i = 0; i < cut.Lights.Count && !ignoreAll; i++)
            {
                LitLight l = cut.Lights[i];
                if (!l.IsActive) continue;
                if ((RoomEnableMask & l.EnableMask) == 0) continue;
                if (ignoreFlash && (l.Attribute & 4) != 0) continue;               // SMX IgnoreFlashLight (cLightMgr::setModel2)
                if (l.Id == 4) continue;                                           // shadow light
                if (HonorKindMask && l.Kind < 32 && ((cut.Env.KindMask >> l.Kind) & 1u) == 0) continue;
                if (i < 32 && ((selectMask >> i) & 1u) == 0) continue;             // SMX LightSwitch
                if (l.R == 0 && l.G == 0 && l.B == 0) continue;                    // DispCol all zero

                // lightHitCheckBBox (world AABB stands in for the object's OBB)
                if (l.Radius != 0f)
                {
                    float r = l.Radius;
                    if (maxX < l.PX - r || minX > l.PX + r || maxY < l.PY - r || minY > l.PY + r || maxZ < l.PZ - r || minZ > l.PZ + r) continue;
                }
                ol.Candidates++;

                if (slots >= MaxLightsPerObject) break;                            // the game keeps the first 8
                slots++;

                if (l.Type == 7)
                {
                    // lightSetLocalAmb: obj_flag is false for bbox objects -> full colour, raises the ambient
                    if (l.R > lr) lr = l.R;
                    if (l.G > lg) lg = l.G;
                    if (l.B > lb) lb = l.B;
                    continue;
                }
                Gx g;
                if (BuildGx(l, ox, oy, oz, out g)) { ol.Sel[ol.Count] = g; ol.Count++; }
            }

            ol.AmbR = cut.Env.ScrR > lr ? cut.Env.ScrR : lr;
            ol.AmbG = cut.Env.ScrG > lg ? cut.Env.ScrG : lg;
            ol.AmbB = cut.Env.ScrB > lb ? cut.Env.ScrB : lb;
            return ol;
        }

        // lightSetColor: colour * alpha / 128, clamped to 0..255, truncated to a byte
        private static void LightColor(LitLight l, out float r, out float g, out float b)
        {
            float a = l.A;
            float cr = l.R * a * 0.0078125f, cg = l.G * a * 0.0078125f, cb = l.B * a * 0.0078125f;
            cr = cr < 0f ? 0f : (cr > 255f ? 255f : cr);
            cg = cg < 0f ? 0f : (cg > 255f ? 255f : cg);
            cb = cb < 0f ? 0f : (cb > 255f ? 255f : cb);
            r = (int)cr / 255f; g = (int)cg / 255f; b = (int)cb / 255f;
        }

        // obj_flag is false for bounding-box objects, so the soft edge never applies: intensity is always the full value.
        private static bool BuildGx(LitLight l, float ox, float oy, float oz, out Gx g)
        {
            g = new Gx();
            g.PX = l.PX; g.PY = l.PY; g.PZ = l.PZ;
            g.DX = 0f; g.DY = 0f; g.DZ = 1f;                                       // GXInitLightDir(0,0,1) before the type function
            LightColor(l, out g.R, out g.G, out g.B);

            float R = l.Radius, I = l.Intensity;
            float dxo = ox - l.PX, dyo = oy - l.PY, dzo = oz - l.PZ;
            float objDist = (float)Math.Sqrt(dxo * dxo + dyo * dyo + dzo * dzo);   // GetDistance3(obj_pos, light)
            float a0 = 1f, a1 = 0f, a2 = 0f, k0 = 1f, k1 = 0f, k2 = 0f;

            switch (l.Type)
            {
                case 1: // lightSetLinear: constant per object
                    a0 = R == 0f ? I : I * (R - objDist) / R;
                    break;

                case 2: // lightSetQuadratic
                    a0 = I;
                    k2 = R == 0f ? 0f : (I - 0.1f) / 0.1f / (R * R);
                    break;

                case 3: // lightSetSpotlight
                    g.DX = l.DirX; g.DY = l.DirY; g.DZ = l.DirZ;
                    GxSpot(l.CutOff, out a0, out a1, out a2);
                    GxDistAttn(5000f, I, out k0, out k1, out k2);
                    break;

                case 4: // lightSetCustom
                    g.DX = l.DirX; g.DY = l.DirY; g.DZ = l.DirZ;
                    a0 = l.CA0; a1 = l.CA1; a2 = l.CA2;
                    k0 = l.CK0; k1 = l.CK1; k2 = l.CK2;
                    break;

                case 5: // lightSetParallel: GXInitLightPos(obj_pos + offset) (camera-space flag not emulated)
                    g.PX = ox + l.OffX; g.PY = oy + l.OffY; g.PZ = oz + l.OffZ;
                    a0 = I;
                    break;

                case 6: // lightSetSpotQuad
                    g.DX = l.DirX; g.DY = l.DirY; g.DZ = l.DirZ;
                    GxSpot(l.CutOff, out a0, out a1, out a2);
                    if (I == 0f) return false;
                    k2 = R == 0f ? 0f : (I - 0.1f) / 0.1f / (R * R) / I;
                    k0 = 1f / I; k1 = 0f;
                    break;

                default: // 0: lightSetConstant
                    a0 = I;
                    break;
            }

            g.A0 = a0; g.A1 = a1; g.A2 = a2; g.K0 = k0; g.K1 = k1; g.K2 = k2;
            return true;
        }

        // GXInitLightSpot with GX_SP_COS
        private static void GxSpot(float cutoff, out float a0, out float a1, out float a2)
        {
            a0 = 1f; a1 = 0f; a2 = 0f;
            if (!(cutoff > 0f && cutoff <= 90f)) return;
            float cr = (float)Math.Cos(cutoff * 0.017453293f);
            float d = 1f / (1f - cr);
            a0 = -cr * d; a1 = d; a2 = 0f;
        }

        // GXInitLightDistAttn with GX_DA_MEDIUM
        private static void GxDistAttn(float refDist, float refBrightness, out float k0, out float k1, out float k2)
        {
            k0 = 1f; k1 = 0f; k2 = 0f;
            if (refBrightness <= 0f) return;
            if (refBrightness < 1f && refDist > 0f)
            {
                float h = (1f - refBrightness) * 0.5f;
                k0 = 1f; k1 = h / (refDist * refBrightness); k2 = h / (refDist * refDist * refBrightness);
            }
        }

        // ------------------------------------------------------------------------------------------
        //  GX channel: colour = material * clamp(ambient + sum(light * diffuse * attenuation)), then TEV scale
        // ------------------------------------------------------------------------------------------
        private static float[] ShadeMesh(LitMeshInput mesh, MeshCache mc, ObjectLights ol, LitEnv env, out int zeroNormals, out bool usedVertexAmbient)
        {
            float[] src = mesh.Vertices;
            float[] dst = mc.Dst ?? (float[])src.Clone();     // the lit buffer is reused between animation steps (no allocation)
            mc.Dst = dst;
            int count = src.Length / Stride;
            int zeroN = 0;

            // Model data with baked vertex colours uses them as the ambient (flag 0x40000000); otherwise the register ambient.
            bool vtxAmbient = mc.VtxAmbient;
            usedVertexAmbient = vtxAmbient;

            float tev = env.TevScale;
            float regR = ol.AmbR / 255f, regG = ol.AmbG / 255f, regB = ol.AmbB / 255f;
            float mr = mesh.MatR, mg = mesh.MatG, mb = mesh.MatB;
            Gx[] sel = ol.Sel;
            int n = ol.Count;
            int chunks = (count + ChunkVertices - 1) / ChunkVertices;
            int[] zeroPerChunk = new int[chunks];

            Action<int> shadeChunk = c =>
            {
                int start = c * ChunkVertices;
                int end = Math.Min(count, start + ChunkVertices);
                int zc = 0;
                for (int v = start; v < end; v++)
                {
                    int o = v * Stride;
                    float px = src[o] * PositionScale, py = src[o + 1] * PositionScale, pz = src[o + 2] * PositionScale;
                    float nx = src[o + 3], ny = src[o + 4], nz = src[o + 5];
                    float nl = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    bool hasNormal = nl > 1e-12f;
                    if (hasNormal) { nx /= nl; ny /= nl; nz /= nl; } else zc++;

                    float ar, ag, ab;
                    if (vtxAmbient) { ar = src[o + 8]; ag = src[o + 9]; ab = src[o + 10]; }
                    else { ar = regR; ag = regG; ab = regB; }

                    float sr = 0f, sg = 0f, sb = 0f;
                    for (int i = 0; i < n; i++)
                    {
                        float tx = sel[i].PX - px, ty = sel[i].PY - py, tz = sel[i].PZ - pz;
                        float d = (float)Math.Sqrt(tx * tx + ty * ty + tz * tz);
                        float lx = 0f, ly = 0f, lz = 0f;
                        if (d > 1e-6f) { float inv = 1f / d; lx = tx * inv; ly = ty * inv; lz = tz * inv; }

                        // no normal data: pretend the surface faces the light so the light is still visible in the editor
                        float diff = hasNormal ? nx * lx + ny * ly + nz * lz : 1f;
                        if (diff < 0f) diff = 0f;
                        float cs = -(sel[i].DX * lx + sel[i].DY * ly + sel[i].DZ * lz); if (cs < 0f) cs = 0f;
                        float aatt = sel[i].A0 + sel[i].A1 * cs + sel[i].A2 * cs * cs; if (aatt < 0f) aatt = 0f;
                        float datt = sel[i].K0 + sel[i].K1 * d + sel[i].K2 * d * d;
                        float att = datt > 0f ? aatt / datt : 0f;
                        float k = att * diff;
                        sr += sel[i].R * k; sg += sel[i].G * k; sb += sel[i].B * k;
                    }

                    dst[o + 8] = Safe(Clamp01(ar + sr) * mr * tev);
                    dst[o + 9] = Safe(Clamp01(ag + sg) * mg * tev);
                    dst[o + 10] = Safe(Clamp01(ab + sb) * mb * tev);
                    // alpha (dst[o + 11]) intentionally untouched
                }
                zeroPerChunk[c] = zc;
            };
            if (chunks > 6) { Parallel.For(0, chunks, shadeChunk); }      // small meshes: the objects are already lit in parallel
            else { for (int c = 0; c < chunks; c++) shadeChunk(c); }

            for (int c = 0; c < chunks; c++) zeroN += zeroPerChunk[c];
            zeroNormals = zeroN;
            return dst;
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
        private static float Safe(float v) { return (float.IsNaN(v) || float.IsInfinity(v)) ? 1f : v; }
    }
}
