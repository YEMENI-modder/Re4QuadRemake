using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using OpenTK.Graphics.OpenGL;
using SHARED_UHD_BIN.EXTRACT;

namespace Re4QuadExtremeEditor.src.Class.Anim
{
    /// <summary>
    /// Plays the .fcv motions of an enemy archive on its BIN parts (CPU skinning).
    /// All enemies sharing a model file share the pose.
    /// </summary>
    public sealed class EmAnimator
    {
        private sealed class Skin
        {
            public Model3D Model;
            public float[][] Bind;      // copy of each mesh's bind vertices (pos3+uv2)
            public WeightMap[] Maps;
            public ushort[] Index;      // weight map of each BIN vertex
            public int Bone = -1;       // >= 0: rigid part (weapon) held by this bone
            public Mat Local;           // its place relative to the bone
            public OpenTK.Vector3? Upper, Lower; // of the vertices as they are now, null = never moved
        }

        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private readonly Dictionary<int, KeyValuePair<int, V3>> bones = new Dictionary<int, KeyValuePair<int, V3>>();
        private readonly List<Skin> skins = new List<Skin>();
        private EmArchive archive;                    // where the .fcv files are
        private List<int> files = new List<int>();    // their entry numbers
        private readonly Dictionary<int, FcvFile> motions = new Dictionary<int, FcvFile>();
        private EnemyPose pose;
        private int idle; // position of the standing motion in "files"

        // entry number of the standing .fcv per archive (RE4 Ultimate FCV list); ganados use 1
        private static readonly Dictionary<string, int> IdleEntry = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "em18", 16 }, { "em2c", 39 }, { "em35", 6 }, { "em36", 34 }, { "em39", 54 }, { "em3f", 10 }
        };
        private int shownMotion = -1, shownFrame = -1;
        private double start;

        private Mat[] matrices; // of the pose shown, null = bind pose

        /// <summary>Place of a bone in the shown pose, BIN units.</summary>
        public Mat BoneMatrix(int bone)
        {
            if (pose == null) pose = new EnemyPose(bones);
            if (bone < 0 || bone >= pose.Count) return Mat.Identity;
            Mat place = Mat.Identity.At(pose.BindPosition(bone));
            return matrices == null ? place : matrices[bone] * place;
        }

        /// <summary>Goes up when the shown pose changes.</summary>
        public int PoseVersion { get; private set; }

        /// <summary>Size of a part in the shown pose.</summary>
        public void GetBounds(Model3D part, out OpenTK.Vector3 upper, out OpenTK.Vector3 lower)
        {
            Skin s = skins.Find(x => x.Model == part);
            upper = s != null && s.Upper.HasValue ? s.Upper.Value : part.UpperBoundary;
            lower = s != null && s.Lower.HasValue ? s.Lower.Value : part.LowerBoundary;
        }

        /// <summary>The motions of the archive; only the ones that are played are read.</summary>
        public void AddMotions(EmArchive source, int standEntry)
        {
            if (files.Count > 0 || source == null) return;
            files = source.Find("FCV");
            if (em34Type >= 0) files = Em34Motions.Of(files, em34Type);
            if (files.Count == 0) return;
            archive = source;

            string name = source.Name;
            int number;
            // "No Sound" copies (em65) stand like the original (em15)
            if (name.Length > 2 && int.TryParse(name.Substring(2), System.Globalization.NumberStyles.HexNumber, null, out number) && number >= 0x50 && number < 0xF0)
                name = "em" + (number % 0x50).ToString("x2");
            int entry;
            if (standEntry != 1) entry = standEntry; // the stand of the weapon held
            else if (!IdleEntry.TryGetValue(name, out entry)) entry = 1;
            idle = Math.Max(0, files.IndexOf(entry));
        }

        private int em34Type = -1;

        /// <summary>em34 has the motions of three bodies in one file. Set before AddMotions.</summary>
        public void SetSubType(int em, int subType) { if (em == 0x34) em34Type = subType; }

        /// <summary>What a motion is, null when it is not known.</summary>
        public Em34Motions.Info MotionName(int motion) { return em34Type < 0 || motion < 0 || motion >= files.Count ? null : Em34Motions.Find(files[motion], em34Type); }

        public int MotionCount { get { return files.Count; } }

        /// <summary>Position of the standing motion: EnemyAnimationNumber counts from it.</summary>
        public int StandingMotion { get { return idle; } }

        public string ArchiveName { get { return archive == null ? "" : archive.Name; } }

        /// <summary>Position of the motion that a number plays.</summary>
        public int MotionOf(int number) { return files.Count == 0 ? 0 : (((idle + number) % files.Count) + files.Count) % files.Count; }

        /// <summary>Entry number in the archive and length in frames, 0 when it cannot be read.</summary>
        public void GetMotionInfo(int motion, out int entry, out int frames)
        {
            entry = files[motion];
            FcvFile fcv = Load(motion);
            frames = fcv == null ? 0 : fcv.FrameCount;
        }

        /// <summary>A part of the body, moved by the weights of its vertices.</summary>
        public void AddPart(UhdBIN bin, Model3D model)
        {
            if (bin.Bones == null || bin.WeightMaps == null || bin.WeightIndex == null || bin.WeightIndex.Length == 0) return;

            foreach (Bone b in bin.Bones)
            {
                int id = b.boneLine[0];
                int parent = b.boneLine[1] == 0xFF ? -1 : b.boneLine[1];
                if (!bones.ContainsKey(id))
                    bones[id] = new KeyValuePair<int, V3>(parent, new V3(b.PositionX, b.PositionY, b.PositionZ));
            }
            skins.Add(new Skin
            {
                Model = model,
                Bind = model.meshes.Select(m => (float[])m.vertices.Clone()).ToArray(),
                Maps = bin.WeightMaps,
                Index = bin.WeightIndex
            });
            pose = null;
        }

        /// <summary>A weapon: moves as one piece with "bone". Call after all body parts.</summary>
        public void AddRigid(Model3D model, int bone, Mat local)
        {
            if (pose == null) pose = new EnemyPose(bones);
            if (bone >= pose.Count) return;
            var skin = new Skin
            {
                Model = model,
                Bind = model.meshes.Select(m => (float[])m.vertices.Clone()).ToArray(),
                Bone = bone,
                Local = local
            };
            skins.Add(skin);
            Apply(skin, null);
        }

        /// <summary>Brings the parts to the current frame, or back to the bind pose when not playing.</summary>
        public void Update(bool play, int number)
        {
            if (!play || files.Count == 0 || skins.Count == 0)
            {
                if (shownMotion < 0) return;
                shownMotion = -1;
                matrices = null;
                foreach (Skin s in skins) Apply(s, null);
                PoseVersion++;
                return;
            }

            int motion = MotionOf(number); // 0 = standing
            FcvFile fcv = Load(motion);
            if (fcv == null) return;

            if (motion != shownMotion)
            {
                start = Clock.Elapsed.TotalSeconds;
                shownFrame = -1;
                EmModels.Log("playing " + archive.Name + "_" + files[motion].ToString("D3") + ".FCV");
            }
            int frame = (int)((Clock.Elapsed.TotalSeconds - start) * 30.0) % Math.Max(1, fcv.FrameCount);
            if (motion == shownMotion && frame == shownFrame) return;
            shownMotion = motion;
            shownFrame = frame;

            if (pose == null) pose = new EnemyPose(bones);
            matrices = pose.Solve(fcv, frame);
            foreach (Skin s in skins) Apply(s, matrices);
            PoseVersion++;
        }

        private FcvFile Load(int motion)
        {
            FcvFile fcv;
            if (motions.TryGetValue(motion, out fcv)) return fcv;
            try { fcv = FcvFile.Parse(archive.Read(files[motion], "FCV")); }
            catch (Exception) { fcv = null; } // unreadable motion: the previous pose stays
            finally { archive.Close(); }
            motions[motion] = fcv;
            return fcv;
        }

        private void Apply(Skin s, Mat[] matrices)
        {
            var rigid = new Mat();
            if (s.Bone >= 0)
            {
                rigid = Mat.Identity.At(pose.BindPosition(s.Bone)) * s.Local;
                if (matrices != null) rigid = matrices[s.Bone] * rigid;
            }
            var upper = new OpenTK.Vector3(float.MinValue);
            var lower = new OpenTK.Vector3(float.MaxValue);
            for (int m = 0; m < s.Model.meshes.Count; m++)
            {
                Model3D.MeshData mesh = s.Model.meshes[m];
                float[] bind = s.Bind[m];
                for (int i = 0, v = mesh.firstVertex; i * 5 < bind.Length; i++, v++)
                {
                    int o = i * 5;
                    var p = new V3(bind[o], bind[o + 1], bind[o + 2]);
                    if (s.Bone >= 0) p = rigid.Point(p * 100f) * 0.01f;
                    else if (matrices != null) p = Deform(s, matrices, v, p * 100f) * 0.01f;
                    mesh.vertices[o] = p.X;
                    mesh.vertices[o + 1] = p.Y;
                    mesh.vertices[o + 2] = p.Z;
                    if (p.X > upper.X) upper.X = p.X;
                    if (p.Y > upper.Y) upper.Y = p.Y;
                    if (p.Z > upper.Z) upper.Z = p.Z;
                    if (p.X < lower.X) lower.X = p.X;
                    if (p.Y < lower.Y) lower.Y = p.Y;
                    if (p.Z < lower.Z) lower.Z = p.Z;
                }
                GL.BindBuffer(BufferTarget.ArrayBuffer, mesh.vertexBufferObject);
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, mesh.vertices.Length * sizeof(float), mesh.vertices);
            }
            if (upper.X >= lower.X) { s.Upper = upper; s.Lower = lower; }
        }

        private static V3 Deform(Skin s, Mat[] matrices, int vertex, V3 p)
        {
            if (vertex >= s.Index.Length || s.Index[vertex] >= s.Maps.Length) return p;
            WeightMap w = s.Maps[s.Index[vertex]];
            var sum = new V3();
            float total = 0f;
            Add(matrices, w.boneId1, w.weight1, p, ref sum, ref total);
            if (w.count > 1) Add(matrices, w.boneId2, w.weight2, p, ref sum, ref total);
            if (w.count > 2) Add(matrices, w.boneId3, w.weight3, p, ref sum, ref total);
            return total > 0f ? sum * (1f / total) : p;
        }

        private static void Add(Mat[] matrices, int bone, float weight, V3 p, ref V3 sum, ref float total)
        {
            if (bone >= matrices.Length || weight <= 0f) return;
            sum += matrices[bone].Point(p) * weight;
            total += weight;
        }
    }
}
