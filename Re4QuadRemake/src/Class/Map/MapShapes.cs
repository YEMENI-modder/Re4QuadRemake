using System;
using System.Collections.Generic;
using OpenTK;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    public enum MapShape { Floor, Wall, WallWithDoor, Box, Room, Stairs, Ramp, Cylinder }

    /// <summary>Simple models to build a map with. Sizes in game units (1000 = 1 meter), the pivot is in the middle of the bottom.</summary>
    public sealed class MapShapes
    {
        private readonly SmdPart part = new SmdPart();
        private readonly float tile;

        private MapShapes(byte texture, float tile)
        {
            part.Material = SmdPart.NewMaterial(texture);
            this.tile = Math.Max(1f, tile);
        }

        /// <param name="steps">Stairs: steps. Cylinder: sides. Floor: squares along each side (the game lights a surface at its points only).</param>
        /// <param name="tile">Size of one repeat of the texture.</param>
        public static SmdMesh Make(MapShape shape, float width, float height, float depth, int steps, float tile, byte texture)
        {
            var s = new MapShapes(texture, tile);
            float x = width / 2, z = depth / 2;
            float smooth = 0;
            steps = Math.Max(1, Math.Min(steps, 128));
            switch (shape)
            {
                case MapShape.Floor:
                    s.Grid(new Vector3(-x, 0, z), new Vector3(width, 0, 0), new Vector3(0, 0, -depth), steps, steps);
                    break;
                case MapShape.Wall:
                    s.Block(-x, x, 0, height, -z, z, false);
                    break;
                case MapShape.WallWithDoor:
                    float door = Math.Min(width * 0.8f, 1200f), top = Math.Min(height * 0.9f, 2200f);
                    s.Door(x, height, z, door / 2, top);
                    break;
                case MapShape.Box:
                    s.Block(-x, x, 0, height, -z, z, true);
                    break;
                case MapShape.Room:
                    s.Block(-x, x, 0, height, -z, z, true);
                    break;
                case MapShape.Stairs:
                    s.Stairs(x, height, z, steps);
                    break;
                case MapShape.Ramp:
                    s.Ramp(x, height, z);
                    break;
                case MapShape.Cylinder:
                    s.Cylinder(x, height, z, Math.Max(3, steps));
                    smooth = 60;
                    break;
            }
            var mesh = new SmdMesh();
            mesh.Parts.Add(s.part);
            if (shape == MapShape.Room) mesh.Flip(false);
            mesh.MakeNormals(smooth);
            return mesh;
        }

        private void Corner(Vector3 p, float u, float v)
        {
            part.Vertices.Add(new SmdVertex { Position = p, UV = new Vector2(u / tile, v / tile), R = 255, G = 255, B = 255, A = 255, Source = -1 });
        }

        /// <summary>A square seen from its front: a = bottom left, then to the right and up.</summary>
        private void Quad(Vector3 a, Vector3 right, Vector3 up, float u = 0, float v = 0)
        {
            float w = right.Length, h = up.Length;
            Corner(a, u, v + h); Corner(a + right, u + w, v + h); Corner(a + right + up, u + w, v);
            Corner(a, u, v + h); Corner(a + right + up, u + w, v); Corner(a + up, u, v);
        }

        private void Grid(Vector3 a, Vector3 right, Vector3 up, int columns, int rows)
        {
            Vector3 r = right / columns, u = up / rows;
            for (int y = 0; y < rows; y++) for (int x = 0; x < columns; x++) Quad(a + r * x + u * y, r, u, r.Length * x, u.Length * (rows - 1 - y));
        }

        private void Block(float x0, float x1, float y0, float y1, float z0, float z1, bool bottom)
        {
            Vector3 w = new Vector3(x1 - x0, 0, 0), h = new Vector3(0, y1 - y0, 0), d = new Vector3(0, 0, z1 - z0);
            Quad(new Vector3(x0, y0, z1), w, h);
            Quad(new Vector3(x1, y0, z0), -w, h);
            Quad(new Vector3(x1, y0, z1), -d, h);
            Quad(new Vector3(x0, y0, z0), d, h);
            Quad(new Vector3(x0, y1, z1), w, -d);
            if (bottom) Quad(new Vector3(x0, y0, z0), w, d);
        }

        private void Door(float x, float height, float z, float door, float top)
        {
            // front and back around the hole, the inside of the hole and the outside
            foreach (int side in new[] { 1, -1 })
            {
                Vector3 r = new Vector3(side, 0, 0);
                Func<float, float, Vector3> at = (px, py) => new Vector3(side * px, py, side * z);
                Quad(at(-x, 0), r * (x - door), new Vector3(0, height, 0));
                Quad(at(-door, top), r * door * 2, new Vector3(0, height - top, 0), x - door, 0);
                Quad(at(door, 0), r * (x - door), new Vector3(0, height, 0), x + door, 0);
            }
            Vector3 d = new Vector3(0, 0, z * 2);
            Quad(new Vector3(x, 0, z), -d, new Vector3(0, height, 0));
            Quad(new Vector3(-x, 0, -z), d, new Vector3(0, height, 0));
            Quad(new Vector3(-x, height, z), new Vector3(x * 2, 0, 0), -d);
            Quad(new Vector3(-door, 0, z), -d, new Vector3(0, top, 0));
            Quad(new Vector3(door, 0, -z), d, new Vector3(0, top, 0));
            Quad(new Vector3(-door, top, -z), new Vector3(door * 2, 0, 0), d);
        }

        private void Stairs(float x, float height, float z, int steps)
        {
            float rise = height / steps, run = z * 2 / steps;
            Vector3 w = new Vector3(x * 2, 0, 0);
            for (int i = 0; i < steps; i++)
            {
                float front = z - run * i, y = rise * i;
                Quad(new Vector3(-x, y, front), w, new Vector3(0, rise, 0));
                Quad(new Vector3(-x, y + rise, front), w, new Vector3(0, 0, -run));
                Quad(new Vector3(x, 0, front), new Vector3(0, 0, -run), new Vector3(0, y + rise, 0), run * i, height - y - rise);
                Quad(new Vector3(-x, 0, front - run), new Vector3(0, 0, run), new Vector3(0, y + rise, 0), z * 2 - run * (i + 1), height - y - rise);
            }
            Quad(new Vector3(x, 0, -z), -w, new Vector3(0, height, 0));
        }

        private void Ramp(float x, float height, float z)
        {
            Vector3 w = new Vector3(x * 2, 0, 0);
            Quad(new Vector3(-x, 0, z), w, new Vector3(0, height, -z * 2));
            Quad(new Vector3(x, 0, -z), -w, new Vector3(0, height, 0));
            Corner(new Vector3(x, 0, z), 0, height); Corner(new Vector3(x, 0, -z), z * 2, height); Corner(new Vector3(x, height, -z), z * 2, 0);
            Corner(new Vector3(-x, 0, -z), 0, height); Corner(new Vector3(-x, 0, z), z * 2, height); Corner(new Vector3(-x, height, -z), 0, 0);
        }

        private void Cylinder(float x, float height, float z, int sides)
        {
            Func<int, Vector3> at = i => new Vector3(x * (float)Math.Sin(i * 2 * Math.PI / sides), 0, z * (float)Math.Cos(i * 2 * Math.PI / sides));
            Vector3 up = new Vector3(0, height, 0);
            float around = 0;
            // the texture goes round a whole number of times, so that there is no seam
            float length = (at(1) - at(0)).Length * sides, fit = (float)Math.Max(1, Math.Round(length / tile)) * tile / length;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = at(i), b = at((i + 1) % sides);
                float w = (at(1) - at(0)).Length * fit;
                Corner(a, around, height); Corner(b, around + w, height); Corner(b + up, around + w, 0);
                Corner(a, around, height); Corner(b + up, around + w, 0); Corner(a + up, around, 0);
                around += w;
                Corner(up, x, z); Corner(a + up, x + a.X, z + a.Z); Corner(b + up, x + b.X, z + b.Z);
                Corner(Vector3.Zero, x, z); Corner(b, x + b.X, z + b.Z); Corner(a, x + a.X, z + a.Z);
            }
        }
    }
}
