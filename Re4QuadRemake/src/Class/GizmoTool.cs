using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Connects the Gizmo with the selected objects: where it is drawn, what a handle means for each file type, and writing the
    /// result back. The values are always calculated from the ones the drag began with, so nothing adds up over time.
    /// </summary>
    public sealed class GizmoTool
    {
        private sealed class Target
        {
            public Object3D Obj;
            public Vector3[] Position, Rotation, Scale;
            public Vector3 Units;           // view units to file units, per axis
            public bool ZoneOnly;           // no position of its own, only the corners
            public GizmoRotation Turns;
            public Vector3 LastAngles;
        }

        public readonly Gizmo Gizmo = new Gizmo();
        private List<Target> targets;
        private IDisposable tracked;
        private Gizmo.GizmoAxis axis;
        private Vector3 zoneX, zoneZ;
        private int corners;

        // BadLock: the fields and the place the drag began with
        private byte[] lockLine;
        private BadLock.Placement lockPlace;
        private Vector3 lockOffset, lockAngles, lockNear;
        private float lockScale;

        private CollisionCorners.Drag faceCorner;

        public bool IsDragging { get { return Map.SmdParts.Dragging || targets != null || lockLine != null || faceCorner != null; } }

        private static IEnumerable<Object3D> Selected { get { return DataBase.SelectedNodes == null ? Enumerable.Empty<Object3D>() : DataBase.SelectedNodes.Values.OfType<Object3D>(); } }

        /// <summary>The object that the gizmo is on: the one whose part was clicked, or the first selected one.</summary>
        private static Object3D First { get { return SubSelection.Node ?? SubSelection.CamNode ?? Selected.FirstOrDefault(); } }

        private static bool Usable(Vector3[] v) { return v != null && v.Length > 0; }

        /// <summary>Corners 1..4 and [5] = radius / floor / height, [6] = middle: the layout every trigger zone uses.</summary>
        private static bool IsZone(Vector3[] position) { return position != null && position.Length > 6; }

        // ---------------------------------------------------------------- where the gizmo is

        /// <summary>Places the gizmo on the first selected object. False when there is nothing to show for this mode.</summary>
        public bool Prepare(Gizmo.GizmoMode mode, Matrix4 view, Matrix4 projection, int width, int height)
        {
            if (Map.SmdParts.Active) return PrepareParts(mode, view, projection, width, height);
            Object3D obj = First;
            if (obj == null) return false;
            Gizmo.Mode = mode;
            Gizmo.ScreenRing = false;
            for (int i = 0; i < 3; i++) { Gizmo.Axes[i] = GizmoRotation.Unit(i); Gizmo.Enabled[i] = true; }

            if (SubSelection.IsBadLock(obj))
            {
                BadLock.Placement place;
                if (!BadLock.TryPlace(obj.ObjLineRef, out place)) return false;
                Gizmo.Position = place.Position;
                Gizmo.ScreenRing = mode == Gizmo.GizmoMode.Rotate;
                bool own = Gizmo.OrientationMode == Gizmo.GizmoOrientationMode.Local || mode == Gizmo.GizmoMode.Scale;
                // Move in Local follows the door: one arrow is one of the offsets TG / TH / TJ
                for (int i = 0; i < 3 && own; i++) Gizmo.Axes[i] = GizmoRotation.Row(mode == Gizmo.GizmoMode.Move ? place.Door : place.Rotation, i);
                Gizmo.SetView(view, projection, width, height);
                return true;
            }

            if (SubSelection.IsItemZone(obj))
            {
                bool box = obj.GetTriggerZoneCategory() == TriggerZoneCategory.Category01;
                if (mode == Gizmo.GizmoMode.Rotate && !box) return false; // a circle
                Gizmo.Position = SubSelection.GetViewPosition(obj);
                if (mode == Gizmo.GizmoMode.Rotate) Gizmo.Enabled[0] = Gizmo.Enabled[2] = false;
                if (mode == Gizmo.GizmoMode.Scale && box) ZoneAxes(obj.GetObjPostion_ToMove_General(), ref Gizmo.Axes[0], ref Gizmo.Axes[2]);
                Gizmo.SetView(view, projection, width, height);
                return true;
            }

            Vector3 position;
            // a collision face turns and scales as a whole
            position = Vector3.Zero;
            bool partOnly = (mode == Gizmo.GizmoMode.Move || !CollisionCorners.IsFace(obj)) && PartPosition(obj, out position);
            if (!partOnly) position = obj.GetObjPosition_ToCamera();
            Gizmo.Position = position;

            bool local = Gizmo.OrientationMode == Gizmo.GizmoOrientationMode.Local;
            if (mode == Gizmo.GizmoMode.Rotate)
            {
                GizmoRotation turns = GizmoRotation.Of(obj);
                Vector3[] angles = obj.GetObjRotarionAngles_ToMove();
                if (turns == null || !Usable(angles)) return false;
                Gizmo.ScreenRing = turns.IsFree;
                for (int i = 0; i < 3; i++)
                {
                    Gizmo.Enabled[i] = turns.IsFree || turns.Has(i);
                    if (Gizmo.Enabled[i]) Gizmo.Axes[i] = turns.RingAxis(i, angles[0], local);
                }
            }
            else if (mode == Gizmo.GizmoMode.Scale)
            {
                Vector3[] scale = obj.GetObjScale_ToMove();
                if (!Usable(scale) || scale[0] == Vector3.Zero) return false;
                ScaleAxes(obj);
            }
            Gizmo.SetView(view, projection, width, height);
            return true;
        }

        /// <summary>Edit Parts: the handles are on the chosen triangles, never on the whole object.</summary>
        private bool PrepareParts(Gizmo.GizmoMode mode, Matrix4 view, Matrix4 projection, int width, int height)
        {
            Vector3 center;
            if (!Map.SmdParts.TryGetCenter(out center)) return false;
            Gizmo.Mode = mode;
            Gizmo.Position = center;
            Gizmo.ScreenRing = mode == Gizmo.GizmoMode.Rotate;
            bool local = Gizmo.OrientationMode == Gizmo.GizmoOrientationMode.Local;
            Matrix3 own = local ? Map.SmdParts.Orientation : Matrix3.Identity;
            for (int i = 0; i < 3; i++) { Gizmo.Axes[i] = local ? GizmoRotation.Row(own, i) : GizmoRotation.Unit(i); Gizmo.Enabled[i] = true; }
            Gizmo.SetView(view, projection, width, height);
            return true;
        }

        /// <summary>What the handles say, as one matrix around their place.</summary>
        private Matrix4 PartsChange()
        {
            Matrix4 change;
            if (Gizmo.Mode == Gizmo.GizmoMode.Move) return Matrix4.CreateTranslation(Gizmo.Translation);
            if (Gizmo.Mode == Gizmo.GizmoMode.Rotate) change = Matrix4.CreateFromAxisAngle(Gizmo.RotationAxis, Gizmo.Angle);
            else
            {
                Matrix3 sum = Matrix3.Zero;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = Gizmo.Axes[i], scaled = a * Gizmo.Ratio[i];
                    sum.Row0 += scaled * a.X; sum.Row1 += scaled * a.Y; sum.Row2 += scaled * a.Z;
                }
                change = new Matrix4(sum);
            }
            return Matrix4.CreateTranslation(-Gizmo.Position) * change * Matrix4.CreateTranslation(Gizmo.Position);
        }

        /// <summary>Scale handles lie along the sides of the object.</summary>
        private void ScaleAxes(Object3D obj)
        {
            Vector3[] position = obj.GetObjPostion_ToMove_General();
            if (IsZone(position) && obj.GetTriggerZoneCategory() == TriggerZoneCategory.Category01)
            {
                ZoneAxes(position, ref Gizmo.Axes[0], ref Gizmo.Axes[2]);
                return;
            }
            GizmoRotation turns = obj.Group == GroupType.ETS ? GizmoRotation.Of(obj) : null;
            if (turns == null) return;
            Matrix3 m = turns.ToMatrix(obj.GetObjRotarionAngles_ToMove()[0]);
            for (int i = 0; i < 3; i++) Gizmo.Axes[i] = GizmoRotation.Row(m, i);
        }

        /// <summary>The two sides that meet in the first corner; unchanged when they do not span an area.</summary>
        private static void ZoneAxes(Vector3[] position, ref Vector3 across, ref Vector3 along)
        {
            Vector3 width = position[2] - position[1], depth = position[4] - position[1];
            width.Y = depth.Y = 0f;
            if (width.LengthSquared < 1e-6f || depth.LengthSquared < 1e-6f) return;
            width.Normalize();
            depth.Normalize();
            if (Math.Abs(width.X * depth.Z - width.Z * depth.X) < 0.05f) return;
            across = width;
            along = depth;
        }

        private static bool PartPosition(Object3D obj, out Vector3 position)
        {
            position = Vector3.Zero;
            int mask = SubSelection.CornersOf(obj);
            if (mask != 0)
            {
                Vector3[] points = TriggerZonePoints.Of(obj);
                int count = 0;
                for (int i = 0; points != null && i < points.Length; i++)
                {
                    if ((mask & (1 << i)) == 0) continue;
                    position += points[i];
                    count++;
                }
                if (count == 0) return false;
                position /= count;
                return true;
            }
            if (SubSelection.CamPartOf(obj) == SubSelection.CamPart.None) return false;
            position = SubSelection.GetViewPosition(obj);
            return true;
        }

        // ---------------------------------------------------------------- dragging

        /// <summary>Call after Prepare. False when the mouse is not on a handle.</summary>
        public bool Begin(int mx, int my)
        {
            axis = Gizmo.HitTest(mx, my);
            if (!Map.SmdParts.Active) return Begin(axis, mx, my);
            if (axis == Gizmo.GizmoAxis.None || !Gizmo.BeginDrag(axis, mx, my)) return false;
            try { Map.SmdParts.BeginDrag(); }
            catch (Map.MapException) { Gizmo.EndDrag(); throw; }
            return true;
        }

        /// <summary>The corner of a selected collision face under the mouse is taken along the screen, without its arrows. Call it when Begin found no handle.</summary>
        public bool BeginFaceCorner(int mx, int my)
        {
            Object3D face;
            int corner;
            if (Map.SmdParts.Active || Gizmo.Mode != Gizmo.GizmoMode.Move || !CollisionCorners.Hit(Gizmo, mx, my, out face, out corner)) return false;
            if (!ReferenceEquals(SubSelection.Node, face) || (SubSelection.CornersOf(face) & 1 << corner) == 0) SubSelection.SetCorner(face, corner, false);
            Vector3 position;
            if (!PartPosition(face, out position)) return false;
            Gizmo.MoveView(position);
            return Begin(axis = Gizmo.GizmoAxis.Free, mx, my);
        }

        private bool Begin(Gizmo.GizmoAxis axis, int mx, int my)
        {
            Object3D first = First;
            if (first == null || axis == Gizmo.GizmoAxis.None || !Gizmo.BeginDrag(axis, mx, my)) return false;

            if (SubSelection.IsBadLock(first))
            {
                byte[] line = BadLock.GetLine(first);
                if (line == null || !BadLock.TryPlace(first.ObjLineRef, out lockPlace)) { Gizmo.EndDrag(); return false; }
                lockOffset = BadLock.GetOffset(line);
                lockAngles = lockNear = BadLock.GetAngles(line);
                lockScale = BadLock.GetScale(line);
                tracked = UndoManager.Track(new[] { GroupType.AEV });
                lockLine = line;
                return true;
            }

            bool moving = Gizmo.Mode == Gizmo.GizmoMode.Move;
            if (moving && CollisionCorners.IsFace(first) && SubSelection.CornersOf(first) != 0)
            {
                faceCorner = new CollisionCorners.Drag(first, SubSelection.CornersOf(first));
                tracked = UndoManager.Track(new[] { GroupType.SAT, GroupType.EAT });
                return true;
            }
            corners = moving ? SubSelection.CornersOf(first) : 0;

            var list = new List<Target>();
            zoneX = Gizmo.Axes[0];
            zoneZ = Gizmo.Axes[2];
            bool itemZone = SubSelection.IsItemZone(first);
            foreach (Object3D obj in corners != 0 || itemZone ? new[] { first } : Selected)
            {
                var t = new Target { Obj = obj, Position = SubSelection.GetMovePosition(obj) };
                // zones without an object leave [0] empty and are read as raw / 100
                t.ZoneOnly = IsZone(t.Position) && t.Position[0] == Vector3.Zero && obj.GetTriggerZoneCategory() != TriggerZoneCategory.Disable;
                if (itemZone) t.ZoneOnly = true;
                else if (moving)
                {
                    if (!Usable(t.Position)) continue;
                }
                else if (Gizmo.Mode == Gizmo.GizmoMode.Scale)
                {
                    t.Scale = obj.GetObjScale_ToMove();
                    if (!Usable(t.Scale) || t.Scale[0] == Vector3.Zero) continue;
                }
                else
                {
                    t.Turns = GizmoRotation.Of(obj);
                    t.Rotation = obj.GetObjRotarionAngles_ToMove();
                    if (t.Turns == null || !Usable(t.Rotation)) continue;
                    t.LastAngles = t.Rotation[0];
                }
                list.Add(t);
            }
            if (list.Count == 0) { Gizmo.EndDrag(); return false; }

            // the size of an enemy also sets a bit of its enable byte
            UndoManager.BeginTransaction(!moving && Gizmo.Mode == Gizmo.GizmoMode.Scale && list.Any(t => t.Obj.Group == GroupType.ESL));

            if (moving) foreach (Target t in list) t.Units = t.ZoneOnly || SubSelection.CamPartOf(t.Obj) != SubSelection.CamPart.None ? new Vector3(100f) : MeasureUnits(t);
            targets = list;
            return true;
        }

        /// <summary>
        /// Each file type stores positions in its own unit. Dividing file by view position fails for an object near 0, so the
        /// object is moved a little and the change is measured.
        /// </summary>
        private static Vector3 MeasureUnits(Target t)
        {
            const float step = 1000f;
            Vector3 before = t.Obj.GetObjPosition_ToCamera();
            Vector3 fallback = MoveObj.GetToCameraToMoveScale(t.Position[0], before);
            Vector3 after;
            try
            {
                Vector3[] moved = (Vector3[])t.Position.Clone();
                // towards 0, the ESL numbers are short and must not run over
                Vector3 change = new Vector3(moved[0].X > 0 ? -step : step, moved[0].Y > 0 ? -step : step, moved[0].Z > 0 ? -step : step);
                moved[0] += change;
                t.Obj.SetObjPostion_ToMove_General(moved);
                after = t.Obj.GetObjPosition_ToCamera();
                Vector3 units = Vector3.Zero;
                for (int i = 0; i < 3; i++)
                {
                    float seen = after[i] - before[i];
                    units[i] = Math.Abs(seen) > 1e-3f ? change[i] / seen : fallback[i];
                }
                return units;
            }
            finally { t.Obj.SetObjPostion_ToMove_General((Vector3[])t.Position.Clone()); }
        }

        /// <summary>Applies the mouse position to every object.</summary>
        public void Update(int mx, int my, bool oneSidedScale)
        {
            if (!IsDragging || !Gizmo.UpdateDrag(mx, my)) return;
            if (Map.SmdParts.Dragging) { Map.SmdParts.Drag(PartsChange()); return; }
            if (lockLine != null) { UpdateLock(); return; }
            if (faceCorner != null)
            {
                bool arrow = axis >= Gizmo.GizmoAxis.X && axis <= Gizmo.GizmoAxis.Z;
                faceCorner.Move(Gizmo, Gizmo.Translation, arrow ? Gizmo.Axes[axis - Gizmo.GizmoAxis.X] : (Vector3?)null, Globals.CollisionSnapCorners);
                return;
            }
            foreach (Target t in targets)
            {
                if (Gizmo.Mode == Gizmo.GizmoMode.Move) Move(t, Gizmo.Translation);
                else if (Gizmo.Mode == Gizmo.GizmoMode.Scale) Scale(t, oneSidedScale);
                else Turn(t);
            }
        }

        private void UpdateLock()
        {
            if (Gizmo.Mode == Gizmo.GizmoMode.Move) BadLock.SetOffset(lockLine, BadLock.Moved(lockPlace, lockOffset, Gizmo.Translation));
            else if (Gizmo.Mode == Gizmo.GizmoMode.Rotate)
            {
                lockNear = BadLock.Turned(lockPlace, lockAngles, Gizmo.RotationAxis, Gizmo.Angle, lockNear);
                BadLock.SetAngles(lockLine, lockNear);
            }
            else
            {
                // one number for all three directions
                Vector3 r = Gizmo.Ratio;
                BadLock.SetScale(lockLine, lockScale * (r.X != 1f ? r.X : r.Y != 1f ? r.Y : r.Z));
            }
        }

        private void Move(Target t, Vector3 delta)
        {
            Vector3[] value = (Vector3[])t.Position.Clone();
            if (corners != 0 || t.ZoneOnly)
            {
                Vector3 raw = delta * 100f;
                for (int i = 0; i < 4; i++)
                {
                    if (corners == 0 || (corners & (1 << i)) != 0) value[i + 1] = t.Position[i + 1] + new Vector3(raw.X, 0f, raw.Z);
                }
                value[5].Y = t.Position[5].Y + raw.Y; // [5] = radius, floor, height
            }
            else value[0] = t.Position[0] + new Vector3(delta.X * t.Units.X, delta.Y * t.Units.Y, delta.Z * t.Units.Z);
            SubSelection.SetMovePosition(t.Obj, value);
        }

        private void Scale(Target t, bool oneSided)
        {
            Vector3 ratio = Gizmo.Ratio;
            bool circle = t.Obj.GetTriggerZoneCategory() == TriggerZoneCategory.Category02;
            if (circle) ratio.X = ratio.Z = ratio.X != 1f ? ratio.X : ratio.Z; // one radius
            if (t.ZoneOnly)
            {
                Vector3 across = zoneX, along = zoneZ;
                if (!ReferenceEquals(t, targets[0])) ZoneAxes(t.Position, ref across, ref along);
                float area = across.X * along.Z - across.Z * along.X;
                if (Math.Abs(area) < 1e-6f) return;
                int side = oneSided && axis >= Gizmo.GizmoAxis.X && axis <= Gizmo.GizmoAxis.Z
                    ? axis - Gizmo.GizmoAxis.X : -1;
                Vector3 offset = Vector3.Zero;
                if (side >= 0)
                {
                    bool positive = Gizmo.DragHandleIsPositive(side);
                    if (side == 1)
                    {
                        if (!positive) offset.Y = t.Position[5].Z * (1f - ratio.Y);
                    }
                    else
                    {
                        Vector3 direction = side == 0 ? across : along;
                        float pivot = circle ? (positive ? -1f : 1f) * t.Position[5].X
                            : OppositeZoneEdge(t.Position, across, along, area, side, positive);
                        offset = direction * (pivot * (1f - (side == 0 ? ratio.X : ratio.Z)));
                    }
                }
                WriteZone(t, point =>
                {
                    float x = (point.X * along.Z - point.Z * along.X) / area;
                    float z = (across.X * point.Z - across.Z * point.X) / area;
                    return across * (x * ratio.X) + along * (z * ratio.Z);
                }, ratio, offset);
                return;
            }
            Vector3[] value = (Vector3[])t.Scale.Clone();
            value[0] = new Vector3(t.Scale[0].X * ratio.X, t.Scale[0].Y * ratio.Y, t.Scale[0].Z * ratio.Z);
            t.Obj.SetObjScale_ToMove(value);
        }

        private static float OppositeZoneEdge(Vector3[] position, Vector3 across, Vector3 along, float area, int side, bool positive)
        {
            float edge = positive ? float.PositiveInfinity : float.NegativeInfinity;
            for (int i = 1; i <= 4; i++)
            {
                Vector3 point = position[i] - position[6];
                float coordinate = side == 0 ? (point.X * along.Z - point.Z * along.X) / area
                    : (across.X * point.Z - across.Z * point.X) / area;
                edge = positive ? Math.Min(edge, coordinate) : Math.Max(edge, coordinate);
            }
            return edge;
        }

        /// <summary>
        /// Changes the corners around the middle of the zone. Always from the corners the drag began with: a zone that is not a
        /// clean rectangle keeps its shape, and turning back gives the same numbers again.
        /// </summary>
        private static void WriteZone(Target t, Func<Vector3, Vector3> change, Vector3 ratio, Vector3 offset = default)
        {
            Vector3[] value = (Vector3[])t.Position.Clone();
            bool circle = t.Obj.GetTriggerZoneCategory() == TriggerZoneCategory.Category02;
            Vector3 middle = new Vector3(t.Position[6].X, 0f, t.Position[6].Z);
            for (int i = 1; i <= 4; i++)
            {
                Vector3 p = circle ? t.Position[i]
                    : middle + change(new Vector3(t.Position[i].X, 0f, t.Position[i].Z) - middle);
                value[i].X = p.X + offset.X;
                value[i].Z = p.Z + offset.Z;
            }
            if (circle) value[5].X *= ratio.X;
            value[5].Y += offset.Y;
            value[5].Z *= ratio.Y; // [5] = radius, floor, height
            t.Obj.SetObjPostion_ToMove_General(value);
        }

        private void Turn(Target t)
        {
            if (t.ZoneOnly)
            {
                Matrix3 turn = Matrix3.CreateRotationY(Gizmo.Angle);
                WriteZone(t, p => turn.Row0 * p.X + turn.Row2 * p.Z, Vector3.One);
                return;
            }
            int ring = axis == Gizmo.GizmoAxis.Screen ? -1 : axis - Gizmo.GizmoAxis.X;
            Vector3? angles = t.Turns.Turned(t.Rotation[0], ring, Gizmo.RotationAxis, Gizmo.OrientationMode == Gizmo.GizmoOrientationMode.Local, Gizmo.Angle, t.LastAngles);
            if (!angles.HasValue) return;
            t.LastAngles = angles.Value;
            Vector3[] value = (Vector3[])t.Rotation.Clone();
            value[0] = angles.Value;
            t.Obj.SetObjRotarionAngles_ToMove(value);
        }

        public void End()
        {
            if (!IsDragging) return;
            if (Map.SmdParts.Dragging)
            {
                Gizmo.EndDrag();
                using (UndoManager.Track(new[] { GroupType.SMD })) Map.SmdParts.EndDrag();
                return;
            }
            targets = null;
            lockLine = null;
            faceCorner = null;
            CollisionCorners.EndSnap();
            Gizmo.EndDrag();
            if (tracked != null) { tracked.Dispose(); tracked = null; }
            else UndoManager.CommitTransaction();
        }
    }

    /// <summary>The four corners of a trigger zone on its floor, in view units.</summary>
    public static class TriggerZonePoints
    {
        /// <summary>Null when the object has no box shaped zone. The three corners of a collision face too.</summary>
        public static Vector3[] Of(Object3D obj)
        {
            if (CollisionCorners.IsFace(obj)) return CollisionCorners.Of(obj);
            Vector2[] zone = null;
            switch (obj.Group)
            {
                case GroupType.AEV:
                case GroupType.ITA:
                    var special = ((SpecialNodeGroup)obj.Parent).MethodsForGL;
                    if (special.GetZoneCategory(obj.ObjLineRef) == SpecialZoneCategory.Category01) zone = special.GetTriggerZone(obj.ObjLineRef);
                    break;
                case GroupType.FSE: zone = Box(DataBase.NodeFSE.MethodsForGL, obj.ObjLineRef); break;
                case GroupType.SAR: zone = Box(DataBase.NodeSAR.MethodsForGL, obj.ObjLineRef); break;
                case GroupType.EAR: zone = Box(DataBase.NodeEAR.MethodsForGL, obj.ObjLineRef); break;
                case GroupType.EXTRAS: // the zone where Ashley hides
                    var link = DataBase.Extras.AssociationList[obj.ObjLineRef];
                    bool aev = link.FileFormat == SpecialFileFormat.AEV;
                    var methods = aev ? DataBase.NodeAEV.PropertyMethods : DataBase.NodeITA.PropertyMethods;
                    if (methods.GetSpecialType(link.LineID) != SpecialType.T12_AshleyHideCommand) break;
                    zone = (aev ? DataBase.FileAEV : DataBase.FileITA).ExtrasMethodsForGL.GetAshleyHidingZoneCorner(link.LineID);
                    break;
                case GroupType.CAM_ZONE: zone = Box(DataBase.NodeCAM_Zone.MethodsForGL, obj.ObjLineRef); break;
            }
            if (zone == null || zone.Length < 5) return null;
            float floor = zone[4].X;
            return new[]
            {
                new Vector3(zone[0].X, floor, zone[0].Y), new Vector3(zone[1].X, floor, zone[1].Y),
                new Vector3(zone[2].X, floor, zone[2].Y), new Vector3(zone[3].X, floor, zone[3].Y)
            };
        }

        private static Vector2[] Box(ObjMethods.BaseTriggerZoneMethodsForGL methods, ushort id)
        {
            return methods != null && methods.GetZoneCategory(id) == TriggerZoneCategory.Category01 ? methods.GetTriggerZone(id) : null;
        }
    }
}
