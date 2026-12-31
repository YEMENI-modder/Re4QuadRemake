using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;

namespace Re4QuadExtremeEditor.src
{
    internal static class CrashLog
    {
        private static readonly object Gate = new object();
        private static readonly string RunFile = "Quad-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
            Process.GetCurrentProcess().Id + ".txt";
        private static string logFile;
        public static string DirectoryPath => Path.GetDirectoryName(logFile) ??
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LOG", "Crashes");

        public static void Start()
        {
            Write("Started " + Path.GetFileName(Assembly.GetExecutingAssembly().Location) + " " +
                Assembly.GetExecutingAssembly().GetName().Version + " (" + (Environment.Is64BitProcess ? "64-bit" : "32-bit") + ")");
        }

        public static void Write(string message, Exception error = null)
        {
            var entry = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + Thread.CurrentThread.ManagedThreadId + "] " +
                message + Environment.NewLine + (error == null ? "" : error + Environment.NewLine);
            lock (Gate)
            {
                if (logFile != null && Append(logFile, entry)) return;
                string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LOG", "Crashes", RunFile);
                if (Append(file, entry)) { logFile = file; return; }
                file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Re4QuadRemake", "Crashes", RunFile);
                if (Append(file, entry)) logFile = file;
            }
        }

        private static bool Append(string file, string text)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.AppendAllText(file, text);
                return true;
            }
            catch { return false; }
        }
    }
}
