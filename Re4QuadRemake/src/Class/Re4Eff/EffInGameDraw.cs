using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class.Re4Eff
{
    // =====================================================================================
    //  EFF "Show in Game" - part 3 : per type move (path / rope) and per type drawing
    // =====================================================================================

    internal static partial class EffSim
    {
        private static float RR() { return (float)(rng.NextDouble() * 2.0 - 1.0); }

        /// <summary>cEsp06 (esp06_CommonMove): follows a Table 9 path. false = the particle is deleted</summary>
        private static bool MovePath(EffParticle p)
        {
            EffPath path = p.Path;
            if (path == null || path.Length <= 0f) return false;
            if (p.StopCnt > 0) p.StopCnt--;
            else p.PathDist += p.PathSpeed;
            float d = p.PathDist;
            if (d < 0f || d >= path.Length)
            {
                if ((p.PathFlg & 1) != 0)
                {
                    d -= (float)Math.Floor(d / path.Length) * path.Length;
                    p.PathDist = d;
                }
                else if ((p.PathFlg & 2) != 0)
                {
                    d = d < 0f ? 0f : path.Length - 0.01f;
                    p.PathDist = d; p.PathSpeed = 0f; p.PathAccel = 0f;
                }
                else return false;
            }
            Vector3 pos;
            if (!EffPaths.GetPos(path, d, out pos)) return false;
            if ((p.PathFlg & 0x80) != 0) pos = EffMath.Xform(pos, p.PathMat);
            pos += p.LocalPos;
            if (p.InGroup) pos = EffMath.Xform(pos, p.GroupRot) + p.GroupOffset;
            p.Pos = pos;
            return true;
        }

        /// <summary>cEsp16::move : verlet like rope. Hist[0] = emitter position, the others follow with a max distance</summary>
        private static void MoveRope(EffParticle p)
        {
            int n = p.HistN;
            if (p.Hist == null || p.HistSpd == null || n < 2) return;
            Vector3 dst = p.Pos;
            for (int i = 1; i < n; i++)
            {
                p.Hist[i] += p.HistSpd[i];
                Vector3 b = p.Hist[i - 1] - p.Hist[i];
                float len = b.Length;
                if (p.RopeMaxLen < len)
                {
                    Vector3 a = len > 1e-9f ? b / len : Vector3.Zero;
                    b = a * (-p.RopeMaxLen);
                    p.Hist[i] = p.Hist[i - 1] + b;
                    float dot = Vector3.Dot(a, p.HistSpd[i]);
                    b = a * (-dot);                           // nen_mul = 1.0 (value is not readable from the exe)
                    p.HistSpd[i] += b;
                }
                p.Hist[i] += new Vector3(RR() * p.Vec2.X, RR() * p.Vec2.Y, RR() * p.Vec2.Z);
                b *= p.RopeNen;
                p.HistSpd[i] += b;
                p.HistSpd[i - 1] -= b;
                p.HistSpd[i] += p.Vec1;
                p.HistSpd[i] *= p.RopeDel;
            }
            p.Hist[0] = dst;
        }

        /// <summary>one tick of a copy (used by the type 0x0A snapshots)</summary>
        internal static bool StepCopy(EffParticle p) { return MoveParticle(p); }
    }

    internal static partial class EffInGame
    {
        private static Vector3 cCam, cRight, cUp, cFwd;
        private static Matrix4 cView, cProj;
        private static int vpX, vpY, vpW, vpH;
        private static readonly Matrix4 screenProj = Matrix4.CreateOrthographicOffCenter(0f, 512f, 448f, 0f, -1f, 1f);

        private static void UseSpace(Shader s, int space)
        {
            s.Use();
            if (space == 0) { s.SetMatrix4("view", cView); s.SetMatrix4("projection", cProj); }
            else { s.SetMatrix4("view", Matrix4.Identity); s.SetMatrix4("projection", screenProj); }
        }

        private static bool GetTex(EffParticle p, out EffAnim a, out int tex)
        {
            tex = 0;
            a = EffTextureLibrary.Get(p);
            if (a == null || a.Tex == null || a.Tex.Length == 0) return false;
            int fi = p.PtnNo;
            if (fi >= a.Tex.Length) fi = a.Tex.Length - 1;
            if (fi < 0) fi = 0;
            tex = a.Tex[fi];
            return tex != 0;
        }

        private static void Colors(EffParticle p, out float r, out float g, out float b, out float al)
        {
            r = Clamp01(p.R / 255f); g = Clamp01(p.G / 255f); b = Clamp01(p.B / 255f); al = Clamp01(p.A * p.Fade / 255f);
        }

        /// <summary>sets every uniform of the sprite vertex shader (shared by the sprite and the fx fragment shaders). Leaves the program in use.</summary>
        private static void QuadSetup(Shader s, int space, Vector3 center, Vector3 axR, Vector3 axU, float sx, float sy,
            float x0, float y0, float flipX, float flipY, float cr, float sr, Vector4 uv)
        {
            UseSpace(s, space);
            s.SetVector3("uCenter", center);
            s.SetVector3("uRight", axR);
            s.SetVector3("uUp", axU);
            s.SetVector4("uSize", new Vector4(sx, sy, 0f, 0f));
            s.SetVector4("uOffset", new Vector4(x0, y0, 0f, 0f));
            s.SetVector4("uFlip", new Vector4(flipX, flipY, 0f, 0f));
            s.SetVector4("uRot", new Vector4(cr, sr, 0f, 0f));
            s.SetVector4("uAsp", new Vector4(1f, 1f, 0f, 0f));
            s.SetVector4("uUv", uv);
        }

        private static void QuadDraw()
        {
            GL.BindVertexArray(vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        }

        private static readonly Vector4 UvFull = new Vector4(1f, 1f, 0f, 0f);

        // ------------------------------------------------------------------ triangle / line batches (trailShader)

        private static void FlushTv(PrimitiveType prim, int tex, int blend, int space)
        {
            if (tv.Count == 0) return;
            SetBlend(blend);
            UseSpace(trailShader, space);
            trailShader.SetInt("uTex", 0);
            trailShader.SetFloat("uUseTex", tex != 0 ? 1f : 0f);
            GL.ActiveTexture(TextureUnit.Texture0);
            if (tex != 0) GL.BindTexture(TextureTarget.Texture2D, tex);
            GL.BindVertexArray(tvao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, tvbo);
            float[] arr = tv.ToArray();
            GL.BufferData(BufferTarget.ArrayBuffer, arr.Length * sizeof(float), arr, BufferUsageHint.StreamDraw);
            GL.DrawArrays(prim, 0, arr.Length / 9);
            GL.BindVertexArray(0);
            tv.Clear();
        }

        // ------------------------------------------------------------------ generic sprite (world or screen)

        private static void DrawSprite(EffParticle p, EffAnim a, int tex, Vector3 gpos, float alphaMul, Vector4 uv, bool wrap, bool forceOrient, bool allowShim, bool noDepth)
        {
            bool scr = p.Screen;
            float k = scr ? 1f : 0.01f;
            float sx = p.SizeX * p.SizeMul * k, sy = p.SizeY * p.SizeMul * k;
            if (sx <= 0f || sy <= 0f) return;

            float x0 = a.Cx == 0 ? -0.5f : -(float)a.Cx / (a.W > 0 ? a.W : 1);
            float y0 = a.Cy == 0 ? -0.5f : (float)a.Cy / (a.H > 0 ? a.H : 1) - 1f;
            float flipX = (p.Tool & 2) != 0 ? -1f : 1f;
            float flipY = (p.Tool & 4) != 0 ? -1f : 1f;

            Vector3 center, axR, axU;
            float cr, sr;
            if (scr)
            {
                center = new Vector3(gpos.X, gpos.Y, 0f);
                axR = Vector3.UnitX; axU = -Vector3.UnitY;
                cr = (float)Math.Cos(p.Ang.Z); sr = (float)Math.Sin(p.Ang.Z);
            }
            else
            {
                center = gpos / 100f;
                axR = cRight; axU = cUp;
                cr = (float)Math.Cos(p.Ang.Z); sr = (float)Math.Sin(p.Ang.Z);
                if ((p.Tool & 1) != 0 || forceOrient)
                {
                    Matrix4 m = Matrix4.CreateRotationZ(p.Ang.Z) * Matrix4.CreateRotationX(p.Ang.X) * Matrix4.CreateRotationY(p.Ang.Y);
                    axR = EffMath.Xform(Vector3.UnitX, m);
                    axU = EffMath.Xform(Vector3.UnitY, m);
                    cr = 1f; sr = 0f;
                }
            }

            float r, g, b, al;
            Colors(p, out r, out g, out b, out al);
            al = Clamp01(al * alphaMul);

            if (noDepth) GL.Disable(EnableCap.DepthTest);
            GL.ActiveTexture(TextureUnit.Texture0);

            if (allowShim && p.ShimmerType != 0 && EffScreen.Valid)
            {
                // heat haze: the sprite colour moves the scene behind it
                SetBlend(0);
                QuadSetup(fxShader, scr ? 1 : 0, center, axR, axU, sx, sy, x0, y0, flipX, flipY, cr, sr, uv);
                fxShader.SetInt("uTex", 0);
                fxShader.SetInt("uScene", 1);
                fxShader.SetVector4("uVp", new Vector4(vpW, vpH, 0f, 0f));
                fxShader.SetVector4("uVpO", new Vector4(vpX, vpY, 0f, 0f));
                fxShader.SetVector4("uColor", new Vector4(1f, 1f, 1f, al));
                fxShader.SetInt("uMode", 0);
                fxShader.SetFloat("uPow", (p.ShimPow + 1) * 0.004f);
                fxShader.SetFloat("uUseMask", 1f);
                GL.BindTexture(TextureTarget.Texture2D, tex);
                GL.ActiveTexture(TextureUnit.Texture1);
                GL.BindTexture(TextureTarget.Texture2D, EffScreen.Tex);
                GL.ActiveTexture(TextureUnit.Texture0);
                QuadDraw();
            }
            else
            {
                if (p.Blend == 4) { r *= al; g *= al; b *= al; al = 1f; }
                SetBlend(p.Blend);
                QuadSetup(shader, scr ? 1 : 0, center, axR, axU, sx, sy, x0, y0, flipX, flipY, cr, sr, uv);
                shader.SetInt("uTex", 0);
                shader.SetFloat("uWrap", wrap ? 1f : 0f);
                shader.SetVector4("uColor", new Vector4(r, g, b, al));
                GL.BindTexture(TextureTarget.Texture2D, tex);
                QuadDraw();
            }
            if (noDepth) GL.Enable(EnableCap.DepthTest);
        }

        // ------------------------------------------------------------------ ribbons

        /// <summary>ribbon of camera facing quads through pts[0..n-1] (0x01 / 0x12 / 0x16 / 0x19). pts in editor units.</summary>
        private static void Ribbon(EffParticle p, int tex, Vector3[] pts, int n, float wStart, float wEnd, float alpha)
        {
            if (n < 2) return;
            float r, g, b, al;
            Colors(p, out r, out g, out b, out al);
            al = Clamp01(al * alpha);
            if (p.Blend == 4) { r *= al; g *= al; b *= al; al = 1f; }
            bool vflip = (p.Tool & 4) != 0, uflip = (p.Tool & 2) != 0;
            tv.Clear();
            Vector3 prevL = Vector3.Zero, prevR = Vector3.Zero; bool have = false;
            Vector3 lastSide = Vector3.Zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 cur = pts[i];
                Vector3 dir = i < n - 1 ? pts[i + 1] - cur : cur - pts[i - 1];
                Vector3 side = Vector3.Cross(dir, cur - cCam);
                if (side.LengthSquared > 1e-14f) { side.Normalize(); lastSide = side; }
                else side = lastSide;
                float t = n > 1 ? (float)i / (n - 1) : 0f;
                float w = (t * wEnd + (1f - t) * wStart);
                Vector3 cl = cur + side * w, cr2 = cur - side * w;
                float v = vflip ? 1f - t : t;
                if (have)
                {
                    float vp = vflip ? 1f - (float)(i - 1) / (n - 1) : (float)(i - 1) / (n - 1);
                    float u0 = uflip ? 1f : 0f, u1 = uflip ? 0f : 1f;
                    V(prevL, u0, vp, r, g, b, al); V(prevR, u1, vp, r, g, b, al); V(cr2, u1, v, r, g, b, al);
                    V(prevL, u0, vp, r, g, b, al); V(cr2, u1, v, r, g, b, al); V(cl, u0, v, r, g, b, al);
                }
                prevL = cl; prevR = cr2; have = true;
            }
            FlushTv(PrimitiveType.Triangles, tex, p.Blend, 0);
        }

        // 0x01: Wari+1 points on the (analytic) trajectory, every point is Long+1 ticks older than the previous one
        private static void DrawStrip01(EffParticle p, int tex)
        {
            int wari = p.Wari; if (wari < 2) wari = 2; if (wari > 18) wari = 18;
            int step = p.Long + 1;
            Matrix4 rot = Matrix4.CreateRotationZ(p.Ang.Z) * Matrix4.CreateRotationX(p.Ang.X) * Matrix4.CreateRotationY(p.Ang.Y);
            Vector3 spd = EffMath.Xform(p.Speed0, rot), spl = EffMath.Xform(p.SpeedPlus0, rot);
            int life = p.LifeTime;
            int[] tk = new int[wari + 1];
            int maxT = 0;
            for (int k = 0; k <= wari; k++) { int t = life - k * step; if (t < 0) t = 0; tk[k] = t; if (t > maxT) maxT = t; }
            if (maxT > 4000) maxT = 4000;
            Vector3[] at = new Vector3[maxT + 1];
            Vector3 pos = p.Origin, sp = spd;
            at[0] = pos;
            for (int t = 1; t <= maxT; t++)
            {
                pos += sp;
                sp = (sp + spl) * p.DSpeed0;
                at[t] = pos;
            }
            Vector3[] pts = new Vector3[wari + 1];
            for (int k = 0; k <= wari; k++) pts[k] = at[Math.Min(tk[k], maxT)] / 100f;
            Ribbon(p, tex, pts, wari + 1, p.SizeX * p.SizeMul / 100f, p.SizeY * p.SizeMul / 100f, 1f);
        }

        // 0x03: the last 4..6 positions as a line strip (or a small diamond when Work8[0] == 0x0A)
        private static void DrawLines03(EffParticle p)
        {
            if (p.Hist == null) return;
            float r, g, b, al;
            Colors(p, out r, out g, out b, out al);
            tv.Clear();
            if (p.MaxPts == 0x0A)
            {
                Vector3 c = p.Hist[0] / 100f;
                float s = p.SizeX * 0.5f / 100f;
                Vector3 a = cUp * s;
                Vector3 bb = Vector3.Cross(a, c - cCam);
                if (bb.LengthSquared < 1e-14f) return;
                bb.Normalize(); bb *= s;
                Vector3 c0 = c + bb, c1 = c + a, c2 = c - bb, c3 = c - a;
                V(c0, 0, 0, r, g, b, al); V(c1, 0, 0, r, g, b, al); V(c2, 0, 0, r, g, b, al);
                V(c0, 0, 0, r, g, b, al); V(c2, 0, 0, r, g, b, al); V(c3, 0, 0, r, g, b, al);
                FlushTv(PrimitiveType.Triangles, 0, p.Blend, 0);
                return;
            }
            int n = Math.Min(p.MaxPts, p.Hist.Length);
            n = Math.Min(n, p.LifeTime + 1);
            for (int i = 0; i + 1 < n; i++)
            {
                V(p.Hist[i] / 100f, 0, 0, r, g, b, al);
                V(p.Hist[i + 1] / 100f, 0, 0, r, g, b, al);
            }
            FlushTv(PrimitiveType.Lines, 0, p.Blend, 0);
        }

        // 0x04: textured tiles in the 512x448 screen (flag bit0 = repeat in x, bit1 = repeat in y)
        private static void DrawTiles04(EffParticle p, int tex)
        {
            int sx = (int)p.SizeX, sy = (int)p.SizeY;
            if (sx < 1) sx = 1; if (sy < 1) sy = 1;
            int flag = p.W0;
            int nx = 1, ny = 1;
            int x = (int)p.Pos.X, y = (int)p.Pos.Y;
            if ((flag & 1) != 0) { nx = 0x21E / sx + 2; if (x > 0) x -= ((x + sx - 1) / sx) * sx; }
            if ((flag & 2) != 0) { ny = 0x1C0 / sy + 2; if (y > 0) y -= ((y + sy - 1) / sy) * sy; }
            if (nx * ny > 6000) return;
            float r, g, b, al;
            Colors(p, out r, out g, out b, out al);
            if (p.Blend == 4) { r *= al; g *= al; b *= al; al = 1f; }
            tv.Clear();
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x0 = x + i * sx, y0 = y + j * sy, x1 = x0 + sx, y1 = y0 + sy;
                    Vector3 a0 = new Vector3(x0, y0, 0), a1 = new Vector3(x1, y0, 0), a2 = new Vector3(x1, y1, 0), a3 = new Vector3(x0, y1, 0);
                    V(a0, 0, 0, r, g, b, al); V(a1, 1, 0, r, g, b, al); V(a2, 1, 1, r, g, b, al);
                    V(a0, 0, 0, r, g, b, al); V(a2, 1, 1, r, g, b, al); V(a3, 0, 1, r, g, b, al);
                }
            FlushTv(PrimitiveType.Triangles, tex, p.Blend, 1);
        }

        // ------------------------------------------------------------------ screen effects (scene copy)

        private static bool ProjectToScreen(Vector3 world, out Vector2 uv, out float ndcLen)
        {
            Vector4 c = Vector4.Transform(new Vector4(world, 1f), cView * cProj);
            uv = new Vector2(0.5f, 0.5f); ndcLen = 0f;
            if (c.W <= 1e-5f) return false;
            float nx = c.X / c.W, ny = c.Y / c.W;
            uv = new Vector2(nx * 0.5f + 0.5f, ny * 0.5f + 0.5f);
            ndcLen = (float)Math.Sqrt(nx * nx + ny * ny);
            return true;
        }

        private static void DrawFullscreenFx(EffParticle p, int mode, Vector2 center, float pow, int tex, bool useMask, float r, float g, float b, float al)
        {
            if (!EffScreen.Valid) return;
            GL.Disable(EnableCap.DepthTest);
            if (mode == 2 || mode == 3) { GL.Enable(EnableCap.Blend); GL.BlendFunc(BlendingFactor.One, BlendingFactor.One); }
            else SetBlend(0);
            QuadSetup(fxShader, 1, new Vector3(256f, 224f, 0f), Vector3.UnitX, -Vector3.UnitY, 512f, 448f, -0.5f, -0.5f, 1f, 1f, 1f, 0f, UvFull);
            fxShader.SetInt("uTex", 0);
            fxShader.SetInt("uScene", 1);
            fxShader.SetVector4("uVp", new Vector4(vpW, vpH, 0f, 0f));
            fxShader.SetVector4("uVpO", new Vector4(vpX, vpY, 0f, 0f));
            fxShader.SetVector4("uColor", new Vector4(r, g, b, al));
            fxShader.SetVector4("uCenter2v", new Vector4(center.X, center.Y, 0f, 0f));
            fxShader.SetInt("uMode", mode);
            fxShader.SetFloat("uPow", pow);
            fxShader.SetFloat("uUseMask", useMask ? 1f : 0f);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, tex != 0 ? tex : whiteTex);
            GL.ActiveTexture(TextureUnit.Texture1);
            GL.BindTexture(TextureTarget.Texture2D, EffScreen.Tex);
            GL.ActiveTexture(TextureUnit.Texture0);
            QuadDraw();
            GL.Enable(EnableCap.DepthTest);
        }

        // ------------------------------------------------------------------ one particle

        // optional EffInGame_hide.txt next to the exe: one entry per line, "04" hides ESP id 0x04, "tex:72" hides texture 0x72, "#" = comment
        private static HashSet<int> hideIds = null, hideTex = null;
        private static void LoadHide()
        {
            hideIds = new HashSet<int>(); hideTex = new HashSet<int>();
            try
            {
                string f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EffInGame_hide.txt");
                if (!System.IO.File.Exists(f)) return;
                foreach (string raw in System.IO.File.ReadAllLines(f))
                {
                    string l = raw.Trim().ToLowerInvariant();
                    if (l.Length == 0 || l[0] == '#') continue;
                    bool tex = l.StartsWith("tex:");
                    if (tex) l = l.Substring(4);
                    if (l.StartsWith("0x")) l = l.Substring(2);
                    int v;
                    if (!int.TryParse(l, System.Globalization.NumberStyles.HexNumber, null, out v)) continue;
                    if (tex) hideTex.Add(v); else hideIds.Add(v);
                }
            }
            catch { }
        }
        // EffInGame_screen.txt (optional): textures that are drawn in screen space when Parts = F8..FD. Default: C5 only (rain A, 1_8_C5)
        private static HashSet<int> screenTex = null;
        public static void ReloadConfig() { hideIds = null; hideTex = null; screenTex = null; }
        public static bool IsScreenTex(int tex)
        {
            if (screenTex == null)
            {
                screenTex = new HashSet<int>();
                bool any = false;
                try
                {
                    string f = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EffInGame_screen.txt");
                    if (System.IO.File.Exists(f))
                        foreach (string raw in System.IO.File.ReadAllLines(f))
                        {
                            string l = raw.Trim().ToLowerInvariant();
                            if (l.Length == 0 || l[0] == '#') continue;
                            if (l.StartsWith("tex:")) l = l.Substring(4);
                            if (l.StartsWith("0x")) l = l.Substring(2);
                            int v;
                            if (int.TryParse(l, System.Globalization.NumberStyles.HexNumber, null, out v)) { screenTex.Add(v); any = true; }
                        }
                }
                catch { }
                if (!any) screenTex.Add(0xC5);
            }
            return screenTex.Contains(tex);
        }
        private static bool IsHidden(EffParticle p)
        {
            if (hideIds == null) LoadHide();
            return hideIds.Contains(p.Id) || hideTex.Contains(p.TexId);
        }

        /// <summary>"Hide Effect Screen": effects drawn on the screen itself = screen space particles and the full screen filters (0x18 / 0x45 / 0x46).</summary>
        private static bool IsScreenEffect(EffParticle p)
        {
            byte id = p.Id;
            return p.Screen || id == 0x18 || id == 0x45 || id == 0x46;
        }

        private static bool NeedsScene(EffParticle p)
        {
            byte id = p.Id;
            if (id == 0x0F || id == 0x18 || id == 0x45 || id == 0x46) return true;
            return p.ShimmerType != 0 && id != 0x04 && id != 0x09 && id != 0x12 && id != 0x16 && id != 0x19;
        }

        private static void DrawParticle(EffParticle p)
        {
            byte id = p.Id;
            if (IsHidden(p)) return;
            if (Globals.EffHideScreen && IsScreenEffect(p)) return;
            EffTextureLibrary.Log("draw id=0x" + id.ToString("X2") + " tex=0x" + p.TexId.ToString("X2") + " parts=0x" + p.Parts.ToString("X2") + (p.Screen ? " SCREEN" : " world")
                + " blend=" + p.Blend + " size=" + p.SizeX.ToString("0.#") + "x" + p.SizeY.ToString("0.#") + " shimmer=" + p.ShimmerType);
            if (id == 0x09) { DrawTrail(p, cView, cProj, cCam); return; }

            EffAnim a; int tex;
            bool haveTex = GetTex(p, out a, out tex);

            switch (id)
            {
                case 0x01:
                    if (haveTex) DrawStrip01(p, tex);
                    return;
                case 0x02:
                    if (haveTex)
                    {
                        // flat quad; fades when seen edge on
                        Matrix4 m = Matrix4.CreateRotationZ(p.Ang.Z) * Matrix4.CreateRotationX(p.Ang.X) * Matrix4.CreateRotationY(p.Ang.Y);
                        Vector3 nrm = EffMath.Xform(Vector3.UnitZ, m);
                        Vector3 dv = p.Pos / 100f - cCam;
                        float f = dv.LengthSquared > 1e-12f ? Math.Abs(Vector3.Dot(nrm, dv.Normalized())) : 1f;
                        DrawSprite(p, a, tex, p.Pos, Clamp01(f * 3f), UvFull, false, true, false, false);
                    }
                    return;
                case 0x03:
                    DrawLines03(p);
                    return;
                case 0x04:
                    if (haveTex) DrawTiles04(p, tex);
                    return;
                case 0x08:
                    if (haveTex) DrawSprite(p, a, tex, p.Pos, 1f, new Vector4(p.DivX, p.DivY, -p.ScrX, p.ScrY), true, false, false, false);
                    return;
                case 0x0A:
                    if (!haveTex) return;
                    if (p.W2 != 0)
                    {
                        // snapshots of the next 50 ticks, redrawn every frame
                        EffParticle c = p.CloneShallow();
                        for (int i = 0; i < 50; i++)
                        {
                            if (!EffSim.StepCopy(c)) break;
                            DrawSprite(c, a, tex, c.Pos, 1f, UvFull, false, false, false, false);
                        }
                    }
                    else DrawSprite(p, a, tex, p.Pos, 1f, UvFull, false, false, false, false);
                    return;
                case 0x0E:
                    if (haveTex)
                    {
                        Vector2 suv; float nl;
                        if (!ProjectToScreen(p.Pos / 100f, out suv, out nl)) return;
                        float fall = Clamp01(1.4f - nl);
                        DrawSprite(p, a, tex, p.Pos, fall, UvFull, false, false, false, true);
                    }
                    return;
                case 0x0F:
                    if (haveTex && EffScreen.Valid)
                    {
                        float r, g, b, al; Colors(p, out r, out g, out b, out al);
                        float sx = p.SizeX * p.SizeMul / 100f, sy = p.SizeY * p.SizeMul / 100f;
                        if (sx <= 0f || sy <= 0f) return;
                        float x0 = a.Cx == 0 ? -0.5f : -(float)a.Cx / (a.W > 0 ? a.W : 1);
                        float y0 = a.Cy == 0 ? -0.5f : (float)a.Cy / (a.H > 0 ? a.H : 1) - 1f;
                        SetBlend(0);
                        QuadSetup(fxShader, 0, p.Pos / 100f, cRight, cUp, sx, sy, x0, y0, (p.Tool & 2) != 0 ? -1f : 1f, (p.Tool & 4) != 0 ? -1f : 1f,
                            (float)Math.Cos(p.Ang.Z), (float)Math.Sin(p.Ang.Z), UvFull);
                        fxShader.SetInt("uTex", 0); fxShader.SetInt("uScene", 1);
                        fxShader.SetVector4("uVp", new Vector4(vpW, vpH, 0f, 0f));
                        fxShader.SetVector4("uVpO", new Vector4(vpX, vpY, 0f, 0f));
                        fxShader.SetVector4("uColor", new Vector4(1f, 1f, 1f, al));
                        fxShader.SetInt("uMode", 0);
                        fxShader.SetFloat("uPow", (p.W0 + 1) * 0.05f);
                        fxShader.SetFloat("uUseMask", 1f);
                        GL.ActiveTexture(TextureUnit.Texture0); GL.BindTexture(TextureTarget.Texture2D, tex);
                        GL.ActiveTexture(TextureUnit.Texture1); GL.BindTexture(TextureTarget.Texture2D, EffScreen.Tex);
                        GL.ActiveTexture(TextureUnit.Texture0);
                        QuadDraw();
                    }
                    return;
                case 0x12:
                case 0x16:
                    if (haveTex && p.Hist != null)
                    {
                        int n = Math.Min(p.HistN, p.LifeTime + 1);
                        if (n < 2) return;
                        Vector3[] pts = new Vector3[n];
                        for (int i = 0; i < n; i++) pts[i] = p.Hist[i] / 100f;
                        Ribbon(p, tex, pts, n, p.SizeX * p.SizeMul / 100f, p.SizeY * p.SizeMul / 100f, 1f);
                    }
                    return;
                case 0x18:
                    {
                        Vector2 suv; float nl;
                        if (!ProjectToScreen(p.Pos / 100f, out suv, out nl)) suv = new Vector2(0.5f, 0.5f);
                        float r, g, b, al; Colors(p, out r, out g, out b, out al);
                        float pow = Clamp01(Math.Abs(p.Dist.X) * 0.01f);
                        DrawFullscreenFx(p, 1, suv, pow, tex, false, 1f, 1f, 1f, al);
                    }
                    return;
                case 0x19:
                    {
                        Vector3 dir = p.Dist;
                        if (dir.LengthSquared < 1e-9f) dir = Vector3.UnitZ;
                        dir.Normalize();
                        float maxd = p.Vec1.X != 0f ? p.Vec1.X : 12000f;
                        Vector3 a0 = p.Pos / 100f, a1 = a0 + dir * (maxd / 100f);
                        if (haveTex)
                            Ribbon(p, tex, new Vector3[] { a0, a1 }, 2, p.SizeX * p.SizeMul / 100f, p.SizeX * p.SizeMul / 100f, 1f);
                        else
                        {
                            float r, g, b, al; Colors(p, out r, out g, out b, out al);
                            tv.Clear(); V(a0, 0, 0, r, g, b, al); V(a1, 0, 0, r, g, b, al);
                            FlushTv(PrimitiveType.Lines, 0, p.Blend, 0);
                        }
                    }
                    return;
                case 0x45:
                    {
                        Vector2 suv; float nl;
                        if (!ProjectToScreen(p.Pos / 100f, out suv, out nl)) suv = new Vector2(0.5f, 0.5f);
                        float r, g, b, al; Colors(p, out r, out g, out b, out al);
                        DrawFullscreenFx(p, 2, suv, 0.12f, tex, false, r, g, b, al);
                    }
                    return;
                case 0x46:
                    {
                        float r, g, b, al; Colors(p, out r, out g, out b, out al);
                        DrawFullscreenFx(p, 3, new Vector2(0.5f, 0.5f), (p.W0 + 1) * 1.5f, tex, false, r, g, b, al);
                    }
                    return;
                case 0x47:
                    if (haveTex)
                    {
                        DrawSprite(p, a, tex, p.Pos, 1f, UvFull, false, false, false, true);
                        EffParticle c = p;
                        Vector3 save = c.Pos;
                        c.Pos = save + new Vector3(448f, 0f, 0f); DrawSprite(c, a, tex, c.Pos, 1f, UvFull, false, false, false, true);
                        c.Pos = save - new Vector3(448f, 0f, 0f); DrawSprite(c, a, tex, c.Pos, 1f, UvFull, false, false, false, true);
                        c.Pos = save;
                    }
                    return;
            }

            // ---- everything else: one sprite (world billboard or screen space)
            if (!haveTex) return;
            Vector3 pos = p.Pos;
            if (id == 0x0B && !p.Screen)
            {
                Vector3 dirv = pos / 100f - cCam;
                if (dirv.LengthSquared > 1e-8f)
                {
                    dirv.Normalize();
                    Vector3 axb = Vector3.Cross(dirv, cUp);
                    pos += (dirv * (-p.Dist.Z / 100f) + axb * (p.JitX * p.Dist.X / 100f) + cUp * (p.JitY * p.Dist.Y / 100f)) * 100f;
                }
            }
            DrawSprite(p, a, tex, pos, 1f, UvFull, false, false, true, false);
        }

        // ------------------------------------------------------------------ frame

        /// <summary>cEsp15::move: the particle is kept inside a cube (edge = Range * 1.2) around the camera: when it leaves, it is moved
        /// back by whole cube sizes along the camera right / up axes, and the depth wraps every Range along the view direction.
        /// It fades out between Del_ratio * Range and Range of depth.</summary>
        private static void Update15(EffParticle p, Vector3 camPos)
        {
            float range = p.Range15;
            if (range <= 0.0001f) return;
            Vector3 cam = camPos * 100f;
            float y0 = p.Pos.Y;
            float half = range * 0.6f, full = half + half;
            float minY = p.MinY15;
            bool aboveMin = minY == 0f || minY <= p.Pos.Y;

            Vector3 right = Vector3.Cross(cFwd, cUp);
            if (right.LengthSquared > 0f) right.Normalize();
            float d = Vector3.Dot(p.Pos - cam, right);
            int n = (int)((d < 0f ? d - half : half + d) / full);
            if (n != 0) p.Pos -= right * (full * n);

            Vector3 up = cUp; if (up.LengthSquared > 0f) up.Normalize();
            d = Vector3.Dot(p.Pos - cam, up);
            n = (int)((d < 0f ? d - half : half + d) / full);
            if (n != 0) p.Pos -= up * (full * n);

            Vector3 fwd = cFwd; if (fwd.LengthSquared > 0f) fwd.Normalize();
            float depth = Vector3.Dot(p.Pos - cam, fwd);
            float q = depth / range;
            n = depth < 0f ? (int)q - 1 : (int)q;
            if (n != 0) { p.Pos -= fwd * (range * n); depth = Vector3.Dot(p.Pos - cam, fwd); }

            float fade = 1f;
            float start = p.DelRatio15 * range;
            if (start < depth) fade = 1f - (depth - start) / (range * (1f - p.DelRatio15));
            p.Fade = Math.Max(0f, Math.Min(1f, fade));
            if (minY != 0f && aboveMin && minY > p.Pos.Y) p.Pos.Y = y0;
        }

        /// <summary>cEsp14::move: a shaft lying on the floor (Ang.x = 90 deg) that turns around Y to face the camera and gets longer
        /// when the camera looks at it from the side: size_y = (1 - |cos|)^8 * (Mul * horizontal distance) + Base_y, limited by Vec0 / Vec1.</summary>
        private static void Update14(EffParticle p, Vector3 camPos)
        {
            Vector3 cam = camPos * 100f;
            Vector3 a = p.Pos - cam;
            Vector3 axb = Vector3.Cross(a, cUp);
            p.Ang.X = 1.5707964f;
            p.Ang.Y = (float)Math.Atan2(-axb.X, axb.Z);
            float horiz = (float)Math.Sqrt(a.Z * a.Z + a.X * a.X);
            float mag = a.Length;
            if (mag < 1e-4f) return;
            float c = Math.Abs(a.Y / mag);
            float t = 1f - c; t *= t; t *= t; t *= t;                 // (1 - c)^8
            float sy = t * (p.Mul14 * horiz) + p.Base14;
            if (p.Base14 > sy) sy = p.SizeX;
            if (p.Dist.X != 0f || p.Dist.Z != 0f)
            {
                float f = 1f;
                float xr = p.Dist.X - p.Vec1.X, xl = -p.Vec1.X - p.Dist.X;
                float zr = p.Dist.Z - p.Vec1.Z, zl = -p.Vec1.Z - p.Dist.Z;
                float sx = (float)Math.Sin(p.Ang.Y) * sy, sz = (float)Math.Cos(p.Ang.Y) * sy;
                if (xr < sx) { float q = xr / sx; if (q < 1f) f = q; }
                if (xl > sx) { float q = xl / sx; if (f > q) f = q; }
                if (zr < sz) { float q = zr / sz; if (q < f) f = q; }
                if (zl > sz) { float q = zl / sz; if (q < f) f = q; }
                if (f != 1f) { float ax = sx * f, az = sz * f; sy = (float)Math.Sqrt(az * az + ax * ax); }
            }
            p.SizeY = sy;
        }

        /// <summary>The particle at one of the enemies that have the effect.</summary>
        private static EffParticle OnEnemy(EffParticle p, EnemyEffects.Place place)
        {
            EffParticle copy = p.CloneShallow();
            bool upright = (p.Tool & 0x20) != 0;
            copy.Pos = place.ToWorld(p.Pos, p.Parts, upright);
            copy.Origin = place.ToWorld(p.Origin, p.Parts, upright);
            Vector3 zero = place.ToWorld(Vector3.Zero, p.Parts, upright);
            copy.Speed0 = place.ToWorld(p.Speed0, p.Parts, upright) - zero;
            copy.SpeedPlus0 = place.ToWorld(p.SpeedPlus0, p.Parts, upright) - zero;
            copy.SizeMul *= place.Scale.Y;
            if (copy.Hist != null) for (int i = 0; i < copy.Hist.Length; i++) copy.Hist[i] = place.ToWorld(copy.Hist[i], p.Parts, upright);
            if (copy.Trail != null) for (int i = 0; i < copy.Trail.Length; i++) copy.Trail[i] = place.ToWorld(copy.Trail[i], p.Parts, upright);
            return copy;
        }

        public static void Render(Matrix4 view, Matrix4 projection, Vector3 camPos)
        {
            if (Globals.UseOldGL || (DataBase.FileEFF == null && !Globals.ItemAuraShowInGame && EnemyEffects.Current.Count == 0)) return;
            try
            {
                EnsureGL();
                EnsureGLExtra();
                cView = view; cProj = projection; cCam = camPos;
                // camera axes (row-vector matrices: world->view is v * view)
                cRight = new Vector3(view.M11, view.M21, view.M31);
                cUp = new Vector3(view.M12, view.M22, view.M32);
                cFwd = -new Vector3(view.M13, view.M23, view.M33);
                EffRain.Cam = camPos * 100f; EffRain.Right = cRight; EffRain.Up = cUp; EffRain.Fwd = cFwd;

                EffSim.Update(Globals.EffAnimate);
                var list = EffSim.Particles;
                if (list.Count == 0 && !EffRain.Active && EffSim.Meshes.Count == 0 && EffSim.ModelObjs.Count == 0) return;

                int[] vp = new int[4];
                GL.GetInteger(GetPName.Viewport, vp);
                vpX = vp[0]; vpY = vp[1]; vpW = vp[2]; vpH = vp[3];

                var world = new List<KeyValuePair<float, EffParticle>>(list.Count);
                var screen = new List<EffParticle>();
                bool needScene = EffSim.Meshes.Count > 0;
                for (int i = 0; i < list.Count; i++)
                {
                    EffParticle p = list[i];
                    if (!p.Visible) continue;
                    // type 0x17 lives in camera space (cEsp17::move: Pos = inverse(view) * (x, y, -z)): x = right, y = up, z = forward
                    if (p.Id == 0x14) Update14(p, camPos);
                    if (p.Id == 0x15) Update15(p, camPos);
                    if (p.Id == 0x17) p.Pos = camPos * 100f + cRight * p.Local17.X + cUp * p.Local17.Y + cFwd * p.Local17.Z;
                    if (NeedsScene(p)) needScene = true;
                    if (p.Run != null && p.Run.Enemy != null)
                    {
                        if (p.Screen || p.Id == 0x14 || p.Id == 0x15 || p.Id == 0x17) continue; // these follow the camera
                        foreach (EnemyEffects.Place place in p.Run.Enemy.Places)
                        {
                            EffParticle copy = OnEnemy(p, place);
                            world.Add(new KeyValuePair<float, EffParticle>(Vector3.Dot(copy.Pos / 100f - camPos, cFwd), copy));
                        }
                        continue;
                    }
                    if (p.Screen) { screen.Add(p); continue; }
                    float d = Vector3.Dot(p.Pos / 100f - camPos, cFwd);
                    world.Add(new KeyValuePair<float, EffParticle>(d, p));
                }
                world.Sort((x, y) => y.Key.CompareTo(x.Key));

                if (needScene) EffScreen.Capture(vpX, vpY, vpW, vpH); else EffScreen.Valid = false;

                GL.Disable(EnableCap.CullFace);
                DrawMeshes(view, projection);
                DrawModelObjs(view, projection);

                GL.Enable(EnableCap.DepthTest);
                GL.DepthFunc(DepthFunction.Lequal);
                GL.DepthMask(false);
                GL.ActiveTexture(TextureUnit.Texture0);

                foreach (var kv in world) DrawParticle(kv.Value);
                if (EffRain.Active && EffRain.Num > 0 && !Globals.EffHideScreen) DrawRain(view, projection);

                if (screen.Count > 0)
                {
                    GL.Disable(EnableCap.DepthTest);
                    foreach (EffParticle p in screen) DrawParticle(p);
                    GL.Enable(EnableCap.DepthTest);
                }

                GL.BindVertexArray(0);
                GL.ActiveTexture(TextureUnit.Texture0);
                GL.DepthMask(true);
                GL.Disable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            }
            catch
            {
                try { GL.BindVertexArray(0); GL.DepthMask(true); GL.Enable(EnableCap.DepthTest); } catch { }
            }
        }
    }
    // =====================================================================================
    //  Picking in Show In Game: clicking anywhere on a visible effect selects the Effect Group
    //  (the original EFF box) that spawned it, instead of having to hit the small box itself.
    // =====================================================================================
    internal static partial class EffInGame
    {
        private const float BigParticle = 10f; // half size, view units

        /// <summary>
        /// Picking pass (TheRender.RenderToSelect): one solid box per visible particle, mesh and model, in the color of what
        /// spawned it: the Effect Group (Table 7 / Table 8), or the ITA item for an item aura. Hidden groups are not simulated.
        /// Fog and other big sprites are asked for separately (big), they must not cover the small ones or a trigger zone.
        /// </summary>
        public static void RenderPickProxies(bool big)
        {
            if (Globals.UseOldGL || !((Globals.RenderFileEFFBLOB && Globals.EffShowInGame) || Globals.ItemAuraShowInGame)) return;

            IShader shader = DataBase.ShaderBoundingBox;
            shader.Use();
            shader.SetVector3("mScale", Vector3.One);
            shader.SetMatrix4("mRotation", Matrix4.Identity);
            shader.SetAltRotation(OldRotation.Identity);
            shader.SetVector3("mPosition", Vector3.Zero);
            shader.Start();

            foreach (EffParticle p in EffSim.Particles)
            {
                if (!p.Alive || !p.Visible || p.Screen || !SetPickColor(shader, p.Run)) continue;
                float half = Math.Max(Math.Max(p.SizeX, p.SizeY) * p.SizeMul * 0.5f / 100f, 0.05f);
                if (half > BigParticle == big) BoundingBox.draw_solid(p.Pos / 100f + new Vector3(half), p.Pos / 100f - new Vector3(half));
            }

            foreach (EffMesh m in EffSim.Meshes)
            {
                if (!SetPickColor(shader, m.Run)) continue;
                float r = Math.Max(m.Size * Math.Max(m.W, m.H) * 0.5f / 100f * 1.4142f, 0.05f);
                if (r > BigParticle == big) BoundingBox.draw_solid(m.Pos / 100f + new Vector3(r, 0.05f, r), m.Pos / 100f - new Vector3(r, 0.05f, r));
            }

            if (big) return;
            foreach (EffModelObj o in EffSim.ModelObjs)
            {
                Model3D model = EffTextureLibrary.GetCoreModel(o.ModelId);
                if (model == null || !SetPickColor(shader, o.Run)) continue;
                Vector3 position, scale;
                Matrix4 rotation;
                o.GetPose(out position, out rotation, out scale);
                shader.SetMatrix4("mRotation", rotation);
                shader.SetVector3("mPosition", position);
                shader.SetVector3("mScale", scale);
                model.DrawShape();
            }
            shader.SetVector3("mScale", Vector3.One);
            shader.SetMatrix4("mRotation", Matrix4.Identity);
            shader.SetVector3("mPosition", Vector3.Zero);
        }

        private static bool SetPickColor(IShader shader, EffGroupRun run)
        {
            if (run == null || run.PickListId < 0) return false;
            shader.SetVector4("mColor", new Vector4((run.PickId & 0xFF) / 255f, (run.PickId >> 8) / 255f, run.PickListId / 255f, 1f));
            return true;
        }
    }
}
