using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Class.Enums;
using OpenTK;
using System.Windows.Forms;
using System.Drawing;

namespace Re4QuadExtremeEditor.src.Class
{
 

    public static class MoveObj
    {
        public static float objSpeedMultiplier = 1.0f;

        public static bool LockMoveSquareVertical = false;
        public static bool LockMoveSquareHorisontal = false;

        public static bool MoveRelativeCamera = true;
        public static bool KeepOnGround = false;


        [Flags]
        public enum MoveDirection
        {
            Null = 0,
            X = 1,
            Y = 2,
            Z = 4
        }

        public struct ObjKey
        {
            public ushort ID { get; }
            public GroupType Group { get; }

            public ObjKey(ushort ID, GroupType Group) 
            {
                this.ID = ID;
                this.Group = Group;
            }

            public override bool Equals(object obj)
            {
                return (obj is ObjKey key && key.Group == Group && key.ID == ID);
            }
            public override int GetHashCode()
            {
                return (Group.ToString() +"-" + ID.ToString()).GetHashCode();
            }
        }

        public static Dictionary<ObjKey, Vector3[]> GetSavedPosition() 
        {
            Dictionary<ObjKey, Vector3[]> r = new Dictionary<ObjKey, Vector3[]>();
            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (item is Object3D obj && item.Parent is TreeNodeGroup)
                {
                    r.Add(new ObjKey(obj.ObjLineRef, obj.Group), SubSelection.GetMovePosition(obj));
                }
            }
            return r;
        }

        public static Dictionary<ObjKey, Vector3[]> GetSavedRotationAngles() 
        {
            Dictionary<ObjKey, Vector3[]> r = new Dictionary<ObjKey, Vector3[]>();
            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (item is Object3D obj && item.Parent is TreeNodeGroup)
                {
                    r.Add(new ObjKey(obj.ObjLineRef, obj.Group), obj.GetObjRotarionAngles_ToMove());
                }
            }
            return r;
        }

        public static Dictionary<ObjKey, Vector3[]> GetSavedScales()
        {
            Dictionary<ObjKey, Vector3[]> r = new Dictionary<ObjKey, Vector3[]>();
            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (item is Object3D obj && item.Parent is TreeNodeGroup)
                {
                    r.Add(new ObjKey(obj.ObjLineRef, obj.Group), obj.GetObjScale_ToMove());
                }
            }
            return r;
        }

        /// <summary>The way the mouse went on a pad, in game units.</summary>
        public static Vector3 MouseWay(MouseEventArgs e, Point oldMouseXY, Camera camera, MoveDirection direction, bool invert)
        {
            int x = e.X - oldMouseXY.X, y = oldMouseXY.Y - e.Y;
            if (invert) { x = -x; y = -y; }
            if (direction == MoveDirection.Y) return new Vector3(0f, y * 10f * objSpeedMultiplier, 0f);
            Vector3 way = MoveZonePosition(Vector3.Zero, x, y, camera, direction);
            way.Y = 0f;
            return way;
        }

        /// <summary>The pads move only the corners of a trigger zone that are chosen in the 3D view, like the gizmo. False when the whole object is meant.</summary>
        private static bool MoveCorners(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, Camera camera, MoveDirection direction, bool invert)
        {
            int corners = CollisionCorners.IsFace(obj) ? 0 : SubSelection.CornersOf(obj);
            bool itemZone = SubSelection.IsItemZone(obj);
            if (corners == 0 || direction == MoveDirection.Y && !itemZone || savedPos == null || savedPos.Length < 6) return false;
            Vector3 way = MouseWay(e, oldMouseXY, camera, direction, invert);
            Vector3[] now = (Vector3[])savedPos.Clone();
            if (direction == MoveDirection.Y)
            {
                now[5].Y += way.Y; // [5] = radius, floor, height
                SubSelection.SetMovePosition(obj, now);
                return true;
            }
            for (int i = 0; i < 4; i++) if ((corners & 1 << i) != 0) now[i + 1] += way;
            SubSelection.SetMovePosition(obj, now);
            return true;
        }

        public static void MoveObjPositionXYZ(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, Camera camera, MoveDirection moveDirection, bool invert)
        {
            if (MoveCorners(obj, e, oldMouseXY, savedPos, camera, moveDirection, invert)) return;
            if (savedPos != null && savedPos.Length >= 1)
            {
                int MousePosX = e.X - oldMouseXY.X;
                int MousePosY = oldMouseXY.Y - e.Y; //invertido
                if (invert)
                {
                    MousePosX = -MousePosX;
                    MousePosY = -MousePosY;
                }

                float sensitivity = 10f * objSpeedMultiplier;

                Vector3 pos = savedPos[0];

                if (moveDirection == MoveDirection.X)
                {
                    if (MoveRelativeCamera)
                    {
                        pos = savedPos[0] + (camera.MoveObjRight * (MousePosX * sensitivity));
                    }
                    else
                    {
                        pos.X = savedPos[0].X + (MousePosX * sensitivity);
                    }
                }
                else if (moveDirection == MoveDirection.Y)
                {
                    pos.Y = savedPos[0].Y + (MousePosY * sensitivity);
                }
                else if (moveDirection == MoveDirection.Z)
                {
                    if (MoveRelativeCamera)
                    {
                        pos = savedPos[0] + (camera.MoveObjFront * (MousePosY * sensitivity));
                    }
                    else
                    {
                        pos.Z = savedPos[0].Z - (MousePosY * sensitivity);
                    }
                }
                else if (moveDirection == (MoveDirection.X | MoveDirection.Y))
                {
                    if (MoveRelativeCamera)
                    {
                        pos = savedPos[0] + (camera.MoveObjRight * (MousePosX * sensitivity));
                        pos.Y = savedPos[0].Y + (MousePosY * sensitivity);
                    }
                    else
                    {
                        pos.X = savedPos[0].X + (MousePosX * sensitivity);
                        pos.Y = savedPos[0].Y + (MousePosY * sensitivity);
                    }
                }
                else if (moveDirection == (MoveDirection.X | MoveDirection.Z))
                {
                    if (MoveRelativeCamera)
                    {
                        pos = savedPos[0] + (camera.MoveObjRight * (MousePosX * sensitivity)) + (camera.MoveObjFront * (MousePosY * sensitivity));
                    }
                    else 
                    {
                        pos.X = savedPos[0].X + (MousePosX * sensitivity);
                        pos.Z = savedPos[0].Z - (MousePosY * sensitivity);
                    }
                }
                else if (moveDirection == (MoveDirection.Y | MoveDirection.Z))
                {
                    if (MoveRelativeCamera)
                    {
                        pos = savedPos[0] + (camera.MoveObjRight * (MousePosX * sensitivity));
                        pos.Y = savedPos[0].Y + (MousePosY * sensitivity);
                    }
                    else
                    {
                        pos.Y = savedPos[0].Y + (MousePosY * sensitivity);
                        pos.Z = savedPos[0].Z + (MousePosX * sensitivity);
                    }
                }

                Vector3[] PosArr = (Vector3[])savedPos.Clone();
                PosArr[0] = pos;

                if (obj.Parent is SpecialNodeGroup s && s.PropertyMethods.GetSpecialType(obj.ObjLineRef) != SpecialType.T03_Items)
                {
                    PosArr[1] = MoveZonePosition(savedPos[1], MousePosX, MousePosY, camera, moveDirection);
                    PosArr[2] = MoveZonePosition(savedPos[2], MousePosX, MousePosY, camera, moveDirection);
                    PosArr[3] = MoveZonePosition(savedPos[3], MousePosX, MousePosY, camera, moveDirection);
                    PosArr[4] = MoveZonePosition(savedPos[4], MousePosX, MousePosY, camera, moveDirection);

                    if (moveDirection.HasFlag(MoveDirection.Y))
                    {
                        Vector3 PosY = savedPos[5];
                        PosY.Y += sensitivity * MousePosY;
                        PosArr[5] = PosY;
                    }
                }

                if (KeepOnGround && !(moveDirection == MoveDirection.Y) && SmdEditor.HasGround)
                {
                    // Trigger-only objects (AEV without an attached item, EAR/SAR, FSE, and
                    // non-T03_Items entries in FileSpecialGroup) never read PosArr[0] back in
                    // SetObjPostion_ToMove_General - see BaseTriggerZoneGroup.SetTriggerZonePos_ToMove_General,
                    // which only consumes value[1]-value[4] (corners) and value[5] (radius/TrueY/moreHeight).
                    // Writing the dropped height into PosArr[0].Y therefore saved a value nothing
                    // ever reads back, which is why Drop to Ground looked like it didn't work for
                    // AEV/EAR/SAR/FSE. The real saved ground height for these types is TrueY, i.e.
                    // PosArr[5].Y.
                    bool isTriggerOnly = obj.Parent is SpecialNodeGroup sg
                        ? sg.PropertyMethods.GetSpecialType(obj.ObjLineRef) != SpecialType.T03_Items
                        : (obj.Group == GroupType.EAR || obj.Group == GroupType.SAR || obj.Group == GroupType.FSE);

                    if (isTriggerOnly && PosArr.Length >= 6)
                    {
                        // PosArr[1]-[4] (the zone corners) are already in the same raw scale that
                        // DropToGround expects/returns (its mesh comparison multiplies vertices by
                        // 100f - see Room.DropToGround), so use their center for the ground lookup
                        // instead of the always-zero PosArr[0].
                        Vector3 zoneCenter = (PosArr[1] + PosArr[2] + PosArr[3] + PosArr[4]) / 4f;
                        Vector3 groundPos = new Vector3(zoneCenter.X, PosArr[0].Y, zoneCenter.Z);

                        Vector3 trueY = PosArr[5];
                        trueY.Y = SmdEditor.DropToGround(groundPos, obj);
                        PosArr[5] = trueY;
                    }
                    else
                    {
                        PosArr[0].Y = SmdEditor.DropToGround(PosArr[0], obj);
                    }
                }

                SubSelection.SetMovePosition(obj, PosArr);

            }

        }

        public static void MoveObjRotationAnglesXYZ(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, MoveDirection moveDirection, bool invert) 
        {
            if (savedPos != null && savedPos.Length >= 1)
            {
                int MousePosX = e.X - oldMouseXY.X;
                if (invert)
                {
                    MousePosX = -MousePosX;
                }

                float sensitivity = 0.005f * objSpeedMultiplier;

                Vector3 angle = savedPos[0];

                if (moveDirection == MoveDirection.X)
                {
                    angle.X += sensitivity * MousePosX;
                }
                else if (moveDirection == MoveDirection.Y)
                {
                    angle.Y += sensitivity * MousePosX;
                }
                else if (moveDirection == MoveDirection.Z)
                {
                    angle.Z += sensitivity * MousePosX;
                }

                Vector3[] Arr = (Vector3[])savedPos.Clone();
                Arr[0] = angle;
                obj.SetObjRotarionAngles_ToMove(Arr);
            }
        }

        public static void MoveObjScaleXYZ(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, MoveDirection moveDirection, bool invert)
        {
            if (savedPos != null && savedPos.Length >= 1)
            {
                int MousePosX = e.X - oldMouseXY.X;
                int MousePosY = oldMouseXY.Y - e.Y; //invertido
                if (invert)
                {
                    MousePosX = -MousePosX;
                    MousePosY = -MousePosY;
                }

                float sensitivity = 0.001f * objSpeedMultiplier;

                Vector3 scale = savedPos[0];

                if (moveDirection == MoveDirection.X)
                {
                    scale.X += sensitivity * MousePosX;
                }
                else if (moveDirection == MoveDirection.Y)
                {
                    scale.Y += sensitivity * MousePosX;
                }
                else if (moveDirection == MoveDirection.Z)
                {
                    scale.Z += sensitivity * MousePosX;
                }
                else if (moveDirection.HasFlag(MoveDirection.X | MoveDirection.Y | MoveDirection.Z))
                {
                    scale.X += sensitivity * MousePosY;
                    scale.Y += sensitivity * MousePosY;
                    scale.Z += sensitivity * MousePosY;
                }

                Vector3[] Arr = (Vector3[])savedPos.Clone();
                Arr[0] = scale;
                obj.SetObjScale_ToMove(Arr);

            }
        }

        // triggerZone
        public static void MoveTriggerZonePositionXZ(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, Camera camera, MoveDirection moveDirection, bool invert, MoveObjType MoveObjTypeSelected, SpecialZoneCategory category)
        {
            if (!MoveObjTypeSelected.HasFlag(MoveObjType.__WallPoint01and12XZ) && !MoveObjTypeSelected.HasFlag(MoveObjType.__WallPoint12and23XZ)
                && MoveCorners(obj, e, oldMouseXY, savedPos, camera, moveDirection, invert)) return;
            if (savedPos != null && savedPos.Length >= 5)
            {
                int MousePosX = e.X - oldMouseXY.X;
                int MousePosY = oldMouseXY.Y - e.Y; // invertido
                if (invert)
                {
                    MousePosX = -MousePosX;
                    MousePosY = -MousePosY;
                }

                Vector3[] PosArr = (Vector3[])savedPos.Clone();

                if (category == SpecialZoneCategory.Category01)
                {
                    if (MoveObjTypeSelected.HasFlag(MoveObjType.__AllPointsXZ))
                    {
                        PosArr[1] = MoveZonePosition(savedPos[1], MousePosX, MousePosY, camera, moveDirection);
                        PosArr[2] = MoveZonePosition(savedPos[2], MousePosX, MousePosY, camera, moveDirection);
                        PosArr[3] = MoveZonePosition(savedPos[3], MousePosX, MousePosY, camera, moveDirection);
                        PosArr[4] = MoveZonePosition(savedPos[4], MousePosX, MousePosY, camera, moveDirection);
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__Point0XZ))
                    {
                        PosArr[1] = MoveZonePosition(savedPos[1], MousePosX, MousePosY, camera, moveDirection);
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__Point1XZ))
                    {
                        PosArr[2] = MoveZonePosition(savedPos[2], MousePosX, MousePosY, camera, moveDirection);
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__Point2XZ))
                    {
                        PosArr[3] = MoveZonePosition(savedPos[3], MousePosX, MousePosY, camera, moveDirection);
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__Point3XZ))
                    {
                        PosArr[4] = MoveZonePosition(savedPos[4], MousePosX, MousePosY, camera, moveDirection);
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__WallPoint01and12XZ))
                    {
                        //MoveZoneWall(ref PosArr[1], ref PosArr[2], MousePosX);
                        if (moveDirection.HasFlag(MoveDirection.X) && !moveDirection.HasFlag(MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[1], ref PosArr[2], MousePosX);
                        }
                        else if (moveDirection.HasFlag(MoveDirection.Z) && !moveDirection.HasFlag(MoveDirection.X))
                        {
                            MoveZoneWall(ref PosArr[2], ref PosArr[3], MousePosX);
                        }
                        else if (moveDirection == (MoveDirection.X | MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[1], ref PosArr[2], MousePosX);
                            MoveZoneWall(ref PosArr[2], ref PosArr[3], MousePosX);
                        }
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__WallPoint12and23XZ))
                    {
                        //MoveZoneWall(ref PosArr[2], ref PosArr[3], MousePosX);
                        if (moveDirection.HasFlag(MoveDirection.X) && !moveDirection.HasFlag(MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[2], ref PosArr[3], MousePosX);
                        }
                        else if (moveDirection.HasFlag(MoveDirection.Z) && !moveDirection.HasFlag(MoveDirection.X))
                        {
                            MoveZoneWall(ref PosArr[3], ref PosArr[4], MousePosX);
                        }
                        else if (moveDirection == (MoveDirection.X | MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[2], ref PosArr[3], MousePosX);
                            MoveZoneWall(ref PosArr[3], ref PosArr[4], MousePosX);
                        }
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__Wallpoint23and30XZ))
                    {
                        //MoveZoneWall(ref PosArr[3], ref PosArr[4], MousePosX);
                        if (moveDirection.HasFlag(MoveDirection.X) && !moveDirection.HasFlag(MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[3], ref PosArr[4], MousePosX);
                        }
                        else if (moveDirection.HasFlag(MoveDirection.Z) && !moveDirection.HasFlag(MoveDirection.X))
                        {
                            MoveZoneWall(ref PosArr[4], ref PosArr[1], MousePosX);
                        }
                        else if (moveDirection == (MoveDirection.X | MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[3], ref PosArr[4], MousePosX);
                            MoveZoneWall(ref PosArr[4], ref PosArr[1], MousePosX);
                        }
                    }
                    else if (MoveObjTypeSelected.HasFlag(MoveObjType.__WallPoint30and01XZ))
                    {
                        //MoveZoneWall(ref PosArr[4], ref PosArr[1], MousePosX);
                        if (moveDirection.HasFlag(MoveDirection.X) && !moveDirection.HasFlag(MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[4], ref PosArr[1], MousePosX);
                        }
                        else if (moveDirection.HasFlag(MoveDirection.Z) && !moveDirection.HasFlag(MoveDirection.X))
                        {
                            MoveZoneWall(ref PosArr[1], ref PosArr[2], MousePosX);
                        }
                        else if (moveDirection == (MoveDirection.X | MoveDirection.Z))
                        {
                            MoveZoneWall(ref PosArr[4], ref PosArr[1], MousePosX);
                            MoveZoneWall(ref PosArr[1], ref PosArr[2], MousePosX);
                        }
                    }

                    for (int i = 1; i <= 4; i++)
                    {
                        if (float.IsNaN(PosArr[i].X) || float.IsNaN(PosArr[i].Y))
                        {
                            PosArr[i] = savedPos[i];
                        }
                    }
                   
                }
                else if (category == SpecialZoneCategory.Category02)
                {
                   PosArr[1] = MoveZonePosition(savedPos[1], MousePosX, MousePosY, camera, moveDirection);
                }

                obj.SetObjPostion_ToMove_General(PosArr);
            }
        }

        private static Vector3 MoveZonePosition(Vector3 savedPos, int MousePosX, int MousePosY, Camera camera, MoveDirection moveDirection) 
        {
            Vector3 vec = savedPos;
            float sensitivity = 10f * objSpeedMultiplier;

            if (moveDirection == MoveDirection.X)
            {
                if (MoveRelativeCamera)
                {
                    vec = savedPos + (camera.MoveObjRight * (MousePosX * sensitivity));
                }
                else
                {
                    vec.X = savedPos.X + (MousePosX * sensitivity);
                }
            }
            else if (moveDirection == MoveDirection.Z)
            {
                if (MoveRelativeCamera)
                {
                    vec = savedPos + (camera.MoveObjFront * (MousePosY * sensitivity));
                }
                else
                {
                    vec.Z = savedPos.Z + (MousePosY * sensitivity);
                }
            }
            else if (moveDirection == (MoveDirection.X | MoveDirection.Z))
            {
                if (MoveRelativeCamera)
                {
                    vec = savedPos + (camera.MoveObjRight * (MousePosX * sensitivity)) + (camera.MoveObjFront * (MousePosY * sensitivity));
                }
                else
                {
                    vec.X = savedPos.X + (MousePosX * sensitivity);
                    vec.Z = savedPos.Z + (MousePosY * sensitivity);
                }
            }
            return vec;
        }

        private static void MoveZoneWall(ref Vector3 pointA, ref Vector3 pointB, int MousePos) 
        {
            float sensitivity = 10f * objSpeedMultiplier;
            Vector3 direction = Vector3.Normalize((pointA - pointB) / 100);
            float yaw = (float)Math.Atan2(direction.Z, direction.X);
            Vector3 side = Vector3.Zero;
            side.X = (float)Math.Cos(yaw);
            side.Z = (float)Math.Sin(yaw);
            side = Vector3.Normalize(side);
            Vector3 front  = Vector3.Normalize(Vector3.Cross(side, Vector3.UnitY));
            pointA += front * sensitivity * MousePos;
            pointB += front * sensitivity * MousePos;
        }

        public static void MoveTriggerZonePositionY(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, bool invert)
        {
            if (savedPos != null && savedPos.Length >= 6)
            {
                int MousePosY = oldMouseXY.Y - e.Y; // pode ser invertido
                if (invert)
                {
                    MousePosY = -MousePosY;
                }

                float sensitivity = 10f * objSpeedMultiplier;

                Vector3 PosY = savedPos[5];
                PosY.Y += sensitivity * MousePosY;

                Vector3[] Arr = (Vector3[])savedPos.Clone();
                Arr[5] = PosY;
                obj.SetObjPostion_ToMove_General(Arr);
            }
        }

        public static void MoveTriggerZoneHeight(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, bool invert)
        {
            if (savedPos != null && savedPos.Length >= 6)
            {
                int MousePosX = e.X - oldMouseXY.X;
                if (invert)
                {
                    MousePosX = -MousePosX;
                }

                float sensitivity = 5f * objSpeedMultiplier;

                Vector3 Height = savedPos[5];
                Height.Z += sensitivity * MousePosX;

                Vector3[] Arr = (Vector3[])savedPos.Clone();
                Arr[5] = Height;
                obj.SetObjPostion_ToMove_General(Arr);
            }
        }

        public static void MoveZoneRotate(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, bool invert) // triggerZone And AshleyZone
        {
            if (savedPos != null && savedPos.Length >= 7)
            {
                int MousePosX = e.X - oldMouseXY.X;
                if (invert)
                {
                    MousePosX = -MousePosX;
                }

                float sensitivity = 0.002f * objSpeedMultiplier;

                Vector3[] Arr = (Vector3[])savedPos.Clone();

                Matrix4 rotation = Matrix4.CreateRotationY(sensitivity * MousePosX);

                Arr[1] = (new Vector4(savedPos[1] - savedPos[6], 1) * rotation).Xyz + savedPos[6];
                Arr[2] = (new Vector4(savedPos[2] - savedPos[6], 1) * rotation).Xyz + savedPos[6];
                Arr[3] = (new Vector4(savedPos[3] - savedPos[6], 1) * rotation).Xyz + savedPos[6];
                Arr[4] = (new Vector4(savedPos[4] - savedPos[6], 1) * rotation).Xyz + savedPos[6];

                obj.SetObjPostion_ToMove_General(Arr);

            }
        }

        public static void MoveTriggerZoneScale(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, bool invert, SpecialZoneCategory category)
        {
            if (savedPos != null && savedPos.Length >= 6)
            {
                int MousePosX = e.X - oldMouseXY.X;
                if (invert)
                {
                    MousePosX = -MousePosX;
                }
                Vector3[] Arr = (Vector3[])savedPos.Clone();

                if (category == SpecialZoneCategory.Category01)
                {
                    //float sensitivity = 2f * Globals.objSpeedMultiplier;
                    //Arr[1].X = savedPos[1].X - (sensitivity * MousePosX);
                    //Arr[1].Z = savedPos[1].Z - (sensitivity * MousePosX);
                    //Arr[2].X = savedPos[2].X + (sensitivity * MousePosX);
                    //Arr[2].Z = savedPos[2].Z - (sensitivity * MousePosX);
                    //Arr[3].X = savedPos[3].X + (sensitivity * MousePosX);
                    //Arr[3].Z = savedPos[3].Z + (sensitivity * MousePosX);
                    //Arr[4].X = savedPos[4].X - (sensitivity * MousePosX);
                    //Arr[4].Z = savedPos[4].Z + (sensitivity * MousePosX);
                    MoveZoneWall(ref Arr[1], ref Arr[2], MousePosX);
                    MoveZoneWall(ref Arr[2], ref Arr[3], MousePosX);
                    MoveZoneWall(ref Arr[3], ref Arr[4], MousePosX);
                    MoveZoneWall(ref Arr[4], ref Arr[1], MousePosX);

                    for (int i = 1; i <= 4; i++)
                    {
                        if (float.IsNaN(Arr[i].X) || float.IsNaN(Arr[i].Z))
                        {
                            Arr[i] = savedPos[i];
                        }
                    }
                }
                else if (category == SpecialZoneCategory.Category02)
                {
                    float sensitivity = 5f * objSpeedMultiplier;
                    Vector3 Scale = savedPos[5];
                    Scale.X += sensitivity * MousePosX;
                    Arr[5] = Scale;
                }

                obj.SetObjPostion_ToMove_General(Arr);

            }

        }

        public static void MoveAshleyZoneScale(Object3D obj, MouseEventArgs e, Point oldMouseXY, Vector3[] savedPos, bool invert)
        {
            if (savedPos != null && savedPos.Length >= 5)
            {
                int MousePosX = e.X - oldMouseXY.X;
                if (invert)
                {
                    MousePosX = -MousePosX;
                }
                Vector3[] Arr = (Vector3[])savedPos.Clone();
                MoveZoneWall(ref Arr[1], ref Arr[2], MousePosX);
                MoveZoneWall(ref Arr[2], ref Arr[3], MousePosX);
                MoveZoneWall(ref Arr[3], ref Arr[4], MousePosX);
                MoveZoneWall(ref Arr[4], ref Arr[1], MousePosX);
                for (int i = 1; i <= 4; i++)
                {
                    if (float.IsNaN(Arr[i].X) || float.IsNaN(Arr[i].Z))
                    {
                        Arr[i] = savedPos[i];
                    }
                }
                obj.SetObjPostion_ToMove_General(Arr);
            }
        }

        /// <summary>
        /// Moves every currently selected object (of any type: ESL, ITA, AEV, EAR, SAR, EMI, ESE,
        /// DSE, FSE, LIT, EtcModel, Special, EFFBLOB...) so that its main position ([0] in the
        /// GetObjPostion_ToMove_General array) lands exactly on the camera's current position.
        ///
        /// IMPORTANT: GetObjPostion_ToMove_General and GetObjPosition_ToCamera use different unit
        /// scales *per file type* (e.g. ESL's ToMove_General values are the raw value * 10, while
        /// its ToCamera value is the raw value / 10 - other types use yet other factors, or none
        /// at all). camera.Position is only meaningful in the ToCamera scale (it's built from/
        /// compared against ToCamera values everywhere else in the renderer), so a plain subtraction
        /// against ToMove_General would be off by whatever that type's scale factor happens to be.
        /// To stay correct for every type without hardcoding a factor per file, each object's own
        /// per-axis ratio between its ToMove_General[0] and its ToCamera value is computed on the
        /// spot and used to convert the camera's position into that object's ToMove_General scale
        /// before the shift is applied. Every other point the object owns (trigger zone corners,
        /// height/radius helpers, etc.) is shifted by the same delta, preserving the object's
        /// shape/size - this mirrors how MoveObjPositionXYZ drags a whole trigger zone rather than
        /// collapsing it onto one point. Registers a single undo transaction for the whole operation.
        /// </summary>
        public static void MoveSelectedObjectsToCamera(Camera camera)
        {
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0 || camera == null)
            {
                return;
            }

            // Target 50 render units in front of the camera (along its look direction)
            // instead of the camera's own position - same distance/approach as NewAge's
            // "Get" (G shortcut). Landing objects exactly on the camera puts them behind
            // your view/inside the near clip; 50 units out lands them roughly where
            // you're actually looking.
            Vector3 front = camera.Front;
            if (front.LengthSquared < 0.0001f) front = -Vector3.UnitZ;
            front = Vector3.Normalize(front);
            Vector3 cameraPos;
            // on the floor or wall in the middle of the view; the fixed distance is only for a view of the sky
            if (!SceneRay.Hit(camera.Position, front, DataBase.SelectedNodes.Values, out cameraPos)) cameraPos = camera.Position + front * 50.0f;

            MoveSelectedObjectsToRenderPosition(cameraPos);
        }

        /// <summary>
        /// "Move to 0 Pos": moves every selected object to the coordinates 0, 0, 0 (any file type). Same logic as
        /// MoveSelectedObjectsToCamera with the target at the origin, so the objects keep their shape/size and one
        /// undo entry covers the whole operation.
        /// </summary>
        public static void MoveSelectedObjectsToZero()
        {
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0)
            {
                return;
            }

            MoveSelectedObjectsToRenderPosition(Vector3.Zero);
        }

        /// <summary>Sets the rotation of every selected object to 0 (one undo entry). Objects without rotation are skipped.</summary>
        public static void SetSelectedObjectsRotationToZero()
        {
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0) return;

            UndoManager.BeginTransaction();
            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (!(item is Object3D obj) || !(item.Parent is TreeNodeGroup)) continue;
                try
                {
                    Vector3[] rot = obj.GetObjRotarionAngles_ToMove();
                    if (rot == null || rot.Length == 0) continue;
                    Vector3[] newRot = (Vector3[])rot.Clone();
                    newRot[0] = Vector3.Zero;
                    obj.SetObjRotarionAngles_ToMove(newRot);
                }
                catch (Exception) { }
            }
            UndoManager.CommitTransaction();
        }

        /// <summary>Moves the selected objects to a point given in the ToCamera (render) scale; see MoveSelectedObjectsToCamera.</summary>
        private static void MoveSelectedObjectsToRenderPosition(Vector3 cameraPos)
        {
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0)
            {
                return;
            }

            UndoManager.BeginTransaction();

            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (!(item is Object3D obj) || !(item.Parent is TreeNodeGroup)) continue;

                Vector3[] currentPos;
                try { currentPos = SubSelection.GetMovePosition(obj); }
                catch (Exception) { continue; }

                if (currentPos == null || currentPos.Length == 0) continue;

                Vector3 cameraSpacePos;
                try { cameraSpacePos = SubSelection.GetViewPosition(obj); }
                catch (Exception) { continue; }

                Vector3 delta;

                // Trigger-only objects (e.g. AEV with no attached item) always report
                // currentPos[0] == Vector3.Zero from GetObjPostion_ToMove_General, since [0]
                // is only populated for T03_Items. Deriving a per-axis scale factor from a
                // zero reference collapses to zero on every axis, producing zero delta and no
                // movement.
                //
                // GetObjPosition_ToCamera (cameraSpacePos) already computes the correct full
                // X/Y/Z reference point for every file type, trigger-only included - each type
                // implements it independently (e.g. FileSpecialGroup/ESAR/FSE all average the
                // zone corners for X/Z and the TrueY min/max for Y). Use it directly as the
                // reference instead of reconstructing one from GetObjPostion_ToMove_General's
                // pos[6], which only computes X/Z and leaves Y at zero.
                bool itemZone = SubSelection.IsItemZone(obj);
                bool isTriggerOnly = currentPos.Length > 6 && (currentPos[0] == Vector3.Zero || itemZone);

                if (isTriggerOnly)
                {
                    // GetObjPosition_ToCamera for trigger-only types builds cameraSpacePos from
                    // raw-value/100f reads (see GetTriggerZone / GetTriggerZonePos_ToCamera in
                    // FileSpecialGroup/BaseTriggerZoneGroup - every corner, TrueY, MoreHeight,
                    // and CircleRadius read there is divided by 100f). camera.Position lives in
                    // that same /100 "render" space. GetObjPostion_ToMove_General's corners
                    // (pos[1-4]/[5]/[6]), by contrast, are the raw values with no division.
                    // So a render-space delta must be scaled back up by 100 before it's added to
                    // the raw corners, or the shift lands 100x too small relative to the box's
                    // own size - which is what "grows/distorts instead of moving" looks like when
                    // it's applied uniformly against numbers that are already 100x larger.
                    delta = (cameraPos - cameraSpacePos) * 100f;
                }
                else
                {
                    // per-axis scale factor between this object's own ToMove_General[0] and its
                    // ToCamera position (e.g. 10x for ESL, 1x for AEV/ITA...). 100 on any axis where
                    // the ToCamera value is ~0 (a new object, or a cleared enemy).
                    float scaleX = SafeRatio(currentPos[0].X, cameraSpacePos.X);
                    float scaleY = SafeRatio(currentPos[0].Y, cameraSpacePos.Y);
                    float scaleZ = SafeRatio(currentPos[0].Z, cameraSpacePos.Z);

                    Vector3 cameraPosInObjScale = new Vector3(
                        cameraPos.X * scaleX,
                        cameraPos.Y * scaleY,
                        cameraPos.Z * scaleZ);

                    delta = cameraPosInObjScale - currentPos[0];
                }

                Vector3[] newPos = (Vector3[])currentPos.Clone();
                for (int i = 0; i < newPos.Length; i++)
                {
                    // an item and its trigger zone move one without the other
                    if (itemZone && i == 0 || !isTriggerOnly && currentPos.Length > 6 && i != 0 && item.Parent is SpecialNodeGroup) continue;
                    if (isTriggerOnly && i == 5)
                    {
                        // [5] packs (radius, TrueY, moreHeight) as scalars, not a spatial
                        // point. Radius and moreHeight must stay untouched; only TrueY (Y)
                        // shifts with the trigger's vertical movement.
                        newPos[5] = new Vector3(currentPos[5].X, currentPos[5].Y + delta.Y, currentPos[5].Z);
                        continue;
                    }

                    // index 5 (when present, non-trigger case) is not a spatial point: it
                    // packs TriggerZoneCircleRadius/TrueY/MoreHeight scalar values into a
                    // Vector3 for convenience, so it must be left untouched rather than
                    // shifted like a position.
                    if (i == 5) continue;

                    newPos[i] = currentPos[i] + delta;
                }

                try { SubSelection.SetMovePosition(obj, newPos); } catch (Exception) { }
            }

            UndoManager.CommitTransaction();
        }

        /// <summary>
        /// Returns moveScaleValue / cameraScaleValue, i.e. the multiplier that converts a
        /// ToCamera-scale coordinate into ToMove_General scale for one axis. For an object at 0 the
        /// two values say nothing: 100, the scale of every format.
        /// </summary>
        private static float SafeRatio(float moveScaleValue, float cameraScaleValue)
        {
            const float epsilon = 0.0001f;
            if (Math.Abs(cameraScaleValue) < epsilon)
            {
                return 100f;
            }
            return moveScaleValue / cameraScaleValue;
        }

        /// <summary>
        /// Public per-axis version of the scale-ratio calculation MoveSelectedObjectsToCamera
        /// uses internally (see SafeRatio) - the same "which multiplier converts a ToCamera-scale
        /// delta into ToMove_General scale" logic, exposed so other features (the Blender Mode
        /// gizmo) that need to apply a camera-space drag delta to an object's ToMove_General[0]
        /// position don't have to re-derive or guess it per object type.
        /// </summary>
        public static Vector3 GetToCameraToMoveScale(Vector3 toMovePos, Vector3 toCameraPos)
        {
            return new Vector3(
                SafeRatio(toMovePos.X, toCameraPos.X),
                SafeRatio(toMovePos.Y, toCameraPos.Y),
                SafeRatio(toMovePos.Z, toCameraPos.Z));
        }

        #region Move With the Camera

        // "Move With the Camera": the selected objects are attached to the camera. Each one
        // keeps the offset it had (expressed in the camera's own right/up/front axes, in render
        // space) when the mode was switched on, so it follows every camera move/turn as if it
        // were being dragged along.
        private class CameraFollowItem
        {
            public Object3D Obj;
            public Vector3 LocalOffset;   // render-space offset in camera axes (right, up, front)
            public Vector3 ToMoveScale;   // ToCamera -> ToMove_General per-axis multiplier
            public bool TriggerOnly;
        }

        private static readonly List<CameraFollowItem> cameraFollowItems = new List<CameraFollowItem>();

        public static bool MoveWithCameraActive { get { return cameraFollowItems.Count > 0; } }

        /// <summary>
        /// Attaches every currently selected object to the camera. Returns false when nothing
        /// usable is selected. One undo entry covers the whole attached session (committed by
        /// EndMoveWithCamera).
        /// </summary>
        public static bool BeginMoveWithCamera(Camera camera)
        {
            cameraFollowItems.Clear();
            if (camera == null || DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0)
            {
                return false;
            }

            Vector3 camPos = camera.Position;
            Vector3 right = camera.Right, up = camera.Up, front = camera.Front;

            foreach (var item in DataBase.SelectedNodes.Values)
            {
                if (!(item is Object3D obj) || !(item.Parent is TreeNodeGroup)) continue;

                try
                {
                    Vector3[] toMove = SubSelection.GetMovePosition(obj);
                    Vector3 toCam = SubSelection.GetViewPosition(obj);
                    if (toMove == null || toMove.Length == 0) continue;

                    bool triggerOnly = toMove.Length > 6 && (toMove[0] == Vector3.Zero || SubSelection.IsItemZone(obj));
                    Vector3 rel = toCam - camPos;

                    cameraFollowItems.Add(new CameraFollowItem
                    {
                        Obj = obj,
                        TriggerOnly = triggerOnly,
                        ToMoveScale = triggerOnly ? new Vector3(100f) : GetToCameraToMoveScale(toMove[0], toCam),
                        LocalOffset = new Vector3(Vector3.Dot(rel, right), Vector3.Dot(rel, up), Vector3.Dot(rel, front))
                    });
                }
                catch (Exception) { }
            }

            if (cameraFollowItems.Count == 0) return false;

            UndoManager.BeginTransaction();
            return true;
        }

        /// <summary>Call once per frame (before rendering) while the mode is active.</summary>
        public static void UpdateMoveWithCamera(Camera camera)
        {
            if (camera == null || cameraFollowItems.Count == 0) return;

            Vector3 camPos = camera.Position;
            Vector3 right = camera.Right, up = camera.Up, front = camera.Front;

            foreach (CameraFollowItem f in cameraFollowItems)
            {
                try
                {
                    Vector3 desired = camPos + right * f.LocalOffset.X + up * f.LocalOffset.Y + front * f.LocalOffset.Z;
                    Vector3 current = SubSelection.GetViewPosition(f.Obj);
                    Vector3 d = desired - current;
                    if (d.LengthSquared < 1e-8f) continue;

                    Vector3 delta = new Vector3(d.X * f.ToMoveScale.X, d.Y * f.ToMoveScale.Y, d.Z * f.ToMoveScale.Z);

                    Vector3[] pos = SubSelection.GetMovePosition(f.Obj);
                    if (pos == null) continue;
                    Vector3[] np = (Vector3[])pos.Clone();
                    bool itemZone = SubSelection.IsItemZone(f.Obj);
                    bool ownPlace = !f.TriggerOnly && np.Length > 6 && f.Obj.Parent is SpecialNodeGroup; // an item does not take its zone along
                    for (int i = 0; i < np.Length; i++)
                    {
                        if (itemZone && i == 0 || ownPlace && i != 0) continue;
                        if (i == 5)
                        {
                            // packed scalars (radius, TrueY, moreHeight): only TrueY follows Y
                            if (f.TriggerOnly) np[5] = new Vector3(pos[5].X, pos[5].Y + delta.Y, pos[5].Z);
                            continue;
                        }
                        np[i] = pos[i] + delta;
                    }
                    SubSelection.SetMovePosition(f.Obj, np);
                }
                catch (Exception) { }
            }
        }

        /// <summary>Detaches the objects and commits the single undo entry for the session.</summary>
        public static void EndMoveWithCamera()
        {
            if (cameraFollowItems.Count == 0) return;
            cameraFollowItems.Clear();
            UndoManager.CommitTransaction();
        }

        #endregion

    }
}
