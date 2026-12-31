using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.SMX;
using SimpleEndianBinaryIO;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// UHD .SMX file (room object "materials": movement, draw order, culling, colour, texture scroll, LIT LightSwitch).
    /// 16 byte header + 144 byte records, little endian. No coordinates (same as AVL / DSE), so it only lives in the Tree
    /// and in the Property grid; the room is updated from it through FileManager.ApplySmxToRoom().
    /// </summary>
    public class File_SMX_Group : BaseGroup
    {
        public List<SmxEditableEntry> Entries = new List<SmxEditableEntry>();
        public byte[] Header = SmxFileIO.NewHeader();

        public NewAge_SMX_Methods Methods { get; }
        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_SMX_Group()
        {
            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeTextInternal;
            DisplayMethods.GetNodeColor = GetNodeColorInternal;

            MoveMethods = Utils.GetMoveMethodNull();
            MoveMethods.GetObjPostion_ToCamera = GetObjPostion_ToCameraInternal;

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewEntryID;
            ChangeAmountMethods.RemoveLineID = RemoveEntryID;

            Methods = new NewAge_SMX_Methods();
            SetBaseMethods(Methods);
            Methods.ReturnLine = delegate (ushort ID)
            {
                if (ID >= Entries.Count) return new byte[SmxEditableEntry.RecordSize];
                return Entries[ID].Raw;
            };
            Methods.SetLine = delegate (ushort ID, byte[] value)
            {
                if (ID >= Entries.Count || value == null) return;
                Array.Copy(value, Entries[ID].Raw, Math.Min(SmxEditableEntry.RecordSize, value.Length));
            };
        }

        protected override byte[] GetInternalLine(ushort ID)
        {
            if (ID >= Entries.Count) return new byte[SmxEditableEntry.RecordSize];
            return Entries[ID].Raw;
        }

        protected override Endianness GetEndianness() { return Endianness.LittleEndian; }

        public void Load(byte[] all)
        {
            Entries.Clear();
            Header = SmxFileIO.NewHeader();
            if (all == null || all.Length < 0x10) throw new InvalidDataException("The file is too small to be an SMX file.");
            Array.Copy(all, Header, 0x10);
            using (MemoryStream ms = new MemoryStream(all))
            {
                List<byte[]> lines = SmxRawExtract.Extract(ms);   // checks the magic and the size
                for (int i = 0; i < lines.Count && i < SmxFileIO.MaxEntries; i++)
                    Entries.Add(new SmxEditableEntry(lines[i]));
            }
        }

        public List<byte[]> GetLines() { return SmxFileIO.ToLines(Entries); }

        public void WriteTo(Stream stream)
        {
            byte[] h = new byte[0x10];
            Array.Copy(Header, h, Math.Min(Header.Length, 0x10));
            h[0] = 0x10;
            h[1] = (byte)Entries.Count;
            stream.Write(h, 0, h.Length);
            for (int i = 0; i < Entries.Count; i++) stream.Write(Entries[i].Raw, 0, SmxEditableEntry.RecordSize);
        }

        #region methods for nodes

        public string GetNodeTextInternal(ushort ID)
        {
            if (ID >= Entries.Count) return Lang.T("SMX Error Internal ID {0}", ID);
            if (Globals.TreeNodeRenderHexValues) return BitConverter.ToString(Entries[ID].Raw).Replace("-", "_");

            SmxEditableEntry e = Entries[ID];
            string s = string.Format(Lang.GetText(eLang.SmxNodeText), e.UseSMXID.ToString("000"), e.Mode, e.OpacityHierarchy, e.FaceCulling, e.LightSwitch.ToString("X8"));
            Room room = DataBase.SelectedRoom;
            if (room != null)
            {
                int n = room.CountObjectsUsingSmx(e.UseSMXID);
                s += " | " + string.Format(Lang.GetText(eLang.SmxNodeObjectCount), n);
            }
            return s;
        }

        public Color GetNodeColorInternal(ushort ID) { return Globals.NodeColorSMX; }

        /// <summary>Camera target of a record = the first room object that uses it (zero when the room has none).</summary>
        private OpenTK.Vector3 GetObjPostion_ToCameraInternal(ushort ID)
        {
            Room room = DataBase.SelectedRoom;
            OpenTK.Vector3 p;
            if (room != null && ID < Entries.Count && room.TryGetSmxPosition(Entries[ID].UseSMXID, out p)) { return p; }
            return OpenTK.Vector3.Zero;
        }

        private ushort AddNewEntryID()
        {
            if (Entries.Count >= SmxFileIO.MaxEntries) return ushort.MaxValue;
            Entries.Add(SmxEditableEntry.CreateDefault(NextFreeModelNo()));
            return (ushort)(Entries.Count - 1);
        }

        /// <summary>
        /// The game finds a record by its UseSMXID (ModelNo), not by its position, so removing a record does not renumber the
        /// others: room objects that used the removed ID simply get no SMX.
        /// </summary>
        public void RemoveEntryID(ushort ID)
        {
            if (ID >= Entries.Count) return;
            Entries.RemoveAt(ID);
        }

        /// <summary>Smallest UseSMXID (below 250) that no record uses yet.</summary>
        public byte NextFreeModelNo()
        {
            bool[] used = new bool[256];
            for (int i = 0; i < Entries.Count; i++) used[Entries[i].UseSMXID] = true;
            for (int i = 0; i < SmxFileIO.MaxEntries; i++) if (!used[i]) return (byte)i;
            return 0;
        }

        #endregion
    }
}
