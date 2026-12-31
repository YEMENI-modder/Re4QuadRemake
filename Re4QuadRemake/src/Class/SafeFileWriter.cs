using System;
using System.IO;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Writes a game file without ever leaving a broken one behind: the content goes to a temporary file next to the
    /// target first, and the target is only replaced when everything was written. If something fails, the old file is
    /// untouched and the exception reaches the caller.
    /// </summary>
    public static class SafeFileWriter
    {
        public static void Save(string path, Action<FileStream> write)
        {
            string target = Path.GetFullPath(path);
            string temp = target + ".saving";
            try
            {
                using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    write(stream);
                    if (stream.Length == 0) throw new InvalidDataException(Lang.GetText(eLang.SaveNothing));
                }

                if (File.Exists(target))
                {
                    try
                    {
                        File.Replace(temp, target, null);
                    }
                    catch (Exception ex) when (File.Exists(temp) && (ex is IOException || ex is PlatformNotSupportedException || ex is UnauthorizedAccessException))
                    {
                        // File.Replace is not available on every drive (network shares, some Wine / Winlator folders)
                        File.Copy(temp, target, true);
                    }
                }
                else
                {
                    File.Move(temp, target);
                }
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception) { }
            }
        }
    }
}
