using System;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class.Anim
{
    /// <summary>
    /// RE4 UHD motion file (.fcv), little endian. Layout taken from bio4.exe
    /// MotionSetCore / HermiteInterpolation / Fcc_get_data_*.
    ///   0x00 u16 frame count, 0x02 u8 track count n, 0x03 u16 kind[n], u8 boneNo[n],
    ///   align 4: u32 size, u32 offset[n] (from file start).
    ///   Each track = X, Y, Z: u16 keys, u16 frame[keys], value[keys * stride].
    /// </summary>
    public sealed class FcvFile
    {
        public sealed class Curve
        {
            public ushort[] Frames;
            public float[] Value, TanIn, TanOut;

            public float Sample(float frame)
            {
                int n = Frames.Length;
                if (n == 0) return 0f;
                if (frame <= Frames[0]) return Value[0];
                if (frame >= Frames[n - 1]) return Value[n - 1];
                int i = 0;
                while (Frames[i + 1] < frame) i++;
                float t = (frame - Frames[i]) / (Frames[i + 1] - Frames[i]);
                float t2 = t * t, t3 = t2 * t, h = 3f * t2 - 2f * t3;
                return Value[i] * (1f - h) + Value[i + 1] * h
                     + TanOut[i] * (t3 - 2f * t2 + t) + TanIn[i + 1] * (t3 - t2);
            }
        }

        public sealed class Track
        {
            public byte Kind;      // low byte of the descriptor: 0x01 root move, 0x40 root turn, 0x02/0x10/0x20 rotation, 0x04 position, 0x08 scale
            public byte Format;    // value encoding (top nibble)
            public byte DataType;  // 6 / 7 = camera data, not a bone
            public byte Bone;
            public Curve X, Y, Z;
        }

        public int FrameCount;
        public Track[] Tracks;

        public static FcvFile Parse(byte[] d)
        {
            if (d == null || d.Length < 8) throw new InvalidDataException("FCV: file too small.");
            int n = d[2];
            int table = (3 * n + 6) & ~3;
            if (table + 4 + 4 * n > d.Length) throw new InvalidDataException("FCV: truncated header.");

            var f = new FcvFile { FrameCount = BitConverter.ToUInt16(d, 0) & 0x3FFF, Tracks = new Track[n] };
            for (int i = 0; i < n; i++)
            {
                ushort desc = BitConverter.ToUInt16(d, 3 + 2 * i);
                var t = new Track
                {
                    Kind = (byte)desc,
                    Format = (byte)(desc >> 12),
                    DataType = (byte)((desc >> 8) & 0xF),
                    Bone = d[3 + 2 * n + i]
                };
                long pos = BitConverter.ToUInt32(d, table + 4 + 4 * i);
                t.X = ReadCurve(d, ref pos, t.Format);
                t.Y = ReadCurve(d, ref pos, t.Format);
                t.Z = ReadCurve(d, ref pos, t.Format);
                f.Tracks[i] = t;
            }
            return f;
        }

        // Format = (value type * 4) + tangent type; types: 0 float, 1 short, 2 sbyte. 0xF = float value only.
        private static Curve ReadCurve(byte[] d, ref long pos, int format)
        {
            if (pos + 2 > d.Length) throw new InvalidDataException("FCV: curve outside the file.");
            int keys = BitConverter.ToUInt16(d, (int)pos);
            pos += 2;
            int valueType = format >> 2, tanType = format & 3;
            bool noTangent = format == 0xF;
            if (!noTangent && (valueType > 2 || tanType > 2)) throw new InvalidDataException("FCV: unknown format " + format);
            int valueSize = noTangent ? 4 : Size(valueType);
            int tanSize = noTangent ? 0 : Size(tanType);
            int stride = valueSize + 2 * tanSize;
            if (pos + keys * (2L + stride) > d.Length) throw new InvalidDataException("FCV: truncated curve.");

            var c = new Curve { Frames = new ushort[keys], Value = new float[keys], TanIn = new float[keys], TanOut = new float[keys] };
            for (int i = 0; i < keys; i++) c.Frames[i] = BitConverter.ToUInt16(d, (int)pos + 2 * i);
            pos += 2 * keys;
            for (int i = 0; i < keys; i++, pos += stride)
            {
                int p = (int)pos;
                c.Value[i] = Read(d, p, noTangent ? 0 : valueType);
                if (noTangent) continue;
                c.TanIn[i] = Read(d, p + valueSize, tanType);
                c.TanOut[i] = Read(d, p + valueSize + tanSize, tanType);
            }
            return c;
        }

        private static int Size(int type) { return type == 0 ? 4 : type == 1 ? 2 : 1; }

        private static float Read(byte[] d, int p, int type)
        {
            if (type == 0) return BitConverter.ToSingle(d, p);
            if (type == 1) return BitConverter.ToInt16(d, p) * 0.0001f;
            return (sbyte)d[p] * 0.0001f;
        }
    }

    /// <summary>.seq: u16 count, u16 flags (bit 0 = loop), then count x { u16 frame in 1/64 units, u16 event }.</summary>
    public sealed class SeqFile
    {
        public bool Loop;
        public float[] Frames;
        public ushort[] Events;

        public static SeqFile Parse(byte[] d)
        {
            if (d == null || d.Length < 4) throw new InvalidDataException("SEQ: file too small.");
            int n = BitConverter.ToUInt16(d, 0);
            if (4 + 4 * n > d.Length) throw new InvalidDataException("SEQ: truncated.");
            var s = new SeqFile { Loop = (d[2] & 1) != 0, Frames = new float[n], Events = new ushort[n] };
            for (int i = 0; i < n; i++)
            {
                s.Frames[i] = BitConverter.ToUInt16(d, 4 + 4 * i) / 64f;
                s.Events[i] = BitConverter.ToUInt16(d, 6 + 4 * i);
            }
            return s;
        }
    }
}
