using System;
using System.Collections.Generic;
using NewAgeTheRender;
using OpenTK;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The CAM cameras in the 3D view, with the shape of RE4QuadUltimateEditor (MIT, JADERLINK; GetCompleteCameraRepresentation):
    /// a pyramid that opens with the FOV, a triangle on its upper side (which also shows the roll), a box where the camera is,
    /// a smaller box where it looks, and a line between both.
    /// Everything with the same color is collected and drawn at once, a file can hold hundreds of keyframes.
    /// </summary>
    public static class CamModel
    {
        /// <summary>The game's own field of view when a keyframe has none (degrees).</summary>
        public const float DefaultFovDeg = 55f;

        private const float Length = 7f;             // render units
        private const float Aspect = 16f / 9f;
        private const float LineHalf = 0.03f;
        private const float PositionBox = 0.4f, PositionPoint = 0.24f, TargetBox = 0.28f, TargetPoint = 0.168f; // half sizes

        private static readonly Vector4 PyramidColor = Color(255, 160, 122), TopColor = Color(154, 205, 50), PositionColor = Color(255, 99, 71),
            TargetColor = Color(222, 184, 135), LineColor = Color(255, 250, 250), PointColor = Color(50, 205, 50), PointEdge = Color(0, 255, 0);

        private static Vector4 Color(int r, int g, int b) { return new Vector4(r / 255f, g / 255f, b / 255f, 1f); }

        /// <summary>Points of one camera; public so the picking pass and the picture use the same shape.</summary>
        public struct Shape
        {
            public Vector3 Position, Target, Right, Up, Forward;
            public Vector3 TopLeft, TopRight, BottomLeft, BottomRight;
            public Vector3 TriangleLeft, TriangleRight, TriangleTip;
            public bool HasLine;
            public bool HasTarget;
        }

        public static Shape Build(Vector3 position, Vector3 target, float fovDeg, float rollDeg, bool hasTarget)
        {
            if (float.IsNaN(fovDeg) || fovDeg == 0f) fovDeg = DefaultFovDeg;
            fovDeg = Math.Max(20f, Math.Min(120f, Math.Abs(fovDeg)));
            if (float.IsNaN(rollDeg) || float.IsInfinity(rollDeg)) rollDeg = 0f;

            var s = new Shape { Position = position, Target = target, HasTarget = hasTarget };
            Vector3 aim = target - position;
            s.HasLine = hasTarget && aim.LengthSquared >= 0.0001f;
            s.Forward = s.HasLine ? aim.Normalized() : -Vector3.UnitZ;
            Vector3 world = Math.Abs(s.Forward.Y) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;
            s.Right = Vector3.Cross(s.Forward, world).Normalized();
            s.Up = Vector3.Cross(s.Right, s.Forward).Normalized();
            if (Math.Abs(rollDeg) > 0.001f)
            {
                s.Up = Vector3.Transform(s.Up, Quaternion.FromAxisAngle(s.Forward, -MathHelper.DegreesToRadians(rollDeg)));
                s.Right = Vector3.Cross(s.Forward, s.Up).Normalized();
            }

            float halfHeight = Length * MathHelper.DegreesToRadians(fovDeg) / 2f, halfWidth = halfHeight * Aspect;
            Vector3 center = position + s.Forward * (Length * MathHelper.DegreesToRadians(fovDeg + 3f));
            s.TopLeft = center + s.Up * halfHeight - s.Right * halfWidth;
            s.TopRight = center + s.Up * halfHeight + s.Right * halfWidth;
            s.BottomLeft = center - s.Up * halfHeight - s.Right * halfWidth;
            s.BottomRight = center - s.Up * halfHeight + s.Right * halfWidth;

            Vector3 top = (s.TopLeft + s.TopRight) * 0.5f + s.Up * 0.05f;
            float indicator = halfWidth * 0.5f;
            s.TriangleLeft = top - s.Right * indicator;
            s.TriangleRight = top + s.Right * indicator;
            s.TriangleTip = top + s.Up * (indicator * 0.5f);
            return s;
        }

        // ---------------------------------------------------------------- collecting

        private sealed class Batch { public readonly List<float> Lines = new List<float>(), Faces = new List<float>(), Glass = new List<float>(); }
        private static readonly Dictionary<Vector4, Batch> batches = new Dictionary<Vector4, Batch>();

        private static Batch Of(Vector4 color)
        {
            Batch b;
            if (!batches.TryGetValue(color, out b)) batches[color] = b = new Batch();
            return b;
        }

        public static void Begin() { foreach (Batch b in batches.Values) { b.Lines.Clear(); b.Faces.Clear(); b.Glass.Clear(); } }

        /// <param name="part">the boxes that are chosen, drawn in the selected color; None = the whole camera</param>
        public static void Add(Shape s, bool selected, SubSelection.CamPart part, Vector4 selectedColor)
        {
            bool whole = selected && part == SubSelection.CamPart.None;
            Batch pyramid = Of(whole ? selectedColor : PyramidColor);
            Pyramid(pyramid.Glass, s);
            Vector3[] corners = { s.TopLeft, s.BottomLeft, s.BottomRight, s.TopRight };
            for (int i = 0; i < 4; i++)
            {
                Segment(pyramid.Lines, s.Position, corners[i]);
                Segment(pyramid.Lines, corners[i], corners[(i + 1) % 4]);
            }

            Batch top = Of(whole ? selectedColor : TopColor);
            Face(top.Glass, s.TriangleLeft, s.TriangleRight, s.TriangleTip);
            Segment(top.Lines, s.TriangleLeft, s.TriangleRight);
            Segment(top.Lines, s.TriangleRight, s.TriangleTip);
            Segment(top.Lines, s.TriangleTip, s.TriangleLeft);

            BoxLines(Of(whole || selected && (part & SubSelection.CamPart.Position) != 0 ? selectedColor : PositionColor).Lines, s, s.Position, PositionBox);
            BoxFaces(Of(PointColor).Faces, s, s.Position, PositionPoint);
            BoxLines(Of(PointEdge).Lines, s, s.Position, PositionPoint);
            if (!s.HasTarget) return;

            BoxLines(Of(whole || selected && (part & SubSelection.CamPart.Target) != 0 ? selectedColor : TargetColor).Lines, s, s.Target, TargetBox);
            BoxFaces(Of(PointColor).Faces, s, s.Target, TargetPoint);
            BoxLines(Of(PointEdge).Lines, s, s.Target, TargetPoint);
            if (s.HasLine) Beam(Of(LineColor).Faces, s);
        }

        /// <summary>CamZoneRender.SetupView must have been called for this frame.</summary>
        public static void Flush()
        {
            foreach (var pair in batches)
            {
                CamZoneRender.DrawTrianglesOpaque(pair.Value.Faces, pair.Key);
                CamZoneRender.DrawLines(pair.Value.Lines, pair.Key);
            }
            foreach (var pair in batches)
            {
                Vector4 glass = pair.Key;
                glass.W = 0.2f;
                CamZoneRender.DrawTrianglesTransparent(pair.Value.Glass, glass);
            }
        }

        // ---------------------------------------------------------------- picking

        public static float[] BodyTriangles(Shape s)
        {
            var list = new List<float>();
            Pyramid(list, s);
            Face(list, s.TriangleLeft, s.TriangleRight, s.TriangleTip);
            return list.ToArray();
        }

        public static float[] BoxTriangles(Shape s, bool target)
        {
            var list = new List<float>();
            BoxFaces(list, s, target ? s.Target : s.Position, target ? TargetBox : PositionBox);
            return list.ToArray();
        }

        // ---------------------------------------------------------------- geometry

        private static void Point(List<float> list, Vector3 v) { list.Add(v.X); list.Add(v.Y); list.Add(v.Z); }
        private static void Segment(List<float> list, Vector3 a, Vector3 b) { Point(list, a); Point(list, b); }
        private static void Face(List<float> list, Vector3 a, Vector3 b, Vector3 c) { Point(list, a); Point(list, b); Point(list, c); }

        private static void Pyramid(List<float> list, Shape s)
        {
            Face(list, s.Position, s.TopLeft, s.TopRight);
            Face(list, s.Position, s.TopRight, s.BottomRight);
            Face(list, s.Position, s.BottomRight, s.BottomLeft);
            Face(list, s.Position, s.BottomLeft, s.TopLeft);
            Face(list, s.TopLeft, s.BottomLeft, s.BottomRight);
            Face(list, s.TopLeft, s.BottomRight, s.TopRight);
        }

        private static readonly int[,] CubeFaces = { { 0, 1, 3, 2 }, { 4, 5, 7, 6 }, { 0, 1, 5, 4 }, { 2, 3, 7, 6 }, { 0, 2, 6, 4 }, { 1, 3, 7, 5 } };
        private static readonly int[,] CubeEdges = { { 0, 1 }, { 0, 2 }, { 0, 4 }, { 1, 3 }, { 1, 5 }, { 2, 3 }, { 2, 6 }, { 3, 7 }, { 4, 5 }, { 4, 6 }, { 5, 7 }, { 6, 7 } };

        private static readonly Vector3[] cube = new Vector3[8]; // the same array every time: use it before the next call

        private static Vector3[] Cube(Vector3 center, Vector3 x, Vector3 y, Vector3 z)
        {
            for (int i = 0; i < 8; i++) cube[i] = center + ((i & 4) != 0 ? x : -x) + ((i & 2) != 0 ? y : -y) + ((i & 1) != 0 ? z : -z);
            return cube;
        }

        private static void CubeTriangles(List<float> list, Vector3[] c)
        {
            for (int f = 0; f < 6; f++)
            {
                Face(list, c[CubeFaces[f, 0]], c[CubeFaces[f, 1]], c[CubeFaces[f, 2]]);
                Face(list, c[CubeFaces[f, 0]], c[CubeFaces[f, 2]], c[CubeFaces[f, 3]]);
            }
        }

        private static void CubeLines(List<float> list, Vector3[] c)
        {
            for (int e = 0; e < 12; e++) Segment(list, c[CubeEdges[e, 0]], c[CubeEdges[e, 1]]);
        }

        private static void BoxFaces(List<float> list, Shape s, Vector3 at, float half) { CubeTriangles(list, Cube(at, s.Right * half, s.Up * half, s.Forward * half)); }
        private static void BoxLines(List<float> list, Shape s, Vector3 at, float half) { CubeLines(list, Cube(at, s.Right * half, s.Up * half, s.Forward * half)); }

        private static void Beam(List<float> list, Shape s)
        {
            CubeTriangles(list, Cube((s.Position + s.Target) * 0.5f, s.Right * LineHalf, s.Up * LineHalf, (s.Target - s.Position) * 0.5f));
        }

        /// <summary>Small upright cube with its edges, used for the trigger zone corners.</summary>
        public static void AddMarker(Vector3 at, float half, Vector4 color, Vector4 edge)
        {
            Vector3[] c = Cube(at, Vector3.UnitX * half, Vector3.UnitY * half, Vector3.UnitZ * half);
            CubeTriangles(Of(color).Faces, c);
            CubeLines(Of(edge).Lines, c);
        }

        /// <summary>A box from its middle and its three half sides.</summary>
        public static float[] BoxTriangles(Vector3 middle, Vector3 x, Vector3 y, Vector3 z)
        {
            var list = new List<float>();
            CubeTriangles(list, Cube(middle, x, y, z));
            return list.ToArray();
        }

        public static float[] MarkerTriangles(Vector3 at, float half)
        {
            var list = new List<float>();
            CubeTriangles(list, Cube(at, Vector3.UnitX * half, Vector3.UnitY * half, Vector3.UnitZ * half));
            return list.ToArray();
        }
    }
}
