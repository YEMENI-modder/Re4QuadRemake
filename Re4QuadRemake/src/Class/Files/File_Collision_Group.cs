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
    /// SAT (player / enemy / camera collision) and EAT (projectile collision) files of RE4 UHD.
    /// Every triangle is one editable entry (a "face" record). Record layout (little endian):
    /// A 0x00, B 0x0C, C 0x18 (3 floats each), Normal 0x24 (3 floats), Blue 0x30, Green 0x31, Red 0x32, Block 0x33.
    /// The group tree, edge tables and the yellow (shared edge) byte are rebuilt on save
    /// (port of JADERLINK's RE4-SAT-EAT-TOOL repack).
    /// </summary>
    public class File_Collision_Group
    {
        public const int RecordSize = 0x34;
        public const int OffA = 0x00, OffB = 0x0C, OffC = 0x18, OffN = 0x24, OffBlue = 0x30, OffGreen = 0x31, OffRed = 0x32, OffBlock = 0x33;

        public bool IsEat { get; private set; }
        public Dictionary<ushort, byte[]> Lines { get; } = new Dictionary<ushort, byte[]>();

        /// <summary>0x80 = container with several collision blocks, 0x20 = single block.</summary>
        public byte Magic = 0x20;
        public ushort Dummy = 0;
        public int BlockCount = 1;
        public ushort IdForNewLine = 0;

        /// <summary>Incremented on every change so the renderer knows when to rebuild its buffers.</summary>
        public int Revision = 0;
        public void Touch() { Revision++; }

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_Collision_Group(bool isEat)
        {
            IsEat = isEat;

            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeText;
            DisplayMethods.GetNodeColor = GetNodeColor;

            MoveMethods = new NodeMoveMethods();
            MoveMethods.GetObjPostion_ToCamera = GetObjPostion_ToCamera;
            MoveMethods.GetObjAngleY_ToCamera = id => 0f;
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

        // ===== raw field access =====

        public Vector3 GetVertex(ushort id, int off)
        {
            byte[] r;
            if (!Lines.TryGetValue(id, out r)) return Vector3.Zero;
            return new Vector3(BitConverter.ToSingle(r, off), BitConverter.ToSingle(r, off + 4), BitConverter.ToSingle(r, off + 8));
        }

        public void SetVertex(ushort id, int off, Vector3 v)
        {
            byte[] r;
            if (!Lines.TryGetValue(id, out r)) return;
            BitConverter.GetBytes(v.X).CopyTo(r, off);
            BitConverter.GetBytes(v.Y).CopyTo(r, off + 4);
            BitConverter.GetBytes(v.Z).CopyTo(r, off + 8);
            Touch();
        }

        public float GetFloat(ushort id, int off) { return Lines.ContainsKey(id) ? BitConverter.ToSingle(Lines[id], off) : 0f; }
        public void SetFloat(ushort id, int off, float v) { if (Lines.ContainsKey(id)) { BitConverter.GetBytes(v).CopyTo(Lines[id], off); Touch(); } }
        public byte GetByte(ushort id, int off) { return Lines.ContainsKey(id) ? Lines[id][off] : (byte)0; }
        public void SetByte(ushort id, int off, byte v) { if (Lines.ContainsKey(id)) { Lines[id][off] = v; Touch(); } }

        public Vector3 Centroid(ushort id)
        {
            return (GetVertex(id, OffA) + GetVertex(id, OffB) + GetVertex(id, OffC)) / 3f;
        }

        /// <summary>Face normal computed from the winding (Blender convention: counter-clockwise = front).</summary>
        public static Vector3 NormalFromWinding(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared < 1e-12f) return new Vector3(0, 1, 0);
            n.Normalize();
            return n;
        }

        /// <summary>Recomputes the stored normal from the geometry, keeping its side (so editing never flips a face by accident).</summary>
        public void RefreshNormalKeepSide(ushort id)
        {
            Vector3 old = GetVertex(id, OffN);
            Vector3 n = NormalFromWinding(GetVertex(id, OffA), GetVertex(id, OffB), GetVertex(id, OffC));
            if (Vector3.Dot(n, old) < 0f) n = -n;
            SetVertex(id, OffN, n);
        }

        /// <summary>The same with the old bytes of the face: the normal stays on the side of the winding where it was, however far a corner went.</summary>
        public void RefreshNormalLike(ushort id, byte[] old)
        {
            Func<int, Vector3> at = o => new Vector3(BitConverter.ToSingle(old, o), BitConverter.ToSingle(old, o + 4), BitConverter.ToSingle(old, o + 8));
            Vector3 a = GetVertex(id, OffA), b = GetVertex(id, OffB), c = GetVertex(id, OffC);
            if (Vector3.Cross(b - a, c - a).LengthSquared < 1e-6f) return; // no area at the moment
            Vector3 n = NormalFromWinding(a, b, c);
            SetVertex(id, OffN, Vector3.Dot(NormalFromWinding(at(OffA), at(OffB), at(OffC)), at(OffN)) < 0f ? -n : n);
        }

        // ===== edit operations =====

        /// <summary>Swaps the face side: normal inverted and B/C swapped (blue &lt;-&gt; red in the 3D view).</summary>
        public void FlipFace(ushort id)
        {
            if (!Lines.ContainsKey(id)) return;
            Vector3 b = GetVertex(id, OffB), c = GetVertex(id, OffC), n = GetVertex(id, OffN);
            SetVertex(id, OffB, c);
            SetVertex(id, OffC, b);
            SetVertex(id, OffN, -n);
        }

        /// <summary>
        /// Connects the given faces: vertices closer than tolerance (game units) are snapped to the same exact position,
        /// closing the gaps between faces placed side by side. A face is left untouched if snapping would collapse it.
        /// Returns the number of vertices moved.
        /// </summary>
        public int WeldFaces(IEnumerable<ushort> ids, float tolerance)
        {
            ushort[] list = ids.Where(i => Lines.ContainsKey(i)).ToArray();
            int[] offs = { OffA, OffB, OffC };

            // cluster all vertices (greedy, first vertex of a cluster is the representative)
            List<Vector3> reps = new List<Vector3>();
            Dictionary<ushort, Vector3[]> result = new Dictionary<ushort, Vector3[]>();
            foreach (ushort id in list)
            {
                Vector3[] nv = new Vector3[3];
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = GetVertex(id, offs[k]);
                    Vector3 rep = v;
                    bool found = false;
                    foreach (Vector3 r in reps)
                    {
                        if ((r - v).Length <= tolerance) { rep = r; found = true; break; }
                    }
                    if (!found) reps.Add(v);
                    nv[k] = rep;
                }
                result[id] = nv;
            }

            int changed = 0;
            foreach (ushort id in list)
            {
                Vector3[] nv = result[id];
                if (nv[0] == nv[1] || nv[1] == nv[2] || nv[0] == nv[2]) continue; // would collapse the face
                for (int k = 0; k < 3; k++)
                {
                    if (GetVertex(id, offs[k]) != nv[k]) { SetVertex(id, offs[k], nv[k]); changed++; }
                }
                RefreshNormalKeepSide(id);
            }
            Touch();
            return changed;
        }

        // ===== load =====

        private static byte[] ReadAll(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[fileInfo.Length];
            int read = 0;
            while (read < all.Length)
            {
                int n = file.Read(all, read, all.Length - read);
                if (n <= 0) break;
                read += n;
            }
            return all;
        }

        public static File_Collision_Group Load(FileStream file, FileInfo fileInfo, bool isEat)
        {
            byte[] all = ReadAll(file, fileInfo);
            File_Collision_Group g = new File_Collision_Group(isEat);
            if (all.Length < 4) return g;

            byte magic = all[0];
            if (magic == 0xFF) throw new InvalidDataException("RE4 VR collision files are not supported (UHD only).");

            List<int> offsets = new List<int>();
            if (magic == 0x80)
            {
                int count = all[1];
                g.Dummy = BitConverter.ToUInt16(all, 2);
                for (int i = 0; i < count; i++) offsets.Add((int)BitConverter.ToUInt32(all, 4 + i * 4));
                g.Magic = 0x80;
            }
            else if (magic == 0x20)
            {
                offsets.Add(0);
                g.Magic = 0x20;
            }
            else throw new InvalidDataException("Invalid SAT/EAT magic: " + magic.ToString("X2"));

            g.BlockCount = Math.Max(1, offsets.Count);
            ushort id = 0;
            for (int b = 0; b < offsets.Count; b++)
            {
                int o = offsets[b];
                if (o + 20 > all.Length) continue;
                int posCount = BitConverter.ToUInt16(all, o + 2);
                int nrmCount = BitConverter.ToUInt16(all, o + 4);
                int edgeCount = BitConverter.ToUInt16(all, o + 6);
                int faceCount = BitConverter.ToUInt16(all, o + 10);

                int posStart = o + 20;
                int nrmStart = posStart + posCount * 12;
                int edgeStart = nrmStart + nrmCount * 12;
                int faceStart = edgeStart + edgeCount * 12;
                if (faceStart + faceCount * 20 > all.Length) throw new InvalidDataException("SAT/EAT file is truncated.");

                for (int f = 0; f < faceCount; f++)
                {
                    int p = faceStart + f * 20;
                    int ia = BitConverter.ToUInt16(all, p), ib = BitConverter.ToUInt16(all, p + 2), ic = BitConverter.ToUInt16(all, p + 4);
                    int inn = BitConverter.ToUInt16(all, p + 6);
                    if (ia >= posCount || ib >= posCount || ic >= posCount) continue;

                    byte[] r = new byte[RecordSize];
                    Array.Copy(all, posStart + ia * 12, r, OffA, 12);
                    Array.Copy(all, posStart + ib * 12, r, OffB, 12);
                    Array.Copy(all, posStart + ic * 12, r, OffC, 12);
                    if (inn < nrmCount) Array.Copy(all, nrmStart + inn * 12, r, OffN, 12);
                    else
                    {
                        Vector3 n = NormalFromWinding(new Vector3(BitConverter.ToSingle(r, OffA), BitConverter.ToSingle(r, OffA + 4), BitConverter.ToSingle(r, OffA + 8)),
                            new Vector3(BitConverter.ToSingle(r, OffB), BitConverter.ToSingle(r, OffB + 4), BitConverter.ToSingle(r, OffB + 8)),
                            new Vector3(BitConverter.ToSingle(r, OffC), BitConverter.ToSingle(r, OffC + 4), BitConverter.ToSingle(r, OffC + 8)));
                        BitConverter.GetBytes(n.X).CopyTo(r, OffN);
                        BitConverter.GetBytes(n.Y).CopyTo(r, OffN + 4);
                        BitConverter.GetBytes(n.Z).CopyTo(r, OffN + 8);
                    }
                    r[OffRed] = all[p + 16];
                    r[OffBlue] = all[p + 18];
                    r[OffGreen] = all[p + 19];
                    r[OffBlock] = (byte)b;
                    if (id == ushort.MaxValue) break;
                    g.Lines.Add(id++, r);
                }
            }
            g.IdForNewLine = id;
            return g;
        }

        // ===== save =====

        private ColFace ToColFace(byte[] r)
        {
            ColFace f = new ColFace();
            f.A = new CVec(BitConverter.ToSingle(r, OffA), BitConverter.ToSingle(r, OffA + 4), BitConverter.ToSingle(r, OffA + 8));
            f.B = new CVec(BitConverter.ToSingle(r, OffB), BitConverter.ToSingle(r, OffB + 4), BitConverter.ToSingle(r, OffB + 8));
            f.C = new CVec(BitConverter.ToSingle(r, OffC), BitConverter.ToSingle(r, OffC + 4), BitConverter.ToSingle(r, OffC + 8));
            f.N = new CVec(BitConverter.ToSingle(r, OffN), BitConverter.ToSingle(r, OffN + 4), BitConverter.ToSingle(r, OffN + 8));
            f.S0 = r[OffBlue]; f.S1 = r[OffGreen]; f.S2 = r[OffRed];
            return f;
        }

        private static CVec Snap(Dictionary<long, CVec> cells, CVec v)
        {
            // vertices closer than ~0.01 game units are the same vertex (float noise after moving faces)
            long key = (((long)Math.Round(v.X / 0.02f) & 0x1FFFFF) << 42) | (((long)Math.Round(v.Y / 0.02f) & 0x1FFFFF) << 21) | ((long)Math.Round(v.Z / 0.02f) & 0x1FFFFF);
            CVec rep;
            if (cells.TryGetValue(key, out rep)) return rep;
            cells[key] = v;
            return v;
        }

        public void Save(Stream stream, IEnumerable<ushort> order)
        {
            List<ushort> ids = order.Where(x => Lines.ContainsKey(x)).ToList();
            int blocks = Magic == 0x80 ? Math.Max(1, BlockCount) : 1;
            Dictionary<long, CVec> cells = new Dictionary<long, CVec>();

            List<byte[]> blockData = new List<byte[]>();
            for (int b = 0; b < blocks; b++)
            {
                List<ColFace> faces = new List<ColFace>();
                foreach (ushort id in ids)
                {
                    byte[] r = Lines[id];
                    int fb = Magic == 0x80 ? Math.Min(r[OffBlock], blocks - 1) : 0;
                    if (fb != b) continue;
                    ColFace f = ToColFace(r);
                    f.A = Snap(cells, f.A); f.B = Snap(cells, f.B); f.C = Snap(cells, f.C);
                    if (f.A.Equals(f.B) || f.B.Equals(f.C) || f.A.Equals(f.C)) continue; // degenerate
                    if (f.N.X == 0f && f.N.Y == 0f && f.N.Z == 0f) f.N = (f.B - f.A).Cross(f.C - f.A).Normalized();
                    faces.Add(f);
                }
                blockData.Add(CollisionPacker.BuildBlock(faces));
            }

            MemoryStream ms = new MemoryStream();
            if (Magic == 0x80)
            {
                int headerLength = 4 + 4 * blocks;
                byte[] header = new byte[headerLength];
                header[0] = 0x80; header[1] = (byte)blocks;
                BitConverter.GetBytes(Dummy).CopyTo(header, 2);
                uint off = (uint)headerLength;
                for (int b = 0; b < blocks; b++)
                {
                    BitConverter.GetBytes(off).CopyTo(header, 4 + b * 4);
                    off += (uint)blockData[b].Length;
                }
                ms.Write(header, 0, header.Length);
            }
            foreach (byte[] d in blockData) ms.Write(d, 0, d.Length);

            long len = ms.Length;
            long pad = ((len / 32) + 1) * 32 - len;
            for (long i = 0; i < pad; i++) ms.WriteByte(0xCD);

            byte[] outBytes = ms.ToArray();
            stream.Write(outBytes, 0, outBytes.Length);
        }

        // ===== node methods =====

        public string GetNodeText(ushort ID)
        {
            if (!Lines.ContainsKey(ID)) return Lang.T("Collision Error Internal Line ID {0}", ID);
            byte[] r = Lines[ID];
            string flags = r[OffBlue].ToString("X2") + "-" + r[OffGreen].ToString("X2") + "-" + r[OffRed].ToString("X2");
            if (Globals.TreeNodeRenderHexValues) return BitConverter.ToString(r).Replace("-", "_");
            return string.Format(Lang.GetText(eLang.CollisionNodeText), IsEat ? "EAT" : "SAT", ID, flags);
        }

        public Color GetNodeColor(ushort ID)
        {
            if (!(IsEat ? Globals.RenderFileEAT : Globals.RenderFileSAT)) return Globals.NodeColorHided;
            return IsEat ? Globals.NodeColorEAT : Globals.NodeColorSAT;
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
            else IdForNewLine++;

            // default: a 2x2 meter vertical barrier (game units are centimeters), facing +Z
            byte[] r = new byte[RecordSize];
            Vector3[] v = { new Vector3(-100, 0, 0), new Vector3(100, 0, 0), new Vector3(100, 200, 0) };
            Vector3 n = NormalFromWinding(v[0], v[1], v[2]);
            for (int i = 0; i < 3; i++)
            {
                BitConverter.GetBytes(v[i].X).CopyTo(r, i * 12);
                BitConverter.GetBytes(v[i].Y).CopyTo(r, i * 12 + 4);
                BitConverter.GetBytes(v[i].Z).CopyTo(r, i * 12 + 8);
            }
            BitConverter.GetBytes(n.X).CopyTo(r, OffN);
            BitConverter.GetBytes(n.Y).CopyTo(r, OffN + 4);
            BitConverter.GetBytes(n.Z).CopyTo(r, OffN + 8);
            Lines.Add(newID, r);
            Touch();
            return newID;
        }

        /// <summary>
        /// Creates the second triangle that completes a quad (wall / floor tile) with the given face:
        /// vertices A, C and D = A + C - B, same normal, same flags. Walls in RE4 collision are normally made of two faces.
        /// </summary>
        public ushort AddCompanionTriangle(ushort firstId)
        {
            ushort id = AddNewLineID();
            byte[] src = Lines[firstId];
            Array.Copy(src, Lines[id], RecordSize);
            Vector3 a = GetVertex(firstId, OffA), b = GetVertex(firstId, OffB), c = GetVertex(firstId, OffC);
            SetVertex(id, OffA, a);
            SetVertex(id, OffB, c);
            SetVertex(id, OffC, a + c - b);
            return id;
        }

        private void RemoveLineID(ushort ID) { Lines.Remove(ID); Touch(); }

        // ===== move methods (position / rotation / scale around the face center) =====

        private readonly Dictionary<ushort, Vector3[]> snapshot = new Dictionary<ushort, Vector3[]>(); // A,B,C,N at drag start

        private void TakeSnapshot(ushort id)
        {
            snapshot[id] = new Vector3[] { GetVertex(id, OffA), GetVertex(id, OffB), GetVertex(id, OffC), GetVertex(id, OffN) };
        }

        private Vector3 GetObjPostion_ToCamera(ushort ID)
        {
            Vector3 p = Centroid(ID) / 100f;
            Utils.ToCameraCheckValue(ref p);
            return p;
        }

        private Vector3[] GetObjPostion_ToMove_General(ushort ID)
        {
            Vector3[] pos = new Vector3[1];
            pos[0] = Centroid(ID);
            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }

        private void SetObjPostion_ToMove_General(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1 || !Lines.ContainsKey(ID)) return;
            Vector3 d = value[0] - Centroid(ID);
            foreach (int off in new int[] { OffA, OffB, OffC }) SetVertex(ID, off, GetVertex(ID, off) + d);
        }

        private Vector3[] GetObjRotationAngles_ToMove(ushort ID)
        {
            TakeSnapshot(ID);
            return new Vector3[] { Vector3.Zero };
        }

        private Vector3[] GetObjScale_ToMove(ushort ID)
        {
            TakeSnapshot(ID);
            return new Vector3[] { Vector3.One };
        }

        private static float Safe(float v) { return (float.IsNaN(v) || float.IsInfinity(v)) ? 0f : v; }

        private void SetObjRotationAngles_ToMove(ushort ID, Vector3[] value)
        {
            Vector3[] s;
            if (value == null || value.Length < 1 || !Lines.ContainsKey(ID) || !snapshot.TryGetValue(ID, out s)) return;
            Matrix4 m = Matrix4.CreateRotationX(Safe(value[0].X)) * Matrix4.CreateRotationY(Safe(value[0].Y)) * Matrix4.CreateRotationZ(Safe(value[0].Z));
            Vector3 c = (s[0] + s[1] + s[2]) / 3f;
            SetVertex(ID, OffA, c + Vector3.TransformVector(s[0] - c, m));
            SetVertex(ID, OffB, c + Vector3.TransformVector(s[1] - c, m));
            SetVertex(ID, OffC, c + Vector3.TransformVector(s[2] - c, m));
            SetVertex(ID, OffN, Vector3.TransformVector(s[3], m));
        }

        private void SetObjScale_ToMove(ushort ID, Vector3[] value)
        {
            Vector3[] s;
            if (value == null || value.Length < 1 || !Lines.ContainsKey(ID) || !snapshot.TryGetValue(ID, out s)) return;
            Vector3 k = new Vector3(Math.Max(0.01f, Safe(value[0].X)), Math.Max(0.01f, Safe(value[0].Y)), Math.Max(0.01f, Safe(value[0].Z)));
            Vector3 c = (s[0] + s[1] + s[2]) / 3f;
            foreach (int i in new int[] { 0, 1, 2 })
            {
                Vector3 d = s[i] - c;
                SetVertex(ID, i == 0 ? OffA : i == 1 ? OffB : OffC, c + new Vector3(d.X * k.X, d.Y * k.Y, d.Z * k.Z));
            }
            RefreshNormalKeepSide(ID);
        }
    }
}
