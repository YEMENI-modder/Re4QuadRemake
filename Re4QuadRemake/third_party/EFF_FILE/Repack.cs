using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.IO;
using SimpleEndianBinaryIO;

namespace EFF_SPLIT
{
    /// <summary>
    /// Writers of Table 5 (Effect TPL) and Table 10 (Effect Models) of an UHD .EFF, used by Join.WriteTable05 / WriteTable10.
    /// Adapted from the Repack of the EFF tool: same layout and same 16 byte alignment, but the TPL / BIN files come from memory
    /// (they were read from the .EFF when it was opened) instead of the "Effect TPL" / "Effect Models" folders.
    /// </summary>
    internal static class Repack
    {
        private const uint Alignment = 16u;   // UHD (PC); the GC/Wii layout (32) is not used by the editor

        /// <summary>Table 5: count, offsets (relative to the table), then every TPL aligned to 16 bytes.</summary>
        public static void WriteTable05(EndianBinaryWriter bw, byte[][] tplFiles)
        {
            uint offsetTable05 = (uint)bw.BaseStream.Position;
            uint iCount = tplFiles == null ? 0u : (uint)tplFiles.Length;

            bw.Write(iCount); // quantidade
            uint offsetToOffset = (uint)bw.BaseStream.Position; // endereço para o primeiro offset

            bw.Write(new byte[iCount * 4]); // área reservada para os offsets

            long dif = (Alignment - (bw.BaseStream.Position % Alignment)) % Alignment;
            bw.Write(new byte[dif]); // alinhamento

            uint nextOffset = (uint)bw.BaseStream.Position;

            for (int i = 0; i < iCount; i++)
            {
                bw.BaseStream.Position = offsetToOffset;
                bw.Write(nextOffset - offsetTable05);
                bw.BaseStream.Position = nextOffset;

                bw.Write(tplFiles[i] ?? new byte[0]);

                long aDif = (Alignment - (bw.BaseStream.Position % Alignment)) % Alignment;
                bw.Write(new byte[aDif]);

                nextOffset = (uint)bw.BaseStream.Position;
                offsetToOffset += 4;
            }
        }

        /// <summary>Table 10: count, offsets, then per model a 32 byte header (4, BIN offset, TPL offset) + BIN + TPL, each aligned to 16 bytes.</summary>
        public static void WriteTable10(EndianBinaryWriter bw, byte[][] binFiles, byte[][] tplFiles)
        {
            uint offsetTable10 = (uint)bw.BaseStream.Position;
            uint iCount = (binFiles == null || tplFiles == null) ? 0u : (uint)Math.Min(binFiles.Length, tplFiles.Length);

            bw.Write(iCount); // quantidade
            uint offsetToOffset = (uint)bw.BaseStream.Position; // endereço para o primeiro offset

            bw.Write(new byte[iCount * 4]); // área reservada para os offsets

            long dif = (Alignment - (bw.BaseStream.Position % Alignment)) % Alignment;
            bw.Write(new byte[dif]); // alinhamento

            uint nextOffset = (uint)bw.BaseStream.Position;

            for (int i = 0; i < iCount; i++)
            {
                bw.BaseStream.Position = offsetToOffset;
                bw.Write(nextOffset - offsetTable10);
                bw.BaseStream.Position = nextOffset;

                bw.Write(4u);               // sempre 0x04 (UHD)
                bw.Write(new byte[12]);
                bw.Write(new byte[16]);

                uint binOffset = (uint)bw.BaseStream.Position;
                bw.Write(binFiles[i] ?? new byte[0]);
                bw.Write(new byte[(Alignment - (bw.BaseStream.Position % Alignment)) % Alignment]);

                uint tplOffset = (uint)bw.BaseStream.Position;
                bw.Write(tplFiles[i] ?? new byte[0]);
                bw.Write(new byte[(Alignment - (bw.BaseStream.Position % Alignment)) % Alignment]);

                uint currentNextOffset = nextOffset;
                nextOffset = (uint)bw.BaseStream.Position;
                offsetToOffset += 4;

                // offset bin/tpl (relative to the start of this model entry)
                bw.BaseStream.Position = currentNextOffset + 4;
                bw.Write(binOffset - currentNextOffset);
                bw.Write(tplOffset - currentNextOffset);
                bw.BaseStream.Position = nextOffset;
            }
        }
    }
}
