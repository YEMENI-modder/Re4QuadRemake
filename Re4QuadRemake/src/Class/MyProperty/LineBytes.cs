using System;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>Little endian access to the fields of one entry through its ReturnLine / SetLine methods.</summary>
    internal sealed class LineBytes
    {
        private readonly Func<byte[]> read;
        private readonly Action<byte[]> write;

        public LineBytes(Func<byte[]> read, Action<byte[]> write)
        {
            this.read = read;
            this.write = write;
        }

        public byte Byte(int offset) { return read()[offset]; }
        public sbyte Sbyte(int offset) { return (sbyte)read()[offset]; }
        public ushort Ushort(int offset) { return BitConverter.ToUInt16(read(), offset); }
        public short Short(int offset) { return BitConverter.ToInt16(read(), offset); }
        public int Int(int offset) { return BitConverter.ToInt32(read(), offset); }
        public byte Bit(int offset, int bit) { return (byte)(read()[offset] >> bit & 1); }

        public void Set(int offset, byte value) { Put(offset, new byte[] { value }); }
        public void Set(int offset, sbyte value) { Put(offset, new byte[] { (byte)value }); }
        public void Set(int offset, ushort value) { Put(offset, BitConverter.GetBytes(value)); }
        public void Set(int offset, short value) { Put(offset, BitConverter.GetBytes(value)); }
        public void Set(int offset, int value) { Put(offset, BitConverter.GetBytes(value)); }

        /// <summary>Changes one bit and keeps the other seven.</summary>
        public void SetBit(int offset, int bit, byte value)
        {
            int mask = 1 << bit;
            Set(offset, (byte)(value != 0 ? Byte(offset) | mask : Byte(offset) & ~mask));
        }

        private void Put(int offset, byte[] value)
        {
            byte[] line = read();
            value.CopyTo(line, offset);
            write(line);
        }
    }
}
