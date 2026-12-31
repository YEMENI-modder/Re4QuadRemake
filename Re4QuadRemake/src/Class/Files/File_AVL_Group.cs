using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using System.IO;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src;
using SimpleEndianBinaryIO;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// One AVL "Lock" entry: a fixed 128-byte template found by searching the raw
    /// file bytes for the "Number of Aev--" label (there is no file-level header
    /// or count - AVL locks are located purely by this text search, reverse
    /// engineered from the reference RE4-AVL-Editor Python tool). The label text
    /// itself never changes; only the 7 value bytes inside each template change.
    /// Layout (128 bytes total), each field starts at a multiple of 16:
    ///   0   "Number of Aev--\0"      value byte at +15  -> AevNumber
    ///   16  "Key ID________\0\0"     value byte at +30  -> KeyID
    ///   32  "lock message---\0"      value byte at +47  -> LockMessage
    ///   48  "lock sound-----\0"      value byte at +63  -> LockSound
    ///   64  "lock camera----\0"      value byte at +79  -> LockCamera
    ///   80  "unlock message-\0"      value byte at +95  -> UnlockMessage
    ///   96  "unlock sound---\0"      value byte at +111 -> UnlockSound
    ///   112 ">>>>>>>>>>>>>>>>"       16-byte separator, kept verbatim
    /// </summary>
    public class AvlLockRecord
    {
        public const int Size = 128;
        public byte[] Raw = new byte[Size];

        /// <summary>true = V8 entry (variable length, see AvlV8); Raw then holds the serialized entry</summary>
        public bool V8;

        public byte AevNumber
        {
            get { if (V8) { return Raw.Length > 6 ? Raw[6] : (byte)0; } return Raw[15]; }
            set { if (V8) { if (Raw.Length > 6) Raw[6] = value; } else { Raw[15] = value; } }
        }
        /// <summary>V8 entries have a list of keys (count at 8, 4 bytes each from 9): the first one, 0 without keys.</summary>
        public byte KeyID
        {
            get { if (V8) { return HasV8Key ? Raw[9] : (byte)0; } return Raw[30]; }
            set { if (V8) { if (HasV8Key) Raw[9] = value; } else { Raw[30] = value; } }
        }
        private bool HasV8Key { get { return Raw.Length > 9 && Raw[8] > 0; } }
        public byte LockMessage { get => Raw[47]; set => Raw[47] = value; }
        public byte LockSound { get => Raw[63]; set => Raw[63] = value; }
        public byte LockCamera { get => Raw[79]; set => Raw[79] = value; }
        public byte UnlockMessage { get => Raw[95]; set => Raw[95] = value; }
        public byte UnlockSound { get => Raw[111]; set => Raw[111] = value; }
    }

    /// <summary>
    /// RE4 .AVL file (door lock / key data). Not a fixed-header binary format -
    /// locks are 128-byte templates located anywhere in the file by searching for
    /// the "Number of Aev--" label text, reverse engineered from JADERLINK's
    /// reference RE4-AVL-Editor (Python) tool. No coordinates (same as DSE).
    /// </summary>
    public class File_AVL_Group : BaseGroup
    {
        /// <summary>
        /// The search needle is 15 bytes ("Number of Aev--"), matching the reference
        /// tool's _load() exactly - NOT 16 bytes with a trailing \0. The template used
        /// when adding a new lock DOES have a \0 right after (byte 15 of the 128-byte
        /// record), but that null is part of the record layout, not part of what gets
        /// searched for. Searching for 16 bytes here would never match any real file.
        /// </summary>
        public static readonly byte[] LabelMarker = Encoding.ASCII.GetBytes("Number of Aev--");

        private static readonly byte[] Template = BuildTemplate();

        private static byte[] BuildTemplate()
        {
            byte[] t = new byte[AvlLockRecord.Size];
            for (int i = 0; i < t.Length; i++) t[i] = 0x00;

            WriteLabel(t, 0, "Number of Aev--");
            WriteLabel(t, 16, "Key ID________");
            WriteLabel(t, 32, "lock message---");
            WriteLabel(t, 48, "lock sound-----");
            WriteLabel(t, 64, "lock camera----");
            WriteLabel(t, 80, "unlock message-");
            WriteLabel(t, 96, "unlock sound---");
            for (int i = 112; i < 128; i++) t[i] = 0x3E;

            return t;
        }

        private static void WriteLabel(byte[] buffer, int offset, string text)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            Array.Copy(bytes, 0, buffer, offset, bytes.Length);
        }

        public List<AvlLockRecord> Locks = new List<AvlLockRecord>();

        /// <summary>
        /// bytes before the first lock and after the last one, preserved verbatim
        /// (AVL locks can sit anywhere inside a larger file with unrelated data
        /// around them - same reasoning as DSE.EndFile)
        /// </summary>
        public byte[] BeforeFirstLock = new byte[0];
        public byte[] AfterLastLock = new byte[0];

        public ushort IdForNewLock = 0;

        /// <summary>true when this file is in the V8 format (only possible when unlocked); false = classic V1</summary>
        public bool V8 = AvlV8.Enabled;
        public byte[] V8Header = AvlV8.DefaultHeader();

        public File_AVL_Group()
        {
            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeTextInternal;
            DisplayMethods.GetNodeColor = GetNodeColorInternal;

            MoveMethods = new NodeMoveMethods();
            MoveMethods.GetObjPostion_ToCamera = GetObjPostion_ToCameraInternal;
            MoveMethods.GetObjAngleY_ToCamera = Utils.GetObjAngleY_ToCamera_Null;
            MoveMethods.GetObjPostion_ToMove_General = Utils.GetObjPostion_ToMove_General_Null;
            MoveMethods.SetObjPostion_ToMove_General = Utils.SetObjPostion_ToMove_General_Null;
            MoveMethods.GetObjRotationAngles_ToMove = Utils.GetObjRotationAngles_ToMove_Null;
            MoveMethods.SetObjRotationAngles_ToMove = Utils.SetObjRotationAngles_ToMove_Null;
            MoveMethods.GetObjScale_ToMove = Utils.GetObjScale_ToMove_Null;
            MoveMethods.SetObjScale_ToMove = Utils.SetObjScale_ToMove_Null;
            MoveMethods.GetTriggerZoneCategory = Utils.GetTriggerZoneCategory_Null;

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewLockID;
            ChangeAmountMethods.RemoveLineID = RemoveLockID;

            Methods = new NewAge_AVL_Methods();
            SetBaseMethods(Methods);
            WireLockMethods();
        }

        /// <summary>
        /// Where the lock is shown in the 3D view / where the camera (Orbit, Auto Move, gizmo) focuses.
        /// AVL has no coordinates of its own: it is the world origin, unless View > AVL Option >
        /// "Place at AEV Location" is on - then it is the position of the AEV the lock is linked to
        /// (AevNumber). Shared by TheRender and the camera so both always agree.
        /// </summary>
        public OpenTK.Vector3 GetAevLocationForLock(ushort ID)
        {
            if (!Globals.RenderAvlAtAevLocation) { return OpenTK.Vector3.Zero; }
            if (ID >= Locks.Count) { return OpenTK.Vector3.Zero; }
            if (DataBase.FileAEV == null || DataBase.NodeAEV == null || DataBase.NodeAEV.MoveMethods == null
                || DataBase.NodeAEV.MoveMethods.GetObjPostion_ToCamera == null) { return OpenTK.Vector3.Zero; }

            ushort aevId = Locks[ID].AevNumber;
            if (!DataBase.FileAEV.Lines.ContainsKey(aevId)) { return OpenTK.Vector3.Zero; }

            OpenTK.Vector3 position = DataBase.NodeAEV.MoveMethods.GetObjPostion_ToCamera(aevId);
            if (float.IsNaN(position.X) || float.IsInfinity(position.X)
                || float.IsNaN(position.Y) || float.IsInfinity(position.Y)
                || float.IsNaN(position.Z) || float.IsInfinity(position.Z)) { return OpenTK.Vector3.Zero; }
            return position;
        }

        private OpenTK.Vector3 GetObjPostion_ToCameraInternal(ushort ID)
        {
            return GetAevLocationForLock(ID);
        }

        public NewAge_AVL_Methods Methods { get; }
        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        protected override byte[] GetInternalLine(ushort ID)
        {
            if (ID >= Locks.Count) return new byte[AvlLockRecord.Size];
            return Locks[ID].Raw;
        }

        protected override Endianness GetEndianness()
        {
            return Endianness.LittleEndian;
        }

        #region parse

        public void Load(byte[] all)
        {
            Locks.Clear();
            BeforeFirstLock = new byte[0];
            AfterLastLock = new byte[0];

            if (all == null || all.Length == 0)
            {
                return;
            }

            if (AvlV8.Enabled && AvlV8.LooksLikeV8(all))
            {
                V8 = true;
                byte[] header;
                foreach (byte[] raw in AvlV8.SplitEntries(all, out header))
                {
                    Locks.Add(new AvlLockRecord { Raw = raw, V8 = true });
                }
                V8Header = header;
                return;
            }
            V8 = false;

            List<int> positions = new List<int>();
            int pos = 0;
            while (true)
            {
                int idx = IndexOf(all, LabelMarker, pos);
                if (idx < 0) break;
                positions.Add(idx);
                pos = idx + 16; // same stride the reference tool uses to keep scanning
            }

            if (positions.Count == 0)
            {
                // no locks found - keep the whole file as-is so a re-save doesn't
                // corrupt whatever this file actually contains
                BeforeFirstLock = all;
                return;
            }

            BeforeFirstLock = new byte[positions[0]];
            Array.Copy(all, 0, BeforeFirstLock, 0, positions[0]);

            foreach (int start in positions)
            {
                AvlLockRecord rec = new AvlLockRecord();
                int available = Math.Min(AvlLockRecord.Size, all.Length - start);
                Array.Copy(all, start, rec.Raw, 0, available);
                Locks.Add(rec);
            }

            int lastEnd = positions[positions.Count - 1] + AvlLockRecord.Size;
            int tailLen = Math.Max(0, all.Length - lastEnd);
            AfterLastLock = new byte[tailLen];
            if (tailLen > 0)
            {
                Array.Copy(all, lastEnd, AfterLastLock, 0, tailLen);
            }
        }

        private static int IndexOf(byte[] haystack, byte[] needle, int start)
        {
            if (needle.Length == 0 || haystack.Length == 0) return -1;
            int end = haystack.Length - needle.Length;
            for (int i = Math.Max(0, start); i <= end; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j]) { match = false; break; }
                }
                if (match) return i;
            }
            return -1;
        }

        public void WriteTo(Stream stream)
        {
            if (V8)
            {
                stream.Write(V8Header, 0, 16);
                for (int i = 0; i < Locks.Count; i++)
                {
                    if (i > 0) { stream.Write(AvlV8.Separator, 0, 16); }
                    stream.Write(Locks[i].Raw, 0, Locks[i].Raw.Length);
                }
                return;
            }

            if (BeforeFirstLock != null && BeforeFirstLock.Length > 0)
            {
                stream.Write(BeforeFirstLock, 0, BeforeFirstLock.Length);
            }

            foreach (AvlLockRecord rec in Locks)
            {
                stream.Write(rec.Raw, 0, AvlLockRecord.Size);
            }

            if (AfterLastLock != null && AfterLastLock.Length > 0)
            {
                stream.Write(AfterLastLock, 0, AfterLastLock.Length);
            }
        }

        #endregion

        #region methods for nodes

        public string GetNodeTextInternal(ushort ID)
        {
            if (ID >= Locks.Count) return Lang.T("AVL Error Internal Lock ID {0}", ID);

            if (Globals.TreeNodeRenderHexValues)
            {
                return BitConverter.ToString(Locks[ID].Raw).Replace("-", "_");
            }

            AvlLockRecord rec = Locks[ID];

            if (V8)
            {
                AvlV8.Entry e = AvlV8.Parse(rec.Raw);
                return e.Comment.TrimEnd() + " | AEV: 0x" + e.Aev.ToString("X2")
                    + " | Keys: " + (e.Keys.Count == 0 ? "-" : string.Join(",", e.Keys.Select(k => k.Id.ToString("X2"))))
                    + " | Mode: " + e.LockMode
                    + " | AEV list: " + Math.Min(e.Success.Count, e.Failure.Count);
            }

            string keyName = ListBoxProperty.ItemsList.ContainsKey(rec.KeyID)
                ? ListBoxProperty.ItemsList[rec.KeyID].Description
                : Lang.T("Unknown");

            return "AEV: 0x" + rec.AevNumber.ToString("X2")
                + " | Key: 0x" + rec.KeyID.ToString("X2") + " (" + keyName + ")"
                + " | LockMsg: 0x" + rec.LockMessage.ToString("X2")
                + " | LockSnd: 0x" + rec.LockSound.ToString("X2")
                + " | LockCam: 0x" + rec.LockCamera.ToString("X2")
                + " | UnlockMsg: 0x" + rec.UnlockMessage.ToString("X2")
                + " | UnlockSnd: 0x" + rec.UnlockSound.ToString("X2");
        }

        public Color GetNodeColorInternal(ushort ID)
        {
            // NodeColorEntry (used by most other formats: DSE, FSE, LIT, EMI, ESE...) is
            // Color.FromArgb(0x00FFFFFF) - fully transparent (alpha 0). TextRenderer.DrawText
            // doesn't honor alpha the way GDI+ does, so it ends up rendering with whatever
            // color the OS/theme falls back to for a "0 alpha" request, which can shift
            // between renders - this reads as the node text's contrast randomly changing
            // even though nothing about the node itself changed. Using AVL's own fixed,
            // fully-opaque color avoids that entirely.
            return Globals.NodeColorAVL;
        }

        private ushort AddNewLockID()
        {
            if (Locks.Count >= ushort.MaxValue) return ushort.MaxValue;

            AvlLockRecord rec = new AvlLockRecord();
            if (V8)
            {
                rec.V8 = true;
                rec.Raw = AvlV8.NewDefault(Locks.Count + 1).ToBytes();
            }
            else
            {
                Array.Copy(Template, rec.Raw, AvlLockRecord.Size);
            }
            Locks.Add(rec);

            IdForNewLock = (ushort)(Locks.Count - 1);
            return IdForNewLock;
        }

        public void RemoveLockID(ushort ID)
        {
            if (ID >= Locks.Count) return;
            Locks.RemoveAt(ID);
        }

        #endregion

        #region property methods wiring

        private void WireLockMethods()
        {
            Methods.ReturnLine = delegate (ushort ID)
            {
                if (ID >= Locks.Count) return new byte[AvlLockRecord.Size];
                return Locks[ID].Raw;
            };
            Methods.SetLine = delegate (ushort ID, byte[] value)
            {
                if (ID >= Locks.Count || value == null) return;
                if (V8) { Locks[ID].Raw = (byte[])value.Clone(); return; }
                int len = Math.Min(AvlLockRecord.Size, value.Length);
                Array.Copy(value, Locks[ID].Raw, len);
            };

            Methods.ReturnAevNumber = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].AevNumber : (byte)0; };
            Methods.SetAevNumber = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].AevNumber = v; };

            Methods.ReturnKeyID = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].KeyID : (byte)0; };
            Methods.SetKeyID = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].KeyID = v; };

            Methods.ReturnLockMessage = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].LockMessage : (byte)0; };
            Methods.SetLockMessage = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].LockMessage = v; };

            Methods.ReturnLockSound = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].LockSound : (byte)0; };
            Methods.SetLockSound = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].LockSound = v; };

            Methods.ReturnLockCamera = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].LockCamera : (byte)0; };
            Methods.SetLockCamera = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].LockCamera = v; };

            Methods.ReturnUnlockMessage = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].UnlockMessage : (byte)0; };
            Methods.SetUnlockMessage = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].UnlockMessage = v; };

            Methods.ReturnUnlockSound = delegate (ushort ID) { return ID < Locks.Count ? Locks[ID].UnlockSound : (byte)0; };
            Methods.SetUnlockSound = delegate (ushort ID, byte v) { if (ID < Locks.Count) Locks[ID].UnlockSound = v; };
        }

        #endregion
    }
}
