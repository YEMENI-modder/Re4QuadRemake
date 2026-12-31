using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using SimpleEndianBinaryIO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// one waypoint of the enemy route network.
    /// Raw keeps the exact 16 bytes of the record so untouched files round-trip
    /// byte-perfect; the typed properties read/write straight into it.
    /// File layout: float X, float Y(up), float Z, ushort DistanceTableIndex, ushort ConnectionCount.
    /// Verified against Son of Persia's RTP obj export: he writes Blender Z-up as (X, -Z, Y),
    /// which means the stored floats are already game-native X/Y/Z with Y vertical.
    /// </summary>
    public class RtpNodeRecord
    {
        public byte[] Raw = new byte[16];

        public float FileX
        {
            get { return BitConverter.ToSingle(Raw, 0); }
            set { BitConverter.GetBytes(value).CopyTo(Raw, 0); }
        }

        public float FileY
        {
            get { return BitConverter.ToSingle(Raw, 4); }
            set { BitConverter.GetBytes(value).CopyTo(Raw, 4); }
        }

        public float FileZ
        {
            get { return BitConverter.ToSingle(Raw, 8); }
            set { BitConverter.GetBytes(value).CopyTo(Raw, 8); }
        }

        public ushort DistanceTableIndex
        {
            get { return BitConverter.ToUInt16(Raw, 12); }
            set { BitConverter.GetBytes(value).CopyTo(Raw, 12); }
        }

        public ushort ConnectionCount
        {
            get { return BitConverter.ToUInt16(Raw, 14); }
            set { BitConverter.GetBytes(value).CopyTo(Raw, 14); }
        }

        // game-space helpers (editor convention: Y up, everything /100 for GL)
        public float GameX { get { return FileX; } set { FileX = value; } }
        public float GameY { get { return FileY; } set { FileY = value; } }
        public float GameZ { get { return FileZ; } set { FileZ = value; } }
    }

    public struct RtpDistanceEntry
    {
        public ushort TargetNode;
        public ushort Distance;
    }

    /// <summary>
    /// RE4 UHD "PTR2" route/path file (enemy navigation network).
    /// Header (24 bytes): "PTR2", u16 unknown(always 0), u16 NodeCount,
    /// u16 DistanceCount, u16 ConnectionTableSize(N*N), u32 offsets of
    /// nodes(24) / distances / connection table. Zero padding to 32-byte
    /// multiple at the end is preserved verbatim.
    /// </summary>
    public class File_RTP_Group : BaseGroup
    {
        public const uint Magic = 0x32525450; // 'PTR2'
        public const float UnitScale = 100f;

        public ushort HdrUnk004 = 0;
        public List<RtpNodeRecord> Nodes = new List<RtpNodeRecord>();
        public List<RtpDistanceEntry> Distances = new List<RtpDistanceEntry>();
        public byte[] Connections = new byte[0];
        // Kept from Load() for reference/diagnostics only - WriteTo() no longer writes this
        // verbatim (see WriteTo's own comment on why: it corrupts the file's 32-byte alignment
        // whenever the node count has changed since loading). Padding is recomputed fresh in
        // WriteTo from the actual final size instead.
        private byte[] TrailingPadding = new byte[0];

        public ushort IdForNewNode = 0;

        public File_RTP_Group()
        {
            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeTextInternal;
            DisplayMethods.GetNodeColor = GetNodeColorInternal;

            MoveMethods = new NodeMoveMethods();
            MoveMethods.GetObjPostion_ToCamera = GetNodePos_ToCamera;
            MoveMethods.GetObjAngleY_ToCamera = Utils.GetObjAngleY_ToCamera_Null;
            MoveMethods.GetObjPostion_ToMove_General = GetNodePostion_ToMove;
            MoveMethods.SetObjPostion_ToMove_General = SetNodePostion_ToMove;
            MoveMethods.GetObjRotationAngles_ToMove = Utils.GetObjRotationAngles_ToMove_Null;
            MoveMethods.SetObjRotationAngles_ToMove = Utils.SetObjRotationAngles_ToMove_Null;
            MoveMethods.GetObjScale_ToMove = Utils.GetObjScale_ToMove_Null;
            MoveMethods.SetObjScale_ToMove = Utils.SetObjScale_ToMove_Null;
            MoveMethods.GetTriggerZoneCategory = Utils.GetTriggerZoneCategory_Null;

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewNodeID;
            ChangeAmountMethods.RemoveLineID = RemoveNodeID;

            MethodsForGL = new NewAge_RTP_MethodsForGL();
            MethodsForGL.GetNodePosition = GetNodePositionGL;
            MethodsForGL.GetHasData = delegate (ushort ignore) { return Nodes.Count > 0; };
            MethodsForGL.GetLinkSegments = GetLinkSegmentsGL;

            Methods = new NewAge_RTP_Methods();
            SetBaseMethods(Methods);
            WireNodeMethods();
        }

        public NewAge_RTP_Methods Methods { get; }
        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }
        public NewAge_RTP_MethodsForGL MethodsForGL { get; }

        protected override byte[] GetInternalLine(ushort ID)
        {
            if (ID >= Nodes.Count) return new byte[16];
            return Nodes[ID].Raw;
        }

        protected override Endianness GetEndianness()
        {
            return Endianness.LittleEndian;
        }

        #region parse

        public void Load(byte[] all)
        {
            if (all == null || all.Length < 24)
            {
                throw new InvalidDataException("Invalid RTP file! File is too small.");
            }

            uint magic = BitConverter.ToUInt32(all, 0);
            if (magic != Magic)
            {
                throw new InvalidDataException("Invalid RTP file! Expected magic PTR2, got 0x" + magic.ToString("X8"));
            }

            HdrUnk004 = BitConverter.ToUInt16(all, 4);
            int nodeCount = BitConverter.ToUInt16(all, 6);
            int distCount = BitConverter.ToUInt16(all, 8);
            int connSize = BitConverter.ToUInt16(all, 10);
            uint offNodes = BitConverter.ToUInt32(all, 12);
            uint offDist = BitConverter.ToUInt32(all, 16);
            uint offConn = BitConverter.ToUInt32(all, 20);

            if (offNodes + nodeCount * 16 > all.Length
                || offDist + distCount * 4 > all.Length
                || offConn + connSize > all.Length)
            {
                throw new InvalidDataException("Invalid RTP file! Declared regions exceed the file size.");
            }

            Nodes.Clear();
            Distances.Clear();

            for (int i = 0; i < nodeCount; i++)
            {
                RtpNodeRecord n = new RtpNodeRecord();
                Array.Copy(all, (int)offNodes + i * 16, n.Raw, 0, 16);
                Nodes.Add(n);
            }

            for (int i = 0; i < distCount; i++)
            {
                RtpDistanceEntry e = new RtpDistanceEntry();
                e.TargetNode = BitConverter.ToUInt16(all, (int)offDist + i * 4);
                e.Distance = BitConverter.ToUInt16(all, (int)offDist + i * 4 + 2);
                Distances.Add(e);
            }

            Connections = new byte[nodeCount * nodeCount];
            Array.Copy(all, (int)offConn, Connections, 0, nodeCount * nodeCount);

            int used = (int)(offConn + nodeCount * nodeCount);
            TrailingPadding = new byte[Math.Max(0, all.Length - used)];
            Array.Copy(all, used, TrailingPadding, 0, TrailingPadding.Length);
        }

        public void WriteTo(Stream stream)
        {
            int nodeCount = Nodes.Count;
            int distCount = Distances.Count;

            uint offNodes = 24;
            uint offDist = offNodes + (uint)(nodeCount * 16);
            uint offConn = offDist + (uint)(distCount * 4);

            stream.WriteByte(0x50); stream.WriteByte(0x54); stream.WriteByte(0x52); stream.WriteByte(0x32);
            WriteU16(stream, HdrUnk004);
            WriteU16(stream, (ushort)nodeCount);
            WriteU16(stream, (ushort)distCount);
            WriteU16(stream, (ushort)(nodeCount * nodeCount));
            WriteU32(stream, offNodes);
            WriteU32(stream, offDist);
            WriteU32(stream, offConn);

            for (int i = 0; i < nodeCount; i++)
            {
                stream.Write(Nodes[i].Raw, 0, 16);
            }

            for (int i = 0; i < distCount; i++)
            {
                WriteU16(stream, Distances[i].TargetNode);
                WriteU16(stream, Distances[i].Distance);
            }

            if (Connections != null && Connections.Length > 0)
            {
                stream.Write(Connections, 0, Math.Min(Connections.Length, nodeCount * nodeCount));
            }
            else
            {
                stream.Write(new byte[nodeCount * nodeCount], 0, nodeCount * nodeCount);
            }

            // Trailing padding to a 32-byte boundary. This must be recomputed here from the
            // FINAL written size (offConn + nodeCount*nodeCount), never taken from
            // TrailingPadding as loaded - TrailingPadding's length was fixed at whatever
            // nodeCount the file originally had. If the node count changes after loading (any
            // AddNewNodeID/RemoveNodeID call), the old TrailingPadding no longer lands the file
            // on a 32-byte boundary at all: writing it verbatim either leaves the file short of
            // the boundary or pushes it past the next one, corrupting the file's declared size/
            // alignment on every subsequent save. This is the actual cause of the "crashes and
            // corrupts the file on Save" report - not a one-off glitch, but guaranteed corruption
            // any time the node count differs from what it was when the file was first loaded.
            // Verified against RE4_RTP_REPACK's own FinalFile.FinalRTP: same formula there
            // (allBytes % 32, then pad with (32 - rest) zero bytes), confirming this is the
            // format's real padding rule, not an artifact of how this file happened to load.
            int totalBeforePadding = (int)offConn + nodeCount * nodeCount;
            int rest = totalBeforePadding % 32;
            int padLength = rest == 0 ? 0 : 32 - rest;
            if (padLength > 0)
            {
                stream.Write(new byte[padLength], 0, padLength);
            }
        }

        private static void WriteU16(Stream s, ushort v)
        {
            byte[] b = BitConverter.GetBytes(v);
            s.Write(b, 0, 2);
        }

        private static void WriteU32(Stream s, uint v)
        {
            byte[] b = BitConverter.GetBytes(v);
            s.Write(b, 0, 4);
        }

        #endregion

        #region links and routing

        /// <summary>
        /// ordered (target, distance) pairs belonging to one node, exactly as stored
        /// </summary>
        public List<RtpDistanceEntry> GetNodeEntries(ushort node)
        {
            List<RtpDistanceEntry> r = new List<RtpDistanceEntry>();
            if (node >= Nodes.Count) return r;
            int dti = Nodes[node].DistanceTableIndex;
            int cc = Nodes[node].ConnectionCount;
            for (int i = 0; i < cc; i++)
            {
                int idx = dti + i;
                if (idx < 0 || idx >= Distances.Count) break;
                r.Add(Distances[idx]);
            }
            return r;
        }

        /// <summary>
        /// rebuilds DistanceTableIndex/ConnectionCount from the per-node entry lists,
        /// keeping each node's internal order intact
        /// </summary>
        private void FlattenFromLocalLists(List<List<RtpDistanceEntry>> local)
        {
            Distances.Clear();
            ushort running = 0;
            for (int i = 0; i < Nodes.Count; i++)
            {
                Nodes[i].DistanceTableIndex = running;
                Nodes[i].ConnectionCount = (ushort)local[i].Count;
                for (int k = 0; k < local[i].Count; k++)
                {
                    Distances.Add(local[i][k]);
                    running++;
                }
            }
        }

        public void SnapNode(int node, int anchor)
        {
            if (node == anchor || node < 0 || anchor < 0 || node >= Nodes.Count || anchor >= Nodes.Count) return;

            RtpNodeRecord point = Nodes[node];
            RtpNodeRecord target = Nodes[anchor];
            if (point.GameX == target.GameX && point.GameY == target.GameY && point.GameZ == target.GameZ) return;

            point.GameX = target.GameX;
            point.GameY = target.GameY;
            point.GameZ = target.GameZ;

            bool updatedDistance = false;
            for (int source = 0; source < Nodes.Count; source++)
            {
                int start = Nodes[source].DistanceTableIndex;
                int end = Math.Min(start + Nodes[source].ConnectionCount, Distances.Count);
                for (int i = start; i < end; i++)
                {
                    RtpDistanceEntry edge = Distances[i];
                    if (edge.TargetNode >= Nodes.Count || (source != node && edge.TargetNode != node)) continue;

                    ushort distance = ComputeEdgeDistance(Nodes[source], Nodes[edge.TargetNode]);
                    if (edge.Distance == distance) continue;

                    edge.Distance = distance;
                    Distances[i] = edge;
                    updatedDistance = true;
                }
            }

            if (updatedDistance) RebuildRoutingMatrix();
        }

        private static ushort ComputeEdgeDistance(RtpNodeRecord a, RtpNodeRecord b)
        {
            float dx = a.GameX - b.GameX;
            float dy = a.GameY - b.GameY;
            float dz = a.GameZ - b.GameZ;
            double len = Math.Sqrt(dx * dx + dy * dy + dz * dz) / 10.0;
            long v = (long)Math.Round(len);
            if (v < 1) v = 1;
            if (v > ushort.MaxValue) v = ushort.MaxValue;
            return (ushort)v;
        }

        /// <summary>
        /// two-way link between two nodes using the real 3D distance, then full routing recompute
        /// </summary>
        public void LinkNodes(int a, int b)
        {
            LinkNodes(a, new[] { b });
        }

        public void LinkNodes(int anchor, IEnumerable<int> targets)
        {
            if (anchor < 0 || anchor >= Nodes.Count) return;

            var local = new List<List<RtpDistanceEntry>>();
            for (int i = 0; i < Nodes.Count; i++) local.Add(GetNodeEntries((ushort)i));

            bool changed = false;
            foreach (int target in targets)
            {
                if (target == anchor || target < 0 || target >= Nodes.Count) continue;

                ushort distance = ComputeEdgeDistance(Nodes[anchor], Nodes[target]);
                changed |= AddDirectedLink(local[anchor], (ushort)target, distance);
                changed |= AddDirectedLink(local[target], (ushort)anchor, distance);
            }

            if (changed)
            {
                FlattenFromLocalLists(local);
                RebuildRoutingMatrix();
            }
        }

        private static bool AddDirectedLink(List<RtpDistanceEntry> links, ushort target, ushort distance)
        {
            if (links.Any(link => link.TargetNode == target)) return false;
            links.Add(new RtpDistanceEntry { TargetNode = target, Distance = distance });
            return true;
        }

        /// <summary>
        /// removes the two-way link between two nodes, then full routing recompute
        /// </summary>
        public void UnlinkNodes(int a, int b)
        {
            UnlinkNodes(a, new[] { b });
        }

        public void UnlinkNodes(int anchor, IEnumerable<int> targets)
        {
            if (anchor < 0 || anchor >= Nodes.Count) return;

            var linkedTargets = new HashSet<int>(targets.Where(target => target >= 0 && target < Nodes.Count && target != anchor));
            if (linkedTargets.Count == 0) return;

            var local = new List<List<RtpDistanceEntry>>();
            for (int i = 0; i < Nodes.Count; i++) local.Add(GetNodeEntries((ushort)i));

            int removed = local[anchor].RemoveAll(edge => linkedTargets.Contains(edge.TargetNode));
            foreach (int target in linkedTargets)
                removed += local[target].RemoveAll(edge => edge.TargetNode == anchor);

            if (removed > 0)
            {
                FlattenFromLocalLists(local);
                RebuildRoutingMatrix();
            }
        }

        /// <summary>
        /// Floyd-Warshall over the link graph; writes the next-hop matrix the game uses:
        /// Connections[i*N+j] = neighbor of i that leads toward j (self when unreachable/self)
        /// </summary>
        public void RebuildRoutingMatrix()
        {
            int n = Nodes.Count;
            if (n == 0)
            {
                Connections = new byte[0];
                return;
            }

            const double INF = double.MaxValue;
            var cost = new double[n][];
            var next = new int[n][];

            for (int i = 0; i < n; i++)
            {
                cost[i] = new double[n];
                next[i] = new int[n];
                for (int j = 0; j < n; j++)
                {
                    cost[i][j] = INF;
                    next[i][j] = i;
                }
                cost[i][i] = 0;
            }

            // map every global distance entry back to its owning node via DTI/CC blocks
            int[] owner = new int[Distances.Count];
            for (int i = 0; i < Nodes.Count; i++)
            {
                int dti = Nodes[i].DistanceTableIndex;
                int cc = Nodes[i].ConnectionCount;
                for (int k = 0; k < cc; k++)
                {
                    int idx = dti + k;
                    if (idx >= 0 && idx < owner.Length) owner[idx] = i;
                }
            }

            for (int idx = 0; idx < Distances.Count; idx++)
            {
                RtpDistanceEntry e = Distances[idx];
                int src = owner[idx];
                if (e.TargetNode >= n || e.TargetNode == src) continue;
                double w = e.Distance;
                if (w < cost[src][e.TargetNode])
                {
                    cost[src][e.TargetNode] = w;
                    next[src][e.TargetNode] = e.TargetNode;
                }
            }

            for (int k = 0; k < n; k++)
            {
                double[] via = cost[k];
                for (int i = 0; i < n; i++)
                {
                    double[] row = cost[i];
                    double toIntermediate = row[k];
                    if (toIntermediate == INF) continue;
                    int[] nextRow = next[i];
                    int firstHop = nextRow[k];
                    for (int j = 0; j < n; j++)
                    {
                        if (via[j] == INF) continue;
                        double through = toIntermediate + via[j];
                        if (through < row[j])
                        {
                            row[j] = through;
                            nextRow[j] = firstHop;
                        }
                    }
                }
            }

            // Cells that never got a real update by the k-loop above are still sitting on
            // next[i,j]'s init value (i, the source node itself) - that's an artifact of the
            // initialization, not a real "next hop". Verified against JADERLINK's own
            // RE4_RTP_REPACK/TreeStructure.MakeMatriz: it fills the matrix with 0xFF up front
            // and only overwrites a cell when it actually finds a path, so unreachable stays
            // 0xFF there; and RTPextract.cs reads the format back with
            // "block3[row][column] != 0xFF && block3[row][column] != row" to mean "no route" -
            // i.e. the game/tools treat 0xFF, not the source id, as the real "unreachable"
            // marker. Leaving it as next[i,i]=i here would make every genuinely-unreachable
            // pair look identical to "already at destination" to anything reading the file.
            Connections = new byte[n * n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (i != j && cost[i][j] == INF)
                    {
                        Connections[i * n + j] = 0xFF;
                    }
                    else
                    {
                        Connections[i * n + j] = (byte)next[i][j];
                    }
                }
            }
        }

        #endregion

        #region add/remove nodes

        public ushort AddNewNode(byte initType)
        {
            if (Nodes.Count >= Consts.AmountLimitRTP)
            {
                return ushort.MaxValue;
            }

            RtpNodeRecord n = new RtpNodeRecord();
            // spawn at origin; user moves it into place afterwards
            n.FileX = 0f;
            n.FileY = 0f;
            n.FileZ = 0f;
            n.DistanceTableIndex = 0;
            n.ConnectionCount = 0;
            Nodes.Add(n);

            RebuildRoutingMatrix();
            IdForNewNode = (ushort)(Nodes.Count - 1);
            LastAddedNodeID = IdForNewNode;
            return IdForNewNode;
        }

        /// <summary>
        /// Duplicates a route node at its original coordinates and links the clone to its source.
        /// </summary>
        public ushort DuplicateNode(ushort sourceId)
        {
            if (sourceId >= Nodes.Count || Nodes.Count >= Consts.AmountLimitRTP)
            {
                return ushort.MaxValue;
            }

            RtpNodeRecord src = Nodes[sourceId];
            ushort newId = AddNewNode(0);
            if (newId == ushort.MaxValue || newId == sourceId)
            {
                return ushort.MaxValue;
            }

            RtpNodeRecord dst = Nodes[newId];
            dst.GameX = src.GameX;
            dst.GameY = src.GameY;
            dst.GameZ = src.GameZ;

            LinkNodes(newId, sourceId);
            return newId;
        }

        /// <summary>
        /// Adds several points with the links between them. links[i] = the links of points[i]; their TargetNode is an index
        /// into points. Returns the ID of the first new point, or -1 when they do not all fit.
        /// </summary>
        public int AddNetwork(List<Vector3> points, List<List<RtpDistanceEntry>> links)
        {
            if (Nodes.Count + points.Count > Consts.AmountLimitRTP) return -1;

            int first = Nodes.Count;
            List<List<RtpDistanceEntry>> local = new List<List<RtpDistanceEntry>>();
            for (int i = 0; i < first; i++) local.Add(GetNodeEntries((ushort)i));
            for (int i = 0; i < points.Count; i++)
            {
                Nodes.Add(new RtpNodeRecord { FileX = points[i].X, FileY = points[i].Y, FileZ = points[i].Z });
                local.Add(links[i].ConvertAll(x => new RtpDistanceEntry { TargetNode = (ushort)(x.TargetNode + first), Distance = x.Distance }));
            }

            FlattenFromLocalLists(local);
            RebuildRoutingMatrix();
            IdForNewNode = LastAddedNodeID = (ushort)(Nodes.Count - 1);
            SyncTreeNodesToKeys();
            return first;
        }

        public ushort LastAddedNodeID = 0;

        public void RemoveNodeID(ushort id)
        {
            RemoveNodes(new[] { id });
        }

        public void RemoveNodes(IEnumerable<ushort> ids)
        {
            int count = Nodes.Count;
            var removed = new HashSet<ushort>(ids.Where(id => id < count));
            if (removed.Count == 0) return;

            var originalLinks = new List<RtpDistanceEntry>[count];
            var newIds = new int[count];
            var survivors = new List<RtpNodeRecord>(count - removed.Count);
            for (ushort i = 0; i < count; i++)
            {
                originalLinks[i] = GetNodeEntries(i);
                newIds[i] = -1;
                if (removed.Contains(i)) continue;
                newIds[i] = survivors.Count;
                survivors.Add(Nodes[i]);
            }

            var survivingLinks = new List<List<RtpDistanceEntry>>(survivors.Count);
            for (int source = 0; source < count; source++)
            {
                if (newIds[source] < 0) continue;

                var links = new List<RtpDistanceEntry>();
                var existing = new HashSet<ushort>();
                var pending = new Queue<ushort>();
                var visited = new HashSet<ushort>();
                foreach (RtpDistanceEntry edge in originalLinks[source])
                {
                    ushort target = edge.TargetNode;
                    if (target >= count) continue;
                    if (newIds[target] >= 0)
                    {
                        links.Add(new RtpDistanceEntry { TargetNode = (ushort)newIds[target], Distance = edge.Distance });
                        existing.Add(target);
                    }
                    else if (visited.Add(target))
                    {
                        pending.Enqueue(target);
                    }
                }

                // Follow outgoing edges through deleted nodes until a surviving node is reached.
                while (pending.Count != 0)
                {
                    foreach (RtpDistanceEntry edge in originalLinks[pending.Dequeue()])
                    {
                        ushort target = edge.TargetNode;
                        if (target >= count || target == source) continue;
                        if (newIds[target] < 0)
                        {
                            if (visited.Add(target)) pending.Enqueue(target);
                        }
                        else if (existing.Add(target))
                        {
                            links.Add(new RtpDistanceEntry
                            {
                                TargetNode = (ushort)newIds[target],
                                Distance = ComputeEdgeDistance(Nodes[source], Nodes[target])
                            });
                        }
                    }
                }
                survivingLinks.Add(links);
            }

            Nodes.Clear();
            Nodes.AddRange(survivors);
            FlattenFromLocalLists(survivingLinks);
            RebuildRoutingMatrix();
            SyncTreeNodesToKeys();
        }

        private ushort AddNewNodeID()
        {
            return AddNewNode(0);
        }

        private void RebuildAfterStructureChange()
        {
            // the new/removed node changes only the matrix dimensions; the distance
            // table edges are already up to date, so just recompute the next-hop view
            RebuildRoutingMatrix();
        }

        #endregion

        #region tree sync

        public void SyncTreeNodesToKeys()
        {
            if (DataBase.NodeRTP == null) return;
            TreeNodeCollection nodes = DataBase.NodeRTP.Nodes;
            List<ushort> keys = new List<ushort>();
            for (ushort i = 0; i < Nodes.Count; i++) keys.Add(i);

            bool same = nodes.Count == keys.Count;
            if (same)
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    object o = nodes[i];
                    if (!(o is Object3D obj) || obj.ObjLineRef != keys[i]) { same = false; break; }
                }
            }
            if (same) return;

            nodes.Clear();
            foreach (ushort k in keys)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.RTP, k);
                nodes.Add(o);
            }
            DataBase.NodeRTP.Expand();
        }

        private string GetNodeTextInternal(ushort ID)
        {
            if (ID >= Nodes.Count) return "?";
            return "Node " + ID + " [" + Lang.T("{0} links", Nodes[ID].ConnectionCount) + "]";
        }

        private Color GetNodeColorInternal(ushort ID)
        {
            return Globals.NodeColorRTP;
        }

        #endregion

        #region move methods

        private Vector3 GetNodePos_ToCamera(ushort ID)
        {
            if (ID >= Nodes.Count) return Vector3.Zero;
            Vector3 position = new Vector3(
                Nodes[ID].GameX / UnitScale,
                Nodes[ID].GameY / UnitScale,
                Nodes[ID].GameZ / UnitScale);
            Utils.ToCameraCheckValue(ref position);
            return position;
        }

        private Vector3[] GetNodePostion_ToMove(ushort ID)
        {
            Vector3[] pos = new Vector3[1];
            if (ID < Nodes.Count)
            {
                pos[0] = new Vector3(Nodes[ID].GameX, Nodes[ID].GameY, Nodes[ID].GameZ);
            }
            else
            {
                pos[0] = Vector3.Zero;
            }
            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }

        private void SetNodePostion_ToMove(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1) return;
            if (ID >= Nodes.Count) return;

            Utils.ToMoveCheckLimits(ref value);

            Nodes[ID].GameX = value[0].X;
            Nodes[ID].GameY = value[0].Y;
            Nodes[ID].GameZ = value[0].Z;
        }

        #endregion

        #region GL methods

        private Vector3 GetNodePositionGL(ushort ID)
        {
            if (ID >= Nodes.Count) return Vector3.Zero;
            return new Vector3(
                Nodes[ID].GameX / UnitScale,
                Nodes[ID].GameY / UnitScale,
                Nodes[ID].GameZ / UnitScale);
        }

        /// <summary>
        /// all link segments in GL scale, built from the distance table.
        /// Links are not always mutual (confirmed against JADERLINK's reference
        /// RTPextract tool: a node can have a one-way entry to a lower-index
        /// target with no return entry from that target), so every entry is
        /// walked and only exact duplicate pairs are skipped - filtering on
        /// "t <= i" would silently drop one-way links pointing to a lower index.
        /// </summary>
        public List<(ushort From, ushort To, Vector3 Start, Vector3 End)> GetLinkSegmentsGL()
        {
            var segments = new List<(ushort From, ushort To, Vector3 Start, Vector3 End)>();
            HashSet<long> seenPairs = new HashSet<long>();

            for (int i = 0; i < Nodes.Count; i++)
            {
                ushort dti = Nodes[i].DistanceTableIndex;
                ushort cc = Nodes[i].ConnectionCount;
                for (int k = 0; k < cc; k++)
                {
                    int idx = dti + k;
                    if (idx >= Distances.Count) break;
                    ushort t = Distances[idx].TargetNode;
                    if (t >= Nodes.Count || t == i) continue;

                    long pairKey = (long)Math.Min(i, t) * Nodes.Count + Math.Max(i, t);
                    if (!seenPairs.Add(pairKey)) continue; // already drew this pair (mutual link)

                    segments.Add(((ushort)i, t, GetNodePositionGL((ushort)i), GetNodePositionGL(t)));
                }
            }
            return segments;
        }

        #endregion

        #region property methods wiring

        private void WireNodeMethods()
        {
            Methods.ReturnLine = delegate (ushort ID)
            {
                if (ID >= Nodes.Count) return new byte[16];
                return Nodes[ID].Raw;
            };
            Methods.SetLine = delegate (ushort ID, byte[] value)
            {
                if (ID >= Nodes.Count || value == null) return;
                int len = Math.Min(16, value.Length);
                Array.Copy(value, Nodes[ID].Raw, len);
            };

            Methods.ReturnPosX = delegate (ushort ID) { return ID < Nodes.Count ? Nodes[ID].GameX : 0f; };
            Methods.SetPosX = delegate (ushort ID, float v) { if (ID < Nodes.Count) Nodes[ID].GameX = v; };
            Methods.ReturnPosY = delegate (ushort ID) { return ID < Nodes.Count ? Nodes[ID].GameY : 0f; };
            Methods.SetPosY = delegate (ushort ID, float v) { if (ID < Nodes.Count) Nodes[ID].GameY = v; };
            Methods.ReturnPosZ = delegate (ushort ID) { return ID < Nodes.Count ? Nodes[ID].GameZ : 0f; };
            Methods.SetPosZ = delegate (ushort ID, float v) { if (ID < Nodes.Count) Nodes[ID].GameZ = v; };

            Methods.ReturnDistanceTableIndex = delegate (ushort ID) { return ID < Nodes.Count ? Nodes[ID].DistanceTableIndex : (ushort)0; };
            Methods.SetDistanceTableIndex = delegate (ushort ID, ushort v) { if (ID < Nodes.Count) Nodes[ID].DistanceTableIndex = v; };

            Methods.ReturnConnectionCount = delegate (ushort ID) { return ID < Nodes.Count ? Nodes[ID].ConnectionCount : (ushort)0; };
            Methods.SetConnectionCount = delegate (ushort ID, ushort v) { if (ID < Nodes.Count) Nodes[ID].ConnectionCount = v; };

            Methods.ReturnLinksSummary = delegate (ushort ID)
            {
                if (ID >= Nodes.Count) return "";
                var entries = GetNodeEntries(ID);
                if (entries.Count == 0) return Lang.T("(no links)");
                return string.Join(", ", entries.Select(x => "->" + x.TargetNode + " (" + x.Distance + ")").ToArray());
            };

            Methods.ConnectTo = delegate (ushort ID, ushort target)
            {
                if (ID < Nodes.Count && target < Nodes.Count)
                {
                    LinkNodes(ID, target);
                }
            };

            Methods.DisconnectFrom = delegate (ushort ID, ushort target)
            {
                if (ID < Nodes.Count && target < Nodes.Count)
                {
                    UnlinkNodes(ID, target);
                }
            };

            Methods.ReturnLinkedIds = delegate (ushort ID)
            {
                List<ushort> ids = new List<ushort>();
                if (ID < Nodes.Count)
                {
                    foreach (var e in GetNodeEntries(ID))
                    {
                        ids.Add(e.TargetNode);
                    }
                }
                return ids.ToArray();
            };
        }

        #endregion
    }
}
