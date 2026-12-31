using System;
using System.Collections.Generic;
using System.Diagnostics;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Play Camera Animation: runs a Type 6 camera through its keyframes in the camera view, with the curve of the game
    /// (CameraControl::HermiteExport and HermiteInterpolation, 30 frames per second).
    /// </summary>
    public static class CamPlayer
    {
        private const double FramesPerSecond = 30.0;
        private const double HoldFrames = 30.0; // pause at the end before it starts again

        private static readonly Stopwatch clock = new Stopwatch();
        private static CamCameraRecord camera;

        public static bool Playing { get { return camera != null; } }

        public static bool CanPlay(CamCameraRecord c)
        {
            return c != null && c.CamType == 6 && c.Positions.Count > 1 && c.Targets.Count >= c.Positions.Count && c.TimeFrames.Count >= c.Positions.Count;
        }

        public static bool Start(CamCameraRecord c)
        {
            if (!CanPlay(c)) return false;
            camera = c;
            clock.Restart();
            return true;
        }

        public static void Stop()
        {
            camera = null;
            clock.Reset();
        }

        /// <summary>The camera of this moment in editor units. False when nothing plays (also when its file is gone or it was changed too much).</summary>
        public static bool TryGetView(out Vector3 eye, out Vector3 target, out float fov, out float roll)
        {
            eye = target = Vector3.Zero; fov = 50f; roll = 0f;
            if (camera == null) return false;
            if (!CanPlay(camera) || DataBase.FileCAM == null || !DataBase.FileCAM.Cameras.ContainsValue(camera)) { Stop(); return false; }
            double end = camera.TimeFrames[camera.Positions.Count - 1];
            double frame = Math.Min(end, clock.Elapsed.TotalSeconds * FramesPerSecond % (end + HoldFrames));
            Evaluate(camera, frame, out eye, out target, out fov, out roll);
            eye /= 100f;
            target /= 100f;
            return true;
        }

        /// <summary>Position, target (game units), FOV (degrees) and roll (radians) at a frame.</summary>
        public static void Evaluate(CamCameraRecord c, double frame, out Vector3 eye, out Vector3 target, out float fov, out float roll)
        {
            eye = Along(c, frame, c.Positions);
            target = Along(c, frame, c.Targets);
            fov = Curve(c, frame, i => i < c.Fov.Count ? c.Fov[i] : 50f);
            roll = Curve(c, frame, i => i < c.Zoom.Count ? c.Zoom[i] : 0f);
        }

        private static Vector3 Along(CamCameraRecord c, double frame, List<CamVector> list)
        {
            return new Vector3(Curve(c, frame, i => list[i].X), Curve(c, frame, i => list[i].Y), Curve(c, frame, i => list[i].Z));
        }

        private static float Curve(CamCameraRecord c, double frame, Func<int, float> value)
        {
            int last = c.Positions.Count - 1;
            if (frame <= c.TimeFrames[0]) return value(0);
            if (frame >= c.TimeFrames[last]) return value(last);
            int k = 0;
            while (k < last - 1 && frame >= c.TimeFrames[k + 1]) k++;
            double length = c.TimeFrames[k + 1] - c.TimeFrames[k];
            if (length <= 0) return value(k + 1);

            double t = (frame - c.TimeFrames[k]) / length, t2 = t * t, t3 = t2 * t, step = 3 * t2 - 2 * t3;
            return (float)((1 - step) * value(k) + step * value(k + 1) + (t3 - 2 * t2 + t) * Tangent(c, k, value) + (t3 - t2) * Tangent(c, k + 1, value));
        }

        /// <summary>The slope at a keyframe times the frames BEFORE it, as the game stores it for both sides: every animation starts from a standstill.</summary>
        private static double Tangent(CamCameraRecord c, int k, Func<int, float> value)
        {
            if (k == 0) return 0;
            double before = c.TimeFrames[k] - c.TimeFrames[k - 1], slope = before > 0 ? (value(k) - value(k - 1)) / before : 0;
            if (k < c.Positions.Count - 1)
            {
                double after = c.TimeFrames[k + 1] - c.TimeFrames[k];
                if (after > 0) slope = (slope * after + (value(k + 1) - value(k)) / after * before) / (after + before);
            }
            return slope * before;
        }
    }
}
