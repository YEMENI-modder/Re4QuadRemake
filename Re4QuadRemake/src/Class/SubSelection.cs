using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The part of the selected object that was clicked in the 3D view: corners of a trigger zone, or the position / target box
    /// of CAM cameras (several cameras at once, each with its own boxes). Moving then changes only that part.
    /// </summary>
    public static class SubSelection
    {
        [Flags]
        public enum CamPart { None = 0, Position = 1, Target = 2, Both = Position | Target }

        private static bool badLock, itemZone;

        private static Object3D node;
        private static int corners;
        private static readonly Dictionary<Object3D, CamPart> camParts = new Dictionary<Object3D, CamPart>();

        // Blue channel of the picking pass (see MainForm.selectObject). Object lists use 1..28.
        public const int PickCamPosition = 90, PickCamTarget = 91, PickBadLock = 92, PickItemZone = 93, PickEventItemZone = 94, PickCorner = 100;

        public static int CornerPickId(int listId, int corner) { return PickCorner + listId * 4 + corner; }

        public static void Clear() { node = null; corners = 0; camParts.Clear(); badLock = itemZone = false; }

        /// <summary>add (Ctrl): also keep the other corners, or drop this one when it was already chosen.</summary>
        public static void SetCorner(Object3D obj, int corner, bool add)
        {
            int bit = 1 << corner;
            corners = add && ReferenceEquals(node, obj) ? corners ^ bit : bit;
            node = corners == 0 ? null : obj;
            camParts.Clear();
            badLock = itemZone = false;
        }

        /// <summary>The trigger zone of an item (Type 03). The item has its own position, so the zone moves only when it was clicked.</summary>
        public static void SetItemZone(Object3D obj)
        {
            Clear();
            node = obj;
            itemZone = true;
        }

        public static bool IsItemZone(Object3D obj) { return itemZone && Active(obj); }

        public static void SetBadLock(Object3D obj)
        {
            Clear();
            node = obj;
            badLock = true;
        }

        /// <summary>add (Ctrl): the boxes of the other cameras stay chosen. None = the whole camera again.</summary>
        public static void SetCamPart(Object3D obj, CamPart camPart, bool add = false)
        {
            if (!add) Clear();
            node = null;
            corners = 0;
            badLock = itemZone = false;
            if (camPart == CamPart.None) camParts.Remove(obj);
            else camParts[obj] = camPart;
        }

        /// <summary>For a change of the tree selection that must not forget the boxes (the tree clears them).</summary>
        public static void KeepCamParts(Action change)
        {
            KeyValuePair<Object3D, CamPart>[] kept = camParts.Where(p => Selected(p.Key)).ToArray();
            change();
            foreach (var p in kept) if (Selected(p.Key)) SetCamPart(p.Key, p.Value, true);
        }

        private static bool Selected(Object3D obj) { return DataBase.SelectedNodes != null && DataBase.SelectedNodes.ContainsKey(obj.GetHashCode()); }

        private static bool Active(Object3D obj)
        {
            return node != null && ReferenceEquals(node, obj) && Selected(obj);
        }

        /// <summary>Bit n = corner n. 0 when the whole object is meant.</summary>
        public static int CornersOf(Object3D obj) { return IsItemZone(obj) ? 15 : (CollisionCorners.IsFace(obj) ? Globals.CollisionShowCorners : Globals.RenderTriggerZonePoints) && Active(obj) ? corners : 0; }

        /// <summary>The object whose corner or lock was clicked, null when there is none.</summary>
        public static Object3D Node { get { return Active(node) ? node : null; } }

        /// <summary>
        /// The lock of a BadLock event, not its trigger zone. Without a zone (a lock that is there from the start) the lock is
        /// the only thing to move, so it is meant as soon as the event is selected.
        /// </summary>
        public static bool IsBadLock(Object3D obj)
        {
            if (!BadLock.Visible || !BadLock.IsLock(obj)) return false;
            return Active(obj) && badLock || CornersOf(obj) == 0 && obj.GetTriggerZoneCategory() == Enums.TriggerZoneCategory.Disable;
        }

        /// <summary>The chosen boxes of a camera. None when the whole object is meant.</summary>
        public static CamPart CamPartOf(Object3D obj)
        {
            CamPart part;
            return obj != null && camParts.TryGetValue(obj, out part) && Selected(obj) ? part : CamPart.None;
        }

        /// <summary>The first selected camera with a chosen box, null when there is none.</summary>
        public static Object3D CamNode { get { return camParts.Count == 0 || DataBase.SelectedNodes == null ? null : DataBase.SelectedNodes.Values.OfType<Object3D>().FirstOrDefault(o => CamPartOf(o) != CamPart.None); } }

        // ---------------------------------------------------------------- moving, for everything that moves the selected objects

        /// <summary>GetObjPostion_ToMove_General of the chosen part: the target when only that box of a camera is meant.</summary>
        public static Vector3[] GetMovePosition(Object3D obj)
        {
            if (CamPartOf(obj) != CamPart.Target) return obj.GetObjPostion_ToMove_General();
            var methods = DataBase.NodeCAM.PropertyMethods;
            ushort id = obj.ObjLineRef;
            return new[] { new Vector3(methods.ReturnTargetX(id), methods.ReturnTargetY(id), methods.ReturnTargetZ(id)) };
        }

        /// <summary>The same place in view units.</summary>
        public static Vector3 GetViewPosition(Object3D obj)
        {
            if (IsItemZone(obj))
            {
                Vector3[] zone = obj.GetObjPostion_ToMove_General();
                return new Vector3(zone[6].X, zone[5].Y, zone[6].Z) / 100f;
            }
            return CamPartOf(obj) == CamPart.Target ? DataBase.NodeCAM.MethodsForGL.GetCameraTarget(obj.ObjLineRef) : obj.GetObjPosition_ToCamera();
        }

        public static void SetMovePosition(Object3D obj, Vector3[] value)
        {
            CamPart part = CamPartOf(obj);
            if (part == CamPart.None || part == CamPart.Both) { obj.SetObjPostion_ToMove_General(value); return; }
            var methods = DataBase.NodeCAM.PropertyMethods;
            ushort id = obj.ObjLineRef;
            Vector3 target = value[0];
            if (part == CamPart.Position)
            {
                // moving the camera takes its target along: put that one back
                target = new Vector3(methods.ReturnTargetX(id), methods.ReturnTargetY(id), methods.ReturnTargetZ(id));
                obj.SetObjPostion_ToMove_General(value);
            }
            methods.SetTargetX(id, target.X);
            methods.SetTargetY(id, target.Y);
            methods.SetTargetZ(id, target.Z);
        }
    }
}
