using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    public enum UvProjection { Box, Flat, Top, Front, Side, Cylinder }

    /// <summary>Changes of the texture coordinates of some triangles. "faces" are numbers of triangles, sizes are game units.</summary>
    internal static class UvTools
    {
        private static IEnumerable<int> Corners(IEnumerable<int> faces) { foreach (int f in faces) { yield return f * 3; yield return f * 3 + 1; yield return f * 3 + 2; } }

        public static void Bounds(SmdPart part, IEnumerable<int> faces, out Vector2 low, out Vector2 high)
        {
            low = new Vector2(float.MaxValue); high = new Vector2(float.MinValue);
            foreach (int i in Corners(faces)) { low = Vector2.ComponentMin(low, part.Vertices[i].UV); high = Vector2.ComponentMax(high, part.Vertices[i].UV); }
            if (low.X > high.X) low = high = Vector2.Zero;
        }

        public static void Change(SmdPart part, IEnumerable<int> faces, Func<Vector2, Vector2> change)
        {
            foreach (int i in Corners(faces)) { SmdVertex v = part.Vertices[i]; v.UV = change(v.UV); part.Vertices[i] = v; }
        }

        /// <summary>Turns (degrees, the way of the clock on the screen), scales around "center" and then moves.</summary>
        public static Func<Vector2, Vector2> Transform(Vector2 center, Vector2 move, float degrees, Vector2 scale)
        {
            double angle = MathHelper.DegreesToRadians((double)degrees);
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            return uv =>
            {
                Vector2 d = uv - center;
                d = new Vector2(d.X * scale.X, d.Y * scale.Y);
                return center + move + new Vector2(d.X * cos - d.Y * sin, d.X * sin + d.Y * cos);
            };
        }

        /// <summary>Number of the island of each triangle: faces whose corners are at the same place in the model and in the texture.</summary>
        public static int[] Islands(SmdPart part)
        {
            var ids = new Dictionary<KeyValuePair<Vector3, Vector2>, int>();
            int[] parent = Enumerable.Range(0, part.TriangleCount).ToArray();
            Func<int, int> root = i => { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; };
            for (int i = 0; i < part.TriangleCount * 3; i++)
            {
                var key = new KeyValuePair<Vector3, Vector2>(part.Vertices[i].Position, part.Vertices[i].UV);
                int first;
                if (ids.TryGetValue(key, out first)) parent[root(i / 3)] = root(first);
                else ids.Add(key, i / 3);
            }
            return parent.Select((p, i) => root(i)).ToArray();
        }

        /// <param name="scale">Scale of the line, so that the texture is as big as wanted in the room.</param>
        public static void Project(SmdPart part, ICollection<int> faces, UvProjection kind, float tile, Vector3 scale)
        {
            if (faces.Count == 0) return;
            tile = Math.Max(1f, tile);
            Func<int, Vector3> at = i => { Vector3 p = part.Vertices[i].Position; return new Vector3(p.X * scale.X, p.Y * scale.Y, p.Z * scale.Z); };
            Action<int, float, float> set = (i, u, v) => { SmdVertex x = part.Vertices[i]; x.UV = new Vector2(u, v); part.Vertices[i] = x; };
            Func<int, Vector3> normal = f => Vector3.Cross(at(f * 3 + 1) - at(f * 3), at(f * 3 + 2) - at(f * 3));

            if (kind == UvProjection.Cylinder)
            {
                Vector3 low = new Vector3(float.MaxValue), high = new Vector3(float.MinValue);
                foreach (int i in Corners(faces)) { low = Vector3.ComponentMin(low, at(i)); high = Vector3.ComponentMax(high, at(i)); }
                Vector3 center = (low + high) / 2;
                double repeats = Math.Max(1, Math.Round(Math.PI * Math.Max(high.X - low.X, high.Z - low.Z) / tile));
                foreach (int f in faces)
                {
                    double first = 0;
                    for (int c = 0; c < 3; c++)
                    {
                        Vector3 p = at(f * 3 + c);
                        double turn = Math.Atan2(p.X - center.X, p.Z - center.Z) / (2 * Math.PI);
                        if (c == 0) first = turn;
                        else { while (turn - first > 0.5) turn -= 1; while (turn - first < -0.5) turn += 1; } // the face over the seam
                        set(f * 3 + c, (float)(turn * repeats), -p.Y / tile);
                    }
                }
                return;
            }

            Vector3 all = Vector3.Zero;
            if (kind == UvProjection.Flat) foreach (int f in faces) all += normal(f);
            foreach (int f in faces)
            {
                Vector3 n = kind == UvProjection.Flat ? all : kind == UvProjection.Top ? Vector3.UnitY : kind == UvProjection.Front ? Vector3.UnitZ : kind == UvProjection.Side ? Vector3.UnitX : Main(normal(f));
                Vector3 right, down;
                Axes(n, out right, out down);
                for (int c = 0; c < 3; c++) { Vector3 p = at(f * 3 + c); set(f * 3 + c, Vector3.Dot(p, right) / tile, Vector3.Dot(p, down) / tile); }
            }
        }

        private static Vector3 Main(Vector3 n)
        {
            float x = Math.Abs(n.X), y = Math.Abs(n.Y), z = Math.Abs(n.Z);
            if (y >= x && y >= z) return new Vector3(0, n.Y < 0 ? -1 : 1, 0);
            return x >= z ? new Vector3(n.X < 0 ? -1 : 1, 0, 0) : new Vector3(0, 0, n.Z < 0 ? -1 : 1);
        }

        /// <summary>Right and down of the picture for someone who looks at the face; walls stay upright.</summary>
        private static void Axes(Vector3 n, out Vector3 right, out Vector3 down)
        {
            if (n.LengthSquared < 1e-12f) n = Vector3.UnitY;
            n.Normalize();
            right = Math.Abs(n.Y) > 0.999f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, n).Normalized();
            down = Vector3.Cross(right, n);
        }
    }
}
