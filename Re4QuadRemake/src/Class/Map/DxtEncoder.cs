using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>Makes the DDS textures of the game (DXT1 / DXT5 with mipmaps) from a picture.</summary>
    internal static class DxtEncoder
    {
        /// <summary>B, G, R, A of every pixel, first line on top.</summary>
        public static byte[] Pixels(Bitmap bitmap)
        {
            int w = bitmap.Width, h = bitmap.Height;
            var pixels = new byte[w * h * 4];
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try { for (int y = 0; y < h; y++) Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), pixels, y * w * 4, w * 4); }
            finally { bitmap.UnlockBits(data); }
            return pixels;
        }

        /// <summary>The size becomes the nearest power of 2 (4 to 4096), which every graphics card can repeat and shrink.</summary>
        public static byte[] ToDds(Bitmap bitmap)
        {
            int w = PowerOfTwo(bitmap.Width), h = PowerOfTwo(bitmap.Height);
            byte[] pixels;
            if (w == bitmap.Width && h == bitmap.Height) pixels = Pixels(bitmap);
            else using (Bitmap other = Resize(bitmap, w, h)) pixels = Pixels(other);

            bool alpha = false;
            for (int i = 3; i < pixels.Length && !alpha; i += 4) alpha = pixels[i] < 250;

            int levels = 1;
            while ((Math.Max(w, h) >> levels) >= 1) levels++;
            int block = alpha ? 16 : 8, size = 128;
            for (int l = 0; l < levels; l++) size += Blocks(w >> l) * Blocks(h >> l) * block;

            var dds = new byte[size];
            Action<int, int> put = (at, v) => BitConverter.GetBytes(v).CopyTo(dds, at);
            put(0, 0x20534444); put(4, 124); put(8, 0x000A1007); // caps, height, width, pixel format, mipmaps, linear size
            put(12, h); put(16, w); put(20, Blocks(w) * Blocks(h) * block); put(28, levels);
            put(76, 32); put(80, 4); put(84, alpha ? 0x35545844 : 0x31545844); // "DXT5" / "DXT1"
            put(108, 0x00401008); // texture, mipmaps, complex

            int position = 128;
            for (int l = 0; l < levels; l++)
            {
                Encode(pixels, w, h, alpha, dds, ref position);
                pixels = Half(pixels, ref w, ref h);
            }
            return dds;
        }

        private static int Blocks(int pixels) { return Math.Max(1, (pixels + 3) / 4); }

        private static int PowerOfTwo(int size)
        {
            int p = 4;
            while (p < 4096 && p * 1.5 <= size) p *= 2;
            return p;
        }

        private static Bitmap Resize(Bitmap source, int w, int h)
        {
            var result = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(result))
            using (var wrap = new ImageAttributes())
            {
                wrap.SetWrapMode(WrapMode.TileFlipXY); // no dark border
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(source, new Rectangle(0, 0, w, h), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, wrap);
            }
            return result;
        }

        private static byte[] Half(byte[] p, ref int w, ref int h)
        {
            int nw = Math.Max(1, w / 2), nh = Math.Max(1, h / 2);
            var r = new byte[nw * nh * 4];
            for (int y = 0; y < nh; y++)
            {
                for (int x = 0; x < nw; x++)
                {
                    int x0 = Math.Min(x * 2, w - 1), x1 = Math.Min(x * 2 + 1, w - 1), y0 = Math.Min(y * 2, h - 1) * w, y1 = Math.Min(y * 2 + 1, h - 1) * w;
                    for (int c = 0; c < 4; c++) r[(y * nw + x) * 4 + c] = (byte)((p[(y0 + x0) * 4 + c] + p[(y0 + x1) * 4 + c] + p[(y1 + x0) * 4 + c] + p[(y1 + x1) * 4 + c] + 2) / 4);
                }
            }
            w = nw; h = nh;
            return r;
        }

        private static void Encode(byte[] pixels, int w, int h, bool alpha, byte[] to, ref int at)
        {
            var block = new int[64]; // r, g, b, a of 16 pixels
            for (int by = 0; by < h; by += 4)
            {
                for (int bx = 0; bx < w; bx += 4)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        int p = (Math.Min(by + i / 4, h - 1) * w + Math.Min(bx + i % 4, w - 1)) * 4;
                        block[i * 4] = pixels[p + 2]; block[i * 4 + 1] = pixels[p + 1]; block[i * 4 + 2] = pixels[p]; block[i * 4 + 3] = pixels[p + 3];
                    }
                    if (alpha) { Alpha(block, to, at); at += 8; }
                    Color(block, to, at);
                    at += 8;
                }
            }
        }

        private static void Alpha(int[] block, byte[] to, int at)
        {
            int high = 0, low = 255;
            for (int i = 3; i < 64; i += 4) { high = Math.Max(high, block[i]); low = Math.Min(low, block[i]); }
            to[at] = (byte)high; to[at + 1] = (byte)low;
            if (high == low) return; // index 0 everywhere
            ulong bits = 0;
            for (int i = 0; i < 16; i++)
            {
                int step = ((high - block[i * 4 + 3]) * 7 + (high - low) / 2) / (high - low); // 0 = high ... 7 = low
                bits |= (ulong)(step == 0 ? 0 : step == 7 ? 1 : step + 1) << i * 3;
            }
            for (int i = 0; i < 6; i++) to[at + 2 + i] = (byte)(bits >> i * 8);
        }

        private static void Color(int[] block, byte[] to, int at)
        {
            // the two ends: the pixels that are furthest apart along the direction in which the colors spread the most
            double mr = 0, mg = 0, mb = 0;
            for (int i = 0; i < 64; i += 4) { mr += block[i]; mg += block[i + 1]; mb += block[i + 2]; }
            mr /= 16; mg /= 16; mb /= 16;
            double rr = 0, gg = 0, bb = 0, rg = 0, rb = 0, gb = 0;
            for (int i = 0; i < 64; i += 4)
            {
                double r = block[i] - mr, g = block[i + 1] - mg, b = block[i + 2] - mb;
                rr += r * r; gg += g * g; bb += b * b; rg += r * g; rb += r * b; gb += g * b;
            }
            double x = 1, y = 1, z = 1;
            for (int n = 0; n < 6; n++)
            {
                double nx = rr * x + rg * y + rb * z, ny = rg * x + gg * y + gb * z, nz = rb * x + gb * y + bb * z, m = Math.Max(Math.Abs(nx), Math.Max(Math.Abs(ny), Math.Abs(nz)));
                if (m < 1e-9) break;
                x = nx / m; y = ny / m; z = nz / m;
            }
            int first = 0, last = 0;
            double min = double.MaxValue, max = double.MinValue;
            for (int i = 0; i < 64; i += 4)
            {
                double d = block[i] * x + block[i + 1] * y + block[i + 2] * z;
                if (d > max) { max = d; first = i; }
                if (d < min) { min = d; last = i; }
            }
            int c0 = Pack(block, first), c1 = Pack(block, last);
            if (c0 < c1) { int t = c0; c0 = c1; c1 = t; }

            uint bits = 0;
            if (c0 != c1)
            {
                var p = new int[12];
                Unpack(c0, p, 0); Unpack(c1, p, 3);
                for (int i = 0; i < 3; i++) { p[6 + i] = (2 * p[i] + p[3 + i]) / 3; p[9 + i] = (p[i] + 2 * p[3 + i]) / 3; }
                for (int i = 0; i < 16; i++)
                {
                    int best = 0, error = int.MaxValue;
                    for (int c = 0; c < 4; c++)
                    {
                        int r = block[i * 4] - p[c * 3], g = block[i * 4 + 1] - p[c * 3 + 1], b = block[i * 4 + 2] - p[c * 3 + 2], e = r * r + g * g + b * b;
                        if (e < error) { error = e; best = c; }
                    }
                    bits |= (uint)best << i * 2;
                }
            }
            to[at] = (byte)c0; to[at + 1] = (byte)(c0 >> 8); to[at + 2] = (byte)c1; to[at + 3] = (byte)(c1 >> 8);
            BitConverter.GetBytes(bits).CopyTo(to, at + 4);
        }

        private static int Pack(int[] c, int i) { return (c[i] * 31 + 127) / 255 << 11 | (c[i + 1] * 63 + 127) / 255 << 5 | (c[i + 2] * 31 + 127) / 255; }

        private static void Unpack(int c, int[] to, int at)
        {
            int r = c >> 11, g = c >> 5 & 63, b = c & 31;
            to[at] = r << 3 | r >> 2; to[at + 1] = g << 2 | g >> 4; to[at + 2] = b << 3 | b >> 2;
        }
    }
}
