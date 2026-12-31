using System;
using System.Diagnostics;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>Which kind of game object a model stands for. It decides the light EnableMask, the ambient and the hit test.</summary>
    internal enum LitObjectKind
    {
        /// <summary>ESL enemy: cLightInfo.init2(type 0, EnableMask 2), ambient = LIT +0xFC RGB (Ambient Enemies And Objects Color).</summary>
        Enemy,
        /// <summary>ETS object (ETM model or Xfile model): init2(type 0, EnableMask 0x10), ambient = AmbientScr.</summary>
        EtcModel,
        /// <summary>ITA item (ITM model or Xfile model): init2(type 0, EnableMask 0x20), ambient = LIT +0xFC RGB (Ambient Enemies And Objects Color).</summary>
        Item
    }

    /// <summary>
    /// In-game LIT lighting for the models that are not part of the room: ESL, ETS and ITA objects, with either model system
    /// (ETM / ITM from the room files, or Xfile models of the editor). Same rules as the game (cLightMgr::setModel2 and the
    /// lightSet* functions with obj_flag = true): light EnableMask per object kind, cylinder hit test, soft edge of the
    /// lights, at most 8 lights, ambient per kind. The per-vertex GX math runs in ObjShaderVert.vert.
    /// Flow: TheRender calls SetContext() for every object, ModelGroup calls ApplyForModel() right before the model is
    /// drawn, TheRender calls ClearContext() when the pass ends.
    /// </summary>
    internal static class LitObjectLighting
    {
        private const float GameScale = 100f;   // editor units * 100 = game units
        private const int MaxLights = LitRoomBaker.MaxLightsPerObject;

        private struct Gx
        {
            public float PX, PY, PZ;
            public float DX, DY, DZ;
            public float R, G, B;
            public float A0, A1, A2, K0, K1, K2;
        }

        private static LitCut cut;
        private static long lastPrepareTicks;

        private static bool hasContext;
        private static LitObjectKind ctxKind;
        private static Vector3 ctxPosition;
        private static Matrix4 ctxRotation = Matrix4.Identity;
        private static Vector3 ctxScale = Vector3.One;
        private static int ctxEtsId = -1;

        // uniform locations of the object shader
        private static int uniformProgram = -1;
        private static bool uniformsOk;
        private static int locEnabled, locCount, locAmbient, locPos, locDir, locCol, locAtt, locAtt2;
        private static int locFogType, locFogStart, locFogEnd, locFogColor;

        private static readonly Gx[] selected = new Gx[MaxLights];
        private static readonly float[] bufPos = new float[MaxLights * 4];
        private static readonly float[] bufDir = new float[MaxLights * 4];
        private static readonly float[] bufCol = new float[MaxLights * 4];
        private static readonly float[] bufAtt = new float[MaxLights * 4];
        private static readonly float[] bufAtt2 = new float[MaxLights * 4];

        private static bool lastWasEnabled;

        /// <summary>True while the in-game lighting should be applied to objects.</summary>
        public static bool Active
        {
            get { return Globals.LightShowInGame && !Globals.UseOldGL; }
        }

        /// <summary>Refreshes the LIT cut (at most ~60 times per second; the scene builder caches it as well).</summary>
        public static void PrepareFrame()
        {
            if (!Active)
            {
                cut = null;
                return;
            }
            long now = Stopwatch.GetTimestamp();
            if (cut != null && now >= lastPrepareTicks && now - lastPrepareTicks < Stopwatch.Frequency / 60)
            {
                return;
            }
            lastPrepareTicks = now;
            try
            {
                ulong signature;
                int groupOrderId;
                cut = LitSceneBuilder.BuildCurrentCut(out signature, out groupOrderId);
            }
            catch
            {
                cut = null;
            }
        }

        /// <summary>Describes the object that is about to be drawn. position is in editor (GL) units; etsId = -1 when not an ETS object.</summary>
        public static void SetContext(LitObjectKind kind, Vector3 position, Matrix4 rotation, Vector3 scale, int etsId)
        {
            if (!Active)
            {
                hasContext = false;
                return;
            }
            PrepareFrame();
            ctxKind = kind;
            ctxPosition = position;
            ctxRotation = rotation;
            ctxScale = scale;
            ctxEtsId = etsId;
            hasContext = true;
        }

        /// <summary>Forgets the object: the next model drawn is not lit (the shader goes back to plain colours).</summary>
        public static void ClearContext()
        {
            hasContext = false;
            if (lastWasEnabled)
            {
                SetDisabled();
            }
        }

        /// <summary>Called by ModelGroup right before a model is drawn: uploads the lights that reach it, or switches the lighting off.</summary>
        public static void ApplyForModel(Model3D model)
        {
            if (Globals.UseOldGL)
            {
                return;
            }
            if (!hasContext || cut == null || model == null || !Active)
            {
                if (lastWasEnabled)
                {
                    SetDisabled();
                }
                return;
            }
            if (!EnsureUniforms())
            {
                return;
            }

            // Shape of the object in game units. The real sizes live in each enemy / object code; the model bounds stand in.
            Vector3 up = model.UpperBoundary;
            Vector3 lo = model.LowerBoundary;
            Vector3 localCenter = (up + lo) * 0.5f;
            Vector3 half = (up - lo) * 0.5f;
            float sx = Math.Abs(ctxScale.X), sy = Math.Abs(ctxScale.Y), sz = Math.Abs(ctxScale.Z);
            float radius = Math.Max(Math.Abs(half.X) * sx, Math.Abs(half.Z) * sz) * GameScale;   // Size.x of the cylinder
            float halfLen = Math.Abs(half.Y) * sy * GameScale;                                    // Size.y of the cylinder

            Vector3 scaledCenter = new Vector3(localCenter.X * ctxScale.X, localCenter.Y * ctxScale.Y, localCenter.Z * ctxScale.Z);
            Vector3 center = (ctxPosition + Rotate(ctxRotation, scaledCenter)) * GameScale;
            Vector3 axis = Rotate(ctxRotation, new Vector3(0f, 1f, 0f));
            float axisLen = axis.Length;
            axis = axisLen > 1e-6f ? axis / axisLen : new Vector3(0f, 1f, 0f);
            Vector3 objPos = ctxPosition * GameScale;        // obj_pos = origin of the object
            float objSize = Math.Max(radius, halfLen);       // obj_size = max(Size.y, Size.x)

            byte enableMask;
            switch (ctxKind)
            {
                case LitObjectKind.Enemy: enableMask = 0x02; break;
                case LitObjectKind.Item: enableMask = 0x20; break;
                default: enableMask = 0x10; break;
            }

            LitEnv env = cut.Env;
            int slots = 0, count = 0;
            float localR = 0f, localG = 0f, localB = 0f;   // local ambient (type 7) 0..1

            for (int i = 0; i < cut.Lights.Count; i++)
            {
                LitLight l = cut.Lights[i];
                if (!l.IsActive) continue;

                bool maskOk = (enableMask & l.EnableMask) != 0;
                if (!maskOk && (enableMask & 0x41) == 0 && ctxKind == LitObjectKind.EtcModel && l.ParentType == 3 && ctxEtsId >= 0
                    && (int)(l.ParentNo & 0xFFFFu) == ctxEtsId)
                {
                    maskOk = true;   // a light parented to this very ETS object always reaches it
                }
                if (!maskOk) continue;
                if (l.Id == 4) continue;                                                    // shadow light
                if (LitRoomBaker.HonorKindMask && l.Kind < 32 && ((env.KindMask >> l.Kind) & 1u) == 0) continue;
                if (l.R == 0 && l.G == 0 && l.B == 0) continue;                             // DispCol all zero
                if (!HitCylinder(l, center, axis, radius, halfLen)) continue;

                if (slots >= MaxLights) break;                                              // the game keeps the first 8
                slots++;

                if (l.Type == 7)
                {
                    // lightSetLocalAmb with obj_flag = true: soft edge, raises the ambient
                    float dx = objPos.X - l.PX, dy = objPos.Y - l.PY, dz = objPos.Z - l.PZ;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    float v4 = objSize + l.Radius;
                    float f;
                    if (v4 - l.Edge0 > dist || l.Radius == 0f) f = 1f;
                    else if (dist >= v4) f = 0f;
                    else f = (v4 - dist) / l.Edge0;
                    float r = l.R / 255f * f, g = l.G / 255f * f, b = l.B / 255f * f;
                    if (r > localR) localR = r;
                    if (g > localG) localG = g;
                    if (b > localB) localB = b;
                    continue;
                }

                Gx gx;
                if (BuildGx(l, objPos, objSize, out gx))
                {
                    selected[count] = gx;
                    count++;
                }
            }

            // ambient: AmbientScr for ETS objects (EnableMask 0x10), LIT +0xFC RGB for enemies and items; max with local ambients
            float ar, ag, ab;
            if (ctxKind == LitObjectKind.EtcModel) { ar = env.ScrR / 255f; ag = env.ScrG / 255f; ab = env.ScrB / 255f; }
            else { ar = env.ObjAmbR / 255f; ag = env.ObjAmbG / 255f; ab = env.ObjAmbB / 255f; }
            if (localR > ar) ar = localR;
            if (localG > ag) ag = localG;
            if (localB > ab) ab = localB;

            Upload(count, ar, ag, ab, env);
        }

        // cLightMgr hit test of init2 type 0: lightHitCheckCylinder (only the two end points of the axis are tested)
        private static bool HitCylinder(LitLight l, Vector3 center, Vector3 axis, float radius, float halfLen)
        {
            if (l.Radius == 0f) return true;
            Vector3 p = new Vector3(l.PX, l.PY, l.PZ);
            Vector3 b1 = center - axis * halfLen;
            if (radius + l.Radius > (b1 - p).Length) return true;
            Vector3 b2 = center + axis * halfLen;
            return radius + l.Radius > (b2 - p).Length;
        }

        // lightSet* with obj_flag = true (soft edge for the constant, quadratic, spot, parallel and spot+quad lights)
        private static bool BuildGx(LitLight l, Vector3 objPos, float objSize, out Gx g)
        {
            g = new Gx();
            g.PX = l.PX; g.PY = l.PY; g.PZ = l.PZ;
            g.DX = 0f; g.DY = 0f; g.DZ = 1f;
            LightColor(l, out g.R, out g.G, out g.B);

            float R = l.Radius, I = l.Intensity;
            float dxo = objPos.X - l.PX, dyo = objPos.Y - l.PY, dzo = objPos.Z - l.PZ;
            float dist = (float)Math.Sqrt(dxo * dxo + dyo * dyo + dzo * dzo);   // GetDistance3(obj_pos, light)
            float v4 = objSize + R;
            float a0 = 1f, a1 = 0f, a2 = 0f, k0 = 1f, k1 = 0f, k2 = 0f;

            switch (l.Type)
            {
                case 1: // lightSetLinear (no soft edge)
                    a0 = R == 0f ? I : I * (R - dist) / R;
                    break;

                case 2: // lightSetQuadratic
                    a0 = SoftIntensity(I, l.Edge0, dist, v4, R, 0.001f);
                    k2 = R == 0f ? 0f : (I - 0.1f) / 0.1f / (R * R);
                    break;

                case 3: // lightSetSpotlight
                    {
                        g.DX = l.DirX; g.DY = l.DirY; g.DZ = l.DirZ;
                        float adj = SoftIntensity(I, l.Edge10, dist, v4, R, 0.001f);
                        GxSpot(l.CutOff, out a0, out a1, out a2);
                        GxDistAttn(5000f, adj, out k0, out k1, out k2);
                    }
                    break;

                case 4: // lightSetCustom
                    g.DX = l.DirX; g.DY = l.DirY; g.DZ = l.DirZ;
                    a0 = l.CA0; a1 = l.CA1; a2 = l.CA2;
                    k0 = l.CK0; k1 = l.CK1; k2 = l.CK2;
                    break;

                case 5: // lightSetParallel: light at obj_pos + offset (camera-space flag not emulated)
                    g.PX = objPos.X + l.OffX; g.PY = objPos.Y + l.OffY; g.PZ = objPos.Z + l.OffZ;
                    a0 = SoftIntensity(I, l.Edge10, dist, v4, R, 0.001f);
                    break;

                case 6: // lightSetSpotQuad
                    {
                        g.DX = l.DirX; g.DY = l.DirY; g.DZ = l.DirZ;
                        float adj = SoftIntensity(I, l.Edge10, dist, v4, R, 0.001f);
                        GxSpot(l.CutOff, out a0, out a1, out a2);
                        if (adj == 0f) return false;
                        k2 = R == 0f ? 0f : (I - 0.1f) / 0.1f / (R * R) / adj;
                        k0 = 1f / adj; k1 = 0f;
                    }
                    break;

                default: // 0: lightSetConstant (outside the soft edge the intensity is 0)
                    a0 = SoftIntensity(I, l.Edge0, dist, v4, R, 0f);
                    break;
            }

            g.A0 = a0; g.A1 = a1; g.A2 = a2; g.K0 = k0; g.K1 = k1; g.K2 = k2;
            return true;
        }

        private static float SoftIntensity(float I, float edge, float dist, float v4, float R, float outside)
        {
            if (v4 - edge > dist || R == 0f) return I;
            if (dist >= v4) return outside;
            return (v4 - dist) * I / edge;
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

        // OpenTK row-vector convention (v * M), the same as "vec4 * mRotation" in the shader
        private static Vector3 Rotate(Matrix4 m, Vector3 v)
        {
            return new Vector3(
                v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31,
                v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32,
                v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33);
        }

        // ------------------------------------------------------------------------------------------
        //  Uniforms
        // ------------------------------------------------------------------------------------------
        private static bool EnsureUniforms()
        {
            Shader shader = DataBase.ShaderObjs as Shader;
            if (shader == null)
            {
                return false;
            }
            DataBase.ShaderObjs.Use();
            if (uniformProgram != shader.Handle)
            {
                uniformProgram = shader.Handle;
                locEnabled = GL.GetUniformLocation(uniformProgram, "litEnabled");
                locCount = GL.GetUniformLocation(uniformProgram, "litCount");
                locAmbient = GL.GetUniformLocation(uniformProgram, "litAmbient");
                locPos = GL.GetUniformLocation(uniformProgram, "litPos");
                locDir = GL.GetUniformLocation(uniformProgram, "litDir");
                locCol = GL.GetUniformLocation(uniformProgram, "litCol");
                locAtt = GL.GetUniformLocation(uniformProgram, "litAtt");
                locAtt2 = GL.GetUniformLocation(uniformProgram, "litAtt2");
                locFogType = GL.GetUniformLocation(uniformProgram, "FogType");
                locFogStart = GL.GetUniformLocation(uniformProgram, "FogStart");
                locFogEnd = GL.GetUniformLocation(uniformProgram, "FogEnd");
                locFogColor = GL.GetUniformLocation(uniformProgram, "FogColor");
                uniformsOk = locEnabled >= 0 && locCount >= 0 && locAmbient >= 0 && locPos >= 0 && locDir >= 0
                             && locCol >= 0 && locAtt >= 0 && locAtt2 >= 0;
            }
            return uniformsOk;
        }

        private static void Upload(int count, float ar, float ag, float ab, LitEnv env)
        {
            for (int i = 0; i < MaxLights; i++)
            {
                int o = i * 4;
                if (i < count)
                {
                    Gx g = selected[i];
                    bufPos[o] = g.PX; bufPos[o + 1] = g.PY; bufPos[o + 2] = g.PZ; bufPos[o + 3] = 0f;
                    bufDir[o] = g.DX; bufDir[o + 1] = g.DY; bufDir[o + 2] = g.DZ; bufDir[o + 3] = 0f;
                    bufCol[o] = g.R; bufCol[o + 1] = g.G; bufCol[o + 2] = g.B; bufCol[o + 3] = 0f;
                    bufAtt[o] = g.A0; bufAtt[o + 1] = g.A1; bufAtt[o + 2] = g.A2; bufAtt[o + 3] = g.K0;
                    bufAtt2[o] = g.K1; bufAtt2[o + 1] = g.K2; bufAtt2[o + 2] = 0f; bufAtt2[o + 3] = 0f;
                }
                else
                {
                    bufPos[o] = 0f; bufPos[o + 1] = 0f; bufPos[o + 2] = 0f; bufPos[o + 3] = 0f;
                    bufDir[o] = 0f; bufDir[o + 1] = 0f; bufDir[o + 2] = 1f; bufDir[o + 3] = 0f;
                    bufCol[o] = 0f; bufCol[o + 1] = 0f; bufCol[o + 2] = 0f; bufCol[o + 3] = 0f;
                    bufAtt[o] = 0f; bufAtt[o + 1] = 0f; bufAtt[o + 2] = 0f; bufAtt[o + 3] = 1f;
                    bufAtt2[o] = 0f; bufAtt2[o + 1] = 0f; bufAtt2[o + 2] = 0f; bufAtt2[o + 3] = 0f;
                }
            }

            GL.Uniform1(locEnabled, 1);
            GL.Uniform1(locCount, count);
            GL.Uniform4(locAmbient, ar, ag, ab, env.TevScale);
            GL.Uniform4(locPos, MaxLights, bufPos);
            GL.Uniform4(locDir, MaxLights, bufDir);
            GL.Uniform4(locCol, MaxLights, bufCol);
            GL.Uniform4(locAtt, MaxLights, bufAtt);
            GL.Uniform4(locAtt2, MaxLights, bufAtt2);

            if (locFogType >= 0) GL.Uniform1(locFogType, (int)env.FogType);
            if (locFogStart >= 0) GL.Uniform1(locFogStart, env.FogStart);
            if (locFogEnd >= 0) GL.Uniform1(locFogEnd, env.FogEnd);
            if (locFogColor >= 0) GL.Uniform3(locFogColor, env.FogR / 255f, env.FogG / 255f, env.FogB / 255f);

            lastWasEnabled = true;
        }

        private static void SetDisabled()
        {
            lastWasEnabled = false;
            if (!EnsureUniforms())
            {
                return;
            }
            GL.Uniform1(locEnabled, 0);
            GL.Uniform1(locCount, 0);
            if (locFogType >= 0) GL.Uniform1(locFogType, 0);
        }
    }
}
