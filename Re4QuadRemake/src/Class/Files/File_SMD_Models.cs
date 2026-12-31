using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Map;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>One entry of the TPL: which image of which .pack a material uses.</summary>
    public sealed class SmdTexture
    {
        public const uint FormatDiffuse = 0x0E, FormatOpacity = 0x00, FormatBump = 0x03, FormatSpecular = 0x06;

        public ushort Width = 1, Height = 1;
        public uint Format = FormatDiffuse;
        /// <summary>Wrap S / T, filters, LOD (24 bytes, kept as they are).</summary>
        public byte[] Options = { 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        public uint PackId, ImageId;

        public SmdTexture Clone() { var t = (SmdTexture)MemberwiseClone(); t.Options = (byte[])Options.Clone(); return t; }
        public override string ToString() { return PackId.ToString("X8") + "/" + ImageId.ToString("D4"); }
    }

    /// <summary>One BIN of the file. The bytes are never changed, only replaced: everything that is built from them is kept by the array.</summary>
    public sealed class SmdModel
    {
        public byte[] Bin;
    }

    // The models (BIN) and textures (TPL) of the SMD. While they are only looked at, the file is saved with its original bytes;
    // the first change of a model makes the file be written completely new.
    public partial class File_SMD_Group
    {
        /// <summary>
        /// The game reads the number of a model from one byte, and FF means "none". Textures: commonModelTrans (bio4.exe 1.0.6) puts
        /// those of the map and those of the shared SMD into one array of 248 places without a check. What is behind it is the
        /// pointer to the vertices of the frame, so one more texture crashes the game. Numbers from F8 on mean something else.
        /// </summary>
        public const int MaxModels = 255, MaxTextures = 248;

        /// <summary>SMX ID of an object that has no SMX entry and that the code of the room does not look for.</summary>
        public const byte NoSmx = 0xFE;

        public const int OffBin = 0x24, OffTpl = 0x25, OffMotion = 0x26, OffSmx = 0x27, OffType = 0x44;
        public const byte TypeScripted = 0x01, TypeChain = 0x04, TypeShared = 0x10, TypeSharedMotion = 0x40;

        public List<SmdModel> Models { get; } = new List<SmdModel>();
        /// <summary>Nearly every file has one list; a line can choose another one (+0x25).</summary>
        public List<List<SmdTexture>> TextureLists { get; } = new List<List<SmdTexture>>();
        /// <summary>A model or a texture changed: the file is written completely new.</summary>
        public bool ModelsChanged;
        /// <summary>Goes up when a texture list changed.</summary>
        public int TextureRevision { get { int n = 0; unchecked { foreach (SmdTexture t in TextureLists.SelectMany(l => l)) n = n * 31 + (int)(t.PackId * 7 + t.ImageId); } return n; } }
        /// <summary>Pack for new textures of a map that has none yet.</summary>
        public uint NewPackId = TexturePack.RoomPrefix;

        public byte GetModelNumber(ushort id) { return GetByte(id, OffBin); }
        public bool IsShared(ushort id) { return (GetByte(id, OffType) & TypeShared) != 0; }
        /// <summary>Moved by the program of the game (doors, chests...): the room crashes when it is missing.</summary>
        public bool IsScripted(ushort id) { return (GetByte(id, OffType) & TypeScripted) != 0; }

        public SmdModel GetModel(ushort id)
        {
            int n = GetModelNumber(id);
            return IsShared(id) || !Lines.ContainsKey(id) || n >= Models.Count ? null : Models[n];
        }

        public List<SmdTexture> GetTextures(ushort id)
        {
            int n = GetByte(id, OffTpl);
            return n < TextureLists.Count ? TextureLists[n] : new List<SmdTexture>();
        }

        /// <summary>The file ends too early or a list cannot be read: writing it new would lose the rest.</summary>
        public bool Damaged { get; private set; }

        /// <summary>Animations are only kept in place: such a file cannot be written new.</summary>
        public bool HasMotions { get { return Header[0] >= 0x20 && Lines.Values.Any(l => l[OffMotion] != 0xFF && (l[OffType] & TypeSharedMotion) == 0); } }

        /// <summary>The motion (.fcv) of a line, up to the end of the file. Null when it has none or uses the ones all rooms share.</summary>
        public byte[] GetMotion(ushort id)
        {
            int n = GetByte(id, OffMotion);
            if (n == 0xFF || (GetByte(id, OffType) & TypeSharedMotion) != 0 || Header[0] < 0x20 && n == 0) return null;
            // the header still has the offsets of the file as it was read
            long tail = LinesStart + (long)LayoutCount * EntrySize + PadLength;
            long table = BitConverter.ToUInt32(Header, 0x0C) - tail;
            if (table < 0 || table + n * 4L + 4 > Tail.Length) return null;
            long at = table + BitConverter.ToUInt32(Tail, (int)(table + n * 4L));
            if (at <= table || at + 8 > Tail.Length) return null;
            return Tail.Skip((int)at).ToArray();
        }

        public uint MainPackId
        {
            get
            {
                var packs = TextureLists.SelectMany(l => l).GroupBy(t => t.PackId).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
                foreach (uint p in packs) if (p >> 24 == 0x44) return p;
                return packs.Count == 0 ? NewPackId : packs[0];
            }
        }

        public static File_SMD_Group NewFile(uint packId)
        {
            var g = new File_SMD_Group { NewPackId = packId, ModelsChanged = true };
            g.Header[0] = 0x40;
            g.TextureLists.Add(new List<SmdTexture>());
            return g;
        }

        #region read

        private void ReadModels(byte[] all)
        {
            uint binTable = BitConverter.ToUInt32(all, 4), tplTable = BitConverter.ToUInt32(all, 8);
            int lists = 1;
            foreach (byte[] line in Lines.Values) if ((line[OffType] & TypeShared) == 0 && line[OffTpl] != 0xFF) lists = Math.Max(lists, line[OffTpl] + 1);

            var starts = new List<long>();
            long tableEnd = tplTable > binTable ? (long)tplTable : all.Length;
            for (int i = 0; i < MaxModels; i++)
            {
                long at = binTable + i * 4L;
                if (at + 4 > tableEnd || at + 4 > all.Length) break;
                uint offset = BitConverter.ToUInt32(all, (int)at);
                if (offset == 0 || binTable + (long)offset + 0x40 > all.Length) break;
                starts.Add(binTable + (long)offset);
                tableEnd = Math.Min(tableEnd, starts[i] > at ? starts[i] : tableEnd);
            }

            var tplStarts = new List<long>();
            for (int i = 0; i < lists; i++)
            {
                long at = tplTable + i * 4L;
                long start = at + 4 > all.Length ? all.Length : tplTable + (long)BitConverter.ToUInt32(all, (int)at);
                tplStarts.Add(start);
                bool good;
                TextureLists.Add(ReadTextures(all, start, out good));
                Damaged |= !good;
            }

            List<long> borders = starts.Concat(tplStarts).Concat(new[] { (long)tplTable, (long)all.Length }).Distinct().OrderBy(x => x).ToList();
            foreach (long start in starts)
            {
                int end;
                SmdMesh mesh = SmdMesh.Decode(all, (int)start, out end);
                if (mesh == null || end < 0) end = (int)borders.First(b => b > start);
                Damaged |= mesh == null;
                byte[] bin = new byte[end - start];
                Array.Copy(all, start, bin, 0, bin.Length);
                Models.Add(new SmdModel { Bin = bin });
            }
        }

        private static List<SmdTexture> ReadTextures(byte[] all, long start, out bool good)
        {
            var list = new List<SmdTexture>();
            good = false;
            try
            {
                Func<long, uint> u32 = at => BitConverter.ToUInt32(all, checked((int)(start + at)));
                uint magic = start + 12 > all.Length ? 0 : u32(0);
                if (magic != 0x78563412 && magic != 0x12345678) return list;
                uint count = u32(4), table = u32(8);
                for (uint i = 0; i < count && i < 4096; i++)
                {
                    long info = u32(table + i * 8), at = start + info;
                    var t = new SmdTexture { Height = BitConverter.ToUInt16(all, checked((int)at)), Width = BitConverter.ToUInt16(all, checked((int)at + 2)), Format = u32(info + 4) };
                    uint reference = u32(info + 8);
                    Array.Copy(all, at + 12, t.Options, 0, 24);
                    t.PackId = u32(reference); t.ImageId = u32(reference + 4);
                    list.Add(t);
                }
                good = true;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OverflowException) { }
            return list;
        }

        #endregion

        #region write

        private static void Pad16(Stream s) { while (s.Position % 16 != 0) s.WriteByte(0); }

        /// <summary>Header, lines, table and models, table and texture lists. Everything that nothing points at is left out.</summary>
        private void SaveNew(Stream stream, ushort[] ids)
        {
            var s = new MemoryStream(); // offsets are filled in afterwards
            var w = new BinaryWriter(s);
            w.Write(Header, 0, HeaderSize);
            w.Write(PreLines);
            foreach (ushort id in ids) w.Write(Lines[id], 0, EntrySize);
            Pad16(s);

            long bins = s.Position;
            w.Write(new byte[Math.Max(16, (Models.Count * 4 + 15) / 16 * 16)]);
            var offsets = new List<uint>();
            foreach (SmdModel model in Models)
            {
                offsets.Add((uint)(s.Position - bins));
                w.Write(model.Bin);
                Pad16(s);
            }

            long tpls = s.Position;
            w.Write(new byte[Math.Max(16, (TextureLists.Count * 4 + 15) / 16 * 16)]);
            var tplOffsets = new List<uint>();
            foreach (List<SmdTexture> list in TextureLists)
            {
                tplOffsets.Add((uint)(s.Position - tpls));
                WriteTextures(w, list);
                Pad16(s);
            }

            long end = s.Position;
            s.Position = 2; w.Write((ushort)ids.Length); w.Write((uint)bins); w.Write((uint)tpls); w.Write((uint)end);
            s.Position = bins; foreach (uint o in offsets) w.Write(o);
            s.Position = tpls; foreach (uint o in tplOffsets) w.Write(o);
            s.Position = 0;
            s.CopyTo(stream);
        }

        private static void WriteTextures(BinaryWriter w, List<SmdTexture> list)
        {
            w.Write(0x78563412u); w.Write((uint)list.Count); w.Write(12u);
            uint info = 12 + 8u * (uint)list.Count, reference = info + 36u * (uint)list.Count;
            for (int i = 0; i < list.Count; i++) { w.Write(info + 36u * (uint)i); w.Write(0u); }
            for (int i = 0; i < list.Count; i++)
            {
                SmdTexture t = list[i];
                w.Write(t.Height); w.Write(t.Width); w.Write(t.Format); w.Write(reference + 8u * (uint)i); w.Write(t.Options, 0, 24);
            }
            foreach (SmdTexture t in list) { w.Write(t.PackId); w.Write(t.ImageId); }
        }

        #endregion
    }
}
