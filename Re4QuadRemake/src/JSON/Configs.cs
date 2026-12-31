using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.JSON
{
    /// <summary>
    /// Representa o arquivo de configurações json, nas quais são replicadas na classe Globals;
    /// </summary>
    public class Configs
    {
        public string xscrDiretory { get; set; }
        public string DirectoryUHDRE4 { get; set; }

        public string xfileDiretory { get; set; }

        public Color SkyColor { get; set; }


        // colocar novas configurões aqui;

        // floats
        public ConfigFrationalSymbol FrationalSymbol { get; set; }
        public int FrationalAmount { get; set; }

        //items rotations
        public bool ItemDisableRotationAll { get; set; }
        public bool ItemDisableRotationIfXorYorZequalZero { get; set; }
        public bool ItemDisableRotationIfZisNotGreaterThanZero { get; set; }
        public ObjRotationOrder ItemRotationOrder { get; set; }
        public float ItemRotationCalculationMultiplier { get; set; }
        public float ItemRotationCalculationDivider { get; set; }

        // load models
        public LoadModelItaMode LoadModelIta { get; set; }
        public LoadModelEtsMode LoadModelEts { get; set; }
        public bool LoadModelEnemyBin { get; set; }
        public bool KeepOriginalImageResolution { get; set; }

        // lang
        public bool LoadLangTranslation { get; set; }
        public string LangID { get; set; }

        // openGL mode Version
        public bool ForceUseOldOpenGL { get; set; }
        public bool ForceUseModernOpenGL { get; set; }

        // UI
        public bool DarkMode { get; set; }
        public int TargetFPS { get; set; }
        public bool PerformanceMonitorEnabled { get; set; }
        public bool HideMoveCameraPage { get; set; }
        public bool UseSplitHexDecimal { get; set; } = true;
        public bool RestoreEditorSession { get; set; }
        public bool AutoExpandLinkedEntries { get; set; }
        public bool PinkTheme { get; set; } // only with DarkMode
        public bool KeepMenusOpen { get; set; }
        public bool ShowGamePathInSelectRoom { get; set; }
        public bool RememberLoadFiles { get; set; }
        public bool ChooseSaveAllFiles { get; set; } // check boxes of the Save menu
        public int MdtLanguage { get; set; } = 1; // of the message lists, 1 = English (File_MDT_Group.LanguageNames)
        public bool MdtSopMode { get; set; } // MDT Editor: codes as bytes, {0x0300}
        public Dictionary<string, List<string>> MenuOrder { get; set; } // Options > UI Editor, see Class/MenuOrder.cs
        public int TreePanelWidth { get; set; } // 0 = never changed by the user
        public EditorSession RememberedSession { get; set; }
        public List<string> RoomFileTypesToLoad { get; set; }
        public Dictionary<string, bool> CtrlSaveFiles { get; set; } = new Dictionary<string, bool>();
        public Dictionary<string, int> ViewportControls { get; set; } = new Dictionary<string, int>();
        public bool AutoMoveToObjectOnTreeSelect { get; set; }
        public bool SelectWithLeftClick { get; set; }
        public bool WelcomeShown { get; set; }
        public PanelSide PanelSide { get; set; }
        public bool EditMapMode { get; set; }
        public string LastDirectory { get; set; }
        public string LastDirectoryESL { get; set; }
        public string LastDirectoryETS { get; set; }
        public string LastDirectoryITA { get; set; }
        public string LastDirectoryAEV { get; set; }
        public string LastDirectoryDSE { get; set; }
        public string LastDirectoryFSE { get; set; }
        public string LastDirectorySAR { get; set; }
        public string LastDirectoryEAR { get; set; }
        public string LastDirectoryEMI { get; set; }
        public string LastDirectoryAVL { get; set; }
        public string LastDirectorySMX { get; set; }
        public string LastDirectoryCAM { get; set; }
        public string LastDirectoryRTP { get; set; }
        public string LastDirectoryESE { get; set; }
        public string LastDirectoryLIT { get; set; }
        public string LastDirectoryEFFBLOB { get; set; }
        public string LastProjectPath { get; set; }

        /// <summary>When true, the checked state of the View menu options is saved and restored at startup.</summary>
        public bool SaveShowOptions { get; set; }
        /// <summary>Saved checked state of the View menu options (menu item name -> checked).</summary>
        public System.Collections.Generic.Dictionary<string, bool> ShowOptionsState { get; set; }

        /// <summary>Writes the EFF / LIT / EMXX diagnostics to the LOG folder (Options > Developer). Off by default.</summary>
        public bool DeveloperLogs { get; set; }

        /// <summary>Modder name chosen in Options > Developer. Player7z by default; the known names unlock extra features (see SldPreview).</summary>
        public string Name { get; set; }

        /// <summary>Size of the move / rotate / scale handles, in percent.</summary>
        public int GizmoSize { get; set; }

        /// <summary>Version of the defaults the file was written with. 0 (missing): older than the default name.</summary>
        public int DefaultsVersion { get; set; }
        public const int CurrentDefaultsVersion = 2;
    }
}
