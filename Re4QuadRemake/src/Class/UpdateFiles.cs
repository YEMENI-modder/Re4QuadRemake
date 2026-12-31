using System;
using System.IO;
using System.Reflection;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Puts the files of an update in place. Windows does not let anyone write over an .exe or .dll that is in use, but it lets them
    /// be renamed: the old one becomes "name.old", which the next start deletes.
    /// Program.Main calls this before any DLL is loaded, so nothing here may use OpenTK, Newtonsoft.Json or the controls.
    /// </summary>
    internal static class UpdateFiles
    {
        /// <summary>
        /// The folder of the DLLs in the zip and next to the .exe. Version 1.0.1 copies every file of the zip over its own folder and stops
        /// at the first one in use, so its DLLs must not be in the zip under their own place; in this folder it copies them like any file.
        /// </summary>
        public const string PendingFolder = "DLLS New";

        private const string OldFile = ".old";

        /// <summary>Moves what waits in "DLLS New" next to the .exe. Null when all is well, otherwise the reason.</summary>
        public static string ApplyPending()
        {
            try { return Apply(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)); }
            catch (Exception ex) { return ex.Message; }
        }

        public static bool MissingFiles()
        {
            try { return !File.Exists(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "OpenTK.dll")); }
            catch (Exception) { return false; }
        }

        internal static string Apply(string folder)
        {
            DeleteOld(folder);
            string pending = Path.Combine(folder, PendingFolder);
            if (!Directory.Exists(pending)) return null;
            foreach (string file in Directory.GetFiles(pending, "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine(folder, file.Substring(pending.Length).TrimStart('\\', '/'));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                Replace(file, target);
                File.Delete(file); // one by one: what is left is tried again on the next start
            }
            try { Directory.Delete(pending, true); } catch (Exception) { } // empty now
            return null;
        }

        /// <summary>
        /// Copies a file over another one, also when that one is in use. Programs and DLLs are always renamed first: Wine and Mono
        /// can let someone write over one that is running, and the program then crashes.
        /// </summary>
        public static void Replace(string file, string target)
        {
            string type = Path.GetExtension(target).ToLowerInvariant();
            if (!File.Exists(target) || type != ".exe" && type != ".dll")
            {
                File.Copy(file, target, true);
                return;
            }
            string old = target + OldFile;
            for (int i = 1; File.Exists(old); i++)
            {
                try { File.Delete(old); }
                catch (Exception) { old = target + "." + i + OldFile; } // that one is in use too
            }
            File.Move(target, old);
            try { File.Copy(file, target, true); }
            catch (Exception)
            {
                try { File.Delete(target); } catch (Exception) { } // half copied
                if (!File.Exists(target)) File.Move(old, target);
                throw;
            }
            try { File.Delete(old); } catch (Exception) { } // in use: the next start deletes it
        }

        private static void DeleteOld(string folder)
        {
            foreach (string pattern in new[] { "*.dll" + OldFile, "*.exe" + OldFile, "*.dll.*" + OldFile, "*.exe.*" + OldFile })
                foreach (string file in Directory.GetFiles(folder, pattern))
                    try { File.Delete(file); } catch (Exception) { } // still in use by a window that is open
        }

        /// <summary>Copies an extracted update over the program while it runs. The DLLs wait in "DLLS New" for the next start, everything else is in place.</summary>
        public static void Install(string source, string folder, string exeName)
        {
            try { InstallFiles(source, folder, exeName); }
            catch (Exception)
            {
                // the old .exe stays, and it must not get the DLLs of the new one on its next start
                try { Directory.Delete(Path.Combine(folder, PendingFolder), true); } catch (Exception) { }
                throw;
            }
        }

        private static void InstallFiles(string source, string folder, string exeName)
        {
            string exe = Path.Combine(source, exeName);
            if (!File.Exists(exe)) throw new FileNotFoundException(exeName);
            string pending = Path.Combine(source, PendingFolder), waiting = Path.Combine(folder, PendingFolder);
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string name = file.Substring(source.Length).TrimStart('\\', '/');
                bool alreadyPending = file.StartsWith(pending + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
                if (name.Equals(exeName, StringComparison.OrdinalIgnoreCase)) continue; // last, when all the others are there
                string target = Path.Combine(!alreadyPending && Path.GetExtension(name).Equals(".dll", StringComparison.OrdinalIgnoreCase) ? waiting : folder, name);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                Replace(file, target);
            }
            Replace(exe, Path.Combine(folder, exeName));
        }
    }
}
