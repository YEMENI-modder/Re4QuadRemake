using System.Diagnostics;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Models are loaded the first time they are on the screen. A room can need fifty of them at once, so a frame stops loading
    /// after some milliseconds and the others follow in the next frames: the window never freezes.
    /// Outside of a frame there is no limit.
    /// </summary>
    internal static class ModelLoadBudget
    {
        private const long FrameMs = 12;
        private static readonly Stopwatch spent = new Stopwatch();
        private static bool inFrame;

        public static void BeginFrame() { spent.Reset(); inFrame = true; }
        public static void EndFrame() { spent.Stop(); inFrame = false; }

        /// <summary>False = not in this frame, ask again in the next one. When true, call Done after loading.</summary>
        public static bool TryStart()
        {
            if (inFrame && spent.ElapsedMilliseconds >= FrameMs) return false;
            spent.Start();
            return true;
        }

        public static void Done() { spent.Stop(); }
    }
}
