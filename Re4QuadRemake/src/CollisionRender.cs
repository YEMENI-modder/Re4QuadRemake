using System;
using System.Collections.Generic;
using System.Windows.Forms;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Shaders;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace NewAgeTheRender
{
    /// <summary>
    /// Draws SAT / EAT faces. When enabled in View > Collision Options it is shaded like Blender's "Face Orientation": the side the stored normal
    /// points to is BLUE (the side that blocks), the opposite side is RED (passes through).
    /// Orientation uses the stored normal and the camera position, so it does not depend on GL winding.
    /// Buffers are rebuilt only when File_Collision_Group.Revision (or the hidden set) changes.
    /// </summary>
    public static class CollisionRender
    {
        private const string VertSrc = @"#version 330 core
layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec4 aColor;
uniform mat4 view;
uniform mat4 projection;
out vec3 vPos;
out vec3 vNormal;
out vec4 vColor;
void main(void)
{
    vPos = aPosition;
    vNormal = aNormal;
    vColor = aColor;
    gl_Position = vec4(aPosition, 1.0) * view * projection;
}";

        private const string FragSrc = @"#version 330
uniform int mMode;       // 0 = orientation shading, 1 = per-vertex color (picking), 2 = uniform color
uniform vec4 mColor;
uniform vec3 mCamPos;
uniform int mOrient;     // 1 = blue/red face orientation, 0 = white
in vec3 vPos;
in vec3 vNormal;
in vec4 vColor;
void main()
{
    if (mMode == 1) { gl_FragColor = vColor; return; }
    if (mMode == 2) { gl_FragColor = mColor; return; }
    if (mOrient == 0) { gl_FragColor = vec4(0.92, 0.92, 0.92, 0.70); return; }
    bool front = dot(vNormal, mCamPos - vPos) > 0.0;
    gl_FragColor = front ? vec4(0.10, 0.40, 1.00, 0.70) : vec4(1.00, 0.15, 0.15, 0.70);
}";

        private class Buf
        {
            public int Vao, Vbo, Capacity, Count;
            public int Revision = -1, Hidden = -1;
        }

        /// <summary>Other files are open now, their numbers of changes say nothing about what was built.</summary>
        public static void Forget()
        {
            foreach (Buf b in faceBuf) if (b != null) b.Revision = -1;
        }

        private static Shader shader;
        private static readonly Buf[] faceBuf = new Buf[2];   // [0] SAT, [1] EAT : shaded triangles
        private static readonly Buf[] edgeBuf = new Buf[2];   // lines
        private static readonly Buf[] pickBuf = new Buf[2];   // picking triangles
        private static readonly Buf selBuf = new Buf();
        private static readonly Buf selEdgeBuf = new Buf();

        public const int PickListIdSAT = 26;
        public const int PickListIdEAT = 27;
        private const int Stride = 10 * sizeof(float);

        private static void Ensure()
        {
            if (shader != null) return;
            shader = new Shader(VertSrc, FragSrc);
            for (int i = 0; i < 2; i++) { faceBuf[i] = new Buf(); edgeBuf[i] = new Buf(); pickBuf[i] = new Buf(); }
        }

        private static void Upload(Buf b, List<float> data)
        {
            if (b.Vao == 0)
            {
                b.Vao = GL.GenVertexArray();
                b.Vbo = GL.GenBuffer();
                GL.BindVertexArray(b.Vao);
                GL.BindBuffer(BufferTarget.ArrayBuffer, b.Vbo);
                GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, Stride, 0);
                GL.EnableVertexAttribArray(0);
                GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, Stride, 3 * sizeof(float));
                GL.EnableVertexAttribArray(1);
                GL.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, Stride, 6 * sizeof(float));
                GL.EnableVertexAttribArray(2);
            }
            GL.BindVertexArray(b.Vao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, b.Vbo);
            float[] arr = data.ToArray();
            if (arr.Length > b.Capacity)
            {
                b.Capacity = arr.Length + (arr.Length >> 1) + 64;
                GL.BufferData(BufferTarget.ArrayBuffer, b.Capacity * sizeof(float), IntPtr.Zero, BufferUsageHint.DynamicDraw);
            }
            if (arr.Length > 0) GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, arr.Length * sizeof(float), arr);
            b.Count = arr.Length / 10;
        }

        private static void V(List<float> l, Vector3 p, Vector3 n, float r, float g, float b, float a)
        {
            l.Add(p.X / 100f); l.Add(p.Y / 100f); l.Add(p.Z / 100f);
            l.Add(n.X); l.Add(n.Y); l.Add(n.Z);
            l.Add(r); l.Add(g); l.Add(b); l.Add(a);
        }

        private static NewAge_Collision_NodeGroup NodeOf(bool eat) { return eat ? DataBase.NodeEAT : DataBase.NodeSAT; }
        private static File_Collision_Group FileOf(bool eat) { return eat ? DataBase.FileEAT : DataBase.FileSAT; }

        private static void Rebuild(bool eat)
        {
            int i = eat ? 1 : 0;
            File_Collision_Group f = FileOf(eat);
            List<float> tri = new List<float>(), line = new List<float>(), pick = new List<float>();
            int listId = eat ? PickListIdEAT : PickListIdSAT;
            foreach (TreeNode n in NodeOf(eat).Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(n.GetHashCode())) continue;
                ushort id = ((Object3D)n).ObjLineRef;
                if (!f.Lines.ContainsKey(id)) continue;
                Vector3 a = f.GetVertex(id, File_Collision_Group.OffA), b = f.GetVertex(id, File_Collision_Group.OffB), c = f.GetVertex(id, File_Collision_Group.OffC);
                Vector3 nr = f.GetVertex(id, File_Collision_Group.OffN);
                V(tri, a, nr, 0, 0, 0, 1); V(tri, b, nr, 0, 0, 0, 1); V(tri, c, nr, 0, 0, 0, 1);
                V(line, a, nr, 0, 0, 0, 1); V(line, b, nr, 0, 0, 0, 1);
                V(line, b, nr, 0, 0, 0, 1); V(line, c, nr, 0, 0, 0, 1);
                V(line, c, nr, 0, 0, 0, 1); V(line, a, nr, 0, 0, 0, 1);
                byte[] pc = BitConverter.GetBytes(id);
                float pr = pc[0] / 255f, pg = pc[1] / 255f, pb = listId / 255f;
                V(pick, a, nr, pr, pg, pb, 1); V(pick, b, nr, pr, pg, pb, 1); V(pick, c, nr, pr, pg, pb, 1);
            }
            Upload(faceBuf[i], tri); Upload(edgeBuf[i], line); Upload(pickBuf[i], pick);
            faceBuf[i].Revision = pickBuf[i].Revision = f.Revision;
            faceBuf[i].Hidden = pickBuf[i].Hidden = DataBase.HiddenNodes.Count;
            GL.BindVertexArray(0);
        }

        private static bool NeedRebuild(bool eat)
        {
            int i = eat ? 1 : 0;
            return faceBuf[i].Revision != FileOf(eat).Revision || faceBuf[i].Hidden != DataBase.HiddenNodes.Count;
        }

        private static void Draw(Buf b, PrimitiveType type)
        {
            if (b.Count == 0) return;
            GL.BindVertexArray(b.Vao);
            GL.DrawArrays(type, 0, b.Count);
        }

        public static void Render(Matrix4 camMtx, Matrix4 proj, Vector3 camPos)
        {
            for (int k = 0; k < 2; k++)
            {
                bool eat = k == 1;
                if (FileOf(eat) == null || !(eat ? Globals.RenderFileEAT : Globals.RenderFileSAT)) continue;
                Ensure();
                if (NeedRebuild(eat)) Rebuild(eat);

                shader.Use();
                shader.SetMatrix4("view", camMtx);
                shader.SetMatrix4("projection", proj);
                shader.SetVector3("mCamPos", camPos);

                GL.Disable(EnableCap.CullFace);
                GL.Enable(EnableCap.DepthTest);
                GL.Enable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);

                shader.SetInt("mOrient", Globals.CollisionShowOrientation ? 1 : 0);
                shader.SetInt("mMode", 0);
                Draw(faceBuf[k ], PrimitiveType.Triangles);

                shader.SetInt("mMode", 2);
                shader.SetVector4("mColor", eat ? new Vector4(0.9f, 0.9f, 0.9f, 1f) : new Vector4(0.05f, 0.05f, 0.1f, 1f));
                Draw(edgeBuf[k], PrimitiveType.Lines);

                // selected faces: bright overlay + thick outline
                List<float> sel = new List<float>(), selLines = new List<float>();
                foreach (TreeNode n in DataBase.SelectedNodes.Values)
                {
                    Object3D o = n as Object3D;
                    if (o == null || o.Group != (eat ? GroupType.EAT : GroupType.SAT)) continue;
                    File_Collision_Group f = FileOf(eat);
                    if (!f.Lines.ContainsKey(o.ObjLineRef)) continue;
                    Vector3 a = f.GetVertex(o.ObjLineRef, File_Collision_Group.OffA), b = f.GetVertex(o.ObjLineRef, File_Collision_Group.OffB), c = f.GetVertex(o.ObjLineRef, File_Collision_Group.OffC);
                    Vector3 nr = f.GetVertex(o.ObjLineRef, File_Collision_Group.OffN);
                    V(sel, a, nr, 0, 0, 0, 1); V(sel, b, nr, 0, 0, 0, 1); V(sel, c, nr, 0, 0, 0, 1);
                    V(selLines, a, nr, 0, 0, 0, 1); V(selLines, b, nr, 0, 0, 0, 1);
                    V(selLines, b, nr, 0, 0, 0, 1); V(selLines, c, nr, 0, 0, 0, 1);
                    V(selLines, c, nr, 0, 0, 0, 1); V(selLines, a, nr, 0, 0, 0, 1);
                }
                if (sel.Count > 0)
                {
                    Upload(selBuf, sel); Upload(selEdgeBuf, selLines);
                    GL.Disable(EnableCap.DepthTest);
                    shader.SetInt("mMode", 2);
                    shader.SetVector4("mColor", new Vector4(1f, 1f, 0f, 0.35f));
                    Draw(selBuf, PrimitiveType.Triangles);
                    shader.SetVector4("mColor", Globals.GL_ColorSelected);
                    GL.LineWidth(2f);
                    Draw(selEdgeBuf, PrimitiveType.Lines);
                    GL.LineWidth(1f);
                    GL.Enable(EnableCap.DepthTest);
                }
                GL.BindVertexArray(0);
                GL.Disable(EnableCap.Blend);
            }
            DataBase.ShaderBoundingBox.Use();
        }

        public static void RenderToSelect(Matrix4 camMtx, Matrix4 proj)
        {
            for (int k = 0; k < 2; k++)
            {
                bool eat = k == 1;
                if (FileOf(eat) == null || !(eat ? Globals.RenderFileEAT : Globals.RenderFileSAT)) continue;
                Ensure();
                if (NeedRebuild(eat)) Rebuild(eat);
                shader.Use();
                shader.SetMatrix4("view", camMtx);
                shader.SetMatrix4("projection", proj);
                shader.SetInt("mMode", 1);
                GL.Disable(EnableCap.CullFace);
                GL.Disable(EnableCap.Blend);
                GL.Enable(EnableCap.DepthTest);
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
                Draw(pickBuf[k], PrimitiveType.Triangles);
                GL.BindVertexArray(0);
            }
            DataBase.ShaderBoundingBox.Use();
        }
    }
}
