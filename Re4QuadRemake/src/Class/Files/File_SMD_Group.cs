using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// SMD = room model file (RE4 UHD). Layout (verified against UhdSmdExtract and the JADERLINK repack tool):
    /// 0x10 byte header (magic u16, line count u16, offsetBin u32, offsetTpl u32, offsetNone u32), an optional
    /// extra parameter block (only magic 0x0140: u32 count + count * u32), N lines of 0x48 bytes, padding to 16,
    /// then the BIN offset table, the TPL and the BIN models.
    /// Only the lines are edited. Everything behind them is kept verbatim: on save the three header offsets are
    /// shifted by the size difference of the line area (the padding to 16 is rebuilt), so the models keep working
    /// after lines are moved, edited or deleted. The line bytes are edited raw (same offsets as RoomSmdLoader):
    /// 0x00 Pos XYZ, 0x0C Angle XYZ (radians), 0x18 Scale XYZ, 0x24 BinID, 0x25 TplID, 0x26 MotionID (FF = none), 0x27 SmxID,
    /// 0x28 unused x7, 0x44 ObjectStatus.
    /// </summary>
    public partial class File_SMD_Group
    {
        public const int HeaderSize = 0x10;
        public const int EntrySize = 0x48;

        /// <summary>Header kept verbatim; the line count (+2) and the offsets (+4/+8/+0xC) are patched on save.</summary>
        public byte[] Header = new byte[HeaderSize];

        /// <summary>Extra parameter block of magic 0x0140 (count + values), between the header and the lines. Empty otherwise.</summary>
        public byte[] PreLines = new byte[0];

        /// <summary>Line bytes by internal line id (file order = tree order).</summary>
        public Dictionary<ushort, byte[]> Lines { get; } = new Dictionary<ushort, byte[]>();

        /// <summary>Everything from the end of the padding on (BIN table, TPL, BIN models), verbatim.</summary>
        public byte[] Tail = new byte[0];

        /// <summary>Line count the current Header/Tail layout was built for.</summary>
        public int LayoutCount = 0;

        /// <summary>Size of the padding between the last line and the tail in the layout above.</summary>
        public int PadLength = 0;

        /// <summary>True when the tail starts on a 16 byte boundary (the padding is then rebuilt on save).</summary>
        public bool TailAligned = true;

        public ushort IdForNewLine = 0;

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_SMD_Group()
        {
            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeText;
            DisplayMethods.GetNodeColor = GetNodeColor;

            MoveMethods = new NodeMoveMethods();
            MoveMethods.GetObjPostion_ToCamera = GetObjPostion_ToCamera;
            MoveMethods.GetObjAngleY_ToCamera = GetObjAngleY_ToCamera;
            MoveMethods.GetObjPostion_ToMove_General = GetObjPostion_ToMove_General;
            MoveMethods.SetObjPostion_ToMove_General = SetObjPostion_ToMove_General;
            MoveMethods.GetObjRotationAngles_ToMove = GetObjRotationAngles_ToMove;
            MoveMethods.SetObjRotationAngles_ToMove = SetObjRotationAngles_ToMove;
            MoveMethods.GetObjScale_ToMove = GetObjScale_ToMove;
            MoveMethods.SetObjScale_ToMove = SetObjScale_ToMove;
            MoveMethods.GetTriggerZoneCategory = Utils.GetTriggerZoneCategory_Null;

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewLineID;
            ChangeAmountMethods.RemoveLineID = RemoveLineID;
        }

        private int LinesStart { get { return HeaderSize + PreLines.Length; } }

        // ===== raw field access =====

        public byte GetByte(ushort id, int off) { return Lines.ContainsKey(id) ? Lines[id][off] : (byte)0; }
        public float GetFloat(ushort id, int off) { return Lines.ContainsKey(id) ? BitConverter.ToSingle(Lines[id], off) : 0f; }
        public void SetFloat(ushort id, int off, float v) { if (Lines.ContainsKey(id)) BitConverter.GetBytes(v).CopyTo(Lines[id], off); }
         public ushort GetBinID(ushort id) { return GetByte(id, OffBin); }

        // ===== load / save =====

        /// <summary>Returns null when the bytes are not a valid SMD (bad magic or truncated lines).</summary>
        public static File_SMD_Group Load(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[fileInfo.Length];
            int read = 0;
            while (read < all.Length)
            {
                int n = file.Read(all, read, all.Length - read);
                if (n <= 0) break;
                read += n;
            }
            if (all.Length < HeaderSize) return null;

            ushort magic = BitConverter.ToUInt16(all, 0);
            if (!(magic == 0x0040 || magic == 0x0140 || magic == 0x0031 || magic == 0x0020)) return null;

            File_SMD_Group g = new File_SMD_Group();
            Array.Copy(all, 0, g.Header, 0, HeaderSize);
            int count = BitConverter.ToUInt16(all, 0x02);

            if (magic == 0x0140)
            {
                if (all.Length < HeaderSize + 4) return null;
                long preLen = 4L + 4L * BitConverter.ToUInt32(all, HeaderSize);
                if (HeaderSize + preLen > all.Length) return null;
                g.PreLines = new byte[preLen];
                Array.Copy(all, HeaderSize, g.PreLines, 0, (int)preLen);
            }

            long linesStart = g.LinesStart;
            long linesEnd = linesStart + (long)count * EntrySize;
            if (linesEnd > all.Length) return null;

            for (ushort i = 0; i < count; i++)
            {
                byte[] e = new byte[EntrySize];
                Array.Copy(all, linesStart + (long)i * EntrySize, e, 0, EntrySize);
                g.Lines.Add(i, e);
            }

            // padding between the last line and the BIN table (offsetBin points at the table start)
            uint offsetBin = BitConverter.ToUInt32(all, 0x04);
            g.PadLength = (offsetBin >= linesEnd && offsetBin < linesEnd + 16 && offsetBin <= all.Length) ? (int)(offsetBin - linesEnd) : 0;
            g.TailAligned = ((linesEnd + g.PadLength) % 16) == 0;

            long tailStart = linesEnd + g.PadLength;
            g.Tail = new byte[all.Length - tailStart];
            Array.Copy(all, tailStart, g.Tail, 0, g.Tail.Length);

            g.ReadModels(all);
            g.LayoutCount = count;
            g.IdForNewLine = (ushort)count;
            return g;
        }

        /// <summary>Writes header + extra block + lines (tree order) + padding + tail, shifting the header offsets.</summary>
        public void Save(Stream stream, IEnumerable<ushort> order)
        {
            ushort[] ids = order.Where(x => Lines.ContainsKey(x)).ToArray();
            if (ModelsChanged) { SaveNew(stream, ids); return; }
            int newCount = Math.Min(ids.Length, ushort.MaxValue);

            long oldLinesEnd = LinesStart + (long)LayoutCount * EntrySize;
            long oldTailStart = oldLinesEnd + PadLength;
            long newLinesEnd = LinesStart + (long)newCount * EntrySize;
            int newPad = TailAligned ? (int)((16 - (newLinesEnd % 16)) % 16) : PadLength;
            long newTailStart = newLinesEnd + newPad;
            long delta = newTailStart - oldTailStart;

            byte[] h = (byte[])Header.Clone();
            BitConverter.GetBytes((ushort)newCount).CopyTo(h, 0x02);
            if (delta != 0)
            {
                foreach (int off in new int[] { 0x04, 0x08, 0x0C })
                {
                    uint v = BitConverter.ToUInt32(h, off);
                    if (v != 0 && v >= oldLinesEnd)
                    {
                        BitConverter.GetBytes((uint)((long)v + delta)).CopyTo(h, off);
                    }
                }
            }

            stream.Write(h, 0, h.Length);
            if (PreLines.Length > 0) stream.Write(PreLines, 0, PreLines.Length);
            for (int i = 0; i < newCount; i++)
            {
                stream.Write(Lines[ids[i]], 0, EntrySize);
            }
            if (newPad > 0) stream.Write(new byte[newPad], 0, newPad);
            if (Tail.Length > 0) stream.Write(Tail, 0, Tail.Length);

            // the written file is the new baseline layout
            Header = h;
            LayoutCount = newCount;
            PadLength = newPad;
        }

        // ===== node methods =====

        public string GetNodeText(ushort ID)
        {
            if (!Lines.ContainsKey(ID)) return Lang.T("SMD Error Internal Line ID {0}", ID);
            if (Globals.TreeNodeRenderHexValues)
            {
                return BitConverter.ToString(Lines[ID]).Replace("-", "_");
            }
            // JADERLINK style name (SCENARIO#SMD_000#SMX_255#TYPE_10#BIN_012#), with | as the separator and no trailing one
            return "SCENARIO|SMD_" + ID.ToString("D3") +
                   "|SMX_" + GetByte(ID, 0x27).ToString("D3") +
                   "|TYPE_" + BitConverter.ToUInt32(Lines[ID], 0x44).ToString("X2") +
                   "|BIN_" + GetBinID(ID).ToString("D3");
        }

        public Color GetNodeColor(ushort ID)
        {
            if (!Globals.RenderFileSMD) return Globals.NodeColorHided;
            return Globals.NodeColorSMD;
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

            byte[] e = new byte[EntrySize];
            BitConverter.GetBytes(1f).CopyTo(e, 0x18); // scale 1,1,1
            BitConverter.GetBytes(1f).CopyTo(e, 0x1C);
            BitConverter.GetBytes(1f).CopyTo(e, 0x20);
            e[0x26] = 0xFF;                            // FixedFF
            e[OffSmx] = 0xFE;                          // no SMX record; FF would keep the game from making the object
            e[OffType] = 8;                            // what nearly every line of the game has
            Lines.Add(newID, e);
            return newID;
        }

        private void RemoveLineID(ushort ID)
        {
            Lines.Remove(ID);
        }

        // ===== GL helpers (render scale = raw / 100, same as RoomSmdLoader) =====

        public Vector3 GetPosition(ushort ID)
        {
            return new Vector3(Safe(GetFloat(ID, 0x00)) / 100f, Safe(GetFloat(ID, 0x04)) / 100f, Safe(GetFloat(ID, 0x08)) / 100f);
        }

        /// <summary>Same composition as RoomSmdLoader (X then Y then Z, radians).</summary>
        public Matrix4 GetAngle(ushort ID)
        {
            float x = Safe(GetFloat(ID, 0x0C)), y = Safe(GetFloat(ID, 0x10)), z = Safe(GetFloat(ID, 0x14));
            return Matrix4.CreateRotationX(x) * Matrix4.CreateRotationY(y) * Matrix4.CreateRotationZ(z);
        }

        public Vector3 GetAngles(ushort ID) { return new Vector3(Safe(GetFloat(ID, 0x0C)), Safe(GetFloat(ID, 0x10)), Safe(GetFloat(ID, 0x14))); }

        /// <summary>A zero component means 1, like RoomSmdLoader.</summary>
        public Vector3 GetScale(ushort ID)
        {
            float x = Safe(GetFloat(ID, 0x18)), y = Safe(GetFloat(ID, 0x1C)), z = Safe(GetFloat(ID, 0x20));
            return new Vector3(x == 0f ? 1f : x, y == 0f ? 1f : y, z == 0f ? 1f : z);
        }

        private static float Safe(float v)
        {
            return (float.IsNaN(v) || float.IsInfinity(v)) ? 0f : v;
        }

        // ===== move methods =====

        private Vector3 GetObjPostion_ToCamera(ushort ID)
        {
            Vector3 position = GetPosition(ID);
            Utils.ToCameraCheckValue(ref position);
            return position;
        }

        private float GetObjAngleY_ToCamera(ushort ID)
        {
            return Safe(GetFloat(ID, 0x10));
        }

        private Vector3[] GetObjPostion_ToMove_General(ushort ID)
        {
            Vector3[] pos = new Vector3[1];
            pos[0] = new Vector3(GetFloat(ID, 0x00), GetFloat(ID, 0x04), GetFloat(ID, 0x08));
            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }

        private void SetObjPostion_ToMove_General(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 1)
            {
                SetFloat(ID, 0x00, value[0].X);
                SetFloat(ID, 0x04, value[0].Y);
                SetFloat(ID, 0x08, value[0].Z);
            }
        }

        private Vector3[] GetObjRotationAngles_ToMove(ushort ID)
        {
            Vector3[] v = new Vector3[1];
            v[0] = new Vector3(Safe(GetFloat(ID, 0x0C)), Safe(GetFloat(ID, 0x10)), Safe(GetFloat(ID, 0x14)));
            Utils.ToMoveCheckLimits(ref v);
            return v;
        }

        private Vector3[] GetObjScale_ToMove(ushort ID)
        {
            Vector3[] v = { new Vector3(Safe(GetFloat(ID, 0x18)), Safe(GetFloat(ID, 0x1C)), Safe(GetFloat(ID, 0x20))) };
            Utils.ToMoveCheckLimits(ref v);
            return v;
        }

        private void SetObjScale_ToMove(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1) return;
            SetFloat(ID, 0x18, value[0].X);
            SetFloat(ID, 0x1C, value[0].Y);
            SetFloat(ID, 0x20, value[0].Z);
        }

        private void SetObjRotationAngles_ToMove(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 1)
            {
                SetFloat(ID, 0x0C, value[0].X);
                SetFloat(ID, 0x10, value[0].Y);
                SetFloat(ID, 0x14, value[0].Z);
            }
        }
    }
}
