using System;
using System.Diagnostics;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>
    /// View > Light Options > Show Blur, Focus And Contrast: the screen filters of the light group that lights the room, drawn over
    /// the finished picture like bio4.exe 1.0.6 does.
    ///   Focus    (Filter01Trans / Filter01Render): a copy of the picture with less detail is drawn 1 to 4 times at half strength, at the
    ///            depth of the Focus Distance (+100 of 65536 each time); the depth test keeps it off what is in focus.
    ///            Mode 0 = in front of that depth, 1 = behind it.
    ///   Blur     (Filter00Render): the picture before this one is drawn over it. Type 1 makes it a little bigger, type 2 adds it.
    ///   Contrast (Filter00RenderContrast): the picture minus the bias, times 1 / 2 / 4 (level), is added with the strength of the power.
    /// The game copies the picture with 448 lines, whatever the size of the window, which is what makes the copy soft.
    /// </summary>
    internal static class LitScreenFilter
    {
        private const float GameLines = 448f;
        private const double GameNear = 100.0, GameFar = 1000000.0; // ZNEAR and ZFAR of the game

        private const string Vert =
            "#version 330 core\n" +
            "uniform float uDepth; out vec2 vUv;\n" +
            "void main(){\n" +
            "  vUv = vec2((gl_VertexID & 1) * 2, (gl_VertexID & 2));\n" +
            "  gl_Position = vec4(vUv * 2.0 - 1.0, uDepth, 1.0);\n" +
            "}\n";

        // the four nearest points of the small copy, mixed: the same picture as a real small copy, without a second frame buffer
        private const string Frag =
            "#version 330 core\n" +
            "in vec2 vUv; out vec4 FragColor;\n" +
            "uniform sampler2D uScene; uniform vec3 uGrid; uniform vec3 uColor; uniform vec3 uZoom;\n" +
            "void main(){\n" +
            "  vec2 g = mix(vec2(uZoom.x), vec2(1.0 - uZoom.x), vUv) * uGrid.xy - 0.5;\n" +
            "  vec2 f = fract(g); vec2 a = (floor(g) + 0.5) / uGrid.xy; vec2 b = (floor(g) + 1.5) / uGrid.xy;\n" +
            "  vec3 c = mix(mix(texture(uScene, a).rgb, texture(uScene, vec2(b.x, a.y)).rgb, f.x),\n" +
            "               mix(texture(uScene, vec2(a.x, b.y)).rgb, texture(uScene, b).rgb, f.x), f.y);\n" +
            "  FragColor = vec4(clamp((c - uColor.x) * uColor.y, 0.0, 1.0), uColor.z);\n" +
            "}\n";

        private sealed class Copy
        {
            private int texture, width, height;

            /// <summary>Takes the picture that is in the frame buffer now.</summary>
            public void Take(int[] vp)
            {
                if (texture == 0) texture = GL.GenTexture();
                GL.ActiveTexture(TextureUnit.Texture0);
                GL.BindTexture(TextureTarget.Texture2D, texture);
                if (width != vp[2] || height != vp[3])
                {
                    width = vp[2];
                    height = vp[3];
                    GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, width, height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, IntPtr.Zero);
                    GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
                    GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
                    GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
                    GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
                }
                GL.CopyTexSubImage2D(TextureTarget.Texture2D, 0, 0, 0, vp[0], vp[1], width, height);
            }

            public void Bind()
            {
                GL.ActiveTexture(TextureUnit.Texture0);
                GL.BindTexture(TextureTarget.Texture2D, texture);
            }

            public bool Fits(int[] vp) { return texture != 0 && width == vp[2] && height == vp[3]; }
        }

        private static readonly Copy now = new Copy(), before = new Copy();
        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static double lastBlur = -10;   // when the picture before this one was taken
        private static Shader shader;
        private static int vao;
        private static bool failed;             // the driver cannot run it: do not try again on every frame

        public static void Render(Matrix4 projection)
        {
            if (!Globals.LitScreenFilter || !Globals.LightShowInGame || Globals.UseOldGL || failed || !Globals.RenderRoom || DataBase.SelectedRoom == null) return;
            ulong signature;
            int group;
            LitCut cut = LitSceneBuilder.BuildCurrentCut(out signature, out group);
            if (cut == null) return;
            LitEnv env = cut.Env;
            int passes = FocusPasses(env.FocusLevel);
            bool focus = passes > 0 && env.FocusMode <= 1;
            bool contrast = env.ContrastLevel > 0;
            if (!focus && env.BlurRate == 0 && !contrast) return;

            try
            {
                Setup();
                int[] vp = new int[4];
                GL.GetInteger(GetPName.Viewport, vp);
                if (vp[2] < 8 || vp[3] < 8) return;

                GL.Disable(EnableCap.CullFace);
                GL.Enable(EnableCap.Blend);
                GL.DepthMask(false);
                shader.Use();
                shader.SetInt("uScene", 0);
                float lines = Math.Min(GameLines, vp[3] / 2f);
                shader.SetVector3("uGrid", new Vector3(lines * vp[2] / vp[3], lines, 0f));

                if (focus)
                {
                    now.Take(vp);
                    GL.Enable(EnableCap.DepthTest);
                    GL.DepthFunc(env.FocusMode == 0 ? DepthFunction.Gequal : DepthFunction.Lequal);
                    GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                    for (int i = 1; i <= passes; i++) Draw(DepthOnScreen(env.FocusDepth + 100.0 * i, projection), 0f, 1f, 128f / 255f, 0f);
                }

                GL.Disable(EnableCap.DepthTest);
                if (env.BlurRate > 0) DrawBlur(env, vp);
                if (contrast)
                {
                    now.Take(vp);
                    GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.One);
                    float scale = env.ContrastLevel == 2 ? 2f : env.ContrastLevel == 3 ? 4f : 1f;
                    Draw(0f, env.ContrastBias / 255f, scale, env.ContrastPower / 255f, 0f);
                }
            }
            catch (Exception ex)
            {
                failed = true;
                DevLog.Append(DevLog.Lit, "screen filters: " + ex.Message);
            }
            finally
            {
                GL.BindVertexArray(0);
                GL.DepthMask(true);
                GL.DepthFunc(DepthFunction.Lequal);
                GL.Enable(EnableCap.DepthTest);
                GL.Disable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                GL.ActiveTexture(TextureUnit.Texture0);
            }
        }

        private static void DrawBlur(LitEnv env, int[] vp)
        {
            double time = clock.Elapsed.TotalSeconds, passed = time - lastBlur;
            if (passed < 0.5 && before.Fits(vp))
            {
                before.Bind();
                float rate = env.BlurRate / 255f;
                if (env.BlurType == 2)
                {
                    GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.One);
                    Draw(0f, env.BlurPower / 255f, 1f, rate, 0f);
                }
                else
                {
                    // the trail must be as long as in the game (30 pictures in a second) also when the editor draws more of them
                    float ticks = (float)Math.Max(0.05, Math.Min(1.0, passed * 30.0));
                    GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                    Draw(0f, 0f, 1f, (float)Math.Pow(rate, ticks), env.BlurType == 1 ? (sbyte)env.BlurPower * ticks / 1024f : 0f);
                }
            }
            before.Take(vp);
            lastBlur = time;
        }

        private static void Draw(float depth, float bias, float scale, float alpha, float zoom)
        {
            shader.SetFloat("uDepth", depth);
            shader.SetVector3("uColor", new Vector3(bias, scale, alpha));
            shader.SetVector3("uZoom", new Vector3(zoom, 0f, 0f));
            GL.BindVertexArray(vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
        }

        private static void Setup()
        {
            if (shader != null) return;
            shader = new Shader(Vert, Frag);
            vao = GL.GenVertexArray();
        }

        /// <summary>Filter01Render: how many times the copy is drawn.</summary>
        internal static int FocusPasses(byte level)
        {
            return level == 0 ? 0 : level <= 3 ? 1 : level == 4 ? 2 : level == 5 ? 3 : 4;
        }

        /// <summary>Distance from the camera, in game units, of a depth of the game (0..65536).</summary>
        internal static double DistanceOf(double depth)
        {
            double left = 1.0 - Math.Min(depth, 65536.0) / 65536.0;
            return GameNear * GameFar / (left * (GameFar - GameNear) + GameNear);
        }

        /// <summary>The same place as a depth of the editor (-1..1): its camera has other near and far planes.</summary>
        internal static float DepthOnScreen(double depth, Matrix4 projection)
        {
            float z = (float)(-DistanceOf(depth) / 100.0);
            float w = z * projection.M34 + projection.M44;
            return Math.Max(-1f, Math.Min(1f, (z * projection.M33 + projection.M43) / w));
        }
    }
}
