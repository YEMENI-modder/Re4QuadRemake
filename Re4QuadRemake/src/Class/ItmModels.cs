using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using OpenTK.Graphics.OpenGL;
using SHARED_UHD_BIN.EXTRACT;
using SimpleEndianBinaryIO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Carrega os modelos 3D dos itens (ITA) diretamente de [GAME]\BIO4\Data\0000.ITM
    /// (mesmo arquivo que o próprio jogo lê), sem extrair nada para disco — igual ao
    /// esquema já usado para SMD. Usado pela feature "Options -> Load models -> Load ITA
    /// Models -> ITM (Data)".
    ///
    /// Estrutura do .ITM (ver ITM_ETM_Tool\UHDITMExtract.cs, "RE4-ITM-TOOL" by JADERLINK):
    ///   uint32 magic (0x00000003)
    ///   uint32 item_numbers_offset -> uint32 amount, então "amount" entries de
    ///       (uint16 ID, uint16 padding, uint32 padding)
    ///   uint32 models_offset -> uint32 amount, então "amount" entries de uint32 (offset
    ///       relativo a models_offset; 0 = sem modelo, reusa o próximo item com BinLength>0)
    ///   uint32 tpls_offset -> mesmo esquema, para as TPLs
    /// Cada índice i do item_numbers table corresponde ao mesmo índice i nas tabelas de
    /// models/tpls. O comprimento de cada entry é a diferença até o próximo offset não-zero
    /// (mesma lógica de tamanhos do UHDITMExtract original).
    ///
    /// Textura: igual ao esquema da EffTable4LinkedModels — a TPL embutida é só metadados
    /// (PackID/TextureID/width/height), os pixels reais ficam em
    /// [GAME]\BIO4\ImagePackHD\{PackID:X8}.pack (ou .pack.lfs). No caso do ITM o PackID é
    /// sempre o mesmo (0F000001), mas resolvemos via PackID/TextureID mesmo assim para ficar
    /// igual ao esquema da EFF (e continuar funcionando se isso um dia mudar).
    /// </summary>
    public static class ItmModels
    {
        private const string Bio4FolderName = "BIO4";
        private const string DataFolderName = "Data";
        private const string ImagePackHDFolderName = "ImagePackHD";
        private const string ItmFileName = "0000.ITM";

        // texturas do ImagePackHD (principalmente com HD Texture Project) podem ser enormes
        // (4K+), e decodificar + subir pro GL várias delas de uma vez (preload de todos os
        // itens) causava travamento perceptível. Redimensiona para no máximo isso antes de
        // subir pro GL — ver Texture.DownscaleIfNeeded.
        private const int DefaultMaxTextureDimension = 512;

        // Options -> Load models -> "Keep Original Image Resolution": no reduction at all
        // (int.MaxValue never triggers Texture.DownscaleIfNeeded).
        // ETM textures go through this class too, so they follow the same option.
        internal static int MaxTextureDimension
        {
            get { return Globals.KeepOriginalImageResolution ? int.MaxValue : DefaultMaxTextureDimension; }
        }

        private struct ItmEntry
        {
            public uint BinOffset;
            public int BinLength;
            public uint TplOffset;
            public int TplLength;
        }

        // índice: GameId do item -> offsets/tamanhos dentro do .ITM atualmente indexado.
        private static Dictionary<uint, ItmEntry> index;

        // caminho do .ITM que foi indexado (para saber se o índice ainda é válido).
        private static string indexedItmPath;

        // cache: GameId -> Model3D já carregado no GL.
        private static Dictionary<uint, Model3D> cache = new Dictionary<uint, Model3D>();

        // GameId que já tentamos e falharam (arquivo/entry ausente ou inválido).
        private static HashSet<uint> failedIds = new HashSet<uint>();

        // cache de texturas já subidas no GL: "{PackID:X8}/{TextureID:D4}" -> GL texture id.
        private static Dictionary<string, int> textureCache = new Dictionary<string, int>();

        /// <summary>
        /// Resolve [GAME]\BIO4\Data\0000.ITM a partir de Globals.DirectoryUHDRE4.
        /// </summary>
        public static string ResolveItmPath()
        {
            // PERF: this is called for every ITA item on every frame (through GetOrLoadModel), and
            // resolving the path means Directory.Exists + 2x GetDirectories + GetFiles - real disk
            // I/O (very slow under Wine/Winlator). The result only changes when the game directory
            // changes, so it is resolved once per directory and cached. A "not found" result is
            // retried at most every NotFoundRetryMs, so adding the file later still works.
            string gameDirectory = Globals.DirectoryUHDRE4;
            if (string.IsNullOrEmpty(gameDirectory))
            {
                return null;
            }

            Enums.LoadModelItaMode mode = Globals.LoadModelIta;
            if (string.Equals(resolvedForDirectory, gameDirectory, StringComparison.Ordinal) && resolvedForMode == mode)
            {
                if (resolvedItmPath != null)
                {
                    return resolvedItmPath;
                }

                if (unchecked(Environment.TickCount - resolvedItmTick) < NotFoundRetryMs)
                {
                    return null;
                }
            }

            string resolved = ResolveItmPathUncached(gameDirectory, mode);
            resolvedItmPath = resolved;
            resolvedForDirectory = gameDirectory;
            resolvedForMode = mode;
            resolvedItmTick = Environment.TickCount;
            return resolved;
        }

        // cache of ResolveItmPath (see PERF note there)
        private const int NotFoundRetryMs = 3000;
        private static string resolvedForDirectory;
        private static Enums.LoadModelItaMode resolvedForMode;   // source the cached path was resolved for
        private static string resolvedItmPath;
        private static int resolvedItmTick;

        private static string ResolveItmPathUncached(string gameDirectory, Enums.LoadModelItaMode mode)
        {
            if (!Directory.Exists(gameDirectory))
            {
                return null;
            }

            if (mode == Enums.LoadModelItaMode.ITM_SideLoad)
            {
                // [GAME]\BIO4\SideLoad\Room\Global\0000.ITM
                return FindFileCaseInsensitive(FindSideLoadGlobalDirectory(gameDirectory), ItmFileName);
            }

            if (mode == Enums.LoadModelItaMode.ITM_Files)
            {
                // [GAME]\FILES\STAGE\MAIN\0000.ITM
                return FindFileCaseInsensitive(FindFilesStageMainDirectory(gameDirectory), ItmFileName);
            }

            string bio4 = FindDirectoryCaseInsensitive(gameDirectory, Bio4FolderName);
            if (bio4 == null)
            {
                return null;
            }

            string dataDir = FindDirectoryCaseInsensitive(bio4, DataFolderName);
            if (dataDir == null)
            {
                return null;
            }

            return FindFileCaseInsensitive(dataDir, ItmFileName) ?? FindFileCaseInsensitive(dataDir, ItmFileName + ".lfs");
        }

        /// <summary>[GAME]\FILES\STAGE\MAIN (any letter case) or null. Shared by the ITM and the ETM.</summary>
        internal static string FindFilesStageMainDirectory(string gameDirectory)
        {
            string files = FindDirectoryCaseInsensitive(gameDirectory, "FILES");
            string stage = files == null ? null : FindDirectoryCaseInsensitive(files, "STAGE");
            return stage == null ? null : FindDirectoryCaseInsensitive(stage, "MAIN");
        }

        /// <summary>[GAME]\BIO4\SideLoad\Room\Global (any letter case) or null. Shared by the ITM and the ETM.</summary>
        internal static string FindSideLoadGlobalDirectory(string gameDirectory)
        {
            string bio4 = FindDirectoryCaseInsensitive(gameDirectory, Bio4FolderName);
            string sideLoad = bio4 == null ? null : FindDirectoryCaseInsensitive(bio4, "SideLoad");
            string room = sideLoad == null ? null : FindDirectoryCaseInsensitive(sideLoad, "Room");
            return room == null ? null : FindDirectoryCaseInsensitive(room, "Global");
        }

        /// <summary>Forgets every resolved path, so files added or removed while the program is open are seen.</summary>
        public static void ForgetResolvedPaths()
        {
            resolvedForDirectory = null;
            packPathCache.Clear();
            PackFiles.Forget();
            EtmModels.ForgetResolvedPath();
        }

        /// <summary>True when the .ITM or any other file the models come from is not the one that was read.</summary>
        public static bool HasSourceChanged(string itmPath)
        {
            return !string.Equals(indexedItmPath, itmPath, StringComparison.OrdinalIgnoreCase)
                || GameFile.AnyChanged();
        }

        /// <summary>
        /// Retorna o Model3D do item (GameId), carregando e colocando em cache se necessário.
        /// Retorna null se não for possível carregar (0000.ITM ausente, item sem entry válida,
        /// erro de leitura, etc) — nesse caso o item deve ser exibido sem modelo (sem fallback
        /// para Xfile/PMD).
        /// </summary>
        public static Model3D GetOrLoadModel(ushort gameId)
        {
            string itmPath = ResolveItmPath();
            if (itmPath == null)
            {
                return null;
            }

            if (!EnsureIndex(itmPath))
            {
                return null;
            }

            if (cache.TryGetValue(gameId, out Model3D cached))
            {
                return cached;
            }

            if (failedIds.Contains(gameId))
            {
                return null;
            }

            if (!ModelLoadBudget.TryStart())
            {
                return null;
            }
            Model3D model = TryLoadModel(itmPath, gameId);
            ModelLoadBudget.Done();

            if (model != null)
            {
                cache[gameId] = model;
            }
            else
            {
                failedIds.Add(gameId);
            }

            return model;
        }

        /// <summary>
        /// Garante que "index" corresponde ao .ITM em itmPath, reconstruindo-o se necessário
        /// (primeira chamada, ou caminho do jogo mudou). Retorna false se o arquivo for
        /// inválido/ilegível.
        /// </summary>
        private static string indexFailedPath;
        private static int indexFailedTick;

        private static bool EnsureIndex(string itmPath)
        {
            if (index != null && string.Equals(indexedItmPath, itmPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // PERF: if the file can't be indexed (invalid/unreadable), don't re-read it on every
            // call (that happens per item per frame) - retry only every NotFoundRetryMs.
            if (string.Equals(indexFailedPath, itmPath, StringComparison.OrdinalIgnoreCase)
                && unchecked(Environment.TickCount - indexFailedTick) < NotFoundRetryMs)
            {
                return false;
            }

            Dictionary<uint, ItmEntry> newIndex = BuildIndex(itmPath);
            if (newIndex == null)
            {
                indexFailedPath = itmPath;
                indexFailedTick = Environment.TickCount;
                return false;
            }
            indexFailedPath = null;

            // Another .ITM: only the item models are old. The textures come from the .pack files and stay: the enemies on the
            // screen use them too, deleting them here made every enemy black after a 0000.ITM was added to the game folder.
            foreach (Model3D model in cache.Values)
            {
                try { model.ClearGL(); }
                catch (Exception) { }
            }
            cache.Clear();
            failedIds.Clear();
            foreach (string missing in textureCache.Where(t => t.Value < 0).Select(t => t.Key).ToList()) textureCache.Remove(missing); // its .pack can be there now

            index = newIndex;
            indexedItmPath = itmPath;

            return true;
        }

        /// <summary>
        /// Lê a tabela de item IDs e as tabelas de offsets de models/tpls do .ITM, calculando
        /// o offset/tamanho de cada entry (mesma lógica de UHDITMExtract.ExtractFile, sem
        /// escrever nada em disco).
        /// </summary>
        private static Dictionary<uint, ItmEntry> BuildIndex(string itmPath)
        {
            try
            {
                using (Stream fs = GameFile.Open(itmPath))
                using (EndianBinaryReader br = new EndianBinaryReader(fs, Endianness.LittleEndian))
                {
                    uint magic = br.ReadUInt32();
                    if (magic != 0x00000003)
                    {
                        return null;
                    }

                    uint itemNumbersOffset = br.ReadUInt32();
                    uint modelsOffset = br.ReadUInt32();
                    uint tplsOffset = br.ReadUInt32();

                    br.BaseStream.Position = itemNumbersOffset;
                    uint amount = br.ReadUInt32();

                    if (amount == 0 || amount > 100000)
                    {
                        return new Dictionary<uint, ItmEntry>();
                    }

                    uint[] itmIds = new uint[amount];
                    for (int i = 0; i < amount; i++)
                    {
                        uint id = br.ReadUInt16();
                        br.ReadUInt16(); // padding
                        br.ReadUInt32(); // padding
                        itmIds[i] = id;
                    }

                    var arr = new (uint BinOffset, int BinLength, uint TplOffset, int TplLength)[amount];

                    if (modelsOffset != 0 && tplsOffset != 0)
                    {
                        br.BaseStream.Position = modelsOffset;
                        uint modelsAmount = br.ReadUInt32();
                        uint[] models = new uint[modelsAmount];
                        for (int i = 0; i < models.Length; i++)
                        {
                            models[i] = br.ReadUInt32();
                        }

                        br.BaseStream.Position = tplsOffset;
                        uint tplsAmount = br.ReadUInt32();
                        uint[] tpls = new uint[tplsAmount];
                        for (int i = 0; i < tpls.Length; i++)
                        {
                            tpls[i] = br.ReadUInt32();
                        }

                        for (int i = 0; i < arr.Length; i++)
                        {
                            if (models.Length > i && models[i] != 0)
                            {
                                arr[i].BinOffset = models[i] + modelsOffset;
                            }

                            if (tpls.Length > i && tpls[i] != 0)
                            {
                                arr[i].TplOffset = tpls[i] + tplsOffset;
                            }
                        }
                    }

                    for (int i = 0; i < arr.Length - 1; i++)
                    {
                        {
                            int length = (int)arr[i + 1].BinOffset - (int)arr[i].BinOffset;
                            length = (length < 0) ? 0 : length;
                            length = (length == arr[i + 1].BinOffset) ? 0 : length;
                            arr[i].BinLength = length;
                        }
                        {
                            int length = (int)arr[i + 1].TplOffset - (int)arr[i].TplOffset;
                            length = (length < 0) ? 0 : length;
                            length = (length == arr[i + 1].TplOffset) ? 0 : length;
                            arr[i].TplLength = length;
                        }
                    }

                    if (arr.Length > 0)
                    {
                        {
                            int length = (int)br.BaseStream.Length - (int)arr[arr.Length - 1].TplOffset;
                            length = (length == br.BaseStream.Length) ? 0 : length;
                            arr[arr.Length - 1].TplLength = length;
                        }
                        {
                            int length1 = (int)arr[0].TplOffset - (int)arr[arr.Length - 1].BinOffset;
                            int length2 = (int)tplsOffset - (int)arr[arr.Length - 1].BinOffset;
                            int length = (length2 < 0) ? length1 : length2;
                            arr[arr.Length - 1].BinLength = length;
                        }
                    }

                    Dictionary<uint, ItmEntry> result = new Dictionary<uint, ItmEntry>();
                    for (int i = 0; i < arr.Length; i++)
                    {
                        result[itmIds[i]] = new ItmEntry
                        {
                            BinOffset = arr[i].BinOffset,
                            BinLength = arr[i].BinLength,
                            TplOffset = arr[i].TplOffset,
                            TplLength = arr[i].TplLength,
                        };
                    }

                    return result;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Model3D TryLoadModel(string itmPath, uint gameId)
        {
            try
            {
                if (index == null || !index.TryGetValue(gameId, out ItmEntry entry))
                {
                    return null;
                }

                if (entry.BinLength <= 0)
                {
                    return null;
                }

                UhdBIN uhdBin;
                UhdTPL uhdTpl = null;

                using (Stream fs = GameFile.Open(itmPath))
                {
                    fs.Position = entry.BinOffset;
                    byte[] binBytes = new byte[entry.BinLength];
                    fs.Read(binBytes, 0, entry.BinLength);

                    using (MemoryStream binStream = new MemoryStream(binBytes))
                    {
                        uhdBin = UhdBinDecoder.Decoder(binStream, 0, out _, false);
                    }

                    if (entry.TplLength > 0)
                    {
                        fs.Position = entry.TplOffset;
                        byte[] tplBytes = new byte[entry.TplLength];
                        fs.Read(tplBytes, 0, entry.TplLength);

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

                Dictionary<int, int> materialTextureIdGL = ResolveMaterialTextures(uhdBin, uhdTpl);

                string modelKey = "ITM_ItemModel_" + gameId.ToString("x3");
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
        /// Mesma lógica de EffTable4LinkedModels.ResolveMaterialTextures: material.diffuse_map
        /// -> índice na TPL -> (PackID, TextureID) -> ImagePackHD.
        /// </summary>
        internal static Dictionary<int, int> ResolveMaterialTextures(UhdBIN uhdBin, UhdTPL uhdTpl)
        {
            Dictionary<int, int> result = new Dictionary<int, int>();

            if (uhdTpl == null || uhdTpl.TplArray == null || uhdTpl.TplArray.Length == 0)
            {
                return result;
            }

            for (int im = 0; im < uhdBin.Materials.Length; im++)
            {
                var mat = uhdBin.Materials[im];
                if (mat?.material == null)
                {
                    continue;
                }

                byte diffuseMap = mat.material.diffuse_map;
                if (diffuseMap >= uhdTpl.TplArray.Length)
                {
                    continue;
                }

                TplInfo info = uhdTpl.TplArray[diffuseMap];
                if (info == null)
                {
                    continue;
                }

                int texId = GetOrLoadTextureIdGL(info.PackID, info.TextureID);
                if (texId >= 0)
                {
                    result[im] = texId;
                }
            }

            return result;
        }

        /// <summary>A texture the editor makes itself, freed together with the ones of the game.</summary>
        internal static int GetOrMakeTexture(string key, Func<Bitmap> make)
        {
            if (!textureCache.TryGetValue(key, out int id))
            {
                using (Bitmap bitmap = make()) textureCache[key] = id = Texture.GetTextureIdGL(bitmap);
            }
            return id;
        }

        private static int GetOrLoadTextureIdGL(uint packID, uint textureID)
        {
            string cacheKey = packID.ToString("X8") + "/" + textureID.ToString("D4");
            if (textureCache.TryGetValue(cacheKey, out int cachedId))
            {
                return cachedId;
            }

            int result = -1;

            try
            {
                foreach (string packPath in BadLock.Packs(packID, PackFiles.All(packID)))
                {
                    int id;
                    try { id = LoadTextureFromPack(packPath, (int)textureID); }
                    catch (Exception) { continue; } // a damaged pack does not hide the next one
                    if (id > 0)
                    {
                        result = id;
                        break;
                    }
                }
            }
            catch (Exception)
            {
                result = -1;
            }

            textureCache[cacheKey] = result;
            return result;
        }

        /// <summary>
        /// Resolves [GAME]\BIO4\ImagePackHD\{packID:X8}.pack (or .pack.lfs, which is read as it is), then the folders of PackFiles.
        /// </summary>
        internal static string ResolveImagePackHDFile(uint packID)
        {
            // PERF: each lookup enumerates directories (and may convert a .lfs); cache per pack ID
            // so every texture of the same pack doesn't repeat that disk I/O.
            string gameDirectory = Globals.DirectoryUHDRE4;
            if (string.IsNullOrEmpty(gameDirectory))
            {
                return null;
            }

            string place = gameDirectory + "|" + PackFiles.Room;
            if (!string.Equals(packPathsForDirectory, place, StringComparison.Ordinal))
            {
                packPathCache.Clear();
                packPathsForDirectory = place;
            }

            // a room can unpack a .pack.lfs and delete it
            if (packPathCache.TryGetValue(packID, out string cachedPackPath) && (cachedPackPath == null || File.Exists(cachedPackPath)))
            {
                return cachedPackPath;
            }

            string packPath = ResolveImagePackHDFileUncached(gameDirectory, packID) ?? PackFiles.Fallbacks(packID).FirstOrDefault();
            packPathCache[packID] = packPath;
            return packPath;
        }

        private static string packPathsForDirectory;
        private static Dictionary<uint, string> packPathCache = new Dictionary<uint, string>();

        private static string ResolveImagePackHDFileUncached(string gameDirectory, uint packID)
        {
            if (!Directory.Exists(gameDirectory))
            {
                return null;
            }

            string bio4 = FindDirectoryCaseInsensitive(gameDirectory, Bio4FolderName);
            if (bio4 == null)
            {
                return null;
            }

            string packDir = FindDirectoryCaseInsensitive(bio4, ImagePackHDFolderName);
            if (packDir == null)
            {
                return null;
            }

            string baseFileName = packID.ToString("X8");

            return Re4LfsConverter.FindPackOrLfs(packDir, baseFileName, FindFileCaseInsensitive);
        }

        /// <summary>
        /// Lê a imagem de índice "index" dentro de um .pack (mesmo layout binário usado por
        /// ImagePackHDLoader.LoadPack / EffTable4LinkedModels.LoadImageFromPack).
        /// </summary>
        // cache: caminho do .pack -> tabela de offsets já lida (evita reler a tabela inteira
        // do zero a cada textura pedida do mesmo pack).
        private static Dictionary<string, List<uint>> packOffsetsCache = new Dictionary<string, List<uint>>(StringComparer.OrdinalIgnoreCase);

        // cache: caminho do .pack -> FileStream já aberto e mantido aberto. Abrir/fechar um
        // FileStream tem custo de I/O real (não é só a tabela de offsets) — com centenas de
        // itens apontando pro mesmo 0F000001.pack, abrir+fechar o arquivo uma vez por item
        // era o principal causador de travamento, mesmo com a tabela de offsets já em cache.
        // RoomSmdLoader (SMD) nunca tem esse problema porque abre o .pack uma única vez pra
        // toda a room inteira (ImagePackHDLoader.LoadPack) — aqui replicamos o mesmo princípio.
        private static Dictionary<string, Stream> packFileHandles = new Dictionary<string, Stream>(StringComparer.OrdinalIgnoreCase);

        private static Stream GetOrOpenPackFile(string packPath)
        {
            // The handle is shared with writers (ReadWrite + Delete) so the .pack can be edited / replaced by other
            // tools while Quad is open, and it is re-opened (offset table dropped) when the file changed on disk.
            FileInfo info = new FileInfo(packPath);
            string stamp = info.LastWriteTimeUtc.Ticks.ToString() + ":" + info.Length.ToString();

            if (packFileHandles.TryGetValue(packPath, out Stream fs))
            {
                string oldStamp;
                if (packStamps.TryGetValue(packPath, out oldStamp) && oldStamp == stamp) return fs;
                try { fs.Dispose(); } catch (Exception) { }
                packFileHandles.Remove(packPath);
                packOffsetsCache.Remove(packPath);
            }

            fs = GameFile.Open(packPath);
            packFileHandles[packPath] = fs;
            packStamps[packPath] = stamp;
            return fs;
        }

        private static Dictionary<string, string> packStamps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Closes every cached .pack handle (the file is free for other programs right away).</summary>
        public static void ReleasePackHandles()
        {
            foreach (var kvp in packFileHandles)
            {
                try { kvp.Value.Dispose(); }
                catch (Exception) { }
            }
            packFileHandles.Clear();
            packOffsetsCache.Clear();
            packStamps.Clear();
        }

        /// <summary>
        /// GL texture of the image "index" of a .pack, -1 when there is none. The table of offsets is read once per pack and
        /// the file stays open (packFileHandles): only the image itself is read here.
        /// </summary>
        private static int LoadTextureFromPack(string packPath, int index)
        {
            Stream fs = GetOrOpenPackFile(packPath);

            if (!packOffsetsCache.TryGetValue(packPath, out List<uint> offsets))
            {
                fs.Position = 0;
                using (BinaryReader header = new BinaryReader(fs, System.Text.Encoding.UTF8, leaveOpen: true))
                {
                    uint packIdInFile = header.ReadUInt32();
                    uint amount = header.ReadUInt32();

                    offsets = new List<uint>((int)amount);
                    for (int i = 0; i < amount; i++)
                    {
                        offsets.Add(header.ReadUInt32());
                    }
                }

                packOffsetsCache[packPath] = offsets;
            }

            if (index < 0 || index >= offsets.Count || offsets[index] == 0)
            {
                return -1;
            }

            long start = offsets[index] + 16L; // after: length, FFFFFFFF, pack ID, type
            uint length = BitConverter.ToUInt32(GameFile.Read(fs, offsets[index], 4), 0);
            int id = DdsTexture.Load(fs, start, length, MaxTextureDimension);
            if (id > 0) return id;

            using (Bitmap bitmap = DecodeImage(GameFile.Read(fs, start, (int)length)))
            {
                return bitmap == null ? -1 : Texture.GetTextureIdGL(bitmap);
            }
        }

        /// <summary>TGA, or a DDS that is not DXT. Null when it cannot be read.</summary>
        private static Bitmap DecodeImage(byte[] image)
        {
            if (image.Length < 4) return null;
            uint magic = BitConverter.ToUInt32(image, 0);
            Bitmap bitmap = null;
            try
            {
                if (magic == 0x20534444) bitmap = DDSReaderSharp.ToBitmap(image); // "DDS "
                else if (magic == 0x00020000 || magic == 0x000A0000) bitmap = new TGASharpLib.TGA(image).ToBitmap(true);
            }
            catch (Exception) { } // damaged image: the next .pack can have it
            return Texture.DownscaleIfNeeded(bitmap, MaxTextureDimension);
        }

        internal static string FindDirectoryCaseInsensitive(string parentDir, string folderName)
        {
            if (parentDir != null && Directory.Exists(Path.Combine(parentDir, folderName))) { return Path.Combine(parentDir, folderName); }
            if (!Directory.Exists(parentDir)) { return null; }
            try
            {
                return Directory.GetDirectories(parentDir)
                    .FirstOrDefault(d => string.Equals(Path.GetFileName(d), folderName, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return null; }
        }

        internal static string FindFileCaseInsensitive(string parentDir, string fileName)
        {
            if (parentDir != null && File.Exists(Path.Combine(parentDir, fileName))) { return Path.Combine(parentDir, fileName); }
            if (!Directory.Exists(parentDir)) { return null; }
            try
            {
                return Directory.GetFiles(parentDir)
                    .FirstOrDefault(f => string.Equals(Path.GetFileName(f), fileName, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Limpa o cache de modelos/texturas (e libera os recursos do GL), e força
        /// reindexação do .ITM na próxima chamada a GetOrLoadModel. Deve ser chamado ao
        /// fechar o projeto ou trocar o diretório do jogo.
        /// </summary>
        public static void Clear()
        {
            BadLock.ClearModels(); // it uses the textures that are deleted here
            EmModels.Clear(); // and so do the enemies

            foreach (var kvp in cache)
            {
                try { kvp.Value.ClearGL(); }
                catch (Exception) { }
            }

            foreach (var kvp in textureCache)
            {
                if (kvp.Value >= 0)
                {
                    try { GL.DeleteTexture(kvp.Value); }
                    catch (Exception) { }
                }
            }

            cache.Clear();
            failedIds.Clear();
            textureCache.Clear();
            packOffsetsCache.Clear();

            foreach (var kvp in packFileHandles)
            {
                try { kvp.Value.Dispose(); }
                catch (Exception) { }
            }
            packFileHandles.Clear();
            index = null;
            indexedItmPath = null;

            // the GL textures deleted above are shared with the ETM models: drop them too.
            EtmModels.Clear();
        }
    }
}
