using System;
using System.Diagnostics;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>
    /// "Show In Game" preview of the LIT light attribute movements (LIT byte +0x02, LightMgr.m_pFuncTbl_18[Id]).
    /// Same formulas as the functions of bio4.exe 1.0.6 (checked with the disassembly of LightFuncTbl at file offset 0x804288):
    ///   Id 1 Flicker     (Light01_Move, RVA 0x251290): signed byte +0x70 = range; every tick the same random value in [-range, range)
    ///                    is added to R, G and B of the light colour.
    ///   Id 2 Wave        (Light02_Move, RVA 0x2513D0): floats +0x6C centre, +0x70 range, +0x74 speed, +0x78 start phase (radian);
    ///                    phase += speed * 2PI / 30 per tick, colour = colour * (sin(phase) * range + centre).
    ///   Id 3 Spot Rotate (Light03_Move, RVA 0x2515D0): floats +0x6C,+0x70,+0x74 = rotation (radian) applied to the spot direction
    ///                    (+0x2C) on every tick with RotMatrix, then normalised.
    ///   Id 4 Shadow      nullsub in the game (no movement): nothing to animate here.
    ///   Id 5 Path        (Light05_Move, RVA 0x251700): byte +0x78 path number, byte +0x79 flags (1 = once, 2 = reversed); the path is a list
    ///                    of bytes in Core.udas (see LitPaths), one for each tick; colour = colour * byte / 200. A path that plays once
    ///                    destroys the light at its end: here it starts again after RestartTicks, so that it can be seen.
    ///   Id 6 Fade        (Light06_Move, RVA 0x251890): floats +0x6C start, +0x70 speed; fade = start, then fade += speed per tick,
    ///                    kept in 0..1 (speed &gt; 0 caps at 1, speed &lt;= 0 floors at 0); colour = colour * fade.
    ///   Id 7 Shine       (Light07_Move, RVA 0x2519F0): floats +0x6C..+0x74 = rotation (radian), +0x78..+0x80 = speed; rotation += speed
    ///                    per tick and the parallel light (type 5) position (+0x2C) is
    ///                    (sin(y)cos(x), sin(x), cos(y)cos(x)) * 100000.
    ///   Id 8 Aim At Enemy (Light08_Move, RVA 0x251BC0): only when byte +0x6C = 0; the direction of the light is set to the model part
    ///                    (byte +0x6E) of the first enemy with the number of byte +0x6D (see LitEnemyTarget).
    ///   Id 0x10 Fade Out (Light10_Move, RVA 0x251CC0; the ids 9 to 0F do nothing): byte +0x6C ticks later, intensity = intensity * 0.3 on every
    ///                    tick and the light is destroyed below 0.1. It also starts again here.
    /// The game calls these once per logic frame; the preview uses a fixed 30 ticks per second (deltaTime = 1 per tick).
    /// Nothing is written to the LIT data: the animated lights are copies used only for the bake.
    /// </summary>
    internal static class LitAnimator
    {
        public const double TickRate = 30.0;
        private const int MaxTicksPerStep = 90;
        private const int RestartTicks = 30;

        private sealed class State
        {
            public bool Init;
            public float Radian, Fade;
            public float RotX, RotY, RotZ;
            public float NX, NY, NZ;      // spot direction
            public int FlickValue;        // flicker offset of this tick
            public float WaveValue;       // sin(phase) * range + centre
            public int PathStart = -1, PathPosition;
            public float PathValue = 1f;
            public bool Aimed;
            public int Wait;              // ticks left before the light starts to fade out
            public float Intensity;
            public int Gone;              // ticks since the light was destroyed, 0 = it is there
        }

        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static readonly Random rng = new Random();
        private static State[] states;
        private static ulong stateSignature;
        private static long lastTick = -1;
        private static LitCut animatedCut;

        public static bool IsAnimated(LitLight l)
        {
            if (l == null || !l.IsActive || l.Raw == null || l.Raw.Length < 0x84) return false;
            if (l.Id == 8) return l.Raw[0x6C] == 0;
            return l.Id == 1 || l.Id == 2 || l.Id == 3 || l.Id == 5 || l.Id == 6 || l.Id == 7 || l.Id == 0x10;
        }

        public static bool HasAnimated(LitCut cut)
        {
            if (cut == null) return false;
            for (int i = 0; i < cut.Lights.Count; i++) if (IsAnimated(cut.Lights[i])) return true;
            return false;
        }

        /// <summary>Forgets the running state (next animation starts again from the values stored in the file).</summary>
        public static void Reset()
        {
            states = null;
            lastTick = -1;
            animatedCut = null;
        }

        /// <summary>
        /// Advances the animation to the current time and returns the cut to bake. stepped = false means nothing changed since the
        /// last call (same tick): the returned cut is the one of the last step.
        /// </summary>
        public static LitCut Step(LitCut cut, ulong signature, out bool stepped)
        {
            long nowTick = (long)(clock.Elapsed.TotalSeconds * TickRate);
            if (states == null || stateSignature != signature || states.Length != cut.Lights.Count)
            {
                states = new State[cut.Lights.Count];
                for (int i = 0; i < states.Length; i++) states[i] = new State();
                stateSignature = signature;
                lastTick = nowTick - 1;
                animatedCut = null;
            }

            long ticks = nowTick - lastTick;
            if (ticks <= 0 && animatedCut != null) { stepped = false; return animatedCut; }
            if (ticks < 1) ticks = 1;
            if (ticks > MaxTicksPerStep) ticks = MaxTicksPerStep;
            lastTick = nowTick;

            for (long t = 0; t < ticks; t++)
            {
                for (int i = 0; i < cut.Lights.Count; i++)
                {
                    LitLight l = cut.Lights[i];
                    if (IsAnimated(l)) Advance(l, states[i]);
                }
            }

            LitCut result = new LitCut();
            result.Env = cut.Env;
            for (int i = 0; i < cut.Lights.Count; i++)
            {
                LitLight l = cut.Lights[i];
                result.Lights.Add(IsAnimated(l) ? Apply(l, states[i]) : l);
            }
            animatedCut = result;
            stepped = true;
            return result;
        }

        private static float F(byte[] b, int o) { return BitConverter.ToSingle(b, o); }

        private static float LimitAngle(float a)
        {
            if (float.IsNaN(a) || float.IsInfinity(a)) return 0f;
            return (float)Math.IEEERemainder(a, Math.PI * 2.0);
        }

        private static byte Clamp(int v) { return (byte)(v < 0 ? 0 : (v > 255 ? 255 : v)); }

        private static void Advance(LitLight l, State s)
        {
            byte[] raw = l.Raw;
            if (s.Gone > 0 && ++s.Gone <= RestartTicks) return;
            if (s.Gone > 0) { s.Gone = 0; s.Init = false; }
            switch (l.Id)
            {
                case 1: // Flicker
                    {
                        int c = (sbyte)raw[0x70];
                        s.FlickValue = c != 0 ? (rng.Next(256) % (2 * c)) - c : 0;
                        break;
                    }
                case 2: // Wave
                    {
                        if (!s.Init) { s.Radian = F(raw, 0x78); s.Init = true; }
                        float speed = F(raw, 0x74), range = F(raw, 0x70), centre = F(raw, 0x6C);
                        s.Radian = LimitAngle((float)(speed * (Math.PI * 2.0) / 30.0 + s.Radian));
                        s.WaveValue = (float)Math.Sin(s.Radian) * range + centre;
                        break;
                    }
                case 3: // Spot Rotate
                    {
                        if (!s.Init)
                        {
                            s.NX = l.DirX; s.NY = l.DirY; s.NZ = l.DirZ;
                            s.RotX = F(raw, 0x6C); s.RotY = F(raw, 0x70); s.RotZ = F(raw, 0x74);
                            s.Init = true;
                        }
                        double len = Math.Sqrt(s.NX * s.NX + s.NY * s.NY + s.NZ * s.NZ);
                        if (len < 0.9) { s.NX = 0f; s.NY = 0f; s.NZ = 1f; }
                        // RotMatrix (bio4.exe 0x258B00)
                        double sx = Math.Sin(s.RotX), sy = Math.Sin(s.RotY), sz = Math.Sin(s.RotZ);
                        double cx = Math.Cos(s.RotX), cy = Math.Cos(s.RotY), cz = Math.Cos(s.RotZ);
                        double m0 = cz * cy, m1 = cz * sx * sy - cx * sz, m2 = cz * cx * sy + sz * sx;
                        double m4 = sz * cy, m5 = sz * sx * sy + cz * cx, m6 = cx * sz * sy - cz * sx;
                        double m8 = -sy, m9 = sx * cy, m10 = cy * cx;
                        double x = s.NX, y = s.NY, z = s.NZ;
                        double nx = m0 * x + m1 * y + m2 * z;
                        double ny = m4 * x + m5 * y + m6 * z;
                        double nz = m8 * x + m9 * y + m10 * z;
                        double nl = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                        if (nl > 0.0) { s.NX = (float)(nx / nl); s.NY = (float)(ny / nl); s.NZ = (float)(nz / nl); }
                        else { s.NX = 0f; s.NY = 0f; s.NZ = 0f; }
                        break;
                    }
                case 5: // Path
                    {
                        if (!s.Init) { s.PathStart = s.PathPosition = LitPaths.Find(raw[0x78]); s.Init = true; }
                        byte value;
                        if (s.PathStart < 0) s.PathValue = 1f;
                        else if (LitPaths.Move(s.PathStart, ref s.PathPosition, raw[0x79], out value)) s.PathValue = value / (float)LitPaths.Full;
                        else s.Gone = 1;
                        break;
                    }
                case 6: // Fade
                    {
                        float start = F(raw, 0x6C), speed = F(raw, 0x70);
                        if (!s.Init) { s.Fade = start; s.Init = true; }
                        s.Fade += speed;
                        if (speed <= 0f) { if (!(s.Fade > 0f)) s.Fade = 0f; }
                        else if (s.Fade > 1f) s.Fade = 1f;
                        break;
                    }
                case 7: // Shine
                    {
                        if (!s.Init) { s.RotX = F(raw, 0x6C); s.RotY = F(raw, 0x70); s.RotZ = F(raw, 0x74); s.Init = true; }
                        s.RotX = LimitAngle(s.RotX + F(raw, 0x78));
                        s.RotY = LimitAngle(s.RotY + F(raw, 0x7C));
                        s.RotZ = LimitAngle(s.RotZ + F(raw, 0x80));
                        break;
                    }
                case 8: // Aim At Enemy
                    {
                        OpenTK.Vector3 target;
                        s.Aimed = LitEnemyTarget.TryGet(raw[0x6D], raw[0x6E], out target);
                        if (!s.Aimed) break;
                        OpenTK.Vector3 to = target - new OpenTK.Vector3(l.PX, l.PY, l.PZ);
                        if (to != OpenTK.Vector3.Zero) to.Normalize();
                        s.NX = to.X; s.NY = to.Y; s.NZ = to.Z;
                        break;
                    }
                case 0x10: // Fade Out
                    {
                        if (!s.Init) { s.Wait = raw[0x6C]; s.Intensity = l.Intensity; s.Init = true; }
                        if (s.Wait > 0) { s.Wait--; break; }
                        s.Intensity *= 0.3f;
                        if (s.Intensity < 0.1f) s.Gone = 1;
                        break;
                    }
            }
        }

        private static LitLight Apply(LitLight source, State s)
        {
            LitLight l = source.Clone();
            if (s.Gone > 0) { l.Disabled = true; return l; }
            switch (l.Id)
            {
                case 1:
                    l.R = Clamp(source.R + s.FlickValue); l.G = Clamp(source.G + s.FlickValue); l.B = Clamp(source.B + s.FlickValue);
                    break;
                case 2:
                    l.R = Clamp((int)(source.R * s.WaveValue)); l.G = Clamp((int)(source.G * s.WaveValue)); l.B = Clamp((int)(source.B * s.WaveValue));
                    break;
                case 3:
                    l.DirX = s.NX; l.DirY = s.NY; l.DirZ = s.NZ;
                    break;
                case 5:
                    l.R = Clamp((int)(source.R * s.PathValue)); l.G = Clamp((int)(source.G * s.PathValue)); l.B = Clamp((int)(source.B * s.PathValue));
                    break;
                case 8:
                    if (s.Aimed) { l.DirX = s.NX; l.DirY = s.NY; l.DirZ = s.NZ; }
                    break;
                case 0x10:
                    l.Intensity = s.Intensity;
                    break;
                case 6:
                    l.R = Clamp((int)(source.R * s.Fade)); l.G = Clamp((int)(source.G * s.Fade)); l.B = Clamp((int)(source.B * s.Fade));
                    break;
                case 7:
                    l.OffX = (float)(Math.Sin(s.RotY) * Math.Cos(s.RotX) * 100000.0);
                    l.OffY = (float)(Math.Sin(s.RotX) * 100000.0);
                    l.OffZ = (float)(Math.Cos(s.RotY) * Math.Cos(s.RotX) * 100000.0);
                    break;
            }
            return l;
        }
    }
}
