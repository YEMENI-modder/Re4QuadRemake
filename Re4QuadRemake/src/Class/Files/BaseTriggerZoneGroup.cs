using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// implementação universal da TriggerZone (usada por FSE, SAR, EAR);
    /// offsets confirmados a partir da versão NewAge oficial.
    /// </summary>
    public abstract class BaseTriggerZoneGroup : BaseGroup
    {
        /// <summary>
        /// inicio da TriggerZone na line (FSE = 0x14 ; SAR/EAR = 0x04)
        /// </summary>
        protected abstract int GetTriggerZoneStartIndex();

        protected void SetTriggerZoneMethods(BaseTriggerZoneMethods Methods)
        {
            Methods.GetTriggerZoneCategory = GetSpecialZoneCategory;
            Methods.ReturnUnknown_GH = ReturnUnknown_GH;
            Methods.SetUnknown_GH = SetUnknown_GH;
            Methods.ReturnCategory = ReturnCategory;
            Methods.SetCategory = SetCategory;
            Methods.ReturnUnknown_GK = ReturnUnknown_GK;
            Methods.SetUnknown_GK = SetUnknown_GK;
            Methods.ReturnTriggerZoneCorner0_X = ReturnTriggerZoneCorner0_X;
            Methods.ReturnTriggerZoneCorner0_Z = ReturnTriggerZoneCorner0_Z;
            Methods.ReturnTriggerZoneCorner1_X = ReturnTriggerZoneCorner1_X;
            Methods.ReturnTriggerZoneCorner1_Z = ReturnTriggerZoneCorner1_Z;
            Methods.ReturnTriggerZoneCorner2_X = ReturnTriggerZoneCorner2_X;
            Methods.ReturnTriggerZoneCorner2_Z = ReturnTriggerZoneCorner2_Z;
            Methods.ReturnTriggerZoneCorner3_X = ReturnTriggerZoneCorner3_X;
            Methods.ReturnTriggerZoneCorner3_Z = ReturnTriggerZoneCorner3_Z;
            Methods.ReturnTriggerZoneTrueY = ReturnTriggerZoneTrueY;
            Methods.ReturnTriggerZoneMoreHeight = ReturnTriggerZoneMoreHeight;
            Methods.ReturnTriggerZoneCircleRadius = ReturnTriggerZoneCircleRadius;
            Methods.ReturnTriggerZoneCorner0_X_Hex = ReturnTriggerZoneCorner0_X_Hex;
            Methods.ReturnTriggerZoneCorner0_Z_Hex = ReturnTriggerZoneCorner0_Z_Hex;
            Methods.ReturnTriggerZoneCorner1_X_Hex = ReturnTriggerZoneCorner1_X_Hex;
            Methods.ReturnTriggerZoneCorner1_Z_Hex = ReturnTriggerZoneCorner1_Z_Hex;
            Methods.ReturnTriggerZoneCorner2_X_Hex = ReturnTriggerZoneCorner2_X_Hex;
            Methods.ReturnTriggerZoneCorner2_Z_Hex = ReturnTriggerZoneCorner2_Z_Hex;
            Methods.ReturnTriggerZoneCorner3_X_Hex = ReturnTriggerZoneCorner3_X_Hex;
            Methods.ReturnTriggerZoneCorner3_Z_Hex = ReturnTriggerZoneCorner3_Z_Hex;
            Methods.ReturnTriggerZoneTrueY_Hex = ReturnTriggerZoneTrueY_Hex;
            Methods.ReturnTriggerZoneMoreHeight_Hex = ReturnTriggerZoneMoreHeight_Hex;
            Methods.ReturnTriggerZoneCircleRadius_Hex = ReturnTriggerZoneCircleRadius_Hex;
            Methods.SetTriggerZoneCorner0_X = SetTriggerZoneCorner0_X;
            Methods.SetTriggerZoneCorner0_Z = SetTriggerZoneCorner0_Z;
            Methods.SetTriggerZoneCorner1_X = SetTriggerZoneCorner1_X;
            Methods.SetTriggerZoneCorner1_Z = SetTriggerZoneCorner1_Z;
            Methods.SetTriggerZoneCorner2_X = SetTriggerZoneCorner2_X;
            Methods.SetTriggerZoneCorner2_Z = SetTriggerZoneCorner2_Z;
            Methods.SetTriggerZoneCorner3_X = SetTriggerZoneCorner3_X;
            Methods.SetTriggerZoneCorner3_Z = SetTriggerZoneCorner3_Z;
            Methods.SetTriggerZoneTrueY = SetTriggerZoneTrueY;
            Methods.SetTriggerZoneMoreHeight = SetTriggerZoneMoreHeight;
            Methods.SetTriggerZoneCircleRadius = SetTriggerZoneCircleRadius;
            Methods.SetTriggerZoneCorner0_X_Hex = SetTriggerZoneCorner0_X_Hex;
            Methods.SetTriggerZoneCorner0_Z_Hex = SetTriggerZoneCorner0_Z_Hex;
            Methods.SetTriggerZoneCorner1_X_Hex = SetTriggerZoneCorner1_X_Hex;
            Methods.SetTriggerZoneCorner1_Z_Hex = SetTriggerZoneCorner1_Z_Hex;
            Methods.SetTriggerZoneCorner2_X_Hex = SetTriggerZoneCorner2_X_Hex;
            Methods.SetTriggerZoneCorner2_Z_Hex = SetTriggerZoneCorner2_Z_Hex;
            Methods.SetTriggerZoneCorner3_X_Hex = SetTriggerZoneCorner3_X_Hex;
            Methods.SetTriggerZoneCorner3_Z_Hex = SetTriggerZoneCorner3_Z_Hex;
            Methods.SetTriggerZoneTrueY_Hex = SetTriggerZoneTrueY_Hex;
            Methods.SetTriggerZoneMoreHeight_Hex = SetTriggerZoneMoreHeight_Hex;
            Methods.SetTriggerZoneCircleRadius_Hex = SetTriggerZoneCircleRadius_Hex;
        }

        protected void SetTriggerZoneMethodsForGL(BaseTriggerZoneMethodsForGL MethodsForGL)
        {
            MethodsForGL.GetTriggerZoneMatrix4 = GetTriggerZoneMatrix4;
            MethodsForGL.GetTriggerZone = GetTriggerZone;
            MethodsForGL.GetCircleTriggerZone = GetCircleTriggerZone;
            MethodsForGL.GetZoneCategory = GetSpecialZoneCategory;
        }

        #region MoveMethods

        protected Vector3 GetTriggerZonePos_ToCamera(ushort ID)
        {
            Vector3 position = Vector3.Zero;
            var TriggerZone = GetTriggerZone(ID);
            float Xmin = TriggerZone[0].X;
            float Zmin = TriggerZone[0].Y;
            float Xmax = TriggerZone[0].X;
            float Zmax = TriggerZone[0].Y;
            for (int i = 1; i <= 3; i++)
            {
                if (TriggerZone[i].X < Xmin) { Xmin = TriggerZone[i].X; }
                if (TriggerZone[i].Y < Zmin) { Zmin = TriggerZone[i].Y; }
                if (TriggerZone[i].X > Xmax) { Xmax = TriggerZone[i].X; }
                if (TriggerZone[i].Y > Zmax) { Zmax = TriggerZone[i].Y; }
            }

            position.X = Xmin + ((Xmax - Xmin) / 2);
            position.Z = Zmin + ((Zmax - Zmin) / 2);

            float Ymin = TriggerZone[4].X;
            float Ymax = TriggerZone[4].Y;
            if (TriggerZone[4].Y < Ymin)
            {
                Ymin = TriggerZone[4].Y;
                Ymax = TriggerZone[4].X;
            }
            position.Y = Ymin + ((Ymax - Ymin) / 2);

            Utils.ToCameraCheckValue(ref position);
            return position;
        }

        protected void GetTriggerZonePos_ToMove_General(ushort ID, ref Vector3[] pos)
        {
            pos[5] = new Vector3(ReturnTriggerZoneCircleRadius(ID), ReturnTriggerZoneTrueY(ID), ReturnTriggerZoneMoreHeight(ID));

            TriggerZoneCategory category = GetSpecialZoneCategory(ID);

            if (category == TriggerZoneCategory.Category01)
            {
                pos[1] = new Vector3(ReturnTriggerZoneCorner0_X(ID), 0, ReturnTriggerZoneCorner0_Z(ID));
                pos[2] = new Vector3(ReturnTriggerZoneCorner1_X(ID), 0, ReturnTriggerZoneCorner1_Z(ID));
                pos[3] = new Vector3(ReturnTriggerZoneCorner2_X(ID), 0, ReturnTriggerZoneCorner2_Z(ID));
                pos[4] = new Vector3(ReturnTriggerZoneCorner3_X(ID), 0, ReturnTriggerZoneCorner3_Z(ID));
            }
            else if (category == TriggerZoneCategory.Category02)
            {
                pos[1] = new Vector3(ReturnTriggerZoneCorner0_X(ID), 0, ReturnTriggerZoneCorner0_Z(ID));
                pos[2] = pos[1];
                pos[3] = pos[1];
                pos[4] = pos[1];
            }
            else
            {
                pos[1] = Vector3.Zero;
                pos[2] = Vector3.Zero;
                pos[3] = Vector3.Zero;
                pos[4] = Vector3.Zero;
            }

            float Xmin = pos[1].X;
            float Zmin = pos[1].Z;
            float Xmax = pos[1].X;
            float Zmax = pos[1].Z;
            for (int i = 2; i <= 4; i++)
            {
                if (pos[i].X < Xmin) { Xmin = pos[i].X; }
                if (pos[i].Z < Zmin) { Zmin = pos[i].Z; }
                if (pos[i].X > Xmax) { Xmax = pos[i].X; }
                if (pos[i].Z > Zmax) { Zmax = pos[i].Z; }
            }
            Vector3 center = Vector3.Zero;
            center.X = Xmin + ((Xmax - Xmin) / 2);
            center.Z = Zmin + ((Zmax - Zmin) / 2);
            pos[6] = center;
        }

        protected void SetTriggerZonePos_ToMove_General(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 6)
            {
                TriggerZoneCategory category = GetSpecialZoneCategory(ID);

                if (category == TriggerZoneCategory.Category01 || category == TriggerZoneCategory.Category02)
                {
                    SetTriggerZoneCircleRadius(ID, value[5].X);
                    SetTriggerZoneTrueY(ID, value[5].Y);
                    SetTriggerZoneMoreHeight(ID, value[5].Z);

                    SetTriggerZoneCorner0_X(ID, value[1].X);
                    SetTriggerZoneCorner0_Z(ID, value[1].Z);

                    if (category == TriggerZoneCategory.Category01)
                    {
                        SetTriggerZoneCorner1_X(ID, value[2].X);
                        SetTriggerZoneCorner1_Z(ID, value[2].Z);
                        SetTriggerZoneCorner2_X(ID, value[3].X);
                        SetTriggerZoneCorner2_Z(ID, value[3].Z);
                        SetTriggerZoneCorner3_X(ID, value[4].X);
                        SetTriggerZoneCorner3_Z(ID, value[4].Z);
                    }
                }
            }
        }

        /// <summary>
        /// Trigger-zone "scale" isn't a single multiplier like ETS's TTS_X/Y/Z - the box is
        /// defined by 4 corners (Category01, a rectangle - possibly rotated/angled, not
        /// necessarily axis-aligned) or 1 corner + CircleRadius (Category02, a circle), plus
        /// MoreHeight for the vertical extent. This exposes that as a single Vector3 (X width,
        /// Y height, Z depth) so the Gizmo's per-axis scale drag can read/write it the same way
        /// it does ETS - see SetTriggerZoneScale_ToMove for how each component maps back onto
        /// corners/radius/height depending on category.
        ///
        /// Category01's width/depth are measured along the box's own local edges (corner0 to
        /// corner1 for width, corner0 to corner3 for depth), not world-space min/max - a rotated
        /// box's world-space X/Z bounding extents are larger than its actual side lengths, and
        /// reducing to a world-aligned bounding box here would discard the angle entirely (see
        /// SetTriggerZoneScale_ToMove, which rebuilds the box from this same local basis so the
        /// angle survives a scale drag instead of snapping back to axis-aligned).
        ///
        /// Was wired to Utils.GetObjScale_ToMove_Null everywhere this base class is used
        /// (File_FSE_Group, File_ESAR_Group, ExtraGroup/FileSpecialGroup for AEV) - this is the
        /// real implementation, callers just need MoveMethods.GetObjScale_ToMove/SetObjScale_ToMove
        /// re-pointed at these two methods instead of the Null placeholder.
        /// </summary>
        protected Vector3[] GetTriggerZoneScale_ToMove(ushort ID)
        {
            Vector3[] v = new Vector3[1];
            TriggerZoneCategory category = GetSpecialZoneCategory(ID);

            if (category == TriggerZoneCategory.Category01)
            {
                Vector2 c0 = new Vector2(ReturnTriggerZoneCorner0_X(ID), ReturnTriggerZoneCorner0_Z(ID));
                Vector2 c1 = new Vector2(ReturnTriggerZoneCorner1_X(ID), ReturnTriggerZoneCorner1_Z(ID));
                Vector2 c3 = new Vector2(ReturnTriggerZoneCorner3_X(ID), ReturnTriggerZoneCorner3_Z(ID));

                // Local edge lengths double as the box's actual width/depth regardless of how
                // it's rotated in world space - this is exactly what SetTriggerZoneScale_ToMove
                // needs back to reconstruct the same angled box at a new size.
                float width = (c1 - c0).Length;
                float depth = (c3 - c0).Length;

                v[0] = new Vector3(width, ReturnTriggerZoneMoreHeight(ID), depth);
            }
            else if (category == TriggerZoneCategory.Category02)
            {
                float diameter = ReturnTriggerZoneCircleRadius(ID) * 2f;
                v[0] = new Vector3(diameter, ReturnTriggerZoneMoreHeight(ID), diameter);
            }
            else
            {
                v[0] = Vector3.Zero;
            }

            return v;
        }

        /// <summary>
        /// Real Gizmo-rotation implementation for Category01 trigger-zone boxes (FSE/EAR/SAR,
        /// via File_FSE_Group/File_ESAR_Group) - mirrors FileSpecialGroup's AEV fix exactly, since
        /// both use the identical corner0..corner3 + category layout from this same base class.
        ///
        /// Was wired directly to GetObjPostion_ToMove_General everywhere this base class is used
        /// for rotation (File_FSE_Group, File_ESAR_Group) - that's a position array, not an angle,
        /// so the Gizmo's Rotate ring always read/wrote garbage (effectively a no-op on drag,
        /// same symptom as AEV before its fix). Callers need
        /// MoveMethods.GetObjRotationAngles_ToMove/SetObjRotationAngles_ToMove re-pointed at these
        /// two methods instead.
        ///
        /// Like AEV, there is no stored angle field - the box's facing is only ever implicit in
        /// its corner layout (same corners the legacy moveObjHorizontal2 -> MoveObj.MoveZoneRotate
        /// drag already spins). Only Y is meaningful; X/Z always come back/go in as 0.
        /// </summary>
        protected Vector3[] GetTriggerZoneRotation_ToMove(ushort ID)
        {
            Vector3[] v = new Vector3[1];
            if (GetSpecialZoneCategory(ID) == TriggerZoneCategory.Category01)
            {
                v[0] = new Vector3(0, GetTriggerZoneYawFromCorners(ID), 0);
            }
            else
            {
                // Category02 (circular zone) and anything else has no meaningful rotation.
                v[0] = Vector3.Zero;
            }
            return v;
        }

        protected void SetTriggerZoneRotation_ToMove(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 1 && GetSpecialZoneCategory(ID) == TriggerZoneCategory.Category01)
            {
                // Only Y is honored - the zone has no real X/Z rotation (same restriction
                // MoveObj.MoveZoneRotate already has, it only ever spins around Y).
                float currentYaw = GetTriggerZoneYawFromCorners(ID);
                float deltaYaw = value[0].Y - currentYaw;
                if (deltaYaw != 0)
                {
                    RotateTriggerZoneCornersAroundCenter(ID, deltaYaw);
                }
            }
        }

        /// <summary>
        /// Current Y yaw (radians) of a Category01 zone box, derived from the corner0->corner1
        /// edge - same corner pair MoveObj.MoveZoneRotate keeps adjacent while rotating. Mirrors
        /// the convention the rest of the rotation pipeline uses elsewhere in this project (atan2
        /// of X,Z). Returns 0 for anything without that edge.
        /// </summary>
        private float GetTriggerZoneYawFromCorners(ushort ID)
        {
            Vector3 p1 = new Vector3(ReturnTriggerZoneCorner0_X(ID), 0, ReturnTriggerZoneCorner0_Z(ID));
            Vector3 p2 = new Vector3(ReturnTriggerZoneCorner1_X(ID), 0, ReturnTriggerZoneCorner1_Z(ID));
            Vector3 edge = p2 - p1;
            if (edge.X == 0 && edge.Z == 0)
            {
                return 0f;
            }
            return (float)Math.Atan2(edge.X, edge.Z);
        }

        /// <summary>
        /// Rotates a Category01 zone's four corners around its own center by deltaYaw (radians),
        /// same Matrix4.CreateRotationY-around-center math as MoveObj.MoveZoneRotate, but driven
        /// by an absolute Y-angle delta (Gizmo rotate) instead of raw mouse-X delta (the legacy
        /// moveObjHorizontal2 drag). Writes back through SetTriggerZonePos_ToMove_General so both
        /// paths end up touching the exact same corner fields.
        /// </summary>
        private void RotateTriggerZoneCornersAroundCenter(ushort ID, float deltaYaw)
        {
            Vector3[] pos = new Vector3[7];
            GetTriggerZonePos_ToMove_General(ID, ref pos);
            if (pos == null || pos.Length < 7)
            {
                return;
            }

            Matrix4 rotation = Matrix4.CreateRotationY(deltaYaw);
            Vector3 center = pos[6];

            Vector3[] newPos = (Vector3[])pos.Clone();
            newPos[1] = (new Vector4(pos[1] - center, 1) * rotation).Xyz + center;
            newPos[2] = (new Vector4(pos[2] - center, 1) * rotation).Xyz + center;
            newPos[3] = (new Vector4(pos[3] - center, 1) * rotation).Xyz + center;
            newPos[4] = (new Vector4(pos[4] - center, 1) * rotation).Xyz + center;

            SetTriggerZonePos_ToMove_General(ID, newPos);
        }

        /// <summary>
        /// Pushes a wall (defined by two corner points) outward, away from the box's center, by
        /// delta - direction is derived from (wall midpoint - center) so it's unambiguous
        /// regardless of corner winding order. Used by the Scale gizmo so it preserves rotation
        /// the same way moveObjHorizontal1/moveObjHorizontal3 already do (both move walls along
        /// their own current direction instead of rebuilding the box from raw width/depth).
        /// </summary>
        private static void PushWallOutward(ref Vector2 pointA, ref Vector2 pointB, Vector2 center, float delta)
        {
            Vector2 midpoint = (pointA + pointB) / 2f;
            Vector2 outward = midpoint - center;
            if (outward.LengthSquared < 0.0001f) { return; }
            outward.Normalize();
            pointA += outward * delta;
            pointB += outward * delta;
        }

        protected void SetTriggerZoneScale_ToMove(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1)
            {
                return;
            }

            TriggerZoneCategory category = GetSpecialZoneCategory(ID);
            Vector3 newSize = value[0];
            // A drag that would collapse or invert the box (0 or negative size) isn't a
            // meaningful trigger zone - clamp instead of letting the corners cross over, which
            // would silently flip min/max and make the box jump/invert on the next read.
            const float minSize = 0.01f;
            newSize.X = Math.Max(newSize.X, minSize);
            newSize.Y = Math.Max(newSize.Y, minSize);
            newSize.Z = Math.Max(newSize.Z, minSize);

            if (category == TriggerZoneCategory.Category01)
            {
                Vector2 c0 = new Vector2(ReturnTriggerZoneCorner0_X(ID), ReturnTriggerZoneCorner0_Z(ID));
                Vector2 c1 = new Vector2(ReturnTriggerZoneCorner1_X(ID), ReturnTriggerZoneCorner1_Z(ID));
                Vector2 c2 = new Vector2(ReturnTriggerZoneCorner2_X(ID), ReturnTriggerZoneCorner2_Z(ID));
                Vector2 c3 = new Vector2(ReturnTriggerZoneCorner3_X(ID), ReturnTriggerZoneCorner3_Z(ID));

                // Same wall-normal push approach as MoveZoneWall (used by moveObjHorizontal1/3),
                // instead of reconstructing the box from raw width/depth numbers - that approach
                // loses the box's rotation because it derives a fresh axis-aligned width/depth
                // basis every call. Here each wall is pushed along its own outward normal by half
                // the requested size delta, which keeps whatever angle the box currently has.
                float curWidth = (c1 - c0).Length;
                float curDepth = (c3 - c0).Length;
                float halfDeltaWidth = (newSize.X - curWidth) / 2f;
                float halfDeltaDepth = (newSize.Z - curDepth) / 2f;
                Vector2 center = (c0 + c1 + c2 + c3) / 4f;

                Vector2 nc0 = c0, nc1 = c1, nc2 = c2, nc3 = c3;
                PushWallOutward(ref nc0, ref nc1, center, halfDeltaDepth); // wall 0-1
                PushWallOutward(ref nc2, ref nc3, center, halfDeltaDepth); // wall 2-3 (opposite)
                PushWallOutward(ref nc1, ref nc2, center, halfDeltaWidth); // wall 1-2
                PushWallOutward(ref nc3, ref nc0, center, halfDeltaWidth); // wall 3-0 (opposite)

                SetTriggerZoneCorner0_X(ID, nc0.X);
                SetTriggerZoneCorner0_Z(ID, nc0.Y);
                SetTriggerZoneCorner1_X(ID, nc1.X);
                SetTriggerZoneCorner1_Z(ID, nc1.Y);
                SetTriggerZoneCorner2_X(ID, nc2.X);
                SetTriggerZoneCorner2_Z(ID, nc2.Y);
                SetTriggerZoneCorner3_X(ID, nc3.X);
                SetTriggerZoneCorner3_Z(ID, nc3.Y);

                SetTriggerZoneMoreHeight(ID, newSize.Y);
            }
            else if (category == TriggerZoneCategory.Category02)
            {
                // X and Z drive the same circle radius (average the two so either handle - or a
                // uniform-scale drag that moves both - works the same way a single-radius shape
                // should).
                float newRadius = ((newSize.X / 2f) + (newSize.Z / 2f)) / 2f;
                SetTriggerZoneCircleRadius(ID, newRadius);
                SetTriggerZoneMoreHeight(ID, newSize.Y);
            }
        }

        #endregion

        #region TriggerZone (real byte offsets, confirmed from NewAge reference)

        protected byte ReturnUnknown_GH(ushort ID)
        {
            return GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x00];
        }

        protected void SetUnknown_GH(ushort ID, byte value)
        {
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x00] = value;
        }

        protected byte ReturnCategory(ushort ID)
        {
            return GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x01];
        }

        protected TriggerZoneCategory GetSpecialZoneCategory(ushort ID)
        {
            byte Category = GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x01];
            if (Category < 3)
            {
                return (TriggerZoneCategory)Category;
            }
            return TriggerZoneCategory.AnotherValue;
        }

        protected void SetCategory(ushort ID, byte value)
        {
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x01] = value;
        }

        protected byte[] ReturnUnknown_GK(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x02];
            b[1] = GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x03];
            return b;
        }

        protected void SetUnknown_GK(ushort ID, byte[] value)
        {
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x02] = value[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x03] = value[1];
        }

        // TriggerZone Return uint (raw hex)
        protected uint ReturnTriggerZoneTrueY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x04);
        }

        protected uint ReturnTriggerZoneMoreHeight_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x08);
        }

        protected uint ReturnTriggerZoneCircleRadius_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x0C);
        }

        protected uint ReturnTriggerZoneCorner0_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x10);
        }

        protected uint ReturnTriggerZoneCorner0_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x14);
        }

        protected uint ReturnTriggerZoneCorner1_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x18);
        }

        protected uint ReturnTriggerZoneCorner1_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x1C);
        }

        protected uint ReturnTriggerZoneCorner2_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x20);
        }

        protected uint ReturnTriggerZoneCorner2_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x24);
        }

        protected uint ReturnTriggerZoneCorner3_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x28);
        }

        protected uint ReturnTriggerZoneCorner3_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(GetInternalLine(ID), GetTriggerZoneStartIndex() + 0x2C);
        }

        // TriggerZone Set uint (raw hex)
        protected void SetTriggerZoneTrueY_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x04] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x05] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x06] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x07] = b[3];
        }

        protected void SetTriggerZoneMoreHeight_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x08] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x09] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x0A] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x0B] = b[3];
        }

        protected void SetTriggerZoneCircleRadius_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x0C] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x0D] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x0E] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x0F] = b[3];
        }

        protected void SetTriggerZoneCorner0_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x10] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x11] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x12] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x13] = b[3];
        }

        protected void SetTriggerZoneCorner0_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x14] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x15] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x16] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x17] = b[3];
        }

        protected void SetTriggerZoneCorner1_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x18] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x19] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x1A] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x1B] = b[3];
        }

        protected void SetTriggerZoneCorner1_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x1C] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x1D] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x1E] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x1F] = b[3];
        }

        protected void SetTriggerZoneCorner2_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x20] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x21] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x22] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x23] = b[3];
        }

        protected void SetTriggerZoneCorner2_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x24] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x25] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x26] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x27] = b[3];
        }

        protected void SetTriggerZoneCorner3_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x28] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x29] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x2A] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x2B] = b[3];
        }

        protected void SetTriggerZoneCorner3_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x2C] = b[0];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x2D] = b[1];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x2E] = b[2];
            GetInternalLine(ID)[GetTriggerZoneStartIndex() + 0x2F] = b[3];
        }

        // float wrappers (used by property grid / general logic)
        protected float ReturnTriggerZoneTrueY(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneTrueY_Hex(ID)), 0);
        protected void SetTriggerZoneTrueY(ushort ID, float value) => SetTriggerZoneTrueY_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneMoreHeight(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneMoreHeight_Hex(ID)), 0);
        protected void SetTriggerZoneMoreHeight(ushort ID, float value) => SetTriggerZoneMoreHeight_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCircleRadius(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCircleRadius_Hex(ID)), 0);
        protected void SetTriggerZoneCircleRadius(ushort ID, float value) => SetTriggerZoneCircleRadius_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner0_X(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner0_X_Hex(ID)), 0);
        protected void SetTriggerZoneCorner0_X(ushort ID, float value) => SetTriggerZoneCorner0_X_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner0_Z(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner0_Z_Hex(ID)), 0);
        protected void SetTriggerZoneCorner0_Z(ushort ID, float value) => SetTriggerZoneCorner0_Z_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner1_X(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner1_X_Hex(ID)), 0);
        protected void SetTriggerZoneCorner1_X(ushort ID, float value) => SetTriggerZoneCorner1_X_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner1_Z(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner1_Z_Hex(ID)), 0);
        protected void SetTriggerZoneCorner1_Z(ushort ID, float value) => SetTriggerZoneCorner1_Z_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner2_X(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner2_X_Hex(ID)), 0);
        protected void SetTriggerZoneCorner2_X(ushort ID, float value) => SetTriggerZoneCorner2_X_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner2_Z(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner2_Z_Hex(ID)), 0);
        protected void SetTriggerZoneCorner2_Z(ushort ID, float value) => SetTriggerZoneCorner2_Z_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner3_X(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner3_X_Hex(ID)), 0);
        protected void SetTriggerZoneCorner3_X(ushort ID, float value) => SetTriggerZoneCorner3_X_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        protected float ReturnTriggerZoneCorner3_Z(ushort ID) => BitConverter.ToSingle(BitConverter.GetBytes(ReturnTriggerZoneCorner3_Z_Hex(ID)), 0);
        protected void SetTriggerZoneCorner3_Z(ushort ID, float value) => SetTriggerZoneCorner3_Z_Hex(ID, BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

        #endregion

        #region MethodsForGL

        /// <summary>
        /// [0] x=Corner0.x, y=TrueY, z=Corner0.z
        /// [1] x=Corner1.x, y=MoreHeight, z=Corner1.z
        /// [2] x=Corner2.x, y=CircleRadius, z=Corner2.z
        /// [3] x=Corner3.x, y=MoreHeight+TrueY, z=Corner3.z
        /// </summary>
        protected Matrix4 GetTriggerZoneMatrix4(ushort ID)
        {
            return new Matrix4(
                ReturnTriggerZoneCorner0_X(ID) / 100f,
                ReturnTriggerZoneTrueY(ID) / 100f,
                ReturnTriggerZoneCorner0_Z(ID) / 100f,
                0f,
                ReturnTriggerZoneCorner1_X(ID) / 100f,
                ReturnTriggerZoneMoreHeight(ID) / 100f,
                ReturnTriggerZoneCorner1_Z(ID) / 100f,
                0f,
                ReturnTriggerZoneCorner2_X(ID) / 100f,
                ReturnTriggerZoneCircleRadius(ID) / 100f,
                ReturnTriggerZoneCorner2_Z(ID) / 100f,
                0f,
                ReturnTriggerZoneCorner3_X(ID) / 100f,
                (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f,
                ReturnTriggerZoneCorner3_Z(ID) / 100f,
                0f);
        }

        /// <summary>
        /// [0..3] = 4 corners (X,Z) ; [4] = X:TrueY, Y:TrueY+MoreHeight
        /// </summary>
        protected Vector2[] GetTriggerZone(ushort ID)
        {
            Vector2[] v = new Vector2[5];
            TriggerZoneCategory category = GetSpecialZoneCategory(ID);
            if (category == TriggerZoneCategory.Category01)
            {
                v[0] = new Vector2(ReturnTriggerZoneCorner0_X(ID) / 100f, ReturnTriggerZoneCorner0_Z(ID) / 100f);
                v[1] = new Vector2(ReturnTriggerZoneCorner1_X(ID) / 100f, ReturnTriggerZoneCorner1_Z(ID) / 100f);
                v[2] = new Vector2(ReturnTriggerZoneCorner2_X(ID) / 100f, ReturnTriggerZoneCorner2_Z(ID) / 100f);
                v[3] = new Vector2(ReturnTriggerZoneCorner3_X(ID) / 100f, ReturnTriggerZoneCorner3_Z(ID) / 100f);
                v[4] = new Vector2(ReturnTriggerZoneTrueY(ID) / 100f, (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f);
            }
            else if (category == TriggerZoneCategory.Category02)
            {
                Vector2 temp = new Vector2(ReturnTriggerZoneCorner0_X(ID) / 100f, ReturnTriggerZoneCorner0_Z(ID) / 100f);
                float Dist = (ReturnTriggerZoneCircleRadius(ID) / 100f);
                v[0] = new Vector2(temp.X - Dist, temp.Y - Dist);
                v[1] = new Vector2(temp.X - Dist, temp.Y + Dist);
                v[2] = new Vector2(temp.X + Dist, temp.Y + Dist);
                v[3] = new Vector2(temp.X + Dist, temp.Y - Dist);
                v[4] = new Vector2(ReturnTriggerZoneTrueY(ID) / 100f, (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f);
            }
            else
            {
                v[0] = Vector2.Zero;
                v[1] = Vector2.Zero;
                v[2] = Vector2.Zero;
                v[3] = Vector2.Zero;
                v[4] = Vector2.Zero;
            }
            return v;
        }

        /// <summary>
        /// [0] Center Point ; [1] X:TrueY, Y:TrueY+MoreHeight ; [2] X:CircleRadius, Y:0
        /// </summary>
        protected Vector2[] GetCircleTriggerZone(ushort ID)
        {
            Vector2[] v = new Vector2[3];
            TriggerZoneCategory category = GetSpecialZoneCategory(ID);
            if (category == TriggerZoneCategory.Category02)
            {
                v[0] = new Vector2(ReturnTriggerZoneCorner0_X(ID) / 100f, ReturnTriggerZoneCorner0_Z(ID) / 100f);
                v[1] = new Vector2(ReturnTriggerZoneTrueY(ID) / 100f, (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f);
                v[2] = new Vector2(ReturnTriggerZoneCircleRadius(ID) / 100f, 0);
            }
            else
            {
                v[0] = Vector2.Zero;
                v[1] = Vector2.Zero;
                v[2] = Vector2.Zero;
            }
            return v;
        }

        #endregion
    }
}
