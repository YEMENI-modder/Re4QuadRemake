using System;
using System.Collections.Generic;

namespace Re4QuadExtremeEditor.src.Class.Anim
{
    /// <summary>3x4 matrix, column vectors, as the game's Mtx.</summary>
    public struct Mat
    {
        public float M00, M01, M02, M03, M10, M11, M12, M13, M20, M21, M22, M23;

        public static Mat Identity { get { return new Mat { M00 = 1, M11 = 1, M22 = 1 }; } }

        /// <summary>bio4.exe RotMatrix: X, then Y, then Z (radians).</summary>
        public static Mat Rotation(V3 a)
        {
            float sx = (float)Math.Sin(a.X), sy = (float)Math.Sin(a.Y), sz = (float)Math.Sin(a.Z);
            float cx = (float)Math.Cos(a.X), cy = (float)Math.Cos(a.Y), cz = (float)Math.Cos(a.Z);
            return new Mat
            {
                M00 = cz * cy, M01 = cz * sx * sy - cx * sz, M02 = cz * cx * sy + sz * sx,
                M10 = sz * cy, M11 = sz * sx * sy + cz * cx, M12 = cx * sz * sy - cz * sx,
                M20 = -sy, M21 = sx * cy, M22 = cy * cx
            };
        }

        public static Mat RotationAxis(V3 axis, float angle)
        {
            V3 u = axis.Normalized();
            float s = (float)Math.Sin(angle), c = (float)Math.Cos(angle), t = 1f - c;
            return new Mat
            {
                M00 = t * u.X * u.X + c, M01 = t * u.X * u.Y - s * u.Z, M02 = t * u.X * u.Z + s * u.Y,
                M10 = t * u.X * u.Y + s * u.Z, M11 = t * u.Y * u.Y + c, M12 = t * u.Y * u.Z - s * u.X,
                M20 = t * u.X * u.Z - s * u.Y, M21 = t * u.Y * u.Z + s * u.X, M22 = t * u.Z * u.Z + c
            };
        }

        public static Mat FromColumns(V3 x, V3 y, V3 z)
        {
            return new Mat { M00 = x.X, M10 = x.Y, M20 = x.Z, M01 = y.X, M11 = y.Y, M21 = y.Z, M02 = z.X, M12 = z.Y, M22 = z.Z };
        }

        public static Mat operator *(Mat a, Mat b)
        {
            return new Mat
            {
                M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20,
                M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21,
                M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22,
                M03 = a.M00 * b.M03 + a.M01 * b.M13 + a.M02 * b.M23 + a.M03,
                M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20,
                M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21,
                M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22,
                M13 = a.M10 * b.M03 + a.M11 * b.M13 + a.M12 * b.M23 + a.M13,
                M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20,
                M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21,
                M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22,
                M23 = a.M20 * b.M03 + a.M21 * b.M13 + a.M22 * b.M23 + a.M23
            };
        }

        public V3 Point(V3 v)
        {
            return new V3(M00 * v.X + M01 * v.Y + M02 * v.Z + M03, M10 * v.X + M11 * v.Y + M12 * v.Z + M13, M20 * v.X + M21 * v.Y + M22 * v.Z + M23);
        }

        public V3 Direction(V3 v)
        {
            return new V3(M00 * v.X + M01 * v.Y + M02 * v.Z, M10 * v.X + M11 * v.Y + M12 * v.Z, M20 * v.X + M21 * v.Y + M22 * v.Z);
        }

        public V3 Translation { get { return new V3(M03, M13, M23); } }

        public Mat At(V3 p) { Mat m = this; m.M03 = p.X; m.M13 = p.Y; m.M23 = p.Z; return m; }

        public Mat Transposed()
        {
            return new Mat { M00 = M00, M01 = M10, M02 = M20, M10 = M01, M11 = M11, M12 = M21, M20 = M02, M21 = M12, M22 = M22 };
        }

        public Mat Inverse()
        {
            float a = M11 * M22 - M12 * M21, b = M12 * M20 - M10 * M22, c = M10 * M21 - M11 * M20;
            float det = M00 * a + M01 * b + M02 * c;
            if (Math.Abs(det) < 1e-12f) return Identity;
            float d = 1f / det;
            var r = new Mat
            {
                M00 = a * d, M01 = (M02 * M21 - M01 * M22) * d, M02 = (M01 * M12 - M02 * M11) * d,
                M10 = b * d, M11 = (M00 * M22 - M02 * M20) * d, M12 = (M02 * M10 - M00 * M12) * d,
                M20 = c * d, M21 = (M01 * M20 - M00 * M21) * d, M22 = (M00 * M11 - M01 * M10) * d
            };
            return r.At(r.Direction(Translation) * -1f);
        }
    }

    public struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator *(V3 a, float f) { return new V3(a.X * f, a.Y * f, a.Z * f); }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public V3 Normalized() { float l = Length; return l < 1e-6f ? new V3() : this * (1f / l); }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
    }

    /// <summary>
    /// Skeleton of one enemy (bone number -> parent and offset from the parent, BIN units) and the
    /// pose of one motion on it, following MotionMoveCore / IKInit / InverseKinematics of bio4.exe.
    /// Not done: motion blending, floor snapping and the twist spread over IK chains.
    /// </summary>
    public sealed class EnemyPose
    {
        private const int NoBone = -1;

        private readonly int count;
        private readonly int[] parent;
        private readonly V3[] offset, bindPosition;

        public EnemyPose(IDictionary<int, KeyValuePair<int, V3>> bones)
        {
            foreach (int id in bones.Keys) count = Math.Max(count, id + 1);
            parent = new int[count];
            offset = new V3[count];
            bindPosition = new V3[count];
            for (int i = 0; i < count; i++)
            {
                KeyValuePair<int, V3> bone;
                bool known = bones.TryGetValue(i, out bone);
                parent[i] = known && bone.Key >= 0 && bone.Key < count && bone.Key != i ? bone.Key : NoBone;
                offset[i] = known ? bone.Value : new V3();
            }
            for (int i = 0; i < count; i++)
            {
                V3 p = new V3();
                for (int b = i, depth = 0; b != NoBone && depth <= count; b = parent[b], depth++) p += offset[b];
                bindPosition[i] = p;
            }
        }

        public V3 BindPosition(int bone) { return bindPosition[bone]; }

        public int Count { get { return count; } }

        /// <summary>Skinning matrices (pose * inverse bind), one per bone number.</summary>
        public Mat[] Solve(FcvFile motion, float frame)
        {
            var angle = new V3[count];
            var position = (V3[])offset.Clone();
            var scale = new V3[count];
            var hasPosition = new bool[count];
            for (int i = 0; i < count; i++) scale[i] = new V3(1, 1, 1);

            foreach (FcvFile.Track t in motion.Tracks)
            {
                // kind 0x01 / 0x40 move the whole enemy, types 6 / 7 the camera
                if (t.Kind == 0x01 || t.Kind == 0x40 || t.DataType == 6 || t.DataType == 7 || t.Bone >= count) continue;
                var value = new V3(t.X.Sample(frame), t.Y.Sample(frame), t.Z.Sample(frame));
                if ((t.Kind & 0x02) != 0) angle[t.Bone] = value;
                else if ((t.Kind & 0x04) != 0) { position[t.Bone] = value; hasPosition[t.Bone] = true; }
                else if ((t.Kind & 0x08) != 0) scale[t.Bone] = value;
                else if ((t.Kind & 0x30) != 0) angle[t.Bone] = value;
            }

            var local = new Mat[count];
            for (int i = 0; i < count; i++)
            {
                Mat m = Mat.Rotation(angle[i]).At(position[i]);
                V3 s = scale[i];
                m.M00 *= s.X; m.M10 *= s.X; m.M20 *= s.X;
                m.M01 *= s.Y; m.M11 *= s.Y; m.M21 *= s.Y;
                m.M02 *= s.Z; m.M12 *= s.Z; m.M22 *= s.Z;
                local[i] = m;
            }
            Mat[] world = World(local);

            foreach (FcvFile.Track t in motion.Tracks)
            {
                if ((t.Kind & 0x30) == 0 || t.DataType > 5) continue;
                bool threeBones = (t.Kind & 0x20) != 0; // foot with toe, or arm with a twist bone
                bool arm = (t.Kind & 0x80) != 0;
                int root = t.Bone, joint = root + 1, end = root + 2;
                if (root + (threeBones ? 3 : 2) >= count) continue;
                int target = arm && threeBones ? root + 3 : end; // the bone carrying the position track
                if (!hasPosition[target]) continue;
                SolveChain(t.DataType, root, joint, end, threeBones, arm, angle, position, local, world);
                world = World(local);
            }

            var skin = new Mat[count];
            for (int i = 0; i < count; i++) skin[i] = world[i] * Mat.Identity.At(bindPosition[i] * -1f);
            return skin;
        }

        private void SolveChain(int upAxis, int root, int joint, int end, bool threeBones, bool arm,
            V3[] angle, V3[] position, Mat[] local, Mat[] world)
        {
            V3 hip = world[root].Translation;
            if (arm && threeBones)
            {
                // root - elbow - twist bone - wrist
                int wrist = root + 3;
                Mat wristWorld = Mat.Rotation(angle[wrist]).At(position[wrist]);
                Mat rootWorld, jointWorld;
                TwoBones(upAxis, root, joint, wrist, hip, wristWorld.Translation, world[root], out rootWorld, out jointWorld);
                Mat twist = jointWorld * local[end];
                SetWorld(root, rootWorld, local, world);
                SetWorld(joint, jointWorld, local, world);
                SetWorld(end, twist, local, world);
                local[wrist] = twist.Inverse() * wristWorld;
                return;
            }

            Mat endWorld = Mat.Rotation(angle[end]).At(position[end]);
            if (threeBones) // the position is the toe's: put the heel behind it
                endWorld = endWorld.At(position[end] - endWorld.Direction(position[end + 1]));

            Mat r, j;
            TwoBones(upAxis, root, joint, end, hip, endWorld.Translation, world[root], out r, out j);
            if (threeBones) endWorld = endWorld.At(j.Point(bindPosition[end] - bindPosition[joint]));
            SetWorld(root, r, local, world);
            SetWorld(joint, j, local, world);
            local[end] = j.Inverse() * endWorld;
        }

        private void SetWorld(int bone, Mat value, Mat[] local, Mat[] world)
        {
            world[bone] = value;
            local[bone] = parent[bone] == NoBone ? value : world[parent[bone]].Inverse() * value;
        }

        /// <summary>IKInit + ikCalc: bend root and joint in one plane so that "end" reaches the target.</summary>
        private void TwoBones(int upAxis, int root, int joint, int end, V3 hip, V3 target, Mat rootForward,
            out Mat rootWorld, out Mat jointWorld)
        {
            V3[] axes = { new V3(0, 1, 0), new V3(0, -1, 0), new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 0, 1), new V3(0, 0, -1) };
            V3 up = axes[upAxis];

            float upper = (bindPosition[joint] - bindPosition[root]).Length;
            float lower = (bindPosition[end] - bindPosition[joint]).Length;

            // bind frame (SetOrientationZY): Z = root -> end
            V3 bindDir = (bindPosition[end] - bindPosition[root]).Normalized();
            V3 bindX = V3.Cross(up, bindDir).Normalized();
            V3 bindY = V3.Cross(bindDir, bindX).Normalized();
            Mat bind = Mat.FromColumns(bindX, bindY, bindDir);

            // pose frame (SetOrientationZX): Z = hip -> target, X from the animated root
            V3 dir = (target - hip).Normalized();
            V3 hint = rootForward.Direction(bindX).Normalized();
            V3 y = V3.Cross(dir, hint).Normalized();
            V3 x = V3.Cross(y, dir).Normalized();
            Mat frame = Mat.FromColumns(x, y, dir) * bind.Transposed();

            float distance = (target - hip).Length, bendRoot = 0f, bendJoint = 0f;
            if (upper + lower > distance && distance > 1e-4f && upper > 1e-4f && lower > 1e-4f)
            {
                bendRoot = Acos((distance * distance + upper * upper - lower * lower) / (2f * distance * upper));
                bendJoint = Acos((distance * distance + lower * lower - upper * upper) / (2f * distance * lower));
            }

            // the angles are for bones lying on the root -> end line: straighten a bent bind pose first
            Mat straightRoot = Between(bindPosition[joint] - bindPosition[root], bindDir);
            Mat straightJoint = Between(bindPosition[end] - bindPosition[joint], bindDir);

            rootWorld = (frame * Mat.RotationAxis(bindX, -bendRoot) * straightRoot).At(hip);
            jointWorld = (frame * Mat.RotationAxis(bindX, bendJoint) * straightJoint).At(rootWorld.Point(offset[joint]));
        }

        private static Mat Between(V3 from, V3 to)
        {
            V3 a = from.Normalized(), b = to.Normalized();
            V3 axis = V3.Cross(a, b);
            float dot = a.X * b.X + a.Y * b.Y + a.Z * b.Z;
            return axis.Length < 1e-5f ? Mat.Identity : Mat.RotationAxis(axis, Acos(dot));
        }

        private static float Acos(float v) { return (float)Math.Acos(v < -1f ? -1f : v > 1f ? 1f : v); }

        private Mat[] World(Mat[] local)
        {
            var world = new Mat[count];
            var done = new bool[count];
            for (int i = 0; i < count; i++) World(i, local, world, done, 0);
            return world;
        }

        private void World(int bone, Mat[] local, Mat[] world, bool[] done, int depth)
        {
            if (done[bone]) return;
            int p = parent[bone];
            if (p == NoBone || depth > count) world[bone] = local[bone];
            else
            {
                World(p, local, world, done, depth + 1);
                world[bone] = world[p] * local[bone];
            }
            done[bone] = true;
        }
    }
}
