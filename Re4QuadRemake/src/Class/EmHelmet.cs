using System;
using System.Collections.Generic;
using System.Drawing;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The iron helmet of Mega Dr. Salvador (ESL byte 0x05, bit 0x02). The game has no model for it,
    /// so this one is made by code: a closed great helm with an eye slit, held by the head bone.
    /// </summary>
    public static class EmHelmet
    {
        // place and size relative to the head bone, in BIN units (change here to adjust the fit)
        public const float OffsetX = 0f, OffsetY = 60f, OffsetZ = 15f;
        private const float Radius = 135f;

        private const int Segments = 24;

        // rings from the top to the neck: height and radius (part of Radius)
        private static readonly float[,] Profile =
        {
            { 1.22f, 0.02f }, { 1.16f, 0.45f }, { 1.00f, 0.75f }, { 0.74f, 0.95f }, { 0.34f, 1.03f },
            { 0.16f, 1.04f }, // eye slit between this ring and the one above
            { -0.35f, 1.05f }, { -0.82f, 1.02f }, { -0.95f, 1.12f },
        };
        private const int SlitRow = 4;

        public static Model3D Create(string key)
        {
            int rows = Profile.GetLength(0);
            var vertices = new List<float>();
            var indices = new List<uint>();

            // outer shell, then an inner one facing inwards so the opening is not see-through
            foreach (float shell in new[] { 1f, 0.95f })
            {
                uint first = (uint)(vertices.Count / 5);
                for (int r = 0; r < rows; r++)
                {
                    for (int s = 0; s <= Segments; s++)
                    {
                        double a = s * 2.0 * Math.PI / Segments;
                        float radius = Profile[r, 1] * Radius * shell;
                        // vertex positions are in editor units (BIN / 100); +Z is the face
                        vertices.Add((float)Math.Sin(a) * radius / 100f);
                        vertices.Add(Profile[r, 0] * Radius * shell / 100f);
                        vertices.Add((float)Math.Cos(a) * radius / 100f);
                        vertices.Add((float)s / Segments * 4f);
                        vertices.Add((float)r / (rows - 1));
                    }
                }
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int s = 0; s < Segments; s++)
                    {
                        bool front = s < 4 || s >= Segments - 4;
                        if (r == SlitRow && front) continue;
                        uint a = first + (uint)(r * (Segments + 1) + s), b = a + Segments + 1;
                        if (shell == 1f) indices.AddRange(new uint[] { a, b, a + 1, a + 1, b, b + 1 });
                        else indices.AddRange(new uint[] { a, a + 1, b, a + 1, b + 1, b });
                    }
                }
            }

            int texture = ItmModels.GetOrMakeTexture("EM/iron_helmet", Iron);
            var meshes = new List<(float[], uint[], int)> { (vertices.ToArray(), indices.ToArray(), texture) };
            return new Model3D(key, meshes);
        }

        /// <summary>Grey iron with darker stains and a row of rivets.</summary>
        private static Bitmap Iron()
        {
            var bitmap = new Bitmap(64, 64);
            var random = new Random(1);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int v = 92 + random.Next(24) - (y > 56 ? 30 : 0);
                    if (y % 24 == 20 && x % 8 < 2) v = 165;
                    bitmap.SetPixel(x, y, Color.FromArgb(v, v - 3, v - 8));
                }
            }
            return bitmap;
        }
    }
}
