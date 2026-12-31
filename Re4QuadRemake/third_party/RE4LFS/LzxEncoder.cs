using System;
using System.Collections.Generic;

namespace RE4LFS
{
    /// <summary>
    /// Encoder for one XMemCompress buffer (up to 64 KB). One verbatim block per 32 KB frame, hash chains with
    /// lazy matching. A match never crosses a frame, as the format requires.
    /// </summary>
    internal sealed class LzxEncoder
    {
        private const int HashSize = 1 << 15;
        private const int MaxChain = 96;
        private const int MaxFrameBytes = 0x7FFF;
        private const int EndMarkSize = 5; // five zeros: XMemDecompress keeps reading frames until it finds them

        private readonly int[] head = new int[HashSize];
        private readonly int[] previous = new int[0x10000];
        private readonly byte[] mainLengths = new byte[LzxTables.MainSymbols];
        private readonly byte[] lengthLengths = new byte[LzxTables.LengthSymbols];
        private readonly BitWriter writer = new BitWriter();

        // one entry per symbol: literal, or match (main symbol, length symbol or -1, slot, extra bits)
        private readonly int[] tokenMain = new int[LzxTables.FrameSize];
        private readonly int[] tokenLength = new int[LzxTables.FrameSize];
        private readonly int[] tokenExtra = new int[LzxTables.FrameSize];

        /// <summary>Returns the size written in output, or -1 when the data does not get smaller.</summary>
        public int Compress(byte[] data, int size, byte[] output)
        {
            for (int i = 0; i < head.Length; i++) head[i] = -1;
            Array.Clear(mainLengths, 0, mainLengths.Length);
            Array.Clear(lengthLengths, 0, lengthLengths.Length);
            int[] recent = { 1, 1, 1 };

            int written = 0;
            for (int start = 0; start < size; start += LzxTables.FrameSize)
            {
                int frame = Math.Min(LzxTables.FrameSize, size - start);
                writer.Reset();
                if (start == 0) writer.Write(0, 1); // no E8 translation
                WriteBlock(data, start, frame, recent);
                byte[] bits = writer.Finish();

                bool full = frame == LzxTables.FrameSize;
                int headerSize = full ? 2 : 5;
                if (bits.Length > MaxFrameBytes || written + headerSize + bits.Length + EndMarkSize >= Math.Min(size, output.Length)) return -1;
                if (!full)
                {
                    output[written++] = 0xFF;
                    output[written++] = (byte)(frame >> 8);
                    output[written++] = (byte)frame;
                }
                output[written++] = (byte)(bits.Length >> 8);
                output[written++] = (byte)bits.Length;
                Buffer.BlockCopy(bits, 0, output, written, bits.Length);
                written += bits.Length;
            }
            for (int i = 0; i < EndMarkSize; i++) output[written++] = 0;
            return written;
        }

        private void WriteBlock(byte[] data, int start, int size, int[] recent)
        {
            int[] mainCount = new int[LzxTables.MainSymbols];
            int[] lengthCount = new int[LzxTables.LengthSymbols];
            int tokens = FindTokens(data, start, size, recent, mainCount, lengthCount);

            byte[] newMain = Huffman.Lengths(mainCount, 16);
            byte[] newLength = Huffman.Lengths(lengthCount, 16);

            writer.Write(LzxTables.BlockVerbatim, 3);
            writer.Write(size >> 8, 16);
            writer.Write(size & 0xFF, 8);
            WriteLengths(mainLengths, newMain, 0, 256);
            WriteLengths(mainLengths, newMain, 256, LzxTables.MainSymbols);
            WriteLengths(lengthLengths, newLength, 0, LzxTables.LengthSymbols);
            Buffer.BlockCopy(newMain, 0, mainLengths, 0, newMain.Length);
            Buffer.BlockCopy(newLength, 0, lengthLengths, 0, newLength.Length);

            int[] mainCodes = Huffman.Codes(newMain);
            int[] lengthCodes = Huffman.Codes(newLength);
            for (int i = 0; i < tokens; i++)
            {
                int symbol = tokenMain[i];
                writer.Write(mainCodes[symbol], newMain[symbol]);
                if (symbol < 256) continue;
                if (tokenLength[i] >= 0) writer.Write(lengthCodes[tokenLength[i]], newLength[tokenLength[i]]);
                writer.Write(tokenExtra[i], LzxTables.ExtraBits[(symbol - 256) >> 3]);
            }
        }

        private int FindTokens(byte[] data, int start, int size, int[] recent, int[] mainCount, int[] lengthCount)
        {
            int end = start + size, position = start, tokens = 0;
            int heldLength = 0, heldOffset = 0;
            bool held = false; // the match of "position" was already searched by the lazy step
            while (position < end)
            {
                int length, offset;
                if (held) { length = heldLength; offset = heldOffset; held = false; }
                else FindMatch(data, position, end, recent, out length, out offset);

                if (length >= LzxTables.MinMatch && length < 64 && position + 1 < end)
                {
                    Insert(data, position, end);
                    FindMatch(data, position + 1, end, recent, out heldLength, out heldOffset);
                    if (heldLength > length + 1)
                    {
                        held = true;
                        tokenMain[tokens++] = data[position];
                        mainCount[data[position]]++;
                        position++;
                        continue;
                    }
                }
                else Insert(data, position, end);

                if (length < LzxTables.MinMatch)
                {
                    tokenMain[tokens++] = data[position];
                    mainCount[data[position]]++;
                    position++;
                    continue;
                }

                AddMatch(tokens++, length, offset, recent, mainCount, lengthCount);
                for (int i = 1; i < length; i++) Insert(data, position + i, end);
                position += length;
            }
            return tokens;
        }

        private void AddMatch(int token, int length, int offset, int[] recent, int[] mainCount, int[] lengthCount)
        {
            int slot, extra = 0;
            if (offset == recent[0]) slot = 0;
            else if (offset == recent[1]) { slot = 1; recent[1] = recent[0]; recent[0] = offset; }
            else if (offset == recent[2]) { slot = 2; recent[2] = recent[0]; recent[0] = offset; }
            else
            {
                int formatted = offset + 2;
                slot = 3;
                while (slot + 1 < LzxTables.PositionSlots && LzxTables.PositionBase[slot + 1] <= formatted) slot++;
                extra = formatted - LzxTables.PositionBase[slot];
                recent[2] = recent[1]; recent[1] = recent[0]; recent[0] = offset;
            }

            int lengthHeader = Math.Min(length - LzxTables.MinMatch, 7);
            tokenMain[token] = 256 + (slot << 3) + lengthHeader;
            tokenExtra[token] = extra;
            tokenLength[token] = lengthHeader == 7 ? length - LzxTables.MinMatch - 7 : -1;
            mainCount[tokenMain[token]]++;
            if (tokenLength[token] >= 0) lengthCount[tokenLength[token]]++;
        }

        private static int Hash(byte[] data, int position)
        {
            return ((data[position] << 10) ^ (data[position + 1] << 5) ^ data[position + 2]) & (HashSize - 1);
        }

        private void Insert(byte[] data, int position, int end)
        {
            if (position + 2 >= end) return;
            int hash = Hash(data, position);
            previous[position] = head[hash];
            head[hash] = position;
        }

        private void FindMatch(byte[] data, int position, int end, int[] recent, out int bestLength, out int bestOffset)
        {
            bestLength = 0; bestOffset = 0;
            int limit = Math.Min(LzxTables.MaxMatch, end - position);
            if (limit < LzxTables.MinMatch) return;

            // the three last offsets cost no extra bits: they win unless another match is clearly longer
            for (int i = 0; i < 3; i++)
            {
                int offset = recent[i];
                if (offset > position) continue;
                int length = MatchLength(data, position, offset, limit);
                if (length > bestLength) { bestLength = length; bestOffset = offset; }
            }
            if (bestLength < LzxTables.MinMatch) { bestLength = 0; bestOffset = 0; }
            if (bestLength == limit || position + 2 >= end) return;

            int needed = bestLength == 0 ? 3 : bestLength + 2;
            int chain = MaxChain;
            for (int candidate = head[Hash(data, position)]; candidate >= 0 && chain-- > 0; candidate = previous[candidate])
            {
                if (candidate >= position) continue;
                int length = MatchLength(data, position, position - candidate, limit);
                if (length < needed) continue;
                if (length == 3 && position - candidate > 0x1000) continue; // costs more than three literals
                bestLength = length; bestOffset = position - candidate;
                needed = length + 1;
                if (length == limit) return;
            }
        }

        private static int MatchLength(byte[] data, int position, int offset, int limit)
        {
            int length = 0;
            while (length < limit && data[position + length] == data[position + length - offset]) length++;
            return length;
        }

        /// <summary>Writes the code lengths as differences against the previous block, with run lengths for the zeros.</summary>
        private void WriteLengths(byte[] old, byte[] lengths, int first, int last)
        {
            List<int> codes = new List<int>(), extra = new List<int>();
            int[] count = new int[20];
            for (int i = first; i < last;)
            {
                int run = 1;
                while (i + run < last && lengths[i + run] == lengths[i]) run++;
                if (lengths[i] == 0 && run >= 20)
                {
                    run = Math.Min(run, 51);
                    codes.Add(18); extra.Add(run - 20);
                }
                else if (lengths[i] == 0 && run >= 4)
                {
                    run = Math.Min(run, 19);
                    codes.Add(17); extra.Add(run - 4);
                }
                else
                {
                    run = 1;
                    codes.Add((old[i] - lengths[i] + 17) % 17); extra.Add(0);
                }
                count[codes[codes.Count - 1]]++;
                i += run;
            }

            byte[] preLengths = Huffman.Lengths(count, 15);
            int[] preCodes = Huffman.Codes(preLengths);
            for (int i = 0; i < 20; i++) writer.Write(preLengths[i], 4);
            for (int i = 0; i < codes.Count; i++)
            {
                writer.Write(preCodes[codes[i]], preLengths[codes[i]]);
                if (codes[i] == 17) writer.Write(extra[i], 4);
                else if (codes[i] == 18) writer.Write(extra[i], 5);
            }
        }
    }

    internal sealed class BitWriter
    {
        private readonly List<byte> bytes = new List<byte>(LzxTables.FrameSize);
        private uint buffer;
        private int used;

        public void Reset() { bytes.Clear(); buffer = 0; used = 0; }

        public void Write(int value, int bits)
        {
            for (int left = bits; left > 0;)
            {
                int take = Math.Min(left, 16 - used);
                left -= take;
                buffer = buffer << take | (uint)(value >> left) & ((1u << take) - 1);
                used += take;
                if (used == 16) { bytes.Add((byte)buffer); bytes.Add((byte)(buffer >> 8)); buffer = 0; used = 0; }
            }
        }

        public byte[] Finish()
        {
            if (used > 0) Write(0, 16 - used);
            return bytes.ToArray();
        }
    }

    internal static class Huffman
    {
        /// <summary>Code lengths for the symbols that are used, never longer than maxBits and always a complete tree.</summary>
        public static byte[] Lengths(int[] count, int maxBits)
        {
            byte[] lengths = new byte[count.Length];
            List<int> symbols = new List<int>();
            for (int i = 0; i < count.Length; i++) if (count[i] > 0) symbols.Add(i);
            if (symbols.Count == 0) return lengths;
            if (symbols.Count == 1)
            {
                // a tree with a single code is not complete: give the other half to a symbol that is never written
                lengths[symbols[0]] = 1;
                lengths[symbols[0] == 0 ? 1 : 0] = 1;
                return lengths;
            }

            int[] weights = new int[symbols.Count];
            for (int i = 0; i < weights.Length; i++) weights[i] = count[symbols[i]];
            while (true)
            {
                int[] depth = Depths(weights);
                int longest = 0;
                foreach (int d in depth) longest = Math.Max(longest, d);
                if (longest <= maxBits)
                {
                    for (int i = 0; i < depth.Length; i++) lengths[symbols[i]] = (byte)depth[i];
                    return lengths;
                }
                // flatten the weights until the longest code fits
                for (int i = 0; i < weights.Length; i++) weights[i] = weights[i] / 2 + 1;
            }
        }

        private static int[] Depths(int[] weights)
        {
            int leaves = weights.Length;
            int[] order = new int[leaves];
            for (int i = 0; i < leaves; i++) order[i] = i;
            int[] keys = (int[])weights.Clone();
            Array.Sort(keys, order);

            // two queue Huffman: the sorted leaves and the merged nodes, which come out already sorted
            long[] weight = new long[leaves * 2 - 1];
            int[] parent = new int[leaves * 2 - 1];
            for (int i = 0; i < leaves; i++) weight[i] = keys[i];
            int leaf = 0, node = leaves;
            for (int created = leaves; created < weight.Length; created++)
            {
                for (int side = 0; side < 2; side++)
                {
                    int pick = leaf < leaves && (node >= created || weight[leaf] <= weight[node]) ? leaf++ : node++;
                    weight[created] += weight[pick];
                    parent[pick] = created;
                }
            }

            int[] nodeDepth = new int[weight.Length];
            int[] result = new int[leaves];
            for (int i = weight.Length - 2; i >= 0; i--) nodeDepth[i] = nodeDepth[parent[i]] + 1;
            for (int i = 0; i < leaves; i++) result[order[i]] = nodeDepth[i];
            return result;
        }

        public static int[] Codes(byte[] lengths)
        {
            int[] codes = new int[lengths.Length];
            int code = 0;
            for (int bits = 1; bits <= 16; bits++)
            {
                for (int i = 0; i < lengths.Length; i++) if (lengths[i] == bits) codes[i] = code++;
                code <<= 1;
            }
            return codes;
        }
    }
}
