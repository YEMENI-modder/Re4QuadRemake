using System;
using System.IO;

namespace RE4LFS
{
    /// <summary>
    /// Reads and writes the ".lfs" container of RE4 UHD without any external tool or DLL.
    /// The container layout comes from re4lfs by emoose (github.com/emoose/re4-research); the compression it
    /// takes from xcompress64.dll is implemented here (see Lzx.cs / LzxEncoder.cs).
    ///   header: magic 0x584C4452, magic 0xFEEEBAAA, decompressed size, compressed size, chunk count
    ///   chunk : ushort compressed size, ushort decompressed size (0 = 0x10000), uint offset from the end of the
    ///           header; bit 0 of the offset = the chunk is compressed
    /// </summary>
    public static class Lfs
    {
        private const uint Magic1 = 0x584C4452;
        private const uint Magic1BigEndian = 0x52444C58;
        private const uint Magic2 = 0xFEEEBAAA;
        private const int HeaderSize = 20;
        internal const int ChunkEntrySize = 8;
        internal const int ChunkSize = 0x10000;

        public static void Decompress(Stream input, Stream output)
        {
            byte[] entries = ReadTable(input);
            uint total = BitConverter.ToUInt32(ReadExact(input, 0, HeaderSize), 8);
            LzxDecoder decoder = new LzxDecoder();
            byte[] buffer = new byte[ChunkSize];
            long written = 0;
            for (int i = 0; i < entries.Length / ChunkEntrySize; i++)
            {
                int size = ReadChunk(input, entries, i, decoder, buffer);
                output.Write(buffer, 0, size);
                written += size;
            }
            if (written != total) throw new InvalidDataException("The .lfs file is damaged: " + written + " bytes instead of " + total + ".");
        }

        /// <summary>The chunk entries, after checking the header.</summary>
        internal static byte[] ReadTable(Stream input)
        {
            byte[] header = ReadExact(input, 0, HeaderSize);
            uint magic = BitConverter.ToUInt32(header, 0);
            if (magic == Magic1BigEndian) throw new InvalidDataException("This .lfs is from the Xbox 360 / PS3 version, only UHD is supported.");
            if (magic != Magic1) throw new InvalidDataException("This is not a .lfs file.");

            uint chunks = BitConverter.ToUInt32(header, 16);
            if (HeaderSize + (long)chunks * ChunkEntrySize > input.Length) throw new InvalidDataException("The .lfs file is truncated.");
            return ReadExact(input, HeaderSize, (int)chunks * ChunkEntrySize);
        }

        internal static int UnpackedSize(byte[] entries, int chunk)
        {
            uint offset = BitConverter.ToUInt32(entries, chunk * ChunkEntrySize + 4);
            // a chunk that is not compressed is written with its stored size
            int size = BitConverter.ToUInt16(entries, chunk * ChunkEntrySize + ((offset & 1) != 0 ? 2 : 0));
            return size == 0 ? ChunkSize : size;
        }

        /// <summary>Unpacks one chunk at the start of output (ChunkSize bytes long). Returns its size.</summary>
        internal static int ReadChunk(Stream input, byte[] entries, int chunk, LzxDecoder decoder, byte[] output)
        {
            int compressedSize = BitConverter.ToUInt16(entries, chunk * ChunkEntrySize);
            uint offset = BitConverter.ToUInt32(entries, chunk * ChunkEntrySize + 4);
            if (compressedSize == 0) compressedSize = ChunkSize;
            int size = UnpackedSize(entries, chunk);

            byte[] data = ReadExact(input, HeaderSize + (long)(offset & ~1u), compressedSize);
            if ((offset & 1) == 0)
            {
                Buffer.BlockCopy(data, 0, output, 0, size);
                return size;
            }
            int got;
            try { got = decoder.Decompress(data, 0, data.Length, output); }
            catch (IndexOutOfRangeException) { throw new InvalidDataException("The .lfs file is damaged (chunk " + chunk + ")."); }
            if (got != size) throw new InvalidDataException("The .lfs file is damaged (chunk " + chunk + ").");
            return size;
        }

        public static void Compress(Stream input, Stream output)
        {
            input.Position = 0;
            long total = input.Length;
            if (total > uint.MaxValue) throw new InvalidDataException("The file is too big for a .lfs.");
            int chunks = (int)((total + ChunkSize - 1) / ChunkSize);

            byte[] table = new byte[HeaderSize + chunks * ChunkEntrySize];
            output.Position = 0;
            output.Write(table, 0, table.Length);

            LzxEncoder encoder = new LzxEncoder();
            byte[] source = new byte[ChunkSize];
            byte[] packed = new byte[ChunkSize];
            uint compressedTotal = 0;
            for (int i = 0; i < chunks; i++)
            {
                int size = (int)Math.Min(ChunkSize, total - (long)i * ChunkSize);
                Fill(input, source, size);

                // -1 = does not get smaller: stored as is, with the compressed bit off
                int packedSize = encoder.Compress(source, size, packed);
                byte[] data = packedSize < 0 ? source : packed;
                int dataSize = packedSize < 0 ? size : packedSize;

                // the game keeps every chunk at 16 * n + 4
                long position = (output.Position - 4 + 15) / 16 * 16 + 4;
                while (output.Position < position) output.WriteByte(0);
                output.Write(data, 0, dataSize);

                int entry = HeaderSize + i * ChunkEntrySize;
                BitConverter.GetBytes((ushort)dataSize).CopyTo(table, entry);
                BitConverter.GetBytes((ushort)size).CopyTo(table, entry + 2);
                BitConverter.GetBytes((uint)(position - HeaderSize) | (packedSize < 0 ? 0u : 1u)).CopyTo(table, entry + 4);
                compressedTotal += (uint)dataSize;
            }

            BitConverter.GetBytes(Magic1).CopyTo(table, 0);
            BitConverter.GetBytes(Magic2).CopyTo(table, 4);
            BitConverter.GetBytes((uint)total).CopyTo(table, 8);
            BitConverter.GetBytes(compressedTotal).CopyTo(table, 12);
            BitConverter.GetBytes((uint)chunks).CopyTo(table, 16);
            output.Position = 0;
            output.Write(table, 0, table.Length);
        }

        private static byte[] ReadExact(Stream stream, long position, int count)
        {
            if (position + count > stream.Length) throw new InvalidDataException("The .lfs file is truncated.");
            byte[] data = new byte[count];
            stream.Position = position;
            Fill(stream, data, count);
            return data;
        }

        private static void Fill(Stream stream, byte[] data, int count)
        {
            int done = 0;
            while (done < count)
            {
                int read = stream.Read(data, done, count - done);
                if (read <= 0) throw new EndOfStreamException();
                done += read;
            }
        }
    }
}
