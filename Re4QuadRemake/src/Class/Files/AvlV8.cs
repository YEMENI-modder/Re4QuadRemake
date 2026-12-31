using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// AVL "V8" format (hidden feature, only when the config Name unlocks it; without it the classic V1 format is used).
    /// File: 16-byte header ("AVL" + 13 free bytes), then entries separated by 16 x '>' (max 12 entries).
    /// Entry (variable length): comment(6) aev(b) lockMode(b) keyCount(b) keys[keyCount]{id,usageMode,usageMsg,usageCount}
    ///   lockMsg(w) lockSnd(w) lockCam(b) unlockMsg(w) unlockSnd(w) unlockCam(b)
    ///   unlockMode(b) keyPolicy(b) soundRepeat(b) soundSource(b) saveUnlocked(b) aevCount(b) success[aevCount] failure[aevCount]
    /// In the editor every entry is kept as its serialized bytes (AvlLockRecord.Raw), so copy/paste/raw edit just work.
    /// </summary>
    public static class AvlV8
    {
        public static bool Enabled { get { return SldPreview.Unlocked; } }

        public const int MaxEntries = 12;
        public const int MaxKeys = 16;
        public const int MaxAev = 255;
        public static readonly byte[] Separator = Enumerable.Repeat((byte)0x3E, 16).ToArray();

        public static byte[] DefaultHeader()
        {
            byte[] h = new byte[16];
            h[0] = (byte)'A'; h[1] = (byte)'V'; h[2] = (byte)'L'; h[3] = 0x08;
            return h;
        }

        public class Key
        {
            public byte Id, UsageMode, UsageMsg = 0xFF, UsageCount;
        }

        public class Entry
        {
            public string Comment = "Lock  ";
            public byte Aev, LockMode;
            public List<Key> Keys = new List<Key>();
            public ushort LockMsg = 0xFFFF, LockSnd = 0xFFFF, UnlockMsg = 0xFFFF, UnlockSnd = 0xFFFF;
            public byte LockCam = 0xFF, UnlockCam = 0xFF;
            public byte UnlockMode, KeyPolicy, SoundRepeat, SoundSource, SaveUnlocked;
            public List<byte> Success = new List<byte>();
            public List<byte> Failure = new List<byte>();

            public byte[] ToBytes()
            {
                List<byte> b = new List<byte>();
                byte[] c = Encoding.GetEncoding(28591).GetBytes((Comment ?? "").PadRight(6).Substring(0, 6));
                b.AddRange(c);
                b.Add(Aev); b.Add(LockMode); b.Add((byte)Math.Min(Keys.Count, 0xFE));
                foreach (Key k in Keys.Take(0xFE)) { b.Add(k.Id); b.Add(k.UsageMode); b.Add(k.UsageMsg); b.Add(k.UsageCount); }
                AddW(b, LockMsg); AddW(b, LockSnd); b.Add(LockCam);
                AddW(b, UnlockMsg); AddW(b, UnlockSnd); b.Add(UnlockCam);
                b.Add(UnlockMode); b.Add(KeyPolicy); b.Add(SoundRepeat); b.Add(SoundSource); b.Add(SaveUnlocked);
                int n = Math.Min(Math.Min(Success.Count, Failure.Count), MaxAev);
                b.Add((byte)n);
                b.AddRange(Success.Take(n)); b.AddRange(Failure.Take(n));
                return b.ToArray();
            }

            private static void AddW(List<byte> b, ushort v) { b.Add((byte)(v & 0xFF)); b.Add((byte)(v >> 8)); }
        }

        private static byte G(byte[] d, int p) { return p < d.Length ? d[p] : (byte)0; }
        private static ushort GW(byte[] d, int p) { return (ushort)(G(d, p) | (G(d, p + 1) << 8)); }

        /// <summary>Parses one entry starting at 'start'; 'end' receives the offset after it. Tolerant of truncated data.</summary>
        public static Entry Parse(byte[] d, int start, out int end)
        {
            Entry e = new Entry();
            int p = start;
            e.Comment = Encoding.GetEncoding(28591).GetString(d, Math.Min(p, d.Length), Math.Max(0, Math.Min(6, d.Length - p)));
            p += 6;
            e.Aev = G(d, p); e.LockMode = G(d, p + 1); byte kc = G(d, p + 2); p += 3;
            int keys = kc == 0xFF ? 0 : kc;
            for (int i = 0; i < keys; i++)
            {
                e.Keys.Add(new Key { Id = G(d, p), UsageMode = G(d, p + 1), UsageMsg = G(d, p + 2), UsageCount = G(d, p + 3) });
                p += 4;
            }
            e.LockMsg = GW(d, p); e.LockSnd = GW(d, p + 2); e.LockCam = G(d, p + 4); p += 5;
            e.UnlockMsg = GW(d, p); e.UnlockSnd = GW(d, p + 2); e.UnlockCam = G(d, p + 4); p += 5;
            e.UnlockMode = G(d, p); e.KeyPolicy = G(d, p + 1); e.SoundRepeat = G(d, p + 2); e.SoundSource = G(d, p + 3); e.SaveUnlocked = G(d, p + 4);
            int c = G(d, p + 5); p += 6;
            for (int i = 0; i < c; i++) e.Success.Add(G(d, p + i));
            p += c;
            for (int i = 0; i < c; i++) e.Failure.Add(G(d, p + i));
            p += c;
            end = p;
            return e;
        }

        public static Entry Parse(byte[] raw) { int end; return Parse(raw ?? new byte[0], 0, out end); }

        public static Entry NewDefault(int number)
        {
            return new Entry { Comment = ("Lock " + number).PadRight(6).Substring(0, 6), UnlockMode = 1, KeyPolicy = 1, SoundRepeat = 0, SoundSource = 0 };
        }

        /// <summary>True when the file looks like a V8 file ("AVL" signature, no V1 label text).</summary>
        public static bool LooksLikeV8(byte[] all)
        {
            if (all == null || all.Length < 16) return false;
            if (all[0] != 'A' || all[1] != 'V' || all[2] != 'L') return false;
            return IndexOfText(all, "Number of Aev--") < 0;
        }

        private static int IndexOfText(byte[] h, string text)
        {
            byte[] n = Encoding.ASCII.GetBytes(text);
            for (int i = 0; i + n.Length <= h.Length; i++)
            {
                int j = 0;
                while (j < n.Length && h[i + j] == n[j]) j++;
                if (j == n.Length) return i;
            }
            return -1;
        }

        /// <summary>Splits a V8 file in its header and per-entry serialized bytes.</summary>
        public static List<byte[]> SplitEntries(byte[] d, out byte[] header)
        {
            header = new byte[16];
            Array.Copy(d, header, 16);
            List<byte[]> list = new List<byte[]>();
            int p = 16;
            while (p + 9 <= d.Length && list.Count < 4096)
            {
                bool allZero = true;
                for (int i = 0; i < 9; i++) if (d[p + i] != 0) { allZero = false; break; }
                if (allZero) break;
                int end;
                Entry e = Parse(d, p, out end);
                if (end > d.Length) end = d.Length;
                byte[] raw = new byte[end - p];
                Array.Copy(d, p, raw, 0, raw.Length);
                list.Add(raw);
                p = end;
                bool sep = p + 16 <= d.Length;
                for (int i = 0; sep && i < 16; i++) if (d[p + i] != 0x3E) sep = false;
                if (sep) p += 16; else break;
            }
            return list;
        }
    }
}
