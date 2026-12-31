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
    /// SHD = static room object list (RE4 UHD 1.0.6, see RE4_Format_Specifications/SHD):
    /// 0x10 byte header, N entries of 0x48 bytes (Pos/Ang/Scale floats + ModelIndex/Tpl/FixedFF/
    /// SmxId bytes + 0x1C unused + ObjectStatus), followed by the model offset table and the BIN
    /// models. Only the entries are editable here; everything after them (the model table + the
    /// models) is kept verbatim, and the header offsets that point into it are shifted when the
    /// entry count changes, so models keep working after adding/removing entries.
    /// </summary>
    public class File_SHD_Group
    {
        public const int HeaderSize = 0x10;
        public const int EntrySize = 0x48;

        /// <summary>Header kept verbatim; the entry count (+2) and the offsets (+4/+8/+0xC) are patched on save.</summary>
        public byte[] Header = new byte[HeaderSize];

        /// <summary>Entry bytes by internal line id (file order = tree order).</summary>
        public Dictionary<ushort, byte[]> Lines { get; } = new Dictionary<ushort, byte[]>();

        /// <summary>Everything after the last entry: model offset table, TPL table, BIN models, ... (verbatim).</summary>
        public byte[] ModelData = new byte[0];

        /// <summary>Entry count the current Header/ModelData layout was built for (used to shift offsets on save).</summary>
        public int LayoutCount = 0;

        public ushort IdForNewLine = 0;

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_SHD_Group()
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
            MoveMethods.GetObjScale_ToMove = Utils.GetObjScale_ToMove_Null;
            MoveMethods.SetObjScale_ToMove = Utils.SetObjScale_ToMove_Null;
            MoveMethods.GetTriggerZoneCategory = Utils.GetTriggerZoneCategory_Null;

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewLineID;
            ChangeAmountMethods.RemoveLineID = RemoveLineID;
        }

        // ===== raw field access (little endian, same layout as the spec) =====

        public byte GetByte(ushort id, int off) { return Lines.ContainsKey(id) ? Lines[id][off] : (byte)0; }
        public void SetByte(ushort id, int off, byte v) { if (Lines.ContainsKey(id)) Lines[id][off] = v; }
        public float GetFloat(ushort id, int off) { return Lines.ContainsKey(id) ? BitConverter.ToSingle(Lines[id], off) : 0f; }
        public void SetFloat(ushort id, int off, float v) { if (Lines.ContainsKey(id)) BitConverter.GetBytes(v).CopyTo(Lines[id], off); }
        public uint GetUInt(ushort id, int off) { return Lines.ContainsKey(id) ? BitConverter.ToUInt32(Lines[id], off) : 0u; }
        public void SetUInt(ushort id, int off, uint v) { if (Lines.ContainsKey(id)) BitConverter.GetBytes(v).CopyTo(Lines[id], off); }
        public byte[] GetLine(ushort id) { return Lines.ContainsKey(id) ? (byte[])Lines[id].Clone() : new byte[EntrySize]; }
        public void SetLine(ushort id, byte[] v)
        {
            if (!Lines.ContainsKey(id) || v == null) return;
            Array.Copy(v, Lines[id], Math.Min(v.Length, EntrySize));
        }

        // ===== load / save =====

        public static File_SHD_Group Load(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[fileInfo.Length];
            int read = 0;
            while (read < all.Length)
            {
                int n = file.Read(all, read, all.Length - read);
                if (n <= 0) break;
                read += n;
            }

            File_SHD_Group g = new File_SHD_Group();
            if (all.Length < HeaderSize) return g;

            Array.Copy(all, 0, g.Header, 0, HeaderSize);
            int count = BitConverter.ToUInt16(all, 0x02);
            if (count > Consts.AmountLimitSHD) count = Consts.AmountLimitSHD;

            // entries that are cut off by the end of the file are zero-filled instead of failing
            int pos = HeaderSize;
            for (ushort i = 0; i < count; i++)
            {
                byte[] e = new byte[EntrySize];
                int avail = Math.Max(0, Math.Min(EntrySize, all.Length - pos));
                if (avail > 0) Array.Copy(all, pos, e, 0, avail);
                g.Lines.Add(i, e);
                pos += EntrySize;
            }

            int modelStart = HeaderSize + count * EntrySize;
            if (modelStart < all.Length)
            {
                g.ModelData = new byte[all.Length - modelStart];
                Array.Copy(all, modelStart, g.ModelData, 0, g.ModelData.Length);
            }

            g.LayoutCount = count;
            g.IdForNewLine = (ushort)count;
            return g;
        }

        /// <summary>
        /// Writes header + entries (in tree order) + model data. When the number of entries differs
        /// from the layout the header was built for, every header offset that pointed behind the old
        /// entry area (model table +4, TPL table +8, end/mot +0xC) is shifted by the size difference.
        /// </summary>
        public void Save(Stream stream, IEnumerable<ushort> order)
        {
            ushort[] ids = order.Where(x => Lines.ContainsKey(x)).ToArray();
            int newCount = ids.Length;
            int delta = (newCount - LayoutCount) * EntrySize;
            uint oldEntriesEnd = (uint)(HeaderSize + LayoutCount * EntrySize);

            byte[] h = (byte[])Header.Clone();
            BitConverter.GetBytes((ushort)newCount).CopyTo(h, 0x02);
            foreach (int off in new int[] { 0x04, 0x08, 0x0C })
            {
                uint v = BitConverter.ToUInt32(h, off);
                if (v >= oldEntriesEnd && delta != 0)
                {
                    BitConverter.GetBytes((uint)((long)v + delta)).CopyTo(h, off);
                }
            }

            stream.Write(h, 0, h.Length);
            foreach (ushort id in ids)
            {
                stream.Write(Lines[id], 0, EntrySize);
            }
            if (ModelData != null && ModelData.Length > 0)
            {
                stream.Write(ModelData, 0, ModelData.Length);
            }

            // the written file is now the new baseline layout
            Header = h;
            LayoutCount = newCount;
        }

        // ===== node methods =====

        public string GetNodeText(ushort ID)
        {
            if (!Lines.ContainsKey(ID)) return Lang.T("SHD Error Internal Line ID {0}", ID);
            if (Globals.TreeNodeRenderHexValues)
            {
                return BitConverter.ToString(Lines[ID]).Replace("-", "_");
            }
            return string.Format(Lang.GetText(eLang.NewFormatNodeTextSHD), ID, Lines[ID][0x24]);
        }

        public Color GetNodeColor(ushort ID)
        {
            if (!Globals.RenderFileSHD) return Globals.NodeColorHided;
            return Globals.NodeColorSHD;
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
            Lines.Add(newID, e);
            return newID;
        }

        private void RemoveLineID(ushort ID)
        {
            Lines.Remove(ID);
        }

        // ===== GL helpers (render scale = raw / 100, same as EMI) =====

        public Vector3 GetPosition(ushort ID)
        {
            return new Vector3(GetFloat(ID, 0x00) / 100f, GetFloat(ID, 0x04) / 100f, GetFloat(ID, 0x08) / 100f);
        }

        public Matrix4 GetAngle(ushort ID)
        {
            float x = Safe(GetFloat(ID, 0x0C)), y = Safe(GetFloat(ID, 0x10)), z = Safe(GetFloat(ID, 0x14));
            return Matrix4.CreateRotationX(x) * Matrix4.CreateRotationY(y) * Matrix4.CreateRotationZ(z);
        }

        public Vector3 GetScale(ushort ID)
        {
            Vector3 s = new Vector3(Math.Abs(Safe(GetFloat(ID, 0x18))), Math.Abs(Safe(GetFloat(ID, 0x1C))), Math.Abs(Safe(GetFloat(ID, 0x20))));
            if (s.X < 0.01f) s.X = 0.01f;
            if (s.Y < 0.01f) s.Y = 0.01f;
            if (s.Z < 0.01f) s.Z = 0.01f;
            return s;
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
