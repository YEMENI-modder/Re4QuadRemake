using System;
using System.Collections.Generic;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace NewAgeTheRender
{
    /// <summary>
    /// dynamic world-space geometry renderer used by the CAM file views.
    /// draws raw triangle/line vertex soups (arbitrary trigger polygons,
    /// camera keyframe pyramids) with a minimal position-only shader.
    /// </summary>
    public static class CamZoneRender
    {
        private const string VertSrc = @"#version 330 core
layout(location = 0) in vec3 aPosition;
uniform mat4 view;
uniform mat4 projection;
void main(void)
{
    vec4 newPos = vec4(aPosition, 1.0);
    gl_Position = newPos * view * projection;
}";

        private const string FragSrc = @"#version 330
uniform vec4 mColor;
void main()
{
    gl_FragColor = mColor;
}";

        private static IShader shader = null;
        private static int vaoHandle = 0;
        private static int vboHandle = 0;
        private static int vboCapacityFloats = 0;

        private static void EnsureCreated()
        {
            if (shader != null)
            {
                return;
            }
            shader = new Shader(VertSrc, FragSrc);

            vaoHandle = GL.GenVertexArray();
            vboHandle = GL.GenBuffer();

            GL.BindVertexArray(vaoHandle);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vboHandle);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 12, 0);
            GL.EnableVertexAttribArray(0);
            GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }

        /// <summary>must be called once per frame while the context is current</summary>
        public static void SetupView(Matrix4 camMtx, Matrix4 projMatrix)
        {
            EnsureCreated();
            shader.Use();
            shader.SetMatrix4("view", camMtx);
            shader.SetMatrix4("projection", projMatrix);
        }

        // lists that are filled again every frame are copied here instead of a new array each time
        private static float[] scratch = new float[4096];

        private static int ToScratch(List<float> data)
        {
            if (data.Count > scratch.Length) scratch = new float[data.Count + data.Count / 2];
            data.CopyTo(scratch);
            return data.Count;
        }

        public static void DrawTrianglesOpaque(List<float> triangles, Vector4 color) { int count = ToScratch(triangles); DrawTrianglesOpaque(scratch, count, color); }
        public static void DrawTrianglesTransparent(List<float> triangles, Vector4 color) { int count = ToScratch(triangles); DrawTrianglesTransparent(scratch, count, color); }
        public static void DrawLines(List<float> lineVerts, Vector4 color) { int count = ToScratch(lineVerts); DrawLines(scratch, count, color); }

        private static void Upload(float[] data) { Upload(data, data.Length); }

        private static void Upload(float[] data, int count)
        {
            GL.BindVertexArray(vaoHandle);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vboHandle);
            if (count > vboCapacityFloats)
            {
                vboCapacityFloats = count + (count >> 1) + 256;
                GL.BufferData(BufferTarget.ArrayBuffer, vboCapacityFloats * sizeof(float), IntPtr.Zero, BufferUsageHint.StreamDraw);
            }
            GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, count * sizeof(float), data);
        }

        /// <summary>opaque single-pass triangle soup (select-mode picking fills)</summary>
        public static void DrawTrianglesOpaque(float[] triangles, Vector4 color) { if (triangles != null) DrawTrianglesOpaque(triangles, triangles.Length, color); }

        private static void DrawTrianglesOpaque(float[] triangles, int count, Vector4 color)
        {
            if (count < 9)
            {
                return;
            }
            Upload(triangles, count);
            shader.Use();
            shader.SetVector4("mColor", color);
            GL.Disable(EnableCap.CullFace);
            GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
            GL.DrawArrays(PrimitiveType.Triangles, 0, count / 3);
            GL.BindVertexArray(0);
        }

        /// <summary>
        /// blended triangle soup for see-through trigger volumes;
        /// caller supplies the alpha inside <paramref name="color"/>
        /// </summary>
        public static void DrawTrianglesTransparent(float[] triangles, Vector4 color) { if (triangles != null) DrawTrianglesTransparent(triangles, triangles.Length, color); }

        private static void DrawTrianglesTransparent(float[] triangles, int count, Vector4 color)
        {
            if (count < 9)
            {
                return;
            }
            Upload(triangles, count);
            shader.Use();
            shader.SetVector4("mColor", color);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.DepthMask(false);
            GL.Disable(EnableCap.CullFace);
            GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
            GL.DrawArrays(PrimitiveType.Triangles, 0, count / 3);
            GL.DepthMask(true);
            GL.Disable(EnableCap.Blend);
            GL.BindVertexArray(0);
        }

        /// <summary>line soup (prism outlines, aim lines)</summary>
        public static void DrawLines(float[] lineVerts, Vector4 color) { if (lineVerts != null) DrawLines(lineVerts, lineVerts.Length, color); }

        private static void DrawLines(float[] lineVerts, int count, Vector4 color)
        {
            if (count < 6)
            {
                return;
            }
            Upload(lineVerts, count);
            shader.Use();
            shader.SetVector4("mColor", color);
            GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
            GL.DrawArrays(PrimitiveType.Lines, 0, count / 3);
            GL.BindVertexArray(0);
        }

        /// <summary>opaque pyramid-style mesh fill plus edge lines</summary>
        public static void DrawMeshWithEdges(float[] triangles, float[] edges, Vector4 color, Vector4 edgeColor)
        {
            if (triangles != null && triangles.Length >= 9)
            {
                Upload(triangles);
                shader.Use();
                shader.SetVector4("mColor", color);
                GL.Disable(EnableCap.CullFace);
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
                GL.DrawArrays(PrimitiveType.Triangles, 0, triangles.Length / 3);
            }
            if (edges != null && edges.Length >= 6)
            {
                Upload(edges);
                shader.Use();
                shader.SetVector4("mColor", edgeColor);
                GL.DrawArrays(PrimitiveType.Lines, 0, edges.Length / 3);
            }
            GL.BindVertexArray(0);
        }
    }
}
