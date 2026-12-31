using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>
    /// The textures of a room (ImagePackHD\44000303.pack): u32 pack number, u32 count, one offset for each image (0 = empty), and
    /// before every image u32 size, FFFFFFFF, u32 pack number, u32 kind (1 = DDS, 0 = TGA). Two entries can share an image.
    /// </summary>
    public sealed class TexturePack : IDisposable
    {
        /// <summary>One image: new bytes, or a place in the opened file (packs with HD textures are too big to keep in memory).</summary>
        public sealed class Entry
        {
            private byte[] data;
            private readonly Stream stream;
            private readonly long offset;
            public int Length { get; }

            public Entry(byte[] data) { this.data = data; Length = data.Length; }
            internal Entry(Stream stream, long offset, int length) { this.stream = stream; this.offset = offset; Length = length; }

            public byte[] Read() { return data ?? GameFile.Read(stream, offset, Length); }
            /// <summary>Only the beginning: kind and size of the image.</summary>
            public byte[] Head() { return data ?? GameFile.Read(stream, offset, Math.Min(Length, 129)); }
        }

        public const uint RoomPrefix = 0x44000000;

        public uint Id;
        /// <summary>null = empty.</summary>
        public readonly List<Entry> Images = new List<Entry>();
        private Stream file;
        /// <summary>Where it was opened from, null for a new one.</summary>
        public string Path;
        public bool Changed;

        public static TexturePack Load(string path)
        {
            Stream stream = GameFile.Open(path);
            try
            {
                TexturePack pack = Load(stream);
                pack.Path = path;
                return pack;
            }
            catch (Exception) { stream.Dispose(); throw; }
        }

        public void Dispose()
        {
            if (file != null) file.Dispose();
            file = null;
        }

        public static TexturePack Load(Stream stream)
        {
            byte[] head = GameFile.Read(stream, 0, 8);
            uint count = BitConverter.ToUInt32(head, 4);
            if (count > 0xFFFF || 8 + count * 4L > stream.Length) throw new InvalidDataException();
            var pack = new TexturePack { Id = BitConverter.ToUInt32(head, 0), file = stream };
            byte[] table = GameFile.Read(stream, 8, (int)count * 4);
            var known = new Dictionary<uint, Entry>();
            for (int i = 0; i < count; i++)
            {
                uint offset = BitConverter.ToUInt32(table, i * 4);
                Entry image = null;
                if (offset != 0 && !known.TryGetValue(offset, out image))
                {
                    uint size = BitConverter.ToUInt32(GameFile.Read(stream, offset, 4), 0);
                    if (offset + 16L + size > stream.Length) throw new InvalidDataException();
                    known.Add(offset, image = new Entry(stream, offset + 16L, (int)size));
                }
                pack.Images.Add(image);
            }
            return pack;
        }

        public void Save(Stream stream)
        {
            var writer = new BinaryWriter(stream);
            writer.Write(Id);
            writer.Write((uint)Images.Count);
            long at = Math.Max(32, (8 + Images.Count * 4 + 15) / 16 * 16);
            var offsets = new Dictionary<Entry, long>();
            foreach (Entry image in Images)
            {
                long offset = 0;
                if (image != null && !offsets.TryGetValue(image, out offset))
                {
                    offsets.Add(image, offset = at);
                    at += (16L + image.Length + 15) / 16 * 16;
                }
                writer.Write(checked((uint)offset));
            }
            foreach (var entry in offsets.OrderBy(o => o.Value))
            {
                Pad(writer, entry.Value);
                writer.Write((uint)entry.Key.Length);
                writer.Write(0xFFFFFFFF);
                writer.Write(Id);
                byte[] bytes = entry.Key.Read();
                writer.Write(IsDds(bytes) ? 1u : 0u);
                writer.Write(bytes);
            }
            Pad(writer, at);
        }

        /// <summary>Writes the file; a name with .lfs is compressed the way the game does it. The old file stays when something fails.</summary>
        public void SaveTo(string path)
        {
            if (!path.EndsWith(".lfs", StringComparison.OrdinalIgnoreCase)) { SafeFileWriter.Save(path, Save); return; }
            string plain = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "re4quad_" + Guid.NewGuid().ToString("N"));
            try
            {
                SafeFileWriter.Save(plain, Save);
                using (FileStream input = File.OpenRead(plain)) SafeFileWriter.Save(path, output => RE4LFS.Lfs.Compress(input, output));
            }
            finally { try { File.Delete(plain); } catch (Exception) { } }
        }

        private static void Pad(BinaryWriter writer, long to)
        {
            long missing = to - writer.BaseStream.Position;
            if (missing > 0) writer.Write(new byte[missing]);
        }

        public static bool IsDds(byte[] image) { return image != null && image.Length > 128 && BitConverter.ToUInt32(image, 0) == 0x20534444; }

        private static bool IsTga(byte[] image)
        {
            if (image == null || image.Length < 18) return false;
            int kind = image[2], bits = image[16];
            return image[1] <= 1 && (kind == 2 || kind == 3 || kind == 10 || kind == 11) && (bits == 8 || bits == 16 || bits == 24 || bits == 32);
        }

        /// <summary>Width and height, 1 x 1 when they cannot be read.</summary>
        public static Size SizeOf(byte[] image)
        {
            if (IsDds(image)) return new Size(BitConverter.ToInt32(image, 16), BitConverter.ToInt32(image, 12));
            if (IsTga(image)) return new Size(BitConverter.ToUInt16(image, 12), BitConverter.ToUInt16(image, 14));
            return new Size(1, 1);
        }

        /// <summary>Null when the image is damaged or of an unknown kind.</summary>
        public static Bitmap ToBitmap(byte[] image)
        {
            try
            {
                if (IsDds(image)) return DDSReaderSharp.ToBitmap(image);
                if (IsTga(image)) return new TGASharpLib.TGA(image).ToBitmap(true);
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>DDS and TGA files are taken as they are, other images become a DDS (DXT1, or DXT5 when they have transparent pixels).</summary>
        public static byte[] FromFile(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            string kind = System.IO.Path.GetExtension(path).ToLowerInvariant();
            if (IsDds(file) || (kind.StartsWith(".tga") && IsTga(file))) return file;
            using (var stream = new MemoryStream(file))
            using (var image = Image.FromStream(stream))
            using (var bitmap = new Bitmap(image)) return DxtEncoder.ToDds(bitmap);
        }

        /// <summary>The alpha channel of an image as a picture of its own (32 bit TGA), which is how the game wants opacity maps. Null when nothing is transparent.</summary>
        public static byte[] OpacityOf(byte[] image) { return Opacity(image, false); }

        /// <summary>The same from a black and white picture: black = transparent.</summary>
        public static byte[] OpacityFromGray(byte[] image) { return Opacity(image, true); }

        private static byte[] Opacity(byte[] image, bool gray)
        {
            using (Bitmap bitmap = ToBitmap(image))
            {
                if (bitmap == null) return null;
                int w = bitmap.Width, h = bitmap.Height;
                byte[] pixels = DxtEncoder.Pixels(bitmap);
                bool any = false;
                var tga = new byte[18 + w * h * 4];
                tga[2] = 2;
                BitConverter.GetBytes((ushort)w).CopyTo(tga, 12);
                BitConverter.GetBytes((ushort)h).CopyTo(tga, 14);
                tga[16] = 32;
                tga[17] = 0x28; // first line on top, 8 bits of alpha
                for (int i = 0; i < pixels.Length; i += 4)
                {
                    byte a = gray ? (byte)((pixels[i] + pixels[i + 1] + pixels[i + 2]) / 3) : pixels[i + 3];
                    any |= a < 250;
                    tga[18 + i] = tga[19 + i] = tga[20 + i] = tga[21 + i] = a;
                }
                return any ? tga : null;
            }
        }

        /// <summary>Puts the image at the end; the number of an equal one when it is already there.</summary>
        public int Add(byte[] image)
        {
            for (int i = 0; i < Images.Count; i++) if (Images[i] != null && Images[i].Length == image.Length && Images[i].Read().SequenceEqual(image)) return i;
            Images.Add(new Entry(image));
            Changed = true;
            return Images.Count - 1;
        }

        public static string FileName(uint id) { return id.ToString("X8") + ".pack"; }
    }
}
