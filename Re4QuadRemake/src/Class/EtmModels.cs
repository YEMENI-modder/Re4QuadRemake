using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using SHARED_UHD_BIN.EXTRACT;
using SimpleEndianBinaryIO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Loads the 3D models of the ETS objects (EtcModel) straight from
    /// [GAME]\BIO4\Data\0000.ETM (the same file the game reads), without extracting anything to disk.
    /// Used by "Options -> Load models -> Load ETS Models -> Master ETM (Data)".
    /// It is the ETM counterpart of ItmModels, with these differences:
    ///  - file is 0000.ETM instead of 0000.ITM;
    ///  - entries are stored by name (ETxx00.BIN / ETxx00.TPL, xx = EtcModel ID in hex, "00" is a
    ///    constant suffix) instead of being indexed by item ID;
    ///  - the layout is the one of ITM_ETM_Tool\UhdETMExtract.cs ("RE4-ETM-TOOL" by JADERLINK):
    ///      uint32 amount
    ///      blocks starting at offset 32, each one:
    ///        uint32 blockLength (includes this 64-byte header)
    ///        uint32 nameLength
    ///        24 bytes (unused here)
    ///        32 bytes file name (codepage 1252, null padded)
    ///        (blockLength - 64) bytes of file data
    /// EXCEPTION: a few ETS (see TplFromEffIds) don't use ETxx00.TPL; their TPL is inside ETxx.EFF
    /// (Table 10 "Effect Models", model 0), extracted with EFF_FILE\\UhdExtract.cs.
    /// Textures use the same scheme as ITM: the TPL only carries PackID/TextureID, the pixels come from
    /// [GAME]\BIO4\ImagePackHD (resolved/cached by ItmModels, so both share the same GL textures).
    /// A model is read from the .ETM the first time it is on the screen, and stays in the GL until Clear.
    /// </summary>
    public static class EtmModels
    {
        private const string Bio4FolderName = "BIO4";
        private const string DataFolderName = "Data";
        private const string EtmFileName = "0000.ETM";

        // "ET" + EtcModel ID in hex + constant "00", e.g. ET0B00.BIN / ET0B00.TPL
        private static readonly Regex NameRegex = new Regex(@"^ET([0-9A-F]{2,4})00\.(BIN|TPL)$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        // "ET" + ID in hex (+ optional "00") + ".EFF", e.g. ET10.EFF. For some ETS the TPL is NOT
        // ETxx00.TPL: it lives inside this EFF, in Table 10 ("Effect Models") entry 0.
        private static readonly Regex EffNameRegex = new Regex(@"^ET([0-9A-F]{2,4}?)(?:00)?\.EFF$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// ETS EtcModel IDs whose TPL comes from the ETxx.EFF (Table 10 / Effect Models / 0.tpl)
        /// instead of ETxx00.TPL: ET0100, ET0200, ET0300, ET0400, ET0500, ET0B00, ET1000, ET1100,
        /// ET1200, ET1300, ET2200, ET2D00, ET2E00, ET2F00, ET3C00, ET4200.
        /// </summary>
        private static readonly HashSet<ushort> TplFromEffIds = new HashSet<ushort>
        {
            0x01, 0x02, 0x03, 0x04, 0x05, 0x0B, 0x10, 0x11,
            0x12, 0x13, 0x22, 0x2D, 0x2E, 0x2F, 0x3C, 0x42
        };

        private struct EtmEntry
        {
            public long BinOffset;
            public int BinLength;
            public long TplOffset;
            public int TplLength;
            public long EffOffset;
            public int EffLength;
        }

        // EtcModel ID -> position of its BIN/TPL inside the indexed .ETM
        private static Dictionary<ushort, EtmEntry> index;

        // .ETM path that was indexed (to know if the index is still valid)
        private static string indexedEtmPath;

        // EtcModel ID -> Model3D already loaded in GL
        private static Dictionary<ushort, Model3D> cache = new Dictionary<ushort, Model3D>();

        // IDs already tried and failed (missing entry or invalid data)
        private static HashSet<ushort> failedIds = new HashSet<ushort>();

        /// <summary>Resolves [GAME]\BIO4\Data\0000.ETM from Globals.DirectoryUHDRE4.</summary>
        public static string ResolveEtmPath()
        {
            // PERF: called for every ETS object on every frame (through GetOrLoadModel); resolving
            // the path is real disk I/O, so it is cached per game directory (same as ItmModels).
            string gameDirectory = Globals.DirectoryUHDRE4;
            if (string.IsNullOrEmpty(gameDirectory))
            {
                return null;
            }

            Enums.LoadModelEtsMode mode = Globals.LoadModelEts;
            if (string.Equals(resolvedForDirectory, gameDirectory, StringComparison.Ordinal) && resolvedForMode == mode)
            {
                if (resolvedEtmPath != null)
                {
                    return resolvedEtmPath;
                }

                if (unchecked(Environment.TickCount - resolvedEtmTick) < NotFoundRetryMs)
                {
                    return null;
                }
            }

            string resolved = ResolveEtmPathUncached(gameDirectory, mode);
            resolvedEtmPath = resolved;
            resolvedForDirectory = gameDirectory;
            resolvedForMode = mode;
            resolvedEtmTick = Environment.TickCount;
            return resolved;
        }

        internal static void ForgetResolvedPath()
        {
            resolvedForDirectory = null;
        }

        /// <summary>True when the .ETM (or a .pack it uses) differs from what the cache was made from.</summary>
        public static bool HasSourceChanged(string etmPath)
        {
            return !string.Equals(indexedEtmPath, etmPath, StringComparison.OrdinalIgnoreCase)
                || GameFile.AnyChanged();
        }

        private const int NotFoundRetryMs = 3000;
        private static string resolvedForDirectory;
        private static Enums.LoadModelEtsMode resolvedForMode;   // source the cached path was resolved for
        private static string resolvedEtmPath;
        private static int resolvedEtmTick;

        private static string ResolveEtmPathUncached(string gameDirectory, Enums.LoadModelEtsMode mode)
        {
            if (!Directory.Exists(gameDirectory))
            {
                return null;
            }

            if (mode == Enums.LoadModelEtsMode.ETM_SideLoad)
            {
                // [GAME]\BIO4\SideLoad\Room\Global\0000.ETM
                return ItmModels.FindFileCaseInsensitive(ItmModels.FindSideLoadGlobalDirectory(gameDirectory), EtmFileName);
            }

            if (mode == Enums.LoadModelEtsMode.ETM_Files)
            {
                // [GAME]\FILES\STAGE\MAIN\0000.ETM
                return ItmModels.FindFileCaseInsensitive(ItmModels.FindFilesStageMainDirectory(gameDirectory), EtmFileName);
            }

            string bio4 = ItmModels.FindDirectoryCaseInsensitive(gameDirectory, Bio4FolderName);
            if (bio4 == null)
            {
                return null;
            }

            string dataDir = ItmModels.FindDirectoryCaseInsensitive(bio4, DataFolderName);
            if (dataDir == null)
            {
                return null;
            }

            return ItmModels.FindFileCaseInsensitive(dataDir, EtmFileName) ?? ItmModels.FindFileCaseInsensitive(dataDir, EtmFileName + ".lfs");
        }

        /// <summary>
        /// Returns the Model3D of the EtcModel ID, loading and caching it when needed.
        /// Returns null when it can't be loaded (no 0000.ETM, ID not in the file, read error...) -
        /// the caller then falls back to the Xfile model.
        /// </summary>
        public static Model3D GetOrLoadModel(ushort etcModelId)
        {
            string etmPath = ResolveEtmPath();
            if (etmPath == null)
            {
                return null;
            }

            if (!EnsureIndex(etmPath))
            {
                return null;
            }

            if (cache.TryGetValue(etcModelId, out Model3D cached))
            {
                return cached;
            }

            if (failedIds.Contains(etcModelId))
            {
                return null;
            }

            if (!ModelLoadBudget.TryStart())
            {
                return null;
            }
            Model3D model = TryLoadModel(etmPath, etcModelId);
            ModelLoadBudget.Done();

            if (model != null)
            {
                cache[etcModelId] = model;
            }
            else
            {
                failedIds.Add(etcModelId);
            }

            return model;
        }

        private static string indexFailedPath;
        private static int indexFailedTick;

        private static bool EnsureIndex(string etmPath)
        {
            if (index != null && string.Equals(indexedEtmPath, etmPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // PERF: don't re-read an invalid file on every call (per object per frame).
            if (string.Equals(indexFailedPath, etmPath, StringComparison.OrdinalIgnoreCase)
                && unchecked(Environment.TickCount - indexFailedTick) < NotFoundRetryMs)
            {
                return false;
            }

            Dictionary<ushort, EtmEntry> newIndex = BuildIndex(etmPath);
            if (newIndex == null)
            {
                indexFailedPath = etmPath;
                indexFailedTick = Environment.TickCount;
                return false;
            }
            indexFailedPath = null;

            // game file changed: the old models are not valid anymore.
            Clear();

            index = newIndex;
            indexedEtmPath = etmPath;
            return true;
        }

        /// <summary>
        /// Walks the blocks of the .ETM (same layout as UhdETMExtract.ExtractFile) and records where the
        /// data of each ETxx00.BIN / ETxx00.TPL is, without extracting anything.
        /// </summary>
        private static Dictionary<ushort, EtmEntry> BuildIndex(string etmPath)
        {
            try
            {
                using (Stream fs = GameFile.Open(etmPath))
                using (BinaryReader br = new BinaryReader(fs, Encoding.ASCII, true))
                {
                    long fileLength = fs.Length;
                    if (fileLength < 32)
                    {
                        return null;
                    }

                    uint amount = br.ReadUInt32();
                    if (amount > 0x10000)
                    {
                        return null;
                    }

                    Encoding cp1252 = Encoding.GetEncoding(1252);
                    Dictionary<ushort, EtmEntry> result = new Dictionary<ushort, EtmEntry>();

                    long blockPosition = 32;
                    for (uint i = 0; i < amount; i++)
                    {
                        if (blockPosition + 64 > fileLength)
                        {
                            break;
                        }

                        fs.Position = blockPosition;
                        uint blockLength = br.ReadUInt32();
                        // uint nameLength = br.ReadUInt32(); // not needed: the name is the 32-byte field below

                        if (blockLength < 64 || blockPosition + blockLength > fileLength)
                        {
                            break;
                        }

                        fs.Position = blockPosition + 32;
                        byte[] nameBytes = br.ReadBytes(32);
                        string name = cp1252.GetString(nameBytes);
                        int nullIndex = name.IndexOf('\0');
                        if (nullIndex >= 0)
                        {
                            name = name.Substring(0, nullIndex);
                        }
                        name = name.Trim();

                        Match effMatch = EffNameRegex.Match(name);
                        if (effMatch.Success)
                        {
                            ushort effId = Convert.ToUInt16(effMatch.Groups[1].Value, 16);
                            result.TryGetValue(effId, out EtmEntry effEntry);
                            effEntry.EffOffset = blockPosition + 64;
                            effEntry.EffLength = (int)(blockLength - 64);
                            result[effId] = effEntry;
                        }

                        Match match = NameRegex.Match(name);
                        if (match.Success)
                        {
                            ushort id = Convert.ToUInt16(match.Groups[1].Value, 16);
                            result.TryGetValue(id, out EtmEntry entry);

                            long dataOffset = blockPosition + 64;
                            int dataLength = (int)(blockLength - 64);

                            if (string.Equals(match.Groups[2].Value, "BIN", StringComparison.OrdinalIgnoreCase))
                            {
                                entry.BinOffset = dataOffset;
                                entry.BinLength = dataLength;
                            }
                            else
                            {
                                entry.TplOffset = dataOffset;
                                entry.TplLength = dataLength;
                            }

                            result[id] = entry;
                        }

                        blockPosition += blockLength;
                    }

                    return result;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Model3D TryLoadModel(string etmPath, ushort etcModelId)
        {
            try
            {
                if (index == null || !index.TryGetValue(etcModelId, out EtmEntry entry))
                {
                    return null;
                }

                if (entry.BinLength <= 0)
                {
                    return null;
                }

                UhdBIN uhdBin;
                UhdTPL uhdTpl = null;

                using (Stream fs = GameFile.Open(etmPath))
                {
                    fs.Position = entry.BinOffset;
                    byte[] binBytes = new byte[entry.BinLength];
                    fs.Read(binBytes, 0, entry.BinLength);

                    using (MemoryStream binStream = new MemoryStream(binBytes))
                    {
                        uhdBin = UhdBinDecoder.Decoder(binStream, 0, out _, false);
                    }

                    byte[] tplBytes = ReadTplBytes(fs, etcModelId, entry);
                    if (tplBytes != null)
                    {
                        try
                        {
                            using (MemoryStream tplStream = new MemoryStream(tplBytes))
                            {
                                uhdTpl = UhdTplDecoder.Decoder(tplStream, 0, out _, false);
                            }
                        }
                        catch (Exception)
                        {
                            uhdTpl = null;
                        }
                    }
                }

                if (uhdBin == null || uhdBin.Materials == null || uhdBin.Materials.Length == 0)
                {
                    return null;
                }

                Dictionary<int, int> materialTextureIdGL = ItmModels.ResolveMaterialTextures(uhdBin, uhdTpl);

                string modelKey = "ETM_EtcModel_" + etcModelId.ToString("x4");
                Model3D model = new Model3D(uhdBin, modelKey, materialTextureIdGL);

                if (model.meshes.Count == 0)
                {
                    return null;
                }

                return model;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// TPL bytes of the model. Exception IDs (TplFromEffIds) take it from the ETxx.EFF first
        /// (and fall back to ETxx00.TPL); the others use ETxx00.TPL first (and fall back to the EFF
        /// if the .TPL entry doesn't exist). Returns null when neither exists.
        /// </summary>
        private static byte[] ReadTplBytes(Stream fs, ushort etcModelId, EtmEntry entry)
        {
            bool preferEff = TplFromEffIds.Contains(etcModelId);

            byte[] tplBytes = null;
            if (preferEff)
            {
                tplBytes = ReadTplFromEff(fs, entry);
                if (tplBytes == null)
                {
                    tplBytes = ReadPlainTpl(fs, entry);
                }
            }
            else
            {
                tplBytes = ReadPlainTpl(fs, entry);
                if (tplBytes == null)
                {
                    tplBytes = ReadTplFromEff(fs, entry);
                }
            }
            return tplBytes;
        }

        private static byte[] ReadPlainTpl(Stream fs, EtmEntry entry)
        {
            if (entry.TplLength <= 0)
            {
                return null;
            }

            fs.Position = entry.TplOffset;
            byte[] tplBytes = new byte[entry.TplLength];
            fs.Read(tplBytes, 0, entry.TplLength);
            return tplBytes;
        }

        /// <summary>
        /// Reads ETxx.EFF from the .ETM and returns the TPL of the first model of its Table 10
        /// ("Effect Models\0.tpl" when the EFF is extracted). EFF header: uint32 0x0B followed by 11
        /// table offsets; the last one (index 10) is the Table 10 (models: BIN + TPL each).
        /// Extraction is done by EFF_SPLIT.UhdExtract (EFF_FILE folder).
        /// </summary>
        private static byte[] ReadTplFromEff(Stream fs, EtmEntry entry)
        {
            if (entry.EffLength <= 0)
            {
                return null;
            }

            try
            {
                fs.Position = entry.EffOffset;
                byte[] effBytes = new byte[entry.EffLength];
                int read = 0;
                while (read < effBytes.Length)
                {
                    int n = fs.Read(effBytes, read, effBytes.Length - read);
                    if (n <= 0)
                    {
                        return null;
                    }
                    read += n;
                }

                using (MemoryStream effStream = new MemoryStream(effBytes))
                {
                    EndianBinaryReader br = new EndianBinaryReader(effStream, Endianness.LittleEndian);

                    if (br.ReadUInt32() != 0x0B)
                    {
                        return null;
                    }

                    uint[] offsets = new uint[11];
                    for (int i = 0; i < offsets.Length; i++)
                    {
                        offsets[i] = br.ReadUInt32();
                    }

                    uint table10Offset = offsets[10];
                    if (table10Offset == 0 || table10Offset >= effBytes.Length)
                    {
                        return null;
                    }

                    EFF_SPLIT.ModelFileContent[] models =
                        EFF_SPLIT.UhdExtract.ExtractTable10_MODEL(br, table10Offset, false, Endianness.LittleEndian);

                    if (models == null || models.Length == 0 || models[0] == null
                        || models[0].TPL == null || models[0].TPL.Arr == null || models[0].TPL.Arr.Length == 0)
                    {
                        return null;
                    }

                    return models[0].TPL.Arr;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Frees the loaded models (GL) and forces the .ETM to be indexed again on the next call.
        /// The GL textures are owned by ItmModels (shared), so they are not touched here; ItmModels.Clear
        /// calls this method because it deletes them.
        /// </summary>
        public static void Clear()
        {
            foreach (var kvp in cache)
            {
                try { kvp.Value.ClearGL(); }
                catch (Exception) { }
            }

            cache.Clear();
            failedIds.Clear();
            index = null;
            indexedEtmPath = null;
        }
    }
}
