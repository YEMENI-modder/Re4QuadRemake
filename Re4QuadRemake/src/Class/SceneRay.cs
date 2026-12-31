using System;
using System.Collections.Generic;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>First surface of the room (or of the SMD in Edit Map Mode) on a line, in view units.</summary>
    public static class SceneRay
    {
        /// <param name="direction">Length 1.</param>
        /// <param name="ignore">Selected objects: a moved SMD line must not stop at itself.</param>
        public static bool Hit(Vector3 origin, Vector3 direction, ICollection<TreeNode> ignore, out Vector3 point)
        {
            float distance = float.MaxValue;
            if (DataBase.SelectedRoom != null) DataBase.SelectedRoom.Raycast(origin, direction, ref distance);
            else SmdEditor.Raycast(origin, direction, ignore, ref distance);
            point = origin + direction * distance;
            return distance != float.MaxValue;
        }

        /// <summary>Moeller-Trumbore, both sides of the triangle. "distance" gets smaller when this one is nearer.</summary>
        public static void Triangle(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, ref float distance)
        {
            Vector3 ab = b - a, ac = c - a, p = Vector3.Cross(direction, ac);
            float det = Vector3.Dot(ab, p);
            if (Math.Abs(det) < 1e-9f) return;
            float inv = 1f / det;
            Vector3 t = origin - a;
            float u = Vector3.Dot(t, p) * inv;
            if (u < 0f || u > 1f) return;
            Vector3 q = Vector3.Cross(t, ab);
            float v = Vector3.Dot(direction, q) * inv;
            if (v < 0f || u + v > 1f) return;
            float d = Vector3.Dot(ac, q) * inv;
            if (d > 0.05f && d < distance) distance = d;
        }
    }
}
