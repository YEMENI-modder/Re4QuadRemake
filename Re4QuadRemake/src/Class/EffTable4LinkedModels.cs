using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using OpenTK.Graphics.OpenGL;
using SHARED_UHD_BIN.EXTRACT;
using SimpleEndianBinaryIO;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Gerencia o carregamento e cache dos modelos BIN/TPL que ficam dentro do próprio arquivo .EFF (Table 10),
    /// usados pela feature: "EFF Option -> Change model EFF linked with Table 4".
    /// O índice do modelo na Table 10 segue a ORDEM (EntryOrderID) da Table 4, e não o valor do Model ID.
    ///
    /// Textura: o TPL de cada modelo (mesmo índice do BIN) contém só metadados por entry
    /// (PackID, TextureID, width/height...) — sem pixels. Os pixels reais ficam em
    /// [GAME]\BIO4\ImagePackHD\{PackID:X8}.pack (ou .pack.lfs, convertido via Re4LfsConverter),
    /// dentro do qual a imagem de cada TPL entry é o elemento de índice TextureID (mesmo layout
    /// binário usado por ImagePackHDLoader.LoadPack). Cada material do BIN resolve sua textura
    /// via material.diffuse_map -> índice na N.tpl -> (PackID, TextureID) -> pack.
    /// </summary>
    public static class EffTable4LinkedModels
    {
        // As texturas mantêm a resolução original do ImagePackHD: NÃO há mais redução para 512 px
        // (Texture.DownscaleIfNeeded não é mais usado aqui).
        private const string ImagePackHDFolderName = "ImagePackHD";
        private const string Bio4FolderName = "BIO4";

        // cache: order (EntryOrderID da Table4) -> Model3D já carregado no GL
        private static Dictionary<int, Model3D> cache = new Dictionary<int, Model3D>();
        private static object cacheOwner;   // the File_EFFBLOB_Group the cache was built for

        // cache negativo: orders que já tentamos e falharam (arquivo ausente/inválido), para não tentar de novo toda hora
        private static HashSet<int> failedOrders = new HashSet<int>();

        // cache de texturas já subidas no GL: "{PackID:X8}/{TextureID:D4}" -> GL texture id.
        // Evita reabrir/redecodificar o mesmo .pack várias vezes entre modelos diferentes.
        private static Dictionary<string, int> textureCache = new Dictionary<string, int>();

        /// <summary>
        /// Another .EFF was opened (or it was cleared): the models and textures of the old one are not valid anymore.
        /// The effects of Show In Game use these textures too, so EffTextureLibrary calls this before it loads the new ones.
        /// </summary>
        internal static int Generation { get; private set; }

        internal static void CheckOwner()
        {
            if (object.ReferenceEquals(cacheOwner, DataBase.FileEFF)) return;
            cacheOwner = DataBase.FileEFF;
            Clear();
        }

        /// <summary>
        /// Retorna o Model3D correspondente à ordem informada da Table 4, carregando e
        /// colocando em cache se necessário. Retorna null se não for possível carregar
        /// (EFF não carregado, modelo ausente na Table 10, erro de leitura, etc).
        /// </summary>
        public static Model3D GetOrLoadModel(int order)
        {
            if (order < 0)
            {
                return null;
            }

            CheckOwner();

            if (cache.ContainsKey(order))
            {
                return cache[order];
            }

            if (failedOrders.Contains(order))
            {
                return null;
            }

            Model3D model = TryLoadModel(order);

            if (model != null)
            {
                cache.Add(order, model);
            }
            else
            {
                failedOrders.Add(order);
            }

            return model;
        }

        /// <summary>
        /// Procura, na Table 4 do EFF atualmente carregado, uma entry cujo Model ID seja
        /// igual ao TextureID informado (vindo de um EFF Effect Entry). Retorna a ORDEM
        /// (EntryOrderID) dessa entry da Table 4, ou -1 se não houver correspondência.
        /// </summary>
        public static int FindTable4OrderByModelID(ushort textureID)
        {
            if (DataBase.FileEFF == null || DataBase.FileEFF._Table4 == null)
            {
                return -1;
            }

            foreach (var kvp in DataBase.FileEFF._Table4.TableLines)
            {
                byte[] line = kvp.Value.Line;
                if (line == null || line.Length < 2)
                {
                    continue;
                }

                ushort modelID = EndianBitConverter.ToUInt16(line, 0x00, DataBase.FileEFF._Table4.Endian);

                if (modelID == textureID)
                {
                    return kvp.Value.OrderID;
                }
            }

            return -1;
        }

        /// <summary>
        /// Model3D from the BIN and TPL bytes of a model that lives inside an EFF (Table 10), used by the item auras (core EFF).
        /// Textures come from ImagePackHD exactly like the models of the "Effect Models" folder. null when it can not be loaded.
        /// </summary>
        internal static Model3D LoadFromBytes(byte[] binBytes, byte[] tplBytes, string modelKey)
        {
            try
            {
                if (binBytes == null || binBytes.Length == 0) return null;
                UhdBIN uhdBin;
                using (MemoryStream ms = new MemoryStream(binBytes))
                {
                    uhdBin = UhdBinDecoder.Decoder(ms, 0, out _, false);
                }
                if (uhdBin == null || uhdBin.Materials == null || uhdBin.Materials.Length == 0) return null;

                Dictionary<int, int> materialTextureIdGL = new Dictionary<int, int>();
                if (tplBytes != null && tplBytes.Length > 0)
                {
                    try
                    {
                        UhdTPL uhdTpl;
                        using (MemoryStream ms = new MemoryStream(tplBytes))
                        {
                            uhdTpl = UhdTplDecoder.Decoder(ms, 0, out _, false);
                        }
                        materialTextureIdGL = ResolveMaterialTexturesFromTpl(uhdBin, uhdTpl);
                    }
                    catch (Exception) { }
                }

                Model3D model = new Model3D(uhdBin, modelKey, materialTextureIdGL);
                return model.meshes.Count == 0 ? null : model;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Model3D TryLoadModel(int order)
        {
            // the models are inside the .EFF (Table 10): BIN + TPL of the model whose index is the order of the Table 4 entry
            File_EFFBLOB_Group eff = DataBase.FileEFF;
            if (eff == null || order < 0 || order >= eff.Table10Bin.Length || order >= eff.Table10Tpl.Length)
            {
                return null;
            }
            return LoadFromBytes(eff.Table10Bin[order], eff.Table10Tpl[order], "EFF_Table4LinkedModel_" + order);
        }

        private static Dictionary<int, int> ResolveMaterialTexturesFromTpl(UhdBIN uhdBin, UhdTPL uhdTpl)
        {
            Dictionary<int, int> result = new Dictionary<int, int>();
            if (uhdTpl == null || uhdTpl.TplArray == null) return result;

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

        /// <summary>
        /// Retorna o GL texture id da imagem (PackID, TextureID), carregando e subindo no GL (e
        /// colocando em cache) se necessário. Retorna -1 se o pack não existir/falhar, ou a
        /// imagem não existir dentro dele.
        /// </summary>
        internal static int GetOrLoadTextureIdGL(uint packID, uint textureID)
        {
            string cacheKey = packID.ToString("X8") + "/" + textureID.ToString("D4");
            if (textureCache.TryGetValue(cacheKey, out int cachedId))
            {
                return cachedId;
            }

            int result = -1;

            try
            {
                foreach (string packPath in PackFiles.All(packID))
                {
                    Bitmap bitmap;
                    try { bitmap = LoadImageFromPack(packPath, (int)textureID); }
                    catch (Exception) { continue; }
                    if (bitmap == null) continue;
                    result = Texture.GetTextureIdGL(bitmap);
                    bitmap.Dispose();
                    break;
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
        /// Lê a imagem de índice "index" dentro de um .pack (mesmo layout binário usado por
        /// ImagePackHDLoader.LoadPack: tabela de offsets uint32, cada entry é um pequeno header
        /// seguido de um DDS ou TGA).
        /// </summary>
        // cache: caminho do .pack -> tabela de offsets já lida (evita reler a tabela inteira
        // do zero a cada textura pedida do mesmo pack).
        private static Dictionary<string, List<uint>> packOffsetsCache = new Dictionary<string, List<uint>>(StringComparer.OrdinalIgnoreCase);

        // cache: caminho do .pack -> FileStream já aberto e mantido aberto (abrir/fechar tem
        // custo de I/O real por si só, além da leitura da tabela de offsets — ver ItmModels.cs
        // pra explicação completa de por que isso importa com muitos EFFs no mesmo pack).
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
        /// Lê a imagem de índice "index" dentro de um .pack (mesmo layout binário usado por
        /// ImagePackHDLoader.LoadPack: tabela de offsets uint32, cada entry é um pequeno header
        /// seguido de um DDS ou TGA). A tabela de offsets fica em cache (packOffsetsCache) e o
        /// arquivo é mantido aberto entre chamadas (packFileHandles) — só os bytes da imagem em
        /// si são lidos a cada chamada.
        /// </summary>
        private static Bitmap LoadImageFromPack(string packPath, int index)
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
                return null;
            }

            using (BinaryReader pack = new BinaryReader(fs, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                fs.Position = offsets[index];
                uint fileLength = pack.ReadUInt32();
                uint ff_ff_ff_ff = pack.ReadUInt32();
                uint packID_ = pack.ReadUInt32();
                uint type = pack.ReadUInt32();

                byte[] imageBytes = new byte[fileLength];
                imageBytes = GameFile.Read(fs, offsets[index] + 16L, (int)fileLength);

                if (imageBytes.Length < 4)
                {
                    return null;
                }

                uint magic = BitConverter.ToUInt32(imageBytes, 0);

                if (magic == 0x20534444) // "DDS "
                {
                    try { return DDSReaderSharp.ToBitmap(imageBytes); }
                    catch (Exception) { return null; }
                }
                else if (magic == 0x00020000 || magic == 0x000A0000) // TGA
                {
                    try
                    {
                        TGASharpLib.TGA tga = new TGASharpLib.TGA(imageBytes);
                        return tga.ToBitmap(true);
                    }
                    catch (Exception) { return null; }
                }

                return null;
            }
        }

        private static string FindDirectoryCaseInsensitive(string parentDir, string folderName)
        {
            if (!Directory.Exists(parentDir)) { return null; }
            try
            {
                return Directory.GetDirectories(parentDir)
                    .FirstOrDefault(d => string.Equals(Path.GetFileName(d), folderName, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return null; }
        }

        private static string FindFileCaseInsensitive(string parentDir, string fileName)
        {
            if (!Directory.Exists(parentDir)) { return null; }
            try
            {
                return Directory.GetFiles(parentDir)
                    .FirstOrDefault(f => string.Equals(Path.GetFileName(f), fileName, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Limpa o cache (e libera os recursos do GL). Deve ser chamado ao recarregar
        /// modelos, fechar o projeto, ou fechar o arquivo EFF.
        /// </summary>
        public static void Clear()
        {
            Generation++;
            foreach (var kvp in cache)
            {
                try
                {
                    kvp.Value.ClearGL();
                }
                catch (Exception)
                {
                }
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
            failedOrders.Clear();
            textureCache.Clear();
            packOffsetsCache.Clear();

            foreach (var kvp in packFileHandles)
            {
                try { kvp.Value.Dispose(); }
                catch (Exception) { }
            }
            packFileHandles.Clear();
        }
    }
}
