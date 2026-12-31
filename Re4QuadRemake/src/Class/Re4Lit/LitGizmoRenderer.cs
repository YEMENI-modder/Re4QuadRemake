using System;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>
    /// "Show In game" look of the LIT entries in the 3D view. The light itself is shown by how it colours the room, so the
    /// marker only has to say where the light is and where it points:
    ///   type 6 (spot)        -> Blender-style cone: apex on the light, axis line to the range, circle = aperture
        ///   type 5 (sky light)   -> panel with parallel arrows (direction the light travels)
    ///   types 0, 1, 2, 3, 4, 7 -> just a point, no glow
    /// Only lights of the group that is lit are drawn (see LitSceneBuilder.IsInActiveGroup); the caller skips the square marker
    /// and the range ring. ShaderBoundingBox already holds mPosition/mRotation/mScale; offsets are relative to the light, editor units.
    /// </summary>
    internal static class LitGizmoRenderer
    {
        private const float DefaultReach = 30f;   // Range = 0 reaches everything: shown as 3000 game units
        private const int Segments = 20;
        private const float PickLineWidth = 9f;
        private static Vector4? pickColor;

        /// <summary>Returns true when the entry was drawn (the caller then skips the square marker and the range ring).</summary>
        /// <param name="pick">picking pass: everything solid in this color, with lines thick enough to hit</param>
        public static bool Draw(ushort id, bool selected, Vector4? pick = null)
        {
            pickColor = pick;
            var lit = DataBase.FileLIT;
            if (lit == null || lit.GetRe4Version != Re4Version.UHD) return false;
            if (!LitSceneBuilder.IsInActiveGroup(id)) return true;   // not part of the lit group: nothing to show (and no square either)
            byte[] raw;
            if (!lit.LightEntrys.Lines.TryGetValue(id, out raw) || raw == null || raw.Length < LitLight.Size) return false;

            LitLight l = LitSceneBuilder.ParseResolved(raw);   // direction too: an SMD parent rotates the light
            float radius = l.Radius / 100f;
            float reach = radius > 0f ? radius : DefaultReach;

            float r = l.R / 255f, g = l.G / 255f, b = l.B / 255f;
            float m = Math.Max(r, Math.Max(g, b));
            if (m < 0.01f) { r = g = b = 1f; m = 1f; }
            float k = 0.9f / m;
            Vector3 col = new Vector3(Math.Min(1f, r * k + 0.1f), Math.Min(1f, g * k + 0.1f), Math.Min(1f, b * k + 0.1f));
            float strength = (l.BeFlag & 3) == 3 ? 1f : 0.3f;   // disabled lights are drawn faint

            GL.Disable(EnableCap.CullFace);
            GL.Disable(EnableCap.Texture2D);
            GL.Disable(EnableCap.AlphaTest);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.DepthMask(false);
            if (pick.HasValue)
            {
                GL.Disable(EnableCap.Blend);
                GL.DepthMask(true);
                GL.LineWidth(PickLineWidth);
            }
            DataBase.ShaderBoundingBox.Start();

            if (l.Type == 6) DrawSpot(l, reach, col, strength);
            else if (l.Type == 5) DrawSky(l, col, strength);
            else DrawPoint(col, strength);

            if (selected) DrawSelection(reach);
            GL.LineWidth(1f);
            pickColor = null;

            GL.DepthMask(true);
            GL.Disable(EnableCap.Blend);
            GL.Enable(EnableCap.Texture2D);
            return true;
        }

        private static void SetColor(Vector3 c, float a)
        {
            DataBase.ShaderBoundingBox.SetVector4("mColor", pickColor ?? new Vector4(c.X, c.Y, c.Z, Math.Max(0f, Math.Min(1f, a))));
        }

        // ---------------------------------------------------------------- point only (types 0, 1, 2, 3, 4, 7)
        private static void DrawPoint(Vector3 col, float strength)
        {
            SetColor(col, 0.95f * strength);
            const float s = 0.35f;
            GL.Begin(PrimitiveType.Quads);   // small octahedron-like cross made of two quads, visible from any side
            GL.Vertex3(-s, 0f, 0f); GL.Vertex3(0f, -s, 0f); GL.Vertex3(s, 0f, 0f); GL.Vertex3(0f, s, 0f);
            GL.Vertex3(0f, 0f, -s); GL.Vertex3(0f, -s, 0f); GL.Vertex3(0f, 0f, s); GL.Vertex3(0f, s, 0f);
            GL.End();
        }

        // ---------------------------------------------------------------- spot light (type 6), like the Blender add-on
        private static void DrawSpot(LitLight l, float reach, Vector3 col, float strength)
        {
            Vector3 axis = new Vector3(l.DirX, l.DirY, l.DirZ);
            if (axis.LengthSquared < 1e-8f) axis = Vector3.UnitZ;
            axis.Normalize();

            bool validCone = l.CutOff > 0f && l.CutOff <= 90f;   // GXInitLightSpot ignores other values: no angular cut
            if (!validCone) { DrawPoint(col, strength); DrawArrow(Vector3.Zero, axis, Math.Min(reach, 8f), col, strength); return; }

            Vector3 u, v;
            Basis(axis, out u, out v);
            float ang = MathHelper.DegreesToRadians(l.CutOff);
            float baseRadius = reach * (float)Math.Sin(ang);
            float baseDist = reach * (float)Math.Cos(ang);
            Vector3 tip = axis * baseDist;

            SetColor(col, 0.9f * strength);
            GL.Begin(PrimitiveType.Lines);
            for (int i = 0; i < 4; i++)                       // 4 edges from the light to the circle
            {
                double a = i * Math.PI / 2;
                Vector3 p = tip + (u * (float)Math.Cos(a) + v * (float)Math.Sin(a)) * baseRadius;
                GL.Vertex3(0f, 0f, 0f); GL.Vertex3(p.X, p.Y, p.Z);
            }
            GL.Vertex3(0f, 0f, 0f); GL.Vertex3(tip.X, tip.Y, tip.Z);   // axis: where the spot points
            GL.End();
            GL.Begin(PrimitiveType.LineLoop);                  // the opening
            for (int i = 0; i < Segments; i++)
            {
                double a = i * Math.PI * 2 / Segments;
                Vector3 p = tip + (u * (float)Math.Cos(a) + v * (float)Math.Sin(a)) * baseRadius;
                GL.Vertex3(p.X, p.Y, p.Z);
            }
            GL.End();
            DrawPoint(col, strength);
        }

        // ---------------------------------------------------------------- sky / parallel light (type 5)
        private static void DrawSky(LitLight l, Vector3 col, float strength)
        {
            Vector3 travel = -new Vector3(l.OffX, l.OffY, l.OffZ);   // the light sits at object + offset and shines towards the object
            if (travel.LengthSquared < 1e-8f) travel = -Vector3.UnitY;
            travel.Normalize();
            Vector3 u, v;
            Basis(travel, out u, out v);
            const float half = 4f;

            Vector3 c1 = (-u - v) * half, c2 = (u - v) * half, c3 = (u + v) * half, c4 = (-u + v) * half;
            SetColor(col, 0.15f * strength);
            GL.Begin(PrimitiveType.Quads);
            GL.Vertex3(c1.X, c1.Y, c1.Z); GL.Vertex3(c2.X, c2.Y, c2.Z); GL.Vertex3(c3.X, c3.Y, c3.Z); GL.Vertex3(c4.X, c4.Y, c4.Z);
            GL.End();
            SetColor(col, 0.7f * strength);
            GL.Begin(PrimitiveType.LineLoop);
            GL.Vertex3(c1.X, c1.Y, c1.Z); GL.Vertex3(c2.X, c2.Y, c2.Z); GL.Vertex3(c3.X, c3.Y, c3.Z); GL.Vertex3(c4.X, c4.Y, c4.Z);
            GL.End();
            DrawArrow(Vector3.Zero, travel, 8f, col, strength);
            DrawArrow(u * (half * 0.6f), travel, 8f, col, strength);
            DrawArrow(-u * (half * 0.6f), travel, 8f, col, strength);
            DrawArrow(v * (half * 0.6f), travel, 8f, col, strength);
            DrawArrow(-v * (half * 0.6f), travel, 8f, col, strength);
        }

        // ---------------------------------------------------------------- selection highlight
        private static void DrawSelection(float reach)
        {
            DataBase.ShaderBoundingBox.SetVector4("mColor", Globals.GL_ColorSelected);
            float s = 0.6f;
            GL.Begin(PrimitiveType.LineLoop);
            GL.Vertex3(s, 0f, 0f); GL.Vertex3(0f, s, 0f); GL.Vertex3(-s, 0f, 0f); GL.Vertex3(0f, -s, 0f);
            GL.End();
            GL.Begin(PrimitiveType.LineLoop);
            GL.Vertex3(0f, 0f, s); GL.Vertex3(0f, s, 0f); GL.Vertex3(0f, 0f, -s); GL.Vertex3(0f, -s, 0f);
            GL.End();
        }

        // ---------------------------------------------------------------- primitives (relative to mPosition)
        private static void Basis(Vector3 axis, out Vector3 u, out Vector3 v)
        {
            Vector3 helper = Math.Abs(axis.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
            u = Vector3.Normalize(Vector3.Cross(axis, helper));
            v = Vector3.Cross(axis, u);
        }

        private static void DrawArrow(Vector3 from, Vector3 dir, float length, Vector3 col, float strength)
        {
            dir.Normalize();
            Vector3 to = from + dir * length;
            Vector3 u, v;
            Basis(dir, out u, out v);
            float head = Math.Min(length * 0.2f, 1f);
            SetColor(col, 0.9f * strength);
            GL.Begin(PrimitiveType.Lines);
            GL.Vertex3(from.X, from.Y, from.Z); GL.Vertex3(to.X, to.Y, to.Z);
            Vector3 h1 = to - dir * head + u * (head * 0.5f), h2 = to - dir * head - u * (head * 0.5f);
            GL.Vertex3(to.X, to.Y, to.Z); GL.Vertex3(h1.X, h1.Y, h1.Z);
            GL.Vertex3(to.X, to.Y, to.Z); GL.Vertex3(h2.X, h2.Y, h2.Z);
            GL.End();
        }
    }
}
