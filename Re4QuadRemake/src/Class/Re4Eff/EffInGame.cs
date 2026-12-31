using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using SHARED_UHD_BIN.EXTRACT;
using SimpleEndianBinaryIO;
using EFF_SPLIT;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class.Re4Eff
{
    // =====================================================================================
    //  EFF "Show in Game"  (View > EFF Options > Show in Game)
    //
    //  Emulates the RE4 UHD (bio4.exe 1.0.6) ESP/EST effect system for the EFFBLOB open in the editor:
    //    * EstSet / espgen10  : an Effect Group (Table 7 / Table 8) fires its entries by their Set_time (offset 0x04)
    //    * EspSeqSet          : entry kind 0 (offset 0x108) spawns ONE sprite particle with the random spreads
    //    * espgen00           : entry kind 1 + ctrl 0 (offset 0x109) is a repeating emitter (interval/count/life)
    //    * cEsp::CommonMove   : position/speed/size/angle/life, ColorUpdate, AnmMove (sprite frames)
    //    * EspCommonTrans     : camera facing billboard, anchor (Cx/Cy of Table 6), flips, GX blend types 0..5
    //    * cEsp0b (type 0x0B) : pushed toward the camera + random jitter (Vec0 at 0xD8)
    //  Everything runs at the game's 30 ticks per second. Offsets below are offsets inside the 300 byte entry line.
    //
    //  Not emulated yet (drawn as a plain billboard or skipped): the type specific move/draw of the other ESP types,
    //  Parts_no < 0xF8 (attached to a model part), 0xF8..0xFD (screen space), 3D model effects (Id 0xFC..0xFF),
    //  shimmer/heat, mask textures, espgen ctrl ids other than 0.
    // =====================================================================================

    internal static class EffMath
    {
        // row-vector rotation (v * M), translation ignored
        public static Vector3 Xform(Vector3 v, Matrix4 m)
        {
            return new Vector3(
                v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31,
                v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32,
                v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33);
        }
    }

    internal sealed class EffAnim
    {
        public int[] Tex = new int[0];   // GL texture id of each frame (0 = missing)
        public int Frames = 1;
        public int W, H, Cx, Cy;         // Width_0 / Height_2 / Cx_4 / Cy_6 of the Table 6 line
        public int Loop;                 // Table 6 byte 11 & 3: 0 delete at end, 1 loop, 2 hold last frame
        public bool Fallback;            // procedural glow, used when the real texture can not be found
    }

    internal static class EffTextureLibrary
    {
        private static object lastFileRef;
        private static string lastPath;
        private static readonly Dictionary<int, EffAnim> cache = new Dictionary<int, EffAnim>();
        private static readonly Dictionary<int, EffAnim> coreCache = new Dictionary<int, EffAnim>();
        private static int glowTex = 0;

        private static string coreSearchedFor;
        private static string coreDir;                       // folder of the core EFFBLOB (has "Effect TPL")
        private static Dictionary<int, int> coreIdToOrder;   // texture id -> order in core Table 0
        private static List<byte[]> coreTable6;
        private static Dictionary<int, KeyValuePair<byte[], byte[]>> coreModelFiles;   // model id (core Table 4) -> (BIN, TPL) bytes of core Table 10
        private static readonly Dictionary<int, Model3D> coreModelCache = new Dictionary<int, Model3D>();
        private static readonly HashSet<int> coreModelFailed = new HashSet<int>();
        private static Dictionary<int, KeyValuePair<byte[], List<byte[]>>> coreEst;   // Est id (core Table 1) -> (48 byte group header, 300 byte entries) of Table 7
        private static EffLibrary coreSecond;               // the other EFF of Core.udas (EspRoomInit loads entries 1 and 16)
        private static EFF_SPLIT.FileContent[] coreTpl;     // TPL files read straight from the core EFF (Table 5)

        public static string CorePathOverride = null;        // set by the menu "Set core EFF"

        // diagnostics: LOG\EFF.txt, only with Options > Developer > Write logs (which texture ids were found / missed and why)
        private static readonly HashSet<string> logged = new HashSet<string>();
        public static void Log(string msg)
        {
            if (!DevLog.Enabled || !logged.Add(msg)) return;
            DevLog.Append(DevLog.Eff, DateTime.Now.ToString("HH:mm:ss") + "  " + msg);
        }

        private static void ClearCoreModels()
        {
            foreach (Model3D m in coreModelCache.Values) m.ClearGL();
            coreModelCache.Clear();
            coreModelFailed.Clear();
        }

        public static void Reset()
        {
            EffTable4LinkedModels.CheckOwner();
            cache.Clear();
            coreCache.Clear();
            coreSearchedFor = null;
            coreIdToOrder = null;
            coreTable6 = null;
            coreTpl = null; coreEst = null; coreModelFiles = null; coreSecond = null;
            ClearCoreModels();
            logged.Clear();
        }

        public static void CheckFile()
        {
            if (!object.ReferenceEquals(lastFileRef, DataBase.FileEFF) || lastPath != Globals.FilePathEFFBLOB)
            {
                lastFileRef = DataBase.FileEFF;
                lastPath = Globals.FilePathEFFBLOB;
                Reset();
                EffInGame.ReloadConfig();
                Log("EffInGame build 2f (screen only for tex C5 by default)");
            }
        }

        private static int GetGlow()
        {
            if (glowTex != 0) return glowTex;
            int n = 64;
            byte[] px = new byte[n * n * 4];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f;
                    float dy = (y + 0.5f) / n * 2f - 1f;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    float a = 1f - d;
                    if (a < 0) a = 0;
                    a = a * a;
                    int i = (y * n + x) * 4;
                    px[i] = 255; px[i + 1] = 255; px[i + 2] = 255; px[i + 3] = (byte)(a * 255f);
                }
            }
            int id = GL.GenTexture();
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, id);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, n, n, 0, PixelFormat.Rgba, PixelType.UnsignedByte, px);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
            glowTex = id;
            return id;
        }

        private static EffAnim MakeFallback()
        {
            EffAnim a = new EffAnim();
            a.Tex = new int[] { GetGlow() };
            a.Frames = 1; a.W = 64; a.H = 64; a.Cx = 0; a.Cy = 0; a.Loop = 1; a.Fallback = true;
            return a;
        }

        public static EffAnim Get(int texId)
        {
            CheckFile();
            EffAnim a;
            if (cache.TryGetValue(texId, out a)) return a;
            a = null;
            try { a = LoadFromProject(texId); } catch { a = null; }
            if (a == null)
            {
                try { a = LoadFromCore(texId); } catch { a = null; }
            }
            if (a == null) { a = MakeFallback(); Log("tex 0x" + texId.ToString("X2") + " : NOT FOUND (project or core) -> glow fallback"); }
            else Log("tex 0x" + texId.ToString("X2") + " : loaded (" + a.Frames + " frame(s), " + a.W + "x" + a.H + ")");
            cache[texId] = a;
            return a;
        }

        private static EffAnim LoadFromProject(int texId)
        {
            File_EFFBLOB_Group eff = DataBase.FileEFF;
            if (eff == null) return null;
            Endianness e = eff.Endian;
            foreach (var kv in eff._Table0.TableLines)
            {
                byte[] l0 = kv.Value.Line;
                if (l0 == null || l0.Length < 2) continue;
                if (EndianBitConverter.ToUInt16(l0, 0, e) != texId) continue;
                ushort order = kv.Value.OrderID;
                byte[] l6 = null;
                foreach (var k6 in eff._Table6.TableLines)
                {
                    if (k6.Value.OrderID == order) { l6 = k6.Value.Line; break; }
                }
                if (l6 == null) return null;
                // the TPL is inside the .EFF itself (Table 5)
                byte[] tplBytes = order < eff.Table5Tpl.Length ? eff.Table5Tpl[order] : null;
                if (tplBytes == null || tplBytes.Length == 0) return null;
                return BuildAnim(null, order, l6, e, tplBytes);
            }
            return null;
        }

        private static string FindCoreEff(string etc)
        {
            try
            {
                string core = Path.Combine(etc, "Core");
                if (!Directory.Exists(core)) { Log("core: folder not found: " + core); return null; }
                string best = null;
                foreach (string f in Directory.GetFiles(core, "*.EFF", SearchOption.AllDirectories))
                {
                    string n = Path.GetFileName(f).ToLowerInvariant();
                    if (n == "core_001.eff" || n == "core_01.eff") return f;
                    if (best == null || n.Contains("core")) best = f;
                }
                if (best == null) Log("core: no .EFF inside " + core);
                else Log("core: using " + best);
                return best;
            }
            catch (Exception ex) { Log("core: search failed " + ex.Message); }
            return null;
        }

        private static void FindCore()
        {
            string key = (CorePathOverride ?? "") + "|" + (Globals.FilePathEFFBLOB ?? "") + "|" + (Globals.DirectoryUHDRE4 ?? "");
            if (coreSearchedFor == key) return;
            coreSearchedFor = key;
            coreIdToOrder = null; coreTable6 = null; coreDir = null; coreTpl = null; coreEst = null; coreModelFiles = null; coreSecond = null;
            ClearCoreModels();

            string path = null;
            byte[] file = null;
            if (!string.IsNullOrEmpty(CorePathOverride) && File.Exists(CorePathOverride)) path = CorePathOverride;

            // [GAME PATH]\BIO4\Etc : Core\core_001.EFF (or core_01.EFF) -> Core.udas -> Core.udas.lfs
            if (path == null && !string.IsNullOrEmpty(Globals.DirectoryUHDRE4))
            {
                string etc = Path.Combine(Globals.DirectoryUHDRE4, "BIO4", "Etc");
                path = FindCoreEff(etc);
                if (path == null)
                {
                    // read in place, nothing is unpacked in the folder of the game
                    string udas = Path.Combine(etc, "Core.udas");
                    if (!File.Exists(udas)) udas += ".lfs";
                    EmArchive archive = File.Exists(udas) ? EmArchive.Get(udas) : null;
                    if (archive != null)
                    {
                        try
                        {
                            file = archive.Read(1, "EFF");
                            path = udas;
                            coreSecond = new EffLibrary(archive.Read(16, "EFF"));
                        }
                        catch (Exception ex) { Log("core: " + udas + ": " + ex.Message); }
                        finally { archive.Close(); }
                    }
                }
            }
            if (path == null)
            {
                Log("core: core EFF NOT FOUND. Game dir = '" + (Globals.DirectoryUHDRE4 ?? "") + "'. Use the menu Set core EFF or extract BIO4\\Etc\\Core.udas");
                return;
            }
            Log("core EFF = " + path);

            Endianness e = Endianness.LittleEndian;
            if (file == null)
            {
                file = File.ReadAllBytes(path);
                string second = Path.Combine(Path.GetDirectoryName(path), "core_016.EFF");
                try { if (File.Exists(second)) coreSecond = new EffLibrary(File.ReadAllBytes(second)); }
                catch (Exception ex) { Log("core: " + second + ": " + ex.Message); }
            }
            using (var fs = new MemoryStream(file))
            {
                var br = new EndianBinaryReader(fs, e);
                var tables = EFF_SPLIT.Extract.ExtractFile(br, e);
                coreIdToOrder = new Dictionary<int, int>();
                for (int i = 0; i < tables.Table00.Entries.Length; i++)
                {
                    byte[] v = tables.Table00.Entries[i].Value;
                    if (v == null || v.Length < 2) continue;
                    int id = EndianBitConverter.ToUInt16(v, 0, e);
                    if (!coreIdToOrder.ContainsKey(id)) coreIdToOrder.Add(id, i);
                }
                // Est ids: core Table 1 line i (id = first ushort) is the Est whose sequence is group i of Table 7 (EspGetEstAddr: position of the id in the id table)
                coreEst = new Dictionary<int, KeyValuePair<byte[], List<byte[]>>>();
                try
                {
                    var t1 = tables.Table01.Entries;
                    var g7 = tables.Table07_Effect_0_Type.Groups;
                    for (int i = 0; i < t1.Length && i < g7.Length; i++)
                    {
                        byte[] v = t1[i].Value;
                        if (v == null || v.Length < 2 || g7[i] == null) continue;
                        int id = EndianBitConverter.ToUInt16(v, 0, e);
                        if (coreEst.ContainsKey(id)) continue;   // the game takes the first match
                        var entries = new List<byte[]>();
                        foreach (var en in g7[i].Entries) if (en.Value != null && en.Value.Length >= 300) entries.Add(en.Value);
                        coreEst.Add(id, new KeyValuePair<byte[], List<byte[]>>(g7[i].Header, entries));
                    }
                }
                catch (Exception ex) { coreEst = null; Log("core: reading Est table failed: " + ex.Message); }
                // Table 10 = effect models (BIN + TPL). Table 4 line i (id = first ushort) is the id of model i.
                coreModelFiles = new Dictionary<int, KeyValuePair<byte[], byte[]>>();
                try
                {
                    fs.Position = 0x2C;   // header: magic, then the offsets of tables 0..10 -> table 10 at 4 + 10 * 4
                    uint off10 = br.ReadUInt32();
                    var models = EFF_SPLIT.UhdExtract.ExtractTable10_MODEL(br, off10, false, e);
                    var t4 = tables.Table04.Entries;
                    for (int i = 0; i < t4.Length && i < models.Length; i++)
                    {
                        byte[] v = t4[i].Value;
                        if (v == null || v.Length < 2 || models[i] == null || models[i].BIN == null) continue;
                        int mid = EndianBitConverter.ToUInt16(v, 0, e);
                        if (coreModelFiles.ContainsKey(mid)) continue;
                        coreModelFiles.Add(mid, new KeyValuePair<byte[], byte[]>(models[i].BIN.Arr, models[i].TPL != null ? models[i].TPL.Arr : null));
                    }
                    Log("core: " + coreModelFiles.Count + " effect model(s) read from the core EFF (table 10 at 0x" + off10.ToString("X") + ")");
                }
                catch (Exception ex) { coreModelFiles = null; Log("core: reading model table failed: " + ex.Message); }
                coreTable6 = new List<byte[]>();
                for (int i = 0; i < tables.Table06.Entries.Length; i++) coreTable6.Add(tables.Table06.Entries[i].Value);
                // Table 5 (TPL files) sits inside the EFF: header = magic, then offsets of tables 0..10 -> table 5 at 0x18
                try
                {
                    fs.Position = 0x18;
                    uint off5 = br.ReadUInt32();
                    coreTpl = EFF_SPLIT.UhdExtract.ExtractTable05_TPL(br, off5, false, e);
                    Log("core: " + (coreTpl == null ? 0 : coreTpl.Length) + " TPL file(s) read from the core EFF (table 5 at 0x" + off5.ToString("X") + ")");
                }
                catch (Exception ex) { coreTpl = null; Log("core: reading TPL table failed: " + ex.Message); }
            }
            if (coreTpl != null) return;
            coreDir = Path.Combine(Path.GetDirectoryName(path), "Effect TPL");
            if (!Directory.Exists(coreDir))
            {
                try
                {
                    string root = Path.GetDirectoryName(path);
                    var found = Directory.GetDirectories(root, "Effect TPL", SearchOption.AllDirectories);
                    if (found.Length > 0) coreDir = found[0];
                }
                catch { }
            }
        }

        /// <summary>Model (EFM) of the core EFF by its model id (the Tex_id of the effect entry). null when it is not available.</summary>
        public static Model3D GetCoreModel(int modelId)
        {
            Model3D m;
            if (coreModelCache.TryGetValue(modelId, out m)) return m;
            if (coreModelFailed.Contains(modelId)) return null;
            FindCore();
            KeyValuePair<byte[], byte[]> kv;
            if (coreModelFiles == null || !coreModelFiles.TryGetValue(modelId, out kv))
            {
                coreModelFailed.Add(modelId);
                Log("aura: model 0x" + modelId.ToString("X2") + " is not in the core EFF Table 4/10");
                return null;
            }
            m = EffTable4LinkedModels.LoadFromBytes(kv.Key, kv.Value, "EFF_CoreModel_" + modelId);
            if (m == null) { coreModelFailed.Add(modelId); Log("aura: model 0x" + modelId.ToString("X2") + " could not be decoded"); return null; }
            Log("aura: model 0x" + modelId.ToString("X2") + " loaded (" + m.meshes.Count + " mesh(es))");
            coreModelCache[modelId] = m;
            return m;
        }

        /// <summary>False: item auras and nearly all enemy effects have no textures.</summary>
        public static bool HasCore() { CheckFile(); FindCore(); return coreIdToOrder != null; }

        /// <summary>Group (header + entries) of the Est <paramref name="estId"/> of the core EFF, or false when the core EFF is not available.</summary>
        public static bool TryGetCoreEst(int estId, out byte[] header, out List<byte[]> entries)
        {
            header = null; entries = null;
            FindCore();
            KeyValuePair<byte[], List<byte[]>> kv;
            if (coreEst == null || !coreEst.TryGetValue(estId, out kv)) return false;
            header = kv.Key; entries = kv.Value;
            return true;
        }

        public static EffAnim Get(EffParticle p)
        {
            return Get(p.Run, p.TexId, p.Core);
        }

        public static EffAnim Get(EffGroupRun run, int texId, bool core)
        {
            return run != null && run.Library != null ? GetForEnemy(run.Library, texId) : Get(texId, core);
        }

        /// <summary>
        /// The game has one table of texture ids for all .EFF files (espTexRegist): the first file that brings an id keeps it, and the core
        /// EFF is the first one. The archives of the enemies only bring what the core does not have: the torch of em10 is Est 0x14 of em10,
        /// but its flame is a texture of the core.
        /// </summary>
        private static EffAnim GetForEnemy(EffLibrary own, int texId)
        {
            CheckFile();
            FindCore();
            if (coreIdToOrder != null && coreIdToOrder.ContainsKey(texId)) return Get(texId, true);
            EffAnim a = coreSecond == null ? null : coreSecond.GetTexture(texId);
            return a ?? own.GetTexture(texId);
        }

        /// <summary>Texture of a particle: effects of the core EFF (item auras) use the texture ids of the core, never the project ones.</summary>
        public static EffAnim Get(int texId, bool core)
        {
            if (!core) return Get(texId);
            CheckFile();
            EffAnim a;
            if (coreCache.TryGetValue(texId, out a)) return a;
            try { a = LoadFromCore(texId); } catch { a = null; }
            if (a == null) a = MakeFallback();
            coreCache[texId] = a;
            return a;
        }

        private static EffAnim LoadFromCore(int texId)
        {
            FindCore();
            if (coreIdToOrder == null || coreTable6 == null) return null;
            int order;
            if (!coreIdToOrder.TryGetValue(texId, out order)) { Log("core: texture id 0x" + texId.ToString("X2") + " is not in core Table 0"); return null; }
            if (order >= coreTable6.Count) return null;
            EffAnim ca = BuildAnim(coreDir, order, coreTable6[order], Endianness.LittleEndian,
                (coreTpl != null && order < coreTpl.Length && coreTpl[order] != null) ? coreTpl[order].Arr : null);
            if (ca == null) Log("core: tex 0x" + texId.ToString("X2") + " -> TPL '" + order + ".tpl' in '" + coreDir + "' missing or its pack (e.g. ImagePackHD\\07000000.pack) could not be read");
            return ca;
        }

        internal static EffAnim BuildAnim(string tplDir, int order, byte[] t6, Endianness e, byte[] tplBytes = null)
        {
            if (t6 == null || t6.Length < 12) return null;
            UhdTPL tpl;
            if (tplBytes != null && tplBytes.Length > 0)
            {
                using (MemoryStream ms = new MemoryStream(tplBytes))
                {
                    tpl = UhdTplDecoder.Decoder(ms, 0, out long end2, false);
                }
            }
            else
            {
                string tplPath = Path.Combine(tplDir ?? "", order.ToString() + ".tpl");
                if (!File.Exists(tplPath)) return null;
                using (FileStream fs = new FileStream(tplPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    tpl = UhdTplDecoder.Decoder(fs, 0, out long end, false);
                }
            }
            if (tpl == null || tpl.TplArray == null || tpl.TplArray.Length == 0) return null;

            int count = EndianBitConverter.ToUInt16(t6, 8, e);
            if (count <= 0 || count > tpl.TplArray.Length) count = tpl.TplArray.Length;

            EffAnim a = new EffAnim();
            a.Tex = new int[count];
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                TplInfo info = tpl.TplArray[i];
                int id = EffTable4LinkedModels.GetOrLoadTextureIdGL(info.PackID, info.TextureID);
                a.Tex[i] = id > 0 ? id : 0;
                if (id <= 0) Log("pack 0x" + info.PackID.ToString("X8") + " image " + info.TextureID + " could not be loaded (ImagePackHD\\" + info.PackID.ToString("X8") + ".pack[.lfs] missing?)");
                if (a.Tex[i] != 0) any = true;
            }
            if (!any) return null;
            a.Frames = count;
            a.W = EndianBitConverter.ToUInt16(t6, 0, e);
            a.H = EndianBitConverter.ToUInt16(t6, 2, e);
            a.Cx = EndianBitConverter.ToUInt16(t6, 4, e);
            a.Cy = EndianBitConverter.ToUInt16(t6, 6, e);
            a.Loop = t6[11] & 3;
            if (a.W == 0) a.W = tpl.TplArray[0].width;
            if (a.H == 0) a.H = tpl.TplArray[0].height;
            return a;
        }
    }

    internal sealed class EffParticle
    {
        public bool Alive;
        public byte Id, TexId;
        public bool Core;           // spawned by a core EFF effect (item aura): textures come from the core EFF
        public EffGroupRun Run;     // the effect group that spawned this particle (used for picking in Show In Game)
        public uint Tool;
        public Vector3 Pos, Speed, SpeedPlus, Ang, AngPlus;   // game units / radians
        public float DSpeed;
        public float SizeX, SizeY, SizeMul, SizePlus, DSizePlus;
        public byte StartR, StartG, StartB, StartA;
        public float R, G, B, A, DR, DG, DB, DA;
        public byte Blend;
        public ushort ColMaxCnt, ColStartCnt, PosStartCnt, SizeStartCnt, LifeMax, LifeTime;
        public byte PtnNo, AnmRate;
        public ushort AnmCnt;
        public byte ShimmerType, ShimPow;
        public Vector3 Dist;        // type 0x0B (Vec0 at 0xD8)
        public float JitX, JitY;    // type 0x0B random jitter of this tick
        public bool Visible;        // false for effects that are not emulated
        public byte Type;           // offset 0x03
        public float WPow, WSpd, WTheta;     // type 0x05 (wobble)
        public Vector3[] Trail;              // type 0x09 (ribbon trail) ring buffer
        public int TrailMax, TrailN, TrailRno, TrailTick;
        public byte TrailFlg;

        // ---- extra data for the special types (part 2)
        public byte W0, W1, W2, W3;                  // Work8 (0xC8..0xCB)
        public int W32a, W32b, W32c;                 // Work32 (0xCC, 0xD0, 0xD4)
        public Vector3 Vec1, Vec2;                   // 0xE4, 0xF0 (Dist = Vec0 at 0xD8)
        public byte HitType, EstCall;                // 0xFC, 0xFD
        public byte Parts;
        public bool Screen;                          // drawn in screen space (512x448 game coordinates)
        public bool InGroup;                         // parent = group matrix (0xFF)
        public Matrix4 GroupRot = Matrix4.Identity;
        public Vector3 GroupOffset;
        public Vector3 Origin, Speed0, SpeedPlus0;   // spawn state (type 0x01 analytic strip, 0x02)
        public float DSpeed0;
        public Vector3 Ang0;
        public Vector3 SwAdd, SwDist, SwTime; public float SwTimer;   // type 0x48 (cEsp48: swaying tree / leaves)
        public float Range15, DelRatio15, MinY15, Fade = 1f; public byte DelNear15, DelFar15;   // type 0x15 (dust / snow that wraps around the camera)
        public float Mul14, Base14; public bool Bad;                  // type 0x14 (light shaft that lies on the floor and turns to the camera)
        public Vector3 Local17;                                       // type 0x17: position in camera space (follows the camera)
        public int Wari, Long;                       // type 0x01
        public int MaxPts;                           // type 0x03
        public float DivX = 1f, DivY = 1f, SpdX, SpdY, ScrX, ScrY;   // type 0x08
        public Vector3[] Hist;                       // type 0x03 / 0x12 / 0x16 positions (index 0 = newest)
        public Vector3[] HistSpd;                    // type 0x16
        public int HistN;
        public float RopeMaxLen, RopeNen, RopeDel;   // type 0x16
        // type 0x06 (path)
        public EffPath Path;
        public float PathDist, PathSpeed, PathAccel;
        public byte PathFlg;
        public int StopCnt;
        public Matrix4 PathMat = Matrix4.Identity;
        public Vector3 LocalPos;

        public EffParticle CloneShallow()
        {
            EffParticle c = (EffParticle)MemberwiseClone();
            if (Hist != null) c.Hist = (Vector3[])Hist.Clone();
            if (HistSpd != null) c.HistSpd = (Vector3[])HistSpd.Clone();
            if (Trail != null) c.Trail = (Vector3[])Trail.Clone();
            return c;
        }
    }

    internal sealed class EffGroupRun
    {
        public List<byte[]> Entries = new List<byte[]>();
        public int Ptr;
        public int TimeCnt;
        public Vector3 Offset;
        public Matrix4 Rot = Matrix4.Identity;
        public uint Seed = 0x12345678;
        public bool Core;           // item aura (Est of the core EFF)
        public EffLibrary Library;  // effect of an enemy archive
        public EnemyEffects.Shown Enemy; // hangs on enemies: positions are relative to the model part
        public int Wait;                 // ticks before the first entry
        public bool Timed;               // Playback starts it again
        public int PickListId = -1; // picking list id of the owner Effect Group node (9 = Table 7, 10 = Table 8, 3 = ITA item of an aura), -1 = not pickable
        public ushort PickId;       // ObjLineRef of that node
    }

    internal sealed class EffGen
    {
        public byte[] Line;
        public EffGroupRun Group;
        public uint Seed;
        public int NextCnt;
        public int Time;
        public int Life;      // 0 = forever
    }

    // Filter06 ("rain" streaks, espgen ctrl 0x44 with Id != 0): world space line streaks that live in a box in front of the camera
    internal static class EffRain
    {
        public static bool Active;
        public static int Num;
        public static Vector3[] Pos = new Vector3[0x800];
        public static Vector3[] Spd = new Vector3[0x800];
        public static byte[] Alpha = new byte[0x800];
        public static byte R, G, B, A, Min;
        public static float DAlpha, StartA, Len;
        public static int CurR, CurG, CurB, CurA;
        // camera in game units (set every frame by the renderer)
        public static Vector3 Cam = Vector3.Zero, Right = Vector3.UnitX, Up = Vector3.UnitY, Fwd = -Vector3.UnitZ;
        private const float F0 = 5000f, F1 = 2500f, F2 = 2500f, F3 = 5000f;

        public static void Clear() { Active = false; Num = 0; StartA = 0; CurA = 0; }

        public static void Set(byte[] l, Random rng)
        {
            // Espgen44_SetFreeWork -> Filter06SetParam
            int num = 0x64 * (l[0xC8] + 1);
            if (num > 0x800) num = 0x800;
            Num = num;
            Vector3 spd = new Vector3(BitConverter.ToSingle(l, 0x24), BitConverter.ToSingle(l, 0x28), BitConverter.ToSingle(l, 0x2C));
            Vector3 rs = new Vector3(BitConverter.ToSingle(l, 0x34), BitConverter.ToSingle(l, 0x38), BitConverter.ToSingle(l, 0x3C));
            for (int i = 0; i < num; i++)
            {
                // cParticle06::init
                Pos[i] = new Vector3(
                    Cam.X + R11(rng) * (F0 * 10f) + i * 500f,
                    Cam.Y + R11(rng) * (F0 * 10f) + i * 500f,
                    Cam.Z + R11(rng) * (F0 * 10f) + i * 500f);
                Alpha[i] = 0x80;
                Spd[i] = new Vector3(spd.X + R11(rng) * rs.X, spd.Y + R11(rng) * rs.Y, spd.Z + R11(rng) * rs.Z);
            }
            BaseAlphaFix();
            StartA = 0f;
            R = l[0x9C]; G = l[0x9D]; B = l[0x9E]; A = l[0x9F];
            DAlpha = BitConverter.ToSingle(l, 0xAC);
            Len = BitConverter.ToSingle(l, 0x88) * 0.005f;
            Min = l[0xC9];
            Active = true;
        }
        private static void BaseAlphaFix() { }
        private static float R11(Random rng) { return (float)(rng.NextDouble() * 2.0 - 1.0); }

        public static void Tick()
        {
            if (!Active || Num == 0) return;
            for (int i = 0; i < Num; i++) Move(i);
            CurR = R; CurG = G; CurB = B;
            StartA = (A - StartA) * DAlpha + StartA;
            CurA = (int)StartA;
        }

        private static void Move(int i)
        {
            Vector3 p = Pos[i] + Spd[i];
            Vector3 a = p - Cam;
            float d = Vector3.Dot(a, Right);
            float w = F1 + F1;
            float v5 = d < 0f ? (d - F1) / w : (d + F1) / w;
            if ((int)v5 != 0) p -= Right * (w * (int)v5);

            a = p - Cam;
            d = Vector3.Dot(a, Up);
            w = F2 + F2;
            float v10 = d < 0f ? (d - F2) / w : (d + F2) / w;
            if ((int)v10 != 0) p -= Up * (w * (int)v10);

            a = p - Cam;
            d = Vector3.Dot(a, Fwd);
            float v13 = d / F3;
            int v14 = d < 0f ? (int)v13 - 1 : (int)v13;
            if (v14 != 0)
            {
                p -= Fwd * (F3 * v14);
                d = Vector3.Dot(p - Cam, Fwd);
            }
            Pos[i] = p;

            float v27 = d <= 0.0001f ? 255f : 255f / (d / 800f);
            if (v27 > 255f) v27 = 255f;
            int v15 = Alpha[i] * (byte)(int)v27;
            int al = v15 / 0x100;
            al = (CurA * (byte)al) >> 8;
            if ((byte)al < Min) al = Min;
            Alpha[i] = (byte)al;
        }
    }

    internal static partial class EffSim
    {
        public const int MaxParticles = 4000;
        public static readonly List<EffParticle> Particles = new List<EffParticle>();
        public static readonly List<EffMesh> Meshes = new List<EffMesh>();
        private static readonly List<EffGroupRun> groups = new List<EffGroupRun>();
        private static readonly List<EffGen> gens = new List<EffGen>();

        private static ulong lastSig = 0;
        private static object lastFile;
        private static System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        private static double lastTime = 0;
        private static double acc = 0;
        private static Random rng = new Random(1234);

        public static float Rnd(ref uint seed)
        {
            seed = 0x19660Du * seed + 0x3C6EF35Fu;
            return (1f + (seed & 0x7FFFFFu) / 8388608f) * 2f - 3f;
        }

        // ------------------------------------------------------------------ build

        public static void Rebuild()
        {
            warmTicks = 0;
            Particles.Clear(); groups.Clear(); gens.Clear(); EffRain.Clear();
            turns.Clear(); turnTime = 0;
            foreach (EffMesh mm in Meshes) mm.Delete();
            Meshes.Clear(); EffPaths.Reset(); ModelObjs.Clear(); timed.Clear();
            rng = new Random(1234);
            File_EFFBLOB_Group f = DataBase.FileEFF;
            bool roomEff = f != null && Globals.RenderFileEFFBLOB && Globals.EffShowInGame;
            if (!roomEff && auraItems.Count == 0 && EnemyEffects.Current.Count == 0) return;

            roomT7.Clear(); calledT7.Clear();
            if (roomEff)
            {
                foreach (var en in f._TableEffectEntry.EffectEntry)
                {
                    byte[] el = en.Value.Line;
                    if (el != null && el.Length >= 300 && el[1] == 0x0C && el[0xC8] == 1) calledT7.Add(el[0xC9]);
                }
            }
            if (roomEff)
            {
                BuildGroups(f, f._Table7_Effect0_Group.Table_Effect_Group, EffectEntryTableID.Table7);
                BuildGroups(f, f._Table8_Effect1_Group.Table_Effect_Group, EffectEntryTableID.Table8);
            }
            EffTextureLibrary.Log("aura: " + auraItems.Count + " item(s) with an aura");
            BuildAuraGroups();
            BuildEnemyGroups();

            // the game runs 200 extra ticks when a room loads, so smoke/fire is already "warm"
            warmTicks = 200;
            WarmUp();
        }

        private static int warmTicks;
        private const int WarmMilliseconds = 6;

        /// <summary>
        /// With many particles the 200 ticks take a long time, and they are needed again after every change (undo, dragging an
        /// effect). So each picture only does a part of them.
        /// </summary>
        private static void WarmUp()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            do { Tick(); warmTicks--; } while (warmTicks > 0 && watch.ElapsedMilliseconds < WarmMilliseconds);
            if (warmTicks <= 0 && EffPlayback.On) { EffPlayback.Restart(); StartTimed(); }
        }

        /// <summary>The effects are not in their usual state yet: draw again.</summary>
        internal static bool IsWarming { get { return warmTicks > 0; } }

        // ------------------------------------------------------------------ View > EFF Options > Playback

        private static readonly List<EffGroupRun> timed = new List<EffGroupRun>();
        private static int playedCycle;
        private static long playedTicks;

        /// <summary>What has a delay or an end begins again, all at the same moment. The rest goes on.</summary>
        private static void StartTimed()
        {
            groups.RemoveAll(g => g.Timed);
            gens.RemoveAll(g => g.Group.Timed);
            Particles.RemoveAll(p => p.Run != null && p.Run.Timed);
            ModelObjs.RemoveAll(o => o.Run != null && o.Run.Timed);
            foreach (EffMesh m in Meshes.Where(m => m.Run != null && m.Run.Timed).ToArray()) { m.Delete(); Meshes.Remove(m); }
            foreach (EffGroupRun g in timed)
            {
                g.Ptr = g.TimeCnt = g.Wait = 0;
                g.Seed = 0x12345678;
                groups.Add(g);
            }
            playedCycle = EffPlayback.Cycle;
            playedTicks = 0;
        }

        /// <summary>The entries that never end run for themselves, so the group can begin again without them.</summary>
        private static EffGroupRun SplitTimed(EffGroupRun run)
        {
            var other = new EffGroupRun { Offset = run.Offset, Rot = run.Rot, PickListId = run.PickListId, PickId = run.PickId, Timed = true };
            other.Entries.AddRange(run.Entries.Where(l => !EffPlayback.IsSteady(l)));
            run.Entries.RemoveAll(l => !EffPlayback.IsSteady(l));
            if (other.Entries.Count > 0) timed.Add(other);
            return run;
        }

        // ------------------------------------------------------------------ item auras (View > Item Options > Show Aura Type How in Game)

        private static List<ItemAura.AuraItem> auraItems = new List<ItemAura.AuraItem>();

        /// <summary>One group runner per Est of the aura, built from the core EFF (see ItemAura for where every id comes from).</summary>
        private static void BuildAuraGroups()
        {
            uint n = 0;
            foreach (ItemAura.AuraItem item in auraItems)
            {
                n++;
                int[] ests = ItemAura.EstIds(item.Effect);
                for (int k = 0; k < ests.Length; k++)
                {
                    byte[] header; List<byte[]> entries;
                    if (!EffTextureLibrary.TryGetCoreEst(ests[k], out header, out entries))
                    {
                        EffTextureLibrary.Log("aura: Est 0x" + ests[k].ToString("X2") + " not found in the core EFF (core EFF missing? use the menu Set core EFF)");
                        continue;
                    }
                    EffGroupRun run = new EffGroupRun();
                    run.Core = true;
                    run.PickListId = 3; // a click on the aura selects its item
                    run.PickId = item.Id;
                    run.Seed = 0x12345678u + n * 7919u + (uint)k;
                    Vector3 off = item.PosGame + new Vector3(0f, ItemAura.EstYOffset(item.Effect, k), 0f);
                    if (header != null && header.Length >= 36)
                    {
                        // EstSet: when the caller gives a position (pOfs) it REPLACES the offset of the group header (it is not added to it);
                        // the angle of the header is used because the aura passes no angle
                        float ax = BitConverter.ToSingle(header, 24) * 0.017444445f;
                        float ay = BitConverter.ToSingle(header, 28) * 0.017444445f;
                        float az = BitConverter.ToSingle(header, 32) * 0.017444445f;
                        run.Rot = Matrix4.CreateRotationZ(az) * Matrix4.CreateRotationX(ax) * Matrix4.CreateRotationY(ay);
                    }
                    run.Offset = off;
                    foreach (byte[] l in entries) run.Entries.Add((byte[])l.Clone());
                    EffTextureLibrary.Log("aura: item eff " + item.Effect + " Est 0x" + ests[k].ToString("X2") + " -> " + run.Entries.Count + " entr(y/ies)");
                    for (int q = 0; q < run.Entries.Count && q < 6; q++)
                        EffTextureLibrary.Log("aura:   Est 0x" + ests[k].ToString("X2") + " entry " + q + ": kind=" + run.Entries[q][0x108] + " id=0x" + run.Entries[q][1].ToString("X2") + " tex=0x" + run.Entries[q][2].ToString("X2") + " parts=0x" + run.Entries[q][7].ToString("X2"));
                    if (run.Entries.Count > 0) groups.Add(run);
                }
            }
        }

        private static void BuildEnemyGroups()
        {
            uint n = 0;
            foreach (EnemyEffects.Shown shown in EnemyEffects.Current)
            {
                byte[] header; List<byte[]> entries;
                bool found = shown.Library != null ? shown.Library.TryGetEst(shown.Est, out header, out entries)
                    : EffTextureLibrary.TryGetCoreEst(shown.Est, out header, out entries);
                if (!found) { EmModels.Log("enemy effect " + shown.Est.ToString("X2") + " not found"); continue; }
                var run = new EffGroupRun { Core = shown.Library == null, Library = shown.Library, Enemy = shown, Seed = 0x12345678u + ++n * 7919u };
                // a position given to EstSet takes the place of the one in the header
                if (header != null && header.Length >= 36 && shown.On != EffectPlace.Ground && shown.On != EffectPlace.Bone)
                {
                    run.Offset = new Vector3(BitConverter.ToSingle(header, 12), BitConverter.ToSingle(header, 16), BitConverter.ToSingle(header, 20));
                    float ax = BitConverter.ToSingle(header, 24) * 0.017444445f, ay = BitConverter.ToSingle(header, 28) * 0.017444445f, az = BitConverter.ToSingle(header, 32) * 0.017444445f;
                    run.Rot = Matrix4.CreateRotationZ(az) * Matrix4.CreateRotationX(ax) * Matrix4.CreateRotationY(ay);
                }
                foreach (byte[] l in entries) run.Entries.Add((byte[])l.Clone());
                if (run.Entries.Count == 0) continue;
                groups.Add(run);
                if (shown.Turns > 0) { run.Wait = shown.Turn * TurnTicks; turns.Add(run); }
            }
        }

        private const int TurnTicks = 75;  // 2.5 seconds for every attack, hit or death
        private static readonly List<EffGroupRun> turns = new List<EffGroupRun>();
        private static int turnTime;

        /// <summary>Attacks, hits and deaths of enemies: when the last one is over all of them start again.</summary>
        private static void StepTurns()
        {
            if (turns.Count == 0) return;
            turnTime++;
            foreach (EffGroupRun run in turns)
            {
                int time = turnTime % (run.Enemy.Turns * TurnTicks);
                if (time == (run.Enemy.Turn + 1) * TurnTicks % (run.Enemy.Turns * TurnTicks)) StopRun(run);
                if (turnTime > run.Enemy.Turns * TurnTicks - 1 && time == run.Enemy.Turn * TurnTicks) { StopRun(run); run.Ptr = run.TimeCnt = run.Wait = 0; groups.Add(run); }
            }
        }

        /// <summary>What a turn left behind and would stay forever (generators and particles without an end).</summary>
        private static void StopRun(EffGroupRun run)
        {
            groups.Remove(run);
            gens.RemoveAll(x => x.Group.Enemy == run.Enemy);
            Particles.RemoveAll(x => x.Run != null && x.Run.Enemy == run.Enemy);
        }

        /// <summary>
        /// Ids (ObjLineRef) of the nodes of that tree group the user hid with H / Hide Selected. Hidden groups and entries are not
        /// simulated in Show In Game, so their effect disappears (fog, smoke, rain...) and comes back when they are shown again.
        /// </summary>
        internal static HashSet<ushort> HiddenIds(System.Windows.Forms.TreeNode group)
        {
            var ids = new HashSet<ushort>();
            if (group == null || DataBase.HiddenNodes.Count == 0) return ids;
            foreach (System.Windows.Forms.TreeNode n in group.Nodes)
            {
                Class.TreeNodeObj.Object3D o = n as Class.TreeNodeObj.Object3D;
                if (o != null && DataBase.HiddenNodes.ContainsKey(n.GetHashCode())) ids.Add(o.ObjLineRef);
            }
            return ids;
        }

        private static void BuildGroups(File_EFFBLOB_Group f, Dictionary<ushort, (byte[] Line, ushort OrderID)> table, EffectEntryTableID tid)
        {
            Endianness e = f.Endian;
            HashSet<ushort> hiddenGroups = HiddenIds(tid == EffectEntryTableID.Table7 ? (System.Windows.Forms.TreeNode)DataBase.NodeEFF_Table7_Effect_0 : DataBase.NodeEFF_Table8_Effect_1);
            HashSet<ushort> hiddenEntries = HiddenIds(DataBase.NodeEFF_EffectEntry);
            foreach (var g in table)
            {
                if (hiddenGroups.Contains(g.Key)) continue;
                byte[] gl = g.Value.Line;
                EffGroupRun run = new EffGroupRun();
                run.PickListId = tid == EffectEntryTableID.Table7 ? 9 : 10;
                run.PickId = g.Key;
                if (gl != null && gl.Length >= 34)
                {
                    // the editor group line = game header without its first 2 bytes
                    run.Offset = new Vector3(EndianBitConverter.ToSingle(gl, 10, e), EndianBitConverter.ToSingle(gl, 14, e), EndianBitConverter.ToSingle(gl, 18, e));
                    float ax = EndianBitConverter.ToSingle(gl, 22, e) * 0.017444445f;
                    float ay = EndianBitConverter.ToSingle(gl, 26, e) * 0.017444445f;
                    float az = EndianBitConverter.ToSingle(gl, 30, e) * 0.017444445f;
                    run.Rot = Matrix4.CreateRotationZ(az) * Matrix4.CreateRotationX(ax) * Matrix4.CreateRotationY(ay);
                }
                var list = new List<KeyValuePair<ushort, byte[]>>();
                foreach (var en in f._TableEffectEntry.EffectEntry)
                {
                    if (en.Value.TableID != tid || en.Value.GroupOrderID != g.Value.OrderID) continue;
                    if (en.Value.Line == null || en.Value.Line.Length < 300) continue;
                    if (hiddenEntries.Contains(en.Key)) continue;
                    list.Add(new KeyValuePair<ushort, byte[]>(en.Value.EntryOrderID, en.Value.Line));
                }
                list.Sort((a, b) => a.Key.CompareTo(b.Key));
                foreach (var kv in list) run.Entries.Add(kv.Value);
                if (run.Entries.Count > 0)
                {
                    if (tid == EffectEntryTableID.Table7)
                    {
                        EstTemplate t = new EstTemplate();
                        t.Entries.AddRange(run.Entries); t.Offset = run.Offset; t.Rot = run.Rot;
                        roomT7[g.Value.OrderID] = t;
                        if (calledT7.Contains(g.Value.OrderID)) continue;   // only runs when an Esp0c calls it
                    }
                    if (EffPlayback.On && SplitTimed(run).Entries.Count == 0) continue;
                    groups.Add(run);
                }
            }
        }

        // ------------------------------------------------------------------ update

        /// <summary>Returns true when something changed and the simulation was rebuilt.</summary>
        public static void Update(bool animate)
        {
            File_EFFBLOB_Group f = DataBase.FileEFF;
            EffTextureLibrary.CheckFile();
            List<ItemAura.AuraItem> newAuras = ItemAura.Collect();
            ulong sig = f == null ? 0UL : ComputeSig2(f);
            sig = (sig ^ ItemAura.Signature(newAuras)) * 1099511628211UL;
            sig = (sig ^ (Globals.RenderFileEFFBLOB && Globals.EffShowInGame ? 3UL : 5UL)) * 1099511628211UL;
            sig = (sig ^ EnemyEffects.Signature()) * 1099511628211UL;
            sig = (sig ^ (EffPlayback.On ? 7UL : 11UL)) * 1099511628211UL;
            auraItems = newAuras;
            if (!object.ReferenceEquals(lastFile, f) || sig != lastSig)
            {
                lastFile = f; lastSig = sig;
                Rebuild();
                lastTime = clock.Elapsed.TotalSeconds; acc = 0;
            }
            else if (warmTicks > 0)
            {
                WarmUp();
                lastTime = clock.Elapsed.TotalSeconds; acc = 0;
            }
            if (warmTicks > 0) return;
            double now = clock.Elapsed.TotalSeconds;
            double dt = now - lastTime;
            lastTime = now;
            if (EffPlayback.On)
            {
                acc = 0;
                if (EffPlayback.Cycle != playedCycle) StartTimed();
                for (int i = 0; playedTicks < EffPlayback.Tick && i < 30; i++, playedTicks++) Tick();
                playedTicks = EffPlayback.Tick;
                return;
            }
            // Animate EFF is only for the effects of the room; enemies and item auras always move
            roomStill = !animate;
            if (roomStill && auraItems.Count == 0 && EnemyEffects.Current.Count == 0) { roomStill = false; return; }
            if (dt > 0.25) dt = 0.25;
            acc += dt;
            int n = 0;
            while (acc >= 1.0 / 30.0 && n < 8)
            {
                acc -= 1.0 / 30.0;
                Tick();
                n++;
            }
            roomStill = false;
            if (acc > 1.0 / 30.0) acc = 0;
        }

        private static ulong ComputeSig2(File_EFFBLOB_Group f)
        {
            ulong h = 1469598103934665603UL;
            foreach (ushort id in HiddenIds(DataBase.NodeEFF_Table7_Effect_0)) h = (h ^ id ^ 0x7000UL) * 1099511628211UL;
            foreach (ushort id in HiddenIds(DataBase.NodeEFF_Table8_Effect_1)) h = (h ^ id ^ 0x8000UL) * 1099511628211UL;
            foreach (ushort id in HiddenIds(DataBase.NodeEFF_EffectEntry)) h = (h ^ id ^ 0xE000UL) * 1099511628211UL;
            foreach (var kv in f._TableEffectEntry.EffectEntry)
            {
                h = (h ^ kv.Key) * 1099511628211UL;
                h = (h ^ kv.Value.GroupOrderID) * 1099511628211UL;
                h = (h ^ kv.Value.EntryOrderID) * 1099511628211UL;
                h = (h ^ (ulong)(int)kv.Value.TableID) * 1099511628211UL;
                byte[] l = kv.Value.Line;
                for (int i = 0; i < l.Length; i++) h = (h ^ l[i]) * 1099511628211UL;
            }
            foreach (var kv in f._Table7_Effect0_Group.Table_Effect_Group)
            {
                h = (h ^ kv.Value.OrderID) * 1099511628211UL;
                byte[] l = kv.Value.Line;
                for (int i = 0; i < l.Length; i++) h = (h ^ l[i]) * 1099511628211UL;
            }
            foreach (var kv in f._Table8_Effect1_Group.Table_Effect_Group)
            {
                h = (h ^ kv.Value.OrderID) * 1099511628211UL;
                byte[] l = kv.Value.Line;
                for (int i = 0; i < l.Length; i++) h = (h ^ l[i]) * 1099511628211UL;
            }
            return h;
        }

        private static bool roomStill;

        /// <summary>False for what belongs to the room while Animate EFF is off.</summary>
        private static bool Moves(EffGroupRun run) { return !roomStill || (run != null && (run.Core || run.Enemy != null)); }

        private static void Tick()
        {
            StepTurns();

            // 1) group runners (espgen10): fire the entries whose Set_time was reached
            for (int gi = groups.Count - 1; gi >= 0; gi--)
            {
                EffGroupRun g = groups[gi];
                if (!Moves(g)) continue;
                if (g.Wait > 0) { g.Wait--; continue; }
                while (g.Ptr < g.Entries.Count)
                {
                    byte[] l = g.Entries[g.Ptr];
                    int setTime = l[4] | (l[5] << 8);
                    if (setTime > g.TimeCnt) break;
                    Fire(g, l);
                    g.Ptr++;
                }
                if (g.Ptr >= g.Entries.Count) groups.RemoveAt(gi);
                else g.TimeCnt++;
            }

            // 2) emitters (espgen00)
            for (int i = gens.Count - 1; i >= 0; i--)
            {
                if (Moves(gens[i].Group) && !UpdateGen(gens[i])) gens.RemoveAt(i);
            }

            // 2b) rain streak filter
            if (!roomStill) EffRain.Tick();
            for (int mi = 0; mi < Meshes.Count; mi++) if (Moves(Meshes[mi].Run)) Meshes[mi].Step();
            StepModelObjs();

            // 3) particles
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                EffParticle p = Particles[i];
                if (Moves(p.Run) && !MoveParticle(p))
                {
                    Particles[i] = Particles[Particles.Count - 1];
                    Particles.RemoveAt(Particles.Count - 1);
                }
            }
        }

        // ------------------------------------------------------------------ Esp0c (Est caller: lightning, etc.)

        private sealed class EstTemplate { public List<byte[]> Entries = new List<byte[]>(); public Vector3 Offset; public Matrix4 Rot = Matrix4.Identity; }
        private static readonly Dictionary<int, EstTemplate> roomT7 = new Dictionary<int, EstTemplate>();   // Est id (= group order) -> group of Table 7
        private static readonly HashSet<int> calledT7 = new HashSet<int>();                                  // groups of Table 7 that an Esp0c calls: they only run when called

        /// <summary>
        /// cEsp0c::move -> EstSet_0(owner = Work8[0], id = Work8[1], pOfs = particle position, pAng = particle angle).
        /// owner 1 = the room EFF (Est id = Table 7 group), owner 0 = core EFF. The position REPLACES the offset of the called group.
        /// r11c: the rain/lightning emitters (Table 8 groups 5-11, Table 7 groups 1/6/10) call Table 7 groups 4, 7, 9 (bolts) and 2/12 (flashes).
        /// </summary>
        private static void CallEst(EffGroupRun g, byte[] l, ref uint seed)
        {
            if (groups.Count >= 300) return;
            int owner = l[0xC8], no = l[0xC9];
            Vector3 pos = Spread(l, 0x0C, 0x18, ref seed);
            Vector3 ang = Spread(l, 0x58, 0x64, ref seed) * 0.017444445f;
            Vector3 world = g.Core || g.Enemy != null ? pos : EffMath.Xform(pos, g.Rot) + g.Offset;
            if (l[0xCA] != 0) { /* floor snap (Work8[2]) needs room collision: not emulated, the emitter height is used */ }
            EffGroupRun run = new EffGroupRun();
            run.Seed = (uint)rng.Next();
            run.Timed = g.Timed;
            run.Core = false;
            run.Enemy = g.Enemy;
            run.Offset = world;
            run.Rot = Matrix4.CreateRotationZ(ang.Z) * Matrix4.CreateRotationX(ang.X) * Matrix4.CreateRotationY(ang.Y);
            if (g.Library != null && owner > 1)
            {
                byte[] header; List<byte[]> entries;
                if (!g.Library.TryGetEst(no, out header, out entries)) return;
                run.Library = g.Library;
                foreach (byte[] e in entries) run.Entries.Add((byte[])e.Clone());
            }
            else if (owner == 1)
            {
                if (g.Enemy != null) return;
                EstTemplate t;
                if (!roomT7.TryGetValue(no, out t)) return;
                foreach (byte[] e in t.Entries) run.Entries.Add((byte[])e.Clone());
            }
            else if (owner == 0)
            {
                byte[] header; List<byte[]> entries;
                if (!EffTextureLibrary.TryGetCoreEst(no, out header, out entries)) return;
                run.Core = true;
                foreach (byte[] e in entries) run.Entries.Add((byte[])e.Clone());
            }
            else return;
            if (run.Entries.Count > 0) groups.Add(run);
        }

        private static void Fire(EffGroupRun g, byte[] l)
        {
            int kind = l[0x108];
            if (kind == 0)
            {
                if (g.Core && g.Enemy == null && l[1] == 0xFF) SpawnModelObj(g, l, ref g.Seed);   // item aura column (EFM of the core EFF)
                else SpawnParticle(g, l, ref g.Seed, 1f, 1f, 1f, false, 0f);
            }
            else if (kind == 1)
            {
                int ctrl = l[0x109];
                if (g.Enemy != null && ctrl != 0 && ctrl != 2) return; // water and rain are not part of an enemy
                if (ctrl == 0x44)
                {
                    // Espgen44: Id != 0 -> Filter06 (rain streaks), Id == 0 -> Filter05 (screen filter, not emulated)
                    if (l[1] != 0) EffRain.Set(l, rng);
                    return;
                }
                if (ctrl == 0x42 || ctrl == 0x45 || ctrl == 0x43)
                {
                    // water surface (wave equation) / sand mesh
                    if (Meshes.Count < 8)
                    {
                        EffMesh mesh = EffMesh.Create(g, l, ctrl, rng);
                        if (mesh != null) { mesh.Run = g; Meshes.Add(mesh); }
                    }
                    return;
                }
                if (ctrl != 0 && !(ctrl == 2 && l[1] == 0x0C)) return;   // other generator kinds are not emulated yet (espgen02 = emitter along a path; only the Est caller 0x0C is run, without the path)
                EffGen gen = new EffGen();
                gen.Line = l; gen.Group = g;
                byte flg = l[0x10B];
                gen.Seed = (flg & 2) != 0 ? (uint)(l[0x10E] + 0x12345678) : (uint)rng.Next();
                gen.NextCnt = 0; gen.Time = 0;
                gen.Life = l[0x110] | (l[0x111] << 8);
                if (gens.Count < 600) gens.Add(gen);
            }
        }

        private static float CalcD256(float progress, byte inb)
        {
            if (inb >= 0x80)
            {
                float v = (sbyte)inb * -0.0078125f;
                return v * progress * 10f + 1f;
            }
            return 1f - inb * 0.0078125f * progress;
        }

        private static bool UpdateGen(EffGen g)
        {
            byte[] l = g.Line;
            float progress = g.Life != 0 ? (float)g.Time / g.Life : 0f;
            if (g.NextCnt <= 0)
            {
                int nextMax = l[0x10C];
                int dInter = (int)((sbyte)l[0x127] * progress);
                int rInter = l[0x128];
                int next = nextMax + dInter;
                if (rInter > 0) next += (int)(((Rnd(ref g.Seed) + 1f) * 0.5f) * (2 * rInter)) - rInter;
                if (next < 0) next = 0;
                if (next > 255) next = 255;
                g.NextCnt = next;

                int count = l[0x10D] + 1;
                float dSize = CalcD256(progress, l[0x124]);
                float dSpeed = CalcD256(progress, l[0x125]);
                float dAlpha = CalcD256(progress, l[0x126]);
                bool radial = (l[0x10B] & 1) != 0;
                for (int i = 0; i < count; i++)
                {
                    float ang = radial ? (float)(2.0 * Math.PI * i / count) : 0f;
                    SpawnParticle(g.Group, l, ref g.Seed, dSize, dSpeed, dAlpha, radial, ang);
                }
            }
            else g.NextCnt--;

            g.Time++;
            if (g.Life != 0 && g.Life <= g.Time) return false;
            return true;
        }

        private static Vector3 ReadVec(byte[] l, int off)
        {
            return new Vector3(BitConverter.ToSingle(l, off), BitConverter.ToSingle(l, off + 4), BitConverter.ToSingle(l, off + 8));
        }

        private static Vector3 Spread(byte[] l, int baseOff, int randOff, ref uint seed)
        {
            Vector3 b = ReadVec(l, baseOff);
            Vector3 r = ReadVec(l, randOff);
            b.X += Rnd(ref seed) * r.X;
            b.Y += Rnd(ref seed) * r.Y;
            b.Z += Rnd(ref seed) * r.Z;
            return b;
        }

        private static void SpawnParticle(EffGroupRun g, byte[] l, ref uint seed, float dSize, float dSpeed, float dAlpha, bool radial, float radialAng)
        {
            if (l[1] == 0x0C) { CallEst(g, l, ref seed); return; }   // Esp0c: does not draw, it calls another Est (EstSet_0)
            if (Particles.Count >= MaxParticles) return;
            EffParticle p = new EffParticle();
            p.Alive = true;
            p.Id = l[1];
            p.TexId = l[2];
            p.Core = g.Core;
            p.Run = g;
            byte parts = l[7];
            p.Tool = BitConverter.ToUInt32(l, 8);
            if ((p.Tool & 8) != 0) { if (Rnd(ref seed) <= 0f) p.Tool &= ~2u; else p.Tool |= 2u; }
            if ((p.Tool & 0x10) != 0) { if (Rnd(ref seed) <= 0f) p.Tool &= ~4u; else p.Tool |= 4u; }

            p.Pos = Spread(l, 0x0C, 0x18, ref seed);
            p.Speed = Spread(l, 0x24, 0x34, ref seed);
            if (radial)
            {
                float c = (float)Math.Cos(radialAng), s = (float)Math.Sin(radialAng);
                p.Speed = new Vector3(p.Speed.X * c + p.Speed.Z * s, p.Speed.Y, -p.Speed.X * s + p.Speed.Z * c);
            }
            p.Speed *= dSpeed;
            p.DSpeed = BitConverter.ToSingle(l, 0x30);
            p.SpeedPlus = Spread(l, 0x40, 0x4C, ref seed);
            p.Ang = Spread(l, 0x58, 0x64, ref seed) * 0.017444445f;
            p.AngPlus = Spread(l, 0x70, 0x7C, ref seed) * 0.017444445f;

            p.SizeX = BitConverter.ToSingle(l, 0x88);
            p.SizeY = BitConverter.ToSingle(l, 0x8C);
            p.SizeMul = 1f;
            float rs = Rnd(ref seed) * BitConverter.ToSingle(l, 0x90);
            p.SizeX = (p.SizeX + rs) * dSize;
            p.SizeY = (p.SizeY + rs) * dSize;
            p.SizePlus = BitConverter.ToSingle(l, 0x94);
            p.DSizePlus = BitConverter.ToSingle(l, 0x98);

            p.StartR = l[0x9C]; p.StartG = l[0x9D]; p.StartB = l[0x9E]; p.StartA = l[0x9F];
            p.R = p.StartR; p.G = p.StartG; p.B = p.StartB; p.A = p.StartA * dAlpha;
            if (p.A > 255f) p.A = 255f;
            p.DR = BitConverter.ToSingle(l, 0xA0); p.DG = BitConverter.ToSingle(l, 0xA4);
            p.DB = BitConverter.ToSingle(l, 0xA8); p.DA = BitConverter.ToSingle(l, 0xAC);

            p.Blend = l[0xC2];
            if (p.Blend > 5) return;
            p.ColMaxCnt = (ushort)(l[0xB0] | (l[0xB1] << 8));
            p.ColStartCnt = (ushort)(l[0xB2] | (l[0xB3] << 8));
            p.PosStartCnt = (ushort)(l[0xB4] | (l[0xB5] << 8));
            p.SizeStartCnt = (ushort)(l[0xB6] | (l[0xB7] << 8));
            p.LifeMax = (ushort)(l[0xB8] | (l[0xB9] << 8));
            p.LifeTime = (ushort)(l[0xBA] | (l[0xBB] << 8));
            p.PtnNo = l[0xBC];
            p.AnmRate = (byte)(l[0xBD] + 0x20);
            p.AnmCnt = (ushort)(l[0xBE] | (l[0xBF] << 8));
            p.ShimmerType = l[0xC3]; p.ShimPow = l[0xC4];
            p.Dist = ReadVec(l, 0xD8);
            p.Type = l[3];
            p.W0 = l[0xC8]; p.W1 = l[0xC9]; p.W2 = l[0xCA]; p.W3 = l[0xCB];
            p.W32a = BitConverter.ToInt32(l, 0xCC); p.W32b = BitConverter.ToInt32(l, 0xD0); p.W32c = BitConverter.ToInt32(l, 0xD4);
            p.Vec1 = ReadVec(l, 0xE4); p.Vec2 = ReadVec(l, 0xF0);
            p.HitType = l[0xFC]; p.EstCall = l[0xFD];
            p.Parts = parts;
            p.Ang0 = p.Ang;

            if (p.Id == 0x05)
            {
                // cEsp05::SetFreeWork
                p.WPow = p.Dist.X;
                p.WSpd = p.Dist.Y * 0.05f;
                float k = p.Dist.Z * 0.1f;
                p.WPow = (float)rng.NextDouble() * p.WPow * k + p.WPow;
                p.WSpd = (float)rng.NextDouble() * p.WSpd * k + p.WSpd;
                p.WTheta = (float)rng.NextDouble() * 3.1415927f * 2f;
            }
            else if (p.Id == 0x15)
            {
                // cEsp15::SetFreeWork: Work8[2] = fade start (%), Range = R_pos.z, the start position gets another random offset of +-Range,
                // Min_y = Vec0.x (the particle never goes below it), Work8[0] / Work8[1] = far / near delete distance (x10)
                p.Range15 = BitConverter.ToSingle(l, 0x20);
                p.DelRatio15 = 1f - Math.Min(l[0xCA] / 100f, 1f);
                p.MinY15 = p.Dist.X;
                p.Pos += new Vector3(Rnd(ref seed) * p.Range15, Rnd(ref seed) * p.Range15, Rnd(ref seed) * p.Range15);
            }
            else if (p.Id == 0x14)
            {
                // cEsp14::SetFreeWork: Mul = Work8[0] * 0.05 + 0.25, Base_y = size y, Rimiter = Vec0, Rimiter_ofs = Vec1; Tool_flg |= 1
                p.Mul14 = l[0xC8] * 0.05f + 0.25f;
                p.Base14 = p.SizeY;
                if (Math.Abs(p.Vec1.X) > Math.Abs(p.Dist.X) || Math.Abs(p.Vec1.Z) > Math.Abs(p.Dist.Z) || p.Dist.Y != 0f || p.Vec1.Y != 0f)
                    p.Bad = true;                                   // "ESP14 : Vec0 or Vec1 Invalid Paramater." -> not created
                p.Tool |= 1u;
            }
            else if (p.Id == 0x48)
            {
                // cEsp48::SetFreeWork: Vec0 / Vec1 / Vec2 = (distance, speed) per axis
                p.SwDist = new Vector3(p.Dist.X * 0.1f, p.Vec1.X * 0.1f, p.Vec2.X * 0.1f);
                p.SwTime = new Vector3(p.Dist.Y, p.Vec1.Y, p.Vec2.Y);
                p.SwTimer = Rnd(ref seed) * 2f * 3.1415927f;
            }
            else if (p.Id == 0x07)
            {
                // cEsp07: default life 0x80 (ground / wall collision is not emulated)
                if (p.LifeMax == 0) p.LifeMax = 0x80;
            }
            else if (p.Id == 0x09)
            {
                // cEsp09::SetFreeWork : Work8 at 0xC8
                int mp = 4 - (sbyte)l[0xC8];
                if (mp < 2) mp = 2;
                if (mp > 6) mp = 6;
                p.TrailMax = mp;
                p.TrailFlg = l[0xC9];
                p.Trail = new Vector3[6];
            }
            else if (p.Id == 0x01)
            {
                // cEsp01::SetFreeWork : Wari_num = 0xF - Work8[0] (2 when >= 0xD), Long_num = Work8[1]
                p.Wari = p.W0 < 0xD ? 0xF - p.W0 : 2;
                p.Long = p.W1;
            }
            else if (p.Id == 0x03)
            {
                int mp = p.W0 == 0x0A ? 0x0A : 4 - (sbyte)p.W0;
                if (mp != 0x0A) { if (mp < 2) mp = 2; if (mp > 6) mp = 6; }
                p.MaxPts = mp;
            }
            else if (p.Id == 0x08)
            {
                p.DivX = p.W0 * 0.1f + 1f; p.DivY = p.W1 * 0.1f + 1f;
                p.SpdX = p.W32a * 0.001f; p.SpdY = p.W32b * 0.001f;
            }
            else if (p.Id == 0x12)
            {
                p.HistN = p.W0 + 2;
                if (p.HistN > 125) p.HistN = 125;
            }
            else if (p.Id == 0x16)
            {
                p.HistN = p.W0 + 2;
                if (p.HistN > 125) p.HistN = 125;
                p.RopeMaxLen = p.Dist.X; p.RopeDel = p.Dist.Y * 0.01f; p.RopeNen = p.Dist.Z * 0.01f;
            }
            else if (p.Id == 0x06)
            {
                // cEsp06::SetFreeWork : path follower. Work8: owner, path id, flags. Work32: speed, accel, speed random
                p.Path = EffPaths.Get(p.W0, p.W1);
                if (p.Path == null) return;
                p.PathFlg = (byte)(p.W2 & 0x7F);
                p.PathSpeed = p.W32a;
                p.PathAccel = p.W32b * 0.1f;
                p.PathSpeed += Rnd(ref seed) * p.W32c;
                if (p.W32a > 0 && p.PathSpeed < 0f) p.PathSpeed = -p.PathSpeed;
                if (p.W32a < 0 && p.PathSpeed > 0f) p.PathSpeed = -p.PathSpeed;
                bool hasRot = p.Vec1.X != 0f || p.Vec1.Y != 0f || p.Vec1.Z != 0f;
                bool hasScl = p.Dist.X != 0f || p.Dist.Y != 0f || p.Dist.Z != 0f;
                if (hasRot || hasScl)
                {
                    Matrix4 sm = Matrix4.Identity, rm = Matrix4.Identity;
                    if (hasScl) sm = Matrix4.CreateScale(p.Dist.X * 0.1f + 1f, p.Dist.Y * 0.1f + 1f, p.Dist.Z * 0.1f + 1f);
                    if (hasRot)
                    {
                        Vector3 ra = p.Vec1 * 0.017453292f;
                        rm = Matrix4.CreateRotationZ(ra.Z) * Matrix4.CreateRotationX(ra.X) * Matrix4.CreateRotationY(ra.Y);
                    }
                    p.PathMat = sm * rm;
                    p.PathFlg |= 0x80;
                }
                if (p.Vec2.X != 0f || p.Vec2.Y != 0f)
                {
                    float frac = p.Vec2.X * 0.01f + (Rnd(ref seed) + 1f) * 0.5f * (p.Vec2.Y * 0.01f);
                    frac -= (float)Math.Floor(frac);
                    p.PathDist = p.Path.Length * frac;
                }
                else if (p.PathSpeed < 0f) p.PathDist = p.Path.Length;
                p.StopCnt = p.HitType;
                if (p.EstCall != 0) p.StopCnt += (int)((Rnd(ref seed) + 1f) * 0.5f * p.EstCall);
                p.LocalPos = p.Pos;
            }

            // parent: 0xFE = world, 0xFF = group matrix, 0xF8..0xFD = screen space, below = attached to a model part
            bool visible = true;
            // item auras (core EFF) are attached to the item model: here the model origin is the item position = the run offset
            if (g.Enemy != null && parts < 0xF8) { p.InGroup = true; } // the place of the part is added when it is drawn
            else if (g.Enemy != null && parts == 0xFE) visible = false;
            else if (parts == 0xFF || (g.Core && parts < 0xF8))
            {
                p.InGroup = true; p.GroupRot = g.Rot; p.GroupOffset = g.Offset;
                if (p.Id != 0x06)
                {
                    p.Pos = EffMath.Xform(p.Pos, g.Rot) + g.Offset;
                    p.Speed = EffMath.Xform(p.Speed, g.Rot);
                    p.SpeedPlus = EffMath.Xform(p.SpeedPlus, g.Rot);
                }
            }
            else if (parts >= 0xF8 && parts <= 0xFD)
            {
                // Verified in game: the ONLY real screen effect is texture C5 (rain, 1_8_C5). Any other texture with Parts F8..FD
                // is NOT drawn in game (neither as screen space nor as a world billboard) -> hide it.
                p.Screen = EffInGame.IsScreenTex(p.TexId);   // EffInGame_screen.txt (default C5 only)
                if (!p.Screen) visible = false;
            }
            else if (parts != 0xFE) visible = false;
            // types 0x04 / 0x47 use the 512x448 ortho in Esp04_Trans / Esp47_Trans, but in game they only show up for the
            // screen textures (C5). They are no longer forced to screen space (that made tex CA / 72 appear on the camera).
            if (p.Id == 0x04 || p.Id == 0x47)
            {
                if (EffInGame.IsScreenTex(p.TexId)) p.Screen = true;
                else visible = false;
            }

            // TEMPORARY: heat haze (type 0x08 with a shimmer type) is hidden until it matches the game (mask texture / Room_del_frame)
            if (p.Id == 0x08 && p.ShimmerType != 0) visible = false;
            if (p.Id == 0x17) p.Local17 = p.Pos;                               // cEsp17::SetFreeWork: the position is kept in camera space
            byte id = p.Id;
            if (id == 0x09 && (p.TrailFlg & 1) != 0) visible = false;          // screen space trail
            if (id >= 0xFC) visible = false;                                   // 3D model effects: not emulated yet
            if (id == 0x0C || id == 0x11 || id == 0x3F || id == 0x4A || (id >= 0x4C && id <= 0x4E)) visible = false;
            // EspSeqSet / EspFuncTblSet (bio4.exe): only the registered ids are created (00..1B, 40..4F; 0x13 is "Invalid ID ESP13"),
            // and the texture must exist (EspChkTexId) except for the ids 03, 09 and 0C. Quad used to draw a glow for a missing
            // texture, which is NOT what the game does (nothing is created).
            if (p.Bad) visible = false;
            if (id == 0x13 || (id >= 0x1C && id <= 0x3E) || (id >= 0x50 && id < 0xFC)) visible = false;
            if (visible && id != 0x03 && id != 0x09 && id != 0x0C && p.TexId != 0xFF)
            {
                EffAnim texAnim = EffTextureLibrary.Get(p);
                if (texAnim == null || texAnim.Fallback) visible = false;
            }
            p.Visible = visible;

            // history buffers (final world position known now)
            p.Origin = p.Pos; p.Speed0 = p.Speed; p.SpeedPlus0 = p.SpeedPlus; p.DSpeed0 = p.DSpeed;
            if (p.Id == 0x03)
            {
                p.Hist = new Vector3[8];
                for (int i = 0; i < 8; i++) p.Hist[i] = p.Pos;
            }
            else if (p.Id == 0x12 || p.Id == 0x16)
            {
                p.Hist = new Vector3[p.HistN]; p.HistSpd = new Vector3[p.HistN];
                for (int i = 0; i < p.HistN; i++) p.Hist[i] = p.Pos;
            }

            // type 0x0A, Work8[2] == 0: 50 static copies along the future trajectory, each living Work8[0] ticks
            if (p.Id == 0x0A && p.W2 == 0)
            {
                EffParticle sim = p.CloneShallow();
                for (int i = 0; i < 50; i++)
                {
                    if (Particles.Count < MaxParticles)
                    {
                        EffParticle c = sim.CloneShallow();
                        c.Id = 0; c.Speed = Vector3.Zero; c.SpeedPlus = Vector3.Zero; c.DSpeed = 1f;
                        c.SizePlus = 0f; c.AngPlus = Vector3.Zero;
                        c.DR = c.DG = c.DB = c.DA = 1f;
                        c.ColMaxCnt = 0; c.ColStartCnt = 0; c.PosStartCnt = 0; c.SizeStartCnt = 0;
                        c.LifeTime = 0; c.LifeMax = (ushort)Math.Max(1, (int)p.W0);
                        c.Hist = null; c.HistSpd = null;
                        Particles.Add(c);
                    }
                    if (!MoveParticle(sim)) break;
                }
                return;                                                        // the original is removed (PushEsp)
            }
            Particles.Add(p);
        }

        private static bool MoveParticle(EffParticle p)
        {
            if (p.Id == 0x48) p.Ang -= p.SwAdd;                          // cEsp48::move: take the previous sway away first
            if (p.Id == 0x17) p.Pos = p.Local17;                         // cEsp17::move: work in camera space
            // ---- cEsp::CommonMove
            if (p.PosStartCnt == 0 || p.PosStartCnt <= p.LifeTime)
            {
                if (p.Id == 0x06) { p.LocalPos += p.Speed; p.PathSpeed += p.PathAccel; }
                else if (p.Id != 0x01 && p.Id != 0x02) p.Pos += p.Speed;       // 0x01 / 0x02 do not move (analytic / matrix)
                p.Speed += p.SpeedPlus;
                p.Speed *= p.DSpeed;
            }
            if (p.SizeStartCnt == 0 || p.SizeStartCnt <= p.LifeTime)
            {
                p.SizeMul += p.SizePlus;
                p.SizePlus = p.DSizePlus * p.SizePlus;
                if (p.SizeMul <= 0f) return false;
            }
            p.Ang += p.AngPlus;

            // ---- cEsp::ColorUpdate
            if (p.ColMaxCnt >= p.LifeTime)
            {
                if (p.ColMaxCnt != 0)
                {
                    float v = (float)p.LifeTime / p.ColMaxCnt;
                    if (p.Blend == 3)
                    {
                        p.R = p.StartR * v; p.G = p.StartG * v; p.B = p.StartB * v;
                    }
                    p.A = v * p.StartA;
                }
            }
            else if (p.ColMaxCnt + p.ColStartCnt <= p.LifeTime)
            {
                p.R *= p.DR; p.G *= p.DG; p.B *= p.DB; p.A *= p.DA;
                if (p.R > 255f) p.R = 255f;
                if (p.G > 255f) p.G = 255f;
                if (p.B > 255f) p.B = 255f;
                if (p.A > 255f) p.A = 255f;
                if (p.A < 4f) return false;
            }

            if (p.LifeMax != 0 && p.LifeMax <= p.LifeTime) return false;
            p.LifeTime++;

            // ---- cEsp::AnmMove
            EffAnim a = EffTextureLibrary.Get(p);
            if (a != null && !a.Fallback)
            {
                p.AnmCnt = (ushort)(p.AnmCnt + p.AnmRate);
                if ((p.AnmCnt >> 5) > 1)
                {
                    p.AnmCnt = (ushort)(p.AnmCnt - 32);
                    p.PtnNo++;
                    if (p.PtnNo >= a.Frames)
                    {
                        if (a.Loop == 0) return false;
                        if (a.Loop == 1) p.PtnNo = 0;
                        else p.PtnNo = (byte)(a.Frames - 1);
                    }
                }
            }

            // ---- type 0x48: sway (cEsp48::move) : angle += sin(timer * time) * dist, timer += 0.01 per tick
            if (p.Id == 0x48)
            {
                p.SwTimer += 0.01f;
                p.SwAdd = new Vector3((float)Math.Sin(p.SwTimer * p.SwTime.X) * p.SwDist.X,
                                      (float)Math.Sin(p.SwTimer * p.SwTime.Y) * p.SwDist.Y,
                                      (float)Math.Sin(p.SwTimer * p.SwTime.Z) * p.SwDist.Z);
                p.Ang += p.SwAdd;
            }
            if (p.Id == 0x17) p.Local17 = p.Pos;

            // ---- type 0x05: wobble (cEsp05::move)
            if (p.Id == 0x05)
            {
                p.Pos.X += (float)Math.Sin(p.WTheta) * p.WPow;
                p.Pos.Z += (float)Math.Cos(p.WTheta * 1.7f) * p.WPow;
                p.Pos.Y += (float)Math.Cos(p.WTheta * 1.9f) * (p.WPow * 0.3f);
                p.WTheta = ((float)rng.NextDouble() + 0.2f) * p.WSpd + p.WTheta;
            }

            // ---- type 0x09: ribbon trail (cEsp09::move)
            if (p.Id == 0x09 && p.Trail != null)
            {
                if (p.TrailRno == 0)
                {
                    for (int i = 0; i < 6; i++) p.Trail[i] = p.Pos;
                    p.TrailRno = 1;
                    if (p.SizeX < 0f) p.SizeX = -p.SizeX;
                    if (p.SizeY < 0f) p.SizeY = -p.SizeY;
                }
                else
                {
                    bool step = true;
                    if ((p.TrailFlg & 2) != 0) { p.TrailTick++; step = (p.TrailTick & 1) != 0; }
                    if (step) p.TrailN++;
                    if (p.Type != 0) { if (p.TrailN > 2) p.TrailN = 0; }
                    else if (p.TrailN > p.TrailMax - 1) p.TrailN = 0;
                    p.Trail[p.TrailN] = p.Pos;
                }
            }

            if (p.Id == 0x06 && !MovePath(p)) return false;
            else if (p.Id == 0x03 && p.Hist != null)
            {
                for (int i = p.Hist.Length - 1; i > 0; i--) p.Hist[i] = p.Hist[i - 1];
                p.Hist[0] = p.Pos;
            }
            else if (p.Id == 0x12 && p.Hist != null)
            {
                for (int i = p.Hist.Length - 1; i > 0; i--) p.Hist[i] = p.Hist[i - 1];
                p.Hist[0] = p.Pos;
            }
            else if (p.Id == 0x16 && p.Hist != null) MoveRope(p);
            else if (p.Id == 0x08)
            {
                p.ScrX += p.SpdX; p.ScrY += p.SpdY;
                p.ScrX -= (float)Math.Floor(p.ScrX); p.ScrY -= (float)Math.Floor(p.ScrY);
            }

            // ---- type 0x0B: new random jitter every tick
            if (p.Id == 0x0B)
            {
                p.JitX = (float)(rng.NextDouble() * 2.0 - 1.0);
                p.JitY = (float)(rng.NextDouble() * 2.0 - 1.0);
            }
            return true;
        }
    }

    internal static partial class EffInGame
    {
        private static Shader shader;
        private static int vao = 0, vbo = 0;

        private const string Vert =
            "#version 330 core\n" +
            "layout(location = 0) in vec2 aCorner;\n" +
            "uniform vec3 uCenter; uniform vec3 uRight; uniform vec3 uUp;\n" +
            "uniform vec4 uSize; uniform vec4 uOffset; uniform vec4 uFlip; uniform vec4 uRot;\n" +
            "uniform vec4 uAsp; uniform vec4 uUv;\n" +
            "uniform mat4 view; uniform mat4 projection;\n" +
            "out vec2 vUv;\n" +
            "void main(){\n" +
            "  vec2 c = (aCorner + uOffset.xy) * uFlip.xy * uSize.xy;\n" +
            "  vec2 r = vec2(c.x * uRot.x - c.y * uRot.y, c.x * uRot.y + c.y * uRot.x);\n" +
            "  vec3 p = uCenter + uRight * (r.x * uAsp.x) + uUp * (r.y * uAsp.y);\n" +
            "  gl_Position = vec4(p, 1.0) * view * projection;\n" +
            "  vUv = vec2(aCorner.x, 1.0 - aCorner.y) * uUv.xy + uUv.zw;\n" +
            "}\n";

        private const string Frag =
            "#version 330 core\n" +
            "in vec2 vUv; out vec4 FragColor;\n" +
            "uniform sampler2D uTex; uniform vec4 uColor; uniform float uWrap;\n" +
            "void main(){\n" +
            "  vec2 uv = uWrap > 0.5 ? fract(vUv) : clamp(vUv, 0.0, 1.0);\n" +
            "  vec4 t = texture(uTex, uv);\n" +
            "  vec4 c = t * uColor;\n" +
            "  if (c.a <= 0.004) discard;\n" +
            "  FragColor = c;\n" +
            "}\n";

        private static Shader trailShader;
        private static int tvao = 0, tvbo = 0;
        private const string TVert =
            "#version 330 core\n" +
            "layout(location = 0) in vec3 aPos; layout(location = 1) in vec2 aUv; layout(location = 2) in vec4 aCol;\n" +
            "uniform mat4 view; uniform mat4 projection;\n" +
            "out vec2 vUv; out vec4 vCol;\n" +
            "void main(){ gl_Position = vec4(aPos, 1.0) * view * projection; vUv = aUv; vCol = aCol; }\n";
        private const string TFrag =
            "#version 330 core\n" +
            "in vec2 vUv; in vec4 vCol; out vec4 FragColor;\n" +
            "uniform sampler2D uTex; uniform float uUseTex;\n" +
            "void main(){\n" +
            "  vec4 c = vCol;\n" +
            "  if (uUseTex > 0.5) c *= texture(uTex, clamp(vUv, 0.0, 1.0));\n" +
            "  if (c.a <= 0.004) discard;\n" +
            "  FragColor = c;\n" +
            "}\n";
        private static readonly List<float> tv = new List<float>(256);

        private static void EnsureGL()
        {
            if (trailShader == null) trailShader = new Shader(TVert, TFrag);
            if (tvao == 0)
            {
                tvao = GL.GenVertexArray();
                tvbo = GL.GenBuffer();
                GL.BindVertexArray(tvao);
                GL.BindBuffer(BufferTarget.ArrayBuffer, tvbo);
                int st = 9 * sizeof(float);
                GL.EnableVertexAttribArray(0); GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, st, 0);
                GL.EnableVertexAttribArray(1); GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, st, 3 * sizeof(float));
                GL.EnableVertexAttribArray(2); GL.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, st, 5 * sizeof(float));
                GL.BindVertexArray(0);
                GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            }
            if (shader == null) shader = new Shader(Vert, Frag);
            if (vao == 0)
            {
                float[] quad = new float[] { 0f, 0f, 1f, 0f, 1f, 1f, 0f, 0f, 1f, 1f, 0f, 1f };
                vao = GL.GenVertexArray();
                vbo = GL.GenBuffer();
                GL.BindVertexArray(vao);
                GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
                GL.BufferData(BufferTarget.ArrayBuffer, quad.Length * sizeof(float), quad, BufferUsageHint.StaticDraw);
                GL.EnableVertexAttribArray(0);
                GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
                GL.BindVertexArray(0);
                GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            }
        }

        private static void SetBlend(int type)
        {
            GL.Enable(EnableCap.Blend);
            switch (type)
            {
                case 0: GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha); break;
                case 1: GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.One); break;
                case 2: GL.BlendFunc(BlendingFactor.One, BlendingFactor.One); break;
                case 3: GL.BlendFunc(BlendingFactor.DstColor, BlendingFactor.One); break;
                case 4: GL.BlendFunc(BlendingFactor.DstColor, BlendingFactor.Zero); break;
                default: GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcColor); break;
            }
        }

        private static void V(Vector3 p, float u, float v, float r, float g, float b, float a)
        {
            tv.Add(p.X); tv.Add(p.Y); tv.Add(p.Z); tv.Add(u); tv.Add(v); tv.Add(r); tv.Add(g); tv.Add(b); tv.Add(a);
        }

        // cEsp09 ribbon trail: camera facing strip through the last positions, alpha fading to the tail
        private static void DrawTrail(EffParticle p, Matrix4 view, Matrix4 projection, Vector3 camPos)
        {
            int max = p.TrailMax;
            if (p.Trail == null || max < 2) return;
            EffAnim a = null; int tex = 0;
            bool textured = p.TexId != 0xFF;
            if (textured)
            {
                a = EffTextureLibrary.Get(p);
                if (a == null) return;
                int fi = p.PtnNo; if (fi >= a.Tex.Length) fi = a.Tex.Length - 1; if (fi < 0) fi = 0;
                tex = a.Tex[fi];
                if (tex == 0) return;
            }
            float r = Clamp01(p.R / 255f), g = Clamp01(p.G / 255f), b = Clamp01(p.B / 255f);
            float alpha = Clamp01(p.A / 255f);
            float step = alpha / (max - 1);
            tv.Clear();
            int n = p.TrailN;
            float mul = 1f, plus = p.SizePlus, dplus = p.DSizePlus;
            Vector3 prevA = Vector3.Zero, prevB = Vector3.Zero; bool havePrev = false;
            int count = 0;
            for (int i = 0; i < max - 1; i++)
            {
                int n2 = n - 1; if (n2 < 0) n2 = max - 1;
                Vector3 pa = p.Trail[n] / 100f, pb = p.Trail[n2] / 100f;
                if (!textured)
                {
                    float al0 = Clamp01(alpha - step * i), al1 = Clamp01(alpha - step * (i + 1));
                    V(pa, 0, 0, r, g, b, al0); V(pb, 0, 0, r, g, b, al1);
                    count += 2;
                    n = n2; continue;
                }
                float t = (float)i / (max - 1);
                float w = ((t * p.SizeY + (1f - t) * p.SizeX) * 0.1f) / 100f;
                Vector3 ab = pb - pa;
                Vector3 side = Vector3.Cross(ab, camPos - pa);
                if (side.LengthSquared > 1e-12f)
                {
                    side.Normalize();
                    float wv = mul * w;
                    mul += plus; plus *= dplus;
                    Vector3 off = side * wv;
                    Vector3 c0, c1;
                    if (!havePrev) { c0 = pa + off; c1 = pa - off; havePrev = true; }
                    else { c0 = prevA; c1 = prevB; }
                    Vector3 c3 = pb + off, c2 = pb - off;
                    float v0 = (float)i / max, v1 = v0 + 1f / max;
                    float al = Clamp01(alpha - step * i), al2 = Clamp01(alpha - step * (i + 1));
                    V(c0, 0, v0, r, g, b, al); V(c1, 1, v0, r, g, b, al); V(c2, 1, v1, r, g, b, al2);
                    V(c0, 0, v0, r, g, b, al); V(c2, 1, v1, r, g, b, al2); V(c3, 0, v1, r, g, b, al2);
                    count += 6;
                    prevA = c3; prevB = c2;
                }
                n = n2;
            }
            if (count == 0) return;
            SetBlend(p.Blend);
            trailShader.Use();
            trailShader.SetMatrix4("view", view);
            trailShader.SetMatrix4("projection", projection);
            trailShader.SetInt("uTex", 0);
            trailShader.SetFloat("uUseTex", textured ? 1f : 0f);
            GL.ActiveTexture(TextureUnit.Texture0);
            if (textured) GL.BindTexture(TextureTarget.Texture2D, tex);
            GL.BindVertexArray(tvao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, tvbo);
            float[] arr = tv.ToArray();
            GL.BufferData(BufferTarget.ArrayBuffer, arr.Length * sizeof(float), arr, BufferUsageHint.StreamDraw);
            GL.DrawArrays(textured ? PrimitiveType.Triangles : PrimitiveType.Lines, 0, count);
            GL.BindVertexArray(0);
            shader.Use();
            GL.BindVertexArray(vao);
        }

        // Filter06Render: GX_LINES from pos (dim, color/4) to pos + speed * len (full color)
        private static void DrawRain(Matrix4 view, Matrix4 projection)
        {
            tv.Clear();
            float r = EffRain.CurR / 255f, g = EffRain.CurG / 255f, b = EffRain.CurB / 255f;
            int count = 0;
            for (int i = 0; i < EffRain.Num; i++)
            {
                float a = EffRain.Alpha[i] / 255f;
                Vector3 p0 = EffRain.Pos[i] / 100f;
                Vector3 p1 = (EffRain.Pos[i] + EffRain.Spd[i] * EffRain.Len) / 100f;
                V(p0, 0, 0, r * 0.25f, g * 0.25f, b * 0.25f, a * 0.25f);
                V(p1, 0, 0, r, g, b, a);
                count += 2;
            }
            if (count == 0) return;
            SetBlend(0);
            trailShader.Use();
            trailShader.SetMatrix4("view", view);
            trailShader.SetMatrix4("projection", projection);
            trailShader.SetFloat("uUseTex", 0f);
            GL.BindVertexArray(tvao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, tvbo);
            float[] arr = tv.ToArray();
            GL.BufferData(BufferTarget.ArrayBuffer, arr.Length * sizeof(float), arr, BufferUsageHint.StreamDraw);
            GL.DrawArrays(PrimitiveType.Lines, 0, count);
            GL.BindVertexArray(0);
        }

        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}
