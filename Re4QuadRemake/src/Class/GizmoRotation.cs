using System;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// How the stored angles of an object turn it: which axes, in which order. With it the gizmo can turn an object around any
    /// direction and write back the angles that give exactly that rotation.
    /// Matrices are row-vector (v * A * B): the first axis of the order is applied first.
    /// </summary>
    public sealed class GizmoRotation
    {
        private readonly int[] order;      // axes that exist, in the order they are applied
        private readonly Vector3 sign;     // -1: the stored angle grows the other way
        private readonly float factor;     // shown radians = stored * factor

        private GizmoRotation(int[] order, Vector3 sign, float factor)
        {
            this.order = order;
            this.sign = sign;
            this.factor = factor;
        }

        private static readonly int[] XYZ = { 0, 1, 2 }, XY = { 0, 1 }, Y = { 1 };

        /// <summary>Three angles in radians, X first: ETS doors and what hangs on them.</summary>
        public static GizmoRotation CreateXYZ() { return new GizmoRotation(XYZ, Vector3.One, 1f); }

        public Vector3 ToAngles(Matrix3 rotation, Vector3 near) { return ToStored(rotation, near); }

        /// <summary>Null when the object cannot be turned.</summary>
        public static GizmoRotation Of(Object3D obj)
        {
            switch (obj.Group)
            {
                case GroupType.ESL:
                case GroupType.ETS:
                case GroupType.SHD:
                case GroupType.SMD:
                case GroupType.SLD:
                case GroupType.SAT:
                case GroupType.EAT:
                case GroupType.EFF_Table7_Effect_0:
                case GroupType.EFF_Table8_Effect_1:
                case GroupType.EFF_EffectEntry:
                    return new GizmoRotation(XYZ, Vector3.One, 1f);
                case GroupType.LIT_ENTRYS: // a direction: pitch and yaw
                    byte[] light;
                    bool turns = DataBase.FileLIT != null && DataBase.FileLIT.LightEntrys.Lines.TryGetValue(obj.ObjLineRef, out light)
                        && light.Length > 1 && (light[1] == 3 || light[1] == 4 || light[1] == 6);
                    return turns ? new GizmoRotation(XY, Vector3.One, 1f) : null;
                case GroupType.CAM: // aim: pitch grows upwards
                    return new GizmoRotation(XY, new Vector3(-1f, 1f, 1f), 1f);
                case GroupType.EMI:
                case GroupType.LEON_SPAWN:
                    return new GizmoRotation(Y, Vector3.One, 1f);
                case GroupType.EXTRAS:
                    return IsHidePoint(obj) ? null : new GizmoRotation(Y, Vector3.One, 1f);
                case GroupType.ITA:
                case GroupType.AEV:
                    var special = obj.Parent as SpecialNodeGroup;
                    if (special != null && special.PropertyMethods.GetSpecialType(obj.ObjLineRef) == SpecialType.T03_Items) return OfItem();
                    return IsBox(obj) ? new GizmoRotation(Y, Vector3.One, 1f) : null;
                case GroupType.FSE:
                case GroupType.SAR:
                case GroupType.EAR:
                case GroupType.CAM_ZONE:
                    return IsBox(obj) ? new GizmoRotation(Y, Vector3.One, 1f) : null;
                default:
                    return null;
            }
        }

        private static bool IsBox(Object3D obj) { return obj.GetTriggerZoneCategory() == TriggerZoneCategory.Category01; }

        private static bool IsHidePoint(Object3D obj)
        {
            var link = DataBase.Extras.AssociationList[obj.ObjLineRef];
            var methods = link.FileFormat == SpecialFileFormat.AEV ? DataBase.NodeAEV.PropertyMethods : DataBase.NodeITA.PropertyMethods;
            return methods.GetSpecialType(link.LineID) == SpecialType.T12_AshleyHideCommand;
        }

        // items use the order and the unit chosen in the options
        private static GizmoRotation OfItem()
        {
            string axes = Globals.ItemRotationOrder.ToString().Replace("Rotation", "");
            var list = new System.Collections.Generic.List<int>();
            foreach (char c in axes)
            {
                int i = "XYZ".IndexOf(c);
                if (i < 0) return null;
                list.Add(i);
            }
            float f = Globals.ItemRotationCalculationDivider == 0 ? 0f : (float)(Globals.ItemRotationCalculationMultiplier / Globals.ItemRotationCalculationDivider);
            if (list.Count == 0 || f == 0f || Globals.ItemDisableRotationAll) return null;
            return new GizmoRotation(list.ToArray(), Vector3.One, f);
        }

        /// <summary>All three axes: any rotation is possible. Otherwise each ring only changes its own angle.</summary>
        public bool IsFree { get { return order.Length == 3; } }

        public bool Has(int axis) { return Array.IndexOf(order, axis) >= 0; }

        private float Shown(Vector3 stored, int axis) { return stored[axis] * sign[axis] * factor; }

        public Matrix3 ToMatrix(Vector3 stored)
        {
            Matrix3 m = Matrix3.Identity;
            foreach (int axis in order) m = Matrix3.Mult(m, Turn(axis, Shown(stored, axis)));
            return m;
        }

        public static Vector3 Unit(int axis) { return axis == 0 ? Vector3.UnitX : axis == 1 ? Vector3.UnitY : Vector3.UnitZ; }

        private static Matrix3 Turn(int axis, float angle) { return Matrix3.CreateFromAxisAngle(Unit(axis), angle); }

        /// <summary>The direction an axis ring turns around.</summary>
        public Vector3 RingAxis(int axis, Vector3 stored, bool local)
        {
            if (IsFree) return local ? Row(ToMatrix(stored), axis) : Unit(axis);
            // the axis is carried along by the angles applied after it
            int at = Array.IndexOf(order, axis);
            Vector3 v = Unit(axis);
            for (int i = at + 1; at >= 0 && i < order.Length; i++) v = Mul(v, Turn(order[i], Shown(stored, order[i])));
            return v;
        }

        public static Vector3 Row(Matrix3 m, int row) { return row == 0 ? m.Row0 : row == 1 ? m.Row1 : m.Row2; }

        private static Vector3 Mul(Vector3 v, Matrix3 m) { return m.Row0 * v.X + m.Row1 * v.Y + m.Row2 * v.Z; }

        /// <summary>
        /// Stored angles after turning by angle. axis: 0..2 for a ring; worldAxis is used for the screen ring (axis = -1) and
        /// in Global. Null: this object cannot turn that way.
        /// </summary>
        public Vector3? Turned(Vector3 stored, int axis, Vector3 worldAxis, bool local, float angle, Vector3 near)
        {
            if (!IsFree)
            {
                if (axis < 0 || !Has(axis)) return null;
                Vector3 v = stored;
                v[axis] += angle * sign[axis] / factor;
                return v;
            }
            Matrix3 m = ToMatrix(stored);
            Matrix3 turned = axis >= 0 && local ? Matrix3.Mult(Turn(axis, angle), m)
                : Matrix3.Mult(m, Matrix3.CreateFromAxisAngle(axis >= 0 ? Unit(axis) : worldAxis, angle));
            return ToStored(turned, near);
        }

        /// <summary>Of the angles that give this rotation, the ones closest to near (no sudden jumps in the numbers).</summary>
        private Vector3 ToStored(Matrix3 m, Vector3 near)
        {
            int i = order[0], j = order[1], k = order[2];
            float s = (j - i + 3) % 3 == 1 ? 1f : -1f; // X>Y>Z>X or the other way round
            double a, b, c, sinB = Math.Max(-1.0, Math.Min(1.0, -s * m[i, k]));
            b = Math.Asin(sinB);
            if (Math.Abs(sinB) > 0.9999999)
            {
                // both outer axes are parallel: keep one, the other does all the turning
                c = Shown(near, k);
                Matrix3 n = Matrix3.Mult(m, Turn(k, (float)-c));
                a = Math.Atan2(-s * n[k, j], n[j, j]);
            }
            else
            {
                a = Math.Atan2(s * m[j, k], m[k, k]);
                c = Math.Atan2(s * m[i, j], m[i, i]);
            }

            Vector3 first = Near(a, b, c, near), second = Near(a + Math.PI, Math.PI - b, c + Math.PI, near);
            return (first - near).LengthSquared <= (second - near).LengthSquared ? first : second;
        }

        private Vector3 Near(double a, double b, double c, Vector3 near)
        {
            double[] shown = { a, b, c };
            Vector3 result = near;
            for (int n = 0; n < 3; n++)
            {
                int axis = order[n];
                double target = Shown(near, axis), v = shown[n];
                v += Math.Round((target - v) / (Math.PI * 2)) * Math.PI * 2;
                while (v > Math.PI * 2) v -= Math.PI * 2;   // some files only accept one turn
                while (v < -Math.PI * 2) v += Math.PI * 2;
                result[axis] = (float)(v * sign[axis] / factor);
            }
            return result;
        }
    }
}
