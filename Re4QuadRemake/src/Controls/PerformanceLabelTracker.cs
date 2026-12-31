using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>
    /// Drives a ToolStripLabel with live FPS/CPU% text, replacing the old floating
    /// PerformanceMonitorForm overlay (which Wine/Winlator kept hiding behind modals). Sits
    /// directly in the menu strip's empty space to the right of "Select Room" instead.
    ///
    /// FPS is fed frame-by-frame from MainForm's GlControl_Paint via RegisterFrame(); CPU% is
    /// sampled on a 1s timer.
    ///
    /// FREEZE FIX: CPU% used to come from System.Diagnostics.PerformanceCounter
    /// ("Processor" / "% Processor Time" / "_Total"). Constructing that counter (and calling
    /// NextValue) runs on the UI thread and goes through the Windows performance-counter
    /// registry/provider, which can block for a very long time (or forever) on machines with a
    /// corrupted/slow perf-counter registry or a missing perf service - the whole program then
    /// looked frozen right at startup, since MainForm calls Start() while loading the GL
    /// control. It now uses kernel32 GetSystemTimes, a plain non-blocking syscall that needs no
    /// registry, WMI or perf provider, so it can never stall the UI thread.
    /// </summary>
    public class PerformanceLabelTracker
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint Low;
            public uint High;

            public ulong ToUInt64()
            {
                return ((ulong)High << 32) | Low;
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        private readonly ToolStripLabel label;
        private readonly System.Windows.Forms.Timer sampleTimer;

        private int frameCount = 0;
        private readonly Stopwatch fpsStopwatch = Stopwatch.StartNew();
        private int lastFps = 0;
        private string lastCpuText = "--%";

        // CPU sampling state (GetSystemTimes deltas between two samples)
        private bool cpuAvailable = true;
        private bool hasPreviousCpuSample = false;
        private ulong prevIdle;
        private ulong prevKernel;
        private ulong prevUser;

        public PerformanceLabelTracker(ToolStripLabel label)
        {
            this.label = label;

            // Fixed width: with AutoSize the label's width changes with the digits ("FPS: 9"
            // vs "FPS: 144"), forcing the menu strip to re-layout (and possibly re-overflow its
            // items) every time the text changes - which is triggered from inside the GL paint.
            this.label.AutoSize = false;
            this.label.Width = 190;
            this.label.TextAlign = System.Drawing.ContentAlignment.MiddleRight;

            sampleTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            sampleTimer.Tick += SampleTimer_Tick;
        }

        public void Start()
        {
            label.Visible = true;
            frameCount = 0;
            fpsStopwatch.Restart();
            hasPreviousCpuSample = false;
            SampleCpu(); // primes the first sample; the 1s timer produces the first real value
            sampleTimer.Start();
            UpdateLabelText();
        }

        public void Stop()
        {
            sampleTimer.Stop();
            label.Visible = false;
        }

        /// <summary>Call once per rendered frame (from GlControl_Paint).</summary>
        public void RegisterFrame()
        {
            if (!label.Visible) return;

            frameCount++;

            if (fpsStopwatch.ElapsedMilliseconds >= 1000)
            {
                double elapsedSeconds = fpsStopwatch.ElapsedMilliseconds / 1000.0;
                lastFps = (int)Math.Round(frameCount / elapsedSeconds);

                frameCount = 0;
                fpsStopwatch.Restart();

                UpdateLabelText();
            }
        }

        private void SampleTimer_Tick(object sender, EventArgs e)
        {
            SampleCpu();
            UpdateLabelText();
        }

        /// <summary>
        /// System-wide CPU% from two GetSystemTimes samples: (kernel + user - idle) / (kernel + user).
        /// Kernel time already includes idle time, per the Win32 documentation.
        /// </summary>
        private void SampleCpu()
        {
            if (!cpuAvailable)
            {
                lastCpuText = T(Re4QuadExtremeEditor.src.Class.Enums.eLang.PerformanceMonitorNotAvailable, "N/A");
                return;
            }

            try
            {
                FILETIME idleFt, kernelFt, userFt;
                if (!GetSystemTimes(out idleFt, out kernelFt, out userFt))
                {
                    cpuAvailable = false;
                    lastCpuText = T(Re4QuadExtremeEditor.src.Class.Enums.eLang.PerformanceMonitorNotAvailable, "N/A");
                    return;
                }

                ulong idle = idleFt.ToUInt64();
                ulong kernel = kernelFt.ToUInt64();
                ulong user = userFt.ToUInt64();

                if (hasPreviousCpuSample)
                {
                    ulong idleDelta = idle - prevIdle;
                    ulong totalDelta = (kernel - prevKernel) + (user - prevUser);

                    if (totalDelta > 0)
                    {
                        double cpu = (double)(totalDelta - Math.Min(idleDelta, totalDelta)) * 100.0 / totalDelta;
                        lastCpuText = Math.Round(cpu, 0) + "%";
                    }
                }

                prevIdle = idle;
                prevKernel = kernel;
                prevUser = user;
                hasPreviousCpuSample = true;
            }
            catch (Exception)
            {
                // kernel32 export missing or the call failed in some exotic environment -> N/A,
                // and never try again (so a broken environment can't spam exceptions each second)
                cpuAvailable = false;
                lastCpuText = T(Re4QuadExtremeEditor.src.Class.Enums.eLang.PerformanceMonitorNotAvailable, "N/A");
            }
        }

        private void UpdateLabelText()
        {
            string text = T(Re4QuadExtremeEditor.src.Class.Enums.eLang.PerformanceMonitorFpsLabel, "FPS: ") + lastFps + " | " + T(Re4QuadExtremeEditor.src.Class.Enums.eLang.PerformanceMonitorCpuLabel, "CPU: ") + lastCpuText;

            // Only touch the label when the text really changed, so the menu strip isn't
            // invalidated for nothing (also stays correct after a live language switch, which
            // resets label.Text from MainForm).
            if (label.Text == text) return;
            label.Text = text;
        }

        public void Dispose()
        {
            sampleTimer.Stop();
            sampleTimer.Dispose();
        }
        // Uses the loaded translation; falls back to the built-in English text when none is loaded.
        private static string T(Re4QuadExtremeEditor.src.Class.Enums.eLang id, string fallback)
        {
            return Re4QuadExtremeEditor.src.Lang.LoadedTranslation ? Re4QuadExtremeEditor.src.Lang.GetText(id) : fallback;
        }
    }
}
