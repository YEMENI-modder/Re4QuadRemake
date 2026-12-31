using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>
    /// Bridges the editor's LIT data (DataBase.FileLIT: Light Groups = cuts, Light Entries = lights) and the
    /// lighting emulation in Re4LitLighting.cs. Picks which group (cut) lights the room and builds a LitCut from it.
    /// </summary>
    internal static class LitSceneBuilder
    {
        /// <summary>
        /// GroupOrderID of the last LIT group / LIT entry the user selected in the tree. Sticky: selecting
        /// something else keeps lighting the room with the last chosen group. -1 = nothing chosen yet.
        /// </summary>
        private static int stickyGroup = -1;

        /// <summary>
        /// Light Entries (internal ids) that "Type 6 to Camera" put on the camera: in Show In Game they take the camera position
        /// and look direction instead of their own, so the flash light can be judged as seen from Leon. Editor-only, never saved.
        /// </summary>
        public static readonly HashSet<ushort> CameraBoundLights = new HashSet<ushort>();

        /// <summary>Set by MainForm: returns { camera position (render units), camera look direction (normalised) }.</summary>
        public static Func<OpenTK.Vector3[]> CameraPoseProvider;

        /// <summary>GroupOrderID of the group that is currently lighting the room (-1 = unknown yet).</summary>
        public static int ActiveGroup = -1;

        /// <summary>True when the LIT entry belongs to the group that lights the room (or when that is not known yet).</summary>
        public static bool IsInActiveGroup(ushort entryId)
        {
            if (ActiveGroup < 0) return true;
            var lit = DataBase.FileLIT;
            if (lit == null || !lit.LightEntrys.GroupConnection.ContainsKey(entryId)) return true;
            return lit.LightEntrys.GroupConnection[entryId].GroupOrderID == ActiveGroup;
        }

        /// <summary>Internal id of the LIT light (Light Entry) the user selected last (sticky, like stickyGroup); -1 = none yet.</summary>
        private static int stickyEntryId = -1;
        /// <summary>Internal ids of the lights of the cut built last, in the same order as LitCut.Lights (index = SMX LightSwitch bit).</summary>
        private static List<ushort> lastLightIds = new List<ushort>();

        /// <summary>Called when a tree node gets selected: remembers it when it is a LIT light.</summary>
        public static void NoteSelectedNode(TreeNode node)
        {
            Object3D o = node as Object3D;
            if (o != null && o.Parent != null && o.Parent == DataBase.NodeLIT_Entrys) stickyEntryId = o.ObjLineRef;
        }

        /// <summary>
        /// SMX LightSwitch bit of the light selected last, when that light belongs to the group that lights the room
        /// (bit = its index in the cut, 0..31).
        /// </summary>
        public static bool TryGetSelectedLightBit(out int bit)
        {
            bit = -1;
            if (stickyEntryId < 0) return false;
            ulong sig; int g;
            LitCut cut = BuildCurrentCut(out sig, out g);   // refreshes lastLightIds for the active group
            if (cut == null) return false;
            int idx = lastLightIds.IndexOf((ushort)stickyEntryId);
            if (idx < 0 || idx >= 32 || idx >= cut.Lights.Count) return false;
            bit = idx;
            return true;
        }

        /// <summary>
        /// True when the Light Group (internal id) is hidden in the editor: H / Hide Selected on its tree node, or
        /// View > Hide Options > LIT Groups. A hidden group stops lighting the room (no colours, no fog), like a room without LIT.
        /// </summary>
        private static bool IsGroupHidden(ushort groupInternalId)
        {
            if (!Globals.RenderFileLIT_Groups) return true;
            if (DataBase.HiddenNodes.Count == 0 || DataBase.NodeLIT_Groups == null) return false;
            foreach (TreeNode n in DataBase.NodeLIT_Groups.Nodes)
            {
                Object3D o = n as Object3D;
                if (o != null && o.ObjLineRef == groupInternalId) return DataBase.HiddenNodes.ContainsKey(n.GetHashCode());
            }
            return false;
        }

        /// <summary>Internal ids of the Light Entries hidden in the editor (H / Hide Selected, or View > Hide Options > LIT Entries).</summary>
        private static HashSet<ushort> GetHiddenEntryIds()
        {
            var hidden = new HashSet<ushort>();
            if (DataBase.NodeLIT_Entrys == null) return hidden;
            bool all = !Globals.RenderFileLIT_Entrys;
            if (!all && DataBase.HiddenNodes.Count == 0) return hidden;
            foreach (TreeNode n in DataBase.NodeLIT_Entrys.Nodes)
            {
                Object3D o = n as Object3D;
                if (o == null) continue;
                if (all || DataBase.HiddenNodes.ContainsKey(n.GetHashCode())) hidden.Add(o.ObjLineRef);
            }
            return hidden;
        }

        private static ulong cachedSignature = 0;
        private static LitCut cachedCut = null;

        /// <summary>
        /// Builds the cut that currently lights the room, or null when there is no usable UHD LIT data.
        /// signature changes whenever the chosen group or any byte of it (header or lights) changes, so the
        /// caller can re-bake only when needed.
        /// </summary>
        public static LitCut BuildCurrentCut(out ulong signature, out int groupOrderId)
        {
            signature = 0;
            groupOrderId = -1;

            var lit = DataBase.FileLIT;
            if (lit == null) { CameraBoundLights.Clear(); }
            if (lit == null || lit.GetRe4Version != Re4Version.UHD) return null;

            var groups = lit.LightGroups;
            var entries = lit.LightEntrys;
            if (groups.Lines.Count == 0) return null;

            // 1) which group (cut)
            int fromSelection = GetGroupFromSelection(lit);
            if (fromSelection >= 0) stickyGroup = fromSelection;

            int order = -1;
            if (stickyGroup >= 0 && groups.GetExistGroupID((ushort)stickyGroup)) order = stickyGroup;
            else if (groups.GetExistGroupID(Globals.LIT_SelectedGroup)) order = Globals.LIT_SelectedGroup;
            else order = groups.InternalID_GroupOrderID.Values.Min();

            ushort groupInternalId = 0;
            bool found = false;
            foreach (var kv in groups.InternalID_GroupOrderID)
            {
                if (kv.Value == order) { groupInternalId = kv.Key; found = true; break; }
            }
            if (!found) return null;

            if (IsGroupHidden(groupInternalId)) return null;   // hidden Light Group: the room is shown without its lighting / fog

            byte[] envRaw = groups.Lines[groupInternalId];
            if (envRaw == null || envRaw.Length < LitEnv.Size) return null;

            // 2) lights of that group, in the order the game reads them
            var orderedIds = entries.GroupConnection
                .Where(x => x.Value.GroupOrderID == order && entries.Lines.ContainsKey(x.Key))
                .OrderBy(x => x.Value.EntryOrderID)
                .Select(x => x.Key)
                .Where(k => entries.Lines[k] != null && entries.Lines[k].Length >= LitLight.Size)
                .ToList();
            var ordered = orderedIds.Select(k => entries.Lines[k]).ToList();
            lastLightIds = orderedIds;
            HashSet<ushort> hiddenEntries = GetHiddenEntryIds();

            groupOrderId = order;
            ActiveGroup = order;

            // signature (FNV-1a 64) of everything the cut depends on, computed BEFORE parsing so an unchanged cut is free
            ulong h = 14695981039346656037UL;
            h = Mix(h, (ulong)order);
            h = Mix(h, envRaw, LitEnv.Size);
            OpenTK.Vector3[] camPose = (CameraBoundLights.Count > 0 && CameraPoseProvider != null) ? CameraPoseProvider() : null;
            for (int i = 0; i < ordered.Count; i++)
            {
                h = Mix(h, ordered[i], LitLight.Size);
                if (camPose != null && CameraBoundLights.Contains(orderedIds[i]))   // camera-bound light: follows the camera, so the cut changes with it
                {
                    h = Mix(h, Bits(camPose[0].X)); h = Mix(h, Bits(camPose[0].Y)); h = Mix(h, Bits(camPose[0].Z));
                    h = Mix(h, Bits(camPose[1].X)); h = Mix(h, Bits(camPose[1].Y)); h = Mix(h, Bits(camPose[1].Z));
                }
                h = Mix(h, hiddenEntries.Contains(orderedIds[i]) ? 1UL : 0UL);   // hidden light: part of the signature so the room is re-baked
                if (ordered[i][0x1C] == 2)   // SMD-object-parented light: position and direction come from that SMD object's pose
                {
                    SmdObjectPose pose = FindSmdPose((ushort)(BitConverter.ToUInt32(ordered[i], 0x20) & 0xFFFF));
                    if (pose != null)
                    {
                        h = Mix(h, Bits(pose.PosX)); h = Mix(h, Bits(pose.PosY)); h = Mix(h, Bits(pose.PosZ));
                        h = Mix(h, Bits(pose.AngX)); h = Mix(h, Bits(pose.AngY)); h = Mix(h, Bits(pose.AngZ));
                        h = Mix(h, Bits(pose.ScaleX)); h = Mix(h, Bits(pose.ScaleY)); h = Mix(h, Bits(pose.ScaleZ));
                    }
                    else h = Mix(h, 0xDEADUL);
                }
                if (ordered[i][0x1C] == 3)   // ETS-parented light: its position comes from the ETS entry
                {
                    var ets = DataBase.FileETS;
                    ushort etsId = (ushort)(BitConverter.ToUInt32(ordered[i], 0x20) & 0xFFFF);
                    if (ets != null && ets.ETS_ID_List.ContainsKey(etsId) && ets.ETS_ID_List[etsId].Count > 0)
                    {
                        byte[] line = ets.Lines[ets.ETS_ID_List[etsId][0]];
                        if (line != null && line.Length >= 0x28) h = Mix(h, line, 0x28);
                    }
                    else h = Mix(h, 0xDEADUL);
                }
            }
            signature = h;
            if (cachedCut != null && cachedSignature == h) return cachedCut;

            LitCut cut = new LitCut();
            cut.Env = LitEnv.Parse(envRaw);
            for (int i = 0; i < ordered.Count; i++)
            {
                LitLight light = LitLight.Parse(ordered[i]);
                ResolveParent(light);
                if (camPose != null && CameraBoundLights.Contains(orderedIds[i]))
                {
                    // "Type 6 to Camera": the light sits on the camera and looks where it looks (game units = render units * 100)
                    light.PX = camPose[0].X * 100f; light.PY = camPose[0].Y * 100f; light.PZ = camPose[0].Z * 100f;
                    light.DirX = camPose[1].X; light.DirY = camPose[1].Y; light.DirZ = camPose[1].Z;
                    light.ParentNote = "Type 6 to Camera";
                }
                if (hiddenEntries.Contains(orderedIds[i])) light.Disabled = true;   // keeps its index (SMX LightSwitch bit) but lights nothing
                cut.Lights.Add(light);
            }
            cachedCut = cut;
            cachedSignature = h;
            return cut;
        }

        /// <summary>
        /// Parent rules of Show In Game (the editor has no Leon / enemies / runtime objects):
        ///   Parent 02 = SMD object (game: SmdGetGroupObjPtr(low 16 bits of ParentNo), i.e. scrObjTbl[WorkNo], WorkNo = SMD line SmxID):
        ///               the light position is local to that object, so it is scaled, rotated and moved like the object
        ///               (same order as the room loader: scale, rotate, translate) and the light direction is rotated with it.
        ///               The part number (high 16 bits) is ignored (the root part is used). If the room has no SMD object with
        ///               that number the light stays at its own position.
        ///   Parent 03 = ETM model: the light stands at the position of the ETS entry whose ETS ID is the low 16 bits of
        ///               ParentNo (LIT byte 0x20 = "Parent ID"), when that ETS file is open. Rotation / scale of the model and the
        ///               part number (high 16 bits, LIT byte 0x22) are ignored: the usual local position is 0,0,0.
        ///   Parent 04 = cObj of the game's runtime object manager (ObjMgr block index). Those objects are created while the
        ///               game runs (items, effects, SMD objects...), so their block number cannot be known in the editor:
        ///               the light stays at its own position.
        ///   Parent 01 = Leon (flashlight) and every other value = like Parent 00: the light stays at its own position
        ///               and keeps its direction, so it can be seen and edited on the map.
        /// A light is never skipped because of its parent.
        /// </summary>
        /// <summary>Pose of the SMD object with that WorkNo (SmxID) in the room that is open, or null.</summary>
        private static SmdObjectPose FindSmdPose(ushort workNo)
        {
            Room room = DataBase.SelectedRoom;
            if (room == null || room.SmdObjectPoses == null) return null;
            SmdObjectPose pose;
            return room.SmdObjectPoses.TryGetValue(workNo, out pose) ? pose : null;
        }

        /// <summary>The light as Show In Game uses it: parsed and with its parent applied (an ETS / SMD parent moves it).</summary>
        internal static LitLight ParseResolved(byte[] raw)
        {
            LitLight l = LitLight.Parse(raw);
            ResolveParent(l);
            return l;
        }

        /// <summary>
        /// Position of a Light Entry in the 3D view for Show In Game, in render units (game units / 100): the position the
        /// light really has once its parent is applied. A light attached to an ETS stands where the ETS is, but its own
        /// position is only the offset from it (usually 0,0,0), so drawing / picking the marker at the own position
        /// put it far from the light. false when the entry can not be read (the caller then uses its own position).
        /// </summary>
        internal static bool TryGetResolvedPosition(ushort id, out OpenTK.Vector3 position)
        {
            position = OpenTK.Vector3.Zero;
            var lit = DataBase.FileLIT;
            byte[] raw;
            if (lit == null || lit.GetRe4Version != Re4Version.UHD) return false;
            if (!lit.LightEntrys.Lines.TryGetValue(id, out raw) || raw == null || raw.Length < LitLight.Size) return false;
            LitLight l = ParseResolved(raw);
            position = new OpenTK.Vector3(l.PX, l.PY, l.PZ) / 100f;
            return true;
        }

        private static void ResolveParent(LitLight l)
        {
            if (l.ParentType == 0) return;

            if (l.ParentType == 2)
            {
                ushort smdNo = (ushort)(l.ParentNo & 0xFFFF);
                SmdObjectPose pose = FindSmdPose(smdNo);
                if (pose != null)
                {
                    OpenTK.Matrix4 rot = OpenTK.Matrix4.CreateRotationX(pose.AngX)
                                       * OpenTK.Matrix4.CreateRotationY(pose.AngY)
                                       * OpenTK.Matrix4.CreateRotationZ(pose.AngZ);
                    OpenTK.Vector4 p = new OpenTK.Vector4(l.PX * pose.ScaleX, l.PY * pose.ScaleY, l.PZ * pose.ScaleZ, 1f) * rot;
                    l.PX = p.X + pose.PosX;
                    l.PY = p.Y + pose.PosY;
                    l.PZ = p.Z + pose.PosZ;

                    OpenTK.Vector3 d = new OpenTK.Vector3(l.DirX, l.DirY, l.DirZ);
                    if (d.LengthSquared > 0f)
                    {
                        d = OpenTK.Vector3.TransformVector(d, rot);
                        d.Normalize();
                        l.DirX = d.X; l.DirY = d.Y; l.DirZ = d.Z;
                    }
                    l.ParentNote = "SMD object " + smdNo + " found";
                    return;
                }
                l.ParentNote = "SMD object " + smdNo + " not found -> own position";
                return;
            }

            if (l.ParentType == 3)
            {
                var ets = DataBase.FileETS;
                ushort etsId = (ushort)(l.ParentNo & 0xFFFF);
                if (ets != null && ets.GetRe4Version == Re4Version.UHD && ets.ETS_ID_List.ContainsKey(etsId) && ets.ETS_ID_List[etsId].Count > 0)
                {
                    byte[] line = ets.Lines[ets.ETS_ID_List[etsId][0]];
                    if (line != null && line.Length >= 0x28)
                    {
                        l.PX += BitConverter.ToSingle(line, 0x1C);
                        l.PY += BitConverter.ToSingle(line, 0x20);
                        l.PZ += BitConverter.ToSingle(line, 0x24);
                        l.ParentNote = "ETS id " + etsId + " found";
                        return;
                    }
                }
                l.ParentNote = "ETS id " + etsId + " not found -> own position";
                return;
            }

            l.ParentNote = l.ParentType == 1 ? "parent is Leon -> own position"
                         : l.ParentType == 4 ? "parent is a runtime object (ObjMgr) -> own position"
                         : "parent " + l.ParentType + " -> own position";
        }

        private static int GetGroupFromSelection(Files.File_LIT_Group lit)
        {
            Object3D node = DataBase.LastSelectNode as Object3D;
            if (node == null || node.Parent == null) return -1;

            if (node.Parent == DataBase.NodeLIT_Groups)
            {
                ushort id = node.ObjLineRef;
                if (lit.LightGroups.InternalID_GroupOrderID.ContainsKey(id))
                    return lit.LightGroups.InternalID_GroupOrderID[id];
            }
            else if (node.Parent == DataBase.NodeLIT_Entrys)
            {
                ushort id = node.ObjLineRef;
                if (lit.LightEntrys.GroupConnection.ContainsKey(id))
                    return lit.LightEntrys.GroupConnection[id].GroupOrderID;
            }
            return -1;
        }

        private static ulong Bits(float f) { return BitConverter.ToUInt32(BitConverter.GetBytes(f), 0); }

        private static ulong Mix(ulong h, ulong v)
        {
            for (int i = 0; i < 8; i++) { h ^= (v >> (i * 8)) & 0xFF; h *= 1099511628211UL; }
            return h;
        }

        private static ulong Mix(ulong h, byte[] data, int length)
        {
            for (int i = 0; i < length; i++) { h ^= data[i]; h *= 1099511628211UL; }
            return h;
        }
    }
}
