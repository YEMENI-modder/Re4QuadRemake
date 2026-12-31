using System;
using System.IO;
using System.Text;
using OpenTK.Graphics.OpenGL;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Sends the DXT1 / DXT3 / DXT5 textures of the game to the GPU as they are, without a Bitmap in between: they stay
    /// compressed there too (4 to 8 times less memory). A texture bigger than the limit uses its own smaller mipmap, or is
    /// reduced while its blocks are read.
    /// </summary>
    internal static class DdsTexture
    {
        private const int HeaderSize = 128;
        private static bool? supported;

        /// <summary>0 when this is not a DXT texture; the caller then uses the slow way.</summary>
        public static int Load(Stream stream, long offset, long length, int maxDimension)
        {
            if (length <= HeaderSize) return 0;
            byte[] header = GameFile.Read(stream, offset, HeaderSize);
            if (BitConverter.ToUInt32(header, 0) != 0x20534444 || (header[80] & 4) == 0) return 0; // "DDS ", FOURCC
            string format = Encoding.ASCII.GetString(header, 84, 4);
            int blockSize = format == "DXT1" ? 8 : format == "DXT3" || format == "DXT5" ? 16 : 0;
            int height = BitConverter.ToInt32(header, 12), width = BitConverter.ToInt32(header, 16);
            int mipmaps = Math.Max(1, BitConverter.ToInt32(header, 28));
            if (blockSize == 0 || width <= 0 || height <= 0 || width > 16384 || height > 16384) return 0;

            long at = HeaderSize;
            for (int level = 1; level < mipmaps && Math.Max(width, height) > maxDimension; level++)
            {
                long next = at + Size(width, height, blockSize);
                int w = Math.Max(1, width / 2), h = Math.Max(1, height / 2);
                if (next + Size(w, h, blockSize) > length) break; // the header promises more mipmaps than there are
                at = next; width = w; height = h;
            }
            int size = Size(width, height, blockSize);
            if (at + size > length) return 0;
            byte[] blocks = GameFile.Read(stream, offset + at, size);

            int id = GL.GenTexture();
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindTexture(TextureTarget.Texture2D, id);
            if (Supported && Math.Max(width, height) <= maxDimension)
            {
                InternalFormat gl = format == "DXT1" ? InternalFormat.CompressedRgbaS3tcDxt1Ext
                    : format == "DXT3" ? InternalFormat.CompressedRgbaS3tcDxt3Ext : InternalFormat.CompressedRgbaS3tcDxt5Ext;
                GL.CompressedTexImage2D(TextureTarget.Texture2D, 0, gl, width, height, 0, size, blocks);
            }
            else
            {
                int factor = 1;
                while (Math.Max(width, height) / factor > maxDimension) factor *= 2;
                byte[] pixels = Decode(blocks, format, width, height, factor);
                GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, (width + factor - 1) / factor, (height + factor - 1) / factor,
                    0, PixelFormat.Rgba, PixelType.UnsignedByte, pixels);
            }
            Texture.SetParameters();
            return id;
        }

        private static int Size(int width, int height, int blockSize) { return (width + 3) / 4 * ((height + 3) / 4) * blockSize; }

        private static bool Supported
        {
            get
            {
                if (!supported.HasValue)
                {
                    string extensions = GL.GetString(StringName.Extensions);
                    GL.GetError(); // a core profile has no such string
                    supported = extensions != null && extensions.Contains("GL_EXT_texture_compression_s3tc");
                }
                return supported.Value;
            }
        }

        /// <summary>RGBA pixels; each one is the average of factor x factor pixels of the texture.</summary>
        internal static byte[] Decode(byte[] blocks, string format, int width, int height, int factor)
        {
            int outWidth = (width + factor - 1) / factor, outHeight = (height + factor - 1) / factor;
            var sum = new int[outWidth * outHeight * 5]; // r, g, b, a, number of pixels
            int[] color = new int[12], alpha = new int[8];
            bool dxt1 = format == "DXT1", dxt3 = format == "DXT3";
            int p = 0;
            for (int by = 0; by < height; by += 4)
            {
                for (int bx = 0; bx < width; bx += 4)
                {
                    ulong alphaBits = 0;
                    if (!dxt1)
                    {
                        alphaBits = BitConverter.ToUInt64(blocks, p);
                        if (!dxt3)
                        {
                            int a0 = alpha[0] = blocks[p], a1 = alpha[1] = blocks[p + 1];
                            alphaBits >>= 16;
                            if (a0 > a1) for (int i = 1; i < 7; i++) alpha[i + 1] = ((7 - i) * a0 + i * a1) / 7;
                            else
                            {
                                for (int i = 1; i < 5; i++) alpha[i + 1] = ((5 - i) * a0 + i * a1) / 5;
                                alpha[6] = 0; alpha[7] = 255;
                            }
                        }
                        p += 8;
                    }

                    int c0 = blocks[p] | blocks[p + 1] << 8, c1 = blocks[p + 2] | blocks[p + 3] << 8;
                    uint bits = BitConverter.ToUInt32(blocks, p + 4);
                    p += 8;
                    Unpack(c0, color, 0);
                    Unpack(c1, color, 3);
                    bool holes = dxt1 && c0 <= c1; // color 3 is transparent
                    for (int i = 0; i < 3; i++)
                    {
                        color[6 + i] = holes ? (color[i] + color[3 + i]) / 2 : (2 * color[i] + color[3 + i]) / 3;
                        color[9 + i] = holes ? 0 : (color[i] + 2 * color[3 + i]) / 3;
                    }

                    for (int i = 0; i < 16; i++, bits >>= 2)
                    {
                        int a = 255;
                        if (dxt3) { a = (int)(alphaBits & 15) * 17; alphaBits >>= 4; }
                        else if (!dxt1) { a = alpha[(int)(alphaBits & 7)]; alphaBits >>= 3; }
                        int x = bx + (i & 3), y = by + (i >> 2);
                        if (x >= width || y >= height) continue;
                        int c = (int)(bits & 3);
                        if (holes && c == 3) a = 0;
                        int o = (y / factor * outWidth + x / factor) * 5;
                        sum[o] += color[c * 3]; sum[o + 1] += color[c * 3 + 1]; sum[o + 2] += color[c * 3 + 2];
                        sum[o + 3] += a; sum[o + 4]++;
                    }
                }
            }

            var pixels = new byte[outWidth * outHeight * 4];
            for (int i = 0, o = 0; i < pixels.Length; i += 4, o += 5)
                for (int k = 0; k < 4; k++) pixels[i + k] = (byte)(sum[o + k] / sum[o + 4]);
            return pixels;
        }

        private static void Unpack(int c, int[] color, int at)
        {
            int r = c >> 11, g = c >> 5 & 63, b = c & 31;
            color[at] = r << 3 | r >> 2;
            color[at + 1] = g << 2 | g >> 4;
            color[at + 2] = b << 3 | b >> 2;
        }
    }
}
