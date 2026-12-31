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
    /// SLD = Slide System file (bio4.exe 1.0.6 patch, "SLIDE" v9): ONE object per file.
    /// 16 byte header, fixed block up to +0x56, then the AEV list (u16 each, count at +0x56).
    /// Type 04 (Swing) is a 0x64 byte file whose swing fields (+0x57..+0x63) overlap the AEV list area.
    /// The entry is kept as one raw 0x77 byte buffer (0x57 + 16 AEVs * 2) exactly like the file,
    /// so the property grid edits the real bytes. Rotations are stored in DEGREES in the file
    /// (the property grid shows radians like ETS, converted there).
    /// The model (NNNN.BIN + NNNN.TPL next to NNNN.SLD) is loaded by SldPreview.
    /// </summary>
    public class File_SLD_Group
    {
        public const int RawSize = 0x77;
        public const int FixedSize = 0x57;
        public const int SwingSize = 0x64;
        public const int MaxAev = 16;

        /// <summary>The entry bytes by internal line id (only id 0 is ever saved).</summary>
        public Dictionary<ushort, byte[]> Lines { get; } = new Dictionary<ushort, byte[]>();
        public ushort IdForNewLine = 0;

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_SLD_Group()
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

        // ===== defaults =====

        public static byte[] NewDefaultEntry()
        {
            byte[] b = new byte[RawSize];
            b[0] = (byte)'S'; b[1] = (byte)'L'; b[2] = (byte)'D';
            b[0x10] = 1;           // type: Move
            b[0x13] = 1;           // what move: position only
            BitConverter.GetBytes(1.0f).CopyTo(b, 0x44);   // duration
            SetU16(b, 0x0A, 0xFFFF);   // barrier AEV: none
            SetU16(b, 0x0E, 0xFFFF);   // respawn AEV: none
            SetU16(b, 0x4A, 0xFFFF);   // AEV index: immediately
            b[0x49] = 1;               // save state: no
            b[0x50] = 1;               // barrier: none
            SetU16(b, 0x51, 0xFFFF);   // message: none
            b[0x53] = 0xFF;            // camera: none
            SetU16(b, 0x54, 0xFFFF);   // sound: none
            return b;
        }

        public static ushort GetU16(byte[] b, int off) { return BitConverter.ToUInt16(b, off); }
        public static void SetU16(byte[] b, int off, int v) { b[off] = (byte)(v & 0xFF); b[off + 1] = (byte)((v >> 8) & 0xFF); }

        // ===== load / save =====

        public static File_SLD_Group Load(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[fileInfo.Length];
            int read = 0;
            while (read < all.Length)
            {
                int n = file.Read(all, read, all.Length - read);
                if (n <= 0) break;
                read += n;
            }

            File_SLD_Group g = new File_SLD_Group();
            byte[] e = new byte[RawSize];
            Array.Copy(all, e, Math.Min(all.Length, RawSize));
            if (e[0x56] > MaxAev && e[0x10] != 4) e[0x56] = MaxAev;
            g.Lines.Add(0, e);
            g.IdForNewLine = 1;
            return g;
        }

        /// <summary>Writes the first entry of the tree (a SLD file holds exactly one).</summary>
        public void Save(Stream stream, IEnumerable<ushort> order)
        {
            ushort id = order.FirstOrDefault(x => Lines.ContainsKey(x));
            if (!Lines.ContainsKey(id)) return;
            byte[] raw = (byte[])Lines[id].Clone();
            raw[0] = (byte)'S'; raw[1] = (byte)'L'; raw[2] = (byte)'D';

            byte[] outb;
            if (raw[0x10] == 4)
            {
                outb = new byte[SwingSize];
                Array.Copy(raw, outb, SwingSize);
                SetU16(outb, 0x0E, 0xFFFF); outb[0x0D] = 0; SetU16(outb, 0x4A, 0xFFFF);
                SetU16(outb, 0x51, 0xFFFF); outb[0x53] = 0xFF; outb[0x56] = 0;
            }
            else
            {
                int count = Math.Min((int)raw[0x56], MaxAev);
                raw[0x56] = (byte)count;
                outb = new byte[FixedSize + 2 * count];
                Array.Copy(raw, outb, outb.Length);
            }
            stream.Write(outb, 0, outb.Length);
        }

        // ===== node methods =====

        public string GetNodeText(ushort ID)
        {
            if (!Lines.ContainsKey(ID)) return Lang.T("SLD Error Internal Line ID {0}", ID);
            if (Globals.TreeNodeRenderHexValues)
            {
                return BitConverter.ToString(Lines[ID], 0, FixedSize).Replace("-", "_");
            }
            string[] names = { "Respawn", "Move", "Mix", "Mix2", "Swing" };
            int t = Lines[ID][0x10];
            return "SLD " + ID + " - Type " + t.ToString("X2") + (t < names.Length ? " (" + names[t] + ")" : "");
        }

        public Color GetNodeColor(ushort ID)
        {
            if (!Globals.RenderFileSLD) return Globals.NodeColorHided;
            return Globals.NodeColorSLD;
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
            Lines.Add(newID, NewDefaultEntry());
            return newID;
        }

        private void RemoveLineID(ushort ID) { Lines.Remove(ID); }

        // ===== field helpers =====

        private float F(ushort id, int off) { return Lines.ContainsKey(id) ? BitConverter.ToSingle(Lines[id], off) : 0f; }
        private void SetF(ushort id, int off, float v) { if (Lines.ContainsKey(id)) BitConverter.GetBytes(v).CopyTo(Lines[id], off); }
        public float GetFloat(ushort id, int off) { return Safe(F(id, off)); }
        private static float Safe(float v) { return (float.IsNaN(v) || float.IsInfinity(v)) ? 0f : v; }
        private const float DegToRad = (float)(Math.PI / 180.0);
        private const float RadToDeg = (float)(180.0 / Math.PI);

        public byte GetByte(ushort id, int off) { return Lines.ContainsKey(id) ? Lines[id][off] : (byte)0; }

        /// <summary>Start position in raw game units.</summary>
        public Vector3 GetStartPosRaw(ushort id) { return new Vector3(F(id, 0x14), F(id, 0x18), F(id, 0x1C)); }
        public Vector3 GetStartRotDeg(ushort id) { return new Vector3(Safe(F(id, 0x20)), Safe(F(id, 0x24)), Safe(F(id, 0x28))); }
        public Vector3 GetTargetPosRaw(ushort id) { return new Vector3(F(id, 0x2C), F(id, 0x30), F(id, 0x34)); }
        public Vector3 GetTargetRotDeg(ushort id) { return new Vector3(Safe(F(id, 0x38)), Safe(F(id, 0x3C)), Safe(F(id, 0x40))); }

        public static Matrix4 RotationFromDegrees(Vector3 deg)
        {
            return Matrix4.CreateRotationX(deg.X * DegToRad) * Matrix4.CreateRotationY(deg.Y * DegToRad) * Matrix4.CreateRotationZ(deg.Z * DegToRad);
        }

        // ===== GL helpers (render scale = raw / 100) =====

        public Vector3 GetPosition(ushort ID) { return GetStartPosRaw(ID) / 100f; }
        public Matrix4 GetAngle(ushort ID) { return RotationFromDegrees(GetStartRotDeg(ID)); }

        // ===== move methods =====

        /// <summary>View > SLD Options > Change To the Target: the gizmo moves the target (types Move / Mix) instead of the start.</summary>
        private bool EditingTarget(ushort ID)
        {
            if (!SldPreview.EditTarget || !Lines.ContainsKey(ID)) return false;
            byte t = GetByte(ID, 0x10);
            return t == 1 || t == 2 || t == 3;
        }

        private bool IsRelative(ushort ID) { return GetByte(ID, 0x12) == 1; }

        private Vector3 GetObjPostion_ToCamera(ushort ID)
        {
            Vector3 position = GetPosition(ID);
            if (EditingTarget(ID))
            {
                Vector3 tp = GetTargetPosRaw(ID);
                position = (IsRelative(ID) ? GetStartPosRaw(ID) + tp : tp) / 100f;
            }
            Utils.ToCameraCheckValue(ref position);
            return position;
        }

        private float GetObjAngleY_ToCamera(ushort ID) { return Safe(F(ID, 0x24)) * DegToRad; }

        private Vector3[] GetObjPostion_ToMove_General(ushort ID)
        {
            Vector3[] pos = new Vector3[1];
            pos[0] = GetStartPosRaw(ID);
            if (EditingTarget(ID))
            {
                Vector3 tp = GetTargetPosRaw(ID);
                pos[0] = IsRelative(ID) ? pos[0] + tp : tp;
            }
            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }

        private void SetObjPostion_ToMove_General(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 1 && EditingTarget(ID))
            {
                Vector3 w = value[0];
                if (IsRelative(ID)) { w -= GetStartPosRaw(ID); }
                SetF(ID, 0x2C, w.X); SetF(ID, 0x30, w.Y); SetF(ID, 0x34, w.Z);
                return;
            }
            if (value != null && value.Length >= 1)
            {
                SetF(ID, 0x14, value[0].X);
                SetF(ID, 0x18, value[0].Y);
                SetF(ID, 0x1C, value[0].Z);
            }
        }

        private Vector3[] GetObjRotationAngles_ToMove(ushort ID)
        {
            Vector3[] v = new Vector3[1];
            Vector3 d = GetStartRotDeg(ID);
            if (EditingTarget(ID)) { d = IsRelative(ID) ? d + GetTargetRotDeg(ID) : GetTargetRotDeg(ID); }
            v[0] = new Vector3(d.X * DegToRad, d.Y * DegToRad, d.Z * DegToRad);
            Utils.ToMoveCheckLimits(ref v);
            return v;
        }

        private void SetObjRotationAngles_ToMove(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 1 && EditingTarget(ID))
            {
                Vector3 w = new Vector3(value[0].X * RadToDeg, value[0].Y * RadToDeg, value[0].Z * RadToDeg);
                if (IsRelative(ID)) { w -= GetStartRotDeg(ID); }
                SetF(ID, 0x38, w.X); SetF(ID, 0x3C, w.Y); SetF(ID, 0x40, w.Z);
                return;
            }
            if (value != null && value.Length >= 1)
            {
                SetF(ID, 0x20, value[0].X * RadToDeg);
                SetF(ID, 0x24, value[0].Y * RadToDeg);
                SetF(ID, 0x28, value[0].Z * RadToDeg);
            }
        }
    }
}
