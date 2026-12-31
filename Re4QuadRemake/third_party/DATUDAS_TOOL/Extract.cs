using System;
using System.Collections.Generic;
using System.IO;

namespace DATUDAS_EXTRACT
{
    /// <summary>
    /// Entry point of the extraction. Same output as JADERLINK_DATUDAS_TOOL V1.0.4 (.idxJ only); changed for Quad: errors are
    /// returned to the caller, and the .idxJ is only written when the extraction worked, so a failure never replaces a good one.
    /// </summary>
    internal static class Extract
    {
        public static List<string> Run(FileInfo info, FileFormat fileFormat)
        {
            string directory = info.Directory.FullName;
            string baseName = Path.GetFileNameWithoutExtension(info.Name);
            if (baseName.Length == 0) baseName = "NULL";

            MemoryStream text = new MemoryStream();
            List<string> errors;
            using (StreamWriter idxj = new StreamWriter(text))
            {
                idxj.WriteLine("# github.com/JADERLINK/JADERLINK_DATUDAS_TOOL");
                idxj.WriteLine("# youtube.com/@JADERLINK");
                idxj.WriteLine("# JADERLINK DATUDAS TOOL By JADERLINK");
                idxj.WriteLine("TOOL_VERSION:V04");
                idxj.WriteLine("FILE_FORMAT:" + fileFormat);

                using (FileStream stream = info.OpenRead())
                {
                    if (fileFormat == FileFormat.UDAS)
                    {
                        Udas udas = new Udas(idxj, stream, directory, baseName);
                        errors = udas.Errors;
                        if (errors.Count == 0 && (udas.DatFiles == null || udas.DatFiles.Length == 0) && udas.SndPath == null) errors.Add("Invalid file!");
                    }
                    else
                    {
                        errors = new Dat(idxj, stream, 0, (uint)info.Length, directory, baseName).Errors;
                    }
                }
            }

            if (errors.Count == 0) File.WriteAllBytes(Path.ChangeExtension(info.FullName, ".idxJ"), text.ToArray());
            return errors;
        }
    }
}
