using System;
using System.ComponentModel;
using System.Drawing.Design;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>
    /// Shared base for the SHD / BLK property grids: reads and writes the raw record bytes
    /// (little endian) of one entry, addressed by internal line id. Float fields come in two
    /// flavours (decimal / hex bits) switched by the "float as hex" option, like the other formats.
    /// </summary>
    public abstract class NewFormatPropertyBase : BaseProperty, IInternalID
    {
        protected ushort InternalID = ushort.MaxValue;
        protected abstract System.Collections.Generic.Dictionary<ushort, byte[]> Table { get; }
        protected abstract GroupType Group { get; }

        public ushort GetInternalID() { return InternalID; }
        public GroupType GetGroupType() { return Group; }

        protected void Init(ushort id, UpdateMethods um)
        {
            InternalID = id;
            updateMethods = um;
            SetThis(this);
            SetFloatType(Globals.PropertyGridUseHexFloat);
        }

        protected byte[] Raw { get { var t = Table; byte[] r = null; if (t == null || !t.TryGetValue(InternalID, out r)) return null; return r; } }
        protected byte B(int off) { var r = Raw; return r == null ? (byte)0 : r[off]; }
        protected void SetB(int off, byte v) { var r = Raw; if (r != null) r[off] = v; }
        protected float F(int off) { var r = Raw; return r == null ? 0f : BitConverter.ToSingle(r, off); }
        protected void SetF(int off, float v) { var r = Raw; if (r != null) BitConverter.GetBytes(v).CopyTo(r, off); }
        protected uint U(int off) { var r = Raw; return r == null ? 0u : BitConverter.ToUInt32(r, off); }
        protected void SetU(int off, uint v) { var r = Raw; if (r != null) BitConverter.GetBytes(v).CopyTo(r, off); }
        protected byte[] A(int off, int len)
        {
            byte[] res = new byte[len]; var r = Raw;
            if (r != null) Array.Copy(r, off, res, 0, len);
            return res;
        }
        protected void SetA(int off, int len, byte[] v)
        {
            var r = Raw;
            if (r != null && v != null) Array.Copy(v, 0, r, off, Math.Min(len, v.Length));
        }
    }
}
