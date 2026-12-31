using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using A = Re4QuadExtremeEditor.src.Class.Files.File_ANM_Group;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// View > Special Options > Play SMD Animation: shows what the selected ANM record, or the one the selected Type 0F event starts,
    /// does to its model in the room. It is a preview of the documented rules, the patch itself runs in the game.
    /// </summary>
    public static class AnmPlayer
    {
        private const double TicksPerSecond = 30.0;
        private const double HoldTicks = 30.0; // pause before a motion without a loop starts again

        public struct Pose
        {
            /// <summary>Added to the position (game units) and to the angles (radians) of the model.</summary>
            public Vector3 Move, Rotate;

            public static Pose operator +(Pose a, Pose b) { return new Pose { Move = a.Move + b.Move, Rotate = a.Rotate + b.Rotate }; }
            public static Pose operator *(Pose a, float k) { return new Pose { Move = a.Move * k, Rotate = a.Rotate * k }; }
        }

        /// <summary>The motion of this frame. Only valid when Update returned true.</summary>
        public static int ModelId { get; private set; } = -1;
        public static Pose Current { get; private set; }
        /// <summary>FIRST_CHILD: only the first bone of the BIN and what hangs on it moves, inside the model (cModel::childParts in the game).</summary>
        public static bool OnFirstChild { get; private set; }
        /// <summary>ClosedPoseOverride: the pose the model starts from instead of its own.</summary>
        public static bool HasStart { get; private set; }
        public static Vector3 StartPosition { get; private set; }
        public static Vector3 StartAngles { get; private set; }

        private static readonly Stopwatch clock = new Stopwatch();
        private static byte[] playing;
        private static A previewFile;
        private static double position, rate, rampFrom, rampTo, rampLength, rampTime;
        private static uint rampCurve;
        private static bool manual, backwards;
        private static float rampStrength;
        internal static double Position => position;
        internal static bool IsManual => manual;
        internal static bool Moving => manual && (rate > 0 || rampTime < rampLength);
        internal static byte[] CurrentRecord { get; private set; }
        /// <summary>This record was started and its model is not back in its place yet, also after the motion ended.</summary>
        internal static bool IsShown(byte[] record) => manual && record != null && ReferenceEquals(playing, record);

        internal static bool Start(byte[] record, bool reverse, bool resume)
        {
            A file = DataBase.FileANM;
            if (file == null || record == null || file.Sequence(record) == null) return false;
            if (!manual || previewFile != file || !ReferenceEquals(playing, record) || backwards != reverse || !resume)
            {
                position = 0;
                playing = record;
                previewFile = file;
                backwards = reverse;
                rate = 0;
            }
            manual = true;
            SetRate(1, resume && position > 0 ? A.ResumeTicks : A.StartTicks,
                resume && position > 0 ? A.ResumeCurve : A.StartCurve);
            clock.Restart();
            return true;
        }

        internal static void Pause() => Pause(playing);

        internal static void Pause(byte[] record)
        {
            if (ReferenceEquals(record, playing) && Moving) SetRate(0, A.PauseTicks, A.PauseCurve);
        }

        internal static void Scrub(byte[] record, bool reverse, double tick)
        {
            if (record == null) return;
            playing = record;
            previewFile = DataBase.FileANM;
            backwards = reverse;
            manual = true;
            position = Math.Max(0, tick);
            rate = rampLength = rampTime = 0;
            clock.Restart();
        }

        private static void SetRate(double target, int lengthOffset, int curveOffset)
        {
            rampLength = Math.Max(0, A.F(playing, lengthOffset));
            rampCurve = A.U32(playing, curveOffset);
            rampStrength = A.F(playing, A.RampStrength);
            rampFrom = rate;
            rampTo = target;
            rampTime = 0;
            if (!(rampLength > 0)) rate = target;
        }

        internal static double EndTick(A file, byte[] record, bool reverse)
        {
            var sequence = file?.Sequence(record);
            if (sequence == null) return 0;
            double total = Length(sequence, 0, sequence.Count);
            uint loop = A.U32(record, A.LoopMode);
            if (reverse || loop == 0) return total;
            int first = Math.Max(0, sequence.FindIndex(group => A.U16(group[0], A.ID) == A.U32(record, A.LoopStart)));
            double intro = Length(sequence, 0, first);
            double span = (total - intro) * (loop == 3 ? 2 : 1);
            uint count = A.U32(record, A.LoopCount);
            return count == 0 ? double.PositiveInfinity : intro + count * span + (count - 1) * A.F(record, A.LoopDelay);
        }

        /// <summary>Works out the pose of this moment. False when there is nothing to play.</summary>
        public static bool Update()
        {
            ModelId = -1;
            CurrentRecord = null;
            byte[] record;
            bool reverse;
            A file = DataBase.FileANM;
            if (manual && previewFile == file)
            {
                record = playing;
                reverse = backwards;
                if (record == null || file == null || !file.Lines.Values.Contains(record))
                {
                    Restart();
                    return false;
                }
                double elapsed = clock.Elapsed.TotalSeconds * TicksPerSecond;
                clock.Restart();
                if (rampTime < rampLength)
                {
                    double step = Math.Min(elapsed, rampLength - rampTime);
                    double old = IntegrateCurve(rampTime, rampLength, rampCurve, rampStrength);
                    rampTime += step;
                    double integral = IntegrateCurve(rampTime, rampLength, rampCurve, rampStrength) - old;
                    position += rampFrom * step + (rampTo - rampFrom) * integral;
                    rate = rampFrom + (rampTo - rampFrom) * Curve(rampCurve, rampTime / rampLength, rampStrength, false);
                    elapsed -= step;
                }
                position += rate * elapsed;
                double end = EndTick(file, record, reverse);
                if (position >= end)
                {
                    position = end;
                    rate = rampLength = rampTime = 0;
                }
            }
            else
            {
                if (manual) Restart();
                reverse = false;
                record = Globals.PlayAnm ? SelectedRecord(out reverse) : null;
                if (record != playing) { playing = record; clock.Restart(); }
                position = clock.Elapsed.TotalSeconds * TicksPerSecond;
            }
            if (record == null || !TryGetPose(file, record, position, reverse, out var pose, manual)) return false;
            CurrentRecord = record;
            Current = pose;
            ModelId = record[A.Model];
            OnFirstChild = record[A.Target] == 1;
            HasStart = (A.U32(record, A.Flags) & A.FlagClosedPose) != 0; // for the first child: its place inside the model
            StartPosition = Vec(record, A.Closed);
            StartAngles = Vec(record, A.ClosedRotate);
            return true;
        }

        public static void Restart()
        {
            manual = false;
            playing = CurrentRecord = null;
            previewFile = null;
            position = rate = rampLength = rampTime = 0;
        }

        private static byte[] SelectedRecord(out bool reverse)
        {
            reverse = false;
            return DataBase.LastSelectNode is Object3D node ? RecordFor(node, out reverse, out _) : null;
        }

        internal static byte[] RecordFor(Object3D node, out bool reverse, out ushort command)
        {
            reverse = false;
            command = 0;
            if (node == null || DataBase.FileANM == null) return null;
            if (node.Group == GroupType.ANM)
                return DataBase.FileANM.Lines.TryGetValue(node.ObjLineRef, out var record) ? record : null;
            if (node.Group != GroupType.AEV) return null;
            byte[] line = AnimationEvent(node.ObjLineRef);
            if (line == null) return null;
            command = A.U16(line, 0x76);
            uint target = A.U32(line, 0x78);
            if (command != 0 && target <= byte.MaxValue)
            {
                line = DataBase.FileAEV.Lines.Keys.Select(AnimationEvent).FirstOrDefault(candidate => candidate != null && candidate[0x36] == target);
                if (line == null) return null;
            }
            reverse = A.U16(line, 0x6E) == 3;
            return DataBase.FileANM.Find(A.U16(line, 0x6A));
        }

        private static byte[] AnimationEvent(ushort id)
        {
            byte[] line;
            if (DataBase.FileAEV == null || DataBase.FileAEV.GetRe4Version != Re4Version.UHD || !DataBase.FileAEV.Lines.TryGetValue(id, out line)) return null;
            return line.Length == 156 && line[0x35] == 0x0F && System.Text.Encoding.ASCII.GetString(line, 0x8C, 4) == "ANM6" ? line : null;
        }

        internal static bool TryAttachment(Object3D node, out Matrix4 rotation, out Vector3 offset)
        {
            rotation = Matrix4.Identity;
            offset = Vector3.Zero;
            byte[] record = CurrentRecord;
            if (record == null || Globals.UseOldGL || DataBase.SelectedRoom == null) return false;
            bool item = node.Group == GroupType.ITA;
            if (!item && node.Group != GroupType.AEV) return false;
            var group = node.Parent as SpecialNodeGroup;
            if (group?.PropertyMethods == null) return false;
            int index = group.PropertyMethods.ReturnSpecialIndex(node.ObjLineRef);
            int start = item ? A.ItaList : A.AevList;
            int count = Math.Min(A.U16(record, item ? A.ItaCount : A.AevCount), item ? A.MaxItaAttachments : A.MaxAevAttachments);
            for (int i = 0; i < count; i++)
            {
                if (A.U16(record, start + i * 4) != index) continue;
                ushort mode = A.U16(record, start + i * 4 + 2);
                if (!DataBase.SelectedRoom.TryGetAnmAttachmentPose(out Matrix4 delta, out Vector3 pivot, out Vector3 translation))
                    return false;
                if ((mode & 0xFF) == 1)
                {
                    offset = translation;
                    return true;
                }
                if ((mode & 0xFF) != 2) return false;
                if (!item && mode >> 8 == 1)
                    pivot = node.GetObjPosition_ToCamera();
                rotation = delta;
                offset = pivot - Vector3.TransformVector(pivot, delta) + translation;
                return true;
            }
            return false;
        }

        private static Vector3 Vec(byte[] r, int off) { return new Vector3(A.F(r, off), A.F(r, off + 4), A.F(r, off + 8)); }

        // ---------------------------------------------------------------- timeline

        /// <summary>Pose after some ticks. False when the record cannot be played (broken links, no duration).</summary>
        public static bool TryGetPose(A file, byte[] first, double ticks, bool backwards, out Pose pose, bool pathTime = false)
        {
            pose = new Pose();
            List<List<byte[]>> groups = file?.Sequence(first);
            if (groups == null || groups.Any(g => g.Any(t => !(A.F(t, A.Duration) >= 1f)))) return false;

            uint loop = A.U32(first, A.LoopMode);
            int loopStart = Math.Max(0, groups.FindIndex(g => A.U16(g[0], A.ID) == A.U32(first, A.LoopStart)));
            double startup = Length(groups, 0, loopStart), tail = Length(groups, loopStart, groups.Count), delay = Math.Max(0f, A.F(first, A.LoopDelay));

            if (backwards)
            {
                if (!pathTime) ticks %= startup + tail + HoldTicks;
                pose = At(groups, 0, Math.Max(0, startup + tail - ticks), 0);
                return true;
            }

            double ramp = A.F(first, A.StartTicks);
            if (!pathTime && ramp > 0) ticks = IntegrateCurve(ticks, ramp, A.U32(first, A.StartCurve), A.F(first, A.RampStrength));

            if (loop == 0)
            {
                pose = At(groups, 0, Math.Min(startup + tail, pathTime ? ticks : ticks % (startup + tail + HoldTicks)), 0);
                return true;
            }
            if (ticks < startup)
            {
                pose = At(groups, 0, ticks, 0);
                return true;
            }

            Pose start = loopStart == 0 ? new Pose() : At(groups, 0, startup, 0);
            double cycleLength = loop == 3 ? 2 * tail : tail;
            uint count = A.U32(first, A.LoopCount);
            double played = ticks - startup;
            if (count > 0 && !pathTime) played %= count * (cycleLength + delay) + HoldTicks; // the preview starts again, the game stops
            double cycle = Math.Floor(played / (cycleLength + delay));
            if (count > 0 && cycle >= count) cycle = count - 1;
            double inside = Math.Min(cycleLength, played - cycle * (cycleLength + delay));

            // a swing alone keeps its rhythm from one cycle to the next
            bool single = groups.Count - loopStart == 1 && groups[loopStart].Count == 1 && A.U32(groups[loopStart][0], A.MotionType) == 1;
            double phaseTicks = single && loop != 3 ? cycle * tail : 0;
            if (loop == 3 && inside > tail) inside = cycleLength - inside;
            pose = start + At(groups, loopStart, inside, phaseTicks);
            if (loop == 2) pose += (single ? new Pose { Move = Vec(groups[loopStart][0], A.Move), Rotate = Vec(groups[loopStart][0], A.Rotate) } : At(groups, loopStart, tail, 0)) * (float)cycle;
            return true;
        }

        private static double Length(List<List<byte[]>> groups, int from, int to)
        {
            double sum = 0;
            for (int i = from; i < to; i++) sum += groups[i].Max(t => A.F(t, A.Duration));
            return sum;
        }

        private static Pose At(List<List<byte[]>> groups, int from, double ticks, double phaseTicks)
        {
            Pose sum = new Pose();
            for (int i = from; i < groups.Count && ticks >= 0; i++)
            {
                foreach (byte[] track in groups[i]) sum += TrackPose(track, ticks, phaseTicks); // a short one holds its end
                ticks -= groups[i].Max(t => A.F(t, A.Duration));
            }
            return sum;
        }

        private static Pose TrackPose(byte[] r, double ticks, double phaseTicks)
        {
            double duration = A.F(r, A.Duration);
            double x = Math.Max(0, Math.Min(1, ticks / duration));
            double p = Curve(A.U32(r, A.SpeedCurve), x, A.F(r, A.CurveStrength), (A.U32(r, A.Flags) & A.FlagSmooth) != 0);
            Pose pose = new Pose { Move = Vec(r, A.Move) * (float)p, Rotate = Vec(r, A.Rotate) * (float)p };
            if (A.U32(r, A.MotionType) != 1) return pose;

            for (int i = 0; i < 3; i++)
            {
                double period = A.F(r, A.SwingPeriod + 4 * i), phase = A.F(r, A.SwingPhase + 4 * i);
                if (!(period >= 1)) continue;
                float wave = (float)(Math.Sin(2 * Math.PI * (phaseTicks + p * duration) / period + phase) - Math.Sin(phase));
                pose.Move[i] += A.F(r, A.SwingMove + 4 * i) * wave;
                pose.Rotate[i] += A.F(r, A.SwingRotate + 4 * i) * wave;
            }
            return pose;
        }

        private static double Curve(uint kind, double x, double k, bool smooth)
        {
            if (kind == 0) return smooth ? x * x * (3 - 2 * x) : x;
            if (k < 0.01) return x;
            Func<double, double> easeIn = v => (Math.Exp(k * v) - 1) / (Math.Exp(k) - 1);
            switch (kind)
            {
                case 1: return easeIn(x);
                case 2: return 1 - easeIn(1 - x);
                default: return x < 0.5 ? easeIn(2 * x) / 2 : 1 - easeIn(2 - 2 * x) / 2;
            }
        }

        /// <summary>Path time after a start ramp: the speed grows from 0 to 1 along the curve, then stays there.</summary>
        private static double IntegrateCurve(double ticks, double ramp, uint curve, double strength)
        {
            const int steps = 32;
            double end = Math.Min(ticks, ramp) / ramp, sum = 0;
            for (int i = 0; i <= steps; i++)
            {
                double weight = i == 0 || i == steps ? 1 : i % 2 == 1 ? 4 : 2; // Simpson
                sum += weight * Curve(curve, end * i / steps, strength, false);
            }
            return sum * end / steps / 3 * ramp + Math.Max(0, ticks - ramp);
        }
    }
}
