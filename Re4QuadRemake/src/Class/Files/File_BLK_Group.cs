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
    /// BLK = block / area streaming table (RE4 UHD 1.0.6, see RE4_Format_Specifications/BLK).
    /// Header (0x18 bytes) + three tables located by header offsets:
    ///   Connect table   (block i):      0x0C bytes  - Flags, Unknown_01[3], Neighbors[8]
    ///   Area-info table (area number):  0x14 bytes  - Flags, BlockIndex, Unknown_02[2], AddBlocks[8], RemoveBlocks[8]
    ///   Area-volume table:              0x38 bytes  - Link(runtime), AREA_HIT_DATA(0x30), Flags, Unknown_35, AreaNo, Priority
    /// The engine only uses the offsets, so on save the file is re-laid-out as
    /// header + gap + connect + area-info + volumes + tail (the gap before the first table and the
    /// bytes after the last table are kept verbatim). Counts and offsets are rewritten from the
    /// current tables. NOTE: block / area numbers are positions in their table, nothing is
    /// renumbered automatically when an entry is removed from the middle.
    /// </summary>
    public class File_BLK_Group
    {
        public const int HeaderSize = 0x18;
        public const int ConnectSize = 0x0C;
        public const int AreaInfoSize = 0x14;
        public const int VolumeSize = 0x38;

        public byte[] Header = new byte[HeaderSize];
        public byte[] Gap = new byte[0];
        public byte[] Tail = new byte[0];

        public Dictionary<ushort, byte[]> Connect { get; } = new Dictionary<ushort, byte[]>();
        public Dictionary<ushort, byte[]> AreaInfo { get; } = new Dictionary<ushort, byte[]>();
        public Dictionary<ushort, byte[]> Volume { get; } = new Dictionary<ushort, byte[]>();

        private ushort nextConnect, nextArea, nextVolume;

        public NodeDisplayMethods ConnectDisplay { get; }
        public NodeDisplayMethods AreaDisplay { get; }
        public NodeDisplayMethods VolumeDisplay { get; }
        public NodeMoveMethods ConnectMove { get; }
        public NodeMoveMethods AreaMove { get; }
        public NodeMoveMethods VolumeMove { get; }
        public NodeChangeAmountMethods ConnectAmount { get; }
        public NodeChangeAmountMethods AreaAmount { get; }
        public NodeChangeAmountMethods VolumeAmount { get; }

        public File_BLK_Group()
        {
            Header[0] = (byte)'B'; Header[1] = (byte)'L'; Header[2] = (byte)'K'; Header[4] = 0x00; Header[5] = 0x01;

            ConnectDisplay = new NodeDisplayMethods { GetNodeText = GetConnectText, GetNodeColor = id => NodeColor() };
            AreaDisplay = new NodeDisplayMethods { GetNodeText = GetAreaText, GetNodeColor = id => NodeColor() };
            VolumeDisplay = new NodeDisplayMethods { GetNodeText = GetVolumeText, GetNodeColor = id => NodeColor() };

            ConnectMove = NullMove();
            AreaMove = NullMove();

            VolumeMove = new NodeMoveMethods();
            VolumeMove.GetObjPostion_ToCamera = GetVolumeCenterRender;
            VolumeMove.GetObjAngleY_ToCamera = Utils.GetObjAngleY_ToCamera_Null;
            VolumeMove.GetObjPostion_ToMove_General = GetVolumeCenterRaw;
            VolumeMove.SetObjPostion_ToMove_General = SetVolumeCenterRaw;
            VolumeMove.GetObjRotationAngles_ToMove = Utils.GetObjRotationAngles_ToMove_Null;
            VolumeMove.SetObjRotationAngles_ToMove = Utils.SetObjRotationAngles_ToMove_Null;
            VolumeMove.GetObjScale_ToMove = Utils.GetObjScale_ToMove_Null;
            VolumeMove.SetObjScale_ToMove = Utils.SetObjScale_ToMove_Null;
            VolumeMove.GetTriggerZoneCategory = Utils.GetTriggerZoneCategory_Null;

            VolumeGL = new BLK_MethodsForGL
            {
                GetTriggerZone = GetVolumeTriggerZone,
                GetCircleTriggerZone = GetVolumeCircle,
                GetZoneCategory = GetVolumeCategory,
                GetTriggerZoneMatrix4 = id => Matrix4.Identity
            };

            ConnectAmount = new NodeChangeAmountMethods { AddNewLineID = AddConnect, RemoveLineID = id => Connect.Remove(id) };
            AreaAmount = new NodeChangeAmountMethods { AddNewLineID = AddArea, RemoveLineID = id => AreaInfo.Remove(id) };
            VolumeAmount = new NodeChangeAmountMethods { AddNewLineID = AddVolume, RemoveLineID = id => Volume.Remove(id) };
        }

        private static NodeMoveMethods NullMove()
        {
            NodeMoveMethods m = new NodeMoveMethods();
            m.GetObjPostion_ToCamera = Utils.GetObjPostion_ToCamera_Null;
            m.GetObjAngleY_ToCamera = Utils.GetObjAngleY_ToCamera_Null;
            m.GetObjPostion_ToMove_General = Utils.GetObjPostion_ToMove_General_Null;
            m.SetObjPostion_ToMove_General = Utils.SetObjPostion_ToMove_General_Null;
            m.GetObjRotationAngles_ToMove = Utils.GetObjRotationAngles_ToMove_Null;
            m.SetObjRotationAngles_ToMove = Utils.SetObjRotationAngles_ToMove_Null;
            m.GetObjScale_ToMove = Utils.GetObjScale_ToMove_Null;
            m.SetObjScale_ToMove = Utils.SetObjScale_ToMove_Null;
            m.GetTriggerZoneCategory = Utils.GetTriggerZoneCategory_Null;
            return m;
        }

        private Color NodeColor()
        {
            return Globals.RenderFileBLK ? Globals.NodeColorBLK : Globals.NodeColorHided;
        }

        // ===== raw access helpers =====

        public static byte GetByte(Dictionary<ushort, byte[]> t, ushort id, int off) { return t.ContainsKey(id) ? t[id][off] : (byte)0; }
        public static void SetByte(Dictionary<ushort, byte[]> t, ushort id, int off, byte v) { if (t.ContainsKey(id)) t[id][off] = v; }
        public static float GetFloat(Dictionary<ushort, byte[]> t, ushort id, int off) { return t.ContainsKey(id) ? BitConverter.ToSingle(t[id], off) : 0f; }
        public static void SetFloat(Dictionary<ushort, byte[]> t, ushort id, int off, float v) { if (t.ContainsKey(id)) BitConverter.GetBytes(v).CopyTo(t[id], off); }
        public static uint GetUInt(Dictionary<ushort, byte[]> t, ushort id, int off) { return t.ContainsKey(id) ? BitConverter.ToUInt32(t[id], off) : 0u; }
        public static void SetUInt(Dictionary<ushort, byte[]> t, ushort id, int off, uint v) { if (t.ContainsKey(id)) BitConverter.GetBytes(v).CopyTo(t[id], off); }
        public static byte[] GetBytes(Dictionary<ushort, byte[]> t, ushort id, int off, int len)
        {
            byte[] r = new byte[len];
            if (t.ContainsKey(id)) Array.Copy(t[id], off, r, 0, len);
            return r;
        }
        public static void SetBytes(Dictionary<ushort, byte[]> t, ushort id, int off, int len, byte[] v)
        {
            if (!t.ContainsKey(id) || v == null) return;
            Array.Copy(v, 0, t[id], off, Math.Min(len, v.Length));
        }

        // ===== load / save =====

        public static File_BLK_Group Load(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[fileInfo.Length];
            int read = 0;
            while (read < all.Length)
            {
                int n = file.Read(all, read, all.Length - read);
                if (n <= 0) break;
                read += n;
            }

            File_BLK_Group g = new File_BLK_Group();
            if (all.Length < HeaderSize) return g;
            Array.Copy(all, 0, g.Header, 0, HeaderSize);

            int blockCount = all[0x06];
            int volumeCount = BitConverter.ToUInt16(all, 0x08);
            int areaCount = BitConverter.ToUInt16(all, 0x0A);
            long connectOff = BitConverter.ToUInt32(all, 0x0C);
            long volumeOff = BitConverter.ToUInt32(all, 0x10);
            long areaOff = BitConverter.ToUInt32(all, 0x14);

            volumeCount = Math.Min(volumeCount, Consts.AmountLimitBLKVolume);

            // records cut off by the end of the file are zero-filled
            ReadTable(all, connectOff, blockCount, ConnectSize, g.Connect);
            ReadTable(all, areaOff, areaCount, AreaInfoSize, g.AreaInfo);
            ReadTable(all, volumeOff, volumeCount, VolumeSize, g.Volume);

            long minStart = all.Length, maxEnd = HeaderSize;
            Action<long, int, int> track = (off, cnt, size) =>
            {
                if (cnt <= 0) return;
                if (off < minStart) minStart = off;
                long end = Math.Min(all.Length, off + (long)cnt * size);
                if (end > maxEnd) maxEnd = end;
            };
            track(connectOff, blockCount, ConnectSize);
            track(areaOff, areaCount, AreaInfoSize);
            track(volumeOff, volumeCount, VolumeSize);

            // without records the rest of the file is only the tail, not twice
            if (minStart > HeaderSize && minStart < all.Length)
            {
                g.Gap = new byte[minStart - HeaderSize];
                Array.Copy(all, HeaderSize, g.Gap, 0, g.Gap.Length);
            }
            if (maxEnd < all.Length)
            {
                g.Tail = new byte[all.Length - maxEnd];
                Array.Copy(all, maxEnd, g.Tail, 0, g.Tail.Length);
            }

            g.nextConnect = (ushort)g.Connect.Count;
            g.nextArea = (ushort)g.AreaInfo.Count;
            g.nextVolume = (ushort)g.Volume.Count;
            return g;
        }

        private static void ReadTable(byte[] all, long off, int count, int size, Dictionary<ushort, byte[]> into)
        {
            for (ushort i = 0; i < count; i++)
            {
                byte[] e = new byte[size];
                long p = off + (long)i * size;
                if (p >= 0 && p < all.Length)
                {
                    int avail = (int)Math.Min(size, all.Length - p);
                    Array.Copy(all, p, e, 0, avail);
                }
                into.Add(i, e);
            }
        }

        public void Save(Stream stream, IEnumerable<ushort> connectOrder, IEnumerable<ushort> areaOrder, IEnumerable<ushort> volumeOrder)
        {
            ushort[] c = connectOrder.Where(x => Connect.ContainsKey(x)).ToArray();
            ushort[] a = areaOrder.Where(x => AreaInfo.ContainsKey(x)).ToArray();
            ushort[] v = volumeOrder.Where(x => Volume.ContainsKey(x)).ToArray();

            byte[] h = (byte[])Header.Clone();
            uint connectOff = (uint)(HeaderSize + Gap.Length);
            uint areaOff = connectOff + (uint)(c.Length * ConnectSize);
            uint volumeOff = areaOff + (uint)(a.Length * AreaInfoSize);

            h[0x06] = (byte)Math.Min(255, c.Length);
            BitConverter.GetBytes((ushort)v.Length).CopyTo(h, 0x08);
            BitConverter.GetBytes((ushort)a.Length).CopyTo(h, 0x0A);
            BitConverter.GetBytes(connectOff).CopyTo(h, 0x0C);
            BitConverter.GetBytes(volumeOff).CopyTo(h, 0x10);
            BitConverter.GetBytes(areaOff).CopyTo(h, 0x14);

            stream.Write(h, 0, h.Length);
            if (Gap.Length > 0) stream.Write(Gap, 0, Gap.Length);
            foreach (ushort id in c) stream.Write(Connect[id], 0, ConnectSize);
            foreach (ushort id in a) stream.Write(AreaInfo[id], 0, AreaInfoSize);
            foreach (ushort id in v) stream.Write(Volume[id], 0, VolumeSize);
            if (Tail.Length > 0) stream.Write(Tail, 0, Tail.Length);
        }

        // ===== add entries =====

        private ushort NewId(Dictionary<ushort, byte[]> table, ref ushort next)
        {
            if (next == ushort.MaxValue)
            {
                var free = Utils.AllUshots();
                free.RemoveAll(x => table.ContainsKey(x));
                return free[0];
            }
            return next++;
        }

        private ushort AddConnect()
        {
            ushort id = NewId(Connect, ref nextConnect);
            byte[] e = new byte[ConnectSize];
            for (int i = 4; i < 12; i++) e[i] = 0xFF; // no neighbours
            e[0] = 1;                                 // managed
            Connect.Add(id, e);
            return id;
        }

        private ushort AddArea()
        {
            ushort id = NewId(AreaInfo, ref nextArea);
            byte[] e = new byte[AreaInfoSize];
            for (int i = 4; i < 20; i++) e[i] = 0xFF; // Add/Remove = none
            e[0] = 1;                                 // valid
            AreaInfo.Add(id, e);
            return id;
        }

        private ushort AddVolume()
        {
            ushort id = NewId(Volume, ref nextVolume);
            byte[] e = new byte[VolumeSize];
            e[0x05] = 1;                              // type 1 = XZ quad
            BitConverter.GetBytes(-100f).CopyTo(e, 0x08); // Floor
            BitConverter.GetBytes(400f).CopyTo(e, 0x0C);  // Height
            float[] xz = { -500, -500, 500, -500, 500, 500, -500, 500 };
            for (int i = 0; i < 8; i++) BitConverter.GetBytes(xz[i]).CopyTo(e, 0x14 + i * 4);
            e[0x34] = 1;                              // enabled
            Volume.Add(id, e);
            return id;
        }

        // ===== node text =====

        private int IndexOf(TreeNodeObj.NewAge_BLK_NodeGroup node, ushort id)
        {
            return node == null ? id : node.Nodes.IndexOfKey(id.ToString());
        }

        private string GetConnectText(ushort id)
        {
            if (!Connect.ContainsKey(id)) return Lang.T("BLK Error Connect ID {0}", id);
            if (Globals.TreeNodeRenderHexValues) return BitConverter.ToString(Connect[id]).Replace("-", "_");
            return string.Format(Lang.GetText(eLang.NewFormatNodeTextBLKConnect), IndexOf(DataBase.NodeBLKConnect, id), (Connect[id][0] & 1) != 0 ? Lang.GetText(eLang.NewFormatManaged) : Lang.GetText(eLang.NewFormatNotManaged));
        }

        private string GetAreaText(ushort id)
        {
            if (!AreaInfo.ContainsKey(id)) return Lang.T("BLK Error Area ID {0}", id);
            if (Globals.TreeNodeRenderHexValues) return BitConverter.ToString(AreaInfo[id]).Replace("-", "_");
            return string.Format(Lang.GetText(eLang.NewFormatNodeTextBLKArea), IndexOf(DataBase.NodeBLKArea, id), AreaInfo[id][1]);
        }

        private string GetVolumeText(ushort id)
        {
            if (!Volume.ContainsKey(id)) return Lang.T("BLK Error Volume ID {0}", id);
            if (Globals.TreeNodeRenderHexValues) return BitConverter.ToString(Volume[id]).Replace("-", "_");
            byte type = Volume[id][0x05];
            string shape = type == 1 ? Lang.GetText(eLang.NewFormatShapeQuad) : (type == 2 ? Lang.GetText(eLang.NewFormatShapeCylinder) : Lang.GetText(eLang.NewFormatShapeOther));
            return string.Format(Lang.GetText(eLang.NewFormatNodeTextBLKVolume), IndexOf(DataBase.NodeBLKVolume, id), Volume[id][0x36], Volume[id][0x37], shape);
        }

        // ===== volume geometry =====

        /// <summary>Center of the volume in raw game units (quad: corner average, cylinder: its center), Y = middle of Floor..Floor+Height.</summary>
        public Vector3 GetVolumeCenter(ushort id)
        {
            if (!Volume.ContainsKey(id)) return Vector3.Zero;
            float floor = GetFloat(Volume, id, 0x08), height = GetFloat(Volume, id, 0x0C);
            float cx, cz;
            if (GetByte(Volume, id, 0x05) == 2)
            {
                cx = GetFloat(Volume, id, 0x14); cz = GetFloat(Volume, id, 0x18);
            }
            else
            {
                cx = (GetFloat(Volume, id, 0x14) + GetFloat(Volume, id, 0x1C) + GetFloat(Volume, id, 0x24) + GetFloat(Volume, id, 0x2C)) / 4f;
                cz = (GetFloat(Volume, id, 0x18) + GetFloat(Volume, id, 0x20) + GetFloat(Volume, id, 0x28) + GetFloat(Volume, id, 0x30)) / 4f;
            }
            return new Vector3(cx, floor + height / 2f, cz);
        }

        private Vector3 GetVolumeCenterRender(ushort id)
        {
            Vector3 p = GetVolumeCenter(id) / 100f;
            Utils.ToCameraCheckValue(ref p);
            return p;
        }

        private Vector3[] GetVolumeCenterRaw(ushort id)
        {
            Vector3[] pos = new Vector3[1];
            pos[0] = GetVolumeCenter(id);
            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }

        /// <summary>Moving a volume translates the whole shape by (new center - old center).</summary>
        private void SetVolumeCenterRaw(ushort id, Vector3[] value)
        {
            if (value == null || value.Length < 1 || !Volume.ContainsKey(id)) return;
            Vector3 d = value[0] - GetVolumeCenter(id);
            SetFloat(Volume, id, 0x08, GetFloat(Volume, id, 0x08) + d.Y);
            if (GetByte(Volume, id, 0x05) == 2)
            {
                SetFloat(Volume, id, 0x14, GetFloat(Volume, id, 0x14) + d.X);
                SetFloat(Volume, id, 0x18, GetFloat(Volume, id, 0x18) + d.Z);
            }
            else
            {
                for (int off = 0x14; off <= 0x2C; off += 8)
                {
                    SetFloat(Volume, id, off, GetFloat(Volume, id, off) + d.X);
                    SetFloat(Volume, id, off + 4, GetFloat(Volume, id, off + 4) + d.Z);
                }
            }
        }

        // ===== zone data for the AEV-style renderer (same contract as BaseTriggerZoneGroup) =====

        /// <summary>Same trigger-zone delegates AEV/FSE/SAR/EAR feed to TheRender.RenderTriggerZoneOnlyGroup.</summary>
        public BaseTriggerZoneMethodsForGL VolumeGL { get; private set; }

        private TriggerZoneCategory GetVolumeCategory(ushort id)
        {
            if (!Volume.ContainsKey(id)) return TriggerZoneCategory.Disable;
            byte t = GetByte(Volume, id, 0x05);
            return t == 1 ? TriggerZoneCategory.Category01 : (t == 2 ? TriggerZoneCategory.Category02 : TriggerZoneCategory.Disable);
        }

        // v[0..3] = XZ corners, v[4] = (floor, floor + height); all in render scale (raw / 100)
        private Vector2[] GetVolumeTriggerZone(ushort id)
        {
            Vector2[] v = new Vector2[5];
            TriggerZoneCategory cat = GetVolumeCategory(id);
            if (cat == TriggerZoneCategory.Disable) return v;

            float floor = GetFloat(Volume, id, 0x08), height = GetFloat(Volume, id, 0x0C);
            v[4] = new Vector2(floor / 100f, (floor + height) / 100f);
            if (cat == TriggerZoneCategory.Category01)
            {
                for (int i = 0; i < 4; i++)
                {
                    v[i] = new Vector2(GetFloat(Volume, id, 0x14 + i * 8) / 100f, GetFloat(Volume, id, 0x18 + i * 8) / 100f);
                }
            }
            else
            {
                Vector2 c = new Vector2(GetFloat(Volume, id, 0x14) / 100f, GetFloat(Volume, id, 0x18) / 100f);
                float r = Math.Abs(GetFloat(Volume, id, 0x10)) / 100f;
                v[0] = new Vector2(c.X - r, c.Y - r);
                v[1] = new Vector2(c.X - r, c.Y + r);
                v[2] = new Vector2(c.X + r, c.Y + r);
                v[3] = new Vector2(c.X + r, c.Y - r);
            }
            return v;
        }

        // v[0] = center XZ, v[1] = (floor, top), v[2] = (radius, 0)
        private Vector2[] GetVolumeCircle(ushort id)
        {
            Vector2[] v = new Vector2[3];
            if (GetVolumeCategory(id) == TriggerZoneCategory.Category02)
            {
                float floor = GetFloat(Volume, id, 0x08), height = GetFloat(Volume, id, 0x0C);
                v[0] = new Vector2(GetFloat(Volume, id, 0x14) / 100f, GetFloat(Volume, id, 0x18) / 100f);
                v[1] = new Vector2(floor / 100f, (floor + height) / 100f);
                v[2] = new Vector2(Math.Abs(GetFloat(Volume, id, 0x10)) / 100f, 0f);
            }
            return v;
        }
    }
}

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>Plain holder of the zone delegates (BaseTriggerZoneMethodsForGL is abstract): BLK volumes are drawn by the existing AEV-style zone renderer.</summary>
    public sealed class BLK_MethodsForGL : BaseTriggerZoneMethodsForGL { }
}
