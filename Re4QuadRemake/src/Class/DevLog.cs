using System;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Diagnostics of the EFF / LIT / EMXX viewers. Nothing is written unless "Write logs" is on in Options > Developer;
    /// the files go to the LOG folder next to the program. Crash logs do not use this: they are always written.
    /// </summary>
    public static class DevLog
    {
        public const string Eff = "EFF.txt";
        public const string Lit = "LIT.txt";
        public const string Em = "EMXX.txt";

        public static bool Enabled { get { return Globals.BackupConfigs != null && Globals.BackupConfigs.DeveloperLogs; } }

        public static string Folder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LOG"); } }

        public static void Append(string file, string line)
        {
            Write(file, path => File.AppendAllText(path, line + Environment.NewLine));
        }

        public static void Replace(string file, string text)
        {
            Write(file, path => File.WriteAllText(path, text));
        }

        private static void Write(string file, Action<string> write)
        {
            if (!Enabled) return;
            try
            {
                Directory.CreateDirectory(Folder);
                write(Path.Combine(Folder, file));
            }
            catch (Exception) { } // the log is only a diagnostic
        }
    }
}
