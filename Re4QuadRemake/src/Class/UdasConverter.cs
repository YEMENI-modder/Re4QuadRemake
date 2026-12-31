using System;
using System.Collections.Generic;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Extracts ".udas" and repacks ".idxJ" files (UHD / little endian) with the JADERLINK_DATUDAS_TOOL source
    /// built into the editor (third_party\DATUDAS_TOOL). No external program is used.
    /// </summary>
    public static class UdasConverter
    {
        /// <summary>Extracts next to the file: a folder with its entries and the .idxJ. Null when it worked, else the error.</summary>
        public static string Extract(string udasPath)
        {
            try
            {
                List<string> errors = DATUDAS_EXTRACT.Extract.Run(new FileInfo(udasPath), DATUDAS_EXTRACT.FileFormat.UDAS);
                return errors.Count == 0 ? null : string.Join("; ", errors);
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>Builds the file described by the .idxJ. The old one is only replaced when everything worked.</summary>
        public static string Repack(string idxjPath)
        {
            try
            {
                new DATUDAS_REPACK.RepackJ(new FileInfo(idxjPath), SafeFileWriter.Save);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
