using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>One OSD ("Discard Items") block.</summary>
    public class OsdEntry
    {
        public const int MaxItems = 16;
        public const int MaxSf = 16;

        public const int KindNone = 0, KindDisc = 1, KindGive = 2, KindTrade = 3;

        /// <summary>Header: 0 = 00 00 00 00, 1 = "Disc" (take items), 2 = "Give" (give items), 3 = "Trade" (take then give; OSD V2/V3, hidden feature)</summary>
        public byte Kind;
        /// <summary>true = block has the "Disc" header (classic meaning of the old TRUE/FALSE switch)</summary>
        public bool Active { get { return Kind != KindNone; } set { Kind = value ? (byte)KindDisc : (byte)KindNone; } }

        public class TradeItem { public byte Id; public ushort Qty = 0xFFFF; }
        public class Trade
        {
            public List<TradeItem> Required = new List<TradeItem>();
            public List<TradeItem> Give = new List<TradeItem>();
            public Trade Clone()
            {
                Trade t = new Trade();
                foreach (var i in Required) t.Required.Add(new TradeItem { Id = i.Id, Qty = i.Qty });
                foreach (var i in Give) t.Give.Add(new TradeItem { Id = i.Id, Qty = i.Qty });
                return t;
            }
        }
        /// <summary>Kind = Trade only. Only the first trade is executed by the patch; the others are kept and saved.</summary>
        public List<Trade> Trades = new List<Trade>();

        public bool IsEmpty { get { return Aev == 0 && Items.Count == 0 && Trades.Count == 0; } }
        public byte Aev;
        public List<ushort> Items = new List<ushort>();
        public List<ushort> Quantities = new List<ushort>();
        public List<byte> Success = new List<byte>();
        public List<byte> Fail = new List<byte>();

        public OsdEntry Clone()
        {
            return new OsdEntry
            {
                Kind = Kind, Aev = Aev,
                Items = new List<ushort>(Items), Quantities = new List<ushort>(Quantities),
                Success = new List<byte>(Success), Fail = new List<byte>(Fail),
                Trades = Trades.Select(t => t.Clone()).ToList()
            };
        }

        /// <summary>Keeps the lists consistent: quantities same count as items, success/fail same count.</summary>
        public void Normalize()
        {
            while (Trades.Count > 16) Trades.RemoveAt(Trades.Count - 1);
            foreach (Trade t in Trades)
            {
                while (t.Required.Count > MaxItems) t.Required.RemoveAt(t.Required.Count - 1);
                while (t.Give.Count > MaxItems) t.Give.RemoveAt(t.Give.Count - 1);
            }
            while (Items.Count > MaxItems) Items.RemoveAt(Items.Count - 1);
            while (Quantities.Count > Items.Count) Quantities.RemoveAt(Quantities.Count - 1);
            while (Quantities.Count < Items.Count) Quantities.Add(0xFFFF);
            while (Success.Count > MaxSf) Success.RemoveAt(Success.Count - 1);
            while (Fail.Count > MaxSf) Fail.RemoveAt(Fail.Count - 1);
            int n = Math.Max(Success.Count, Fail.Count);
            while (Success.Count < n) Success.Add(0xFF);
            while (Fail.Count < n) Fail.Add(0xFF);
        }

        /// <summary>The opposite of ToBytes: one block with its header. Null when it is damaged.</summary>
        public static OsdEntry FromBytes(byte[] b)
        {
            return b == null ? null : File_OSD_Group.ReadSingle(b);
        }

        public byte[] ToBytes()
        {
            Normalize();
            List<byte> b = new List<byte>();
            switch (Kind)
            {
                case KindDisc: b.AddRange(File_OSD_Group.Magic); break;
                case KindGive: b.AddRange(System.Text.Encoding.ASCII.GetBytes("Give")); break;
                case KindTrade: b.AddRange(System.Text.Encoding.ASCII.GetBytes("Trade")); break;
                default: b.AddRange(new byte[4]); break;
            }
            b.Add(Aev);
            if (Kind == KindTrade)
            {
                b.Add((byte)Trades.Count);
                foreach (Trade t in Trades)
                {
                    b.Add((byte)t.Required.Count);
                    foreach (var i in t.Required) { b.Add(i.Id); b.Add((byte)(i.Qty & 0xFF)); b.Add((byte)(i.Qty >> 8)); }
                    b.Add((byte)t.Give.Count);
                    foreach (var i in t.Give) { b.Add(i.Id); b.Add((byte)(i.Qty & 0xFF)); b.Add((byte)(i.Qty >> 8)); }
                }
            }
            else
            {
                b.Add((byte)Items.Count);
                for (int i = 0; i < Items.Count; i++)
                {
                    b.Add((byte)(Items[i] & 0xFF)); b.Add((byte)(Items[i] >> 8));
                    b.Add((byte)(Quantities[i] & 0xFF)); b.Add((byte)(Quantities[i] >> 8));
                }
            }
            b.Add((byte)Success.Count);
            b.AddRange(Success);
            b.AddRange(Fail);
            return b.ToArray();
        }
    }

    /// <summary>
    /// OSD = "Discard Items" file. Blocks: [header 4 bytes: "Disc" (active) or 00 00 00 00] [AEV u8] [item count u8]
    /// [item u16, quantity u16]* [success/fail count u8] [success AEV u8]* [fail AEV u8]*; optional CD CD CD CD footer.
    /// The reader follows the Python tool (OSD EDITOR) exactly.
    /// </summary>
    public class File_OSD_Group
    {
        public static readonly byte[] Magic = { 0x44, 0x69, 0x73, 0x63 };   // "Disc"
        public static readonly byte[] Footer = { 0xCD, 0xCD, 0xCD, 0xCD };

        public Dictionary<ushort, OsdEntry> Lines { get; } = new Dictionary<ushort, OsdEntry>();
        public ushort IdForNewLine = 0;
        public bool HasFooter = false;

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_OSD_Group()
        {
            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeText;
            DisplayMethods.GetNodeColor = GetNodeColor;

            MoveMethods = Utils.GetMoveMethodNull();

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewLineID;
            ChangeAmountMethods.RemoveLineID = RemoveLineID;
        }

        // ===== parsing (port of _osd_read_block / _osd_parse_file) =====

        private static List<OsdEntry.TradeItem> ReadTradeItems(byte[] d, ref int pos)
        {
            int n = d[pos]; pos++;
            var list = new List<OsdEntry.TradeItem>();
            for (int i = 0; i < n; i++)
            {
                list.Add(new OsdEntry.TradeItem { Id = d[pos], Qty = BitConverter.ToUInt16(d, pos + 1) });
                pos += 3;
            }
            return list;
        }

        private static bool ReadBlock(byte[] d, int pos, out OsdEntry e, out int end, bool trade = false)
        {
            e = null; end = pos;
            try
            {
                OsdEntry r = new OsdEntry();
                r.Aev = d[pos]; pos++;
                if (trade)
                {
                    int tc = d[pos]; pos++;
                    for (int t = 0; t < tc; t++)
                    {
                        var tr = new OsdEntry.Trade();
                        tr.Required = ReadTradeItems(d, ref pos);
                        tr.Give = ReadTradeItems(d, ref pos);
                        r.Trades.Add(tr);
                    }
                }
                else
                {
                    int n = d[pos]; pos++;
                    for (int i = 0; i < n; i++)
                    {
                        r.Items.Add(BitConverter.ToUInt16(d, pos)); pos += 2;
                        r.Quantities.Add(BitConverter.ToUInt16(d, pos)); pos += 2;
                    }
                }
                int nsf = d[pos]; pos++;
                if (pos + 2 * nsf > d.Length) return false;
                for (int i = 0; i < nsf; i++) r.Success.Add(d[pos + i]);
                pos += nsf;
                for (int i = 0; i < nsf; i++) r.Fail.Add(d[pos + i]);
                pos += nsf;
                e = r; end = pos;
                return true;
            }
            catch (Exception) { return false; }
        }

        /// <summary>Reads one block written by OsdEntry.ToBytes; unlike the file reader it also accepts blocks without header word.</summary>
        internal static OsdEntry ReadSingle(byte[] d)
        {
            byte kind = OsdEntry.KindNone;
            int start = 4;
            if (Is(d, 0, "disc")) kind = OsdEntry.KindDisc;
            else if (Is(d, 0, "give")) kind = OsdEntry.KindGive;
            else if (Is(d, 0, "trade")) { kind = OsdEntry.KindTrade; start = 5; }

            OsdEntry e; int end;
            if (!ReadBlock(d, start, out e, out end, kind == OsdEntry.KindTrade) || end != d.Length) return null;
            e.Kind = kind;
            return e;
        }

        private static bool Is(byte[] d, int i, string word)
        {
            if (i + word.Length > d.Length) return false;
            for (int k = 0; k < word.Length; k++) if ((d[i + k] | 0x20) != word[k]) return false;
            return true;
        }

        /// <summary>Finds the next block header. Classic (default): exact "Disc". Unlocked: Disc / Give / Trade, any letter case (the patch ignores case).</summary>
        private static int IndexOfMagic(byte[] d, int from, out int kind, out int hlen)
        {
            kind = 0; hlen = 4;
            bool v3 = AvlV8.Enabled;
            for (int i = Math.Max(0, from); i + 4 <= d.Length; i++)
            {
                if (!v3)
                {
                    if (d[i] == Magic[0] && d[i + 1] == Magic[1] && d[i + 2] == Magic[2] && d[i + 3] == Magic[3]) { kind = OsdEntry.KindDisc; return i; }
                    continue;
                }
                if (Is(d, i, "disc")) { kind = OsdEntry.KindDisc; return i; }
                if (Is(d, i, "give")) { kind = OsdEntry.KindGive; return i; }
                if (Is(d, i, "trade")) { kind = OsdEntry.KindTrade; hlen = 5; return i; }
            }
            return -1;
        }

        /// <summary>
        /// A file whose blocks are all switched off has no "Disc" to search for. It is accepted only when it is made of
        /// 00 00 00 00 blocks from the first to the last byte.
        /// </summary>
        private static List<OsdEntry> ParseHeaderlessFile(byte[] data)
        {
            List<OsdEntry> list = new List<OsdEntry>();
            int pos = 0;
            while (pos < data.Length)
            {
                OsdEntry e; int end;
                if (pos + 4 > data.Length || BitConverter.ToUInt32(data, pos) != 0 || !ReadBlock(data, pos + 4, out e, out end)) return new List<OsdEntry>();
                e.Kind = OsdEntry.KindNone;
                list.Add(e);
                pos = end;
            }
            return list;
        }

        public static List<OsdEntry> ParseFile(byte[] raw)
        {
            int len = raw.Length;
            while (len > 0 && raw[len - 1] == 0xCD) len--;
            byte[] data = new byte[len];
            Array.Copy(raw, data, len);

            int k0, h0;
            int first = IndexOfMagic(data, 0, out k0, out h0);
            List<OsdEntry> all = new List<OsdEntry>();
            if (first == -1) return ParseHeaderlessFile(data);

            List<KeyValuePair<int, KeyValuePair<int, OsdEntry>>> trueBlocks = new List<KeyValuePair<int, KeyValuePair<int, OsdEntry>>>();
            int p = first;
            while (true)
            {
                int kind, hlen;
                int idx = IndexOfMagic(data, p, out kind, out hlen);
                if (idx == -1) break;
                OsdEntry e; int end;
                if (!ReadBlock(data, idx + hlen, out e, out end, kind == OsdEntry.KindTrade)) { p = idx + 4; continue; }
                e.Kind = (byte)kind;
                trueBlocks.Add(new KeyValuePair<int, KeyValuePair<int, OsdEntry>>(idx, new KeyValuePair<int, OsdEntry>(end, e)));
                p = idx + 4;
            }
            if (trueBlocks.Count == 0) return all;

            bool firstBlock = true;
            for (int i = 0; i < trueBlocks.Count; i++)
            {
                int tEnd = trueBlocks[i].Value.Key;
                OsdEntry tb = trueBlocks[i].Value.Value;
                if (tb.IsEmpty)
                {
                    if (firstBlock) { tb.Kind = OsdEntry.KindNone; all.Add(tb); }
                }
                else
                {
                    all.Add(tb);
                }
                firstBlock = false;

                int zoneStart = tEnd;
                int zoneEnd = i + 1 < trueBlocks.Count ? trueBlocks[i + 1].Key : data.Length;
                if (zoneEnd < zoneStart) zoneEnd = zoneStart;
                byte[] zone = new byte[zoneEnd - zoneStart];
                Array.Copy(data, zoneStart, zone, 0, zone.Length);
                int zp = 0;
                while (zp + 4 <= zone.Length)
                {
                    OsdEntry fb; int newZp;
                    if (!ReadBlock(zone, zp + 4, out fb, out newZp)) { zp++; continue; }
                    if (fb.Aev == 0 && fb.Items.Count == 0) { zp = newZp; continue; }
                    fb.Kind = OsdEntry.KindNone;
                    all.Add(fb);
                    zp = newZp;
                }
            }
            return all;
        }

        public static File_OSD_Group Load(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[fileInfo.Length];
            int read = 0;
            while (read < all.Length)
            {
                int n = file.Read(all, read, all.Length - read);
                if (n <= 0) break;
                read += n;
            }

            File_OSD_Group g = new File_OSD_Group();
            g.HasFooter = all.Length >= 4 && all[all.Length - 1] == 0xCD && all[all.Length - 2] == 0xCD && all[all.Length - 3] == 0xCD && all[all.Length - 4] == 0xCD;
            List<OsdEntry> list = ParseFile(all);
            if (list.Count == 0) list.Add(new OsdEntry());
            ushort id = 0;
            foreach (OsdEntry e in list) { e.Normalize(); g.Lines.Add(id++, e); }
            g.IdForNewLine = id;
            return g;
        }

        public void Save(Stream stream, IEnumerable<ushort> order)
        {
            foreach (ushort id in order)
            {
                if (!Lines.ContainsKey(id)) continue;
                byte[] b = Lines[id].ToBytes();
                stream.Write(b, 0, b.Length);
            }
            if (HasFooter) stream.Write(Footer, 0, 4);
        }

        // ===== node methods =====

        public string GetNodeText(ushort ID)
        {
            if (!Lines.ContainsKey(ID)) return Lang.T("OSD Error Internal Line ID {0}", ID);
            OsdEntry e = Lines[ID];
            if (Globals.TreeNodeRenderHexValues)
            {
                return BitConverter.ToString(e.ToBytes()).Replace("-", "_");
            }
            string[] kinds = { Lang.T("no header"), Lang.T("Disc"), Lang.T("Give"), Lang.T("Trade") };
            string kn = kinds[Math.Min((int)e.Kind, 3)];
            int cnt = e.Kind == OsdEntry.KindTrade ? e.Trades.Count : e.Items.Count;
            return "OSD " + ID + " - " + kn + " - AEV " + e.Aev.ToString("X2") + " - " + (e.Kind == OsdEntry.KindTrade ? Lang.T("Trades") : Lang.T("Items")) + " " + cnt;
        }

        public Color GetNodeColor(ushort ID)
        {
            if (!Globals.RenderFileOSD) return Globals.NodeColorHided;
            return Globals.NodeColorOSD;
        }

        private ushort AddNewLineID()
        {
            ushort newID = IdForNewLine;
            if (IdForNewLine == ushort.MaxValue)
            {
                var free = Utils.AllUshots();
                free.RemoveAll(x => Lines.ContainsKey(x));
                newID = free[0];
            }
            else
            {
                IdForNewLine++;
            }
            Lines.Add(newID, new OsdEntry { Kind = OsdEntry.KindDisc, Aev = 0xFF });
            return newID;
        }

        private void RemoveLineID(ushort ID) { Lines.Remove(ID); }
    }
}
