using System;
using System.IO;

namespace RE4LFS
{
    /// <summary>
    /// Reads any part of a ".lfs" as if it was already unpacked, without writing anything to the disk. Every 64 KB chunk is
    /// compressed on its own, so only the chunks that hold the wanted bytes are unpacked. Owns the stream it is made from.
    /// </summary>
    public sealed class LfsStream : Stream
    {
        private const int KeptChunks = 4;

        private readonly Stream source;
        private readonly byte[] entries;
        private readonly long[] starts; // position of each chunk in the unpacked file, plus the end
        private readonly LzxDecoder decoder = new LzxDecoder();
        private readonly int[] keptIndex = { -1, -1, -1, -1 };
        private readonly byte[][] kept = new byte[KeptChunks][];
        private int nextKept;
        private long position;

        public LfsStream(Stream source)
        {
            this.source = source;
            entries = Lfs.ReadTable(source);
            int chunks = entries.Length / Lfs.ChunkEntrySize;
            starts = new long[chunks + 1];
            for (int i = 0; i < chunks; i++) starts[i + 1] = starts[i] + Lfs.UnpackedSize(entries, i);
        }

        public override long Length { get { return starts[starts.Length - 1]; } }
        public override long Position { get { return position; } set { position = value; } }
        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return true; } }
        public override bool CanWrite { get { return false; } }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int done = 0;
            while (done < count && position >= 0 && position < Length)
            {
                int chunk = Array.BinarySearch(starts, position);
                if (chunk < 0) chunk = ~chunk - 1;
                byte[] data = Chunk(chunk);
                int from = (int)(position - starts[chunk]);
                int n = Math.Min(count - done, (int)(starts[chunk + 1] - position));
                Buffer.BlockCopy(data, from, buffer, offset + done, n);
                done += n;
                position += n;
            }
            return done;
        }

        private byte[] Chunk(int index)
        {
            int slot = Array.IndexOf(keptIndex, index);
            if (slot >= 0) return kept[slot];

            slot = nextKept;
            nextKept = (nextKept + 1) % KeptChunks;
            keptIndex[slot] = -1; // stays free when the chunk is damaged
            if (kept[slot] == null) kept[slot] = new byte[Lfs.ChunkSize];
            Lfs.ReadChunk(source, entries, index, decoder, kept[slot]);
            keptIndex[slot] = index;
            return kept[slot];
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            return position = offset + (origin == SeekOrigin.Begin ? 0 : origin == SeekOrigin.Current ? position : Length);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) source.Dispose();
            base.Dispose(disposing);
        }

        public override void Flush() { }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
    }
}
