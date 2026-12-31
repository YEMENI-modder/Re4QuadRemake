using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.JSON;
using SimpleEndianBinaryIO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Responsavel por salvar/carregar o arquivo de projeto .re4qrp (RE4 Quad Remake Project)
    /// O arquivo guarda uma copia binaria completa de cada arquivo aberto no momento do save,
    /// alem de qual room estava selecionada, para restaurar a sessao inteira independente
    /// de qualquer edicao nao salva.
    /// </summary>
    public static class ProjectManager
    {
        // "RE4QRP" + versao do formato
        private static readonly byte[] Magic = { (byte)'R', (byte)'E', (byte)'4', (byte)'Q', (byte)'R', (byte)'P' };
        private const int FormatVersion = 1;

        public const string ProjectExtension = ".re4qrp";

        // Identificadores de bloco dentro do arquivo de projeto
        private enum BlockId : byte
        {
            Room = 0,
            ESL = 1,
            ETS = 2,
            ITA = 3,
            AEV = 4,
            DSE = 5,
            FSE = 6,
            SAR = 7,
            EAR = 8,
            EMI = 9,
            ESE = 10,
            LIT = 11,
            EFFBLOB = 12,
            Camera = 13,
            SMX = 14,
            SHD = 15,
            BLK = 16,
            SAT = 17,
            EAT = 18,
            SMD = 19,
            AVL = 20,
            CAM = 21,
            RTP = 22,
            OSD = 23,
            SLD = 24,
            ANM = 25,
            SideLoadingBanks = 26,
            MDT = 27,
        }

        internal static Func<bool> SideLoadingActive;
        internal static Action<BinaryWriter> WriteSideLoadingBanks;
        internal static Action<BinaryReader, long, bool> ReadSideLoadingBanks;

        public static void SaveProject(string path, Camera camera, bool filesOnly = false, ISet<string> includeFiles = null)
        {
            // an error in the middle must not destroy the project that is already there
            SafeFileWriter.Save(path, fs => WriteProject(fs, camera, filesOnly, includeFiles));
        }

        private static void WriteProject(FileStream fs, Camera camera, bool filesOnly, ISet<string> includeFiles)
        {
            using (BinaryWriter bw = new BinaryWriter(fs, System.Text.Encoding.UTF8, true))
            {
                bw.Write(Magic);
                bw.Write(FormatVersion);

                // Room
                if (!filesOnly && DataBase.SelectedRoom != null)
                {
                    WriteBlockHeader(bw, BlockId.Room, 0);
                    long roomLenPos = fs.Position - 4;
                    long roomBlockStart = fs.Position;
                    WriteString(bw, DataBase.SelectedRoom.GetRoomInfo.RoomKey);
                    bw.Write((byte)DataBase.SelectedRoom.ModelSource);
                    long roomBlockEnd = fs.Position;
                    fs.Position = roomLenPos;
                    bw.Write((int)(roomBlockEnd - roomBlockStart));
                    fs.Position = roomBlockEnd;
                }

                // Camera (posição, yaw e pitch atuais do viewport)
                if (camera != null)
                {
                    WriteBlockHeader(bw, BlockId.Camera, 0);
                    long camLenPos = fs.Position - 4;
                    long camBlockStart = fs.Position;
                    bw.Write(camera.Position.X);
                    bw.Write(camera.Position.Y);
                    bw.Write(camera.Position.Z);
                    bw.Write(camera.YawDegrees);
                    bw.Write(camera.PitchDegrees);
                    long camBlockEnd = fs.Position;
                    fs.Position = camLenPos;
                    bw.Write((int)(camBlockEnd - camBlockStart));
                    fs.Position = camBlockEnd;
                }

                bool bankWorkspace = SideLoadingActive?.Invoke() == true;
                if (bankWorkspace && IncludesFile(BlockId.SideLoadingBanks, includeFiles))
                {
                    WriteBlockHeader(bw, BlockId.SideLoadingBanks, 0);
                    long start = fs.Position;
                    WriteSideLoadingBanks(bw);
                    long end = fs.Position;
                    fs.Position = start - sizeof(int);
                    bw.Write(checked((int)(end - start)));
                    fs.Position = end;
                }

                if (!bankWorkspace && IncludesFile(BlockId.ESL, includeFiles)) WriteFileBlock(bw, BlockId.ESL, DataBase.FileESL != null, Globals.FilePathESL, null, w => FileManager.SaveFileESL(w));
                if (IncludesFile(BlockId.ETS, includeFiles)) WriteFileBlock(bw, BlockId.ETS, DataBase.FileETS != null, Globals.FilePathETS, DataBase.FileETS?.GetRe4Version, w => FileManager.SaveFileETS(w));
                if (!bankWorkspace && IncludesFile(BlockId.ITA, includeFiles)) WriteFileBlock(bw, BlockId.ITA, DataBase.FileITA != null, Globals.FilePathITA, DataBase.FileITA?.GetRe4Version, w => FileManager.SaveFileITA(w));
                if (!bankWorkspace && IncludesFile(BlockId.AEV, includeFiles)) WriteFileBlock(bw, BlockId.AEV, DataBase.FileAEV != null, Globals.FilePathAEV, DataBase.FileAEV?.GetRe4Version, w => FileManager.SaveFileAEV(w));
                if (IncludesFile(BlockId.DSE, includeFiles)) WriteFileBlock(bw, BlockId.DSE, DataBase.FileDSE != null, Globals.FilePathDSE, null, w => FileManager.SaveFileDSE(w));
                if (IncludesFile(BlockId.FSE, includeFiles)) WriteFileBlock(bw, BlockId.FSE, DataBase.FileFSE != null, Globals.FilePathFSE, null, w => FileManager.SaveFileFSE(w));
                if (IncludesFile(BlockId.SAR, includeFiles)) WriteFileBlock(bw, BlockId.SAR, DataBase.FileSAR != null, Globals.FilePathSAR, null, w => FileManager.SaveFileSAR(w));
                if (IncludesFile(BlockId.EAR, includeFiles)) WriteFileBlock(bw, BlockId.EAR, DataBase.FileEAR != null, Globals.FilePathEAR, null, w => FileManager.SaveFileEAR(w));
                if (IncludesFile(BlockId.EMI, includeFiles)) WriteFileBlock(bw, BlockId.EMI, DataBase.FileEMI != null, Globals.FilePathEMI, null, w => FileManager.SaveFileEMI(w));
                if (IncludesFile(BlockId.ESE, includeFiles)) WriteFileBlock(bw, BlockId.ESE, DataBase.FileESE != null, Globals.FilePathESE, null, w => FileManager.SaveFileESE(w));
                if (IncludesFile(BlockId.LIT, includeFiles)) WriteFileBlock(bw, BlockId.LIT, DataBase.FileLIT != null, Globals.FilePathLIT, null, w => FileManager.SaveFileLIT(w));
                if (IncludesFile(BlockId.SMX, includeFiles)) WriteFileBlock(bw, BlockId.SMX, DataBase.FileSMX != null, Globals.FilePathSMX, null, w => FileManager.SaveFileSMX(w));
                if (IncludesFile(BlockId.SHD, includeFiles)) WriteFileBlock(bw, BlockId.SHD, DataBase.FileSHD != null, Globals.FilePathSHD, null, w => FileManager.SaveFileSHD(w));
                if (IncludesFile(BlockId.SAT, includeFiles)) WriteFileBlock(bw, BlockId.SAT, DataBase.FileSAT != null, Globals.FilePathSAT, null, w => FileManager.SaveFileSAT(w));
                if (IncludesFile(BlockId.EAT, includeFiles)) WriteFileBlock(bw, BlockId.EAT, DataBase.FileEAT != null, Globals.FilePathEAT, null, w => FileManager.SaveFileEAT(w));
                if (IncludesFile(BlockId.BLK, includeFiles)) WriteFileBlock(bw, BlockId.BLK, DataBase.FileBLK != null, Globals.FilePathBLK, null, w => FileManager.SaveFileBLK(w));
                if (IncludesFile(BlockId.SMD, includeFiles)) WriteFileBlock(bw, BlockId.SMD, DataBase.FileSMD != null, Globals.FilePathSMD, null, w => FileManager.SaveFileSMD(w));
                if (IncludesFile(BlockId.AVL, includeFiles)) WriteFileBlock(bw, BlockId.AVL, DataBase.FileAVL != null, Globals.FilePathAVL, null, w => FileManager.SaveFileAVL(w));
                if (IncludesFile(BlockId.CAM, includeFiles)) WriteFileBlock(bw, BlockId.CAM, DataBase.FileCAM != null, Globals.FilePathCAM, null, w => FileManager.SaveFileCAM(w));
                if (IncludesFile(BlockId.RTP, includeFiles)) WriteFileBlock(bw, BlockId.RTP, DataBase.FileRTP != null, Globals.FilePathRTP, null, w => FileManager.SaveFileRTP(w));
                if (IncludesFile(BlockId.OSD, includeFiles)) WriteFileBlock(bw, BlockId.OSD, DataBase.FileOSD != null && DataBase.FileOSD.Lines.Count > 0, Globals.FilePathOSD, null, w => FileManager.SaveFileOSD(w));
                if (IncludesFile(BlockId.ANM, includeFiles)) WriteFileBlock(bw, BlockId.ANM, DataBase.FileANM != null && DataBase.FileANM.Lines.Count > 0, Globals.FilePathANM, null, w => FileManager.SaveFileANM(w));
                if (IncludesFile(BlockId.MDT, includeFiles)) WriteFileBlock(bw, BlockId.MDT, DataBase.FileMDT != null, Globals.FilePathMDT, null, w => FileManager.SaveFileMDT(w));
                if (IncludesFile(BlockId.SLD, includeFiles)) WriteFileBlock(bw, BlockId.SLD, DataBase.FileSLD != null && DataBase.FileSLD.Lines.Count > 0, Globals.FilePathSLD, null, w => FileManager.SaveFileSLD(w));

                if (DataBase.FileEFF != null && IncludesFile(BlockId.EFFBLOB, includeFiles))
                {
                    WriteBlockHeader(bw, BlockId.EFFBLOB, 0); // tamanho corrigido depois
                    long lenPos = fs.Position - 4;
                    long blockStart = fs.Position; // inclui path + byte de endian no tamanho do bloco
                    WriteString(bw, Globals.FilePathEFFBLOB ?? string.Empty);
                    bw.Write((byte)DataBase.FileEFF.Endian);
                    using (FileStream tmp = CreateTempFileStream(out string tmpPath))
                    {
                        FileManager.SaveFileEFFBLOB(tmp);
                        tmp.Flush();
                        tmp.Position = 0;
                        tmp.CopyTo(fs);
                        DeleteTempFile(tmpPath);
                    }
                    long blockEnd = fs.Position;
                    fs.Position = lenPos;
                    bw.Write((int)(blockEnd - blockStart));
                    fs.Position = blockEnd;
                }
            }
        }

        /// <param name="filesOnly">Used by the Clear undo: only the file blocks are (re)loaded - the room and camera blocks are skipped, so no room reload happens.</param>
        public static void LoadProject(string path, Camera camera, bool filesOnly = false, ISet<string> includeFiles = null)
        {
            using (FileStream fs = new FileInfo(path).OpenRead())
            using (BinaryReader br = new BinaryReader(fs))
            {
                byte[] magic = br.ReadBytes(Magic.Length);
                if (!magic.SequenceEqual(Magic))
                {
                    throw new InvalidDataException("Not a valid RE4QRP project file.");
                }
                int version = br.ReadInt32();

                while (fs.Position < fs.Length)
                {
                    BlockId id = (BlockId)br.ReadByte();
                    int length = br.ReadInt32();
                    long blockEnd = fs.Position + length;
                    if (length < 0 || blockEnd > fs.Length) throw new InvalidDataException(Lang.T("A RE4QRP block is truncated."));
                    if (includeFiles != null && !IncludesFile(id, includeFiles))
                    {
                        fs.Position = blockEnd;
                        continue;
                    }

                    switch (id)
                    {
                        case BlockId.SideLoadingBanks:
                            ReadSideLoadingBanks?.Invoke(br, blockEnd, includeFiles != null);
                            break;
                        case BlockId.Camera:
                            {
                                float posX = br.ReadSingle();
                                float posY = br.ReadSingle();
                                float posZ = br.ReadSingle();
                                float yaw = br.ReadSingle();
                                float pitch = br.ReadSingle();
                                if (camera != null)
                                {
                                    camera.SetToFlyMode();
                                    camera.Position = new OpenTK.Vector3(posX, posY, posZ);
                                    camera.YawDegrees = yaw;
                                    camera.PitchDegrees = pitch;
                                    camera.RefreshOrientation();
                                }
                                break;
                            }
                        case BlockId.Room:
                            {
                                if (filesOnly) break;
                                string roomKey = ReadString(br);

                                // backward-compat: older .re4qrp files don't have this byte at all
                                Enums.RoomModelLoadSource modelSource = Enums.RoomModelLoadSource.Xcar;
                                if (fs.Position < blockEnd)
                                {
                                    modelSource = (Enums.RoomModelLoadSource)br.ReadByte();
                                }

                                RoomInfo info = DataBase.RoomList.FirstOrDefault(r => r.RoomKey == roomKey);
                                if (info != null)
                                {
                                    if (DataBase.SelectedRoom != null)
                                    {
                                        DataBase.SelectedRoom.ClearGL();
                                        DataBase.SelectedRoom = null;
                                    }
                                    DataBase.SelectedRoom = new Room(info, modelSource);
                                }
                                break;
                            }
                        case BlockId.ESL:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathESL = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "ESL", (fi, fstream) => FileManager.LoadFileESL(fstream, fi));
                                break;
                            }
                        case BlockId.ETS:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathETS = string.IsNullOrEmpty(filePath) ? null : filePath;
                                Re4Version ver = (Re4Version)br.ReadByte();
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "ETS", (fi, fstream) =>
                                {
                                    if (ver == Re4Version.Classic) FileManager.LoadFileETS_Classic(fstream, fi);
                                    else FileManager.LoadFileETS_UHD(fstream, fi);
                                });
                                break;
                            }
                        case BlockId.ITA:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathITA = string.IsNullOrEmpty(filePath) ? null : filePath;
                                Re4Version ver = (Re4Version)br.ReadByte();
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "ITA", (fi, fstream) =>
                                {
                                    if (ver == Re4Version.Classic) FileManager.LoadFileITA_Classic(fstream, fi);
                                    else FileManager.LoadFileITA_UHD(fstream, fi);
                                });
                                break;
                            }
                        case BlockId.AEV:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathAEV = string.IsNullOrEmpty(filePath) ? null : filePath;
                                Re4Version ver = (Re4Version)br.ReadByte();
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "AEV", (fi, fstream) =>
                                {
                                    if (ver == Re4Version.Classic) FileManager.LoadFileAEV_Classic(fstream, fi);
                                    else FileManager.LoadFileAEV_UHD(fstream, fi);
                                });
                                break;
                            }
                        case BlockId.DSE:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathDSE = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "DSE", (fi, fstream) => FileManager.LoadFileDSE(fstream, fi));
                                break;
                            }
                        case BlockId.FSE:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathFSE = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "FSE", (fi, fstream) => FileManager.LoadFileFSE(fstream, fi));
                                break;
                            }
                        case BlockId.SAR:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathSAR = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "SAR", (fi, fstream) => FileManager.LoadFileSAR(fstream, fi));
                                break;
                            }
                        case BlockId.EAR:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathEAR = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "EAR", (fi, fstream) => FileManager.LoadFileEAR(fstream, fi));
                                break;
                            }
                        case BlockId.SHD:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathSHD = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "SHD", (fi, fstream) => FileManager.LoadFileSHD_UHD(fstream, fi));
                                break;
                            }
                        case BlockId.SAT:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathSAT = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "SAT", (fi, fstream) => FileManager.LoadFileSAT(fstream, fi));
                                break;
                            }
                        case BlockId.EAT:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathEAT = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "EAT", (fi, fstream) => FileManager.LoadFileEAT(fstream, fi));
                                break;
                            }
                        case BlockId.BLK:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathBLK = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "BLK", (fi, fstream) => FileManager.LoadFileBLK_UHD(fstream, fi));
                                break;
                            }
                        case BlockId.EMI:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathEMI = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "EMI", (fi, fstream) => FileManager.LoadFileEMI_UHD(fstream, fi));
                                break;
                            }
                        case BlockId.ESE:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathESE = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "ESE", (fi, fstream) => FileManager.LoadFileESE_UHD(fstream, fi));
                                break;
                            }
                        case BlockId.LIT:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathLIT = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "LIT", (fi, fstream) => FileManager.LoadFileLIT_UHD(fstream, fi));
                                break;
                            }
                        case BlockId.SMX:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathSMX = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "SMX", (fi, fstream) => FileManager.LoadFileSMX(fstream, fi));
                                break;
                            }
                        case BlockId.AVL:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathAVL = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "AVL", (fi, fstream) => FileManager.LoadFileAVL(fstream, fi));
                                break;
                            }
                        case BlockId.CAM:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathCAM = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "CAM", (fi, fstream) => FileManager.LoadFileCAM(fstream, fi));
                                break;
                            }
                        case BlockId.RTP:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathRTP = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "RTP", (fi, fstream) => FileManager.LoadFileRTP(fstream, fi));
                                break;
                            }
                        case BlockId.OSD:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathOSD = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "OSD", (fi, fstream) => FileManager.LoadFileOSD(fstream, fi));
                                break;
                            }
                        case BlockId.ANM:
                            {
                                if (SldPreview.IsHiddenType("ANM")) break;
                                string filePath = ReadString(br);
                                Globals.FilePathANM = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "ANM", (fi, fstream) => FileManager.LoadFileANM(fstream, fi));
                                break;
                            }
                        case BlockId.MDT:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathMDT = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "MDT", (fi, fstream) => FileManager.LoadFileMDT(fstream, fi));
                                break;
                            }
                        case BlockId.SLD:
                            {
                                if (!SldPreview.Unlocked) break;
                                string filePath = ReadString(br);
                                Globals.FilePathSLD = string.IsNullOrEmpty(filePath) ? null : filePath;
                                int dataLen = (int)(blockEnd - fs.Position);
                                LoadBytesIntoFile(br, dataLen, "SLD", (fi, fstream) => FileManager.LoadFileSLD(fstream, fi));
                                // the BIN / TPL are next to the original file, not next to the temporary one
                                SldPreview.LoadModelNextTo(Globals.FilePathSLD);
                                break;
                            }
                        case BlockId.SMD:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathSMD = string.IsNullOrEmpty(filePath) ? null : filePath;
                                LoadSmd(br.ReadBytes((int)(blockEnd - fs.Position)));
                                break;
                            }
                        case BlockId.EFFBLOB:
                            {
                                string filePath = ReadString(br);
                                Globals.FilePathEFFBLOB = string.IsNullOrEmpty(filePath) ? null : filePath;
                                Endianness endian = (Endianness)br.ReadByte();
                                int dataLen = (int)(blockEnd - fs.Position);
                                byte[] data = br.ReadBytes(dataLen);
                                using (FileStream tmp = CreateTempFileStreamFromBytes(data, out string tmpPath))
                                {
                                    FileManager.LoadFileEFFBLOB(tmp, endian);
                                    DeleteTempFile(tmpPath);
                                }
                                break;
                            }
                    }

                    // garante o alinhamento correto mesmo se algum bloco nao ler tudo
                    fs.Position = blockEnd;
                }
            }
        }

        private static string FileBlockName(BlockId id) => id == BlockId.EFFBLOB ? "EFF" : id.ToString();

        private static bool IncludesFile(BlockId id, ISet<string> names)
        {
            return names == null || names.Contains(FileBlockName(id));
        }

        public static string[] ListProjectFiles(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new BinaryReader(stream))
            {
                if (!reader.ReadBytes(Magic.Length).SequenceEqual(Magic) || reader.ReadInt32() != FormatVersion)
                    throw new InvalidDataException(Lang.T("Not a supported RE4QRP file."));

                var files = new List<string>();
                while (stream.Position < stream.Length)
                {
                    BlockId id = (BlockId)reader.ReadByte();
                    int length = reader.ReadInt32();
                    if (length < 0 || length > stream.Length - stream.Position) throw new InvalidDataException(Lang.T("A RE4QRP block is truncated."));
                    if (Enum.IsDefined(typeof(BlockId), id) && id != BlockId.Room && id != BlockId.Camera)
                        files.Add(FileBlockName(id));
                    stream.Position += length;
                }
                return files.Distinct().ToArray();
            }
        }

        private static void LoadSmd(byte[] data)
        {
            string path;
            using (FileStream copy = CreateTempFileStreamFromBytes(data, out path)) FileManager.LoadFileSMD(copy, new FileInfo(path));
            DeleteTempFile(path);
        }

        // ===== helpers =====

        private static void WriteBlockHeader(BinaryWriter bw, BlockId id, int length)
        {
            bw.Write((byte)id);
            bw.Write(length);
        }

        private static void WriteString(BinaryWriter bw, string value)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(value ?? string.Empty);
            bw.Write(bytes.Length);
            bw.Write(bytes);
        }

        private static string ReadString(BinaryReader br)
        {
            int len = br.ReadInt32();
            byte[] bytes = br.ReadBytes(len);
            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        private static void WriteFileBlock(BinaryWriter bw, BlockId id, bool present, string filePath, Re4Version? version, Action<FileStream> saveFunc)
        {
            if (!present) return;

            FileStream fs = (FileStream)bw.BaseStream;
            WriteBlockHeader(bw, id, 0);
            long lenPos = fs.Position - 4;
            long blockStart = fs.Position; // tudo a partir daqui conta para "length"

            WriteString(bw, filePath ?? string.Empty);

            if (version.HasValue)
            {
                bw.Write((byte)version.Value);
            }

            using (FileStream tmp = CreateTempFileStream(out string tmpPath))
            {
                saveFunc(tmp);
                tmp.Flush();
                tmp.Position = 0;
                tmp.CopyTo(fs);
                DeleteTempFile(tmpPath);
            }
            long blockEnd = fs.Position;

            fs.Position = lenPos;
            bw.Write((int)(blockEnd - blockStart));
            fs.Position = blockEnd;
        }

        private static void LoadBytesIntoFile(BinaryReader br, int length, string tag, Action<FileInfo, FileStream> loadFunc)
        {
            byte[] data = br.ReadBytes(length);
            using (FileStream tmp = CreateTempFileStreamFromBytes(data, out string tmpPath))
            {
                loadFunc(new FileInfo(tmpPath), tmp);
                DeleteTempFile(tmpPath);
            }
        }

        private static FileStream CreateTempFileStream(out string path)
        {
            path = Path.Combine(Path.GetTempPath(), "re4qrp_" + Guid.NewGuid().ToString("N") + ".tmp");
            return new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        }

        private static FileStream CreateTempFileStreamFromBytes(byte[] data, out string path)
        {
            path = Path.Combine(Path.GetTempPath(), "re4qrp_" + Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllBytes(path, data);
            return new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        private static void DeleteTempFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* ignore cleanup errors */ }
        }
    }
}
