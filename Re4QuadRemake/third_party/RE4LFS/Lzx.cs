using System;
using System.IO;

namespace RE4LFS
{
    /// <summary>Tables shared by the LZX decoder and encoder (the "XMemCompress" flavour, 128 KB window).</summary>
    internal static class LzxTables
    {
        public const int FrameSize = 0x8000;
        public const int MinMatch = 2;
        public const int MaxMatch = 257;
        public const int LengthSymbols = 249;
        public const int PositionSlots = 34; // 128 KB window
        public const int MainSymbols = 256 + PositionSlots * 8;

        public const int BlockVerbatim = 1;
        public const int BlockAligned = 2;
        public const int BlockUncompressed = 3;

        public static readonly int[] ExtraBits = new int[PositionSlots];
        public static readonly int[] PositionBase = new int[PositionSlots];

        static LzxTables()
        {
            int position = 0;
            for (int i = 0; i < PositionSlots; i++)
            {
                ExtraBits[i] = i < 4 ? 0 : i / 2 - 1;
                PositionBase[i] = position;
                position += 1 << ExtraBits[i];
            }
        }
    }

    /// <summary>Huffman decoder: a direct table for the short codes, the canonical search for the long ones.</summary>
    internal sealed class HuffmanDecoder
    {
        private const int TableBits = 10;
        private const int MaxBits = 16;
        private readonly ushort[] table = new ushort[1 << TableBits];
        private readonly byte[] tableLength = new byte[1 << TableBits];
        private readonly int[] firstCode = new int[MaxBits + 2];
        private readonly int[] firstIndex = new int[MaxBits + 2];
        private readonly int[] count = new int[MaxBits + 2];
        private readonly ushort[] sorted;

        public HuffmanDecoder(int symbols) { sorted = new ushort[symbols]; }

        public void Build(byte[] lengths, int symbols)
        {
            Array.Clear(count, 0, count.Length);
            Array.Clear(tableLength, 0, tableLength.Length);
            for (int i = 0; i < symbols; i++) count[lengths[i]]++;
            count[0] = 0;

            int code = 0, index = 0;
            for (int bits = 1; bits <= MaxBits; bits++)
            {
                firstCode[bits] = code;
                firstIndex[bits] = index;
                code += count[bits];
                index += count[bits];
                if (code > 1 << bits) throw new InvalidDataException("LZX: invalid Huffman tree.");
                code <<= 1;
            }

            int[] next = new int[MaxBits + 1];
            for (int i = 0; i < symbols; i++)
            {
                int length = lengths[i];
                if (length == 0) continue;
                int order = next[length]++;
                sorted[firstIndex[length] + order] = (ushort)i;
                if (length > TableBits) continue;
                int start = (firstCode[length] + order) << (TableBits - length);
                int end = start + (1 << (TableBits - length));
                for (int t = start; t < end; t++) { table[t] = (ushort)i; tableLength[t] = (byte)length; }
            }
        }

        public int Decode(BitReader reader)
        {
            int peek = reader.Peek(MaxBits);
            int t = peek >> (MaxBits - TableBits);
            int length = tableLength[t];
            if (length != 0)
            {
                reader.Skip(length);
                return table[t];
            }
            for (int bits = TableBits + 1; bits <= MaxBits; bits++)
            {
                int offset = (peek >> (MaxBits - bits)) - firstCode[bits];
                if (offset >= 0 && offset < count[bits])
                {
                    reader.Skip(bits);
                    return sorted[firstIndex[bits] + offset];
                }
            }
            throw new InvalidDataException("LZX: invalid Huffman code.");
        }
    }

    /// <summary>LZX bit stream: little-endian 16 bit words, most significant bit first.</summary>
    internal sealed class BitReader
    {
        private byte[] data;
        private int position, end;
        private ulong buffer; // the valid bits are at the top
        private int available;

        public void Reset(byte[] source, int start, int length)
        {
            data = source; position = start; end = start + length;
            buffer = 0; available = 0;
        }

        private void Fill()
        {
            while (available <= 48)
            {
                // zeros past the end: the last code may be peeked with more bits than what is left
                uint word = 0;
                if (position < end) word = data[position];
                if (position + 1 < end) word |= (uint)data[position + 1] << 8;
                position += 2;
                buffer |= (ulong)word << (48 - available);
                available += 16;
            }
        }

        public int Peek(int bits)
        {
            if (available < bits) Fill();
            return (int)(buffer >> (64 - bits));
        }

        public void Skip(int bits)
        {
            buffer <<= bits;
            available -= bits;
        }

        public int Read(int bits)
        {
            if (bits == 0) return 0;
            int value = Peek(bits);
            Skip(bits);
            return value;
        }

        /// <summary>True when more bits were consumed than the source has.</summary>
        public bool Overrun { get { return position - available / 8 > end + 1; } }

        /// <summary>Start of an uncompressed block: drops 1 to 16 bits and returns the byte position.</summary>
        public int AlignToBytes()
        {
            int drop = available % 16;
            Skip1To16(drop == 0 ? 16 : drop);
            int bytePosition = position - available / 8;
            buffer = 0; available = 0;
            position = bytePosition;
            return bytePosition;
        }

        private void Skip1To16(int bits)
        {
            if (available < bits) Fill();
            Skip(bits);
        }

        public int BytePosition { get { return position; } set { position = value; buffer = 0; available = 0; } }
        public int End { get { return end; } }
    }

    /// <summary>
    /// Decoder of one XMemCompress buffer. Every buffer is independent; inside it the data is split in frames of
    /// 32 KB, each one with its compressed size in front, and the trees / offsets carry over from frame to frame.
    /// </summary>
    internal sealed class LzxDecoder
    {
        private readonly BitReader reader = new BitReader();
        private readonly byte[] mainLengths = new byte[LzxTables.MainSymbols];
        private readonly byte[] lengthLengths = new byte[LzxTables.LengthSymbols];
        private readonly byte[] alignedLengths = new byte[8];
        private readonly byte[] preLengths = new byte[20];
        private readonly HuffmanDecoder mainTree = new HuffmanDecoder(LzxTables.MainSymbols);
        private readonly HuffmanDecoder lengthTree = new HuffmanDecoder(LzxTables.LengthSymbols);
        private readonly HuffmanDecoder alignedTree = new HuffmanDecoder(8);
        private readonly HuffmanDecoder preTree = new HuffmanDecoder(20);

        private int r0, r1, r2;
        private int blockType, blockRemaining;
        private bool headerRead;
        private int translationSize;

        /// <summary>Decompresses source[start, length] in output (from index 0) and returns the number of bytes written.</summary>
        public int Decompress(byte[] source, int start, int length, byte[] output)
        {
            Array.Clear(mainLengths, 0, mainLengths.Length);
            Array.Clear(lengthLengths, 0, lengthLengths.Length);
            r0 = r1 = r2 = 1;
            blockType = 0; blockRemaining = 0;
            headerRead = false; translationSize = 0;

            int position = start, end = start + length, written = 0;
            while (position + 2 <= end && written < output.Length)
            {
                int frameOut = LzxTables.FrameSize, frameIn;
                if (source[position] == 0xFF)
                {
                    if (position + 5 > end) throw new InvalidDataException("LZX: truncated frame.");
                    frameOut = source[position + 1] << 8 | source[position + 2];
                    frameIn = source[position + 3] << 8 | source[position + 4];
                    position += 5;
                }
                else
                {
                    frameIn = source[position] << 8 | source[position + 1];
                    position += 2;
                }
                if (frameIn == 0 || frameOut == 0) break;
                if (position + frameIn > end) throw new InvalidDataException("LZX: truncated frame.");
                if (written + frameOut > output.Length) throw new InvalidDataException("LZX: more data than expected.");

                reader.Reset(source, position, frameIn);
                DecodeFrame(source, output, written, frameOut);
                if (translationSize != 0) UndoCallTranslation(output, written, frameOut);
                position += frameIn;
                written += frameOut;
            }
            return written;
        }

        private void DecodeFrame(byte[] source, byte[] output, int start, int size)
        {
            if (!headerRead)
            {
                headerRead = true;
                if (reader.Read(1) != 0) translationSize = reader.Read(16) << 16 | reader.Read(16);
            }

            int position = start, end = start + size;
            while (position < end)
            {
                if (blockRemaining == 0) ReadBlockHeader(source);

                int count = Math.Min(blockRemaining, end - position);
                if (blockType == LzxTables.BlockUncompressed)
                {
                    int from = reader.BytePosition;
                    if (from + count > reader.End) throw new InvalidDataException("LZX: truncated block.");
                    Buffer.BlockCopy(source, from, output, position, count);
                    reader.BytePosition = from + count;
                    position += count;
                    blockRemaining -= count;
                }
                else
                {
                    position = DecodeSymbols(output, position, count, end);
                }
                if (reader.Overrun) throw new InvalidDataException("LZX: truncated data.");
            }
        }

        private void ReadBlockHeader(byte[] source)
        {
            blockType = reader.Read(3);
            blockRemaining = reader.Read(16) << 8 | reader.Read(8);
            if (blockRemaining == 0) throw new InvalidDataException("LZX: empty block.");

            if (blockType == LzxTables.BlockUncompressed)
            {
                int p = reader.AlignToBytes();
                if (p + 12 > reader.End) throw new InvalidDataException("LZX: truncated block.");
                r0 = BitConverter.ToInt32(source, p);
                r1 = BitConverter.ToInt32(source, p + 4);
                r2 = BitConverter.ToInt32(source, p + 8);
                reader.BytePosition = p + 12;
                // unlike the LZX of .cab files, there is no padding byte after a block with an odd size
                return;
            }
            if (blockType != LzxTables.BlockVerbatim && blockType != LzxTables.BlockAligned)
                throw new InvalidDataException("LZX: unknown block type " + blockType + ".");

            if (blockType == LzxTables.BlockAligned)
            {
                for (int i = 0; i < 8; i++) alignedLengths[i] = (byte)reader.Read(3);
                alignedTree.Build(alignedLengths, 8);
            }
            ReadLengths(mainLengths, 0, 256);
            ReadLengths(mainLengths, 256, LzxTables.MainSymbols);
            mainTree.Build(mainLengths, LzxTables.MainSymbols);
            ReadLengths(lengthLengths, 0, LzxTables.LengthSymbols);
            lengthTree.Build(lengthLengths, LzxTables.LengthSymbols);
        }

        private void ReadLengths(byte[] lengths, int first, int last)
        {
            for (int i = 0; i < 20; i++) preLengths[i] = (byte)reader.Read(4);
            preTree.Build(preLengths, 20);

            int position = first;
            while (position < last)
            {
                int code = preTree.Decode(reader);
                int run; byte value;
                if (code == 17) { run = reader.Read(4) + 4; value = 0; }
                else if (code == 18) { run = reader.Read(5) + 20; value = 0; }
                else if (code == 19)
                {
                    run = reader.Read(1) + 4;
                    code = preTree.Decode(reader);
                    if (code > 16) throw new InvalidDataException("LZX: invalid tree.");
                    value = (byte)((lengths[position] - code + 17) % 17);
                }
                else { run = 1; value = (byte)((lengths[position] - code + 17) % 17); }

                if (position + run > last) throw new InvalidDataException("LZX: invalid tree.");
                while (run-- > 0) lengths[position++] = value;
            }
        }

        private int DecodeSymbols(byte[] output, int position, int count, int frameEnd)
        {
            int stop = position + count;
            int started = position;
            while (position < stop)
            {
                int symbol = mainTree.Decode(reader);
                if (symbol < 256) { output[position++] = (byte)symbol; continue; }

                symbol -= 256;
                int length = symbol & 7;
                if (length == 7) length += lengthTree.Decode(reader);
                length += LzxTables.MinMatch;

                int slot = symbol >> 3, offset;
                if (slot == 0) offset = r0;
                else if (slot == 1) { offset = r1; r1 = r0; r0 = offset; }
                else if (slot == 2) { offset = r2; r2 = r0; r0 = offset; }
                else
                {
                    int extra = LzxTables.ExtraBits[slot];
                    offset = LzxTables.PositionBase[slot] - 2;
                    if (blockType == LzxTables.BlockAligned && extra >= 3)
                    {
                        offset += reader.Read(extra - 3) << 3;
                        offset += alignedTree.Decode(reader);
                    }
                    else offset += reader.Read(extra);
                    r2 = r1; r1 = r0; r0 = offset;
                }

                if (offset <= 0 || offset > position || position + length > frameEnd)
                    throw new InvalidDataException("LZX: invalid match.");
                for (int i = 0; i < length; i++, position++) output[position] = output[position - offset];
            }
            blockRemaining -= position - started;
            if (blockRemaining < 0) throw new InvalidDataException("LZX: invalid match.");
            return position;
        }

        /// <summary>Reverts the x86 CALL (E8) translation, used only when the stream header asks for it.</summary>
        private void UndoCallTranslation(byte[] output, int start, int size)
        {
            if (size <= 10) return;
            int end = start + size - 10;
            for (int i = start; i < end; i++)
            {
                if (output[i] != 0xE8) continue;
                int value = BitConverter.ToInt32(output, i + 1);
                if (value >= -i && value < translationSize)
                {
                    int relative = value >= 0 ? value - i : value + translationSize;
                    output[i + 1] = (byte)relative;
                    output[i + 2] = (byte)(relative >> 8);
                    output[i + 3] = (byte)(relative >> 16);
                    output[i + 4] = (byte)(relative >> 24);
                }
                i += 4;
            }
        }
    }
}
