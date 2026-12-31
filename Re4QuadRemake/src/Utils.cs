using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Re4QuadExtremeEditor.src.JSON;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using System.IO;
using OpenTK;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Metodos uteis para serem usados;
    /// </summary>
    public static class Utils
    {
        public static void LogCrash(string context, Exception ex) => CrashLog.Write(context, ex);

        /// <summary>
        /// Extracts the room number/body from a RoomKey, keeping any trailing letters the real
        /// folder name has (e.g. "r100" -> "100", "R10e" -> "10e") - only strips a single leading
        /// "r"/"R" prefix. Room folders on disk aren't always purely numeric (R10e, R11b, ...),
        /// and digit-only extraction silently turned those into the wrong folder name, which is
        /// why file loading used to fail for every room whose folder name has a letter in it
        /// while purely-numeric rooms (R100) kept working by coincidence.
        /// </summary>
        public static string ExtractRoomNumber(string roomKey)
        {
            if (string.IsNullOrEmpty(roomKey)) { return null; }
            string trimmed = roomKey.Trim();
            if (trimmed.Length > 0 && (trimmed[0] == 'r' || trimmed[0] == 'R'))
            {
                trimmed = trimmed.Substring(1);
            }
            return trimmed.Length > 0 ? trimmed : null;
        }

        /// <summary>
        /// Case-insensitively finds a subdirectory of parentDir named exactly folderName, or null if not found.
        /// </summary>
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

        /// <summary>
        /// Resolves the on-disk path for a given NewAge file type (extension, no dot, e.g. "AEV", "ITA", "LIT")
        /// for the currently selected room, based on the DLL/patch version selected by the user.
        /// Returns null if the path/file could not be resolved.
        /// </summary>
        /// <param name="gameDirectory">Root folder of the RE4 UHD install (contains bin32\BIO4 or FILES\STAGE).</param>
        /// <param name="version">Which DLL layout to resolve paths for.</param>
        /// <param name="roomKey">RoomInfo.RoomKey of the selected room (e.g. "r100").</param>
        /// <param name="extension">File extension without the dot (e.g. "AEV", "ITA", "EAR").</param>
        /// <summary>
        /// SLD (Sliding System) files of a room: looks in SLIDE\RXXX (next to BIO4 or inside it), then
        /// BIO4\Data\RXXX and FILES\STAGE\RXXX, and returns the first *.SLD (0000.SLD preferred).
        /// </summary>
        public static string ResolveSldFilePath(string gameDirectory, string roomKey) { return ResolveRoomFileByExtension(gameDirectory, roomKey, "SLD"); }

        /// <summary>First *.ext found for the room in SLIDE\RXXX (SLD only), BIO4\Data\RXXX or FILES\STAGE\RXXX.</summary>
        public static string ResolveRoomFileByExtension(string gameDirectory, string roomKey, string ext)
        {
            if (string.IsNullOrEmpty(gameDirectory) || !Directory.Exists(gameDirectory)) { return null; }
            string roomNumber = ExtractRoomNumber(roomKey);
            if (roomNumber == null) { return null; }
            string roomFolderName = "R" + roomNumber;

            string bio4 = FindDirectoryCaseInsensitive(gameDirectory, "BIO4");
            string files = FindDirectoryCaseInsensitive(gameDirectory, "FILES");
            List<string> roots = new List<string>();
            foreach (string baseDir in new string[] { bio4, gameDirectory, files })
            {
                if (baseDir == null) { continue; }
                string slide = ext.Equals("SLD", StringComparison.OrdinalIgnoreCase) ? FindDirectoryCaseInsensitive(baseDir, "SLIDE") : null;
                if (slide != null) { roots.Add(slide); }
            }
            if (bio4 != null) { string d = FindDirectoryCaseInsensitive(bio4, "Data"); if (d != null) { roots.Add(d); } }
            if (files != null) { string st = FindDirectoryCaseInsensitive(files, "STAGE"); if (st != null) { roots.Add(st); } }

            foreach (string root in roots)
            {
                string roomDir = FindDirectoryCaseInsensitive(root, roomFolderName);
                if (roomDir == null) { continue; }
                try
                {
                    string match = Directory.GetFiles(roomDir)
                        .Where(f => Path.GetExtension(f).TrimStart('.').Equals(ext, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(f => f)
                        .FirstOrDefault();
                    if (match != null) { return match; }
                }
                catch (Exception) { }
            }
            return null;
        }

        public static string ResolveRoomFilePath(string gameDirectory, LoadRoomDllVersion version, string roomKey, string extension)
        {
            if (string.IsNullOrEmpty(gameDirectory) || !Directory.Exists(gameDirectory)) { return null; }

            string roomNumber = ExtractRoomNumber(roomKey);
            if (roomNumber == null) { return null; }

            string roomFolderName = "R" + roomNumber;

            if (version == LoadRoomDllVersion.Qingsheng)
            {
                string bio4 = FindDirectoryCaseInsensitive(gameDirectory, "BIO4");
                if (bio4 == null) { return null; }
                string data = FindDirectoryCaseInsensitive(bio4, "Data");
                if (data == null) { return null; }
                string roomDir = FindDirectoryCaseInsensitive(data, roomFolderName);
                if (roomDir == null) { return null; }

                string filePath = Path.Combine(roomDir, "0000." + extension);
                return File.Exists(filePath) ? filePath : null;
            }
            else if (version == LoadRoomDllVersion.Raz0r)
            {
                string filesDir = FindDirectoryCaseInsensitive(gameDirectory, "FILES");
                if (filesDir == null) { return null; }
                string stageDir = FindDirectoryCaseInsensitive(filesDir, "STAGE");
                if (stageDir == null) { return null; }
                string roomDir = FindDirectoryCaseInsensitive(stageDir, roomFolderName);
                if (roomDir == null) { return null; }

                string filePath = Path.Combine(roomDir, "0000." + extension);
                return File.Exists(filePath) ? filePath : null;
            }
            else if (version == LoadRoomDllVersion.SideLoadPlayer7z)
            {
                // BIO4\SideLoad\Room\rXXX\ : 0000.ext preferred, otherwise the first file with that extension
                string bio4 = FindDirectoryCaseInsensitive(gameDirectory, "BIO4");
                if (bio4 == null) { return null; }
                string sideLoad = FindDirectoryCaseInsensitive(bio4, "SideLoad");
                if (sideLoad == null) { return null; }
                string roomParent = FindDirectoryCaseInsensitive(sideLoad, "Room");
                if (roomParent == null) { return null; }
                string roomDir = FindDirectoryCaseInsensitive(roomParent, roomFolderName);
                if (roomDir == null) { return null; }

                string filePath = Path.Combine(roomDir, "0000." + extension);
                if (File.Exists(filePath)) { return filePath; }
                try
                {
                    return Directory.GetFiles(roomDir)
                        .Where(f => Path.GetExtension(f).TrimStart('.').Equals(extension, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(f => f)
                        .FirstOrDefault();
                }
                catch (Exception) { return null; }
            }
            else // WithoutAnyDLL
            {
                string bio4 = FindDirectoryCaseInsensitive(gameDirectory, "BIO4");
                if (bio4 == null) { return null; }

                string stFolderName = "St" + roomNumber[0];
                string stDir = FindDirectoryCaseInsensitive(bio4, stFolderName);
                if (stDir == null) { return null; }
                string roomDir = FindDirectoryCaseInsensitive(stDir, roomFolderName);
                if (roomDir == null) { return null; }

                try
                {
                    // filename is unpredictable in this layout; find the first file matching the extension
                    string match = Directory.GetFiles(roomDir)
                        .Where(f => Path.GetExtension(f).TrimStart('.').Equals(extension, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(f => f)
                        .FirstOrDefault();
                    return match;
                }
                catch (Exception) { return null; }
            }
        }

        /// <summary>Text of one Light Mask value (LIT Light Entry +0x03), see ListBoxProperty.LightMaskList.</summary>
        private static string LightMaskText(byte mask)
        {
            if ((mask & 0x80) != 0)
            {
                // bit 0x80 does not select any model: same result as the value without it
                return LightMaskText((byte)(mask & 0x7F)) + " " + Lang.T("(same as {0})", (mask & 0x7F).ToString("X2"));
            }

            bool leon = (mask & 0x01) != 0;
            bool enemies = (mask & 0x02) != 0;
            bool unknown = (mask & 0x0C) != 0;
            int stage = (mask >> 4) & 0x03;   // 1 SEE, 2 ITM, 3 SEIE
            bool ashley = (mask & 0x40) != 0;

            if (mask == 0x00) return Lang.T("Nothing");
            if (mask == 0x10) return Lang.T("Stage + ETM + 3D Effects (SEE)");
            if (mask == 0x20) return Lang.T("ITM models");
            if (mask == 0x30) return Lang.T("Stage + ETM + ITM + 3D Effects (SEIE)");

            List<string> parts = new List<string>();
            if (stage == 1) parts.Add("SEE");
            else if (stage == 2) parts.Add("ITM");
            else if (stage == 3) parts.Add("SEIE");
            if (ashley) parts.Add(Lang.T("Ashley"));
            if (leon) parts.Add(Lang.T("Leon"));
            if (enemies) parts.Add(Lang.T("enemies"));
            if (!leon && !enemies && unknown) parts.Add("?");
            return string.Join(" + ", parts);
        }

        /// <summary>
        /// define as configs padrões 
        /// </summary>
        /// <returns></returns>
        public static Configs GetDefaultConfigs()
        {
            Configs configs = new Configs();
            configs.xfileDiretory = "";
            configs.xscrDiretory = "";
            configs.DirectoryUHDRE4 = "";
            configs.SkyColor = Color.FromArgb(22, 22, 22);
            configs.Name = SldPreview.DefaultName;
            configs.GizmoSize = Class.Gizmo.DefaultSizePercent;
            configs.SaveShowOptions = true;
            configs.ShowOptionsState = new System.Collections.Generic.Dictionary<string, bool>();

            // colocar novas configurões aqui;
            configs.FrationalAmount = 9;
            configs.FrationalSymbol = ConfigFrationalSymbol.AcceptsCommaAndPeriod_OutputPeriod;

            configs.ItemDisableRotationAll = false;
            configs.ItemDisableRotationIfXorYorZequalZero = false;
            configs.ItemDisableRotationIfZisNotGreaterThanZero = true;
            configs.ItemRotationOrder = ObjRotationOrder.RotationXY;
            configs.ItemRotationCalculationMultiplier = 1;
            configs.ItemRotationCalculationDivider = 1;

            configs.LoadModelIta = LoadModelItaMode.Xfile;
            configs.LoadModelEts = LoadModelEtsMode.Xfile;
            configs.LoadModelEnemyBin = false;
            configs.KeepOriginalImageResolution = false;

            configs.ForceUseOldOpenGL = false;
            configs.ForceUseModernOpenGL = false;

            configs.DarkMode = true;
            // 0 = Unlimited (VSync-paced, with RenderLoop_Idle's 240fps safety cap) - see
            // Globals.TargetFPS's own doc comment. Previously this field held a soft "no
            // practical cap" placeholder (999) that nothing actually read every frame; now that
            // RenderLoop_Idle reads it directly, 0 is the real default rather than a sentinel.
            configs.TargetFPS = 0;
            configs.PerformanceMonitorEnabled = false;
            configs.HideMoveCameraPage = false;
            configs.PanelSide = PanelSide.Left;
            configs.EditMapMode = false;
            configs.LastDirectory = null;
            configs.LastDirectoryESL = null;
            configs.LastDirectoryETS = null;
            configs.LastDirectoryITA = null;
            configs.LastDirectoryAEV = null;
            configs.LastDirectoryDSE = null;
            configs.LastDirectoryFSE = null;
            configs.LastDirectorySAR = null;
            configs.LastDirectoryEAR = null;
            configs.LastDirectoryEMI = null;
            configs.LastDirectoryAVL = null;
            configs.LastDirectorySMX = null;
            configs.LastDirectoryCAM = null;
            configs.LastDirectoryRTP = null;
            configs.LastDirectoryESE = null;
            configs.LastDirectoryLIT = null;
            configs.LastDirectoryEFFBLOB = null;

            return configs;
        }

        /// <summary>
        /// Reads ONLY the saved config early (before any form's InitializeComponent) so
        /// Globals.BackupConfigs.LangID is already known when the Designer code builds its fonts
        /// through AppFonts.Inter / AppFonts.JetBrainsMono (Arabic mode) and when ArabicFont checks
        /// ShouldApply(). Without this, MainForm.InitializeComponent (which also builds
        /// CameraMoveControl / ObjectMoveControl) ran while BackupConfigs was still null, so those
        /// controls got Inter / JetBrains Mono, which have no Arabic glyphs (empty rectangles).
        /// StartLoadConfigs later replaces this object with the full config as before.
        /// </summary>
        public static void PreloadConfigsForFonts()
        {
            try
            {
                if (Globals.BackupConfigs == null && File.Exists(Consts.ConfigsFileDiretory))
                {
                    Globals.BackupConfigs = ConfigsFile.parseConfigs(Consts.ConfigsFileDiretory);
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// metodo que tem como função carregar as cofigurações ao carregar;
        /// </summary>
        public static void StartLoadConfigs() 
        {
            if (File.Exists(Consts.ConfigsFileDiretory))
            {
                Configs configs = GetDefaultConfigs();
                // para caso o arquivo não consiga ser lido
                try { configs = ConfigsFile.parseConfigs(Consts.ConfigsFileDiretory); } catch (Exception) { }
              
                Globals.BackupConfigs = configs;
                Globals.xfileDiretory = configs.xfileDiretory;
                Globals.xscrDiretory = configs.xscrDiretory;
                Globals.DirectoryUHDRE4 = configs.DirectoryUHDRE4;
                Globals.SkyColor = configs.SkyColor;
                Class.Gizmo.SizePercent = configs.GizmoSize;

                // colocar novas configurões aqui;
                Globals.FrationalAmount = configs.FrationalAmount;
                Globals.FrationalSymbol = configs.FrationalSymbol;

                Globals.ItemDisableRotationAll = configs.ItemDisableRotationAll;
                Globals.ItemDisableRotationIfXorYorZequalZero = configs.ItemDisableRotationIfXorYorZequalZero;
                Globals.ItemDisableRotationIfZisNotGreaterThanZero = configs.ItemDisableRotationIfZisNotGreaterThanZero;
                Globals.ItemRotationOrder = configs.ItemRotationOrder;
                Globals.ItemRotationCalculationMultiplier = configs.ItemRotationCalculationMultiplier;
                Globals.ItemRotationCalculationDivider = configs.ItemRotationCalculationDivider;
                Globals.LoadModelIta = configs.LoadModelIta;
                Globals.LoadModelEts = configs.LoadModelEts;
                Globals.LoadModelEnemyBin = configs.LoadModelEnemyBin;
                Globals.KeepOriginalImageResolution = configs.KeepOriginalImageResolution;

                Globals.DarkMode = configs.DarkMode;
                Globals.PinkTheme = configs.PinkTheme;
                // older versions could save the sky of another theme
                Globals.SkyColor = configs.SkyColor = DarkMode.SkyFor(!Globals.DarkMode ? 1 : Globals.PinkTheme ? 2 : 0, configs.SkyColor);
                // 0 is a valid, meaningful value now (Unlimited) - not a "missing setting"
                // sentinel, so it's read as-is instead of being coerced to 999 the way it used
                // to be. Only guard against a genuinely negative/corrupt stored value.
                Globals.TargetFPS = configs.TargetFPS >= 0 ? configs.TargetFPS : 0;
                Globals.PerformanceMonitorEnabled = configs.PerformanceMonitorEnabled;
                Globals.HideMoveCameraPage = configs.HideMoveCameraPage;
                Globals.AutoMoveToObjectOnTreeSelect = configs.AutoMoveToObjectOnTreeSelect;
                Globals.SelectWithLeftClick = configs.SelectWithLeftClick;
                Globals.SaveShowOptions = configs.SaveShowOptions;
                Globals.WelcomeShown = configs.WelcomeShown;
                Globals.PanelSide = configs.PanelSide;
                Globals.EditMapMode = configs.EditMapMode && Globals.EditMapModeAvailable;
                Globals.LastDirectory = configs.LastDirectory;
                Globals.LastDirectoryESL = configs.LastDirectoryESL;
                Globals.LastDirectoryETS = configs.LastDirectoryETS;
                Globals.LastDirectoryITA = configs.LastDirectoryITA;
                Globals.LastDirectoryAEV = configs.LastDirectoryAEV;
                Globals.LastDirectoryDSE = configs.LastDirectoryDSE;
                Globals.LastDirectoryFSE = configs.LastDirectoryFSE;
                Globals.LastDirectorySAR = configs.LastDirectorySAR;
                Globals.LastDirectoryEAR = configs.LastDirectoryEAR;
                Globals.LastDirectoryEMI = configs.LastDirectoryEMI;
                Globals.LastDirectoryAVL = configs.LastDirectoryAVL;
                Globals.LastDirectorySMX = configs.LastDirectorySMX;
                Globals.LastDirectoryCAM = configs.LastDirectoryCAM;
                Globals.LastDirectoryRTP = configs.LastDirectoryRTP;
                Globals.LastDirectoryESE = configs.LastDirectoryESE;
                Globals.LastDirectoryLIT = configs.LastDirectoryLIT;
                Globals.LastDirectoryEFFBLOB = configs.LastDirectoryEFFBLOB;
                Globals.LastProjectPath = configs.LastProjectPath;
            }
            else 
            {
                if (!Directory.Exists(Consts.dataDiretory))
                {
                    Directory.CreateDirectory(Consts.dataDiretory);
                }

                // para caso o arquivo não consiga ser gravado
                try { ConfigsFile.writeConfigsFile(Consts.ConfigsFileDiretory, GetDefaultConfigs()); } catch (Exception) { } 

                Configs defaultConfigs = GetDefaultConfigs();
                Globals.BackupConfigs = defaultConfigs;

                // First run (no configs file yet): apply the same defaults we just wrote to
                // disk. Previously this branch only set Globals.BackupConfigs, so on a brand
                // new install Globals.DarkMode/TargetFPS kept the field initializers in
                // Globals.cs (false/60) instead of GetDefaultConfigs()'s values (true/144),
                // even though the freshly written config file already had the right values.
                Globals.xfileDiretory = defaultConfigs.xfileDiretory;
                Globals.xscrDiretory = defaultConfigs.xscrDiretory;
                Globals.DirectoryUHDRE4 = defaultConfigs.DirectoryUHDRE4;
                Globals.SkyColor = defaultConfigs.SkyColor;
                Class.Gizmo.SizePercent = defaultConfigs.GizmoSize;

                Globals.FrationalAmount = defaultConfigs.FrationalAmount;
                Globals.FrationalSymbol = defaultConfigs.FrationalSymbol;

                Globals.ItemDisableRotationAll = defaultConfigs.ItemDisableRotationAll;
                Globals.ItemDisableRotationIfXorYorZequalZero = defaultConfigs.ItemDisableRotationIfXorYorZequalZero;
                Globals.ItemDisableRotationIfZisNotGreaterThanZero = defaultConfigs.ItemDisableRotationIfZisNotGreaterThanZero;
                Globals.ItemRotationOrder = defaultConfigs.ItemRotationOrder;
                Globals.ItemRotationCalculationMultiplier = defaultConfigs.ItemRotationCalculationMultiplier;
                Globals.ItemRotationCalculationDivider = defaultConfigs.ItemRotationCalculationDivider;
                Globals.LoadModelIta = defaultConfigs.LoadModelIta;
                Globals.LoadModelEts = defaultConfigs.LoadModelEts;
                Globals.LoadModelEnemyBin = defaultConfigs.LoadModelEnemyBin;
                Globals.KeepOriginalImageResolution = defaultConfigs.KeepOriginalImageResolution;

                Globals.DarkMode = defaultConfigs.DarkMode;
                Globals.TargetFPS = defaultConfigs.TargetFPS >= 0 ? defaultConfigs.TargetFPS : 0;
                Globals.PerformanceMonitorEnabled = defaultConfigs.PerformanceMonitorEnabled;
                Globals.HideMoveCameraPage = defaultConfigs.HideMoveCameraPage;
                Globals.AutoMoveToObjectOnTreeSelect = defaultConfigs.AutoMoveToObjectOnTreeSelect;
                Globals.SelectWithLeftClick = defaultConfigs.SelectWithLeftClick;
                Globals.SaveShowOptions = defaultConfigs.SaveShowOptions;
                Globals.WelcomeShown = defaultConfigs.WelcomeShown; // false on brand new install -> wizard will show
                Globals.PanelSide = defaultConfigs.PanelSide;
                Globals.LastDirectory = defaultConfigs.LastDirectory;
                Globals.LastDirectoryESL = defaultConfigs.LastDirectoryESL;
                Globals.LastDirectoryETS = defaultConfigs.LastDirectoryETS;
                Globals.LastDirectoryITA = defaultConfigs.LastDirectoryITA;
                Globals.LastDirectoryAEV = defaultConfigs.LastDirectoryAEV;
                Globals.LastDirectoryDSE = defaultConfigs.LastDirectoryDSE;
                Globals.LastDirectoryFSE = defaultConfigs.LastDirectoryFSE;
                Globals.LastDirectorySAR = defaultConfigs.LastDirectorySAR;
                Globals.LastDirectoryEAR = defaultConfigs.LastDirectoryEAR;
                Globals.LastDirectoryEMI = defaultConfigs.LastDirectoryEMI;
                Globals.LastDirectoryAVL = defaultConfigs.LastDirectoryAVL;
                Globals.LastDirectorySMX = defaultConfigs.LastDirectorySMX;
                Globals.LastDirectoryCAM = defaultConfigs.LastDirectoryCAM;
                Globals.LastDirectoryRTP = defaultConfigs.LastDirectoryRTP;
                Globals.LastDirectoryESE = defaultConfigs.LastDirectoryESE;
                Globals.LastDirectoryLIT = defaultConfigs.LastDirectoryLIT;
                Globals.LastDirectoryEFFBLOB = defaultConfigs.LastDirectoryEFFBLOB;
            }
        
        }


        /// <summary>
        /// carrega a lista de Room ao iniciar o programa
        /// </summary>
        public static void StartLoadRoomInfoList()
        {
            try
            {
                DataBase.RoomList.Clear();
                DataBase.RoomList = RoomInfoFile.parseRoomList(Consts.RoomListFileDiretory);
            }
            catch (Exception ex)
            {
                LogCrash("StartLoadRoomInfoList", ex);
            }
        }

        /// <summary>
        /// carrega os shader ao iniciar o programa
        /// </summary>
        public static void StartLoadShader() 
        {
            DataBase.ShaderRoom = new Class.Shaders.Shader(Encoding.UTF8.GetString(Properties.Resources.RoomShaderVert), Encoding.UTF8.GetString(Properties.Resources.RoomShaderFrag));
            DataBase.ShaderRoom.Use();
            DataBase.ShaderRoom.SetInt("texture0", 0);
            DataBase.ShaderRoom.SetInt("texture1", 1);
            // EnableAlphaChannel is intentionally NOT set here: it's only ever toggled inside
            // Room.Render() right before drawing each mesh (same as NewAge's RoomSelectedObj.cs,
            // which only touches this uniform during actual rendering, never at shader init).
            // Some GLSL compilers optimize this uniform out of the program entirely until it's
            // reached by a code path exercised at runtime, so setting it here during startup
            // was hitting a KeyNotFoundException before any Room even existed.

            DataBase.ShaderObjs = new Class.Shaders.Shader(Encoding.UTF8.GetString(Properties.Resources.ObjShaderVert), Encoding.UTF8.GetString(Properties.Resources.ObjShaderFrag));
            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetInt("texture0", 0);

            DataBase.ShaderBoundingBox = new Class.Shaders.Shader(Encoding.UTF8.GetString(Properties.Resources.BoundingBoxShaderVert), Encoding.UTF8.GetString(Properties.Resources.BoundingBoxShaderFrag));
            DataBase.ShaderBoundingBox.Use();
        }

        /// <summary>
        /// não carrega shader, usa oldGL, codigo adaptado
        /// </summary>
        public static void StartLoadNoShader_OldGL()
        {
            DataBase.ShaderRoom = new Class.Shaders.NoShaderRoom();
            DataBase.ShaderObjs = new Class.Shaders.NoShaderObjs();
            DataBase.ShaderBoundingBox = new Class.Shaders.NoShaderBoundingBox();
        }


        /// <summary>
        /// carrega os modelos 3d dos objetos ao iniciar o programa
        /// </summary>
        public static void StartLoadObjsModels()
        {
            DataBase.InternalModels = new ModelGroup(Consts.InternalModelGroupName, Consts.InternalModelsJsonFilesDiretory, Consts.InternalModelsListFileDiretory, Directory.GetCurrentDirectory() + "\\");
            DataBase.ItemsModels = new ModelGroup(Consts.ItemsModelGroupName, Consts.ItemsModelsJsonFilesDiretory, Consts.ItemsModelsListFileDiretory, Globals.xfileDiretory);
            DataBase.EtcModels = new ModelGroup(Consts.EtcModelGroupName, Consts.EtcModelsJsonFilesDiretory, Consts.EtcModelsListFileDiretory, Globals.xfileDiretory);
            DataBase.EnemiesModels = new ModelGroup(Consts.EnemiesModelGroupName, Consts.EnemiesModelsJsonFilesDiretory, Consts.EnemiesModelsListFileDiretory, Globals.xfileDiretory);           
            //int finish = 0;
        }


        /// <summary>
        /// carrega as lista de ObjInfo ao iniciar o programa
        /// </summary>
        public static void StartLoadObjsInfoLists() 
        {
            DataBase.ItemsIDs = new Dictionary<ushort, ObjInfo>();
            DataBase.EtcModelIDs = new Dictionary<ushort, ObjInfo>();
            DataBase.EnemiesIDs = new Dictionary<ushort, ObjInfo>();
            try { DataBase.ItemsIDs = ObjInfoFile.parseObjInfoList(Consts.ItemsObjInfoListFileDiretory); } catch (Exception){}
            try { DataBase.EtcModelIDs = ObjInfoFile.parseObjInfoList(Consts.EtcModelObjInfoListFileDiretory); } catch (Exception){}
            try { DataBase.EnemiesIDs = ObjInfoFile.parseObjInfoList(Consts.EnemiesObjInfoListFileDiretory); } catch (Exception){}
        }

        /// <summary>
        /// na lista de enimigos os ids vão de 0x00 a 0x4F, depois disso se repete a ordem dos inimigos, porem eles não emitem som
        /// </summary>
        public static void StartEnemyExtraSegmentList() 
        {
            if (Globals.CreateEnemyExtraSegmentList)
            {
                // segund ExtraSegment
                for (ushort i = 0; i < 0x50; i++)
                {
                    ushort originalId = (ushort)(i * 0x100);

                    var list = (from obj in DataBase.EnemiesIDs
                                where obj.Key >= originalId && obj.Key <= (originalId + 0xFF)
                                select obj.Key).ToArray();

                    if (list.Length != 0)
                    {
                        foreach (var Key in list)
                        {
                            ushort newId = (ushort)(Key + 0x5000);
                            ObjInfo obj;
                            if (!DataBase.EnemiesIDs.ContainsKey(newId) && DataBase.EnemiesIDs.TryGetValue(Key, out obj))
                            {
                                ObjInfo newObj = new ObjInfo(newId,
                                    obj.ModelKey,
                                    obj.UseInternalModel,
                                    obj.Name + " " + Lang.GetText(eLang.EnemyExtraSegmentSegund),
                                    obj.Description + " " + Lang.GetText(eLang.EnemyExtraSegmentSegund) + " " + Lang.GetText(eLang.EnemyExtraSegmentNoSound));
                                DataBase.EnemiesIDs.Add(newId, newObj);
                            }

                        }
                    }
                }

                //third ExtraSegment
                for (ushort i = 0; i < 0x50; i++)
                {
                    ushort originalId = (ushort)(i * 0x100);

                    var list = (from obj in DataBase.EnemiesIDs
                                where obj.Key >= originalId && obj.Key <= (originalId + 0xFF)
                                select obj.Key).ToArray();

                    if (list.Length != 0)
                    {
                        foreach (var Key in list)
                        {
                            ushort newId = (ushort)(Key + 0xA000);
                            ObjInfo obj;
                            if (!DataBase.EnemiesIDs.ContainsKey(newId) && DataBase.EnemiesIDs.TryGetValue(Key, out obj))
                            {
                                ObjInfo newObj = new ObjInfo(newId,
                                    obj.ModelKey,
                                    obj.UseInternalModel,
                                    obj.Name + " " + Lang.GetText(eLang.EnemyExtraSegmentThird),
                                    obj.Description + " " + Lang.GetText(eLang.EnemyExtraSegmentThird) + " " + Lang.GetText(eLang.EnemyExtraSegmentNoSound));
                                DataBase.EnemiesIDs.Add(newId, newObj);
                            }

                        }
                    }
                }

            }
        
        }


        /// <summary>
        /// carrega a lista de PromptMessage, em  ListBoxProperty.PromptMessageList
        /// </summary>
        public static void StartLoadPromptMessageList() 
        {
            try
            {
                ListBoxProperty.PromptMessageList = PromptMessageListFile.parsePromptMessageList(Consts.PromptMessageListFileDiretory);
            }
            catch (Exception)
            {
                ListBoxProperty.PromptMessageList = new Dictionary<byte, ByteObjForListBox>();
            }
           
        }

        /// <summary>
        /// prenche ListBoxProperty
        /// </summary>
        public static void StartSetListBoxsProperty()
        {
            //ListBoxProperty.FloatTypeLis
            Dictionary<bool, BoolObjForListBox> FloatType = new Dictionary<bool, BoolObjForListBox>();
            FloatType.Add(false, new BoolObjForListBox(false, Lang.GetAttributeText(aLang.ListBoxFloatTypeDisable)));
            FloatType.Add(true, new BoolObjForListBox(true, Lang.GetAttributeText(aLang.ListBoxFloatTypeEnable)));
            ListBoxProperty.FloatTypeList = FloatType;


            //ListBoxProperty.EnemyEnableList
            Dictionary<byte, ByteObjForListBox> Enable = new Dictionary<byte, ByteObjForListBox>();
            Enable.Add(0x00, new ByteObjForListBox(0x00, "00: " + Lang.GetAttributeText(aLang.ListBoxDisable)));
            Enable.Add(0x01, new ByteObjForListBox(0x01, "01: " + Lang.GetAttributeText(aLang.ListBoxEnable)));
            Enable.Add(0x40, new ByteObjForListBox(0x40, "40: " + Lang.GetAttributeText(aLang.ListBoxDisableSpeedActivated)));
            Enable.Add(0x41, new ByteObjForListBox(0x41, "41: " + Lang.GetAttributeText(aLang.ListBoxEnableSpeedActivated)));
            Enable.Add(0x20, new ByteObjForListBox(0x20, Lang.T("20: Delayed - Marked AEV Group (0A)")));
            Enable.Add(0x60, new ByteObjForListBox(0x60, Lang.T("60: Delayed - Marked AEV Group (0A), Speed/Scale")));
            ListBoxProperty.EnemyEnableList = Enable.OrderBy(pair => pair.Key).ToDictionary(pair => pair.Key, pair => pair.Value);


            //ListBoxProperty.SpecialZoneCategoryList
            Dictionary<byte, ByteObjForListBox> SpecialZoneCategory = new Dictionary<byte, ByteObjForListBox>();
            SpecialZoneCategory.Add(0x00, new ByteObjForListBox(0x00, "00: " + Lang.GetAttributeText(aLang.ListBoxSpecialZoneCategory00)));
            SpecialZoneCategory.Add(0x01, new ByteObjForListBox(0x01, "01: " + Lang.GetAttributeText(aLang.ListBoxSpecialZoneCategory01)));
            SpecialZoneCategory.Add(0x02, new ByteObjForListBox(0x02, "02: " + Lang.GetAttributeText(aLang.ListBoxSpecialZoneCategory02)));
            ListBoxProperty.SpecialZoneCategoryList = SpecialZoneCategory;

            //ListBoxProperty.Ref
            //TypeList
            Dictionary<byte, ByteObjForListBox> RefInteractionTypeList = new Dictionary<byte, ByteObjForListBox>();
            RefInteractionTypeList.Add(0x00, new ByteObjForListBox(0x00, "00: " + Lang.GetAttributeText(aLang.ListBoxRefInteractionType00)));
            RefInteractionTypeList.Add(0x01, new ByteObjForListBox(0x01, "01: " + Lang.GetAttributeText(aLang.ListBoxRefInteractionType01Enemy)));
            RefInteractionTypeList.Add(0x02, new ByteObjForListBox(0x02, "02: " + Lang.GetAttributeText(aLang.ListBoxRefInteractionType02EtcModel)));
            RefInteractionTypeList.Add(0x03, new ByteObjForListBox(0x03, "03: " + Lang.GetAttributeText(aLang.ListBoxRefInteractionType03TakeIdFromESL)));
            ListBoxProperty.RefInteractionTypeList = RefInteractionTypeList;


            //ListBoxProperty.ItemAuraTypeList
            Dictionary<ushort, UshortObjForListBox> ItemAuraType = new Dictionary<ushort, UshortObjForListBox>();
            ItemAuraType.Add(0x00, new UshortObjForListBox(0x00, "00: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType00)));
            ItemAuraType.Add(0x01, new UshortObjForListBox(0x01, "01: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType01)));
            ItemAuraType.Add(0x02, new UshortObjForListBox(0x02, "02: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType02)));
            ItemAuraType.Add(0x03, new UshortObjForListBox(0x03, "03: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType03)));
            ItemAuraType.Add(0x04, new UshortObjForListBox(0x04, "04: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType04)));
            ItemAuraType.Add(0x05, new UshortObjForListBox(0x05, "05: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType05)));
            ItemAuraType.Add(0x06, new UshortObjForListBox(0x06, "06: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType06)));
            ItemAuraType.Add(0x07, new UshortObjForListBox(0x07, "07: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType07)));
            ItemAuraType.Add(0x08, new UshortObjForListBox(0x08, "08: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType08)));
            ItemAuraType.Add(0x09, new UshortObjForListBox(0x09, "09: " + Lang.GetAttributeText(aLang.ListBoxItemAuraType09)));
            ListBoxProperty.ItemAuraTypeList = ItemAuraType;


            //ListBoxProperty.SpecialTypeList
            Dictionary<SpecialType, ByteObjForListBox> SpecialTypeList = new Dictionary<SpecialType, ByteObjForListBox>();
            SpecialTypeList.Add(SpecialType.T00_GeneralPurpose, new ByteObjForListBox(0x00, Lang.GetAttributeText(aLang.SpecialType00_GeneralPurpose)));
            SpecialTypeList.Add(SpecialType.T01_WarpDoor, new ByteObjForListBox(0x01, Lang.GetAttributeText(aLang.SpecialType01_WarpDoor)));
            SpecialTypeList.Add(SpecialType.T02_CutSceneEvents, new ByteObjForListBox(0x02, Lang.GetAttributeText(aLang.SpecialType02_CutSceneEvents)));
            SpecialTypeList.Add(SpecialType.T03_Items, new ByteObjForListBox(0x03, Lang.GetAttributeText(aLang.SpecialType03_Items)));
            SpecialTypeList.Add(SpecialType.T04_GroupedEnemyTrigger, new ByteObjForListBox(0x04, Lang.GetAttributeText(aLang.SpecialType04_GroupedEnemyTrigger)));
            SpecialTypeList.Add(SpecialType.T05_Message, new ByteObjForListBox(0x05, Lang.GetAttributeText(aLang.SpecialType05_Message)));
            SpecialTypeList.Add(SpecialType.T06_MulitTriggerZone, new ByteObjForListBox(0x06, Lang.GetAttributeText(aLang.SpecialType06_MulitTriggerZone)));
            //SpecialTypeList.Add(SpecialType.T07_Unused, new ByteObjForListBox(0x07, Lang.GetAttributeText(aLang.SpecialType07_Unused)));
            SpecialTypeList.Add(SpecialType.T08_TypeWriter, new ByteObjForListBox(0x08, Lang.GetAttributeText(aLang.SpecialType08_TypeWriter)));
            //SpecialTypeList.Add(SpecialType.T09_Unused, new ByteObjForListBox(0x09, Lang.GetAttributeText(aLang.SpecialType09_Unused)));
            SpecialTypeList.Add(SpecialType.T0A_DamagesThePlayer, new ByteObjForListBox(0x0A, Lang.GetAttributeText(aLang.SpecialType0A_DamagesThePlayer)));
            SpecialTypeList.Add(SpecialType.T0B_FalseCollision, new ByteObjForListBox(0x0B, Lang.GetAttributeText(aLang.SpecialType0B_FalseCollision)));
            //SpecialTypeList.Add(SpecialType.T0C_Unused, new ByteObjForListBox(0x0C, Lang.GetAttributeText(aLang.SpecialType0C_Unused)));
            SpecialTypeList.Add(SpecialType.T0D_Unknown, new ByteObjForListBox(0x0D, Lang.GetAttributeText(aLang.SpecialType0D_Unknown)));
            SpecialTypeList.Add(SpecialType.T0E_Crouch, new ByteObjForListBox(0x0E, Lang.GetAttributeText(aLang.SpecialType0E_Crouch)));
            //SpecialTypeList.Add(SpecialType.T0F_Unused, new ByteObjForListBox(0x0F, Lang.GetAttributeText(aLang.SpecialType0F_Unused)));
            SpecialTypeList.Add(SpecialType.T10_FixedLadderClimbUp, new ByteObjForListBox(0x10, Lang.GetAttributeText(aLang.SpecialType10_FixedLadderClimbUp)));
            SpecialTypeList.Add(SpecialType.T11_ItemDependentEvents, new ByteObjForListBox(0x11, Lang.GetAttributeText(aLang.SpecialType11_ItemDependentEvents)));
            SpecialTypeList.Add(SpecialType.T12_AshleyHideCommand, new ByteObjForListBox(0x12, Lang.GetAttributeText(aLang.SpecialType12_AshleyHideCommand)));
            SpecialTypeList.Add(SpecialType.T13_LocalTeleportation, new ByteObjForListBox(0x13, Lang.GetAttributeText(aLang.SpecialType13_LocalTeleportation)));
            SpecialTypeList.Add(SpecialType.T14_UsedForElevators, new ByteObjForListBox(0x14, Lang.GetAttributeText(aLang.SpecialType14_UsedForElevators)));
            SpecialTypeList.Add(SpecialType.T15_AdaGrappleGun, new ByteObjForListBox(0x15, Lang.GetAttributeText(aLang.SpecialType15_AdaGrappleGun)));
            if (SldPreview.SaveAllExclusionUnlocked)
            {
                SpecialTypeList[SpecialType.T02_CutSceneEvents] = new ByteObjForListBox(0x02, Lang.GetAttributeText(aLang.SpecialType02_CutSceneEvents) + " / " + Lang.T("SFD Movie (Player7z)"));
                SpecialTypeList[SpecialType.T07_Unused] = new ByteObjForListBox(0x07, "07: " + Lang.T("Key Lock (Player7z)"));
                SpecialTypeList[SpecialType.T09_Unused] = new ByteObjForListBox(0x09, "09: " + Lang.T("Cinematic"));
                SpecialTypeList[SpecialType.T0D_Unknown] = new ByteObjForListBox(0x0D, "0D: " + Lang.T("Lock / ETS Controller (Player7z)"));
                SpecialTypeList[SpecialType.T0C_Unused] = new ByteObjForListBox(0x0C, "0C: " + Lang.T("Merchant (Player7z)"));
                SpecialTypeList[SpecialType.T0F_Unused] = new ByteObjForListBox(0x0F, "0F: " + Lang.T("SMD Animation (Player7z)"));
            }
            // the types that Player7z adds go to the place of their number, not to the end
            ListBoxProperty.SpecialTypeList = SpecialTypeList.OrderBy(t => t.Value.ID).ToDictionary(t => t.Key, t => t.Value);

            //ListBoxProperty.ActionTypeList - ESL "Action" field values (0x00-0x3F), as
            //documented by the community. Texts come from aLang (ListBoxActionTypeXX) so they can be translated.
            Dictionary<byte, ByteObjForListBox> ActionTypeList = new Dictionary<byte, ByteObjForListBox>();
            ActionTypeList.Add(0x00, new ByteObjForListBox(0x00, "00: " + Lang.GetAttributeText(aLang.ListBoxActionType00)));
            ActionTypeList.Add(0x01, new ByteObjForListBox(0x01, "01: " + Lang.GetAttributeText(aLang.ListBoxActionType01)));
            ActionTypeList.Add(0x02, new ByteObjForListBox(0x02, "02: " + Lang.GetAttributeText(aLang.ListBoxActionType02)));
            ActionTypeList.Add(0x03, new ByteObjForListBox(0x03, "03: " + Lang.GetAttributeText(aLang.ListBoxActionType03)));
            ActionTypeList.Add(0x04, new ByteObjForListBox(0x04, "04: " + Lang.GetAttributeText(aLang.ListBoxActionType04)));
            ActionTypeList.Add(0x05, new ByteObjForListBox(0x05, "05: " + Lang.GetAttributeText(aLang.ListBoxActionType05)));
            ActionTypeList.Add(0x06, new ByteObjForListBox(0x06, "06: " + Lang.GetAttributeText(aLang.ListBoxActionType06)));
            ActionTypeList.Add(0x07, new ByteObjForListBox(0x07, "07: " + Lang.GetAttributeText(aLang.ListBoxActionType07)));
            ActionTypeList.Add(0x08, new ByteObjForListBox(0x08, "08: " + Lang.GetAttributeText(aLang.ListBoxActionType08)));
            ActionTypeList.Add(0x09, new ByteObjForListBox(0x09, "09: " + Lang.GetAttributeText(aLang.ListBoxActionType09)));
            ActionTypeList.Add(0x0A, new ByteObjForListBox(0x0A, "0A: " + Lang.GetAttributeText(aLang.ListBoxActionType0A)));
            ActionTypeList.Add(0x0B, new ByteObjForListBox(0x0B, "0B: " + Lang.GetAttributeText(aLang.ListBoxActionType0B)));
            ActionTypeList.Add(0x0C, new ByteObjForListBox(0x0C, "0C: " + Lang.GetAttributeText(aLang.ListBoxActionType0C)));
            ActionTypeList.Add(0x0D, new ByteObjForListBox(0x0D, "0D: " + Lang.GetAttributeText(aLang.ListBoxActionType0D)));
            ActionTypeList.Add(0x0E, new ByteObjForListBox(0x0E, "0E: " + Lang.GetAttributeText(aLang.ListBoxActionType0E)));
            ActionTypeList.Add(0x0F, new ByteObjForListBox(0x0F, "0F: " + Lang.GetAttributeText(aLang.ListBoxActionType0F)));
            ActionTypeList.Add(0x10, new ByteObjForListBox(0x10, "10: " + Lang.GetAttributeText(aLang.ListBoxActionType10)));
            ActionTypeList.Add(0x11, new ByteObjForListBox(0x11, "11: " + Lang.GetAttributeText(aLang.ListBoxActionType11)));
            ActionTypeList.Add(0x12, new ByteObjForListBox(0x12, "12: " + Lang.GetAttributeText(aLang.ListBoxActionType12)));
            ActionTypeList.Add(0x13, new ByteObjForListBox(0x13, "13: " + Lang.GetAttributeText(aLang.ListBoxActionType13)));
            ActionTypeList.Add(0x14, new ByteObjForListBox(0x14, "14: " + Lang.GetAttributeText(aLang.ListBoxActionType14)));
            ActionTypeList.Add(0x15, new ByteObjForListBox(0x15, "15: " + Lang.GetAttributeText(aLang.ListBoxActionType15)));
            ActionTypeList.Add(0x16, new ByteObjForListBox(0x16, "16: " + Lang.GetAttributeText(aLang.ListBoxActionType16)));
            ActionTypeList.Add(0x17, new ByteObjForListBox(0x17, "17: " + Lang.GetAttributeText(aLang.ListBoxActionType17)));
            ActionTypeList.Add(0x18, new ByteObjForListBox(0x18, "18: " + Lang.GetAttributeText(aLang.ListBoxActionType18)));
            ActionTypeList.Add(0x19, new ByteObjForListBox(0x19, "19: " + Lang.GetAttributeText(aLang.ListBoxActionType19)));
            ActionTypeList.Add(0x1A, new ByteObjForListBox(0x1A, "1A: " + Lang.GetAttributeText(aLang.ListBoxActionType1A)));
            ActionTypeList.Add(0x1B, new ByteObjForListBox(0x1B, "1B: " + Lang.GetAttributeText(aLang.ListBoxActionType1B)));
            ActionTypeList.Add(0x1C, new ByteObjForListBox(0x1C, "1C: " + Lang.GetAttributeText(aLang.ListBoxActionType1C)));
            ActionTypeList.Add(0x1D, new ByteObjForListBox(0x1D, "1D: " + Lang.GetAttributeText(aLang.ListBoxActionType1D)));
            ActionTypeList.Add(0x1E, new ByteObjForListBox(0x1E, "1E: " + Lang.GetAttributeText(aLang.ListBoxActionType1E)));
            ActionTypeList.Add(0x1F, new ByteObjForListBox(0x1F, "1F: " + Lang.GetAttributeText(aLang.ListBoxActionType1F)));
            ActionTypeList.Add(0x20, new ByteObjForListBox(0x20, "20: " + Lang.GetAttributeText(aLang.ListBoxActionType20)));
            ActionTypeList.Add(0x21, new ByteObjForListBox(0x21, "21: " + Lang.GetAttributeText(aLang.ListBoxActionType21)));
            ActionTypeList.Add(0x22, new ByteObjForListBox(0x22, "22: " + Lang.GetAttributeText(aLang.ListBoxActionType22)));
            ActionTypeList.Add(0x23, new ByteObjForListBox(0x23, "23: " + Lang.GetAttributeText(aLang.ListBoxActionType23)));
            ActionTypeList.Add(0x24, new ByteObjForListBox(0x24, "24: " + Lang.GetAttributeText(aLang.ListBoxActionType24)));
            ActionTypeList.Add(0x25, new ByteObjForListBox(0x25, "25: " + Lang.GetAttributeText(aLang.ListBoxActionType25)));
            ActionTypeList.Add(0x26, new ByteObjForListBox(0x26, "26: " + Lang.GetAttributeText(aLang.ListBoxActionType26)));
            ActionTypeList.Add(0x27, new ByteObjForListBox(0x27, "27: " + Lang.GetAttributeText(aLang.ListBoxActionType27)));
            ActionTypeList.Add(0x28, new ByteObjForListBox(0x28, "28: " + Lang.GetAttributeText(aLang.ListBoxActionType28)));
            ActionTypeList.Add(0x29, new ByteObjForListBox(0x29, "29: " + Lang.GetAttributeText(aLang.ListBoxActionType29)));
            ActionTypeList.Add(0x2A, new ByteObjForListBox(0x2A, "2A: " + Lang.GetAttributeText(aLang.ListBoxActionType2A)));
            ActionTypeList.Add(0x2B, new ByteObjForListBox(0x2B, "2B: " + Lang.GetAttributeText(aLang.ListBoxActionType2B)));
            ActionTypeList.Add(0x2C, new ByteObjForListBox(0x2C, "2C: " + Lang.GetAttributeText(aLang.ListBoxActionType2C)));
            ActionTypeList.Add(0x2D, new ByteObjForListBox(0x2D, "2D: " + Lang.GetAttributeText(aLang.ListBoxActionType2D)));
            ActionTypeList.Add(0x2E, new ByteObjForListBox(0x2E, "2E: " + Lang.GetAttributeText(aLang.ListBoxActionType2E)));
            ActionTypeList.Add(0x2F, new ByteObjForListBox(0x2F, "2F: " + Lang.GetAttributeText(aLang.ListBoxActionType2F)));
            ActionTypeList.Add(0x30, new ByteObjForListBox(0x30, "30: " + Lang.GetAttributeText(aLang.ListBoxActionType30)));
            ActionTypeList.Add(0x31, new ByteObjForListBox(0x31, "31: " + Lang.GetAttributeText(aLang.ListBoxActionType31)));
            ActionTypeList.Add(0x32, new ByteObjForListBox(0x32, "32: " + Lang.GetAttributeText(aLang.ListBoxActionType32)));
            ActionTypeList.Add(0x33, new ByteObjForListBox(0x33, "33: " + Lang.GetAttributeText(aLang.ListBoxActionType33)));
            ActionTypeList.Add(0x34, new ByteObjForListBox(0x34, "34: " + Lang.GetAttributeText(aLang.ListBoxActionType34)));
            ActionTypeList.Add(0x35, new ByteObjForListBox(0x35, "35: " + Lang.GetAttributeText(aLang.ListBoxActionType35)));
            ActionTypeList.Add(0x36, new ByteObjForListBox(0x36, "36: " + Lang.GetAttributeText(aLang.ListBoxActionType36)));
            ActionTypeList.Add(0x37, new ByteObjForListBox(0x37, "37: " + Lang.GetAttributeText(aLang.ListBoxActionType37)));
            ActionTypeList.Add(0x38, new ByteObjForListBox(0x38, "38: " + Lang.GetAttributeText(aLang.ListBoxActionType38)));
            ActionTypeList.Add(0x39, new ByteObjForListBox(0x39, "39: " + Lang.GetAttributeText(aLang.ListBoxActionType39)));
            ActionTypeList.Add(0x3A, new ByteObjForListBox(0x3A, "3A: " + Lang.GetAttributeText(aLang.ListBoxActionType3A)));
            ActionTypeList.Add(0x3B, new ByteObjForListBox(0x3B, "3B: " + Lang.GetAttributeText(aLang.ListBoxActionType3B)));
            ActionTypeList.Add(0x3C, new ByteObjForListBox(0x3C, "3C: " + Lang.GetAttributeText(aLang.ListBoxActionType3C)));
            ActionTypeList.Add(0x3D, new ByteObjForListBox(0x3D, "3D: " + Lang.GetAttributeText(aLang.ListBoxActionType3D)));
            ActionTypeList.Add(0x3E, new ByteObjForListBox(0x3E, "3E: " + Lang.GetAttributeText(aLang.ListBoxActionType3E)));
            ActionTypeList.Add(0x3F, new ByteObjForListBox(0x3F, "3F: " + Lang.GetAttributeText(aLang.ListBoxActionType3F)));
            ListBoxProperty.ActionTypeList = ActionTypeList;

            //ListBoxProperty.SnakeIsEnableList - Snake Option "Is Enable" field, only these
            //four raw values are valid (see Snake_IsEnable property in SpecialProperty.cs).
            Dictionary<byte, ByteObjForListBox> SnakeIsEnableList = new Dictionary<byte, ByteObjForListBox>();
            SnakeIsEnableList.Add(0x00, new ByteObjForListBox(0x00, "00: " + Lang.GetAttributeText(aLang.ListBoxSnakeIsEnable00)));
            SnakeIsEnableList.Add(0x01, new ByteObjForListBox(0x01, "01: " + Lang.GetAttributeText(aLang.ListBoxSnakeIsEnable01)));
            SnakeIsEnableList.Add(0x40, new ByteObjForListBox(0x40, "40: " + Lang.GetAttributeText(aLang.ListBoxSnakeIsEnable40)));
            SnakeIsEnableList.Add(0x41, new ByteObjForListBox(0x41, "41: " + Lang.GetAttributeText(aLang.ListBoxSnakeIsEnable41)));
            ListBoxProperty.SnakeIsEnableList = SnakeIsEnableList;

            //ListBoxProperty.LightMaskList - LIT Light Entry +0x03. The game does (model mask & light mask) != 0, so every bit is a kind of model:
            //01 Leon, 02 enemies, 10 stage + ETM + 3D effects, 20 ITM models, 40 Ashley; 04 and 08 are not known; 80 changes nothing.
            Dictionary<byte, ByteObjForListBox> LightMaskList = new Dictionary<byte, ByteObjForListBox>();
            for (int mask = 0; mask <= 0xFF; mask++)
            {
                LightMaskList.Add((byte)mask, new ByteObjForListBox((byte)mask, mask.ToString("X2") + ": " + LightMaskText((byte)mask)));
            }
            ListBoxProperty.LightMaskList = LightMaskList;

            //LIT lists. Fog type = GXFogType; light type / attribute / parent follow bio4.exe 1.0.6 (see Re4LitLighting.cs, LitAnimation.cs).
            Dictionary<byte, ByteObjForListBox> LitFogTypeList = new Dictionary<byte, ByteObjForListBox>();
            Dictionary<byte, ByteObjForListBox> LitLightTypeList = new Dictionary<byte, ByteObjForListBox>();
            Dictionary<byte, ByteObjForListBox> LitLightAttributeList = new Dictionary<byte, ByteObjForListBox>();
            Dictionary<byte, ByteObjForListBox> LitParentList = new Dictionary<byte, ByteObjForListBox>();
            Dictionary<byte, ByteObjForListBox> AevActiveTypeList = new Dictionary<byte, ByteObjForListBox>();
            // Only the values that are known: anything else is shown by its hex value in the property grid.
            int[] fogValues = new int[] { 0, 2, 4, 5, 6, 7 };
            string[] fogNames = new string[] { "None", "Linear", "Exp", "Exp2", "Reverse Exp", "Reverse Exp2" };
            string[] typeNames = new string[8] { "Constant", "Linear", "Quadratic", "Spot", "Custom", "Parallel (sky)", "Spot + Quadratic", "Local ambient" };
            int[] attrValues = new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 0x10 };
            string[] attrNames = new string[] { "None", "Flicker", "Wave", "Spot Rotate", "Shadow light (never lights models)", "Path", "Fade", "Shine", "Aim At Enemy", "Fade Out" };
            string[] parentNames = new string[5] { "World (fixed)", "Leon (flashlight)", "Enemy / SMD object", "ETC model (ETS)", "Object" };
            string[] activeNames = new string[4] { "Disable (Unused??)", "Enable (Unused??)", "Disable", "Enable" };
            for (int i = 0; i < fogValues.Length; i++) LitFogTypeList.Add((byte)fogValues[i], new ByteObjForListBox((byte)fogValues[i], fogValues[i].ToString("X2") + ": " + Lang.T(fogNames[i])));
            for (int i = 0; i < typeNames.Length; i++) LitLightTypeList.Add((byte)i, new ByteObjForListBox((byte)i, i.ToString("X2") + ": " + Lang.T(typeNames[i])));
            for (int i = 0; i < attrValues.Length; i++) LitLightAttributeList.Add((byte)attrValues[i], new ByteObjForListBox((byte)attrValues[i], attrValues[i].ToString("X2") + ": " + Lang.T(attrNames[i])));
            for (int i = 0; i < parentNames.Length; i++) LitParentList.Add((byte)i, new ByteObjForListBox((byte)i, i.ToString("X2") + ": " + Lang.T(parentNames[i])));
            for (int i = 0; i < activeNames.Length; i++) AevActiveTypeList.Add((byte)i, new ByteObjForListBox((byte)i, i.ToString("X2") + ": " + Lang.T(activeNames[i])));
            ListBoxProperty.LitFogTypeList = LitFogTypeList;
            ListBoxProperty.LitLightTypeList = LitLightTypeList;
            ListBoxProperty.LitLightAttributeList = LitLightAttributeList;
            ListBoxProperty.LitParentList = LitParentList;
            ListBoxProperty.AevActiveTypeList = AevActiveTypeList;

        }

        /// <summary>
        /// prenche EnemiesList, EtcmodelsList, ItemsList em ListBoxProperty class
        /// </summary>
        public static void StartSetListBoxsPropertybjsInfoLists()
        {

            //ListBoxProperty.EnemiesList
            Dictionary<ushort, UshortObjForListBox> Enemies = new Dictionary<ushort, UshortObjForListBox>();
            foreach (var item in DataBase.EnemiesIDs)
            {
                string ID = item.Value.GameId.ToString("X4");
                if (ID[2] == 'F' && ID[3] == 'F'){ continue;}
                if (ID == "FFFF") { continue; }
                Enemies.Add(item.Value.GameId, new UshortObjForListBox(item.Value.GameId, item.Value.GameId.ToString("X4") + ": " + item.Value.Description));
            }
            Enemies = Enemies.OrderBy(o => o.Key).ToDictionary(p => p.Key, p => p.Value);
            ListBoxProperty.EnemiesList = Enemies;



            //ListBoxProperty.EtcmodelsList
            Dictionary<ushort, UshortObjForListBox> EtcModels = new Dictionary<ushort, UshortObjForListBox>();
            foreach (var item in DataBase.EtcModelIDs)
            {
                if (item.Value.GameId == ushort.MaxValue) { continue; }
                EtcModels.Add(item.Value.GameId, new UshortObjForListBox(item.Value.GameId, item.Value.GameId.ToString("X4") + ": " + item.Value.Description));
            }
            EtcModels = EtcModels.OrderBy(o => o.Key).ToDictionary(p => p.Key, p => p.Value);
            ListBoxProperty.EtcmodelsList = EtcModels;



            //ListBoxProperty.ItemsList
            Dictionary<ushort, UshortObjForListBox> Itens = new Dictionary<ushort, UshortObjForListBox>();
            foreach (var item in DataBase.ItemsIDs)
            {
                if (item.Value.GameId == ushort.MaxValue) { continue; }
                Itens.Add(item.Value.GameId, new UshortObjForListBox(item.Value.GameId, item.Value.GameId.ToString("X4") + ": " + item.Value.Description));
            }
            Itens = Itens.OrderBy(o => o.Key).ToDictionary(p => p.Key, p => p.Value);
            ListBoxProperty.ItemsList = Itens;
        }

        /// <summary>
        /// metodo destinado a instanciar os Nodes de Grupos;
        /// </summary>
        public static void StartCreateNodes() 
        {
            EnemyNodeGroup esl = new EnemyNodeGroup();
            esl.Group = GroupType.ESL;
            esl.Text = Lang.GetText(eLang.NodeESL);
            esl.Name = Consts.NodeESL;
            esl.ForeColor = Globals.NodeColorESL;
            esl.NodeFont = Globals.TreeNodeFontText;

            EtcModelNodeGroup ets = new EtcModelNodeGroup();
            ets.Group = GroupType.ETS;
            ets.Text = Lang.GetText(eLang.NodeETS);
            ets.Name = Consts.NodeETS;
            ets.ForeColor = Globals.NodeColorETS;
            ets.NodeFont = Globals.TreeNodeFontText;

            SpecialNodeGroup ita = new SpecialNodeGroup();
            ita.Group = GroupType.ITA;
            ita.Text = Lang.GetText(eLang.NodeITA);
            ita.Name = Consts.NodeITA;
            ita.ForeColor = Globals.NodeColorITA;
            ita.NodeFont = Globals.TreeNodeFontText;

            SpecialNodeGroup aev = new SpecialNodeGroup();
            aev.Group = GroupType.AEV;
            aev.Text = Lang.GetText(eLang.NodeAEV);
            aev.Name = Consts.NodeAEV;
            aev.ForeColor = Globals.NodeColorAEV;
            aev.NodeFont = Globals.TreeNodeFontText;

            ExtraNodeGroup extras = new ExtraNodeGroup();
            extras.Group = GroupType.EXTRAS;
            extras.Text = Lang.GetText(eLang.NodeEXTRAS);
            extras.Name = Consts.NodeEXTRAS;
            extras.ForeColor = Globals.NodeColorEXTRAS;
            extras.NodeFont = Globals.TreeNodeFontText;

            NewAge_DSE_NodeGroup dse = new NewAge_DSE_NodeGroup();
            dse.Group = GroupType.DSE;
            dse.Text = Lang.GetText(eLang.NodeDSE);
            dse.Name = Consts.NodeDSE;
            dse.ForeColor = Globals.NodeColorDSE;
            dse.NodeFont = Globals.TreeNodeFontText;

            NewAge_CAM_NodeGroup cam = new NewAge_CAM_NodeGroup();
            cam.Group = GroupType.CAM;
            cam.Text = Lang.GetText(eLang.NodeCAM_Full);
            cam.Name = Consts.NodeCAM;
            cam.ForeColor = Globals.NodeColorCAM;
            cam.NodeFont = Globals.TreeNodeFontText;

            NewAge_CAM_Zone_NodeGroup camZone = new NewAge_CAM_Zone_NodeGroup();
            camZone.Group = GroupType.CAM_ZONE;
            camZone.Text = Lang.GetText(eLang.NodeCAM_ZONE_Full);
            camZone.Name = Consts.NodeCAM_ZONE;
            camZone.ForeColor = Globals.NodeColorCAM_ZONE;
            camZone.NodeFont = Globals.TreeNodeFontText;

            NewAge_FSE_NodeGroup fse = new NewAge_FSE_NodeGroup();
            fse.Group = GroupType.FSE;
            fse.Text = Lang.GetText(eLang.NodeFSE);
            fse.Name = Consts.NodeFSE;
            fse.ForeColor = Globals.NodeColorFSE;
            fse.NodeFont = Globals.TreeNodeFontText;

            NewAge_ESAR_NodeGroup sar = new NewAge_ESAR_NodeGroup();
            sar.Group = GroupType.SAR;
            sar.Text = Lang.GetText(eLang.NodeSAR);
            sar.Name = Consts.NodeSAR;
            sar.ForeColor = Globals.NodeColorSAR;
            sar.NodeFont = Globals.TreeNodeFontText;

            NewAge_ESAR_NodeGroup ear = new NewAge_ESAR_NodeGroup();
            ear.Group = GroupType.EAR;
            ear.Text = Lang.GetText(eLang.NodeEAR);
            ear.Name = Consts.NodeEAR;
            ear.ForeColor = Globals.NodeColorEAR;
            ear.NodeFont = Globals.TreeNodeFontText;

            NewAge_EMI_NodeGroup emi = new NewAge_EMI_NodeGroup();
            emi.Group = GroupType.EMI;
            emi.Text = Lang.GetText(eLang.NodeEMI);
            emi.Name = Consts.NodeEMI;
            emi.ForeColor = Globals.NodeColorEMI;
            emi.NodeFont = Globals.TreeNodeFontText;

            NewAge_AVL_NodeGroup avl = new NewAge_AVL_NodeGroup();
            avl.Group = GroupType.AVL;
            avl.Text = Lang.GetText(eLang.NodeAVL);
            avl.Name = Consts.NodeAVL;
            avl.ForeColor = Globals.NodeColorAVL;
            avl.NodeFont = Globals.TreeNodeFontText;

            NewAge_SMX_NodeGroup smx = new NewAge_SMX_NodeGroup();
            smx.Group = GroupType.SMX;
            smx.Text = Lang.GetText(eLang.NodeSMX);
            smx.Name = Consts.NodeSMX;
            smx.ForeColor = Globals.NodeColorSMX;
            smx.NodeFont = Globals.TreeNodeFontText;

            LeonSpawnNodeGroup leonSpawn = new LeonSpawnNodeGroup();
            leonSpawn.Group = GroupType.LEON_SPAWN;
            leonSpawn.Text = Lang.GetText(eLang.NodeLeonSpawn);
            leonSpawn.Name = Consts.NodeLeonSpawn;
            leonSpawn.ForeColor = Globals.NodeColorEntry;
            leonSpawn.NodeFont = Globals.TreeNodeFontText;
            DataBase.NodeLeonSpawn = leonSpawn;

            NewAge_RTP_NodeGroup rtp = new NewAge_RTP_NodeGroup();
            rtp.Group = GroupType.RTP;
            rtp.Text = Lang.GetText(eLang.NodeRTP);
            rtp.Name = Consts.NodeRTP;
            rtp.ForeColor = Globals.NodeColorRTP;
            rtp.NodeFont = Globals.TreeNodeFontText;

            NewAge_ESE_NodeGroup ese = new NewAge_ESE_NodeGroup();
            ese.Group = GroupType.ESE;
            ese.Text = Lang.GetText(eLang.NodeESE);
            ese.Name = Consts.NodeESE;
            ese.ForeColor = Globals.NodeColorESE;
            ese.NodeFont = Globals.TreeNodeFontText;

            NewAge_LIT_Groups_NodeGroup litGroups = new NewAge_LIT_Groups_NodeGroup();
            litGroups.Group = GroupType.LIT_GROUPS;
            litGroups.Text = Lang.GetText(eLang.NodeLIT_Groups);
            litGroups.Name = Consts.NodeLIT_Groups;
            litGroups.ForeColor = Globals.NodeColorLIT;
            litGroups.NodeFont = Globals.TreeNodeFontText;

            NewAge_LIT_Entrys_NodeGroup litEntrys = new NewAge_LIT_Entrys_NodeGroup();
            litEntrys.Group = GroupType.LIT_ENTRYS;
            litEntrys.Text = Lang.GetText(eLang.NodeLIT_Entrys);
            litEntrys.Name = Consts.NodeLIT_Entrys;
            litEntrys.ForeColor = Globals.NodeColorLIT;
            litEntrys.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table0Entry_NodeGroup effTable0 = new NewAge_EFF_Table0Entry_NodeGroup();
            effTable0.Group = GroupType.EFF_Table0;
            effTable0.Text = Lang.GetText(eLang.NodeEFF_Table0);
            effTable0.Name = Consts.NodeEFF_Table0;
            effTable0.ForeColor = Globals.NodeColorEFF_Table0;
            effTable0.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table1Entry_NodeGroup effTable1 = new NewAge_EFF_Table1Entry_NodeGroup();
            effTable1.Group = GroupType.EFF_Table1;
            effTable1.Text = Lang.GetText(eLang.NodeEFF_Table1);
            effTable1.Name = Consts.NodeEFF_Table1;
            effTable1.ForeColor = Globals.NodeColorEFF_Table1;
            effTable1.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table2Entry_NodeGroup effTable2 = new NewAge_EFF_Table2Entry_NodeGroup();
            effTable2.Group = GroupType.EFF_Table2;
            effTable2.Text = Lang.GetText(eLang.NodeEFF_Table2);
            effTable2.Name = Consts.NodeEFF_Table2;
            effTable2.ForeColor = Globals.NodeColorEFF_Table2;
            effTable2.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table3Entry_NodeGroup effTable3 = new NewAge_EFF_Table3Entry_NodeGroup();
            effTable3.Group = GroupType.EFF_Table3;
            effTable3.Text = Lang.GetText(eLang.NodeEFF_Table3);
            effTable3.Name = Consts.NodeEFF_Table3;
            effTable3.ForeColor = Globals.NodeColorEFF_Table3;
            effTable3.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table4Entry_NodeGroup effTable4 = new NewAge_EFF_Table4Entry_NodeGroup();
            effTable4.Group = GroupType.EFF_Table4;
            effTable4.Text = Lang.GetText(eLang.NodeEFF_Table4);
            effTable4.Name = Consts.NodeEFF_Table4;
            effTable4.ForeColor = Globals.NodeColorEFF_Table4;
            effTable4.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table6Entry_NodeGroup effTable6 = new NewAge_EFF_Table6Entry_NodeGroup();
            effTable6.Group = GroupType.EFF_Table6;
            effTable6.Text = Lang.GetText(eLang.NodeEFF_Table6);
            effTable6.Name = Consts.NodeEFF_Table6;
            effTable6.ForeColor = Globals.NodeColorEFF_Table6;
            effTable6.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_EffectGroup_NodeGroup effTable7 = new NewAge_EFF_EffectGroup_NodeGroup();
            effTable7.Group = GroupType.EFF_Table7_Effect_0;
            effTable7.Text = Lang.GetText(eLang.NodeEFF_Table7);
            effTable7.Name = Consts.NodeEFF_Table7;
            effTable7.ForeColor = Globals.NodeColorEFF_Table7;
            effTable7.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_EffectGroup_NodeGroup effTable8 = new NewAge_EFF_EffectGroup_NodeGroup();
            effTable8.Group = GroupType.EFF_Table8_Effect_1;
            effTable8.Text = Lang.GetText(eLang.NodeEFF_Table8);
            effTable8.Name = Consts.NodeEFF_Table8;
            effTable8.ForeColor = Globals.NodeColorEFF_Table8;
            effTable8.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_EffectEntry_NodeGroup effEntry = new NewAge_EFF_EffectEntry_NodeGroup();
            effEntry.Group = GroupType.EFF_EffectEntry;
            effEntry.Text = Lang.GetText(eLang.NodeEFF_EffectEntry);
            effEntry.Name = Consts.NodeEFF_EffectEntry;
            effEntry.ForeColor = Globals.NodeColorEFF_EffectEntry;
            effEntry.NodeFont = Globals.TreeNodeFontText;

            NewAge_EFF_Table9Entry_NodeGroup effTable9 = new NewAge_EFF_Table9Entry_NodeGroup();
            effTable9.Group = GroupType.EFF_Table9;
            effTable9.Text = Lang.GetText(eLang.NodeEFF_Table9);
            effTable9.Name = Consts.NodeEFF_Table9;
            effTable9.ForeColor = Globals.NodeColorEFF_Table9;
            effTable9.NodeFont = Globals.TreeNodeFontText;

            DataBase.NodeESL = esl;
            DataBase.NodeETS = ets;
            DataBase.NodeITA = ita;
            DataBase.NodeAEV = aev;
            DataBase.NodeEXTRAS = extras;
            DataBase.NodeDSE = dse;
            DataBase.NodeCAM = cam;
            DataBase.NodeCAM_Zone = camZone;
            DataBase.NodeFSE = fse;
            DataBase.NodeSAR = sar;
            DataBase.NodeEAR = ear;
            DataBase.NodeEMI = emi;

            // SHD / BLK tree groups
            DataBase.NodeSHD = new NewAge_SHD_NodeGroup { Group = GroupType.SHD, Text = Lang.GetText(eLang.NodeSHD), Name = "NodeSHD", ForeColor = Globals.NodeColorSHD, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeSAT = new NewAge_Collision_NodeGroup { Group = GroupType.SAT, Text = Lang.GetText(eLang.NodeSAT), Name = "NodeSAT", ForeColor = Globals.NodeColorSAT, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeEAT = new NewAge_Collision_NodeGroup { Group = GroupType.EAT, Text = Lang.GetText(eLang.NodeEAT), Name = "NodeEAT", ForeColor = Globals.NodeColorEAT, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeBLKConnect = new NewAge_BLK_NodeGroup { Group = GroupType.BLK_CONNECT, Text = Lang.GetText(eLang.NodeBLKConnect), Name = "NodeBLKConnect", ForeColor = Globals.NodeColorBLK, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeBLKArea = new NewAge_BLK_NodeGroup { Group = GroupType.BLK_AREA, Text = Lang.GetText(eLang.NodeBLKArea), Name = "NodeBLKArea", ForeColor = Globals.NodeColorBLK, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeSLD = new NewAge_SLD_NodeGroup { Group = GroupType.SLD, Text = Lang.T("Sliding System (SLD)"), Name = "NodeSLD", ForeColor = Globals.NodeColorSLD, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeSMD = new NewAge_SMD_NodeGroup { Group = GroupType.SMD, Text = Lang.GetText(eLang.NodeSMD), Name = "NodeSMD", ForeColor = Globals.NodeColorSMD, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeANM = new NewAge_ANM_NodeGroup { Group = GroupType.ANM, Text = Lang.GetText(eLang.NodeANM), Name = "NodeANM", ForeColor = Globals.NodeColorANM, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeMDT = new NewAge_MDT_NodeGroup { Group = GroupType.MDT, Text = Lang.T("Messages (MDT)"), Name = "NodeMDT", ForeColor = Globals.NodeColorMDT, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeOSD = new NewAge_OSD_NodeGroup { Group = GroupType.OSD, Text = Lang.T("Discard Items (OSD)"), Name = "NodeOSD", ForeColor = Globals.NodeColorOSD, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeBLKVolume = new NewAge_BLK_NodeGroup { Group = GroupType.BLK_VOLUME, Text = Lang.GetText(eLang.NodeBLKVolume), Name = "NodeBLKVolume", ForeColor = Globals.NodeColorBLK, NodeFont = Globals.TreeNodeFontText };
            DataBase.NodeAVL = avl;
            DataBase.NodeSMX = smx;
            DataBase.NodeRTP = rtp;
            DataBase.NodeESE = ese;
            DataBase.NodeLIT_Groups = litGroups;
            DataBase.NodeLIT_Entrys = litEntrys;
            DataBase.NodeEFF_Table0 = effTable0;
            DataBase.NodeEFF_Table1 = effTable1;
            DataBase.NodeEFF_Table2 = effTable2;
            DataBase.NodeEFF_Table3 = effTable3;
            DataBase.NodeEFF_Table4 = effTable4;
            DataBase.NodeEFF_Table6 = effTable6;
            DataBase.NodeEFF_Table7_Effect_0 = effTable7;
            DataBase.NodeEFF_Table8_Effect_1 = effTable8;
            DataBase.NodeEFF_EffectEntry = effEntry;
            DataBase.NodeEFF_Table9 = effTable9;
        }

        /// <summary>
        /// metodo destinado a instanciar o node do ExtraGroup;
        /// </summary>
        public static void StartExtraGroup() 
        {
            DataBase.Extras = new Class.Files.ExtraGroup();
            DataBase.NodeEXTRAS.DisplayMethods = DataBase.Extras.DisplayMethods;
            DataBase.NodeEXTRAS.MoveMethods = DataBase.Extras.MoveMethods;
        }

        public static bool IsDelayedEslSpawn(byte flags)
        {
            return flags == 0x00 || flags == 0x40 || flags == 0x20 || flags == 0x60;
        }

        public static List<ushort> AllUshots() 
        {
            List<ushort> list = new List<ushort>();
            for (ushort i = 0; i < ushort.MaxValue; i++)
            {
                list.Add(i);
            }
            return list;
        }

        public static OpenTK.Vector4 ColorToVector4(Color color) 
        {
            return new OpenTK.Vector4((float)color.R / byte.MaxValue, (float)color.G / byte.MaxValue, (float)color.B / byte.MaxValue, (float)color.A / byte.MaxValue);
        }


        public static Color Vector4ToColor(OpenTK.Vector4 color)
        {
            return Color.FromArgb((int)Math.Round(color.W * byte.MaxValue), (int)Math.Round(color.X * byte.MaxValue), (int)Math.Round(color.Y * byte.MaxValue), (int)Math.Round(color.Z * byte.MaxValue));
        }

        public static float EnemyAngleToRad(short EnemyAngle)
        {
            //return ((2 * (float)Math.PI) * EnemyAngle) / 32768;
            return (MathHelper.TwoPi * EnemyAngle) / 32768;
        }

        public static short RadToEnemyAngle(float RadAngle)
        {
            //float temp = (32768 * RadAngle) / (2 * (float)Math.PI);
            float temp = (32768 * RadAngle) / MathHelper.TwoPi;
            if (temp > short.MaxValue) { temp = short.MaxValue; }
            if (temp < short.MinValue) { temp = short.MinValue; }
            return (short)temp;
        }

        public static float RadAngle1Scale(float RadAngle) 
        {
            if (float.IsNaN(RadAngle) || float.IsInfinity(RadAngle)) { return 0f; }
            float twoPi = MathHelper.TwoPi;
            float rad = RadAngle % twoPi;
            if (rad < 0f) { rad += twoPi; }
            return rad;
        }

        public static SpecialFileFormat GroupTypeToSpecialFileFormat(GroupType group) 
        {
            switch (group)
            {
                case GroupType.ITA:
                    return SpecialFileFormat.ITA;
                case GroupType.AEV:
                    return SpecialFileFormat.AEV;
            }
            return SpecialFileFormat.NULL;
        }

        public static SpecialType ToSpecialType(byte specialType)
        {
            if (specialType < 0x16)
            {
                return (SpecialType)specialType;
            }
            return SpecialType.UnspecifiedType;
        }

        public static void ToMoveCheckLimits(ref Vector3[] value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                Vector3 vec = value[i];
                if (float.IsNaN(vec.X) || float.IsInfinity(vec.X)) { vec.X = 0; }
                if (float.IsNaN(vec.Y) || float.IsInfinity(vec.Y)) { vec.Y = 0; }
                if (float.IsNaN(vec.Z) || float.IsInfinity(vec.Z)) { vec.Z = 0; }
                if (vec.X > Consts.MyFloatMax) { vec.X = Consts.MyFloatMax; }
                if (vec.X < -Consts.MyFloatMax) { vec.X = -Consts.MyFloatMax; }
                if (vec.Y > Consts.MyFloatMax) { vec.Y = Consts.MyFloatMax; }
                if (vec.Y < -Consts.MyFloatMax) { vec.Y = -Consts.MyFloatMax; }
                if (vec.Z > Consts.MyFloatMax) { vec.Z = Consts.MyFloatMax; }
                if (vec.Z < -Consts.MyFloatMax) { vec.Z = -Consts.MyFloatMax; }
                value[i] = vec;
            }
        }

        public static Vector3[] GetObjScale_ToMove_Null(ushort ID) { return null; }
        public static void SetObjScale_ToMove_Null(ushort ID, Vector3[] value) { }

        /// <summary>
        /// Recarrega os arquivos Json e seus textos;
        /// </summary>
        public static void ReloadJsonFiles() 
        {
            StartLoadRoomInfoList();
            StartLoadObjsInfoLists();
            StartSetTextTranslationLists();
            StartEnemyExtraSegmentList();
            StartSetListBoxsPropertybjsInfoLists();
        }

        /// <summary>
        /// Recarrega os modelos 3d;
        /// </summary>
        public static void ReloadModels()
        {
            DataBase.InternalModels.ClearGL();
            DataBase.ItemsModels.ClearGL();
            DataBase.EtcModels.ClearGL();
            DataBase.EnemiesModels.ClearGL();
            Class.EmModels.Clear();
            StartLoadObjsModels();
            if (DataBase.SelectedRoom != null)
            {
                DataBase.SelectedRoom.ClearGL();
                DataBase.SelectedRoom = null;
            }
            GC.Collect();
        }


        public static UshortObjForListBox[] ItemRotationOrderForListBox() 
        {
            UshortObjForListBox[] list = new UshortObjForListBox[15];
            list[0] = new UshortObjForListBox(0, Lang.GetText(eLang.RotationXYZ));
            list[1] = new UshortObjForListBox(1, Lang.GetText(eLang.RotationXZY));
            list[2] = new UshortObjForListBox(2, Lang.GetText(eLang.RotationYXZ));
            list[3] = new UshortObjForListBox(3, Lang.GetText(eLang.RotationYZX));
            list[4] = new UshortObjForListBox(4, Lang.GetText(eLang.RotationZYX));
            list[5] = new UshortObjForListBox(5, Lang.GetText(eLang.RotationZXY));
            list[6] = new UshortObjForListBox(6, Lang.GetText(eLang.RotationXY));
            list[7] = new UshortObjForListBox(7, Lang.GetText(eLang.RotationXZ));
            list[8] = new UshortObjForListBox(8, Lang.GetText(eLang.RotationYX));
            list[9] = new UshortObjForListBox(9, Lang.GetText(eLang.RotationYZ));
            list[10] = new UshortObjForListBox(10, Lang.GetText(eLang.RotationZX));
            list[11] = new UshortObjForListBox(11, Lang.GetText(eLang.RotationZY));
            list[12] = new UshortObjForListBox(12, Lang.GetText(eLang.RotationX));
            list[13] = new UshortObjForListBox(13, Lang.GetText(eLang.RotationY));
            list[14] = new UshortObjForListBox(14, Lang.GetText(eLang.RotationZ));

            return list;
        }

        /// <summary>
        /// carrega a lista de idiomas disponiveis para selecionar no programa
        /// </summary>
        public static void StartLoadLangList()
        {
            if (Directory.Exists(Consts.langDiretory) && File.Exists(Consts.LangListFileDiretory))
            {
                Globals.Langs.AddRange(JSON.LangListFile.parseLangList(Consts.LangListFileDiretory));
            }
        
        }

        /// <summary>
        /// carrega o conteudo da tradução selecionada.
        /// </summary>
        public static void StartLoadLangFile() 
        {
            if (Globals.BackupConfigs.LoadLangTranslation)
            {
                LangObjForList lang = Globals.Langs.Find(l => l.LangID == Globals.BackupConfigs.LangID);
                if (lang != null && File.Exists(Consts.langDiretory + lang.LangFilePath))
                {
                    Lang.LoadedTranslation = true;
                    Lang.StartOthersTexts();
                    Lang.StartTexts(); // StartOthersTexts clears the table; restore these defaults for keys the language file lacks
                    LangFile.parseLang(Consts.langDiretory + lang.LangFilePath);
                }
            }

            // If the selected language file's Id is "Arabic", switch every open window's
            // fonts over to the embedded IBM Plex Sans Arabic (see ArabicFont.cs). Checked
            // unconditionally (not nested inside LoadLangTranslation above) since LangID is
            // set independently of whether translation loading itself is on.
            Globals.RefreshTreeFonts();
            ArabicFont.ApplyToAllOpenForms();
        }

        /// <summary>
        /// preenche as listagens de EnemiesIDs, EtcModelIDs, ItemsIDs, RoomList; com a tradução
        /// </summary>
        public static void StartSetTextTranslationLists() 
        {
            if (Lang.LoadedTranslation == true)
            {
                foreach (var item in DataBase.EnemiesIDs)
                {
                    string Key = item.Key.ToString("X4");
                    if (Lang.Lists.Enemy.ContainsKey(Key))
                    {
                        if (Lang.Lists.Enemy[Key].Key != null)
                        {
                            item.Value.Name = Lang.Lists.Enemy[Key].Key;
                        }
                        if (Lang.Lists.Enemy[Key].Value != null)
                        {
                            item.Value.Description = Lang.Lists.Enemy[Key].Value;
                        }
                    }
                }


                foreach (var item in DataBase.EtcModelIDs)
                {
                    string Key = item.Key.ToString("X4");
                    if (Lang.Lists.EtcModel.ContainsKey(Key))
                    {
                        if (Lang.Lists.EtcModel[Key].Key != null)
                        {
                            item.Value.Name = Lang.Lists.EtcModel[Key].Key;
                        }
                        if (Lang.Lists.EtcModel[Key].Value != null)
                        {
                            item.Value.Description = Lang.Lists.EtcModel[Key].Value;
                        }
                    }
                }


                foreach (var item in DataBase.ItemsIDs)
                {
                    string Key = item.Key.ToString("X4");
                    if (Lang.Lists.Item.ContainsKey(Key))
                    {
                        if (Lang.Lists.Item[Key].Key != null)
                        {
                            item.Value.Name = Lang.Lists.Item[Key].Key;
                        }
                        if (Lang.Lists.Item[Key].Value != null)
                        {
                            item.Value.Description = Lang.Lists.Item[Key].Value;
                        }
                    }
                }


                foreach (var item in DataBase.RoomList)
                {
                    //item.RoomKey
                    if (Lang.Lists.Room.ContainsKey(item.RoomKey))
                    {
                        if (Lang.Lists.Room[item.RoomKey].Key != null)
                        {
                            item.Name = Lang.Lists.Room[item.RoomKey].Key;
                        }
                        if (Lang.Lists.Room[item.RoomKey].Value != null)
                        {
                            item.Description = Lang.Lists.Room[item.RoomKey].Value;
                        }
                    }
                }
            }
            
        }

        /// <summary>
        /// defines the OpenGL used, either OldOpenGL (1.x/2.x) or ModernOpenGL (3.0 and above)
        /// </summary>
        public static void Defines_The_OpenGL_Used()
        {
            //Globals.UseOldGL
            //Globals.OpenGLVersion
            try
            {
                string glString = Globals.OpenGLVersion.Trim();

                if (glString.StartsWith("1.") || glString.StartsWith("2."))
                {
                    Globals.UseOldGL = true;
                }

                if (glString.StartsWith("1."))
                {
                    MessageBox.Show(
                        Lang.T("Error: You have an outdated version of OpenGL, which is not supported by this program. The program will now exit.") + "\n\n" +
                        Lang.T("OpenGL version:") + " [" + Globals.OpenGLVersion + "]\n",
                        Lang.T("OpenGL version error:"),
                        System.Windows.Forms.MessageBoxButtons.OK,
                        System.Windows.Forms.MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                      Lang.T("Error:") + " " +
                      ex.Message,
                      Lang.T("Error detecting OpenGL version:"),
                      System.Windows.Forms.MessageBoxButtons.OK,
                      System.Windows.Forms.MessageBoxIcon.Error);
            }

            if (Globals.BackupConfigs.ForceUseModernOpenGL)
            {
                Globals.UseOldGL = false;
            }
            if (Globals.BackupConfigs.ForceUseOldOpenGL)
            {
                Globals.UseOldGL = true;
            }
        }





        // --- Null / stub delegates for NodeMoveMethods ---
        public static OpenTK.Vector3 GetObjPostion_ToCamera_Null(ushort ID) { return OpenTK.Vector3.Zero; }
        public static float GetObjAngleY_ToCamera_Null(ushort ID) { return 0f; }
        public static OpenTK.Vector3[] GetObjPostion_ToMove_General_Null(ushort ID) { return new OpenTK.Vector3[7]; }
        public static void SetObjPostion_ToMove_General_Null(ushort ID, OpenTK.Vector3[] value) { }
        public static OpenTK.Vector3[] GetObjRotationAngles_ToMove_Null(ushort ID) { return new OpenTK.Vector3[1]; }
        public static void SetObjRotationAngles_ToMove_Null(ushort ID, OpenTK.Vector3[] value) { }
        public static TriggerZoneCategory GetTriggerZoneCategory_Null(ushort ID) { return TriggerZoneCategory.Disable; }

        public static void ToCameraCheckValue(ref OpenTK.Vector3 position)
        {
            // Clamp or validate camera position - stub implementation
        }

        public static NodeMoveMethods GetMoveMethodNull()
        {
            return new NodeMoveMethods
            {
                GetObjPostion_ToCamera = GetObjPostion_ToCamera_Null,
                GetObjAngleY_ToCamera = GetObjAngleY_ToCamera_Null,
                GetObjPostion_ToMove_General = GetObjPostion_ToMove_General_Null,
                SetObjPostion_ToMove_General = SetObjPostion_ToMove_General_Null,
                GetObjRotationAngles_ToMove = GetObjRotationAngles_ToMove_Null,
                SetObjRotationAngles_ToMove = SetObjRotationAngles_ToMove_Null,
                GetObjScale_ToMove = GetObjScale_ToMove_Null,
                GetTriggerZoneCategory = GetTriggerZoneCategory_Null,
            };
        }

    }


}
