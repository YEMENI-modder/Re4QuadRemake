using System;
using System.Collections.Generic;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>Exact-equality float vector used as a dictionary key (-0 and +0 are the same key).</summary>
    public struct CVec : IEquatable<CVec>
    {
        public float X, Y, Z;

        public CVec(float x, float y, float z) { X = x; Y = y; Z = z; }

        public bool Equals(CVec o) { return o.X == X && o.Y == Y && o.Z == Z; }
        public override bool Equals(object obj) { return obj is CVec o && Equals(o); }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 23 + (X == 0f ? 0 : X.GetHashCode());
                h = h * 23 + (Y == 0f ? 0 : Y.GetHashCode());
                h = h * 23 + (Z == 0f ? 0 : Z.GetHashCode());
                return h;
            }
        }

        public static CVec operator -(CVec a, CVec b) { return new CVec(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static CVec operator +(CVec a, CVec b) { return new CVec(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static CVec operator *(CVec a, float f) { return new CVec(a.X * f, a.Y * f, a.Z * f); }

        public CVec Cross(CVec b) { return new CVec(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
        public float Dot(CVec b) { return X * b.X + Y * b.Y + Z * b.Z; }

        public CVec Normalized()
        {
            float length = (float)Math.Sqrt(X * X + Y * Y + Z * Z);
            return new CVec(X / length, Y / length, Z / length);
        }
    }

    /// <summary>One triangle handed to the packer (positions in game units, N = face normal, S0/S1/S2 = Blue/Green/Red status bytes).</summary>
    public class ColFace
    {
        public CVec A, B, C, N;
        public byte S0, S1, S2;
    }

    /// <summary>
    /// Builds one SAT/EAT block (the "0x20 content": header, positions, normals, edges, faces, group tree)
    /// from a list of triangles. This is a port of JADERLINK's RE4-SAT-EAT-TOOL repack steps
    /// (compress -> floor/slope/wall split -> shared edges (yellow byte) -> quad tree groups), UHD layout only.
    /// </summary>
    public static class CollisionPacker
    {
        private enum FType { Floor, Slope, Wall }

        private class Tri
        {
            public FType Type;
            public byte S0, S1, S2;
            public int PA, PB, PC, PN, EA, EB, EC;
            public CVec A, B, C, N;
            public byte Shared;
        }

        private class Grp
        {
            public float PosX, PosY, PosZ, DimX, DimY, DimZ;
            public float BMinX, BMinZ, BMaxX, BMaxZ;
            public ushort Flag; // 0 none, 1 haveChildren, 2 endGroup
            public List<int> Floor = new List<int>(), Slope = new List<int>(), Wall = new List<int>();
            public int ID, Tier;
            public Grp BrotherNext;
            public Grp C1, C2, C3, C4;
        }

        private class OutGrp
        {
            public Grp Src;
            public List<ushort> Floor = new List<ushort>(), Slope = new List<ushort>(), Wall = new List<ushort>();
            public uint Length, BrotherNextPos;
            public int BrotherNextStartID = -1;
        }

        // ================= public entry =================

        public static byte[] BuildBlock(List<ColFace> faces)
        {
            // 1) compress: unique normals / positions (exact equality)
            List<CVec> normals = new List<CVec>();
            List<CVec> positions = new List<CVec>();
            Dictionary<CVec, int> nIndex = new Dictionary<CVec, int>();
            Dictionary<CVec, int> pIndex = new Dictionary<CVec, int>();
            List<Tri> tris = new List<Tri>(faces.Count);

            foreach (ColFace f in faces)
            {
                Tri t = new Tri();
                t.S0 = f.S0; t.S1 = f.S1; t.S2 = f.S2;
                t.PN = Index(nIndex, normals, f.N);
                t.PA = Index(pIndex, positions, f.A);
                t.PB = Index(pIndex, positions, f.B);
                t.PC = Index(pIndex, positions, f.C);
                t.A = f.A; t.B = f.B; t.C = f.C; t.N = f.N;
                tris.Add(t);
            }

            // 2) edges + type (floor / slope / wall)
            List<CVec> edges = new List<CVec>();
            Dictionary<CVec, int> eIndex = new Dictionary<CVec, int>();
            List<Tri> floor = new List<Tri>(), slope = new List<Tri>(), wall = new List<Tri>();

            foreach (Tri t in tris)
            {
                CVec eA = t.B - t.A;
                CVec eB = t.C - t.B;
                CVec eC = t.A - t.C;
                t.EA = Index(eIndex, edges, eA);
                t.EB = Index(eIndex, edges, eB);
                t.EC = Index(eIndex, edges, eC);

                if (t.A.Y == t.B.Y && t.A.Y == t.C.Y && t.B.Y == t.C.Y)
                {
                    if (t.N.Y > 0.0f) { t.Type = FType.Floor; floor.Add(t); }
                    else { t.Type = FType.Wall; wall.Add(t); } // upside down flat face counts as wall
                }
                else if (t.N.Y >= 0.9845f) { t.Type = FType.Floor; floor.Add(t); }
                else if (t.N.Y <= 0.0f) { t.Type = FType.Wall; wall.Add(t); }
                else if (t.N.Y <= 0.5f) { t.Type = FType.Wall; wall.Add(t); }
                else { t.Type = FType.Slope; slope.Add(t); }
            }

            List<Tri> all = new List<Tri>(tris.Count);
            all.AddRange(floor);
            all.AddRange(slope);
            all.AddRange(wall);

            // 3) shared edges (yellow byte)
            Dictionary<long, List<int>> edgeUse = new Dictionary<long, List<int>>();
            for (int i = 0; i < all.Count; i++)
            {
                AddEdge(edgeUse, all[i].PA, all[i].PB, i);
                AddEdge(edgeUse, all[i].PA, all[i].PC, i);
                AddEdge(edgeUse, all[i].PB, all[i].PC, i);
            }
            for (int i = 0; i < all.Count; i++)
            {
                Tri t = all[i];
                byte shared = 0;
                if (CheckFace(edgeUse, all, positions, i, t.PA, t.PB)) shared |= 0x20; // AB
                if (CheckFace(edgeUse, all, positions, i, t.PB, t.PC)) shared |= 0x40; // BC
                if (CheckFace(edgeUse, all, positions, i, t.PA, t.PC)) shared |= 0x80; // AC
                t.Shared = shared;
            }

            // 4) quad tree groups
            List<OutGrp> groups = BuildGroups(all, positions);

            // 5) serialize
            return Serialize(all, positions, normals, edges, floor.Count, slope.Count, wall.Count, groups);
        }

        private static int Index(Dictionary<CVec, int> dic, List<CVec> list, CVec v)
        {
            int i;
            if (dic.TryGetValue(v, out i)) return i;
            i = list.Count;
            list.Add(v);
            dic[v] = i;
            return i;
        }

        private static long Key(int p1, int p2)
        {
            int lo = Math.Min(p1, p2), hi = Math.Max(p1, p2);
            return ((long)lo << 32) | (uint)hi;
        }

        private static void AddEdge(Dictionary<long, List<int>> dic, int p1, int p2, int tri)
        {
            long k = Key(p1, p2);
            List<int> l;
            if (!dic.TryGetValue(k, out l)) { l = new List<int>(); dic[k] = l; }
            l.Add(tri);
        }

        // ================= shared edge test =================

        private static bool CheckFace(Dictionary<long, List<int>> dic, List<Tri> tris, List<CVec> positions, int i, int p1, int p2)
        {
            bool res = false;
            List<int> list = dic[Key(p1, p2)];
            if (list.Count >= 2)
            {
                foreach (int triID in list)
                {
                    if (triID == i) continue;
                    CVec vA3 = positions[p1];
                    CVec vB3 = positions[p2];
                    CVec vC3 = Third(p1, p2, tris[i]);
                    CVec vF3 = Third(p1, p2, tris[triID]);

                    CVec[] s1, s2;
                    Derive(vA3, vB3, vC3, vF3, tris[i].N, tris[triID].N, out s1, out s2);
                    res |= Collide(s1, s2);

                    if (tris[i].N.Equals(tris[triID].N)) res = true;
                }
            }
            return res;
        }

        private static CVec Third(int p1, int p2, Tri t)
        {
            if (!(t.PA == p1 || t.PA == p2)) return t.A;
            if (!(t.PB == p1 || t.PB == p2)) return t.B;
            if (!(t.PC == p1 || t.PC == p2)) return t.C;
            return new CVec(0, 0, 0);
        }

        private static float Dist(CVec a, CVec b)
        {
            float x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z;
            return (float)Math.Sqrt(Math.Pow(x, 2) + Math.Pow(y, 2) + Math.Pow(z, 2));
        }

        private static void Derive(CVec P1, CVec P2, CVec P3, CVec P4, CVec N1, CVec N2, out CVec[] shape1, out CVec[] shape2)
        {
            float d = Dist(P1, P3);
            float d2 = Dist(P1, P4), d3 = Dist(P2, P3), d4 = Dist(P2, P4);
            if (d2 > d) d = d2;
            if (d3 > d) d = d3;
            if (d4 > d) d = d4;

            CVec e1 = N1 * d;
            CVec e2 = N2 * d;
            shape1 = new CVec[] { P1, P2, P3, P1 + e1, P2 + e1, P3 + e1 };
            shape2 = new CVec[] { P1, P2, P4, P1 + e2, P2 + e2, P4 + e2 };
        }

        private static CVec[] FaceNormals(CVec[] v)
        {
            return new CVec[]
            {
                Nrm(v[0], v[1], v[2]),
                Nrm(v[3], v[4], v[5]),
                Nrm(v[0], v[1], v[3]),
                Nrm(v[1], v[2], v[4]),
                Nrm(v[0], v[2], v[5])
            };
        }

        private static CVec Nrm(CVec p1, CVec p2, CVec p3)
        {
            return (p2 - p1).Cross(p3 - p1).Normalized();
        }

        private static bool Collide(CVec[] a, CVec[] b)
        {
            CVec[] na = FaceNormals(a);
            CVec[] nb = FaceNormals(b);

            foreach (CVec axis in na) if (Separated(a, b, axis)) return false;
            foreach (CVec axis in nb) if (Separated(a, b, axis)) return false;

            foreach (CVec x in na)
                foreach (CVec y in nb)
                    if (Separated(a, b, x.Cross(y))) return false;

            return true;
        }

        private static bool Separated(CVec[] vertsA, CVec[] vertsB, CVec axis)
        {
            if (axis.Equals(new CVec(0, 0, 0))) return false;

            float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
            for (int i = 0; i < 6; i++)
            {
                float aDist = vertsA[i].Dot(axis);
                aMin = aDist < aMin ? aDist : aMin;
                aMax = aDist > aMax ? aDist : aMax;
                float bDist = vertsB[i].Dot(axis);
                bMin = bDist < bMin ? bDist : bMin;
                bMax = bDist > bMax ? bDist : bMax;
            }

            float longSpan = Math.Max(aMax, bMax) - Math.Min(aMin, bMin);
            float sumSpan = aMax - aMin + bMax - bMin;
            return longSpan >= sumSpan;
        }

        // ================= quad tree groups =================

        private static List<OutGrp> BuildGroups(List<Tri> tris, List<CVec> positions)
        {
            float minX = 0, maxX = 0, minY = 0, maxY = 0, minZ = 0, maxZ = 0;
            if (positions.Count > 0)
            {
                minX = maxX = positions[0].X;
                minY = maxY = positions[0].Y;
                minZ = maxZ = positions[0].Z;
            }
            foreach (CVec p in positions)
            {
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
                if (p.Z < minZ) minZ = p.Z;
                if (p.Z > maxZ) maxZ = p.Z;
            }

            // margin so faces on the limit still fall inside the first group
            minX -= 1.11111f; maxX += 1.11111f;
            minY -= 1.11111f; maxY += 1.11111f;
            minZ -= 1.11111f; maxZ += 1.11111f;

            Grp root = new Grp();
            root.ID = 0; root.Tier = 0;
            root.PosX = minX; root.PosY = minY; root.PosZ = minZ;
            root.DimX = Math.Abs(minX - maxX); root.DimY = Math.Abs(minY - maxY); root.DimZ = Math.Abs(minZ - maxZ);
            root.BMinX = minX; root.BMinZ = minZ; root.BMaxX = maxX; root.BMaxZ = maxZ;
            root.Flag = 0;

            Dictionary<int, List<Grp>> byTier = new Dictionary<int, List<Grp>>();
            byTier[0] = new List<Grp> { root };

            int index = 0;
            Split(root, 1, byTier, ref index);

            int lastTier = 0;
            foreach (int k in byTier.Keys) if (k > lastTier) lastTier = k;

            // fill the groups with triangles
            for (int i = 0; i < tris.Count; i++)
            {
                Tri t = tris[i];
                float tMinX = Math.Min(t.A.X, Math.Min(t.B.X, t.C.X));
                float tMaxX = Math.Max(t.A.X, Math.Max(t.B.X, t.C.X));
                float tMinZ = Math.Min(t.A.Z, Math.Min(t.B.Z, t.C.Z));
                float tMaxZ = Math.Max(t.A.Z, Math.Max(t.B.Z, t.C.Z));
                Check(i, t, tMinX, tMinZ, tMaxX, tMaxZ, root, lastTier);
            }

            // drop unnecessary groups
            foreach (Grp g in byTier[lastTier]) g.Flag = 2;

            for (int i = lastTier - 1; i >= 0; i--)
            {
                List<Grp> childTier = new List<Grp>();
                foreach (Grp g in byTier[i])
                {
                    int count = g.Floor.Count + g.Slope.Count + g.Wall.Count;
                    if (count < 10)
                    {
                        g.Flag = 2;
                        g.C1 = g.C2 = g.C3 = g.C4 = null;
                    }
                    else
                    {
                        g.Flag = 1;
                        childTier.Add(g.C1); childTier.Add(g.C2); childTier.Add(g.C3); childTier.Add(g.C4);
                    }
                }
                byTier[i + 1] = childTier;
            }

            // final ordered list (depth first, children 1..4)
            List<OutGrp> result = new List<OutGrp>();
            Flatten(root, result);

            // BrotherNext offsets
            for (int i = 0; i < result.Count; i++)
            {
                if (result[i].BrotherNextStartID > 0)
                {
                    uint pos = result[i].Length;
                    for (int j = i + 1; j < result.Count; j++)
                    {
                        if (result[i].BrotherNextStartID == result[j].Src.ID) break;
                        pos += result[j].Length;
                    }
                    result[i].BrotherNextPos = pos;
                }
            }
            return result;
        }

        private static Grp MakeChild(ref int index, int tier, float px, float py, float pz, float dx, float dy, float dz)
        {
            Grp g = new Grp();
            g.ID = ++index; g.Tier = tier;
            g.PosX = px; g.PosY = py; g.PosZ = pz;
            g.DimX = dx; g.DimY = dy; g.DimZ = dz;
            g.BMinX = px; g.BMinZ = pz; g.BMaxX = px + dx; g.BMaxZ = pz + dz;
            g.Flag = 0;
            return g;
        }

        private static void Split(Grp g, int tier, Dictionary<int, List<Grp>> byTier, ref int index)
        {
            float halfX = g.DimX / 2, halfZ = g.DimZ / 2;

            Grp c1 = MakeChild(ref index, tier, g.PosX, g.PosY, g.PosZ, halfX, g.DimY, halfZ);
            Grp c2 = MakeChild(ref index, tier, g.PosX + halfX, g.PosY, g.PosZ, halfX, g.DimY, halfZ);
            Grp c3 = MakeChild(ref index, tier, g.PosX, g.PosY, g.PosZ + halfZ, halfX, g.DimY, halfZ);
            Grp c4 = MakeChild(ref index, tier, g.PosX + halfX, g.PosY, g.PosZ + halfZ, halfX, g.DimY, halfZ);

            g.C1 = c1; g.C2 = c2; g.C3 = c3; g.C4 = c4;
            c1.BrotherNext = c2; c2.BrotherNext = c3; c3.BrotherNext = c4;

            if (!byTier.ContainsKey(tier)) byTier[tier] = new List<Grp>();
            byTier[tier].Add(c1); byTier[tier].Add(c2); byTier[tier].Add(c3); byTier[tier].Add(c4);

            if (halfX / 2 > 2000 || halfZ / 2 > 2000)
            {
                Split(c1, tier + 1, byTier, ref index);
                Split(c2, tier + 1, byTier, ref index);
                Split(c3, tier + 1, byTier, ref index);
                Split(c4, tier + 1, byTier, ref index);
            }
        }

        private static bool Check(int id, Tri t, float tMinX, float tMinZ, float tMaxX, float tMaxZ, Grp g, int lastTier)
        {
            bool contained = false;

            bool boxHit = tMinX <= g.BMaxX && tMaxX >= g.BMinX && tMinZ <= g.BMaxZ && tMaxZ >= g.BMinZ;
            if (boxHit)
            {
                if (g.Tier == lastTier)
                {
                    contained = BoxTriangle(g, t);
                }
                else
                {
                    bool c1 = Check(id, t, tMinX, tMinZ, tMaxX, tMaxZ, g.C1, lastTier);
                    bool c2 = Check(id, t, tMinX, tMinZ, tMaxX, tMaxZ, g.C2, lastTier);
                    bool c3 = Check(id, t, tMinX, tMinZ, tMaxX, tMaxZ, g.C3, lastTier);
                    bool c4 = Check(id, t, tMinX, tMinZ, tMaxX, tMaxZ, g.C4, lastTier);
                    contained = c1 || c2 || c3 || c4;
                }

                if (contained)
                {
                    if (t.Type == FType.Floor) g.Floor.Add(id);
                    else if (t.Type == FType.Slope) g.Slope.Add(id);
                    else g.Wall.Add(id);
                }
            }
            return contained;
        }

        // same (conservative) 2D separating axis test the original tool uses for box vs triangle on the XZ plane
        private static bool BoxTriangle(Grp g, Tri t)
        {
            float[,] box = new float[5, 2];
            float s1x = g.BMinX, s1z = g.BMinZ;
            float s2x = g.BMinX, s2z = g.BMaxZ;
            float s3x = g.BMaxX, s3z = g.BMinZ;
            float s4x = g.BMaxX, s4z = g.BMaxZ;
            float halfX = Math.Abs(g.BMaxX - g.BMinX) / 2, halfZ = Math.Abs(g.BMaxZ - g.BMinZ) / 2;
            box[0, 0] = g.BMinX + halfX; box[0, 1] = g.BMinZ + halfZ;
            box[1, 0] = s1x; box[1, 1] = s1z;
            box[2, 0] = s2x; box[2, 1] = s2z;
            box[3, 0] = s3x; box[3, 1] = s3z;
            box[4, 0] = s4x; box[4, 1] = s4z;

            float[,] tri = new float[4, 2];
            tri[0, 0] = (t.A.X + t.B.X + t.C.X) / 3; tri[0, 1] = (t.A.Z + t.B.Z + t.C.Z) / 3;
            tri[1, 0] = t.A.X; tri[1, 1] = t.A.Z;
            tri[2, 0] = t.B.X; tri[2, 1] = t.B.Z;
            tri[3, 0] = t.C.X; tri[3, 1] = t.C.Z;

            float[][] nBox = Norms(box);
            float[][] nTri = Norms(tri);

            bool separated = false;
            for (int i = 0; i < nBox.Length; i++)
            {
                float aMin, aMax, bMin, bMax;
                MinMax(box, nBox[i], out aMin, out aMax);
                MinMax(tri, nBox[i], out bMin, out bMax);
                separated = aMax < bMin || bMax < aMin;
                if (separated) break;
            }
            if (!separated)
            {
                for (int j = 1; j < nTri.Length; j++)
                {
                    float aMin, aMax, bMin, bMax;
                    MinMax(box, nTri[j], out aMin, out aMax);
                    MinMax(tri, nTri[j], out bMin, out bMax);
                    separated = aMax < bMin || bMax < aMin;
                    if (separated) break;
                }
            }
            return !separated;
        }

        private static float[][] Norms(float[,] dots)
        {
            int n = dots.GetLength(0);
            List<float[]> res = new List<float[]>();
            for (int i = 1; i < n - 1; i++)
            {
                float dx = dots[i + 1, 0] - dots[i, 0], dy = dots[i + 1, 1] - dots[i, 1];
                res.Add(new float[] { dy, -1 * dx });
            }
            float cx = dots[1, 0] - dots[n - 1, 0], cy = dots[1, 1] - dots[n - 1, 1];
            res.Add(new float[] { cy, -1 * cx });
            return res.ToArray();
        }

        private static void MinMax(float[,] dots, float[] axis, out float min, out float max)
        {
            min = dots[1, 0] * axis[0] + dots[1, 1] * axis[1];
            max = min;
            for (int j = 2; j < dots.GetLength(0); j++)
            {
                float cur = dots[j, 0] * axis[0] + dots[j, 1] * axis[1];
                if (min > cur) min = cur;
                if (cur > max) max = cur;
            }
        }

        private static void Flatten(Grp g, List<OutGrp> list)
        {
            OutGrp o = new OutGrp();
            o.Src = g;
            if (g.Flag == 2)
            {
                foreach (int i in g.Floor) o.Floor.Add((ushort)i);
                foreach (int i in g.Slope) o.Slope.Add((ushort)i);
                foreach (int i in g.Wall) o.Wall.Add((ushort)i);
            }
            if (g.BrotherNext != null) o.BrotherNextStartID = g.BrotherNext.ID;

            int sum = o.Floor.Count + o.Slope.Count + o.Wall.Count;
            o.Length = (uint)(36 + sum * 2 + (sum % 2) * 2);
            list.Add(o);

            if (g.C1 != null) Flatten(g.C1, list);
            if (g.C2 != null) Flatten(g.C2, list);
            if (g.C3 != null) Flatten(g.C3, list);
            if (g.C4 != null) Flatten(g.C4, list);
        }

        // ================= binary writer (UHD, little endian) =================

        private static void PutU16(byte[] b, int off, int v) { b[off] = (byte)v; b[off + 1] = (byte)(v >> 8); }
        private static void PutU32(byte[] b, int off, uint v) { BitConverter.GetBytes(v).CopyTo(b, off); }
        private static void PutF(byte[] b, int off, float v) { BitConverter.GetBytes(v).CopyTo(b, off); }

        private static byte[] Serialize(List<Tri> tris, List<CVec> positions, List<CVec> normals, List<CVec> edges, int floorCount, int slopeCount, int wallCount, List<OutGrp> groups)
        {
            long groupBytes = 0;
            foreach (OutGrp g in groups) groupBytes += g.Length;
            long total = 20 + positions.Count * 12L + normals.Count * 12L + edges.Count * 12L + tris.Count * 20L + groupBytes;
            byte[] buf = new byte[total];

            buf[0] = 0x20;
            buf[1] = 0;
            PutU16(buf, 2, positions.Count);
            PutU16(buf, 4, normals.Count);
            PutU16(buf, 6, edges.Count);
            PutU16(buf, 10, tris.Count);
            PutU16(buf, 12, floorCount);
            PutU16(buf, 14, slopeCount);
            PutU16(buf, 16, wallCount);
            PutU16(buf, 18, groups.Count);

            int p = 20;
            foreach (CVec v in positions) { PutF(buf, p, v.X); PutF(buf, p + 4, v.Y); PutF(buf, p + 8, v.Z); p += 12; }
            foreach (CVec v in normals) { PutF(buf, p, v.X); PutF(buf, p + 4, v.Y); PutF(buf, p + 8, v.Z); p += 12; }
            foreach (CVec v in edges) { PutF(buf, p, v.X); PutF(buf, p + 4, v.Y); PutF(buf, p + 8, v.Z); p += 12; }

            foreach (Tri t in tris)
            {
                PutU16(buf, p, t.PA);
                PutU16(buf, p + 2, t.PB);
                PutU16(buf, p + 4, t.PC);
                PutU16(buf, p + 6, t.PN);
                PutU16(buf, p + 8, t.EA);
                PutU16(buf, p + 10, t.EB);
                PutU16(buf, p + 12, t.EC);
                // p+14, p+15 = padding (0)
                buf[p + 16] = t.S2;     // Red
                buf[p + 17] = t.Shared; // Yellow (shared edges)
                buf[p + 18] = t.S0;     // Blue
                buf[p + 19] = t.S1;     // Green
                p += 20;
            }

            foreach (OutGrp g in groups)
            {
                Grp s = g.Src;
                PutF(buf, p, s.PosX); PutF(buf, p + 4, s.PosY); PutF(buf, p + 8, s.PosZ);
                PutF(buf, p + 12, s.DimX); PutF(buf, p + 16, s.DimY); PutF(buf, p + 20, s.DimZ);
                PutU16(buf, p + 24, g.Floor.Count);
                PutU16(buf, p + 26, g.Slope.Count);
                PutU16(buf, p + 28, g.Wall.Count);
                PutU16(buf, p + 30, s.Flag);
                PutU32(buf, p + 32, g.BrotherNextPos);
                int q = p + 36;
                foreach (ushort i in g.Floor) { PutU16(buf, q, i); q += 2; }
                foreach (ushort i in g.Slope) { PutU16(buf, q, i); q += 2; }
                foreach (ushort i in g.Wall) { PutU16(buf, q, i); q += 2; }
                p += (int)g.Length;
            }

            return buf;
        }
    }
}
