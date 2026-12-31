using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Map;

namespace Re4QuadExtremeEditor.src.Class.Anim
{
    /// <summary>The motion inside an SMD file (MotionID of a line, a .fcv) on the model of that line. The game repeats it without an end.</summary>
    public sealed class SmdAnimator
    {
        private readonly EnemyPose pose;
        private readonly FcvFile motion;
        private readonly byte[] weights; // 8 bytes each: three bones, how many of them count, three weights

        public int BoneCount { get { return pose.Count; } }

        /// <exception cref="InvalidDataException">These bytes are not a motion.</exception>
        public SmdAnimator(SmdMesh mesh, byte[] fcv)
        {
            motion = FcvFile.Parse(fcv);
            byte[] list = mesh.BoneBytes;
            var bones = new Dictionary<int, KeyValuePair<int, V3>>();
            for (int at = 0; at + 16 <= list.Length; at += 16)
            {
                bones[list[at]] = new KeyValuePair<int, V3>(list[at + 1] == 0xFF ? -1 : list[at + 1],
                    new V3(BitConverter.ToSingle(list, at + 4), BitConverter.ToSingle(list, at + 8), BitConverter.ToSingle(list, at + 12)));
            }
            pose = new EnemyPose(bones);
            weights = mesh.WeightBytes;
        }

        /// <summary>Bone matrices of this moment, and what the motion adds to the position (in the direction of the object) and angles.</summary>
        public Mat[] At(double frame, out Vector3 move, out Vector3 turn)
        {
            float f = (float)(frame % Math.Max(1, motion.FrameCount));
            move = turn = Vector3.Zero;
            foreach (FcvFile.Track t in motion.Tracks)
            {
                if (t.DataType == 6 || t.DataType == 7 || t.Kind != 0x01 && t.Kind != 0x40) continue;
                var way = new Vector3(t.X.Sample(f) - t.X.Sample(0), t.Y.Sample(f) - t.Y.Sample(0), t.Z.Sample(f) - t.Z.Sample(0));
                if (t.Kind == 0x01) move += way; else turn += way;
            }
            return pose.Solve(motion, f);
        }

        public static Matrix4 ToMatrix4(Mat m)
        {
            return new Matrix4(m.M00, m.M10, m.M20, 0, m.M01, m.M11, m.M21, 0, m.M02, m.M12, m.M22, 0, m.M03, m.M13, m.M23, 1);
        }

        /// <summary>Several bones: moves the vertices of a model that was built from "mesh" (one mesh per material, in the same order).</summary>
        public void Skin(SmdMesh mesh, Model3D model, Mat[] bones)
        {
            int n = 0;
            foreach (SmdPart part in mesh.Parts.Where(p => p.TriangleCount > 0))
            {
                Model3D.MeshData shown = model.meshes[n++];
                for (int i = 0; i < part.TriangleCount * 3; i++)
                {
                    SmdVertex v = part.Vertices[i];
                    var p = new V3(v.Position.X, v.Position.Y, v.Position.Z);
                    var sum = new V3();
                    float total = 0f;
                    int w = v.Weight * 8;
                    for (int k = 0; w + 8 <= weights.Length && k < Math.Min(3, (int)weights[w + 3]); k++)
                    {
                        int bone = weights[w + k];
                        float weight = weights[w + 4 + k];
                        if (bone >= bones.Length || weight <= 0f) continue;
                        sum += bones[bone].Point(p) * weight;
                        total += weight;
                    }
                    if (total > 0f) p = sum * (1f / total);
                    shown.vertices[i * 5] = p.X / 100f; shown.vertices[i * 5 + 1] = p.Y / 100f; shown.vertices[i * 5 + 2] = p.Z / 100f;
                }
                GL.BindBuffer(BufferTarget.ArrayBuffer, shown.vertexBufferObject);
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, shown.vertices.Length * sizeof(float), shown.vertices);
            }
        }
    }
}
