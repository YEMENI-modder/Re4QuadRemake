﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Representa todos os status (configurações/opções) do programa;
    /// </summary>
    public static class Globals
    {

        #region Configs

        // diretorio dos arquivos pmds das rooms.
        public static string xscrDiretory = @"xscr\";
        public static string DirectoryUHDRE4 = "";

        // diretorio de todos os objetos, itens, etcmodel, inimigos.
        public static string xfileDiretory = @"xfile\";

        // a cor do ceu
        public static Color SkyColor = Color.FromArgb(22, 22, 22);

        // float
        public static ConfigFrationalSymbol FrationalSymbol = ConfigFrationalSymbol.AcceptsCommaAndPeriod_OutputPeriod;
        public static int FrationalAmount = 9;

        // itens rotations options

        public static bool ItemDisableRotationAll = false;
        public static bool ItemDisableRotationIfXorYorZequalZero = false;
        public static bool ItemDisableRotationIfZisNotGreaterThanZero = true;
        public static ObjRotationOrder ItemRotationOrder = ObjRotationOrder.RotationXY;
        public static float ItemRotationCalculationMultiplier = 1;
        public static float ItemRotationCalculationDivider = 1;

        // load models options
        public static LoadModelItaMode LoadModelIta = LoadModelItaMode.Xfile;
        public static LoadModelEtsMode LoadModelEts = LoadModelEtsMode.Xfile;

        /// <summary>Options > Load Models > Enemies: false = Xfile (default), true = BIN from BIO4\Em.</summary>
        public static bool LoadModelEnemyBin = false;
        /// <summary>Keep the original resolution of the ITM/ETM textures instead of reducing them to 512 px.</summary>
        public static bool KeepOriginalImageResolution = false;

        #endregion

        #region SelectRoomForm last selection (kept for the current app session only)

        // remembers the user's last choice in SelectRoomForm so re-opening it doesn't reset the combo boxes
        public static RoomModelLoadSource LastSelectedModelSource = RoomModelLoadSource.None;
        public static LoadRoomDllVersion LastSelectedDllVersion = LoadRoomDllVersion.Qingsheng;

        #endregion

        #region Colors

        // cores
        public static Color NodeColorESL = Color.FromArgb(192, 0, 0);
        public static Color NodeColorETS = Color.Maroon;
        public static Color NodeColorITA = Color.FromArgb(0, 0, 192);
        public static Color NodeColorAEV = Color.FromArgb(0, 192, 0);
        public static Color NodeColorEXTRAS = Color.FromArgb(0x0062707E);
        public static Color NodeColorHided = Color.DarkGray;
        public static Color NodeColorEntry = Color.White;
        public static Color NodeColorDSE = Color.Gray;
        public static Color NodeColorFSE = Color.LightCyan;
        public static Color NodeColorEFF_Table0 = Color.Teal;
        public static Color NodeColorEFF_Table1 = Color.Teal;
        public static Color NodeColorEFF_Table2 = Color.Teal;
        public static Color NodeColorEFF_Table3 = Color.Teal;
        public static Color NodeColorEFF_Table4 = Color.Teal;
        public static Color NodeColorEFF_Table6 = Color.Teal;
        public static Color NodeColorEFF_Table7 = Color.Teal;
        public static Color NodeColorEFF_Table8 = Color.SeaGreen;
        public static Color NodeColorEFF_EffectEntry = Color.DarkSlateGray;
        public static Color NodeColorEFF_Table9 = Color.DarkViolet;
        public static Color NodeColorSAR = Color.Cyan;
        public static Color NodeColorEAR = Color.DodgerBlue;
        public static Color NodeColorEMI = Color.Goldenrod;
        public static Color NodeColorSHD = Color.MediumOrchid;
        public static Color NodeColorSAT = Color.CornflowerBlue;
        public static Color NodeColorEAT = Color.IndianRed;
        public static Color NodeColorSLD = Color.DeepSkyBlue;
        public static Color NodeColorSMD = Color.Gold;
        public static Color NodeColorOSD = Color.Orange;
        public static Color NodeColorANM = Color.MediumSpringGreen;
        public static Color NodeColorMDT = Color.SandyBrown;
        public static Color NodeColorBLK = Color.Coral;
        public static Color NodeColorAVL = Color.FromArgb(200, 160, 53);
        public static Color NodeColorSMX = Color.FromArgb(120, 190, 120);
        public static Color NodeColorCAM = Color.FromArgb(138, 43, 226);
        public static Color NodeColorCAM_ZONE = Color.FromArgb(186, 85, 211);
        public static Color NodeColorRTP = Color.FromArgb(0, 162, 162);
        public static Color NodeColorESE = Color.Violet;
        public static Color NodeColorLIT = Color.DarkSlateGray;


        // color GL
        // cores
        public static Vector4 GL_ColorESL = Utils.ColorToVector4(Color.Red);
        public static Vector4 GL_ColorETS = Utils.ColorToVector4(Color.Maroon);
        public static Vector4 GL_ColorITA = Utils.ColorToVector4(Color.Blue);
        /// <summary>ESL / ITA / AEV that the game does not use from the start (their enable byte is off).</summary>
        public static Vector4 GL_ColorDisabled = Utils.ColorToVector4(Color.Gray);
        public static Vector4 GL_ColorAEV = Utils.ColorToVector4(Color.Lime);
        public static Vector4 GL_ColorEXTRAS = Utils.ColorToVector4(Color.SlateGray);
        public static Vector4 GL_ColorDSE = Utils.ColorToVector4(Color.Gray);
        public static Vector4 GL_ColorAVL = Utils.ColorToVector4(Color.FromArgb(200, 160, 53));
        public static Vector4 GL_ColorCAM = Utils.ColorToVector4(Color.HotPink);
        public static Vector4 GL_ColorCAM_ZONE = Utils.ColorToVector4(Color.Orange);
        public static Vector4 GL_ColorFSE = Utils.ColorToVector4(Color.LightCyan);
        public static Vector4 GL_ColorSAR = Utils.ColorToVector4(Color.Cyan);
        public static Vector4 GL_ColorEAR = Utils.ColorToVector4(Color.DodgerBlue);
        public static Vector4 GL_ColorEMI = Utils.ColorToVector4(Color.Goldenrod);
        public static Vector4 GL_ColorSHD = Utils.ColorToVector4(Color.MediumOrchid);
        public static Vector4 GL_ColorSLD = Utils.ColorToVector4(Color.DeepSkyBlue);
        public static Vector4 GL_ColorSMD = Utils.ColorToVector4(Color.Gold);
        public static Vector4 GL_ColorBLK = Utils.ColorToVector4(Color.Coral);
        public static Vector4 GL_ColorRTP = Utils.ColorToVector4(Color.SpringGreen);
        public static Vector4 GL_ColorRTP_Link = Utils.ColorToVector4(Color.FromArgb(0, 190, 190));
        public static Vector4 GL_ColorSMX_Box = Utils.ColorToVector4(Color.FromArgb(255, 220, 60));
        public static Vector4 GL_ColorESE = Utils.ColorToVector4(Color.Violet);
        public static Vector4 GL_ColorEFF_Table7 = Utils.ColorToVector4(Color.Teal);
        public static Vector4 GL_ColorEFF_Table8 = Utils.ColorToVector4(Color.SeaGreen);
        public static Vector4 GL_ColorEFF_EffectEntry = Utils.ColorToVector4(Color.DarkSlateGray);
        public static Vector4 GL_ColorEFF_Table9 = Utils.ColorToVector4(Color.DarkViolet);
        public static Vector4 GL_ColorLIT = Utils.ColorToVector4(Color.DarkSlateGray);
        public static Vector4 GL_ColorSelected = Utils.ColorToVector4(Color.Yellow);
        public static Vector4 GL_ColorItemTriggerZone = Utils.ColorToVector4(Color.Fuchsia);
        public static Vector4 GL_ColorItemTriggerZoneSelected = Utils.ColorToVector4(Color.Pink);
        public static Vector4 GL_ColorItemTrigggerRadius = Utils.ColorToVector4(Color.DeepPink);
        public static Vector4 GL_ColorItemTrigggerRadiusSelected = Utils.ColorToVector4(Color.Plum);
        public static Vector4 GL_ColorGrid = Utils.ColorToVector4(Color.DarkGray);

        // more Colors
        public static Vector4 GL_MoreColor_T00_GeneralPurpose = Utils.ColorToVector4(Color.Green);
        public static Vector4 GL_MoreColor_T01_DoorWarp = Utils.ColorToVector4(Color.DarkOrange); //DarkOrange
        public static Vector4 GL_MoreColor_T02_CutSceneEvents = Utils.ColorToVector4(Color.Olive);
        public static Vector4 GL_MoreColor_T06_MulitTriggerZone = Utils.ColorToVector4(Color.Teal);
        public static Vector4 GL_MoreColor_T04_GroupedEnemyTrigger = Utils.ColorToVector4(Color.Sienna); //Thistle //DarkMagenta
        public static Vector4 GL_MoreColor_T05_Message = Utils.ColorToVector4(Color.MediumPurple);
        public static Vector4 GL_MoreColor_T08_TypeWriter = Utils.ColorToVector4(Color.Indigo);
        public static Vector4 GL_MoreColor_T0A_DamagesThePlayer = Utils.ColorToVector4(Color.LightSteelBlue); //Tomato
        public static Vector4 GL_MoreColor_T0B_FalseCollision = Utils.ColorToVector4(Color.Crimson); //Crimson
        public static Vector4 GL_MoreColor_T0D_Unknown = Utils.ColorToVector4(Color.DarkSeaGreen);
        public static Vector4 GL_MoreColor_T0E_Crouch = Utils.ColorToVector4(Color.BlanchedAlmond); //DarkSlateGray //DarkSalmon
        public static Vector4 GL_MoreColor_T10_FixedLadderClimbUp = Utils.ColorToVector4(Color.SteelBlue); //Chocolate
        public static Vector4 GL_MoreColor_T11_ItemDependentEvents = Utils.ColorToVector4(Color.DarkViolet);//DarkViolet //BlueViolet //DarkSlateBlue //Goldenrod //BlanchedAlmond
        public static Vector4 GL_MoreColor_T12_AshleyHideCommand = Utils.ColorToVector4(Color.Lavender);
        public static Vector4 GL_MoreColor_T13_LocalTeleportation = Utils.ColorToVector4(Color.DarkSalmon); //Wheat //DarkViolet
        public static Vector4 GL_MoreColor_T14_UsedForElevators = Utils.ColorToVector4(Color.YellowGreen);
        public static Vector4 GL_MoreColor_T15_AdaGrappleGun = Utils.ColorToVector4(Color.Navy);

        #endregion

        // backup da class config
        public static Re4QuadExtremeEditor.src.JSON.Configs BackupConfigs = null;


        #region Menu options
        // se pode renderizar o modelo 3d da room
        public static bool RenderRoom = true;

        public static bool RenderEnemyESL = true;
        public static bool RenderEtcmodelETS = true;
        public static bool RenderItemsITA = true;
        public static bool RenderEventsAEV = true;

        //enemy renders
        /// <summary>View > Enemy Options > Show Scale Enemy: draw ESL enemies at their ModExpansion scale % (session only).</summary>
        public static bool ShowScaleEnemy = false;

        // View > Enemy Options: .fcv motions on the Master EM models
        public static bool PlayEnemyAnimation = false;
        public static int EnemyAnimationNumber = 0;
        public static bool ShowEnemyWeapons = false;
        /// <summary>View > Enemy > Show EFF Enemy: torch fire, glowing eyes... (EnemyEffects).</summary>
        public static bool ShowEnemyEffects = false;
        public static Class.Re4Eff.EnemyEffectStage EnemyEffectStage = Class.Re4Eff.EnemyEffectStage.Always; // View > Enemy > EFF Enemy Moment

        public static bool RenderDisabledEnemy = true;
        public static bool RenderDontShowOnlyDefinedRoom = false;
        public static ushort RenderEnemyFromDefinedRoom = 0x0000;
        public static bool AutoDefinedRoom = true;

        // items render
        public static bool RenderItemTriggerZone = true;
        public static bool RenderItemPositionAtAssociatedObjectLocation = true;
        public static bool RenderItemTriggerRadius = true;
        public static bool ItemAuraShowInGame = false; // View > Item Options > Show Aura Type How in Game: the ITA "Item Aura Type" is drawn the way bio4.exe draws it
        public static bool RenderSnakeAsEnemyModel = false;
        public static bool RenderSnakeNameInTree = false;

        //avl render
        public static bool RenderAvlAtAevLocation = false;
        public static bool RenderAvlWithItemModel = false;

        //special render
        public static bool RenderSpecialTriggerZone = true;
        public static bool RenderExtraObjs = true;
        public static bool RenderFileEFFBLOB = true;
        public static bool RenderFileDSE = true;
        public static bool RenderFileEFF_Table7 = true;
        public static bool RenderFileEFF_Table8 = true;
        public static bool RenderFileEFF_EffectEntry = true;
        public static bool EFF_ChangeModelLinkedWithTable4 = false;
        public static bool RenderFileEFF_Table9 = true;
        public static bool RenderFileFSE = true;
        public static bool RenderFileESE = true;
        public static bool RenderFileEMI = true;
        public static bool RenderFileSHD = true;
        public static bool RenderFileSAT = true;
        public static bool RenderFileEAT = true;
        /// <summary>View > Collision Options > Show Face Orientation (off = faces are white).</summary>
        public static bool CollisionShowOrientation = false;
        /// <summary>View > Collision Options: corners of the selected faces, snapping them to other corners, moving what is connected to them.</summary>
        public static bool CollisionShowCorners = true, CollisionSnapCorners = true, CollisionMoveConnected = false;
        public static bool RenderFileSLD = true;
        public static bool RenderFileSMD = true;
        public static bool RenderFileOSD = true;
        public static bool RenderFileANM = true;
        public static bool PlaySmdMotion = false; // Map > Play Type 09 / 0D Motions
        public static bool PlayAnm = false; // View > Special Options > Play SMD Animation
        public static bool RenderFileBLK = true;
        public static bool RenderFileAVL = true;
        public static bool HideSmx = false; // View > Hide SMX: the room is shown as if it had no SMX records
        public static bool RenderFileCAM = true;
        public static bool RenderFileCAM_Zone = true;

        // whether CAM is included when loading a room's files (UI wiring pending - step 4)
        public static bool includeCAM = true;
        public static bool RenderFileRTP = true;
        // "Include RTP" checkbox state in SelectRoomForm's advanced auto-load menu (not wired yet)
        public static bool includeRTP = true;
        // hex/dec display mode for AVL_HexDecTypeConverter (used by CAM_HexDecTypeConverter too);
        // no menu toggle wired yet - defaults to hex display like NewAge, flip manually if needed
        public static bool AvlRenderDecimal = false;
        public static bool RenderFileLIT = true;
        public static bool RenderFileLIT_Groups = true;
        public static bool RenderFileLIT_Entrys = true;
        public static bool RenderFileEAR = true;
        public static bool RenderFileSAR = true;

        // EFF group display settings
        public static bool EFF_RenderTable7 = true;
        public static bool EFF_RenderTable8 = true;
        public static bool EFF_RenderTable9 = true;
        public static bool EFF_ShowOnlySelectedGroup = false;
        public static ushort EFF_SelectedGroup = 0;
        public static bool EFF_Use_Group_Position = false;

        // LIT group display settings
        public static bool LIT_ShowOnlySelectedGroup = false;
        public static ushort LIT_SelectedGroup = 0;
        // View > Light Options > Show In game: lights the room with the LIT data the way the game does (Re4Lit emulation)
        public static bool LightShowInGame = false;
        /// <summary>View > Light Options > Show Blur, Focus And Contrast (only together with Show In Game).</summary>
        public static bool LitScreenFilter = false;
        /// <summary>View > Light Options > Animate Lights: Show In Game also plays the movements of the light attributes.</summary>
        public static bool LightAnimate = true;
        public static bool EffShowInGame = false;
        public static bool EffAnimate = true;
        /// <summary>View > EFF Option > Hide Effect Screen: skips the effects drawn on the screen itself (screen space particles, full screen filters, screen rain).</summary>
        public static bool EffHideScreen = false;
        // View > SMX Options > Enable Swing And rot And Tex movement: plays the SMX motion of the room objects (the game does it)
        public static bool SmxEnableMotion = false;
        /// <summary>View > Special Options: cubes on the trigger zone corners, each one can be selected and moved.</summary>
        public static bool RenderTriggerZonePoints = false;
        /// <summary>View > Special Options (Player7z names only): padlocks and chains of the BadLock events on their doors.</summary>
        public static bool RenderBadLocks = false;
        public static bool UseMoreSpecialColors = false;
        public static bool RenderExtraWarpDoor = true;
        public static bool HideExtraExceptWarpDoor = false;

        //Etcmodel
        public static bool RenderEtcmodelUsingScale = false;


        public static bool TreeNodeRenderHexValues = false;

        // opção que muda no propetyGrid
        public static bool PropertyGridUseHexFloat = false;

        //search
        public static bool SearchFilterMode = true;


        #endregion


        #region patch Files, diretorios dos arquivos

        public static string FilePathESL = null;
        public static string FilePathETS = null;
        public static string FilePathITA = null;
        public static string FilePathAEV = null;
        public static string FilePathDSE = null;
        public static string FilePathCAM = null;
        public static string FilePathFSE = null;
        public static string FilePathSAR = null;
        public static string FilePathEAR = null;
        public static string FilePathESE = null;
        public static string FilePathEMI = null;
        public static string FilePathSHD = null;
        public static string FilePathSAT = null;
        public static string FilePathEAT = null;
        public static string FilePathSLD = null;
        public static string FilePathSMD = null;
        /// <summary>Edit Map Mode (Misc > Switch Edit Map Mode): no Select Room, only the map file formats, SMD lines as editable objects.</summary>
        public static bool EditMapMode = false;
        /// <summary>False: Edit Map Mode is hidden and cannot be entered. It comes back with an update of its own, set this to true.</summary>
        public static bool EditMapModeAvailable = false;
        public static string FilePathOSD = null;
        public static string FilePathANM = null;
        public static string FilePathMDT = null;
        public static string FilePathBLK = null;
        public static string FilePathAVL = null;
        public static string FilePathSMX = null;
        public static string FilePathRTP = null;
        public static string FilePathLIT = null;
        public static string FilePathEFFBLOB = null;

        #endregion

        // Render Options
        public static float FOV = 60f; // field of view (in degrees), float so transitions can be smoothly interpolated

        //opção de lista de inimigos extra sets.
        public static bool CreateEnemyExtraSegmentList = true;


        //cam grid
        public static bool CamGridEnable = false;
        public static int CamGridvalue = 100;


        // linguagens selecionaveis
        public static List<JSON.LangObjForList> Langs = new List<JSON.LangObjForList>();

        // treenode fonts
        public static Font TreeNodeFontText = Re4QuadExtremeEditor.src.AppFonts.JetBrainsMono(8.25F, System.Drawing.FontStyle.Bold);
        public static Font TreeNodeFontHex = Re4QuadExtremeEditor.src.AppFonts.JetBrainsMono(8.25F, System.Drawing.FontStyle.Bold);
        /// <summary>
        /// Re-creates the tree node fonts once the language is known (the static initializers above
        /// run before Configs.json is read, so they never saw Arabic mode).
        /// </summary>
        public static void RefreshTreeFonts()
        {
            TreeNodeFontText = Re4QuadExtremeEditor.src.AppFonts.TreeFont(8.25F, System.Drawing.FontStyle.Bold);
            TreeNodeFontHex = Re4QuadExtremeEditor.src.AppFonts.TreeFont(8.25F, System.Drawing.FontStyle.Bold);
        }

        //OpenGLVersion
        public static string OpenGLVersion = "";
        public static bool UseOldGL = false;

        // UI
        public static bool DarkMode = false;
        /// <summary>The third theme: the dark theme with pink colors, see DarkMode.Shade.</summary>
        public static bool PinkTheme = false;
        // FPS Limit menu value: 0 means "Unlimited" (VSync-paced, RenderLoop_Idle still applies
        // a 240 fps safety cap on top so an uncapped monitor/driver can't spin the render loop
        // unbounded); any other value (30/60/120/144/240) is a specific software-limited target
        // and disables VSync so the two pacing mechanisms don't fight each other - see
        // RenderLoop_Idle and BuildFpsLimitMenu in MainForm.cs. Was previously just a soft
        // "no practical cap" value (999) with nothing actually reading it every frame.
        public static int TargetFPS = 0;
        public static bool PerformanceMonitorEnabled = false;
        public static bool HideMoveCameraPage = false;
        public static bool AutoMoveToObjectOnTreeSelect = false;
        public static bool SelectWithLeftClick = false;
        /// <summary>Options > Save Show options: persist the View menu checkboxes between sessions.</summary>
        public static bool SaveShowOptions = false;
        public static bool WelcomeShown = false;
        public static PanelSide PanelSide = PanelSide.Left;

        // Last used directory
        public static string LastDirectory = null;
        public static string LastDirectoryESL = null;
        public static string LastDirectoryETS = null;
        public static string LastDirectoryITA = null;
        public static string LastDirectoryAEV = null;
        public static string LastDirectoryDSE = null;
        public static string LastDirectoryFSE = null;
        public static string LastDirectorySAR = null;
        public static string LastDirectoryEAR = null;
        public static string LastDirectoryEMI = null;
        public static string LastDirectoryAVL = null;
        public static string LastDirectorySMX = null;
        public static string LastDirectoryCAM = null;
        public static string LastDirectoryRTP = null;
        public static string LastDirectoryESE = null;
        public static string LastDirectoryLIT = null;
        public static string LastDirectoryEFFBLOB = null;
        public static string LastProjectPath = null;
        public static bool IsProjectActive = false;

    }
}
