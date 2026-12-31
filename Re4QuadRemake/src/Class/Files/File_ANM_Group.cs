using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// ANM6 file of Player7z's "Type 0F SMD Animations": header of 16 bytes, then records of 840 bytes. Each record moves one
    /// SMD model (by its work number, SMX_ID in the SMD line) and is started by an AEV of Type 0F. Little endian.
    /// </summary>
    public class File_ANM_Group
    {
        public const int HeaderSize = 16, RecordSize = 840, MaxRecords = 256;
        public const int MaxAevAttachments = 32, MaxItaAttachments = 128;
        private const int MaxTicks = 36000;

        // offsets inside a record
        public const int ID = 0, Model = 2, Target = 3, Flags = 4, Duration = 8, Move = 12, Rotate = 24, LegacyCamera = 36, LegacyMessage = 38, LegacySource = 40,
            LegacyItem = 42, LegacyLoot = 44, Closed = 48, ClosedRotate = 60, Next = 72, Following = 76, Parallel = 80, MotionType = 84, LoopMode = 88, LoopCount = 92,
            LoopDelay = 96, SwingMove = 100, SwingRotate = 112, SwingPeriod = 124, SwingPhase = 136, SpeedCurve = 148, CurveStrength = 152, Blender = 156,
            LoopStart = 160, StartCurve = 164, StartTicks = 168, PauseCurve = 172, PauseTicks = 176, ResumeCurve = 180, ResumeTicks = 184, RampStrength = 188,
            Remember = 192, AevCount = 196, ItaCount = 198, AevList = 200, ItaList = 328;

        public const uint FlagClosedPose = 2, FlagSmooth = 4;

        public Dictionary<ushort, byte[]> Lines { get; } = new Dictionary<ushort, byte[]>();
        public ushort IdForNewLine = 0;

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_ANM_Group()
        {
            DisplayMethods = new NodeDisplayMethods { GetNodeText = GetNodeText, GetNodeColor = GetNodeColor };
            MoveMethods = Utils.GetMoveMethodNull();
            ChangeAmountMethods = new NodeChangeAmountMethods { AddNewLineID = AddNewLineID, RemoveLineID = RemoveLineID };
        }

        // ===== raw access =====

        public static ushort U16(byte[] r, int off) { return BitConverter.ToUInt16(r, off); }
        public static uint U32(byte[] r, int off) { return BitConverter.ToUInt32(r, off); }
        public static float F(byte[] r, int off) { return BitConverter.ToSingle(r, off); }
        public static void Set16(byte[] r, int off, ushort v) { BitConverter.GetBytes(v).CopyTo(r, off); }
        public static void Set32(byte[] r, int off, uint v) { BitConverter.GetBytes(v).CopyTo(r, off); }
        public static void SetF(byte[] r, int off, float v) { BitConverter.GetBytes(v).CopyTo(r, off); }

        public byte[] Find(uint animationId)
        {
            return animationId == 0 ? null : Lines.Values.FirstOrDefault(r => U16(r, ID) == animationId);
        }

        private ushort FreeAnimationId()
        {
            var used = new HashSet<int>(Lines.Values.Select(r => (int)U16(r, ID)));
            int id = 1;
            while (used.Contains(id)) id++;
            return (ushort)id;
        }

        /// <summary>Gives the record another AnimationID when a different one already has it.</summary>
        public void MakeIdUnique(ushort line)
        {
            byte[] r = Lines[line];
            ushort id = U16(r, ID);
            if (id == 0 || Lines.Any(p => p.Key != line && U16(p.Value, ID) == id)) Set16(r, ID, FreeAnimationId());
        }

        /// <summary>Changes the AnimationID of a record and every link inside the file that names it. False when the ID is taken.</summary>
        public bool Rename(ushort line, ushort newId)
        {
            byte[] r = Lines[line];
            ushort old = U16(r, ID);
            if (newId == old) return true;
            if (newId == 0 || Find(newId) != null) return false;
            Set16(r, ID, newId);
            if (old == 0) return true;
            foreach (byte[] other in Lines.Values)
            {
                foreach (int off in new[] { Next, Parallel, LoopStart }) { if (U32(other, off) == old) Set32(other, off, newId); }
            }
            return true;
        }

        public static byte[] NewRecord(ushort animationId)
        {
            byte[] r = new byte[RecordSize];
            Set16(r, ID, animationId);
            SetF(r, Duration, 60f);
            foreach (int off in new[] { LegacyCamera, LegacyMessage, LegacyItem }) Set16(r, off, 0xFFFF);
            for (int i = 0; i < 3; i++) SetF(r, SwingPeriod + 4 * i, 60f);
            SetF(r, CurveStrength, 4f);
            SetF(r, RampStrength, 4f);
            return r;
        }

        // ===== file =====

        /// <summary>Null when the file is not a current ANM6 file: the game does not read the older ones either.</summary>
        public static File_ANM_Group Load(FileStream file, FileInfo fileInfo)
        {
            byte[] d = new byte[fileInfo.Length];
            int read = 0;
            while (read < d.Length)
            {
                int n = file.Read(d, read, d.Length - read);
                if (n <= 0) break;
                read += n;
            }

            if (d.Length < HeaderSize || Encoding.ASCII.GetString(d, 0, 4) != "ANM6" || U16(d, 4) != 1 || U16(d, 6) != RecordSize) return null;
            uint count = U32(d, 8);
            // files packed inside a room archive can have padding at the end
            if (count > MaxRecords || HeaderSize + count * RecordSize > d.Length) return null;

            File_ANM_Group g = new File_ANM_Group();
            for (int i = 0; i < count; i++)
            {
                byte[] r = new byte[RecordSize];
                Array.Copy(d, HeaderSize + i * RecordSize, r, 0, RecordSize);
                g.Lines.Add(g.IdForNewLine++, r);
            }
            return g;
        }

        public void Save(Stream stream, IEnumerable<ushort> order)
        {
            List<byte[]> records = order.Where(Lines.ContainsKey).Select(id => Lines[id]).ToList();
            byte[] header = new byte[HeaderSize];
            Encoding.ASCII.GetBytes("ANM6").CopyTo(header, 0);
            Set16(header, 4, 1);
            Set16(header, 6, RecordSize);
            Set32(header, 8, (uint)records.Count);
            Set32(header, 12, (uint)(HeaderSize + records.Count * RecordSize));
            stream.Write(header, 0, header.Length);
            foreach (byte[] r in records) stream.Write(r, 0, r.Length);
        }

        // ===== node methods =====

        public string GetNodeText(ushort line)
        {
            byte[] r;
            if (!Lines.TryGetValue(line, out r)) return Lang.T("ANM Error Internal Line ID {0}", line);
            if (Globals.TreeNodeRenderHexValues) return BitConverter.ToString(r).Replace("-", "_");
            string text = Label(r) + ", " + F(r, Duration).ToString("0.##") + " ticks";
            if (U32(r, Parallel) != 0) text += ", with " + U32(r, Parallel);
            if (U32(r, Next) != 0) text += ", then " + U32(r, Next);
            return text;
        }

        /// <summary>Short name for lists: "ANM 1 - SMD 28 MOVE".</summary>
        public static string Label(byte[] r)
        {
            return "ANM " + U16(r, ID) + " - SMD " + r[Model] + (r[Target] == 1 ? " FIRST_CHILD" : "") + (U32(r, MotionType) == 1 ? " SWING" : " MOVE");
        }

        public Color GetNodeColor(ushort line)
        {
            return Globals.RenderFileANM ? Globals.NodeColorANM : Globals.NodeColorHided;
        }

        private ushort AddNewLineID()
        {
            ushort line = IdForNewLine;
            if (IdForNewLine == ushort.MaxValue) line = Utils.AllUshots().First(x => !Lines.ContainsKey(x));
            else IdForNewLine++;
            Lines.Add(line, NewRecord(FreeAnimationId()));
            return line;
        }

        private void RemoveLineID(ushort line) { Lines.Remove(line); }

        // ===== the rules of the ANM tool and of the patch: one broken record and the game refuses the whole file =====

        /// <summary>The first problem of this record, null when it is fine.</summary>
        public string Check(ushort line)
        {
            byte[] r = Lines[line];
            for (int off = Closed; off < Next; off += 4) { if (!InRange(F(r, off))) return Text(eLang.AnmCheck_Coordinate); }
            foreach (int start in new[] { Move, Rotate, SwingMove, SwingRotate, SwingPhase }) { for (int i = 0; i < 3; i++) if (!InRange(F(r, start + 4 * i))) return Text(eLang.AnmCheck_Coordinate); }

            uint flags = U32(r, Flags);
            ushort id = U16(r, ID);
            if (id == 0) return Text(eLang.AnmCheck_NoId);
            if (Lines.Any(p => p.Key != line && U16(p.Value, ID) == id)) return string.Format(Text(eLang.AnmCheck_DuplicateId), id);
            if (r[Model] > 249 || r[Target] > 1) return Text(eLang.AnmCheck_Model);
            if (!Between(F(r, Duration), 1, MaxTicks)) return Text(eLang.AnmCheck_Duration);
            float loot = F(r, LegacyLoot);
            ushort item = U16(r, LegacyItem);
            short camera = (short)U16(r, LegacyCamera);
            if ((flags & ~31u) != 0 || (flags & 9) == 9 || !Between(loot, -1, F(r, Duration)) || camera < -1 || camera > 254 || U16(r, LegacySource) > 2
                || item != 0xFFFF && (item < 128 || item > 255) || U32(r, Following) != 0) return Text(eLang.AnmCheck_Internal);
            if (U32(r, MotionType) > 1 || U32(r, LoopMode) > 3 || U32(r, LoopCount) > 65535 || !Between(F(r, LoopDelay), 0, MaxTicks)) return Text(eLang.AnmCheck_Loop);
            if (U32(r, SpeedCurve) > 3 || !Between(F(r, CurveStrength), 0, 16) || !Between(F(r, RampStrength), 0, 16)) return Text(eLang.AnmCheck_Curve);
            if (U32(r, LoopStart) > 65535 || U32(r, LoopStart) != 0 && U32(r, LoopMode) == 0) return Text(eLang.AnmCheck_LoopStart);
            if (U32(r, Remember) > 1 || U32(r, Blender) > 1) return Text(eLang.AnmCheck_Internal);
            for (int off = StartCurve; off <= ResumeCurve; off += 8) { if (U32(r, off) > 3 || !Between(F(r, off + 4), 0, MaxTicks)) return Text(eLang.AnmCheck_Curve); }
            if (HasRamps(r) && (U32(r, Next) != 0 || U32(r, Parallel) != 0 || U32(r, LoopStart) != 0 || U32(r, MotionType) != 0 || U32(r, SpeedCurve) != 0 || (flags & FlagSmooth) != 0))
                return Text(eLang.AnmCheck_Ramp);
            if (U32(r, MotionType) == 1)
            {
                for (int i = 0; i < 3; i++)
                {
                    if ((F(r, SwingMove + 4 * i) != 0 || F(r, SwingRotate + 4 * i) != 0) && !Between(F(r, SwingPeriod + 4 * i), 1, MaxTicks)) return Text(eLang.AnmCheck_SwingPeriod);
                }
            }
            for (int i = 0; i < 3; i++) { if (!InRange(F(r, SwingPeriod + 4 * i))) return Text(eLang.AnmCheck_SwingPeriod); }

            return CheckLinks(r) ?? CheckAttachments(r);
        }

        /// <summary>The first problem of the file, null when the game accepts it.</summary>
        public string CheckAll()
        {
            if (Lines.Count > MaxRecords) return string.Format(Text(eLang.AnmCheck_TooMany), MaxRecords);
            foreach (ushort line in Lines.Keys.OrderBy(k => k))
            {
                string problem = Check(line);
                if (problem != null) return "ANM " + U16(Lines[line], ID) + ": " + problem;
            }
            return null;
        }

        private static string Text(eLang id) { return Lang.GetText(id); }
        private static bool Between(float v, float min, float max) { return v >= min && v <= max; } // false for NaN
        private static bool InRange(float v) { return Between(v, -100000f, 100000f); }
        private static bool HasRamps(byte[] r) { return F(r, StartTicks) != 0 || F(r, PauseTicks) != 0 || F(r, ResumeTicks) != 0; }

        /// <summary>The groups a record starts, in order; the records of one group play together. Null when a link is broken or runs in a circle.</summary>
        public List<List<byte[]>> Sequence(byte[] first)
        {
            var groups = new List<List<byte[]>>();
            var seen = new HashSet<byte[]>();
            for (byte[] leader = first; leader != null;)
            {
                var group = new List<byte[]>();
                for (byte[] member = leader; member != null;)
                {
                    if (!seen.Add(member)) return null;
                    group.Add(member);
                    uint with = U32(member, Parallel);
                    member = Find(with);
                    if (with != 0 && member == null) return null;
                }
                groups.Add(group);
                uint next = U32(leader, Next);
                leader = Find(next);
                if (next != 0 && leader == null) return null;
            }
            return groups;
        }

        private string CheckLinks(byte[] r)
        {
            List<List<byte[]>> groups = Sequence(r);
            if (groups == null) return Text(eLang.AnmCheck_Links);
            foreach (byte[] track in groups.SelectMany(g => g))
            {
                if (track == r) continue;
                if (track[Model] != r[Model] || track[Target] != r[Target]) return Text(eLang.AnmCheck_LinkedModel);
                if ((U32(track, Flags) & FlagClosedPose) != 0 || U32(track, LoopMode) != 0 || U32(track, LoopCount) != 0 || F(track, LoopDelay) != 0
                    || U32(track, LoopStart) != 0 || HasRamps(track) || U32(track, Remember) != 0 || U16(track, AevCount) != 0 || U16(track, ItaCount) != 0) return string.Format(Text(eLang.AnmCheck_FirstOnly), U16(track, ID));
            }
            if (groups.Any(g => g.Skip(1).Any(t => U32(t, Next) != 0))) return Text(eLang.AnmCheck_ParallelNext);
            if (groups.Sum(g => g.Max(t => F(t, Duration))) > MaxTicks) return Text(eLang.AnmCheck_Total);
            if (U32(r, LoopStart) != 0 && groups.All(g => U16(g[0], ID) != U32(r, LoopStart))) return Text(eLang.AnmCheck_LoopStart);
            return null;
        }

        private string CheckAttachments(byte[] r)
        {
            foreach (bool ita in new[] { false, true })
            {
                int count = U16(r, ita ? ItaCount : AevCount), max = ita ? MaxItaAttachments : MaxAevAttachments, list = ita ? ItaList : AevList;
                if (count > max) return Text(eLang.AnmCheck_Attachment);
                var used = new HashSet<ushort>();
                for (int i = 0; i < max; i++)
                {
                    ushort index = U16(r, list + 4 * i), mode = U16(r, list + 4 * i + 2);
                    if (i >= count) { if (index != 0 || mode != 0) return Text(eLang.AnmCheck_Attachment); continue; }
                    if (index > (ita ? 127 : 255) || (mode & 255) < 1 || (mode & 255) > 2 || mode >> 8 > (ita ? 0 : 1)) return Text(eLang.AnmCheck_Attachment);
                    if (!used.Add(index)) return string.Format(Text(eLang.AnmCheck_AttachmentTwice), index.ToString("X2"));
                    foreach (byte[] other in Lines.Values)
                    {
                        if (other == r) continue;
                        bool sameModel = other[Model] == r[Model] && other[Target] == r[Target];
                        for (int k = 0; k < Math.Min((int)U16(other, ita ? ItaCount : AevCount), max); k++)
                        {
                            if (U16(other, list + 4 * k) == index && !(sameModel && U16(other, list + 4 * k + 2) == mode)) return string.Format(Text(eLang.AnmCheck_AttachmentTwice), index.ToString("X2"));
                        }
                    }
                }
            }
            return null;
        }
    }
}
