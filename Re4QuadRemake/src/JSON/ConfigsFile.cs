using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.IO;
using System.Drawing;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.JSON
{
    static class ConfigsFile
    {

        public static void writeConfigsFile(string filename, Configs config)
        {
            JObject entry = new JObject();
            entry["xfileDiretory"] = config.xfileDiretory;
            entry["xscrDiretory"] = config.xscrDiretory;
            entry["DirectoryUHDRE4"] = config.DirectoryUHDRE4;
            entry["SkyColor"] = config.SkyColor.ToArgb().ToString("X8");

            // colocar novas configurações aqui;
            entry["FrationalSymbol"] = (int)config.FrationalSymbol;
            entry["FrationalAmount"] = config.FrationalAmount;

            entry["ItemDisableRotationAll"] = config.ItemDisableRotationAll;
            entry["ItemDisableRotationIfXorYorZequalZero"] = config.ItemDisableRotationIfXorYorZequalZero;
            entry["ItemDisableRotationIfZisNotGreaterThanZero"] = config.ItemDisableRotationIfZisNotGreaterThanZero;
            entry["ItemRotationCalculationDivider"] = config.ItemRotationCalculationDivider;
            entry["ItemRotationCalculationMultiplier"] = config.ItemRotationCalculationMultiplier;
            entry["ItemRotationOrder"] = (int)config.ItemRotationOrder;

            entry["LoadModelIta"] = (int)config.LoadModelIta;
            entry["LoadModelEts"] = (int)config.LoadModelEts;
            entry["LoadModelEnemyBin"] = config.LoadModelEnemyBin;
            entry["KeepOriginalImageResolution"] = config.KeepOriginalImageResolution;


            entry["LoadLangTranslation"] = config.LoadLangTranslation;
            entry["LangID"] = config.LangID;

            entry["ForceUseModernOpenGL"] = config.ForceUseModernOpenGL;
            entry["ForceUseOldOpenGL"] = config.ForceUseOldOpenGL;

            entry["DarkMode"] = config.DarkMode;
            entry["TargetFPS"] = config.TargetFPS;
            entry["PerformanceMonitorEnabled"] = config.PerformanceMonitorEnabled;
            entry["UseSplitHexDecimal"] = config.UseSplitHexDecimal;
            entry["RestoreEditorSession"] = config.RestoreEditorSession;
            entry["AutoExpandLinkedEntries"] = config.AutoExpandLinkedEntries;
            entry["PinkTheme"] = config.PinkTheme;
            entry["KeepMenusOpen"] = config.KeepMenusOpen;
            entry["ShowGamePathInSelectRoom"] = config.ShowGamePathInSelectRoom;
            entry["RememberLoadFiles"] = config.RememberLoadFiles;
            entry["ChooseSaveAllFiles"] = config.ChooseSaveAllFiles;
            entry["TreePanelWidth"] = config.TreePanelWidth;
            entry["MdtLanguage"] = config.MdtLanguage;
            entry["MdtSopMode"] = config.MdtSopMode;
            if (config.MenuOrder != null) entry["MenuOrder"] = JObject.FromObject(config.MenuOrder);
            if (config.RoomFileTypesToLoad != null) entry["RoomFileTypesToLoad"] = JArray.FromObject(config.RoomFileTypesToLoad);
            if (config.RememberedSession != null) entry["RememberedSession"] = JObject.FromObject(config.RememberedSession);
            entry["CtrlSaveFiles"] = JObject.FromObject(config.CtrlSaveFiles);
            entry["ViewportControls"] = JObject.FromObject(config.ViewportControls);
            entry["HideMoveCameraPage"] = config.HideMoveCameraPage;
            entry["AutoMoveToObjectOnTreeSelect"] = config.AutoMoveToObjectOnTreeSelect;
            entry["SelectWithLeftClick"] = config.SelectWithLeftClick;
            entry["WelcomeShown"] = config.WelcomeShown;
            entry["Name"] = config.Name ?? "";
            entry["DeveloperLogs"] = config.DeveloperLogs;
            entry["GizmoSize"] = config.GizmoSize;
            entry["DefaultsVersion"] = Configs.CurrentDefaultsVersion;
            entry["PANELSIDE"] = config.PanelSide.ToString();
            entry["EDITMAPMODE"] = config.EditMapMode;
            entry["LastDirectory"] = config.LastDirectory;

            entry["LastDirectoryESL"] = config.LastDirectoryESL;
            entry["LastDirectoryETS"] = config.LastDirectoryETS;
            entry["LastDirectoryITA"] = config.LastDirectoryITA;
            entry["LastDirectoryAEV"] = config.LastDirectoryAEV;
            entry["LastDirectoryDSE"] = config.LastDirectoryDSE;
            entry["LastDirectoryFSE"] = config.LastDirectoryFSE;
            entry["LastDirectorySAR"] = config.LastDirectorySAR;
            entry["LastDirectoryEAR"] = config.LastDirectoryEAR;
            entry["LastDirectoryEMI"] = config.LastDirectoryEMI;
            entry["LastDirectoryAVL"] = config.LastDirectoryAVL;
            entry["LastDirectorySMX"] = config.LastDirectorySMX;
            entry["LastDirectoryCAM"] = config.LastDirectoryCAM;
            entry["LastDirectoryRTP"] = config.LastDirectoryRTP;
            entry["LastDirectoryESE"] = config.LastDirectoryESE;
            entry["LastDirectoryLIT"] = config.LastDirectoryLIT;
            entry["LastDirectoryEFFBLOB"] = config.LastDirectoryEFFBLOB;
            entry["LastProjectPath"] = config.LastProjectPath;

            entry["SaveShowOptions"] = config.SaveShowOptions;
            JObject showState = new JObject();
            if (config.ShowOptionsState != null)
            {
                foreach (var kv in config.ShowOptionsState) showState[kv.Key] = kv.Value;
            }
            entry["ShowOptionsState"] = showState;

            JObject o = new JObject();
            o["Configs"] = entry;
            try
            {
                Class.SafeFileWriter.Save(filename, stream =>
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true))
                        writer.Write(o.ToString());
                });
            }
            catch (Exception)
            {
            }
            
        }

        public static Configs parseConfigs(string filename)
        {
            Configs config = Utils.GetDefaultConfigs();
            if (File.Exists(filename))
            {
                string json = File.ReadAllText(filename);
                JObject o = JObject.Parse(json);
                if (o["Configs"] != null)
                {
                    JObject oConfigs = (JObject)o["Configs"];

                    if (oConfigs["xfileDiretory"] != null)
                    {
                        config.xfileDiretory = oConfigs["xfileDiretory"].ToString();
                    }

                    if (oConfigs["xscrDiretory"] != null)
                    {
                        config.xscrDiretory = oConfigs["xscrDiretory"].ToString();
                    }

                    if (oConfigs["DirectoryUHDRE4"] != null)
                    {
                        config.DirectoryUHDRE4 = oConfigs["DirectoryUHDRE4"].ToString();

                        // this path used to be written for everybody: without a game there the user never chose it
                        if (config.DirectoryUHDRE4.TrimEnd('\\') == @"C:\Program Files (x86)\Steam\steamapps\common\Resident Evil 4" && !Directory.Exists(config.DirectoryUHDRE4))
                        {
                            config.DirectoryUHDRE4 = "";
                        }
                    }

                    if (oConfigs["SkyColor"] != null)
                    {
                        try
                        {
                            config.SkyColor = Color.FromArgb(int.Parse(oConfigs["SkyColor"].ToString(), System.Globalization.NumberStyles.HexNumber));
                        }
                        catch (Exception)
                        {
                        }
                      
                    }


                    // colocar novas configurações aqui;

                    if (oConfigs["FrationalSymbol"] != null)
                    {
                        int value = 0;
                        try
                        {
                            value = int.Parse(oConfigs["FrationalSymbol"].ToString(), System.Globalization.NumberStyles.Number);
                        }
                        catch (Exception)
                        {
                        }
                        if (value > 3)
                        {
                            value = 0;
                        }
                        else if (value < 0)
                        {
                            value = 0;
                        }

                        config.FrationalSymbol = (Class.Enums.ConfigFrationalSymbol)value;
                    }

                    if (oConfigs["FrationalAmount"] != null)
                    {
                        int value = 9;
                        try
                        {
                            value = int.Parse(oConfigs["FrationalAmount"].ToString(), System.Globalization.NumberStyles.Number);
                        }
                        catch (Exception)
                        {
                        }
                        if (value > 9)
                        {
                            value = 9;
                        }
                        else if (value < 4)
                        {
                            value = 4;
                        }
                        config.FrationalAmount = value;
                    }

                    if (oConfigs["ItemDisableRotationAll"] != null)
                    {
                        try
                        {
                            config.ItemDisableRotationAll = bool.Parse(oConfigs["ItemDisableRotationAll"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                       
                    }

                    if (oConfigs["ItemDisableRotationIfXorYorZequalZero"] != null)
                    {
                        try
                        {
                            config.ItemDisableRotationIfXorYorZequalZero = bool.Parse(oConfigs["ItemDisableRotationIfXorYorZequalZero"].ToString());
                        }
                        catch (Exception)
                        {
                        }

                    }

                    if (oConfigs["ItemDisableRotationIfZisNotGreaterThanZero"] != null)
                    {
                        try
                        {
                            config.ItemDisableRotationIfZisNotGreaterThanZero = bool.Parse(oConfigs["ItemDisableRotationIfZisNotGreaterThanZero"].ToString());
                        }
                        catch (Exception)
                        {
                        }

                    }


                    if (oConfigs["ItemRotationCalculationDivider"] != null)
                    {
                        try
                        {
                            config.ItemRotationCalculationDivider = float.Parse(oConfigs["ItemRotationCalculationDivider"].ToString(), System.Globalization.NumberStyles.Float);
                        }
                        catch (Exception)
                        {
                        }

                    }

                    if (oConfigs["ItemRotationCalculationMultiplier"] != null)
                    {
                        try
                        {
                            config.ItemRotationCalculationMultiplier = float.Parse(oConfigs["ItemRotationCalculationMultiplier"].ToString(), System.Globalization.NumberStyles.Float);
                        }
                        catch (Exception)
                        {
                        }

                    }

                    if (oConfigs["ItemRotationOrder"] != null)
                    {
                        int value = 0;
                        try
                        {
                            value = int.Parse(oConfigs["ItemRotationOrder"].ToString(), System.Globalization.NumberStyles.Number);
                        }
                        catch (Exception)
                        {
                        }
                        if (value > 14)
                        {
                            value = 0;
                        }
                        else if (value < 0)
                        {
                            value = 0;
                        }
                        config.ItemRotationOrder = (Class.Enums.ObjRotationOrder)value;
                    }

                    if (oConfigs["LoadModelIta"] != null)
                    {
                        int value = 0;
                        try
                        {
                            value = int.Parse(oConfigs["LoadModelIta"].ToString(), System.Globalization.NumberStyles.Number);
                        }
                        catch (Exception)
                        {
                        }
                        if (value > 3 || value < 0)
                        {
                            value = 0;
                        }
                        config.LoadModelIta = (Class.Enums.LoadModelItaMode)value;
                    }

                    if (oConfigs["LoadModelEnemyBin"] != null)
                    {
                        bool bin;
                        config.LoadModelEnemyBin = bool.TryParse(oConfigs["LoadModelEnemyBin"].ToString(), out bin) && bin;
                    }

                    if (oConfigs["LoadModelEts"] != null)
                    {
                        int value = 0;
                        try
                        {
                            value = int.Parse(oConfigs["LoadModelEts"].ToString(), System.Globalization.NumberStyles.Number);
                        }
                        catch (Exception)
                        {
                        }
                        if (value > 3 || value < 0)
                        {
                            value = 0;
                        }
                        config.LoadModelEts = (Class.Enums.LoadModelEtsMode)value;
                    }


                    if (oConfigs["LoadLangTranslation"] != null)
                    {
                        try
                        {
                            config.LoadLangTranslation = bool.Parse(oConfigs["LoadLangTranslation"].ToString());
                        }
                        catch (Exception)
                        {
                        }

                    }

                    if (oConfigs["LangID"] != null)
                    {
                        config.LangID = oConfigs["LangID"].ToString();
                    }


                    //2023-01-22

                    if (oConfigs["ForceUseModernOpenGL"] != null)
                    {
                        try
                        {
                            config.ForceUseModernOpenGL = bool.Parse(oConfigs["ForceUseModernOpenGL"].ToString());
                        }
                        catch (Exception)
                        {
                        }

                    }

                    if (oConfigs["ForceUseOldOpenGL"] != null)
                    {
                        try
                        {
                            config.ForceUseOldOpenGL = bool.Parse(oConfigs["ForceUseOldOpenGL"].ToString());
                        }
                        catch (Exception)
                        {
                        }

                    }

                    if (oConfigs["DarkMode"] != null)
                    {
                        try
                        {
                            config.DarkMode = bool.Parse(oConfigs["DarkMode"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }

                    config.EditMapMode = false;
                    if (oConfigs["EDITMAPMODE"] != null)
                    {
                        try { config.EditMapMode = Convert.ToBoolean(oConfigs["EDITMAPMODE"].ToString()); }
                        catch (Exception) { config.EditMapMode = false; }
                    }
                    if (oConfigs["PANELSIDE"] != null)
                    {
                        try
                        {
                            config.PanelSide = (PanelSide)Enum.Parse(typeof(PanelSide), oConfigs["PANELSIDE"].ToString(), true);
                        }
                        catch (Exception)
                        {
                            config.PanelSide = PanelSide.Left;
                        }
                    }

                    if (oConfigs["TargetFPS"] != null)
                    {
                        try
                        {
                            config.TargetFPS = int.Parse(oConfigs["TargetFPS"].ToString(), System.Globalization.NumberStyles.Number);
                        }
                        catch (Exception)
                        {
                        }
                    }

                    if (oConfigs["KeepOriginalImageResolution"] != null)
                    {
                        try
                        {
                            config.KeepOriginalImageResolution = bool.Parse(oConfigs["KeepOriginalImageResolution"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }

                    if (oConfigs["PerformanceMonitorEnabled"] != null)
                    {
                        try
                        {
                            config.PerformanceMonitorEnabled = bool.Parse(oConfigs["PerformanceMonitorEnabled"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }


                    if (bool.TryParse((string)oConfigs["UseSplitHexDecimal"], out bool useSplit)) config.UseSplitHexDecimal = useSplit;
                    if (bool.TryParse((string)oConfigs["RestoreEditorSession"], out bool restore)) config.RestoreEditorSession = restore;
                    if (bool.TryParse((string)oConfigs["AutoExpandLinkedEntries"], out bool expandLinks)) config.AutoExpandLinkedEntries = expandLinks;
                    if (bool.TryParse((string)oConfigs["PinkTheme"], out bool pink)) config.PinkTheme = pink;
                    // the first build with these three had them on: its saved values are not a choice of the user
                    int.TryParse((string)oConfigs["DefaultsVersion"], out int savedDefaults);
                    bool offByDefault = savedDefaults >= 2;
                    if (offByDefault && bool.TryParse((string)oConfigs["KeepMenusOpen"], out bool keepMenus)) config.KeepMenusOpen = keepMenus;
                    if (offByDefault && bool.TryParse((string)oConfigs["ShowGamePathInSelectRoom"], out bool showPath)) config.ShowGamePathInSelectRoom = showPath;
                    if (offByDefault && bool.TryParse((string)oConfigs["RememberLoadFiles"], out bool rememberFiles)) config.RememberLoadFiles = rememberFiles;
                    if (bool.TryParse((string)oConfigs["ChooseSaveAllFiles"], out bool chooseSave)) config.ChooseSaveAllFiles = chooseSave;
                    if (int.TryParse((string)oConfigs["TreePanelWidth"], out int treeWidth)) config.TreePanelWidth = treeWidth;
                    if (int.TryParse((string)oConfigs["MdtLanguage"], out int mdtLanguage) && mdtLanguage >= 0 && mdtLanguage < 8) config.MdtLanguage = mdtLanguage;
                    if (bool.TryParse((string)oConfigs["MdtSopMode"], out bool sopMode)) config.MdtSopMode = sopMode;
                    try { config.MenuOrder = oConfigs["MenuOrder"]?.ToObject<Dictionary<string, List<string>>>(); } catch (JsonException) { }
                    try { config.RoomFileTypesToLoad = oConfigs["RoomFileTypesToLoad"]?.ToObject<List<string>>(); } catch (JsonException) { }
                    try { config.RememberedSession = oConfigs["RememberedSession"]?.ToObject<EditorSession>(); } catch (JsonException) { }
                    try { config.CtrlSaveFiles = oConfigs["CtrlSaveFiles"]?.ToObject<Dictionary<string, bool>>() ?? config.CtrlSaveFiles; } catch (JsonException) { }
                    try { config.ViewportControls = oConfigs["ViewportControls"]?.ToObject<Dictionary<string, int>>() ?? config.ViewportControls; } catch (JsonException) { }

                    if (oConfigs["HideMoveCameraPage"] != null)
                    {
                        try
                        {
                            config.HideMoveCameraPage = bool.Parse(oConfigs["HideMoveCameraPage"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }

                    if (oConfigs["AutoMoveToObjectOnTreeSelect"] != null)
                    {
                        try
                        {
                            config.AutoMoveToObjectOnTreeSelect = bool.Parse(oConfigs["AutoMoveToObjectOnTreeSelect"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }

                    if (oConfigs["SelectWithLeftClick"] != null)
                    {
                        try
                        {
                            config.SelectWithLeftClick = bool.Parse(oConfigs["SelectWithLeftClick"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }

                    if (oConfigs["SaveShowOptions"] != null)
                    {
                        try { config.SaveShowOptions = bool.Parse(oConfigs["SaveShowOptions"].ToString()); } catch (Exception) { }
                    }

                    if (oConfigs["ShowOptionsState"] is JObject oShowState)
                    {
                        var state = new System.Collections.Generic.Dictionary<string, bool>();
                        foreach (var prop in oShowState.Properties())
                        {
                            try { state[prop.Name] = bool.Parse(prop.Value.ToString()); } catch (Exception) { }
                        }
                        config.ShowOptionsState = state;
                    }

                    if (oConfigs["Name"] != null)
                    {
                        try { config.Name = oConfigs["Name"].ToString(); } catch (Exception) { }
                    }

                    // a file from before the default name: an empty name there was never chosen by the user
                    int defaults = 0;
                    if (oConfigs["DefaultsVersion"] != null) { int.TryParse(oConfigs["DefaultsVersion"].ToString(), out defaults); }
                    if (defaults < 1 && string.IsNullOrWhiteSpace(config.Name)) { config.Name = SldPreview.DefaultName; }

                    int gizmoSize;
                    if (oConfigs["GizmoSize"] != null && int.TryParse(oConfigs["GizmoSize"].ToString(), out gizmoSize))
                    {
                        config.GizmoSize = Class.Gizmo.LimitSize(gizmoSize);
                    }

                    if (oConfigs["DeveloperLogs"] != null)
                    {
                        try { config.DeveloperLogs = bool.Parse(oConfigs["DeveloperLogs"].ToString()); } catch (Exception) { }
                    }

                    if (oConfigs["WelcomeShown"] != null)
                    {
                        try
                        {
                            config.WelcomeShown = bool.Parse(oConfigs["WelcomeShown"].ToString());
                        }
                        catch (Exception)
                        {
                        }
                    }

                    if (oConfigs["LastDirectory"] != null)
                    {
                        config.LastDirectory = oConfigs["LastDirectory"].ToString();
                    }

                    if (oConfigs["LastDirectoryESL"] != null) { config.LastDirectoryESL = oConfigs["LastDirectoryESL"].ToString(); }
                    if (oConfigs["LastDirectoryETS"] != null) { config.LastDirectoryETS = oConfigs["LastDirectoryETS"].ToString(); }
                    if (oConfigs["LastDirectoryITA"] != null) { config.LastDirectoryITA = oConfigs["LastDirectoryITA"].ToString(); }
                    if (oConfigs["LastDirectoryAEV"] != null) { config.LastDirectoryAEV = oConfigs["LastDirectoryAEV"].ToString(); }
                    if (oConfigs["LastDirectoryDSE"] != null) { config.LastDirectoryDSE = oConfigs["LastDirectoryDSE"].ToString(); }
                    if (oConfigs["LastDirectoryFSE"] != null) { config.LastDirectoryFSE = oConfigs["LastDirectoryFSE"].ToString(); }
                    if (oConfigs["LastDirectorySAR"] != null) { config.LastDirectorySAR = oConfigs["LastDirectorySAR"].ToString(); }
                    if (oConfigs["LastDirectoryEAR"] != null) { config.LastDirectoryEAR = oConfigs["LastDirectoryEAR"].ToString(); }
                    if (oConfigs["LastDirectoryEMI"] != null) { config.LastDirectoryEMI = oConfigs["LastDirectoryEMI"].ToString(); }
                    if (oConfigs["LastDirectoryAVL"] != null) { config.LastDirectoryAVL = oConfigs["LastDirectoryAVL"].ToString(); }
                    if (oConfigs["LastDirectorySMX"] != null) { config.LastDirectorySMX = oConfigs["LastDirectorySMX"].ToString(); }
                    if (oConfigs["LastDirectoryCAM"] != null) { config.LastDirectoryCAM = oConfigs["LastDirectoryCAM"].ToString(); }
                    if (oConfigs["LastDirectoryRTP"] != null) { config.LastDirectoryRTP = oConfigs["LastDirectoryRTP"].ToString(); }
                    if (oConfigs["LastDirectoryESE"] != null) { config.LastDirectoryESE = oConfigs["LastDirectoryESE"].ToString(); }
                    if (oConfigs["LastDirectoryLIT"] != null) { config.LastDirectoryLIT = oConfigs["LastDirectoryLIT"].ToString(); }
                    if (oConfigs["LastDirectoryEFFBLOB"] != null) { config.LastDirectoryEFFBLOB = oConfigs["LastDirectoryEFFBLOB"].ToString(); }
                    if (oConfigs["LastProjectPath"] != null) { config.LastProjectPath = oConfigs["LastProjectPath"].ToString(); }

                }

            }
            return config;
        }



    }
}
