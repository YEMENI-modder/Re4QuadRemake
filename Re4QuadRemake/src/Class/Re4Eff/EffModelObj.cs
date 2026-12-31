using System;
using System.Collections.Generic;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class.Re4Eff
{
    /// <summary>
    /// Effect model of the core EFF (effect entry with Id 0xFF = EFM, cObj04 in bio4.exe): the light column of the item auras.
    /// EfmSetObj04 (init from the 300 byte entry) and cObj04::move (one step per tick, deltaTime = 1) are followed field by field:
    ///   0x0C/0x18 pos (+random)   0x24/0x34 speed   0x30 D_speed   0x40/0x4C speed+   0x58/0x64 ang (deg)   0x70/0x7C ang+
    ///   0x88/0x8C size x/y (*0.005)   0x90 random size   0x94 size+   0x98 D_size+   0x9C..0x9F start RGBA   0xA0..0xAC colour factors per tick
    ///   0xB0 Col_max_cnt   0xB2 Col_start_cnt   0xB4 Pos_start_cnt   0xB6 Size_start_cnt   0xB8 Life_max   0xBA Life_time   0xC2 blend
    /// Not emulated: model motion (Tool_flg 8), floor / wall hit (Tool_flg 1, 2), release from the parent part.
    /// </summary>
    internal sealed class EffModelObj
    {
        public int ModelId;
        public Vector3 Pos, Speed, SpeedPlus, Ang, AngPlus;   // game units / radians
        public float DSpeed;
        public float SizeBaseX, SizeBaseY, SizeMul = 1f, SizePlus, DSizePlus;
        public float R, G, B, A, DR, DG, DB, DA;
        public int ColMaxCnt, ColStartCnt, PosStartCnt, SizeStartCnt, LifeMax, LifeTime;   // counts, LifeTime in 1/64 tick
        public byte Blend;
        public Matrix4 GroupRot = Matrix4.Identity;
        public Vector3 GroupOffset;
        public EffGroupRun Run;   // what a click on it selects

        public float StartA;   // Col_start_a (used by the fade in)

        /// <summary>View units.</summary>
        public void GetPose(out Vector3 position, out Matrix4 rotation, out Vector3 scale)
        {
            rotation = Matrix4.CreateRotationZ(Ang.Z) * Matrix4.CreateRotationX(Ang.X) * Matrix4.CreateRotationY(Ang.Y) * GroupRot;
            position = (EffMath.Xform(Pos, GroupRot) + GroupOffset) / 100f;
            scale = new Vector3(SizeBaseX * SizeMul, SizeBaseY * SizeMul, SizeBaseX * SizeMul);
        }

        /// <summary>cObj04::move. false = the object is destroyed.</summary>
        public bool Step()
        {
            if (LifeTime >= (PosStartCnt << 6))
            {
                Pos += Speed;
                Speed += SpeedPlus;
                float f = DSpeed <= 0.001f ? DSpeed : (float)Math.Pow(DSpeed, 1.0);
                Speed *= f;
            }
            if (LifeTime >= (SizeStartCnt << 6))
            {
                SizeMul += SizePlus;
                SizePlus *= DSizePlus <= 0.001f ? DSpeed : (float)Math.Pow(DSizePlus, 1.0);   // same expression as the game (it reuses D_speed here)
                if (SizeMul <= 0f) return false;
            }
            Ang += AngPlus;

            if (LifeTime <= (ColMaxCnt << 6))
            {
                if (ColMaxCnt != 0) A = ((LifeTime * 0.015625f) / ColMaxCnt) * StartA;
            }
            else if (LifeTime >= ((ColMaxCnt + ColStartCnt) << 6))
            {
                R *= DR; G *= DG; B *= DB; A *= DA;
                if (R > 255f) R = 255f;
                if (G > 255f) G = 255f;
                if (B > 255f) B = 255f;
                if (A > 255f) A = 255f;
                if (A < 4f) return false;
            }
            if (LifeMax != 0 && LifeTime >= (LifeMax << 6)) return false;
            LifeTime += 64;
            return true;
        }
    }

    /// <summary>
    /// View > EFF Options > Playback: the effect groups run from the moment they start, over and over. Every entry waits for its delay
    /// (Set_time), moves, and is gone when its life ends. When the last one is through, five more seconds pass and all start again
    /// together. Entries that never end and have no delay (fog, a fire) just keep going. Used by the models and markers of the normal
    /// view and by Show In Game (EffSim), with one clock. Nothing is written to the EFF file.
    /// </summary>
    internal static class EffPlayback
    {
        private const int RestTicks = 150;       // 5 seconds, the game has 30 ticks per second
        private const int LookAhead = 1800;      // an entry without a life that has not faded by then stays

        private sealed class State
        {
            public EffModelObj Obj;
            public long Tick, Run;
            public bool Dead;
            public ulong Line;
        }

        private struct Timing { public ulong Line; public int Life; }

        private static readonly Dictionary<ushort, State> states = new Dictionary<ushort, State>();
        private static readonly Dictionary<ushort, Timing> timings = new Dictionary<ushort, Timing>();
        private static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        private static double lastTime, rest;
        private static object owner;
        private static bool on;

        /// <summary>Ticks since all entries started, and since the option was switched on (for the ones that never end).</summary>
        public static long Tick, Total;
        /// <summary>Another number each time everything starts again.</summary>
        public static int Cycle;
        /// <summary>Ticks of one round with the pause; 0 = nothing has a delay or an end, so nothing starts again.</summary>
        public static int Length;

        public static bool On
        {
            get { return on; }
            set { on = value; Restart(); }
        }

        public static void Restart()
        {
            Tick = Total = 0;
            rest = 0;
            lastTime = clock.Elapsed.TotalSeconds;
            Cycle++;
            states.Clear();
            Length = on ? Measure() : 0;
        }

        /// <summary>Once per picture, before the effects are drawn.</summary>
        public static void Update()
        {
            if (!on) return;
            if (!ReferenceEquals(DataBase.FileEFF, owner)) { owner = DataBase.FileEFF; timings.Clear(); Restart(); }
            double now = clock.Elapsed.TotalSeconds;
            rest += Math.Min(now - lastTime, 0.25);   // the program was busy: go on from there
            lastTime = now;
            int ticks = (int)(rest * 30);
            rest -= ticks / 30.0;
            Advance(ticks);
        }

        public static void Advance(int ticks)
        {
            for (; ticks > 0; ticks--)
            {
                Total++;
                Tick++;
                if (Tick % 10 == 0) Length = Measure();   // the values can be edited meanwhile
                if (Length > 0 && Tick >= Length) { Tick = 0; Cycle++; }
            }
        }

        // ---------------------------------------------------------------- times of an entry

        public static int Delay(byte[] l) { return BitConverter.ToUInt16(l, 4); }
        private static bool IsEmitter(byte[] l) { return l[0x108] == 1; }
        public static bool IsModel(byte[] l) { return l[1] >= 0xFC; }

        /// <summary>Never ends and is there from the start: it is left alone when the others start again.</summary>
        public static bool IsSteady(byte[] l)
        {
            if (Delay(l) != 0) return false;
            if (IsEmitter(l)) return l[0x109] != 0 && l[0x109] != 2 || BitConverter.ToUInt16(l, 0x110) == 0;
            return IsModel(l) && LifeOf(l) < 0 && Read(l, 0x24) == Vector3.Zero && Read(l, 0x40) == Vector3.Zero;
        }

        private static Vector3 Read(byte[] l, int at) { return new Vector3(BitConverter.ToSingle(l, at), BitConverter.ToSingle(l, at + 4), BitConverter.ToSingle(l, at + 8)); }

        /// <summary>Ticks from appearing to disappearing (life, or faded out, or shrunk to nothing), -1 = it stays.</summary>
        private static int LifeOf(byte[] l)
        {
            EffModelObj o = Create(l);
            for (int t = 0; t < (o.LifeMax != 0 ? ushort.MaxValue + 1 : LookAhead); t++) if (!o.Step()) return t;
            return -1;
        }

        private static ulong Hash(byte[] l)
        {
            ulong h = 1469598103934665603UL;
            for (int i = 0; i < 0x128; i++) h = (h ^ l[i]) * 1099511628211UL;
            return h;
        }

        private static int LifeOf(ushort id, byte[] l)
        {
            ulong line = Hash(l);
            Timing t;
            if (timings.TryGetValue(id, out t) && t.Line == line) return t.Life;
            t = new Timing { Line = line, Life = LifeOf(l) };
            timings[id] = t;
            return t.Life;
        }

        private static int Measure()
        {
            Files.File_EFFBLOB_Group file = DataBase.FileEFF;
            if (file == null) return 0;
            HashSet<ushort> hidden = EffSim.HiddenIds(DataBase.NodeEFF_EffectEntry);
            var called = new Dictionary<int, long>();   // Table 7 groups, for the entries that start one
            for (int pass = 0; pass < 2; pass++)
            {
                long last = -1;
                foreach (var entry in file._TableEffectEntry.EffectEntry)
                {
                    byte[] l = entry.Value.Line;
                    if (l == null || l.Length < 300 || hidden.Contains(entry.Key)) continue;
                    bool table7 = entry.Value.TableID == Enums.EffectEntryTableID.Table7;
                    if (pass == 0 && !table7 || IsSteady(l)) continue;
                    long end = Delay(l);
                    if (IsEmitter(l)) end += BitConverter.ToUInt16(l, 0x110);
                    if (l[1] == 0x0C)
                    {
                        long more;
                        if (pass == 1 && l[0xC8] == 1 && called.TryGetValue(l[0xC9], out more)) end += more;
                    }
                    else end += Math.Max(0, LifeOf(entry.Key, l));
                    if (pass == 0) { long old; called.TryGetValue(entry.Value.GroupOrderID, out old); called[entry.Value.GroupOrderID] = Math.Max(old, end); }
                    last = Math.Max(last, end);
                }
                if (pass == 1) return last < 0 ? 0 : (int)Math.Min(last + RestTicks, int.MaxValue);
            }
            return 0;
        }

        private static EffModelObj Create(byte[] l)
        {
            EffModelObj o = new EffModelObj();
            o.Pos = Vector3.Zero;                                  // offset from the entry position
            o.Speed = new Vector3(BitConverter.ToSingle(l, 0x24), BitConverter.ToSingle(l, 0x28), BitConverter.ToSingle(l, 0x2C));
            o.DSpeed = BitConverter.ToSingle(l, 0x30);
            o.SpeedPlus = new Vector3(BitConverter.ToSingle(l, 0x40), BitConverter.ToSingle(l, 0x44), BitConverter.ToSingle(l, 0x48));
            o.Ang = Vector3.Zero;                                  // offset from the entry angle (radians)
            o.AngPlus = new Vector3(BitConverter.ToSingle(l, 0x70), BitConverter.ToSingle(l, 0x74), BitConverter.ToSingle(l, 0x78)) * 0.017444445f;
            o.SizeBaseX = 1f; o.SizeBaseY = 1f;
            o.SizePlus = BitConverter.ToSingle(l, 0x94);
            o.DSizePlus = BitConverter.ToSingle(l, 0x98);
            o.R = l[0x9C]; o.G = l[0x9D]; o.B = l[0x9E];
            o.StartA = l[0x9F];
            o.DR = BitConverter.ToSingle(l, 0xA0); o.DG = BitConverter.ToSingle(l, 0xA4);
            o.DB = BitConverter.ToSingle(l, 0xA8); o.DA = BitConverter.ToSingle(l, 0xAC);
            o.ColMaxCnt = BitConverter.ToUInt16(l, 0xB0);
            o.ColStartCnt = BitConverter.ToUInt16(l, 0xB2);
            o.PosStartCnt = BitConverter.ToUInt16(l, 0xB4);
            o.SizeStartCnt = BitConverter.ToUInt16(l, 0xB6);
            o.LifeMax = BitConverter.ToUInt16(l, 0xB8);
            o.LifeTime = BitConverter.ToUInt16(l, 0xBA) << 6;
            o.A = o.ColMaxCnt != 0 ? 0f : o.StartA;
            return o;
        }

        /// <summary>The entry right now. false = it has not started yet or its life is over.
        /// posOffset in game units (the caller divides by 100), angOffset in degrees.</summary>
        public static bool Step(ushort id, byte[] l, out Vector3 posOffset, out Vector3 angOffset)
        {
            posOffset = Vector3.Zero; angOffset = Vector3.Zero;
            if (l == null || l.Length < 300) return true;
            long time = Total, run = -1;
            if (!IsSteady(l))
            {
                time = Tick - Delay(l);
                if (time < 0) return false;
                run = (long)Cycle << 32;
            }
            if (IsEmitter(l))
            {
                // an emitter makes one after the other; the newest that is not cut off by the next one is shown
                int life = LifeOf(id, l), emits = BitConverter.ToUInt16(l, 0x110), every = Math.Max(l[0x10C] + 1, life);
                if (life >= 0)
                {
                    long number = time / every;
                    if (emits != 0) number = Math.Min(number, (emits - 1) / every);
                    time -= number * every;
                    run += number;
                }
            }

            State st;
            ulong line = Hash(l);
            if (!states.TryGetValue(id, out st) || st.Run != run || st.Line != line || st.Tick > time) states[id] = st = new State { Obj = Create(l), Run = run, Line = line };
            for (; st.Tick < time && !st.Dead; st.Tick++) st.Dead = !st.Obj.Step();
            if (st.Dead) return false;
            posOffset = st.Obj.Pos;
            angOffset = st.Obj.Ang * (180f / (float)Math.PI);
            return true;
        }
    }

    internal static partial class EffSim
    {
        public static readonly List<EffModelObj> ModelObjs = new List<EffModelObj>();

        /// <summary>EfmSetObj04: effect entry Id 0xFF of a core Est (item aura) -> one model object. The seed order follows the game.</summary>
        private static void SpawnModelObj(EffGroupRun g, byte[] l, ref uint seed)
        {
            if (ModelObjs.Count >= 64) return;
            EffModelObj o = new EffModelObj();
            o.ModelId = l[2];
            o.Pos = Spread(l, 0x0C, 0x18, ref seed);
            o.Speed = Spread(l, 0x24, 0x34, ref seed);
            o.DSpeed = BitConverter.ToSingle(l, 0x30);
            o.SpeedPlus = Spread(l, 0x40, 0x4C, ref seed);
            o.Ang = Spread(l, 0x58, 0x64, ref seed) * 0.017444445f;
            o.AngPlus = Spread(l, 0x70, 0x7C, ref seed) * 0.017444445f;
            o.SizeBaseX = BitConverter.ToSingle(l, 0x88) * 0.005f;
            o.SizeBaseY = BitConverter.ToSingle(l, 0x8C) * 0.005f;
            float rs = Rnd(ref seed) * BitConverter.ToSingle(l, 0x90) * 0.005f;
            o.SizeBaseX += rs; o.SizeBaseY += rs;
            o.SizePlus = BitConverter.ToSingle(l, 0x94);
            o.DSizePlus = BitConverter.ToSingle(l, 0x98);
            o.R = l[0x9C]; o.G = l[0x9D]; o.B = l[0x9E];
            o.StartA = l[0x9F];
            o.DR = BitConverter.ToSingle(l, 0xA0); o.DG = BitConverter.ToSingle(l, 0xA4);
            o.DB = BitConverter.ToSingle(l, 0xA8); o.DA = BitConverter.ToSingle(l, 0xAC);
            o.ColMaxCnt = BitConverter.ToUInt16(l, 0xB0);
            o.ColStartCnt = BitConverter.ToUInt16(l, 0xB2);
            o.PosStartCnt = BitConverter.ToUInt16(l, 0xB4);
            o.SizeStartCnt = BitConverter.ToUInt16(l, 0xB6);
            o.LifeMax = BitConverter.ToUInt16(l, 0xB8);
            o.LifeTime = BitConverter.ToUInt16(l, 0xBA) << 6;
            o.Blend = l[0xC2];
            o.A = o.ColMaxCnt != 0 ? 0f : o.StartA;   // invisible_factor: 0 while it fades in (Col_max_cnt), else the start alpha
            // parts 0xFF = relative to the group (the Est position); model parts (< 0xF8) = the item model origin = the group offset
            o.GroupRot = g.Rot; o.GroupOffset = g.Offset;
            o.Run = g;
            ModelObjs.Add(o);
        }

        private static void StepModelObjs()
        {
            for (int i = ModelObjs.Count - 1; i >= 0; i--)
                if (Moves(ModelObjs[i].Run) && !ModelObjs[i].Step()) ModelObjs.RemoveAt(i);
        }
    }

    internal static partial class EffInGame
    {
        /// <summary>Draws the effect models (item aura columns). Called from Render, after the meshes and before the particles.</summary>
        private static void DrawModelObjs(Matrix4 view, Matrix4 projection)
        {
            List<EffModelObj> list = EffSim.ModelObjs;
            if (list.Count == 0 || DataBase.ShaderObjs == null) return;

            IShader sh = DataBase.ShaderObjs;
            sh.Use();
            sh.SetMatrix4("view", view);
            sh.SetMatrix4("projection", projection);
            sh.SetVector3("mPosition", Vector3.Zero);
            sh.SetAltRotation(OldRotation.Identity);
            sh.SetInt("effTintOn", 1);

            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.DepthMask(false);
            GL.Disable(EnableCap.CullFace);

            Re4Lit.LitObjectLighting.ClearContext();   // never lit by the room LIT: the game draws them with its own colour

            foreach (EffModelObj o in list)
            {
                Model3D model = EffTextureLibrary.GetCoreModel(o.ModelId);
                if (model == null) continue;

                Vector3 position, scale;
                Matrix4 rotation;
                o.GetPose(out position, out rotation, out scale);
                sh.SetMatrix4("mRotation", rotation);
                sh.SetVector3("mPosition", position);
                sh.SetVector3("mScale", scale);
                sh.SetVector4("effTint", new Vector4(o.R / 255f, o.G / 255f, o.B / 255f, o.A / 255f));
                SetBlend(o.Blend);
                ModelGroup.RenderModelDirect(model);
            }

            sh.SetInt("effTintOn", 0);
            GL.BindVertexArray(0);
            GL.DepthMask(true);
        }
    }
}
