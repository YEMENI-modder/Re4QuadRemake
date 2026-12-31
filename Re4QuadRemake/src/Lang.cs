using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src
{
   public static class Lang
    {
        /// <summary>
        /// indica se uma tradução foi carregado, se as janelas devem trocar de texto
        /// </summary>
        public static bool LoadedTranslation = false;

        /// <summary>Goes up when the language changes while the program runs: lists of texts that are kept have to be made again.</summary>
        public static int Version { get; private set; }

        /// <summary>Back to the internal English texts, before another language file is read.</summary>
        public static void Reset()
        {
            Version++;
            LoadedTranslation = false;
            AttributeText.Clear();
            StartAttributeTexts();
            StartOthersTexts(); // clears Text
            StartTexts();
            Strings.Clear();
            Player7z.Clear();
            MissingStrings.Clear();
            Lists.Enemy.Clear();
            Lists.EtcModel.Clear();
            Lists.Item.Clear();
            Lists.Room.Clear();
        }

        /// <summary>
        /// textos do programa e da tradução carragada, parte dos atributos das Propriedades
        /// </summary>
        public static Dictionary<aLang, string> AttributeText = new Dictionary<aLang, string>();
        /// <summary>
        /// textos do programa e da tradução carragada
        /// </summary>
        public static Dictionary<eLang, string> Text = new Dictionary<eLang, string>();


        /// <summary>
        /// variavel com as traduções das listas, sendo (KeyValuePair  Name, Description  )
        /// </summary>
        public static (
            Dictionary<string, KeyValuePair<string, string>> Enemy,
            Dictionary<string, KeyValuePair<string, string>> EtcModel,
            Dictionary<string, KeyValuePair<string, string>> Item,
            Dictionary<string, KeyValuePair<string, string>> Room
            ) Lists = (
            new Dictionary<string, KeyValuePair<string, string>>(), 
            new Dictionary<string, KeyValuePair<string, string>>(), 
            new Dictionary<string, KeyValuePair<string, string>>(), 
            new Dictionary<string, KeyValuePair<string, string>>()
            );



        public static string GetAttributeText(aLang Id) 
        {
            if (AttributeText.ContainsKey(Id))
            {
                return AttributeText[Id];
            }
            if (DefaultAttributeText.ContainsKey(Id))
            {
                return DefaultAttributeText[Id];
            }
            return "";
        }

        /// <summary>
        /// Built-in fallback display names, used when no external translation file is loaded
        /// (AttributeText is empty/missing the key) so properties don't fall back to their
        /// raw internal C# names (e.g. "ESL_HX03") in the PropertyGrid. Only entries that
        /// need a friendlier name than the internal one are listed here; anything not present
        /// still falls through to GetAttributeText's "" -> PropertyGrid uses the property name.
        /// </summary>
        public static readonly Dictionary<aLang, string> DefaultAttributeText = new Dictionary<aLang, string>
        {
            // ESL (enemy)
            { aLang.ESL_HX03_Byte_Name, "Action" },
            { aLang.ESL_HX03_ActionList_Name, "Action List (03)" },
            { aLang.ESL_HX04_Byte_Name, "Linked to Action (04)" },
            { aLang.ESL_HX05_Byte_Name, "Equip 1" },
            { aLang.ESL_HX06_Byte_Name, "Equip 2" },
            { aLang.ESL_HX07_Byte_Name, "Weapons" },
            { aLang.ESL_Equip1_List_Name, "Equip 1 List (05)" },
            { aLang.ESL_Equip2_List_Name, "Equip 2 List (06)" },
            { aLang.ESL_Weapon_List_Name, "Weapon List (07)" },

            // AEV/ITA (special)
            { aLang.Unknown_KG_Byte_DisplayName, "Active type" },
            { aLang.Unknown_LI_Byte_DisplayName, "Trigger Type" },
            { aLang.Unknown_NO_Byte_DisplayName, "Priority" },
            { aLang.Unknown_LO_Byte_DisplayName, "Target Type" },

            // Snake Option
            { aLang.SnakeOptionCategory, "Snake Option" },
            { aLang.Snake_IsEnable_Name, "Is Enable" },
            { aLang.Snake_IsEnable_List_Name, "Is Enable List" },
            { aLang.Snake_EnemyId_Name, "Enemy id" },
            { aLang.Snake_EnemyId_Hex_Name, "Enemy id (Hex)" },
            { aLang.Snake_EnemyId_List_Name, "Enemy id List" },
            { aLang.Snake_Action_Name, "Action" },
            { aLang.Snake_ActionList_Name, "Action List" },
            { aLang.Snake_LinkedToAction_Name, "Linked to Action" },
            { aLang.Snake_Equip1_Name, "Equip 1" },
            { aLang.Snake_Equip2_Name, "Equip 2" },
            { aLang.Snake_Weapons_Name, "Weapons" },
            { aLang.Snake_LifeAmount_Name, "Life amount" },
            { aLang.Snake_ItemIdLinked_Name, "Item id linked" },
        };
        private static bool defaultTextsLoaded = false;
        public static string GetText(eLang Id)
        {
            if (Text.ContainsKey(Id))
            {
                return Text[Id];
            }
            // No translation loaded yet (e.g. InitializeComponent of a form): fill the built-in English defaults once.
            if (!defaultTextsLoaded && Text.Count == 0)
            {
                defaultTextsLoaded = true;
                StartOthersTexts();
                if (Text.ContainsKey(Id))
                {
                    return Text[Id];
                }
            }
            return "";
        }
        /// <summary>English text of the code -> its translation: "Strings" of the language file. For texts that have no key of their own.</summary>
        public static readonly Dictionary<string, string> Strings = new Dictionary<string, string>();
        /// <summary>Field help of the Player7z events, by the keys of Player7zHelp.Fields: "Player7z" of the language file.</summary>
        public static readonly Dictionary<string, string> Player7z = new Dictionary<string, string>();
        /// <summary>What T could not find in the loaded language file.</summary>
        internal static readonly HashSet<string> MissingStrings = new HashSet<string>();

        /// <summary>
        /// Translates a text by its English. A text with a number ("Item 3 ID") can be in the file once, as "Item {0} ID".
        /// Without a translation the English comes back.
        /// </summary>
        public static string T(string english)
        {
            string text;
            if (string.IsNullOrEmpty(english) || Strings.Count == 0) return english;
            if (Strings.TryGetValue(english, out text)) return text.Length == 0 ? english : text;
            System.Text.RegularExpressions.Match number = System.Text.RegularExpressions.Regex.Match(english, @"\d+");
            if (number.Success && Strings.TryGetValue(english.Substring(0, number.Index) + "{0}" + english.Substring(number.Index + number.Length), out text) && text.Length != 0)
                return text.Replace("{0}", number.Value);
            MissingStrings.Add(english);
            return english;
        }

        /// <summary>T for a text with places: T("{0} was not found", name).</summary>
        public static string T(string english, params object[] values) { return string.Format(T(english), values); }

        /// <summary>
        /// Same as GetText, but never returns an empty text: if the loaded translation has the key
        /// missing/blank, the English fallback is returned. Used for UI captions that must never vanish.
        /// </summary>
        public static string GetTextOr(eLang Id, string fallback)
        {
            string t = GetText(Id);
            return string.IsNullOrWhiteSpace(t) ? fallback : t;
        }
        public static void GetText(eLang Id, ref string text)
        {
            if (Text.ContainsKey(Id))
            {
                text = Text[Id];
            }
        }
        public static void SetAttributeText(aLang Id, string text) 
        {
            if (AttributeText.ContainsKey(Id))
            {
                AttributeText[Id] = text;
            }
            else 
            {
                AttributeText.Add(Id, text);
            }
        }
        public static void SetText(eLang Id, string text)
        {
            if (Text.ContainsKey(Id))
            {
                Text[Id] = text;
            }
            else
            {
                Text.Add(Id, text);
            }
        }

        /// <summary>
        /// A language file of an older version can ask for more values ({3}) than the program gives now, and string.Format fails then.
        /// Such a text is not used, the English one stays.
        /// </summary>
        internal static bool FitsPlaces(string english, string translation)
        {
            return Places(translation).IsSubsetOf(Places(english));
        }

        private static HashSet<string> Places(string text)
        {
            return new HashSet<string>(System.Text.RegularExpressions.Regex.Matches(text ?? "", @"\{(\d+)").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value));
        }

        /// <summary>
        /// adicionas os textos dos atributos, das propriedades
        /// </summary>
        public static void StartAttributeTexts()
        {
            AttributeText.Add(aLang.NoneText, "");

            // float number
            AttributeText.Add(aLang.ListBoxFloatTypeEnable, "Use Hex Float");
            AttributeText.Add(aLang.ListBoxFloatTypeDisable, "Use Dec Float");

            AttributeText.Add(aLang.FloatTypeCategory, "Float Type");
            AttributeText.Add(aLang.FloatType_DisplayName, "Float Type");
            AttributeText.Add(aLang.FloatType_Description, "Changes the display mode of float type fields"); //

            // special types
            AttributeText.Add(aLang.SpecialType00_GeneralPurpose, "00: General Purpose");
            AttributeText.Add(aLang.SpecialType01_WarpDoor, "01: Warp Door");
            AttributeText.Add(aLang.SpecialType02_CutSceneEvents, "02: CutScene Or Events");
            AttributeText.Add(aLang.P7z_Type02Kind_DisplayName, "P7z: Type 02 Kind");
            AttributeText.Add(aLang.P7z_Type02Kind_Description, "SFD Movie plays a .sfd from BIO4\\SideLoad\\Room\\rXXX and needs the Player7z patch. Choosing it clears the reserved fields (offsets 60 to 98). Only for the main 0000.AEV of the room.");
            AttributeText.Add(aLang.P7z_Type0FKind_DisplayName, "P7z: Type 0F Kind");
            AttributeText.Add(aLang.P7z_Type0FKind_Description, "SMD Animation plays a record of the ANM file of the room (BIO4\\SideLoad\\Room\\rXXX\\0000.ANM) and needs the Player7z patch \"Type 0F SMD Animations\". Choosing it resets offsets 5C to 98 to a plain repeatable button.");
            AttributeText.Add(aLang.P7z_KeyItem_DisplayName, "P7z: Item ID List (HH)");
            AttributeText.Add(aLang.P7z_KeyItem_Description, "The item that opens this lock. Same bytes as HH above.");
            AttributeText.Add(aLang.P7z_Animation_DisplayName, "P7z: First Animation (RJ)");
            AttributeText.Add(aLang.P7z_Animation_Description, "The animation that starts, by its AnimationID in the open ANM file. 0 only for a command that controls another AEV. Same bytes as RJ above.");
            AttributeText.Add(aLang.P7z_Type0CKind_DisplayName, "P7z: Type 0C Kind");
            AttributeText.Add(aLang.P7z_Type0CKind_Description, "WIM1 enables Flexible W-I-M v1.1 Open, Set and Clear operations. Choose the base merchant and event ID in the fields below.");
            AttributeText.Add(aLang.P7z_Merchant_DisplayName, "P7z: Merchant (HH)");
            AttributeText.Add(aLang.P7z_Merchant_Description, "ID of the merchant in 0000.MER as a normal number, the same bytes as HH. The list shows the merchants of the 0000.MER of this SideLoad folder or of the game folder; any other number can be typed.");
            AttributeText.Add(aLang.ANM_Category_General, "ANM: Animation");
            AttributeText.Add(aLang.ANM_Category_Move, "ANM: Movement");
            AttributeText.Add(aLang.ANM_Category_Swing, "ANM: Swing");
            AttributeText.Add(aLang.ANM_Category_Closed, "ANM: Start Pose");
            AttributeText.Add(aLang.ANM_Category_Loop, "ANM: Loop");
            AttributeText.Add(aLang.ANM_Category_Ramp, "ANM: Playback Speed Ramps");
            AttributeText.Add(aLang.ANM_Category_Att, "ANM: Attached AEV And ITA");
            AttributeText.Add(aLang.ANM_None, "None");
            AttributeText.Add(aLang.ANM_CheckOk, "OK");
            AttributeText.Add(aLang.ANM_Line_Description, "The 840 raw bytes of the record.");
            AttributeText.Add(aLang.ANM_Check_DisplayName, "Check");
            AttributeText.Add(aLang.ANM_Check_Description, "The first rule of the patch this record breaks. One broken record and the game refuses the whole file.");
            AttributeText.Add(aLang.ANM_AnimationID_DisplayName, "Animation ID");
            AttributeText.Add(aLang.ANM_AnimationID_Description, "1 to 65535, unique in the file. The AEV of Type 0F picks the animation by it (RJ). Changing it also changes the links of the other records of this file, but not the AEV.");
            AttributeText.Add(aLang.ANM_ModelWorkID_DisplayName, "SMD Model (Work ID)");
            AttributeText.Add(aLang.ANM_ModelWorkID_Description, "Work number of the model in the room SMD, 0 to 249. It is the SMX_ID of the SMD line. The list shows the models of the open room.");
            AttributeText.Add(aLang.ANM_Target_DisplayName, "Target");
            AttributeText.Add(aLang.ANM_Target_Description, "ROOT moves the whole model. FIRST_CHILD moves its first part inside the model.");
            AttributeText.Add(aLang.ANM_MotionType_DisplayName, "Motion Type");
            AttributeText.Add(aLang.ANM_MotionType_Description, "MOVE: goes from the start to the end. SWING: also swings back and forth with the values of the Swing section.");
            AttributeText.Add(aLang.ANM_Duration_DisplayName, "Duration (Ticks)");
            AttributeText.Add(aLang.ANM_Duration_Description, "1 to 36000 game ticks. 30 ticks are about one second. A record that moves nothing works as a pause.");
            AttributeText.Add(aLang.ANM_Next_DisplayName, "Next Animation");
            AttributeText.Add(aLang.ANM_Next_Description, "Starts after this one and everything that plays together with it. Same model and target.");
            AttributeText.Add(aLang.ANM_Parallel_DisplayName, "Parallel Animation");
            AttributeText.Add(aLang.ANM_Parallel_Description, "Plays together with this one. Same model and target. That one must not have a Next Animation.");
            AttributeText.Add(aLang.ANM_Remember_DisplayName, "Remember Playback");
            AttributeText.Add(aLang.ANM_Remember_Description, "Keeps running or stays paused after leaving the room, saving and loading. Only for a plain motion: no message, camera or ITA in the AEV.");
            AttributeText.Add(aLang.ANM_MoveX_DisplayName, "Move X");
            AttributeText.Add(aLang.ANM_MoveX_Description, "Distance added over the whole duration, in game units.");
            AttributeText.Add(aLang.ANM_MoveY_DisplayName, "Move Y");
            AttributeText.Add(aLang.ANM_MoveY_Description, "Distance added over the whole duration, in game units.");
            AttributeText.Add(aLang.ANM_MoveZ_DisplayName, "Move Z");
            AttributeText.Add(aLang.ANM_MoveZ_Description, "Distance added over the whole duration, in game units.");
            AttributeText.Add(aLang.ANM_RotateX_DisplayName, "Rotate X (Radians)");
            AttributeText.Add(aLang.ANM_RotateX_Description, "Turn added over the whole duration. Stored in radians: 90 degrees = 1.5707963. You can type 90° or 90d.");
            AttributeText.Add(aLang.ANM_RotateY_DisplayName, "Rotate Y (Radians)");
            AttributeText.Add(aLang.ANM_RotateY_Description, "Turn added over the whole duration. Stored in radians: 90 degrees = 1.5707963. You can type 90° or 90d.");
            AttributeText.Add(aLang.ANM_RotateZ_DisplayName, "Rotate Z (Radians)");
            AttributeText.Add(aLang.ANM_RotateZ_Description, "Turn added over the whole duration. Stored in radians: 90 degrees = 1.5707963. You can type 90° or 90d.");
            AttributeText.Add(aLang.ANM_Smooth_DisplayName, "Smooth");
            AttributeText.Add(aLang.ANM_Smooth_Description, "Slow at the start and at the end. Only used when Speed Curve is LEGACY.");
            AttributeText.Add(aLang.ANM_SpeedCurve_DisplayName, "Speed Curve");
            AttributeText.Add(aLang.ANM_SpeedCurve_Description, "EXP_IN speeds up, EXP_OUT slows down, EXP_IN_OUT does both. LEGACY: constant speed, or Smooth.");
            AttributeText.Add(aLang.ANM_CurveStrength_DisplayName, "Curve Strength");
            AttributeText.Add(aLang.ANM_CurveStrength_Description, "0 to 16. 4 is a good start, 0 = constant speed.");
            AttributeText.Add(aLang.ANM_SwingMoveX_DisplayName, "Swing Move X");
            AttributeText.Add(aLang.ANM_SwingMoveX_Description, "How far it swings to each side, in game units.");
            AttributeText.Add(aLang.ANM_SwingMoveY_DisplayName, "Swing Move Y");
            AttributeText.Add(aLang.ANM_SwingMoveY_Description, "How far it swings to each side, in game units.");
            AttributeText.Add(aLang.ANM_SwingMoveZ_DisplayName, "Swing Move Z");
            AttributeText.Add(aLang.ANM_SwingMoveZ_Description, "How far it swings to each side, in game units.");
            AttributeText.Add(aLang.ANM_SwingRotateX_DisplayName, "Swing Rotate X (Radians)");
            AttributeText.Add(aLang.ANM_SwingRotateX_Description, "How far it turns to each side. You can type 30° or 30d.");
            AttributeText.Add(aLang.ANM_SwingRotateY_DisplayName, "Swing Rotate Y (Radians)");
            AttributeText.Add(aLang.ANM_SwingRotateY_Description, "How far it turns to each side. You can type 30° or 30d.");
            AttributeText.Add(aLang.ANM_SwingRotateZ_DisplayName, "Swing Rotate Z (Radians)");
            AttributeText.Add(aLang.ANM_SwingRotateZ_Description, "How far it turns to each side. You can type 30° or 30d.");
            AttributeText.Add(aLang.ANM_SwingPeriodX_DisplayName, "Swing Period X (Ticks)");
            AttributeText.Add(aLang.ANM_SwingPeriodX_Description, "Ticks of one full swing, 1 to 36000. 30 ticks are about one second.");
            AttributeText.Add(aLang.ANM_SwingPeriodY_DisplayName, "Swing Period Y (Ticks)");
            AttributeText.Add(aLang.ANM_SwingPeriodY_Description, "Ticks of one full swing, 1 to 36000. 30 ticks are about one second.");
            AttributeText.Add(aLang.ANM_SwingPeriodZ_DisplayName, "Swing Period Z (Ticks)");
            AttributeText.Add(aLang.ANM_SwingPeriodZ_Description, "Ticks of one full swing, 1 to 36000. 30 ticks are about one second.");
            AttributeText.Add(aLang.ANM_SwingPhaseX_DisplayName, "Swing Phase X (Radians)");
            AttributeText.Add(aLang.ANM_SwingPhaseX_Description, "Where in the swing it starts, usually 0. The model still begins at its own place.");
            AttributeText.Add(aLang.ANM_SwingPhaseY_DisplayName, "Swing Phase Y (Radians)");
            AttributeText.Add(aLang.ANM_SwingPhaseY_Description, "Where in the swing it starts, usually 0. The model still begins at its own place.");
            AttributeText.Add(aLang.ANM_SwingPhaseZ_DisplayName, "Swing Phase Z (Radians)");
            AttributeText.Add(aLang.ANM_SwingPhaseZ_Description, "Where in the swing it starts, usually 0. The model still begins at its own place.");
            AttributeText.Add(aLang.ANM_ClosedPose_DisplayName, "Use Own Start Pose");
            AttributeText.Add(aLang.ANM_ClosedPose_Description, "Off: starts from the place of the model in the SMD. On: the position and rotation below are where it starts, both of them.");
            AttributeText.Add(aLang.ANM_Blender_DisplayName, "Blender Coordinates");
            AttributeText.Add(aLang.ANM_Blender_Description, "Shows and takes Start X Y Z the way Blender does (100 times smaller, Z up). The file keeps game coordinates.");
            AttributeText.Add(aLang.ANM_ClosedX_DisplayName, "Start X");
            AttributeText.Add(aLang.ANM_ClosedX_Description, "Position where the motion starts.");
            AttributeText.Add(aLang.ANM_ClosedY_DisplayName, "Start Y");
            AttributeText.Add(aLang.ANM_ClosedY_Description, "Position where the motion starts.");
            AttributeText.Add(aLang.ANM_ClosedZ_DisplayName, "Start Z");
            AttributeText.Add(aLang.ANM_ClosedZ_Description, "Position where the motion starts.");
            AttributeText.Add(aLang.ANM_ClosedRotateX_DisplayName, "Start Rotation X (Radians)");
            AttributeText.Add(aLang.ANM_ClosedRotateX_Description, "Rotation where the motion starts. Not changed by Blender Coordinates.");
            AttributeText.Add(aLang.ANM_ClosedRotateY_DisplayName, "Start Rotation Y (Radians)");
            AttributeText.Add(aLang.ANM_ClosedRotateY_Description, "Rotation where the motion starts. Not changed by Blender Coordinates.");
            AttributeText.Add(aLang.ANM_ClosedRotateZ_DisplayName, "Start Rotation Z (Radians)");
            AttributeText.Add(aLang.ANM_ClosedRotateZ_Description, "Rotation where the motion starts. Not changed by Blender Coordinates.");
            AttributeText.Add(aLang.ANM_LoopMode_DisplayName, "Loop Mode");
            AttributeText.Add(aLang.ANM_LoopMode_Description, "NONE: once. RESTART: again from the start pose. ACCUMULATE: goes on from where it ended, for fans. PINGPONG: forth and back, counted as one.");
            AttributeText.Add(aLang.ANM_LoopStart_DisplayName, "Loop From");
            AttributeText.Add(aLang.ANM_LoopStart_Description, "The animation the loop goes back to; what is before it plays only once. None = the whole sequence.");
            AttributeText.Add(aLang.ANM_LoopCount_DisplayName, "Loop Count");
            AttributeText.Add(aLang.ANM_LoopCount_Description, "0 = forever.");
            AttributeText.Add(aLang.ANM_LoopDelay_DisplayName, "Loop Delay (Ticks)");
            AttributeText.Add(aLang.ANM_LoopDelay_Description, "Waits this long between two cycles, 0 to 36000.");
            AttributeText.Add(aLang.ANM_RampStrength_DisplayName, "Ramp Curve Strength");
            AttributeText.Add(aLang.ANM_RampStrength_Description, "0 to 16, for the three curves below. Ramps only work with one plain MOVE record: no Next, Parallel or Loop From, Smooth off, Speed Curve LEGACY.");
            AttributeText.Add(aLang.ANM_StartCurve_DisplayName, "Start Curve");
            AttributeText.Add(aLang.ANM_StartCurve_Description, "Speeds up from rest when it starts.");
            AttributeText.Add(aLang.ANM_StartTicks_DisplayName, "Start Duration (Ticks)");
            AttributeText.Add(aLang.ANM_StartTicks_Description, "Speeds up from rest when it starts. 0 = at once.");
            AttributeText.Add(aLang.ANM_PauseCurve_DisplayName, "Pause Curve");
            AttributeText.Add(aLang.ANM_PauseCurve_Description, "Slows down before it stops.");
            AttributeText.Add(aLang.ANM_PauseTicks_DisplayName, "Pause Duration (Ticks)");
            AttributeText.Add(aLang.ANM_PauseTicks_Description, "Slows down before it stops. 0 = at once.");
            AttributeText.Add(aLang.ANM_ResumeCurve_DisplayName, "Resume Curve");
            AttributeText.Add(aLang.ANM_ResumeCurve_Description, "Speeds up again after a pause.");
            AttributeText.Add(aLang.ANM_ResumeTicks_DisplayName, "Resume Duration (Ticks)");
            AttributeText.Add(aLang.ANM_ResumeTicks_Description, "Speeds up again after a pause. 0 = at once.");
            AttributeText.Add(aLang.ANM_AevCount_DisplayName, "Attached AEV Count");
            AttributeText.Add(aLang.ANM_AevCount_Description, "How many AEV zones follow the model, 0 to 32. Only on the first record of a sequence.");
            AttributeText.Add(aLang.ANM_AevEntry_DisplayName, "Attached AEV: Row");
            AttributeText.Add(aLang.ANM_AevEntry_Description, "Which attached AEV the rows below show, from 1.");
            AttributeText.Add(aLang.ANM_AevIndex_DisplayName, "Attached AEV: Index");
            AttributeText.Add(aLang.ANM_AevIndex_Description, "Index of the AEV that follows, in hex.");
            AttributeText.Add(aLang.ANM_AevMode_DisplayName, "Attached AEV: Mode");
            AttributeText.Add(aLang.ANM_AevMode_Description, "POSITION: follows the way only. TRANSFORM: also turns with the model.");
            AttributeText.Add(aLang.ANM_AevPivot_DisplayName, "Attached AEV: Pivot");
            AttributeText.Add(aLang.ANM_AevPivot_Description, "SMD: turns around the model. SELF: turns around its own center. Not used by POSITION.");
            AttributeText.Add(aLang.ANM_ItaCount_DisplayName, "Attached ITA Count");
            AttributeText.Add(aLang.ANM_ItaCount_Description, "How many ITA items follow the model, 0 to 128. Only on the first record of a sequence.");
            AttributeText.Add(aLang.ANM_ItaEntry_DisplayName, "Attached ITA: Row");
            AttributeText.Add(aLang.ANM_ItaEntry_Description, "Which attached ITA the rows below show, from 1.");
            AttributeText.Add(aLang.ANM_ItaIndex_DisplayName, "Attached ITA: Index");
            AttributeText.Add(aLang.ANM_ItaIndex_Description, "Index of the ITA that follows, in hex.");
            AttributeText.Add(aLang.ANM_ItaMode_DisplayName, "Attached ITA: Mode");
            AttributeText.Add(aLang.ANM_ItaMode_Description, "POSITION: follows the way only. TRANSFORM: also turns with the model.");
            AttributeText.Add(aLang.P7z_Type09Kind_DisplayName, "P7z: Type 09 Kind");
            AttributeText.Add(aLang.P7z_Type09Kind_Description, "CAM1 selects Cinematic Continuity v3.1-R. Changing to CAM1 initializes reserved fields and sets chain timing to camera start.");
            AttributeText.Add(aLang.P7zWeapon_Firepower_DisplayName, "P7z: Weapon Firepower");
            AttributeText.Add(aLang.P7zWeapon_FiringSpeed_DisplayName, "P7z: Weapon Firing Speed");
            AttributeText.Add(aLang.P7zWeapon_ReloadSpeed_DisplayName, "P7z: Weapon Reload Speed");
            AttributeText.Add(aLang.P7zWeapon_Capacity_DisplayName, "P7z: Weapon Capacity");
            AttributeText.Add(aLang.P7zWeapon_Level_Description, "Upgrade level of this placed weapon. \r\n0: the native level of the weapon. \r\nAbove the normal maximum: the Exclusive, if the weapon has one for this stat. \r\nAll four at 0 = the normal pickup. \r\n\r\nNeeds the EXE patch \"ITA Weapon Presets v1.0\" by Player7z (game 1.0.6 or 1.1.0). ");
            AttributeText.Add(aLang.P7zWeapon_Category, "Player7z: ITA Weapon Presets");
            AttributeText.Add(aLang.P7zWeapon_State_DisplayName, "P7z: Weapon Preset");
            AttributeText.Add(aLang.P7zWeapon_State_On, "On");
            AttributeText.Add(aLang.P7zWeapon_State_Off, "Off (all levels are 0)");
            AttributeText.Add(aLang.P7zWeapon_State_NotWeapon, "This item is not a weapon that can be tuned up");
            AttributeText.Add(aLang.P7zWeapon_Ammo_DisplayName, "P7z: Weapon Starting Ammo");
            AttributeText.Add(aLang.P7zWeapon_Ammo_Description, "Same field as Item Amount, decimal. Only used while one of the four levels is not 0. \r\n0: full, the upgraded capacity. \r\n1 to 8191: exactly that many rounds, also above the capacity. \r\n8192 or more: empty. \r\nA weapon above its capacity keeps the extra rounds until they are fired.");
            AttributeText.Add(aLang.P7zWeapon_Raw_DisplayName, "P7z: Weapon Preset (W) [Hex] (Byte[4])");
            AttributeText.Add(aLang.P7zWeapon_Raw_Description, "Weapon preset: Firepower, Firing Speed, Reload Speed, Capacity. Example: 04 02 03 05. \r\n00 00 00 00 = the normal pickup. The same bytes are shown one by one in the P7z rows. \r\n\r\nNeeds the EXE patch \"ITA Weapon Presets v1.0\" by Player7z (game 1.0.6 or 1.1.0). ");
            AttributeText.Add(aLang.P7zWeapon_Value_Native, "Native level");
            AttributeText.Add(aLang.P7zWeapon_Value_Max, "Normal maximum");
            AttributeText.Add(aLang.P7zWeapon_Value_Exclusive, "Exclusive (if it has one)");
            AttributeText.Add(aLang.P7zWeapon_Value_Full, "Full");
            AttributeText.Add(aLang.P7zWeapon_Value_Empty, "Empty");
            AttributeText.Add(aLang.P7zWeapon_Value_Rounds, "rounds");
            AttributeText.Add(aLang.P7zLock_OffsetX_DisplayName, "P7z: Lock Position X (TG) (Float)");
            AttributeText.Add(aLang.P7zLock_OffsetY_DisplayName, "P7z: Lock Position Y (TH) (Float)");
            AttributeText.Add(aLang.P7zLock_OffsetZ_DisplayName, "P7z: Lock Position Z (TJ) (Float)");
            AttributeText.Add(aLang.P7zLock_Offset_Description, "Float, in game units along the axes of the door, added to the native place of the lock.");
            AttributeText.Add(aLang.P7zLock_AngleX_DisplayName, "P7z: Lock Rotation X (RJ) (degrees)");
            AttributeText.Add(aLang.P7zLock_AngleY_DisplayName, "P7z: Lock Rotation Y (RK) (degrees)");
            AttributeText.Add(aLang.P7zLock_AngleZ_DisplayName, "P7z: Lock Rotation Z (RL) (degrees)");
            AttributeText.Add(aLang.P7zLock_Angle_Description, "Degrees, added to the native rotation of the lock (the file stores thousandths of a radian).");
            AttributeText.Add(aLang.P7zLock_Scale_DisplayName, "P7z: Lock Scale (RM)");
            AttributeText.Add(aLang.P7zLock_Scale_Description, "1 = normal size, from 0.001 to 10.");
            AttributeText.Add(aLang.P7zLock_Hp_DisplayName, "P7z: Shared Starting HP (RN)");
            AttributeText.Add(aLang.P7zLock_Hp_Description, "A normal number: 0 = the default of the game, 1 to 1000 = your own HP. A chain uses it for each of its three sections. \r\nOffset[0x72]");
            AttributeText.Add(aLang.P7zLock_HpTop_DisplayName, "P7z: Top Chain HP (HM)");
            AttributeText.Add(aLang.P7zLock_HpMiddle_DisplayName, "P7z: Middle Chain HP (HN)");
            AttributeText.Add(aLang.P7zLock_HpBottom_DisplayName, "P7z: Bottom Chain HP (RQ)");
            AttributeText.Add(aLang.P7zLock_HpSection_Description, "A normal number: 0 = the Shared Starting HP, 1 to 1000 = only for this section of the chain.");
            AttributeText.Add(aLang.P7zCam_Category, "Player7z: Camera Playback And Visibility");
            AttributeText.Add(aLang.P7zCam_Enabled_DisplayName, "P7z: Custom Playback (DE DE)");
            AttributeText.Add(aLang.P7zCam_Enabled_Description, "Turns on the settings below for this camera (marker DE DE at 0x14 and 0x15). Needs the EXE patch \"Camera Playback-Visibility Controls v1.1-R\" by Player7z, game 1.0.6 or 1.1.0. Only for Type 6. \r\nTurning it on sets values that the patch does not know to 0. Turning it off only clears the marker.");
            AttributeText.Add(aLang.P7zCam_RunEffects_DisplayName, "P7z: Attached Lights");
            AttributeText.Add(aLang.P7zCam_RunEffects_Description, "Offset +0x16. 00 uses native light selection. 01 keeps eligible lights attached to camera-suspended parents.");
            AttributeText.Add(aLang.P7zCam_ShowItems_DisplayName, "P7z: Show World Items");
            AttributeText.Add(aLang.P7zCam_ShowItems_Description, "Offset[+0x17] \r\n\r\n0: Default, original behavior. \r\n1: Visible. \r\n2: Hidden, it can still run. \r\n3: Visible and Frozen, wins over the Run setting. \r\nOnly the model, the aura belongs to Show Effects.");
            AttributeText.Add(aLang.P7zCam_ShowEffects_DisplayName, "P7z: Show Effects");
            AttributeText.Add(aLang.P7zCam_ShowEffects_Description, "Offset +0x1A. Controls effect drawing and playback. Options 04 and 05 also permit the Guide-tagged EAR/EFF handoff.");
            AttributeText.Add(aLang.P7zCam_Character_DisplayName, "P7z: Character Playback And Controls");
            AttributeText.Add(aLang.P7zCam_Character_Description, "Offset[+0x1B] \r\n\r\n0: Default, original behavior. \r\n1: Playback, characters keep their animations, the controls are locked. \r\n2: Off, characters stay frozen. \r\n4: Movement On, the player can move, aim, shoot, reload, use the knife and pick up items while the camera plays.");
            AttributeText.Add(aLang.P7zCam_ShowEnemies_DisplayName, "P7z: Show Enemies");
            AttributeText.Add(aLang.P7zCam_ShowEnemies_Description, "Offset[+0x1C] \r\n\r\n0: Default, original behavior. \r\n1: Visible. \r\n2: Hidden, it can still run. \r\n3: Visible and Frozen, wins over the Run setting.");
            AttributeText.Add(aLang.P7zCam_RunEnemyAI_DisplayName, "P7z: Run Enemy AI");
            AttributeText.Add(aLang.P7zCam_RunEnemyAI_Description, "Offset[+0x1D] \r\n\r\n0: Default, original behavior. \r\n1: On. \r\n2: Off.");
            AttributeText.Add(aLang.P7zCam_ShowLeon_DisplayName, "P7z: Show Leon");
            AttributeText.Add(aLang.P7zCam_ShowLeon_Description, "Offset[+0x1E] \r\n\r\n0: Default, original behavior. \r\n1: Visible. \r\n2: Hidden, it can still run. \r\n3: Visible and Frozen, wins over the Run setting. \r\nAlso his weapon.");
            AttributeText.Add(aLang.P7zCam_ShowCompanions_DisplayName, "P7z: Show Companions");
            AttributeText.Add(aLang.P7zCam_ShowCompanions_Description, "Offset[+0x1F] \r\n\r\n0: Default, original behavior. \r\n1: Visible. \r\n2: Hidden, it can still run. \r\n3: Visible and Frozen, wins over the Run setting.");
            AttributeText.Add(aLang.P7zCam_Value_KeepAttachedLights, "Keep eligible attached lights");
            AttributeText.Add(aLang.P7zCam_Value_Default, "Default");
            AttributeText.Add(aLang.P7zCam_Value_Visible, "Visible");
            AttributeText.Add(aLang.P7zCam_Value_Hidden, "Hidden");
            AttributeText.Add(aLang.P7zCam_Value_Frozen, "Visible and Frozen");
            AttributeText.Add(aLang.P7zCam_Value_On, "On");
            AttributeText.Add(aLang.P7zCam_Value_Off, "Off");
            AttributeText.Add(aLang.P7zCam_Value_Playback, "Playback, controls locked");
            AttributeText.Add(aLang.P7zCam_Value_Movement, "Movement On");
            AttributeText.Add(aLang.P7zCam_Value_Unknown, "not known, works as Default");
            AttributeText.Add(aLang.SpecialType03_Items, "03: Item");
            AttributeText.Add(aLang.SpecialType04_GroupedEnemyTrigger, "04: Grouped Enemy Trigger");
            AttributeText.Add(aLang.SpecialType05_Message, "05: Message");
            AttributeText.Add(aLang.SpecialType06_MulitTriggerZone, "06: MulitTriggerZone");
            //AttributeText.Add(aLang.SpecialType07_Unused, "07: Unused");
            AttributeText.Add(aLang.SpecialType08_TypeWriter, "08: TypeWriter");
            //AttributeText.Add(aLang.SpecialType09_Unused, "09: Unused");
            AttributeText.Add(aLang.SpecialType0A_DamagesThePlayer, "0A: Damages The Player");
            AttributeText.Add(aLang.SpecialType0B_FalseCollision, "0B: False Collision");
            //AttributeText.Add(aLang.SpecialType0C_Unused, "0C: Unused");
            AttributeText.Add(aLang.SpecialType0D_Unknown, "0D: Field Info");
            AttributeText.Add(aLang.SpecialType0E_Crouch, "0E: Crouch");
            //AttributeText.Add(aLang.SpecialType0F_Unused, "0F: Unused");
            AttributeText.Add(aLang.SpecialType10_FixedLadderClimbUp, "10: Fixed Ladder Climb Up");
            AttributeText.Add(aLang.SpecialType11_ItemDependentEvents, "11: Item Dependent Events");
            AttributeText.Add(aLang.SpecialType12_AshleyHideCommand, "12: Ashley Hide Command");
            AttributeText.Add(aLang.SpecialType13_LocalTeleportation, "13: Local Teleportation");
            AttributeText.Add(aLang.SpecialType14_UsedForElevators, "14: Used For Elevators");
            AttributeText.Add(aLang.SpecialType15_AdaGrappleGun, "15: Ada Grapple Gun");
            AttributeText.Add(aLang.SpecialTypeUnspecifiedType, "Unspecified Type");


            // ListBox values
            AttributeText.Add(aLang.ListBoxEnable, "Enable");
            AttributeText.Add(aLang.ListBoxDisable, "Disable");
            AttributeText.Add(aLang.ListBoxAnotherValue, "Another Value");
            AttributeText.Add(aLang.ListBoxUnknownEnemy, "Unknown Enemy");
            AttributeText.Add(aLang.ListBoxUnknownItem, "Unknown Item");
            AttributeText.Add(aLang.ListBoxUnknownEtcModel, "Unknown EtcModel");

            // Enemy enable / Snake enable / ESL action lists
            AttributeText.Add(aLang.ListBoxEnableSpeedActivated, "Enable and Speed Activated");
            AttributeText.Add(aLang.ListBoxDisableSpeedActivated, "Disable and Speed Activated");
            AttributeText.Add(aLang.ListBoxSnakeIsEnable00, "Disabled");
            AttributeText.Add(aLang.ListBoxSnakeIsEnable01, "Enabled");
            AttributeText.Add(aLang.ListBoxSnakeIsEnable40, "Disabled (Aura linked)");
            AttributeText.Add(aLang.ListBoxSnakeIsEnable41, "Enabled (Aura linked)");
            AttributeText.Add(aLang.ListBoxActionType00, "He will point at you when you approach him");
            AttributeText.Add(aLang.ListBoxActionType01, "He will point at you when you approach him");
            AttributeText.Add(aLang.ListBoxActionType02, "starts disappearing (with sound) only in r100");
            AttributeText.Add(aLang.ListBoxActionType03, "starts disappearing (without sound)");
            AttributeText.Add(aLang.ListBoxActionType04, "starts disappearing (without sound)");
            AttributeText.Add(aLang.ListBoxActionType05, "He collects water in a hidden bucket and goes behind");
            AttributeText.Add(aLang.ListBoxActionType06, "He collects water in a hidden bucket and goes behind");
            AttributeText.Add(aLang.ListBoxActionType07, "He plows with a hidden pitchfork");
            AttributeText.Add(aLang.ListBoxActionType08, "He plows with a hidden pitchfork");
            AttributeText.Add(aLang.ListBoxActionType09, "He plows with a hidden pitchfork");
            AttributeText.Add(aLang.ListBoxActionType0A, "He plows with a hidden pitchfork");
            AttributeText.Add(aLang.ListBoxActionType0B, "he walks with the cart");
            AttributeText.Add(aLang.ListBoxActionType0C, "run to you until he point you");
            AttributeText.Add(aLang.ListBoxActionType0D, "walks to you until he point you");
            AttributeText.Add(aLang.ListBoxActionType0E, "target you directly");
            AttributeText.Add(aLang.ListBoxActionType0F, "he point you with a strange way (when you approach him he goes right before he target you)");
            AttributeText.Add(aLang.ListBoxActionType10, "he point you with a strange way (when you approach him he goes left before he target you)");
            AttributeText.Add(aLang.ListBoxActionType11, "he will be crouching until you approach him");
            AttributeText.Add(aLang.ListBoxActionType12, "default");
            AttributeText.Add(aLang.ListBoxActionType13, "disappear");
            AttributeText.Add(aLang.ListBoxActionType14, "disappear");
            AttributeText.Add(aLang.ListBoxActionType15, "disappear");
            AttributeText.Add(aLang.ListBoxActionType16, "target you directly");
            AttributeText.Add(aLang.ListBoxActionType17, "target you directly");
            AttributeText.Add(aLang.ListBoxActionType18, "the truck driver animation");
            AttributeText.Add(aLang.ListBoxActionType19, "doesn't move");
            AttributeText.Add(aLang.ListBoxActionType1A, "He collects water in a hidden bucket and goes behind");
            AttributeText.Add(aLang.ListBoxActionType1B, "run away, (He never gets damaged)");
            AttributeText.Add(aLang.ListBoxActionType1C, "disappear");
            AttributeText.Add(aLang.ListBoxActionType1D, "run away, and he hit you when you approach him");
            AttributeText.Add(aLang.ListBoxActionType1E, "no move no damage");
            AttributeText.Add(aLang.ListBoxActionType1F, "walks and no damage");
            AttributeText.Add(aLang.ListBoxActionType20, "no move no damage");
            AttributeText.Add(aLang.ListBoxActionType21, "run away then target you");
            AttributeText.Add(aLang.ListBoxActionType22, "target you directly");
            AttributeText.Add(aLang.ListBoxActionType23, "he hit you when you get so close to him");
            AttributeText.Add(aLang.ListBoxActionType24, "pulling invisible weapon");
            AttributeText.Add(aLang.ListBoxActionType25, "pulling invisible weapon");
            AttributeText.Add(aLang.ListBoxActionType26, "default");
            AttributeText.Add(aLang.ListBoxActionType27, "crash");
            AttributeText.Add(aLang.ListBoxActionType28, "crash");
            AttributeText.Add(aLang.ListBoxActionType29, "crash");
            AttributeText.Add(aLang.ListBoxActionType2A, "point you when get so close to him");
            AttributeText.Add(aLang.ListBoxActionType2B, "pulling invisible weapon");
            AttributeText.Add(aLang.ListBoxActionType2C, "same as Chairlifts area, one hit and they fall down, but they don't attack");
            AttributeText.Add(aLang.ListBoxActionType2D, "same as above but, they attack you by throwing a weapon (you must give them an infinite weapon)");
            AttributeText.Add(aLang.ListBoxActionType2E, "walks then start crouching");
            AttributeText.Add(aLang.ListBoxActionType2F, "weird");
            AttributeText.Add(aLang.ListBoxActionType30, "spawns with a plaga");
            AttributeText.Add(aLang.ListBoxActionType31, "same as Chairlifts area, one hit and they fall down, but they don't attack");
            AttributeText.Add(aLang.ListBoxActionType32, "weird");
            AttributeText.Add(aLang.ListBoxActionType33, "no move until you shoot him");
            AttributeText.Add(aLang.ListBoxActionType34, "doesn't move and you can walk through him but he will hit you");
            AttributeText.Add(aLang.ListBoxActionType35, "doesn't move and you can shoot him but he wont get damaged and he wont die, he stands like he has a pitchfork");
            AttributeText.Add(aLang.ListBoxActionType36, "no move, you can shoot him and he will not attack you");
            AttributeText.Add(aLang.ListBoxActionType37, "same as Chairlifts area, one hit and they fall down, but they don't attack");
            AttributeText.Add(aLang.ListBoxActionType38, "no move until you shoot him");
            AttributeText.Add(aLang.ListBoxActionType39, "disappear");
            AttributeText.Add(aLang.ListBoxActionType3A, "default");
            AttributeText.Add(aLang.ListBoxActionType3B, "same animation when the Ganado kidnap ashley");
            AttributeText.Add(aLang.ListBoxActionType3C, "he hit you when get too close to him");
            AttributeText.Add(aLang.ListBoxActionType3D, "no move until you shoot him");
            AttributeText.Add(aLang.ListBoxActionType3E, "no move and he doesn't attack");
            AttributeText.Add(aLang.ListBoxActionType3F, "died");

            AttributeText.Add(aLang.ListBoxSpecialZoneCategory00, "Disable TriggerZone");
            AttributeText.Add(aLang.ListBoxSpecialZoneCategory01, "TriggerZone Use 4 Points");
            AttributeText.Add(aLang.ListBoxSpecialZoneCategory02, "TriggerZone Use 1 Point And Circle Radius");
            AttributeText.Add(aLang.ListBoxSpecialZoneCategoryAnotherValue, "Another Value: Disable TriggerZone");


            AttributeText.Add(aLang.ListBoxItemAuraType00, "Automatic by item type: white/gold, red, green or blue light column (Default)");
            AttributeText.Add(aLang.ListBoxItemAuraType01, "Small glint (with sparkle)");
            AttributeText.Add(aLang.ListBoxItemAuraType02, "Small white/gold light column (with sparkle)");
            AttributeText.Add(aLang.ListBoxItemAuraType03, "Small blue/white light column (no sparkle)");
            AttributeText.Add(aLang.ListBoxItemAuraType04, "Small Green light column (herbs)");
            AttributeText.Add(aLang.ListBoxItemAuraType05, "Small Red light column (ammo)");
            AttributeText.Add(aLang.ListBoxItemAuraType06, "Automatic by item type: white/gold, red, green or blue light column (same as 00)");
            AttributeText.Add(aLang.ListBoxItemAuraType07, "BIG blue/white light column");
            AttributeText.Add(aLang.ListBoxItemAuraType08, "Small white light column (with sparkle)");
            AttributeText.Add(aLang.ListBoxItemAuraType09, "BIG yellow light column (bonus time)");
            AttributeText.Add(aLang.ListBoxItemAuraTypeAnotherValue, "Another Value: Aka Default");


            AttributeText.Add(aLang.ListBoxRefInteractionType00, "Unassociated Object");
            AttributeText.Add(aLang.ListBoxRefInteractionType01Enemy, "Object associated to Enemy");
            AttributeText.Add(aLang.ListBoxRefInteractionType02EtcModel, "Object associated to EtcModel");
            AttributeText.Add(aLang.ListBoxRefInteractionType03TakeIdFromESL, "Take Id from ESL");
            AttributeText.Add(aLang.ListBoxRefInteractionTypeAnotherValue, "Another Value: Unknown");

            AttributeText.Add(aLang.ListBoxPromptMessageTypeAnotherValue, "\"aaa\"");



            /*
       


   


            */


            // EnemyProperty
            AttributeText.Add(aLang.Enemy_OrderCategory, "Order");
            AttributeText.Add(aLang.Enemy_OrderDisplayName, "Order ID");
            AttributeText.Add(aLang.Enemy_OrderDescription, "Unique identifier (index) for enemy, stores line position within the file.");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventCategory, "Associated Special Event");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventObjNameDisplayName, "Obj Name");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventObjNameDescription, "Associated object index, if it's item type, display the name.");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventTypeDisplayName, "Special Type");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventTypeDescription, "Special Event type description.");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventFromSpecialIndexDisplayName, "Special Index");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventFromSpecialIndexFromDescription, "Special Index description");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventFromFileDisplayName, "From File");
            AttributeText.Add(aLang.Enemy_AssociatedSpecialEventFromFileFromDescription, "Source file description (Informs which file the information is coming from).");
            AttributeText.Add(aLang.Enemy_LineArrayCategory, "All bytes of the line");
            AttributeText.Add(aLang.Enemy_LineArrayDisplayName, "Line Array [Hex] (Byte[32])");
            AttributeText.Add(aLang.Enemy_LineArrayDescription, "Contains all line bytes. \r\nWarning: Be careful when editing, as it may shift the byte positions.");
            AttributeText.Add(aLang.EnemyCategory, "Enemy");
            AttributeText.Add(aLang.ESL_ENABLE_List_Name, "Is Enable [List]");
            AttributeText.Add(aLang.ESL_ENABLE_Byte_Name, "Is Enable [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_ENABLE_Byte_Description, "Offset[0x00]  \r\nTAG: ESL_ENABLE  \r\n\r\n00/40: Delayed, legacy AEV group at 1B.\r\n01/41: Automatic.\r\n20/60: Delayed, marked AEV group at 0A (Type 04 HH=4553).\r\n40/41/60 use speed and scale.");
            AttributeText.Add(aLang.ESL_ENEMY_ID_List_Name, "Enemy ID [List]");
            AttributeText.Add(aLang.ESL_ENEMY_ID_UshotUnflip_Name, "Enemy ID [Hex] (Ushort Unflip)");
            AttributeText.Add(aLang.ESL_ENEMY_ID_UshotUnflip_Description, "Offset[0x01][0x02]  \r\nTAG: ESL_ENEMY_ID  \r\n\r\nThis is the ID of the enemy placed in the Room."); //
            AttributeText.Add(aLang.ESL_HX03_Byte_Name, "Action [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX03_Byte_Description, "Offset[0x03]  \r\nTAG: ESL_HX03  \r\n\r\nAction Behavior."); //
            AttributeText.Add(aLang.ESL_HX04_Byte_Name, "Linked to Action [Hex] (04)");
            AttributeText.Add(aLang.ESL_HX04_Byte_Description, "Offset[0x04]  \r\nTAG: ESL_HX04  \r\n\r\nReaction."); //
            AttributeText.Add(aLang.ESL_HX05_Byte_Name, "Equip 1 [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX05_Byte_Description, "Offset[0x05]  \r\nTAG: ESL_HX05  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_HX06_Byte_Name, "Equip 2 [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX06_Byte_Description, "Offset[0x06]  \r\nTAG: ESL_HX06  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_HX07_Byte_Name, "Weapons [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX07_Byte_Description, "Offset[0x07]  \r\nTAG: ESL_HX07  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_Equip1_List_Name, "Equip 1 List (05)");
            AttributeText.Add(aLang.ESL_Equip2_List_Name, "Equip 2 List (06)");
            AttributeText.Add(aLang.ESL_Weapon_List_Name, "Weapon List (07)");
            AttributeText.Add(aLang.ESL_EnemyLifeAmount_Short_Name, "Life Amount [Dec] (Short)");
            AttributeText.Add(aLang.ESL_EnemyLifeAmount_Short_Description, "Offset[0x09][0x08]  \r\nTAG: ESL_LIFE  \r\n\r\nEnemy life value, \r\nMax value is set to 32767, \r\ne Negative numbers will cause the enemy to be immortal."); //
            AttributeText.Add(aLang.ESL_HX0A_Byte_Name, "Unknown 0x0A [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX0A_Byte_Description, "Offset[0x0A]  \r\nTAG: ESL_HX0A  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_HX0B_Byte_Name, "Chara (0x0B) [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX0B_Byte_Description, "Offset[0x0B]  \r\nTAG: ESL_HX0B  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_PositionX_Short_Name, "Position.X [Dec] (Short)");
            AttributeText.Add(aLang.ESL_PositionX_Short_Description, "Offset[0x0D][0x0C]  \r\nTAG: ESL_POSITION.X  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_PositionY_Short_Name, "Position.Y [Dec] (Short)");
            AttributeText.Add(aLang.ESL_PositionY_Short_Description, "Offset[0x0F][0x0E]  \r\nTAG: ESL_POSITION.Y  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_PositionZ_Short_Name, "Position.Z [Dec] (Short)");
            AttributeText.Add(aLang.ESL_PositionZ_Short_Description, "Offset[0x11][0x10]  \r\nTAG: ESL_POSITION.Z  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_AngleX_Short_Name, "Rotation.X [Dec] (Short)");
            AttributeText.Add(aLang.ESL_AngleX_Short_Description, "Offset[0x13][0x12]  \r\nTAG: ESL_ALGLE.X  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_AngleY_Short_Name, "Rotation.Y [Dec] (Short)");
            AttributeText.Add(aLang.ESL_AngleY_Short_Description, "Offset[0x15][0x14]  \r\nTAG: ESL_ALGLE.Y  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_AngleZ_Short_Name, "Rotation.Z [Dec] (Short)");
            AttributeText.Add(aLang.ESL_AngleZ_Short_Description, "Offset[0x17][0x16]  \r\nTAG: ESL_ALGLE.Z  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_ROOM_ID_Ushort_Name, "Room ID [Hex] (Ushort)");
            AttributeText.Add(aLang.ESL_ROOM_ID_Ushort_Description, "Offset[0x19][0x18]  \r\nTAG: ESL_ROOM_ID  \r\n\r\nEnemy's Room ID | represents the ID of the room where the enemy is being added."); //
            AttributeText.Add(aLang.ESL_HX1A_Byte_Name, "Guard Radius low (0x1A) [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX1A_Byte_Description, "Offset[0x1A]  \r\nTAG: ESL_HX1A  \r\n\r\n0x1A and 0x1B are one number: the radius that the enemy guards."); //
            AttributeText.Add(aLang.ESL_HX1B_Byte_Name, "Guard Radius high (0x1B) [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX1B_Byte_Description, "Offset[0x1B]  \r\nTAG: ESL_HX1B  \r\n\r\n0x1A and 0x1B are one number: the radius that the enemy guards."); //
            AttributeText.Add(aLang.ESL_HX1C_Byte_Name, "Unknown 0x1C [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX1C_Byte_Description, "Offset[0x1C]  \r\nTAG: ESL_HX1C  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_HX1D_Byte_Name, "Unknown 0x1D [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX1D_Byte_Description, "Offset[0x1D]  \r\nTAG: ESL_HX1D  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_HX1E_Byte_Name, "Unknown 0x1E [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX1E_Byte_Description, "Offset[0x1E]  \r\nTAG: ESL_HX1E  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_HX1F_Byte_Name, "Unknown 0x1F [Hex] (Byte)");
            AttributeText.Add(aLang.ESL_HX1F_Byte_Description, "Offset[0x1F]  \r\nTAG: ESL_HX1F  \r\n\r\n###############"); //
            AttributeText.Add(aLang.ESL_SpeedEnemy_Name, "Speed Enemy [Dec] (%)");
            AttributeText.Add(aLang.ESL_SpeedEnemy_Description, "Offset[0x1D][0x1C]  \r\nTAG: ESL_SpeedEnemy  \r\n\r\nEnemy movement speed as a percentage (0-999). 100 is the default speed and is stored as 0x0000; every other value is stored as-is. Only takes effect when ENABLE is 0x40 or 0x41.");
            AttributeText.Add(aLang.ESL_ScaleEnemy_Name, "Scale Enemy [Dec] (%)");
            AttributeText.Add(aLang.ESL_ScaleEnemy_Description, "Offset[0x1F][0x1E]  \r\nTAG: ESL_ScaleEnemy  \r\n\r\nEnemy size as a percentage (0-999). 100 is the default size and is stored as 0x0000; every other value is stored as-is. Only takes effect when ENABLE is 0x40 or 0x41.");



            // EtcModelProperty
            AttributeText.Add(aLang.EtcModel_InternalLineIDCategory, "Internal Line ID");
            AttributeText.Add(aLang.EtcModel_InternalLineIDDisplayName, "Internal Line ID");
            AttributeText.Add(aLang.EtcModel_InternalLineIDDescription, "It is the internal ID of the selected line (Does not correspond to the file save order).");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventCategory, "Associated Special Event");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventObjNameDisplayName, "Obj Name");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventObjNameDescription, "Associated object index, if it's item type, display the name.");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventTypeDisplayName, "Special Type");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventTypeDescription, "Special Event type description.");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventFromSpecialIndexDisplayName, "Special Index");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventFromSpecialIndexFromDescription, "Special Index description");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventFromFileDisplayName, "From File");
            AttributeText.Add(aLang.EtcModel_AssociatedSpecialEventFromFileDescription, "Source file description (Informs which file the information is coming from).");
            AttributeText.Add(aLang.EtcModel_LineArrayCategory, "All bytes of the line");
            AttributeText.Add(aLang.EtcModel_LineArrayDisplayName, "Line Array [Hex] (Byte[<<Lenght>>])");  //classic 64, UHD 40
            AttributeText.Add(aLang.EtcModel_LineArrayDescription, "Contains all line bytes. \r\nWarning: Be careful when editing, as it may shift the byte positions.");
            AttributeText.Add(aLang.EtcModelCategory, "EtcModel");


            AttributeText.Add(aLang.EtcModelID_Ushort_DisplayName, "EtcModel ID [Hex] (Ushort)");
            AttributeText.Add(aLang.EtcModelID_List_DisplayName, "EtcModel ID (List)");
            AttributeText.Add(aLang.EtcModelID_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: ETCMODEL_ID  \r\n\r\nETCMODEL model ID, Warning: the ID must exist in .ETM file, otherwise, the object will not appear in game."); //
            
            AttributeText.Add(aLang.ETS_ID_Ushort_DisplayName, "ETS ID [Hex] (Ushort)");
            AttributeText.Add(aLang.ETS_ID_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: ETS_ID  \r\n\r\nObject unique identifier (index). \r\nThe valid range for the index lay between 0x00 and 0x3F, values above are not loaded, \r\nindex values can be repeated any amount of times, \r\nbut, only 99 valid objects can be loaded to the scenario."); //
            
            //Scale
            AttributeText.Add(aLang.ETCM_Unknown_TTS_X_Float_DisplayName, "Unknown TTS.X [Dec] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_X_Hex_DisplayName, "Unknown TTS.X [Hex] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_X_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: UNKNOWN_TTS.X  \r\n\r\n###############"); //
            
            AttributeText.Add(aLang.ETCM_Unknown_TTS_Y_Float_DisplayName, "Unknown TTS.Y [Dec] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_Y_Hex_DisplayName, "Unknown TTS.Y [Hex] (Float)  {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_Y_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: UNKNOWN_TTS.Y  \r\n\r\n###############"); //
            
            AttributeText.Add(aLang.ETCM_Unknown_TTS_Z_Float_DisplayName, "Unknown TTS.Z [Dec] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_Z_Hex_DisplayName, "Unknown TTS.Z [Hex] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_Z_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: UNKNOWN_TTS.Z  \r\n\r\n###############"); //

            //Angle
            AttributeText.Add(aLang.ETCM_AngleX_Float_DisplayName, "Angle.X [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_AngleX_Hex_DisplayName, "Angle.X [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_AngleX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_ANGLE.X  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_AngleY_Float_DisplayName, "Angle.Y [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_AngleY_Hex_DisplayName, "Angle.Y [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_AngleY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_ANGLE.Y  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_AngleZ_Float_DisplayName, "Angle.Z [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_AngleZ_Hex_DisplayName, "Angle.Z [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_AngleZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_ANGLE.Z  \r\n\r\n###############"); //

            //Position
            AttributeText.Add(aLang.ETCM_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_PositionX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_POSITION.X  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_PositionY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_POSITION.Y  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_PositionZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_POSITION.Z  \r\n\r\n###############"); //

            //unused values only classic

            AttributeText.Add(aLang.ETCM_UnusedsInfo_Text, "Read-Me");
            AttributeText.Add(aLang.ETCM_UnusedsInfo_DisplayName, "Unused Info");
            AttributeText.Add(aLang.ETCM_UnusedsInfo_Description, "The fields below are only present in the \"classic\" version of the game, as functionalities are unknown, leave always at 0."); //

            AttributeText.Add(aLang.ETCM_Unknown_TTS_W_Float_DisplayName, "Unknown TTS.W [Dec] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_W_Hex_DisplayName, "Unknown TTS.W [Hex] (Float) {It's not scale}");
            AttributeText.Add(aLang.ETCM_Unknown_TTS_W_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: UNKNOWN_TTS.W  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_AngleW_Float_DisplayName, "Angle.W [Dec] (Float)");
            AttributeText.Add(aLang.ETCM_AngleW_Hex_DisplayName, "Angle.W [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_AngleW_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_ANGLE.W  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_PositionW_Float_DisplayName, "Position.W [Dec] (Float)");
             AttributeText.Add(aLang.ETCM_PositionW_Hex_DisplayName, "Position.W [Hex] (Float)");
            AttributeText.Add(aLang.ETCM_PositionW_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ETCM_POSITION.W  \r\n\r\n###############"); //

            AttributeText.Add(aLang.ETCM_Unknown_TTJ_ByteArray4_DisplayName, "Unknown TTJ [Hex] (Byte[4])");
            AttributeText.Add(aLang.ETCM_Unknown_TTJ_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TTJ, UNKNOWN_TTJ  \r\n\r\n###############"); //


            AttributeText.Add(aLang.ETCM_Unknown_TTH_ByteArray4_DisplayName, "Unknown TTH [Hex] (Byte[4])");
            AttributeText.Add(aLang.ETCM_Unknown_TTH_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TTH, UNKNOWN_TTH  \r\n\r\n###############"); //


            AttributeText.Add(aLang.ETCM_Unknown_TTG_ByteArray4_DisplayName, "Unknown TTG [Hex] (Byte[4])");
            AttributeText.Add(aLang.ETCM_Unknown_TTG_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TTG, UNKNOWN_TTG  \r\n\r\n###############"); //


          


            // Spacial Property
            AttributeText.Add(aLang.Special_InternalLineIDCategory, "Internal Line ID");
            AttributeText.Add(aLang.Special_InternalLineIDDisplayName, "Internal Line ID");
            AttributeText.Add(aLang.Special_InternalLineIDDescription, "It is the internal ID of the selected line (Does not correspond to the file save order).");
            AttributeText.Add(aLang.Special_LineArrayCategory, "All bytes of the line");
            // classic AEV: 160
            // Classic ITA: 176
            // UHD: 156
            AttributeText.Add(aLang.Special_LineArrayDisplayName, "Line Array [Hex] (Byte[<<Lenght>>])");
            AttributeText.Add(aLang.Special_LineArrayDescription, "Contains all line bytes. \r\nWarning: Be careful when editing, as it may shift the byte positions.");


            AttributeText.Add(aLang.SpecialCategory, "Special");
            AttributeText.Add(aLang.SpecialTypeCategory, "Special Type");
            AttributeText.Add(aLang.SpecialTriggerZoneCategory, "Trigger Zone");
            AttributeText.Add(aLang.SpecialGeneralCategory, "Special General");


            AttributeText.Add(aLang.SpecialTypeID_Byte_DisplayName, "Special Type ID [Hex] (Byte)");
            AttributeText.Add(aLang.SpecialTypeID_List_DisplayName, "Special Type ID (List)");
            AttributeText.Add(aLang.SpecialTypeID_Byte_Description, "Offset[0x35]  \r\nTAG: SPECIAL_TYPE  \r\n\r\n###############");

            AttributeText.Add(aLang.SpecialIndex_Byte_DisplayName, "Special Index [Hex] (Byte)");
            AttributeText.Add(aLang.SpecialIndex_Byte_Description, "Offset[0x36]  \r\nTAG: SPECIAL_INDEX  \r\n\r\n###############");

            AttributeText.Add(aLang.Special_Category_Byte_DisplayName, "Category [Hex] (Byte)");
            AttributeText.Add(aLang.Special_Category_List_DisplayName, "Category (List)");
            AttributeText.Add(aLang.Special_Category_Byte_Description, "Offset[0x05]  \r\nTAG: Category  \r\n\r\n###############");


            //TriggerZone
            AttributeText.Add(aLang.TriggerZoneCategory_Byte_DisplayName, "Category [Hex] (Byte)");
            AttributeText.Add(aLang.TriggerZoneCategory_List_DisplayName, "Category (List)");
            AttributeText.Add(aLang.TriggerZoneCategory_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: Category  \r\n\r\n###############");

            AttributeText.Add(aLang.NewAge_InternalLineIDCategory, "Internal Line ID");
            AttributeText.Add(aLang.NewAge_InternalLineIDDisplayName, "Internal Line ID");
            AttributeText.Add(aLang.NewAge_InternalLineIDDescription, "It is the internal ID of the selected line (Does not correspond to the file save order).");

            //RTP
            AttributeText.Add(aLang.NewAge_RTP_Category, "RTP Node");
            AttributeText.Add(aLang.NewAge_RTPLinks_Category, "Route Links");
            AttributeText.Add(aLang.RTP_PosX_DisplayName, "Position X (Raw)");
            AttributeText.Add(aLang.RTP_PosY_DisplayName, "Position Y (Raw)");
            AttributeText.Add(aLang.RTP_PosZ_DisplayName, "Position Z (Raw)");
            AttributeText.Add(aLang.RTP_Pos_Description, "Waypoint position in raw file units (divide by 100 for meters).\r\nSame world space as cameras and rooms. ");
            AttributeText.Add(aLang.NewAge_LeonSpawn_Category, "Leon Spawn (First Map)");
            AttributeText.Add(aLang.LeonSpawn_PosX_DisplayName, "Position X (Raw)");
            AttributeText.Add(aLang.LeonSpawn_PosY_DisplayName, "Position Y (Raw)");
            AttributeText.Add(aLang.LeonSpawn_PosZ_DisplayName, "Position Z (Raw)");
            AttributeText.Add(aLang.LeonSpawn_Pos_Description, "Leon's spawn position in raw game units (the editor draws it at value / 100).\r\nStored in Bin32\\bio4.exe; use View > Player Options > Save to write it. ");
            AttributeText.Add(aLang.LeonSpawn_AngleY_DisplayName, "Angle Y (Radians)");
            AttributeText.Add(aLang.LeonSpawn_AngleY_Description, "Direction Leon is facing when he spawns, as a float in radians (same unit as the Warp Door destination angle). ");
            AttributeText.Add(aLang.RTP_DistanceTableIndex_DisplayName, "Distance Table Index");
            AttributeText.Add(aLang.RTP_DistanceTableIndex_Description, "Index of this node's first entry inside the global distance table.\r\nMaintained automatically when links are added/removed. ");
            AttributeText.Add(aLang.RTP_ConnectionCount_DisplayName, "Connection Count");
            AttributeText.Add(aLang.RTP_ConnectionCount_Description, "Number of links leaving this node.\r\nUse Connect To / Disconnect From to change it safely. ");
            AttributeText.Add(aLang.RTP_ConnectTo_DisplayName, "Connect To Node");
            AttributeText.Add(aLang.RTP_ConnectTo_Description, "Creates a two-way link between this node and the chosen waypoint,\r\nusing the real 3D distance between them, then rebuilds the routing matrix.\r\nPick \"Node 17\" from the dropdown, or just type 17 and press Enter\r\n(plain decimal numbers, same as the tree names). ");
            AttributeText.Add(aLang.RTP_DisconnectFrom_DisplayName, "Disconnect From Node");
            AttributeText.Add(aLang.RTP_DisconnectFrom_Description, "Removes the two-way link between this node and the chosen waypoint\r\n(both directions), then rebuilds the routing matrix.\r\nThe dropdown lists only the nodes this waypoint is currently linked to. ");
            AttributeText.Add(aLang.RTP_LinksSummary_DisplayName, "Links (readonly)");
            AttributeText.Add(aLang.RTP_LinksSummary_Description, "Current links of this node: target(distance) pairs read from the file's distance table. ");

            //AVL
            AttributeText.Add(aLang.NewAge_AVL_Category, "Lock (AVL)");
            AttributeText.Add(aLang.AVL_AevNumber_DisplayName, "AEV Number");
            AttributeText.Add(aLang.AVL_AevNumber_Description, "Index of the AEV event this lock belongs to. ");
            AttributeText.Add(aLang.AVL_KeyID_DisplayName, "Key ID");
            AttributeText.Add(aLang.AVL_KeyID_Description, "Item required to open this lock.\r\nPick from the dropdown, or type a raw hex value. ");
            AttributeText.Add(aLang.AVL_LockMessage_DisplayName, "Lock Message");
            AttributeText.Add(aLang.AVL_LockMessage_Description, "Message shown when the door gets locked. ");
            AttributeText.Add(aLang.AVL_LockSound_DisplayName, "Lock Sound");
            AttributeText.Add(aLang.AVL_LockSound_Description, "Sound played when the door gets locked. ");
            AttributeText.Add(aLang.AVL_LockCamera_DisplayName, "Lock Camera");
            AttributeText.Add(aLang.AVL_LockCamera_Description, "Camera used when the door gets locked. ");
            AttributeText.Add(aLang.AVL_UnlockMessage_DisplayName, "Unlock Message");
            AttributeText.Add(aLang.AVL_UnlockMessage_Description, "Message shown when the door gets unlocked. ");
            AttributeText.Add(aLang.AVL_UnlockSound_DisplayName, "Unlock Sound");
            AttributeText.Add(aLang.AVL_UnlockSound_Description, "Sound played when the door gets unlocked. ");
            AttributeText.Add(aLang.NewAge_LineArrayCategory, "All bytes of the line");
            AttributeText.Add(aLang.NewAge_LineArrayDisplayName, "Line Array [Hex] (Byte[<<Lenght>>])");
            AttributeText.Add(aLang.NewAge_LineArrayDescription, "Contains all line bytes. \r\nWarning: Be careful when editing, as it may shift the byte positions.");
            AttributeText.Add(aLang.NewAge_DSE_Category, "DSE");

            AttributeText.Add(aLang.UnderDevelopment_Category, "Property Under Development");
            AttributeText.Add(aLang.UnderDevelopment_DisplayName, "Under Development");
            AttributeText.Add(aLang.UnderDevelopment_Description, "Property Under Development");
            AttributeText.Add(aLang.UnderDevelopment_Value, "Under Development");
            AttributeText.Add(aLang.LITP_E_RotYaw_Name, "Rotation Yaw (degrees)");
            AttributeText.Add(aLang.LITP_E_RotYaw_Desc, "Horizontal rotation of the light direction: 0 = toward +Z, 90 = toward +X. Edits Direction X and Z.");
            AttributeText.Add(aLang.LITP_E_RotPitch_Name, "Rotation Pitch (degrees)");
            AttributeText.Add(aLang.LITP_E_RotPitch_Desc, "Vertical rotation of the light direction: +90 = straight up (sky), -90 = straight down, 0 = horizontal. Edits Direction Y.");
            AttributeText.Add(aLang.LITP_G_Cat_UnknownData, "Unknown Data");
            AttributeText.Add(aLang.LITP_G_U_Pad09_Name, "Padding After Fog Type (3 bytes)");
            AttributeText.Add(aLang.LITP_G_U_Pad09_Desc, "Unused bytes after Fog Type.");
            AttributeText.Add(aLang.LITP_G_U_Pad19_Name, "Padding After Mirror Fog Type (3 bytes)");
            AttributeText.Add(aLang.LITP_G_U_Pad19_Desc, "Unused bytes after Mirror Fog Type.");
            AttributeText.Add(aLang.LITP_G_U_Pad31_Name, "Padding After LIT Tuning Target (3 bytes)");
            AttributeText.Add(aLang.LITP_G_U_Pad31_Desc, "Unused bytes after LIT Tuning Target.");
            AttributeText.Add(aLang.LITP_G_U_TuneLightAlpha_Name, "Room Light Tuning Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_U_TuneLightAlpha_Desc, "Alpha byte of the room light tuning color.");
            AttributeText.Add(aLang.LITP_G_U_TuneAmbAlpha_Name, "Room Ambient Tuning Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_U_TuneAmbAlpha_Desc, "Alpha byte of the room ambient tuning color.");
            AttributeText.Add(aLang.LITP_G_U_TuneEspAlpha_Name, "Room Effect Tuning Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_U_TuneEspAlpha_Desc, "Alpha byte of the room effect tuning color.");
            AttributeText.Add(aLang.LITP_G_U_Pad42_Name, "Padding After Player Tev Scale (2 bytes)");
            AttributeText.Add(aLang.LITP_G_U_Pad42_Desc, "Unused bytes after Player Tev Scale.");
            AttributeText.Add(aLang.LITP_G_U_Block49_Name, "Unknown Block (163 bytes)");
            AttributeText.Add(aLang.LITP_G_U_Block49_Desc, "Unknown data between Hokan and Wind, function not known.");
            AttributeText.Add(aLang.LITP_G_U_PadEF_Name, "Padding After Wind [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_U_PadEF_Desc, "Unused byte after Wind Frequency.");
            AttributeText.Add(aLang.LITP_G_U_PadF9_Name, "Padding After LOD Bias (3 bytes)");
            AttributeText.Add(aLang.LITP_G_U_PadF9_Desc, "Unused bytes after LOD Bias.");
            AttributeText.Add(aLang.LITP_E_Cat_UnknownData, "Unknown Data");
            AttributeText.Add(aLang.LITP_E_U_HitRadius_Name, "Hit Radius [Hex] (UInt16)");
            AttributeText.Add(aLang.LITP_E_U_HitRadius_Desc, "HitRadius field of the game light structure, function not known.");
            AttributeText.Add(aLang.LITP_E_U_Dummy26_Name, "Dummy 26 [Hex] (UInt16)");
            AttributeText.Add(aLang.LITP_E_U_Dummy26_Desc, "Dummy field of the game light structure, function not known.");
            AttributeText.Add(aLang.LITP_E_U_Dummy28_Name, "Dummy 28 [Hex] (UInt32)");
            AttributeText.Add(aLang.LITP_E_U_Dummy28_Desc, "Dummy field of the game light structure, function not known.");
            AttributeText.Add(aLang.LITP_E_U_TypeUnused_Name, "Light Type Parameters Unused (28 bytes)");
            AttributeText.Add(aLang.LITP_E_U_TypeUnused_Desc, "End of the light type parameter area, not used by the known light types.");
            AttributeText.Add(aLang.LITP_E_U_AttrRaw_Name, "Light Attribute Parameters Raw (16 bytes)");
            AttributeText.Add(aLang.LITP_E_U_AttrRaw_Desc, "The attribute parameter area as raw bytes, for attributes that have no fields yet.");
            AttributeText.Add(aLang.LITP_E_U_AttrUnused_Name, "Light Attribute Parameters Unused (112 bytes)");
            AttributeText.Add(aLang.LITP_E_U_AttrUnused_Desc, "End of the attribute parameter area, not used by the known attributes.");
            AttributeText.Add(aLang.LITP_E_U_Tail_Name, "Unknown Tail (64 bytes)");
            AttributeText.Add(aLang.LITP_E_U_Tail_Desc, "Last 64 bytes of the light entry, function not known.");
            AttributeText.Add(aLang.LITP_G_Cat_ScrollLighting, "Scroll Lighting");
            AttributeText.Add(aLang.LITP_G_ScrollColor_Name, "Scroll Lighting Color");
            AttributeText.Add(aLang.LITP_G_ScrollColor_Desc, "Ambient color applied to room objects (Xscr / SMD).");
            AttributeText.Add(aLang.LITP_G_ScrollAlpha_Name, "Scroll Lighting Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_ScrollAlpha_Desc, "Alpha of the scroll lighting color (the game files use 0x80).");
            AttributeText.Add(aLang.LITP_G_LightCount_Name, "Light Count");
            AttributeText.Add(aLang.LITP_G_LightCount_Desc, "Number of light entries of this group. Automatic by default (the real number of Entries connected to this group). Type a value to force it; the value is written to the file as typed, so a wrong number breaks the lights of the room in game. Set it back to the real number (or 0) to return to automatic.");
            AttributeText.Add(aLang.LITP_G_Cat_Fog, "Fog");
            AttributeText.Add(aLang.LITP_G_FogType_Name, "Fog Type [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_FogType_Desc, "0 = none, 2 = linear, 4 = exp, 5 = exp2, 6 = reverse exp, 7 = reverse exp2.");
            AttributeText.Add(aLang.LITP_G_FogStart_Name, "Fog Start");
            AttributeText.Add(aLang.LITP_G_FogStart_Desc, "Fog start distance (game units).");
            AttributeText.Add(aLang.LITP_G_FogEnd_Name, "Fog End");
            AttributeText.Add(aLang.LITP_G_FogEnd_Desc, "Fog end distance (game units).");
            AttributeText.Add(aLang.LITP_G_FogColor_Name, "Fog Color");
            AttributeText.Add(aLang.LITP_G_FogColor_Desc, "Fog color.");
            AttributeText.Add(aLang.LITP_G_FogAlpha_Name, "Fog Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_FogAlpha_Desc, "Alpha of the fog color.");
            AttributeText.Add(aLang.LITP_G_MirrorFogType_Name, "Mirror Fog Type [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_MirrorFogType_Desc, "Fog used when the room is drawn in a mirror / reflection. Same values as Fog Type.");
            AttributeText.Add(aLang.LITP_G_MirrorFogStart_Name, "Mirror Fog Start");
            AttributeText.Add(aLang.LITP_G_MirrorFogStart_Desc, "Mirror fog start distance.");
            AttributeText.Add(aLang.LITP_G_MirrorFogEnd_Name, "Mirror Fog End");
            AttributeText.Add(aLang.LITP_G_MirrorFogEnd_Desc, "Mirror fog end distance.");
            AttributeText.Add(aLang.LITP_G_MirrorFogColor_Name, "Mirror Fog Color");
            AttributeText.Add(aLang.LITP_G_MirrorFogColor_Desc, "Mirror fog color.");
            AttributeText.Add(aLang.LITP_G_MirrorFogAlpha_Name, "Mirror Fog Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_MirrorFogAlpha_Desc, "Alpha of the mirror fog color.");
            AttributeText.Add(aLang.LITP_G_Cat_FocusAndBlur, "Focus And Blur");
            AttributeText.Add(aLang.LITP_G_FocusDistance_Name, "Focus Distance");
            AttributeText.Add(aLang.LITP_G_FocusDistance_Desc, "Where the focus starts, as a depth of the game: 0 = at the camera, 65535 = the end of the view. The values are not even: 58982 is about 1000 units from the camera, 64880 about 10000. \r\nOffset[+0x28] (4 bytes)");
            AttributeText.Add(aLang.LITP_G_FocusLevel_Name, "Focus Level");
            AttributeText.Add(aLang.LITP_G_FocusLevel_Desc, "Strength of the Focus: 0 = off, 1 to 3 = light, 4 = medium, 5 = strong, 6 and above = the strongest. \r\nOffset[+0x2D] (Byte)");
            AttributeText.Add(aLang.LITP_G_FocusMode_Name, "Focus Mode [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_FocusMode_Desc, "00 = blurs what is nearer than the Focus Distance, 01 = blurs what is farther. The code of the game has nothing for other values. \r\nOffset[+0x2E] (Byte)");
            AttributeText.Add(aLang.LITP_G_BlurRate_Name, "Blur Rate");
            AttributeText.Add(aLang.LITP_G_BlurRate_Desc, "How much of the previous picture stays on the screen: 0 = off, 255 = almost all of it. \r\nOffset[+0x2F] (Byte)");
            AttributeText.Add(aLang.LITP_G_Cat_LightTuning, "Light Tuning");
            AttributeText.Add(aLang.LITP_G_TuningTarget_Name, "LIT Tuning Target [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_TuningTarget_Desc, "Which lights the three tuning colors below are applied to.");
            AttributeText.Add(aLang.LITP_G_TuningLight_Name, "Room Light Tuning Color");
            AttributeText.Add(aLang.LITP_G_TuningLight_Desc, "Tuning color for the room lights.");
            AttributeText.Add(aLang.LITP_G_TuningAmbient_Name, "Room Ambient Tuning Color");
            AttributeText.Add(aLang.LITP_G_TuningAmbient_Desc, "Tuning color for the room ambient.");
            AttributeText.Add(aLang.LITP_G_TuningEffect_Name, "Room Effect Tuning Color");
            AttributeText.Add(aLang.LITP_G_TuningEffect_Desc, "Tuning color for the room effects.");
            AttributeText.Add(aLang.LITP_G_Cat_Scale, "Scale");
            AttributeText.Add(aLang.LITP_G_ModelTevScale_Name, "Model Tev Scale");
            AttributeText.Add(aLang.LITP_G_ModelTevScale_Desc, "Light scale of models: 0 = x1, 1 = x2, 2 = x4.");
            AttributeText.Add(aLang.LITP_G_PlayerTevScale_Name, "Player Tev Scale");
            AttributeText.Add(aLang.LITP_G_PlayerTevScale_Desc, "Light scale of the player: 0 = x1, 1 = x2, 2 = x4.");
            AttributeText.Add(aLang.LITP_G_FarPlay_Name, "Far Play");
            AttributeText.Add(aLang.LITP_G_FarPlay_Desc, "Fog play ratio (fog_play_ratio): fraction of the fog end used for the far plane.");
            AttributeText.Add(aLang.LITP_G_Hokan_Name, "Hokan [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_Hokan_Desc, "Interpolation flag between lighting groups.");
            AttributeText.Add(aLang.LITP_G_Cat_Wind, "Wind");
            AttributeText.Add(aLang.LITP_G_WindDirection_Name, "Wind Direction");
            AttributeText.Add(aLang.LITP_G_WindDirection_Desc, "Direction of the wind (swinging objects).");
            AttributeText.Add(aLang.LITP_G_WindPower_Name, "Wind Power");
            AttributeText.Add(aLang.LITP_G_WindPower_Desc, "Power of the wind.");
            AttributeText.Add(aLang.LITP_G_WindFrequency_Name, "Wind Frequency");
            AttributeText.Add(aLang.LITP_G_WindFrequency_Desc, "Frequency of the wind.");
            AttributeText.Add(aLang.LITP_G_Cat_PostProcessing, "Post Processing");
            AttributeText.Add(aLang.LITP_G_BlurType_Name, "Blur Type [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_BlurType_Desc, "00 = Normal (trail), 01 = Spread (the trail grows out of the center), 02 = Add (the picture glows). \r\nOffset[+0xF0] (Byte)");
            AttributeText.Add(aLang.LITP_G_BlurPower_Name, "Blur Power");
            AttributeText.Add(aLang.LITP_G_BlurPower_Desc, "Spread: how fast it grows. Add: how much darkness is removed from the glow. Normal does not use it. \r\nOffset[+0xF1] (Byte)");
            AttributeText.Add(aLang.LITP_G_MinLod_Name, "Mipmap Min LOD");
            AttributeText.Add(aLang.LITP_G_MinLod_Desc, "Minimum mipmap level.");
            AttributeText.Add(aLang.LITP_G_MaxLod_Name, "Mipmap Max LOD");
            AttributeText.Add(aLang.LITP_G_MaxLod_Desc, "Maximum mipmap level.");
            AttributeText.Add(aLang.LITP_G_Aniso_Name, "Anisotropy");
            AttributeText.Add(aLang.LITP_G_Aniso_Desc, "Anisotropic filtering level.");
            AttributeText.Add(aLang.LITP_G_ContrastLevel_Name, "Contrast Level");
            AttributeText.Add(aLang.LITP_G_ContrastLevel_Desc, "Contrast level.");
            AttributeText.Add(aLang.LITP_G_ContrastPower_Name, "Contrast Power");
            AttributeText.Add(aLang.LITP_G_ContrastPower_Desc, "Contrast power.");
            AttributeText.Add(aLang.LITP_G_ContrastBias_Name, "Contrast Bias");
            AttributeText.Add(aLang.LITP_G_ContrastBias_Desc, "Contrast bias.");
            AttributeText.Add(aLang.LITP_G_LodBias_Name, "LOD Bias");
            AttributeText.Add(aLang.LITP_G_LodBias_Desc, "Mipmap LOD bias.");
            AttributeText.Add(aLang.LITP_G_Cat_AmbientColors, "Ambient Colors");
            AttributeText.Add(aLang.LITP_G_AmbientEm_Name, "Ambient Enemies And Objects Color");
            AttributeText.Add(aLang.LITP_G_AmbientEm_Desc, "Ambient color of enemies and objects.");
            AttributeText.Add(aLang.LITP_G_AmbientEmAlpha_Name, "Ambient Enemies And Objects Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_AmbientEmAlpha_Desc, "Alpha of the enemies and objects ambient.");
            AttributeText.Add(aLang.LITP_G_AmbientEsp_Name, "Ambient Effects Color");
            AttributeText.Add(aLang.LITP_G_AmbientEsp_Desc, "Ambient color of the effects.");
            AttributeText.Add(aLang.LITP_G_AmbientEspAlpha_Name, "Ambient Effects Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_G_AmbientEspAlpha_Desc, "Alpha of the effects ambient.");
            AttributeText.Add(aLang.LITP_E_Cat_LightTypeParameters, "Light Type Parameters");
            AttributeText.Add(aLang.LITP_E_T_DirX_Name, "Direction X");
            AttributeText.Add(aLang.LITP_E_T_DirX_Desc, "Direction of the light (normalized by the game).");
            AttributeText.Add(aLang.LITP_E_T_DirY_Name, "Direction Y");
            AttributeText.Add(aLang.LITP_E_T_DirY_Desc, "Direction of the light (normalized by the game).");
            AttributeText.Add(aLang.LITP_E_T_DirZ_Name, "Direction Z");
            AttributeText.Add(aLang.LITP_E_T_DirZ_Desc, "Direction of the light (normalized by the game).");
            AttributeText.Add(aLang.LITP_E_T_ParX_Name, "Parallel Offset X");
            AttributeText.Add(aLang.LITP_E_T_ParX_Desc, "Offset of the parallel light.");
            AttributeText.Add(aLang.LITP_E_T_ParY_Name, "Parallel Offset Y");
            AttributeText.Add(aLang.LITP_E_T_ParY_Desc, "Offset of the parallel light.");
            AttributeText.Add(aLang.LITP_E_T_ParZ_Name, "Parallel Offset Z");
            AttributeText.Add(aLang.LITP_E_T_ParZ_Desc, "Offset of the parallel light.");
            AttributeText.Add(aLang.LITP_E_T_Smooth_Name, "Smooth Edge");
            AttributeText.Add(aLang.LITP_E_T_Smooth_Desc, "Smooth edge of the light.");
            AttributeText.Add(aLang.LITP_E_T_CutOff_Name, "Spotlight Cut-off Angle");
            AttributeText.Add(aLang.LITP_E_T_CutOff_Desc, "Cone angle of the spotlight in degrees.");
            AttributeText.Add(aLang.LITP_E_T_SpotEdge_Name, "Spotlight Smooth Edge");
            AttributeText.Add(aLang.LITP_E_T_SpotEdge_Desc, "Smooth edge of the spotlight.");
            AttributeText.Add(aLang.LITP_E_T_CA0_Name, "Custom Angular Attenuation A0");
            AttributeText.Add(aLang.LITP_E_T_CA0_Desc, "Raw GX angular attenuation A0.");
            AttributeText.Add(aLang.LITP_E_T_CA1_Name, "Custom Angular Attenuation A1");
            AttributeText.Add(aLang.LITP_E_T_CA1_Desc, "Raw GX angular attenuation A1.");
            AttributeText.Add(aLang.LITP_E_T_CA2_Name, "Custom Angular Attenuation A2");
            AttributeText.Add(aLang.LITP_E_T_CA2_Desc, "Raw GX angular attenuation A2.");
            AttributeText.Add(aLang.LITP_E_T_CK0_Name, "Custom Distance Attenuation K0");
            AttributeText.Add(aLang.LITP_E_T_CK0_Desc, "Raw GX distance attenuation K0.");
            AttributeText.Add(aLang.LITP_E_T_CK1_Name, "Custom Distance Attenuation K1");
            AttributeText.Add(aLang.LITP_E_T_CK1_Desc, "Raw GX distance attenuation K1.");
            AttributeText.Add(aLang.LITP_E_T_CK2_Name, "Custom Distance Attenuation K2");
            AttributeText.Add(aLang.LITP_E_T_CK2_Desc, "Raw GX distance attenuation K2.");
            AttributeText.Add(aLang.LITP_E_Cat_LightAttributeParameters, "Light Attribute Parameters");
            AttributeText.Add(aLang.LITP_E_A_FlickColor_Name, "Flicker Color");
            AttributeText.Add(aLang.LITP_E_A_FlickColor_Desc, "Flicker: color.");
            AttributeText.Add(aLang.LITP_E_A_FlickAlpha_Name, "Flicker Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_FlickAlpha_Desc, "Flicker: alpha.");
            AttributeText.Add(aLang.LITP_E_A_FlickAmount_Name, "Flicker Amount");
            AttributeText.Add(aLang.LITP_E_A_FlickAmount_Desc, "Flicker: random amplitude added to the color every frame.");
            AttributeText.Add(aLang.LITP_E_A_WaveCenter_Name, "Wave Center");
            AttributeText.Add(aLang.LITP_E_A_WaveCenter_Desc, "Wave: center value.");
            AttributeText.Add(aLang.LITP_E_A_WaveRange_Name, "Wave Range");
            AttributeText.Add(aLang.LITP_E_A_WaveRange_Desc, "Wave: range.");
            AttributeText.Add(aLang.LITP_E_A_WaveSpeed_Name, "Wave Speed");
            AttributeText.Add(aLang.LITP_E_A_WaveSpeed_Desc, "Wave: speed.");
            AttributeText.Add(aLang.LITP_E_A_WaveAngle_Name, "Wave Angle");
            AttributeText.Add(aLang.LITP_E_A_WaveAngle_Desc, "Wave: current angle (radian).");
            AttributeText.Add(aLang.LITP_E_A_RotX_Name, "Spotlight Rotation X");
            AttributeText.Add(aLang.LITP_E_A_RotX_Desc, "Spotlight rotate: rotation X.");
            AttributeText.Add(aLang.LITP_E_A_RotY_Name, "Spotlight Rotation Y");
            AttributeText.Add(aLang.LITP_E_A_RotY_Desc, "Spotlight rotate: rotation Y.");
            AttributeText.Add(aLang.LITP_E_A_RotZ_Name, "Spotlight Rotation Z");
            AttributeText.Add(aLang.LITP_E_A_RotZ_Desc, "Spotlight rotate: rotation Z.");
            AttributeText.Add(aLang.LITP_E_A_ShadowType_Name, "Shadow Type [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_ShadowType_Desc, "Shadow: 5 = foot shadow.");
            AttributeText.Add(aLang.LITP_E_A_ShadowFlags_Name, "Shadow Flags [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_ShadowFlags_Desc, "Shadow: flags (the foot shadow code also uses it as a height offset).");
            AttributeText.Add(aLang.LITP_E_A_ShadowData_Name, "Shadow Angles And Field Of View (8 bytes)");
            AttributeText.Add(aLang.LITP_E_A_ShadowData_Desc, "Shadow: projection angles and field of view, edited as raw bytes.");
            AttributeText.Add(aLang.LITP_E_A_PathIndex_Name, "Path Index [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_PathIndex_Desc, "Path: number of the brightness path in BIO4\\Etc\\Core.udas (the paths are in the game, not in the LIT). \r\nOffset[+0x78] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_PathFlags_Name, "Path Flags [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_PathFlags_Desc, "Path flags: 01 = plays once and then the light goes away, 02 = reversed brightness. \r\nOffset[+0x79] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_FadeStart_Name, "Fade Start");
            AttributeText.Add(aLang.LITP_E_A_FadeStart_Desc, "Fade: start value.");
            AttributeText.Add(aLang.LITP_E_A_FadeSpeed_Name, "Fade Speed");
            AttributeText.Add(aLang.LITP_E_A_FadeSpeed_Desc, "Fade: speed (negative = fade out).");
            AttributeText.Add(aLang.LITP_E_A_ShineX_Name, "Shine Rotation X");
            AttributeText.Add(aLang.LITP_E_A_ShineX_Desc, "Shine: rotation X.");
            AttributeText.Add(aLang.LITP_E_A_ShineY_Name, "Shine Rotation Y");
            AttributeText.Add(aLang.LITP_E_A_ShineY_Desc, "Shine: rotation Y.");
            AttributeText.Add(aLang.LITP_E_A_ShineZ_Name, "Shine Rotation Z");
            AttributeText.Add(aLang.LITP_E_A_ShineZ_Desc, "Shine: rotation Z.");
            AttributeText.Add(aLang.LITP_E_A_ShineSpeed_Name, "Shine Speed");
            AttributeText.Add(aLang.LITP_E_A_ShineSpeed_Desc, "Shine: speed.");
            AttributeText.Add(aLang.LITP_E_A_TgtType_Name, "Spot Target Type [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_TgtType_Desc, "Spot target: 0 = the spotlight follows a part of an enemy.");
            AttributeText.Add(aLang.LITP_E_A_TgtEm_Name, "Spot Target Enemy ID [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_TgtEm_Desc, "Spot target: enemy ID.");
            AttributeText.Add(aLang.LITP_E_A_TgtPart_Name, "Spot Target Part Number [Hex] (Byte)");
            AttributeText.Add(aLang.LITP_E_A_TgtPart_Desc, "Spot target: part number of the enemy.");

            AttributeText.Add(aLang.DSE_HX00_Ushort_DisplayName, "Destiny Room [Hex] (Ushort)");
            AttributeText.Add(aLang.DSE_HX00_Ushort_Description, "Offset[0x01][0x00] \r\n\r\n###############");
            AttributeText.Add(aLang.DSE_HX02_Ushort_DisplayName, "Doorse ID [Hex] (Ushort)");
            AttributeText.Add(aLang.DSE_HX02_Ushort_Description, "Offset[0x03][0x02] \r\n\r\n###############");
            AttributeText.Add(aLang.DSE_HX04_Ushort_DisplayName, "Unknown Hx04 [Hex] (Ushort)");
            AttributeText.Add(aLang.DSE_HX04_Ushort_Description, "Offset[0x05][0x04] \r\n\r\n###############");
            AttributeText.Add(aLang.DSE_HX06_Ushort_DisplayName, "Unknown Hx06 [Hex] (Ushort)");
            AttributeText.Add(aLang.DSE_HX06_Ushort_Description, "Offset[0x07][0x06] \r\n\r\n###############");
            AttributeText.Add(aLang.DSE_HX08_Ushort_DisplayName, "Unknown Hx08 [Hex] (Ushort)");
            AttributeText.Add(aLang.DSE_HX08_Ushort_Description, "Offset[0x09][0x08] \r\n\r\n###############");
            AttributeText.Add(aLang.DSE_HX0A_Ushort_DisplayName, "Unknown Hx0A [Hex] (Ushort)");
            AttributeText.Add(aLang.DSE_HX0A_Ushort_Description, "Offset[0x0B][0x0A] \r\n\r\n###############");

            AttributeText.Add(aLang.EMI_Position_Category, "PositionXYZ");
            AttributeText.Add(aLang.EMI_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.EMI_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.EMI_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.EMI_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.EMI_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.EMI_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");
            AttributeText.Add(aLang.EMI_Angle_Category, "AngleY");
            AttributeText.Add(aLang.EMI_AngleY_Float_DisplayName, "Angle.Y [Dec] (Float)");
            AttributeText.Add(aLang.EMI_AngleY_Hex_DisplayName, "Angle.Y [Hex] (Float)");
            AttributeText.Add(aLang.EMI_Info_Category, "Type descriptor");
            AttributeText.Add(aLang.EMI_WorkType_DisplayName, "WorkType (Byte)");
            AttributeText.Add(aLang.EMI_WorkType_Description, "Offset 0x00. Selector of the point kind. Values seen in the game code: 00 (empty/disabled), 01, 02, 03, 04, 05, 06, 0B, 0E, 0F, 11, 12. Only 01 and 0F are understood.");
            AttributeText.Add(aLang.EMI_Work0_DisplayName, "Work0 (Byte)");
            AttributeText.Add(aLang.EMI_Work0_Description, "Offset 0x01. Sub-type. With WorkType 01: 03 = wander route point, 00 = hide/retreat point. With WorkType 0F: 01/02 = the two ends of a go-to pair.");
            AttributeText.Add(aLang.EMI_Work1_DisplayName, "Work1 (Byte)");
            AttributeText.Add(aLang.EMI_Work1_Description, "Offset 0x02. Runtime state/marker: compared between entries and written (=3) by the game at runtime.");
            AttributeText.Add(aLang.EMI_Work2_DisplayName, "Work2 (Byte)");
            AttributeText.Add(aLang.EMI_Work2_Description, "Offset 0x03. Link/group id: entries of a go-to pair share the same Work2.");
            AttributeText.Add(aLang.EMI_Meaning_DisplayName, "Meaning");
            AttributeText.Add(aLang.EMI_Meaning_Description, "What the game does with this entry, deduced from WorkType + Work0 (read-only).");

            AttributeText.Add(aLang.EFF_EffectGroup_Category, "Effect Group");
            AttributeText.Add(aLang.EFF_EffectGroup_TableOrigin_DisplayName, "Table Origin");
            AttributeText.Add(aLang.EFF_EffectGroup_EntryCountInGroup_DisplayName, "Entry Count In Group");
            AttributeText.Add(aLang.EFF_EffectGroup_Position_Category, "PositionXYZ");
            AttributeText.Add(aLang.EFF_EffectGroup_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_Angle_Category, "AngleXYZ");
            AttributeText.Add(aLang.EFF_EffectGroup_AngleX_Float_DisplayName, "Angle.X [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_AngleX_Hex_DisplayName, "Angle.X [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_AngleY_Float_DisplayName, "Angle.Y [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_AngleY_Hex_DisplayName, "Angle.Y [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_AngleZ_Float_DisplayName, "Angle.Z [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectGroup_AngleZ_Hex_DisplayName, "Angle.Z [Hex] (Float)");

            AttributeText.Add(aLang.EFF_Entry_Order_Category, "Order");
            AttributeText.Add(aLang.EFF_Entry_EntryOrderID_Ushort_DisplayName, "Entry Order ID");

            AttributeText.Add(aLang.EFF_Table2_Category, "EAR Links");
            AttributeText.Add(aLang.EFF_Table2_EffectGroupID_DisplayName, "Effect Group [Hex]");
            AttributeText.Add(aLang.EFF_Table2_EarLinkID_DisplayName, "EAR Link ID [Hex]");
            AttributeText.Add(aLang.EFF_Table2_EffectGroupID_Description, "Offset[0x00]\r\nId of the effect group. The line itself belongs to the group with the same order in Effect 1 (Table 8): line 9 = Effect Group 9.");
            AttributeText.Add(aLang.EFF_Table2_EarLinkID_Description, "Offset[0x02]\r\nWhere the whole group shows.\r\nFFFF = in the whole map, always.\r\n0 to 1F = only while the player is inside an EAR area with this Area Number.\r\nA new or copied effect shows only where its group shows.");
            AttributeText.Add(aLang.EFF_Table2_EarAreas_DisplayName, "EAR Areas With This ID");
            AttributeText.Add(aLang.EFF_Table2_EarAreas_Description, "The areas of the open EAR file that turn this group on (their line numbers).");

            AttributeText.Add(aLang.EFF_Table4_Category, "BIN Model");
            AttributeText.Add(aLang.EFF_Table4_ModelID_DisplayName, "Model ID [Hex]");

            AttributeText.Add(aLang.EFF_Table0_Category, "TPL Texture");
            AttributeText.Add(aLang.EFF_Table0_TextureID_DisplayName, "Texture ID [Hex]");

            AttributeText.Add(aLang.EFF_Table1_Category, "Effect 0 Index");
            AttributeText.Add(aLang.EFF_Table1_CoreID_DisplayName, "Core ID [Hex]");

            AttributeText.Add(aLang.EFF_Table3_Category, "Effect Path");
            AttributeText.Add(aLang.EFF_Table3_PathID_DisplayName, "Path ID [Hex]");

            AttributeText.Add(aLang.EFF_Table6_Category, "Texture Data");
            AttributeText.Add(aLang.EFF_Table6_TextureHeight_DisplayName, "Texture Height");
            AttributeText.Add(aLang.EFF_Table6_TextureWidth_DisplayName, "Texture Width");
            AttributeText.Add(aLang.EFF_Table6_EffectHeight_DisplayName, "Effect Height");
            AttributeText.Add(aLang.EFF_Table6_EffectWidth_DisplayName, "Effect Width");
            AttributeText.Add(aLang.EFF_Table6_TextureCount_DisplayName, "Effect Texture Count");
            AttributeText.Add(aLang.EFF_Table6_Unknown1_DisplayName, "Offset[10]");
            AttributeText.Add(aLang.EFF_Table6_Unknown2_DisplayName, "Offset[11]");

            AttributeText.Add(aLang.EFF_EffectEntry_Category, "Effect Entry");
            AttributeText.Add(aLang.EFF_EffectEntry_GroupOrderID_DisplayName, "Group Order ID");
            AttributeText.Add(aLang.EFF_EffectEntry_TableID_DisplayName, "Table Origin (7 or 8)");
            AttributeText.Add(aLang.EFF_EffectEntry_Position_Category, "PositionXYZ");
            AttributeText.Add(aLang.EFF_EffectEntry_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_Angle_Category, "AngleXYZ");
            AttributeText.Add(aLang.EFF_EffectEntry_AngleX_Float_DisplayName, "Angle.X [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_AngleX_Hex_DisplayName, "Angle.X [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_AngleY_Float_DisplayName, "Angle.Y [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_AngleY_Hex_DisplayName, "Angle.Y [Hex] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_AngleZ_Float_DisplayName, "Angle.Z [Dec] (Float)");
            AttributeText.Add(aLang.EFF_EffectEntry_AngleZ_Hex_DisplayName, "Angle.Z [Hex] (Float)");

            AttributeText.Add(aLang.EFF_Table9_Category, "Table 9");
            AttributeText.Add(aLang.EFF_Table9_GroupOrderID_DisplayName, "Group Order ID");
            AttributeText.Add(aLang.EFF_Table9_Position_Category, "PositionXYZ");
            AttributeText.Add(aLang.EFF_Table9_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.EFF_Table9_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.EFF_Table9_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.EFF_Table9_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.EFF_Table9_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.EFF_Table9_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");

            AttributeText.Add(aLang.EFF_EffectEntry_Basic_Category, "Basic Info");
            AttributeText.Add(aLang.EFF_EffectEntry_StateID_DisplayName, "State I D");
            AttributeText.Add(aLang.EFF_EffectEntry_EspID_DisplayName, "Esp I D");
            AttributeText.Add(aLang.EFF_EffectEntry_TextureID_DisplayName, "Texture I D");
            AttributeText.Add(aLang.EFF_EffectEntry_Time_DisplayName, "Time");
            AttributeText.Add(aLang.EFF_EffectEntry_Parent_DisplayName, "Parent");
            AttributeText.Add(aLang.EFF_EffectEntry_Part_DisplayName, "Part");
            AttributeText.Add(aLang.EFF_EffectEntry_Flags_DisplayName, "Flags");
            AttributeText.Add(aLang.EFF_EffectEntry_Random_Category, "Random Position");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomX_DisplayName, "Random X");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomY_DisplayName, "Random Y");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomZ_DisplayName, "Random Z");
            AttributeText.Add(aLang.EFF_EffectEntry_Speed_Category, "Speed");
            AttributeText.Add(aLang.EFF_EffectEntry_SpeedX_DisplayName, "Speed X");
            AttributeText.Add(aLang.EFF_EffectEntry_SpeedY_DisplayName, "Speed Y");
            AttributeText.Add(aLang.EFF_EffectEntry_SpeedZ_DisplayName, "Speed Z");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaSpeed_DisplayName, "Delta Speed");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomSpeed_Category, "Random Speed");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomSpeedX_DisplayName, "Random Speed X");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomSpeedY_DisplayName, "Random Speed Y");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomSpeedZ_DisplayName, "Random Speed Z");
            AttributeText.Add(aLang.EFF_EffectEntry_Acceleration_Category, "Acceleration");
            AttributeText.Add(aLang.EFF_EffectEntry_AccelerationX_DisplayName, "Acceleration X");
            AttributeText.Add(aLang.EFF_EffectEntry_AccelerationY_DisplayName, "Acceleration Y");
            AttributeText.Add(aLang.EFF_EffectEntry_AccelerationZ_DisplayName, "Acceleration Z");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomAcceleration_Category, "Random Acceleration");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomAccelerationX_DisplayName, "Random Acceleration X");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomAccelerationY_DisplayName, "Random Acceleration Y");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomAccelerationZ_DisplayName, "Random Acceleration Z");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotation_Category, "Random Rotation");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationX_DisplayName, "Random Rotation X");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationY_DisplayName, "Random Rotation Y");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationZ_DisplayName, "Random Rotation Z");
            AttributeText.Add(aLang.EFF_EffectEntry_RotationAcceleration_Category, "Rotation Acceleration");
            AttributeText.Add(aLang.EFF_EffectEntry_RotationAccelerationX_DisplayName, "Rotation Acceleration X");
            AttributeText.Add(aLang.EFF_EffectEntry_RotationAccelerationY_DisplayName, "Rotation Acceleration Y");
            AttributeText.Add(aLang.EFF_EffectEntry_RotationAccelerationZ_DisplayName, "Rotation Acceleration Z");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationAcceleration_Category, "Random Rotation Acceleration");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationAccelerationX_DisplayName, "Random Rotation Acceleration X");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationAccelerationY_DisplayName, "Random Rotation Acceleration Y");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomRotationAccelerationZ_DisplayName, "Random Rotation Acceleration Z");
            AttributeText.Add(aLang.EFF_EffectEntry_Size_Category, "Size");
            AttributeText.Add(aLang.EFF_EffectEntry_Width_DisplayName, "Width");
            AttributeText.Add(aLang.EFF_EffectEntry_Height_DisplayName, "Height");
            AttributeText.Add(aLang.EFF_EffectEntry_RandomSize_DisplayName, "Random Size");
            AttributeText.Add(aLang.EFF_EffectEntry_Grow_DisplayName, "Grow");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaGrow_DisplayName, "Delta Grow");
            AttributeText.Add(aLang.EFF_EffectEntry_Color_Category, "Color");
            AttributeText.Add(aLang.EFF_EffectEntry_ColorR_DisplayName, "Color RGB [Hex] (Byte[3])");
            AttributeText.Add(aLang.EFF_EffectEntry_ColorG_DisplayName, "Color G");
            AttributeText.Add(aLang.EFF_EffectEntry_ColorB_DisplayName, "Color B");
            AttributeText.Add(aLang.EFF_EffectEntry_ColorA_DisplayName, "Color Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaColorR_DisplayName, "Delta Color R");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaColorG_DisplayName, "Delta Color G");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaColorB_DisplayName, "Delta Color B");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaColorA_DisplayName, "Delta Color A");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaColorAttack_DisplayName, "Delta Color Attack");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaColorStartFrame_DisplayName, "Delta Color Start Frame");
            AttributeText.Add(aLang.EFF_EffectEntry_Timing_Category, "Timing");
            AttributeText.Add(aLang.EFF_EffectEntry_DeltaSizeStartFrame_DisplayName, "Delta Size Start Frame");
            AttributeText.Add(aLang.EFF_EffectEntry_LifeTime_DisplayName, "Life Time");
            AttributeText.Add(aLang.EFF_EffectEntry_AnimationSpeed_DisplayName, "Animation Speed");
            AttributeText.Add(aLang.EFF_EffectEntry_ReleaseTime_DisplayName, "Release Time");
            AttributeText.Add(aLang.EFF_EffectEntry_Blend_DisplayName, "Blend");
            AttributeText.Add(aLang.EFF_EffectEntry_Simulation_Category, "Simulation");
            AttributeText.Add(aLang.EFF_EffectEntry_SimulationType_DisplayName, "Simulation Type");
            AttributeText.Add(aLang.EFF_EffectEntry_SimulationPower_DisplayName, "Simulation Power");
            AttributeText.Add(aLang.EFF_EffectEntry_MaskTextureID_DisplayName, "Mask Texture I D");
            AttributeText.Add(aLang.EFF_EffectEntry_ValueIn_DisplayName, "Value In");
            AttributeText.Add(aLang.EFF_EffectEntry_ValueOut_DisplayName, "Value Out");
            AttributeText.Add(aLang.EFF_EffectEntry_Work_Category, "Work (Unknown)");
            AttributeText.Add(aLang.EFF_EffectEntry_Work0_DisplayName, "Work0");
            AttributeText.Add(aLang.EFF_EffectEntry_Work1_DisplayName, "Work1");
            AttributeText.Add(aLang.EFF_EffectEntry_Work2_DisplayName, "Work2");
            AttributeText.Add(aLang.EFF_EffectEntry_Work3_DisplayName, "Work3");
            AttributeText.Add(aLang.EFF_EffectEntry_Work4_DisplayName, "Work4");
            AttributeText.Add(aLang.EFF_EffectEntry_Work5_DisplayName, "Work5");
            AttributeText.Add(aLang.EFF_EffectEntry_Work6_DisplayName, "Work6");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector_Category, "Vectors (Unknown)");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector0X_DisplayName, "Vector0 X");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector0Y_DisplayName, "Vector0 Y");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector0Z_DisplayName, "Vector0 Z");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector1X_DisplayName, "Vector1 X");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector1Y_DisplayName, "Vector1 Y");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector1Z_DisplayName, "Vector1 Z");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector2X_DisplayName, "Vector2 X");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector2Y_DisplayName, "Vector2 Y");
            AttributeText.Add(aLang.EFF_EffectEntry_Vector2Z_DisplayName, "Vector2 Z");
            AttributeText.Add(aLang.EFF_EffectEntry_Spline_Category, "Spline (Unknown)");
            AttributeText.Add(aLang.EFF_EffectEntry_Spline0_DisplayName, "Spline0");
            AttributeText.Add(aLang.EFF_EffectEntry_Spline1_DisplayName, "Spline1");
            AttributeText.Add(aLang.EFF_EffectEntry_Spline2_DisplayName, "Spline2");
            AttributeText.Add(aLang.EFF_EffectEntry_Spline3_DisplayName, "Spline3");
            AttributeText.Add(aLang.EFF_EffectEntry_Path_Category, "Path");
            AttributeText.Add(aLang.EFF_EffectEntry_PathOwn_DisplayName, "Path Own");
            AttributeText.Add(aLang.EFF_EffectEntry_PathNumber_DisplayName, "Path Number");
            AttributeText.Add(aLang.EFF_EffectEntry_PathStart_DisplayName, "Path Start");
            AttributeText.Add(aLang.EFF_EffectEntry_PathRandom_DisplayName, "Path Random");
            AttributeText.Add(aLang.EFF_EffectEntry_Control_Category, "Control / ESP");
            AttributeText.Add(aLang.EFF_EffectEntry_EffType_DisplayName, "Eff Type");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlID_DisplayName, "Control I D");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlFlag_DisplayName, "Control Flag");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlInterval_DisplayName, "Control Interval");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlNumber_DisplayName, "Control Number");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlRP_DisplayName, "Control R P");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlLife_DisplayName, "Control Life");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPath_Category, "Control Path");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathScaleX_DisplayName, "Control Path Scale X");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathScaleY_DisplayName, "Control Path Scale Y");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathScaleZ_DisplayName, "Control Path Scale Z");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathDeltaSize_DisplayName, "Control Path Delta Size");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathDeltaSpeed_DisplayName, "Control Path Delta Speed");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathDeltaAlpha_DisplayName, "Control Path Delta Alpha");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathDeltaInterval_DisplayName, "Control Path Delta Interval");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathRandomInterval_DisplayName, "Control Path Random Interval");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathRotationX_DisplayName, "Control Path Rotation X");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathRotationY_DisplayName, "Control Path Rotation Y");
            AttributeText.Add(aLang.EFF_EffectEntry_ControlPathFlag_DisplayName, "Control Path Flag");

            AttributeText.Add(aLang.ESE_Position_Category, "PositionXYZ");
            AttributeText.Add(aLang.ESE_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.ESE_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.ESE_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.ESE_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.ESE_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.ESE_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");
            AttributeText.Add(aLang.Area_Off, "Off");
            AttributeText.Add(aLang.Area_On, "On");
            AttributeText.Add(aLang.ESE_Bank_Core, "Core (core.xwb)");
            AttributeText.Add(aLang.ESE_Bank_Player, "Player (pl00.xwb)");
            AttributeText.Add(aLang.ESE_Bank_Weapon, "Weapon (wepxxx.xwb)");
            AttributeText.Add(aLang.ESE_Bank_Bgm1, "BGM 1");
            AttributeText.Add(aLang.ESE_Bank_Bgm2, "BGM 2");
            AttributeText.Add(aLang.ESE_Bank_Foot, "Footsteps (foot, rxxxf.xwb)");
            AttributeText.Add(aLang.ESE_Bank_Room, "Room (room, rxxx.xwb)");
            AttributeText.Add(aLang.ESE_Bank_Door, "Door (doorsexxx.xwb)");
            AttributeText.Add(aLang.ESE_Bank_Enemy, "Enemy");
            AttributeText.Add(aLang.FSE_Type_Floor, "Floor: footstep sound and effect");
            AttributeText.Add(aLang.FSE_Type_Mute, "Mute sounds outside the zone");
            AttributeText.Add(aLang.FSE_Type_Music, "Music and ambience (rain, wind...)");
            AttributeText.Add(aLang.FSE_Type_Indoor, "Indoor volume (e.g. quieter thunder)");
            AttributeText.Add(aLang.FSE_Effect_None, "None");
            AttributeText.Add(aLang.FSE_Effect_1, "Core effect 04 / 05, counts as a puddle");
            AttributeText.Add(aLang.FSE_Effect_2, "Core effect 16 / 17");
            AttributeText.Add(aLang.FSE_Effect_3, "Core effect 04 / 05");
            AttributeText.Add(aLang.FSE_Effect_4, "Effect chosen by the room");
            AttributeText.Add(aLang.FSE_Stream_Stop, "Stop");
            AttributeText.Add(aLang.FSE_Stream_Play, "Play");
            AttributeText.Add(aLang.ESE_Sound_Category, "Sound");
            AttributeText.Add(aLang.ESE_Repeat_Category, "Repeat");
            AttributeText.Add(aLang.FSE_Zone_Category, "FSE Zone");
            AttributeText.Add(aLang.FSE_Floor_Category, "Floor");
            AttributeText.Add(aLang.FSE_Music_Category, "Music and Ambience");
            AttributeText.Add(aLang.SAR_Category, "SAR Light");
            AttributeText.Add(aLang.EAR_Category, "EAR Effects");
            AttributeText.Add(aLang.ESE_Enabled_DisplayName, "Enabled");
            AttributeText.Add(aLang.ESE_Enabled_Description, "Offset[0x00] bit 0\r\nThe sound plays by itself while this is on. Some rooms switch it from their own code.");
            AttributeText.Add(aLang.ESE_Number_DisplayName, "Number");
            AttributeText.Add(aLang.ESE_Number_Description, "Offset[0x01]\r\nNumber the room code uses to find this entry (switch it on / off). Keep the original one in the official maps.");
            AttributeText.Add(aLang.ESE_Everywhere_DisplayName, "Play Everywhere");
            AttributeText.Add(aLang.ESE_Everywhere_Description, "Offset[0x02] bit 0\r\nOn: the position is ignored and the volume does not change with the distance.\r\nOff: it gets quieter with the distance, comes from its side (left / right), and walls with EAT collision block it.");
            AttributeText.Add(aLang.ESE_BankNumber_DisplayName, "Sound Bank [Dec] (Ushort)");
            AttributeText.Add(aLang.ESE_BankNumber_Description, "Offset[0x10]\r\nSound file the sound is taken from. See the list below.");
            AttributeText.Add(aLang.ESE_Bank_DisplayName, "Sound Bank");
            AttributeText.Add(aLang.ESE_Bank_Description, "Offset[0x10]\r\nSound file the sound is taken from. Room is the usual one for environment sounds.");
            AttributeText.Add(aLang.ESE_SoundNumber_DisplayName, "Sound Number");
            AttributeText.Add(aLang.ESE_SoundNumber_Description, "Offset[0x14]\r\nCue name of the sound in the .xsb of the bank (XACT). Decimal, like XACT shows it; the Son of Persia tool shows it in hex.");
            AttributeText.Add(aLang.ESE_PlayCount_DisplayName, "Play Count");
            AttributeText.Add(aLang.ESE_PlayCount_Description, "Offset[0x1E]\r\n0 = repeats forever, 1 or more = plays that many times, negative = never plays.\r\nTurn off the loop of the sound in XACT when you use the repeat from here, or the two get mixed.");
            AttributeText.Add(aLang.ESE_StartDelay_DisplayName, "Start Delay [1/64 frame]");
            AttributeText.Add(aLang.ESE_StartDelay_Description, "Offset[0x1A]\r\nWait before the first time. 64 = 1 frame, 1920 = 1 second (30 frames).");
            AttributeText.Add(aLang.ESE_Interval_DisplayName, "Interval [frames]");
            AttributeText.Add(aLang.ESE_Interval_Description, "Offset[0x18]\r\nFrames from the start of one play to the next (30 = 1 second), so make it longer than the .wav. The game only holds up to 1023. 0 = use the random interval.");
            AttributeText.Add(aLang.ESE_RandomBase_DisplayName, "Random Interval: Minimum [frames]");
            AttributeText.Add(aLang.ESE_RandomBase_Description, "Offset[0x20]\r\nOnly used when Interval is 0. Minimum + random part can not pass 1023.");
            AttributeText.Add(aLang.ESE_RandomRange_DisplayName, "Random Interval: Random Part [frames]");
            AttributeText.Add(aLang.ESE_RandomRange_Description, "Offset[0x22]\r\nOnly used when Interval is 0: adds 0 to (this value - 1) frames, 255 at most. 0 = adds 0 to 255.");
            AttributeText.Add(aLang.FSE_Enabled_DisplayName, "Enabled");
            AttributeText.Add(aLang.FSE_Enabled_Description, "Offset[0x00] bit 0\r\nThe game skips the zone when this is off. Some rooms switch it from their own code.");
            AttributeText.Add(aLang.FSE_ZoneTypeNumber_DisplayName, "Zone Type [Dec] (Byte)");
            AttributeText.Add(aLang.FSE_ZoneTypeNumber_Description, "Offset[0x01]\r\nWhat the zone does. See the list below.");
            AttributeText.Add(aLang.FSE_ZoneType_DisplayName, "Zone Type");
            AttributeText.Add(aLang.FSE_ZoneType_Description, "Offset[0x01]\r\nFloor: footsteps. Mute: while the player is inside, the sounds outside that allow it are almost silent. Music and ambience: songs, rain, wind, crickets. Indoor: while the player is inside, sounds use their indoor volume (thunder gets quieter).\r\nWhen two zones of the same type overlap, the first one in the list wins. Different types can overlap.");
            AttributeText.Add(aLang.FSE_Number_DisplayName, "Number");
            AttributeText.Add(aLang.FSE_Number_Description, "Offset[0x02]\r\nNumber the room code uses to find this zone. Music zones need different numbers: the game remembers the last one it applied.");
            AttributeText.Add(aLang.FSE_Priority_DisplayName, "Priority");
            AttributeText.Add(aLang.FSE_Priority_Description, "Offset[0x04]\r\nCalled priority in the modding guides. The official files use 8. bio4.exe 1.0.6 does not read it when it looks for a zone: the order in the list is what counts.");
            AttributeText.Add(aLang.FSE_Group_DisplayName, "Group");
            AttributeText.Add(aLang.FSE_Group_Description, "Offset[0x03]\r\nThe zone only works while this is the current group of the room. The room starts with group 0.");
            AttributeText.Add(aLang.FSE_FootSoundSet_DisplayName, "Footstep Sound Set");
            AttributeText.Add(aLang.FSE_FootSoundSet_Description, "Offset[0x44]\r\nWhich set of footsteps of the map is used (metal, wood, water...). The sets are in snd\\foot\\stX\\rXXXf.xwb. The game adds 30 x this value to the sound number.");
            AttributeText.Add(aLang.FSE_FootEffectNumber_DisplayName, "Footstep Effect [Dec] (Byte)");
            AttributeText.Add(aLang.FSE_FootEffectNumber_Description, "Offset[0x45]\r\nEffect shown at each step. See the list below. The game only knows 0 to 4.");
            AttributeText.Add(aLang.FSE_FootEffect_DisplayName, "Footstep Effect");
            AttributeText.Add(aLang.FSE_FootEffect_Description, "Offset[0x45]\r\nEffect shown at each step (walking / running).");
            AttributeText.Add(aLang.FSE_ShellSound_DisplayName, "Bullet Shell Sound");
            AttributeText.Add(aLang.FSE_ShellSound_Description, "Offset[0x46]\r\nAdded to the sound number of a bullet shell hitting the ground.");
            AttributeText.Add(aLang.FSE_UsePlayerSteps_DisplayName, "Use For: Player Footsteps");
            AttributeText.Add(aLang.FSE_UsePlayerSteps_Description, "Offset[0x47] bit 0\r\nThe zone changes the footsteps of the player and their effect. Some enemies use the same sounds. The official files almost always have the three options on.");
            AttributeText.Add(aLang.FSE_UseEnemySteps_DisplayName, "Use For: Enemy Footsteps");
            AttributeText.Add(aLang.FSE_UseEnemySteps_Description, "Offset[0x47] bit 1\r\nThe zone changes the footsteps of the Ganados (sounds 16 to 19 of the bank). The player also uses 18 and 19 in some moves, like jumping through a window.");
            AttributeText.Add(aLang.FSE_UseShells_DisplayName, "Use For: Bullet Shells");
            AttributeText.Add(aLang.FSE_UseShells_Description, "Offset[0x47] bit 2\r\nThe zone changes the sound of the bullet shells.");
            AttributeText.Add(aLang.FSE_Bgm1Change_DisplayName, "Ambience 1: Change Volume");
            AttributeText.Add(aLang.FSE_Bgm1Change_Description, "Offset[0x44] bit 0\r\nBackground sound number 1 that the room itself starts (bio4midi.xwb), for example rain, wind or crickets. A zone can only change the ones the room already plays.\r\nOff: the zone does not touch it.");
            AttributeText.Add(aLang.FSE_Bgm1UseVolume_DisplayName, "Ambience 1: Use This Volume");
            AttributeText.Add(aLang.FSE_Bgm1UseVolume_Description, "Offset[0x45] bit 0\r\nOn: goes to the volume below (entering a building). Off: goes back to its normal volume (going out). The official maps put the two zones side by side.");
            AttributeText.Add(aLang.FSE_Bgm1Volume_DisplayName, "Ambience 1: Volume");
            AttributeText.Add(aLang.FSE_Bgm1Volume_Description, "Offset[0x46]\r\n0 = silent, 127 = maximum. The official maps use 1 to cancel it.");
            AttributeText.Add(aLang.FSE_Bgm1Fade_DisplayName, "Ambience 1: Fade Time");
            AttributeText.Add(aLang.FSE_Bgm1Fade_Description, "Offset[0x48]\r\nHow long the change takes. 0 = at once. Official maps: 5 to 600. Up to 32767.");
            AttributeText.Add(aLang.FSE_Bgm2Change_DisplayName, "Ambience 2: Change Volume");
            AttributeText.Add(aLang.FSE_Bgm2Change_Description, "Offset[0x44] bit 1\r\nBackground sound number 2 that the room itself starts (bio4midi.xwb), for example rain, wind or crickets. A zone can only change the ones the room already plays.\r\nOff: the zone does not touch it.");
            AttributeText.Add(aLang.FSE_Bgm2UseVolume_DisplayName, "Ambience 2: Use This Volume");
            AttributeText.Add(aLang.FSE_Bgm2UseVolume_Description, "Offset[0x45] bit 1\r\nOn: goes to the volume below (entering a building). Off: goes back to its normal volume (going out). The official maps put the two zones side by side.");
            AttributeText.Add(aLang.FSE_Bgm2Volume_DisplayName, "Ambience 2: Volume");
            AttributeText.Add(aLang.FSE_Bgm2Volume_Description, "Offset[0x47]\r\n0 = silent, 127 = maximum. The official maps use 1 to cancel it.");
            AttributeText.Add(aLang.FSE_Bgm2Fade_DisplayName, "Ambience 2: Fade Time");
            AttributeText.Add(aLang.FSE_Bgm2Fade_Description, "Offset[0x4C]\r\nHow long the change takes. 0 = at once. Official maps: 5 to 600. Up to 32767.");
            AttributeText.Add(aLang.FSE_StreamChange_DisplayName, "Song: Control It");
            AttributeText.Add(aLang.FSE_StreamChange_Description, "Offset[0x44] bit 4\r\nOff: the zone does not touch the song (bio4bgm.xwb).");
            AttributeText.Add(aLang.FSE_StreamAction_DisplayName, "Song: Action");
            AttributeText.Add(aLang.FSE_StreamAction_Description, "Offset[0x45] bit 4\r\nPlay or stop the song below when the player enters. Stop also works on a song started by the room or by a fight, if the number is the same.");
            AttributeText.Add(aLang.FSE_StreamBank_DisplayName, "Song: Bank");
            AttributeText.Add(aLang.FSE_StreamBank_Description, "Offset[0x50]\r\nBank (file) of the song. 0 = bio4bgm, the usual one.");
            AttributeText.Add(aLang.FSE_StreamNumber_DisplayName, "Song: Number");
            AttributeText.Add(aLang.FSE_StreamNumber_Description, "Offset[0x52]\r\nNumber of the song inside its bank. In the Song ID lists it is the first half in hex: 0x190000 = bank 0, number 25 (0x19).");
            AttributeText.Add(aLang.FSE_StreamFade_DisplayName, "Song: Fade Time");
            AttributeText.Add(aLang.FSE_StreamFade_Description, "Offset[0x54]\r\nFade in when it plays, fade out when it stops. 0 = at once. Official maps use values like 400 or 631.");
            AttributeText.Add(aLang.SAR_LeonLight_DisplayName, "Player: Light Index");
            AttributeText.Add(aLang.SAR_LeonLight_Description, "Offset[0x02]\r\nIndex of the light inside the LIT group (0 = first). 255 = the area does not affect this character.\r\nThe number is the same for every LIT group, so keep that light in the same place in all of them. The light only changes on the characters, not on the map.");
            AttributeText.Add(aLang.SAR_PartnerLight_DisplayName, "Partner (Ashley): Light Index");
            AttributeText.Add(aLang.SAR_PartnerLight_Description, "Offset[0x39]\r\nIndex of the light inside the LIT group (0 = first). 255 = the area does not affect this character.\r\nThe number is the same for every LIT group, so keep that light in the same place in all of them. The light only changes on the characters, not on the map.");
            AttributeText.Add(aLang.SAR_EnemyLight_DisplayName, "Enemies / Others: Light Index");
            AttributeText.Add(aLang.SAR_EnemyLight_Description, "Offset[0x03]\r\nIndex of the light inside the LIT group (0 = first). 255 = the area does not affect this character.\r\nThe number is the same for every LIT group, so keep that light in the same place in all of them. The light only changes on the characters, not on the map.");
            AttributeText.Add(aLang.SAR_LightPower_DisplayName, "Light Power [%]");
            AttributeText.Add(aLang.SAR_LightPower_Description, "Offset[0x38]\r\nBrightness of that light on the character while it is inside the area: 100 = normal, 32 = like the shade of a building, 0 = the light does not reach it, up to 127. It changes smoothly.\r\n0xFF does not mean full light: the game reads it as -1, which is dark.\r\nWhen two areas overlap, the first one in the list wins.");
            AttributeText.Add(aLang.EAR_AreaNumber_DisplayName, "Area Number");
            AttributeText.Add(aLang.EAR_AreaNumber_Description, "Offset[0x02]\r\nAn EAR area turns effects on: they show while the player is inside and go away when he leaves. This saves performance, and keeps rain out of buildings.\r\nThis number (0 to 31) is the link: every line of EFF Table 2 whose EAR Link ID is the same number belongs to this area. Line N of Table 2 = Effect Group N of Effect 1.\r\nExample: area number 4, and line 9 of Table 2 has EAR Link ID 4: all effects of Effect Group 9 show only here.\r\nSeveral areas can share one number. For an effect that shows in the whole map no area is needed: put FFFF in Table 2.");
            AttributeText.Add(aLang.EAR_Indoor_DisplayName, "Indoor (no rain)");
            AttributeText.Add(aLang.EAR_Indoor_Description, "Offset[0x34] bit 0\r\nOn: the area counts as indoors, so the rain and its water drops are not shown there.");
            AttributeText.Add(aLang.EAR_Linked_DisplayName, "Linked Effect Groups");
            AttributeText.Add(aLang.EAR_Linked_Description, "The effect groups of the open EFF file that show only inside this area: the ones with this Area Number as EAR Link ID in EFF Table 2.\r\nTo link another group, change its line in EFF Table 2.");
            AttributeText.Add(aLang.EAR_Linked_NoEff, "Open the EFF of the map to see them");
            AttributeText.Add(aLang.EAR_Linked_NoEar, "Open the EAR of the map to see them");
            AttributeText.Add(aLang.EAR_Linked_None, "None");
            AttributeText.Add(aLang.EAR_Linked_Everywhere, "Everywhere (no area needed)");

            AttributeText.Add(aLang.LIT_Light_Metadata_Category, "Light Metadata Category");
            AttributeText.Add(aLang.LIT_Light_Type_Byte_DisplayName, "Light Type [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Format_Byte_DisplayName, "Light Format [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Mask_Byte_DisplayName, "Light Mask [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Mask_List_DisplayName, "Light Mask [List] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Mask_List_Description, "Which models this light affects. Every bit is a kind of model, the game keeps the light when (model mask AND light mask) is not zero: 01 = Leon, 02 = enemies, 10 = Stage + ETM + 3D Effects (SEE), 20 = ITM models, 40 = Ashley. Bits 04 and 08 are not known. Bit 80 changes nothing.");
            AttributeText.Add(aLang.LIT_FogType_List_DisplayName, "Fog Type [List] (Byte)");
            AttributeText.Add(aLang.LIT_MirrorFogType_List_DisplayName, "Fog Mirror Type [List] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Type_List_DisplayName, "Light Type [List] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Attributes_List_DisplayName, "Light Attributes [List] (Byte)");
            AttributeText.Add(aLang.LIT_Parent_List_DisplayName, "Parent [List] (Byte)");
            AttributeText.Add(aLang.LIT_ParentID_List_DisplayName, "Parent ID [List] (Ushort)");
            AttributeText.Add(aLang.LIT_ParentID_List_Description, "Only shown when Parent is 03 (ETS) and an ETS file is open: pick the ETS object this light is tied to.");
            AttributeText.Add(aLang.ActiveType_List_DisplayName, "Active type [List] (Byte)");
            AttributeText.Add(aLang.LIT_Light_Attributes_Byte_DisplayName, "Light Attributes [Hex] (Byte)");

            AttributeText.Add(aLang.LIT_Light_Definition_Category, "Light Definition Category");
            AttributeText.Add(aLang.LIT_PositionX_Float_DisplayName, "Position.X [Dec] (Float)");
            AttributeText.Add(aLang.LIT_PositionX_Hex_DisplayName, "Position.X [Hex] (Float)");
            AttributeText.Add(aLang.LIT_PositionY_Float_DisplayName, "Position.Y [Dec] (Float)");
            AttributeText.Add(aLang.LIT_PositionY_Hex_DisplayName, "Position.Y [Hex] (Float)");
            AttributeText.Add(aLang.LIT_PositionZ_Float_DisplayName, "Position.Z [Dec] (Float)");
            AttributeText.Add(aLang.LIT_PositionZ_Hex_DisplayName, "Position.Z [Hex] (Float)");
            AttributeText.Add(aLang.LIT_RangeRadius_Float_DisplayName, "Range Radius [Dec] (Float)");
            AttributeText.Add(aLang.LIT_RangeRadius_Hex_DisplayName, "Range Radius [Hex] (Float)");
            AttributeText.Add(aLang.LIT_ColorRGB_ByteArray3_DisplayName, "Color RGB [Hex] (Byte[3])");
            AttributeText.Add(aLang.LIT_ColorAlfa_Byte_DisplayName, "Color Alpha [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Intensity_Float_DisplayName, "Intensity [Dec] (Float)");
            AttributeText.Add(aLang.LIT_Intensity_Hex_DisplayName, "Intensity [Hex] (Float)");

            AttributeText.Add(aLang.LIT_Object_Settings_Category, "Object Settings Category");
            AttributeText.Add(aLang.LIT_Flag_Byte_DisplayName, "Flag [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Parent_Byte_DisplayName, "Parent [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Subgroup_Byte_DisplayName, "Subgroup [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_Priority_Byte_DisplayName, "Priority [Hex] (Byte)");
            AttributeText.Add(aLang.LIT_ParentID_Ushort_DisplayName, "Parent ID [Hex] (Ushort)");
            AttributeText.Add(aLang.LIT_PartNumber_Ushort_DisplayName, "Part Number [Hex] (Ushort)");

            AttributeText.Add(aLang.LIT_Entry_Order_Category, "Order Category");
            AttributeText.Add(aLang.LIT_Entry_EntryOrderID_Ushort_DisplayName, "EntryOrderID [Dec] (Ushort)");
            AttributeText.Add(aLang.LIT_Entry_GroupOrderID_Ushort_DisplayName, "GroupOrderID [Dec] (Ushort)");

            AttributeText.Add(aLang.LIT_Group_Order_Category, "Order Category");
            AttributeText.Add(aLang.LIT_Group_GroupOrderID_Ushort_DisplayName, "GroupOrderID [Dec] (Ushort)");
            AttributeText.Add(aLang.LIT_Group_LIT_GetEntryCountInGroup_Int_DisplayName, "Entry Count [Dec] (Int)");
            AttributeText.Add(aLang.TriggerZoneTrueY_Float_DisplayName, "TriggerZone True Y [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneTrueY_Hex_DisplayName, "TriggerZone True Y [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneTrueY_Description, "Offset[0x0B][0x0A][0x09][0x08]  \r\nTAG: TriggerZoneTrueY  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneMoreHeight_Float_DisplayName, "TriggerZone More Height [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneMoreHeight_Hex_DisplayName, "TriggerZone More Height [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneMoreHeight_Description, "Offset[0x0F][0x0E][0x0D][0x0C]  \r\nTAG: TriggerZoneMoreHeight  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCircleRadius_Float_DisplayName, "TriggerZone Circle Radius [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCircleRadius_Hex_DisplayName, "TriggerZone Circle Radius [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCircleRadius_Description, "Offset[0x13][0x12][0x11][0x10]  \r\nTAG: TriggerZoneCircleRadius  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner0_X_Float_DisplayName, "TriggerZone Corner0.X [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner0_X_Hex_DisplayName, "TriggerZone Corner0.X [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner0_X_Description, "Offset[0x17][0x16][0x15][0x14]  \r\nTAG: TZC_0.X  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner0_Z_Float_DisplayName, "TriggerZone Corner0.Z [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner0_Z_Hex_DisplayName, "TriggerZone Corner0.Z [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner0_Z_Description, "Offset[0x1B][0x1A][0x19][0x18]  \r\nTAG: TZC_0.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner1_X_Float_DisplayName, "TriggerZone Corner1.X [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner1_X_Hex_DisplayName, "TriggerZone Corner1.X [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner1_X_Description, "Offset[0x1F][0x1E][0x1D][0x1C]  \r\nTAG: TZC_1.X  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner1_Z_Float_DisplayName, "TriggerZone Corner1.Z [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner1_Z_Hex_DisplayName, "TriggerZone Corner1.Z [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner1_Z_Description, "Offset[0x23][0x22][0x21][0x20]  \r\nTAG: TZC_1.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner2_X_Float_DisplayName, "TriggerZone Corner2.X [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner2_X_Hex_DisplayName, "TriggerZone Corner2.X [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner2_X_Description, "Offset[0x27][0x26][0x25][0x24]  \r\nTAG: TZC_2.X  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner2_Z_Float_DisplayName, "TriggerZone Corner2.Z [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner2_Z_Hex_DisplayName, "TriggerZone Corner2.Z [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner2_Z_Description, "Offset[0x2B][0x2A][0x29][0x28]  \r\nTAG: TZC_2.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner3_X_Float_DisplayName, "TriggerZone Corner3.X [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner3_X_Hex_DisplayName, "TriggerZone Corner3.X [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner3_X_Description, "Offset[0x2F][0x2E][0x2D][0x2C]  \r\nTAG: TZC_3.X  \r\n\r\n###############");

            AttributeText.Add(aLang.TriggerZoneCorner3_Z_Float_DisplayName, "TriggerZone Corner3.Z [Dec] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner3_Z_Hex_DisplayName, "TriggerZone Corner3.Z [Hex] (Float)");
            AttributeText.Add(aLang.TriggerZoneCorner3_Z_Description, "Offset[0x33][0x32][0x31][0x30]  \r\nTAG: TZC_3.Z  \r\n\r\n###############");

            // GENERAL
            AttributeText.Add(aLang.Unknown_GG_ByteArray4_DisplayName, "Next Address (GG) [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_GG_ByteArray4_Description, "Offset[0x00][0x01][0x02][0x03]  \r\nTAG: U_GG  \r\n\r\nPointer that the game fills in while it runs.");

            AttributeText.Add(aLang.Unknown_GH_Byte_DisplayName, "Unknown GH [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_GH_Byte_Description, "Offset[0x04]  \r\nTAG: U_GH  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_GK_ByteArray2_DisplayName, "Unknown GK [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_GK_ByteArray2_Description, "Offset[0x06][0x07]  \r\nTAG: U_GK  \r\n\r\n###############");


            AttributeText.Add(aLang.Unknown_KG_Byte_DisplayName, "Active type [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_KG_Byte_Description, "Offset[0x34]  \r\nTAG: U_KG  \r\n\r\n0x02: Disabled, \r\n0x03: Enabled.");

            AttributeText.Add(aLang.Unknown_KJ_Byte_DisplayName, "Hit Type (KJ) [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_KJ_Byte_Description, "Offset[0x37]  \r\nTAG: U_KJ  \r\n\r\n0x01: Under, \r\n0x02: Front, \r\n0x04: Under Angle, \r\n0x08: Front Angle.");
            AttributeText.Add(aLang.SpecialT01_RMRN_Name, "Padding");
            AttributeText.Add(aLang.SpecialT01_RP_Name, "Part Number + Key Sound Effect");
            AttributeText.Add(aLang.SpecialT01_RQ_Name, "Open Sound Effect + Fade Effect");
            AttributeText.Add(aLang.SpecialT04_HH_Name, "Enemy Group Target + Action");
            AttributeText.Add(aLang.SpecialT04_HH_Description, "Byte 1, target, 0x00: Room, 0x01: Room Save, 0x02: Scenario Flags. \r\nByte 2, action, 0x00: On, 0x01: Off.");
            AttributeText.Add(aLang.SpecialT05_HH_Name, "Message Type");
            AttributeText.Add(aLang.SpecialT05_HH_Description, "0x0000: Room Message, \r\n0x0100: Common Message.");
            AttributeText.Add(aLang.SpecialT08_HHHK_Name, "Terminal Number");
            AttributeText.Add(aLang.SpecialT0A_HHHK_Name, "Damage Cooldown");
            AttributeText.Add(aLang.SpecialT0A_HHHK_Description, "Time until the player can be hurt again.");
            AttributeText.Add(aLang.SpecialT0A_RHRJ_Name, "Damage Angle");
            AttributeText.Add(aLang.SpecialT0A_RHRJ_Description, "Both fields together are one Float.");
            AttributeText.Add(aLang.SpecialT0B_HHHK_Name, "Function Pointer 1");
            AttributeText.Add(aLang.SpecialT0B_HLHM_Name, "Function Pointer 2");
            AttributeText.Add(aLang.SpecialT0B_HN_Name, "Active + Padding");
            AttributeText.Add(aLang.SpecialT0B_HR_Name, "Padding");
            AttributeText.Add(aLang.SpecialT0B_RKRL_Name, "SAT Flags");
            AttributeText.Add(aLang.SpecialT0B_RMRN_Name, "EAT Flags");
            AttributeText.Add(aLang.SpecialT0B_RPRQ_Name, "Set Flags");
            AttributeText.Add(aLang.SpecialT0D_HHHK_Name, "Field ID");
            AttributeText.Add(aLang.SpecialT11_HK_Name, "Needed Item Number high");

            AttributeText.Add(aLang.Unknown_LI_Byte_DisplayName, "Trigger Type [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_LI_Byte_Description, "Offset[0x38]  \r\nTAG: U_LI  \r\n\r\n0x01: Auto, \r\n0x02: Manual, \r\n0x04: Semi Auto, \r\n0x08: Action Button, \r\n0x80: One Time (can be added to the others).");

            AttributeText.Add(aLang.Unknown_LO_Byte_DisplayName, "Target Type [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_LO_Byte_Description, "Offset[0x39]  \r\nTAG: U_LO  \r\n\r\n0x01: Player, \r\n0x02: Enemy, \r\n0x04: Object, \r\n0x08: Ashley.");

            AttributeText.Add(aLang.Unknown_LU_Byte_DisplayName, "Unknown LU [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_LU_Byte_Description, "Offset[0x3A]  \r\nTAG: U_LU  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_LH_Byte_DisplayName, "Unknown LH [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_LH_Byte_Description, "Offset[0x3B]  \r\nTAG: U_LH  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_MI_ByteArray2_DisplayName, "MIMO Address low (MI) [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_MI_ByteArray2_Description, "Offset[0x3C][0x3D]  \r\nTAG: U_MI  \r\n\r\nPointer that the game fills in while it runs.");

            AttributeText.Add(aLang.Unknown_MO_ByteArray2_DisplayName, "MIMO Address high (MO) [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_MO_ByteArray2_Description, "Offset[0x3E][0x3F]  \r\nTAG: U_MO  \r\n\r\nPointer that the game fills in while it runs.");

            AttributeText.Add(aLang.Unknown_MU_ByteArray2_DisplayName, "MUNI Address low (MU) [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_MU_ByteArray2_Description, "Offset[0x40][0x41]  \r\nTAG: U_MU  \r\n\r\nPointer that the game fills in while it runs.");

            AttributeText.Add(aLang.Unknown_NI_ByteArray2_DisplayName, "MUNI Address high (NI) [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_NI_ByteArray2_Description, "Offset[0x42][0x43]  \r\nTAG: U_NI  \r\n\r\nPointer that the game fills in while it runs.");

            AttributeText.Add(aLang.Unknown_NO_Byte_DisplayName, "Priority [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_NO_Byte_Description, "Offset[0x44]  \r\nTAG: U_NO  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_NS_Byte_DisplayName, "Unknown NS [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_NS_Byte_Description, "Offset[0x45]  \r\nTAG: U_NS  \r\n\r\n###############");

            AttributeText.Add(aLang.RefInteractionType_Byte_DisplayName, "Ref Interaction Type [Hex] (Byte)");
            AttributeText.Add(aLang.RefInteractionType_List_DisplayName, "Ref Interaction Type (List)");
            AttributeText.Add(aLang.RefInteractionType_Byte_Description, "Offset[0x46]  \r\nTAG: REF_INTERACTION_TYPE  \r\n\r\n###############");

            AttributeText.Add(aLang.RefInteractionIndex_Byte_DisplayName, "Ref Interaction Index [Hex] (Byte)");
            AttributeText.Add(aLang.RefInteractionIndex_Byte_Description, "Offset[0x47]  \r\nTAG: REF_INTERACTION_INDEX  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_NT_Byte_DisplayName, "Hit Angle (NT) [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_NT_Byte_Description, "Offset[0x48]  \r\nTAG: U_NT  \r\n\r\nDirection of the player that Hit Type 0x04 / 0x08 asks for.");

            AttributeText.Add(aLang.Unknown_NU_Byte_DisplayName, "Open Angle (NU) [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_NU_Byte_Description, "Offset[0x49]  \r\nTAG: U_NU  \r\n\r\nHow far the player may look away from Hit Angle.");

            AttributeText.Add(aLang.PromptMessage_Byte_DisplayName, "Prompt Message [Hex] (Byte)");
            AttributeText.Add(aLang.PromptMessage_List_DisplayName, "Prompt Message (List)");
            AttributeText.Add(aLang.PromptMessage_Byte_Description, "Offset[0x4A]  \r\nTAG: PromptMessage  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_PI_Byte_DisplayName, "Unknown PI [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_PI_Byte_Description, "Offset[0x4B]  \r\nTAG: U_PI  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_PO_ByteArray4_DisplayName, "Unknown PO [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_PO_ByteArray4_Description, "Offset[0x4C][0x4D][0x4E][0x4F]  \r\nTAG: U_PO  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_PU_ByteArray2_DisplayName, "Unknown PU [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_PU_ByteArray2_Description, "Offset[0x50][0x51]  \r\nTAG: U_PU  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_PK_Byte_DisplayName, "Game Region (PK) [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_PK_Byte_Description, "Offset[0x52]  \r\nTAG: U_PK  \r\n\r\n0x00: None, \r\n0x01: Japan, \r\n0x02: USA.");

            AttributeText.Add(aLang.MessageColor_Byte_DisplayName, "Message Color [Hex] (Byte)");
            AttributeText.Add(aLang.MessageColor_Byte_Description, "Offset[0x53]  \r\nTAG: MessageColor  \r\n\r\nColor of the displayed message, being: \r\n00: Default or White \r\n01: Green \r\n02: Red \r\n Another Value: Aka Default");

            AttributeText.Add(aLang.Unknown_QI_ByteArray4_DisplayName, "Unknown QI [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_QI_ByteArray4_Description, "Offset[0x54][0x55][0x56][0x57]  \r\nTAG: U_QI  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_QO_ByteArray4_DisplayName, "Unknown QO [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_QO_ByteArray4_Description, "Offset[0x58][0x59][0x5A][0x5B]  \r\nTAG: U_QO  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_QU_ByteArray4_DisplayName, "Unknown QU [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_QU_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_QU  \r\n\r\n###############");


            ////Unknown/geral types

            AttributeText.Add(aLang.Unknown_HH_ByteArray2_DisplayName, "Unknown HH [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_HH_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_HH  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_HK_ByteArray2_DisplayName, "Unknown HK [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_HK_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_HK  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_HL_ByteArray2_DisplayName, "Unknown HL [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_HL_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_HL  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_HM_ByteArray2_DisplayName, "Unknown HM [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_HM_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_HM  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_HN_ByteArray2_DisplayName, "Unknown HN [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_HN_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_HN  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_HR_ByteArray2_DisplayName, "Unknown HR [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_HR_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_HR  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RH_ByteArray2_DisplayName, "Unknown RH [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RH_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RH  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RJ_ByteArray2_DisplayName, "Unknown RJ [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RJ_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RJ  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RK_ByteArray2_DisplayName, "Unknown RK [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RK_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RK  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RL_ByteArray2_DisplayName, "Unknown RL [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RL_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RL  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RM_ByteArray2_DisplayName, "Unknown RM [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RM_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RM  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RN_ByteArray2_DisplayName, "Unknown RN [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RN_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RN  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RP_ByteArray2_DisplayName, "Unknown RP [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RP_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RP  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RQ_ByteArray2_DisplayName, "Unknown RQ [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RQ_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RQ  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TG_ByteArray4_DisplayName, "Unknown TG [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TG_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TG  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TH_ByteArray4_DisplayName, "Unknown TH [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TH_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TH  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TJ_ByteArray4_DisplayName, "Unknown TJ [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TJ_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TJ  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TK_ByteArray4_DisplayName, "Unknown TK [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TK_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TK  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TL_ByteArray4_DisplayName, "Unknown TL [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TL_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TL  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TM_ByteArray4_DisplayName, "Unknown TM [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TM_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TM  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TN_ByteArray4_DisplayName, "Unknown TN [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TN_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TN  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TP_ByteArray4_DisplayName, "Unknown TP [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TP_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TP  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_TQ_ByteArray4_DisplayName, "Unknown TQ [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_TQ_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_TQ  \r\n\r\n###############");


            ////end only ITA Classic

            AttributeText.Add(aLang.Unknown_VS_ByteArray4_DisplayName, "Unknown VS [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_VS_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_VS  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_VT_ByteArray4_DisplayName, "Unknown VT [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_VT_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_VT  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_VI_ByteArray4_DisplayName, "Unknown VI [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_VI_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_VI  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_VO_ByteArray4_DisplayName, "Unknown VO [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_VO_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_VO  \r\n\r\n###############");


            //// ObjPoint

            AttributeText.Add(aLang.ObjPointX_Float_DisplayName, "Object Point.X [Dec] (Float)");
            AttributeText.Add(aLang.ObjPointX_Hex_DisplayName, "Object Point.X [Hex] (Float)");
            AttributeText.Add(aLang.ObjPointX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_POSITION.X, DestinationPoint.X, LadderPoint.X, TeleportationPoint.X, StartPoint.X  \r\n\r\n###############");

            AttributeText.Add(aLang.ObjPointY_Float_DisplayName, "Object Point.Y [Dec] (Float)");
            AttributeText.Add(aLang.ObjPointY_Hex_DisplayName, "Object Point.Y [Hex] (Float)");
            AttributeText.Add(aLang.ObjPointY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_POSITION.Y, DestinationPoint.Y, LadderPoint.Y, TeleportationPoint.Y, StartPoint.Y  \r\n\r\n###############");

            AttributeText.Add(aLang.ObjPointZ_Float_DisplayName, "Object Point.Z [Dec] (Float)");
            AttributeText.Add(aLang.ObjPointZ_Hex_DisplayName, "Object Point.Z [Hex] (Float)");
            AttributeText.Add(aLang.ObjPointZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_POSITION.Z, DestinationPoint.Z, LadderPoint.Z, TeleportationPoint.Z, StartPoint.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.ObjPointW_ByteArray4_DisplayName, "Object Point.W [Hex] (Byte[4])");
            AttributeText.Add(aLang.ObjPointW_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_POSITION.W  \r\n\r\n###############");

            AttributeText.Add(aLang.ObjPointW_onlyClassic_ByteArray4_DisplayName, "Object Point.W [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.ObjPointW_onlyClassic_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: LadderPoint.W, TeleportationPoint.W, StartPoint.W, HidingPoint.W  \r\n\r\n###############");


            // outros types
            //TYPE 0x04, 0x05, 0x0A and 0x11

            AttributeText.Add(aLang.NeededItemNumber_Ushort_DisplayName, "Needed Item Number [Hex] (Ushort)");
            AttributeText.Add(aLang.NeededItemNumber_List_DisplayName, "Needed Item Number (List)");
            AttributeText.Add(aLang.NeededItemNumber_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: NeededItemNumber  \r\n\r\n###############");


            AttributeText.Add(aLang.EnemyGroup_Ushort_DisplayName, "Enemy Group [Hex] (Ushort)");
            AttributeText.Add(aLang.EnemyGroup_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: EnemyGroup  \r\n\r\n###############");


            AttributeText.Add(aLang.RoomMessage_Ushort_DisplayName, "Room Message Number [Hex] (Ushort)");
            AttributeText.Add(aLang.RoomMessage_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: RoomMessage  \r\n\r\n###############");

            AttributeText.Add(aLang.MessageCutSceneID_Ushort_DisplayName, "Camera Number + Sound Effect Type [Hex] (Ushort)");
            AttributeText.Add(aLang.MessageCutSceneID_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: MessageCutSceneID  \r\n\r\nByte 0x60: Camera Number, \r\nByte 0x61: Sound Effect Type, 0x00: Room, 0x01: Player.");

            AttributeText.Add(aLang.MessageID_Ushort_DisplayName, "Sound Effect Number [Hex] (Ushort)");
            AttributeText.Add(aLang.MessageID_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: MessageID  \r\n\r\n###############");


            AttributeText.Add(aLang.ActivationType_Byte_DisplayName, "Damage Type [Hex] (Byte)");
            AttributeText.Add(aLang.ActivationType_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: ActivationType  \r\n\r\n0x00: No Hit, \r\n0x01: Fire, \r\n0x02: Electricity, \r\n0x03: Env Light, \r\n0x04: Env Fire, \r\n0x05: Grenade Blast, \r\n0x06: Push.");

            AttributeText.Add(aLang.DamageType_Byte_DisplayName, "Damage Flags [Hex] (Byte)");
            AttributeText.Add(aLang.DamageType_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: DamageType  \r\n\r\n0x01: Damage Die, \r\n0x02: Damage Angle Set.");

            AttributeText.Add(aLang.BlockingType_Byte_DisplayName, "Blocking Type [Hex] (Byte)");
            AttributeText.Add(aLang.BlockingType_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: BlockingType  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SJ_Byte_DisplayName, "Unknown SJ [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_SJ_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_SJ  \r\n\r\n###############");

            AttributeText.Add(aLang.DamageAmount_Ushort_DisplayName, "Damage Amount [Dec] (Ushort)");
            AttributeText.Add(aLang.DamageAmount_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: DamageAmount  \r\n\r\n###############");


            // Type 0x01 warp door

            AttributeText.Add(aLang.DestinationFacingAngle_Float_DisplayName, "Destination Facing Angle [Dec] (Float)");
            AttributeText.Add(aLang.DestinationFacingAngle_Hex_DisplayName, "Destination Facing Angle [Hex] (Float)");
            AttributeText.Add(aLang.DestinationFacingAngle_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: DestinationFacingAngle  \r\n\r\n###############");

            AttributeText.Add(aLang.DestinationRoom_UshortUnflip_DisplayName, "Destination Room [Hex] (Ushort Unflip)");
            AttributeText.Add(aLang.DestinationRoom_UshortUnflip_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: DestinationRoom  \r\n\r\n###############");

            AttributeText.Add(aLang.LockedDoorType_Byte_DisplayName, "Locked Door Type [Hex] (Byte)");
            AttributeText.Add(aLang.LockedDoorType_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: LockedDoorType  \r\n\r\nDoor status. \r\n00: Opened, free access. \r\n01: Locked.\r\n02: Unlock door.\r\nOther values: unknown.");

            AttributeText.Add(aLang.LockedDoorIndex_Byte_DisplayName, "Locked Door Index [Hex] (Byte)");
            AttributeText.Add(aLang.LockedDoorIndex_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: LockedDoorIndex  \r\n\r\n###############");

            //Type 0x13 Teleportation

            AttributeText.Add(aLang.TeleportationFacingAngle_Float_DisplayName, "Teleportation Facing Angle [Dec] (Float)");
            AttributeText.Add(aLang.TeleportationFacingAngle_Hex_DisplayName, "Teleportation Facing Angle [Hex] (Float)");
            AttributeText.Add(aLang.TeleportationFacingAngle_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: TeleportationFacingAngle  \r\n\r\n###############");


            //Type 0x10 LadderClimbUp


            AttributeText.Add(aLang.LadderFacingAngle_Float_DisplayName, "Ladder Facing Angle [Dec] (Float)");
            AttributeText.Add(aLang.LadderFacingAngle_Hex_DisplayName, "Ladder Facing Angle [Hex] (Float)");
            AttributeText.Add(aLang.LadderFacingAngle_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: LadderFacingAngle  \r\n\r\n###############");

            AttributeText.Add(aLang.LadderStepCount_Sbyte_DisplayName, "Ladder Step Count [Dec] (Sbyte)");
            AttributeText.Add(aLang.LadderStepCount_Sbyte_Description, "Offset[<<Offset1>>]  \r\nTAG: LadderStepCount  \r\n\r\nLadder steps number, considering that: \r\nFor positive values the player will climb. \r\nFor negative values the player will go down the stairs. \r\nDo not use the values -1, 0 and +1, as the player will stay in the ladder animation infinitely.");

            AttributeText.Add(aLang.LadderParameter0_Byte_DisplayName, "Ladder Parameter 0 [Hex] (Byte)");
            AttributeText.Add(aLang.LadderParameter0_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: LadderParameter[0]  \r\n\r\n###############");

            AttributeText.Add(aLang.LadderParameter1_Byte_DisplayName, "Ladder Parameter 1 [Hex] (Byte)");
            AttributeText.Add(aLang.LadderParameter1_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: LadderParameter[1]  \r\n\r\n###############");

            AttributeText.Add(aLang.LadderParameter2_Byte_DisplayName, "Ladder Parameter 2 [Hex] (Byte)");
            AttributeText.Add(aLang.LadderParameter2_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: LadderParameter[2]  \r\n\r\n###############");

            AttributeText.Add(aLang.LadderParameter3_Byte_DisplayName, "Ladder Parameter 3 [Hex] (Byte)");
            AttributeText.Add(aLang.LadderParameter3_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: LadderParameter[3]  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SG_Byte_DisplayName, "Unknown SG [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_SG_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_SG  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SH_ByteArray2_DisplayName, "Unknown SH [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_SH_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_SH  \r\n\r\n###############");

            //// type 0x03 itens

            AttributeText.Add(aLang.Unknown_RI_X_Float_DisplayName, "Aura Position X (RI.X) [Dec] (Float)");
            AttributeText.Add(aLang.Unknown_RI_X_Hex_DisplayName, "Aura Position X (RI.X) [Hex] (Float)");
            AttributeText.Add(aLang.Unknown_RI_X_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_RI.X  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RI_Y_Float_DisplayName, "Aura Position Y (RI.Y) [Dec] (Float)");
            AttributeText.Add(aLang.Unknown_RI_Y_Hex_DisplayName, "Aura Position Y (RI.Y) [Hex] (Float)");
            AttributeText.Add(aLang.Unknown_RI_Y_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_RI.Y  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RI_Z_Float_DisplayName, "Aura Position Z (RI.Z) [Dec] (Float)");
            AttributeText.Add(aLang.Unknown_RI_Z_Hex_DisplayName, "Aura Position Z (RI.Z) [Hex] (Float)");
            AttributeText.Add(aLang.Unknown_RI_Z_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_RI.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RI_W_ByteArray4_DisplayName, "Unknown RI.W [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_RI_W_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_RI.W  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RO_ByteArray4_DisplayName, "Unknown RO [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.Unknown_RO_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_RO  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemNumber_Ushort_DisplayName, "Item Number [Hex] (Ushort)");
            AttributeText.Add(aLang.ItemNumber_List_DisplayName, "Item Number (List)");
            AttributeText.Add(aLang.ItemNumber_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: ItemNumber  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_RU_ByteArray2_DisplayName, "Item Flag (RU) [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_RU_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_RU  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemAmount_Ushort_DisplayName, "Item Amount [Dec] (Ushort)");
            AttributeText.Add(aLang.ItemAmount_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: ItemAmount  \r\n\r\n###############");

            AttributeText.Add(aLang.SecundIndex_Ushort_DisplayName, "Secund Index [Hex] (Ushort)");
            AttributeText.Add(aLang.SecundIndex_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: SecundIndex  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemAuraType_Ushort_DisplayName, "Item Aura Type [Hex] (Ushort)");
            AttributeText.Add(aLang.ItemAuraType_List_DisplayName, "Item Aura Type (List)");
            AttributeText.Add(aLang.ItemAuraType_Ushort_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: ItemAuraType  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_QM_Byte_DisplayName, "Unknown QM [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_QM_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_QM  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_QL_Byte_DisplayName, "Position Set Flag (QL) [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_QL_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_QL  \r\n\r\n0x01: Enable Position Set.");

            AttributeText.Add(aLang.Unknown_QR_Byte_DisplayName, "Item Object Flag (QR) [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_QR_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_QR  \r\n\r\n0x01: Ignore Position (Auto Ets / Enemy), \r\n0x02: Use Trigger Zone, \r\n0x04: See Check, \r\n0x08: Runtime Only (Disappear Timer Set), \r\n0x10: Drop (Shoot Down And Fall), \r\n0x20: Drop (Falling), \r\n0x40: Hide Set. \r\nThe values can be added together.");

            AttributeText.Add(aLang.Unknown_QH_Byte_DisplayName, "Unknown QH [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_QH_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_QH  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_QG_ByteArray2_DisplayName, "Unknown QG [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_QG_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_QG  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemTriggerRadius_Float_DisplayName, "Item Trigger Radius [Dec] (Float)");
            AttributeText.Add(aLang.ItemTriggerRadius_Hex_DisplayName, "Item Trigger Radius [Hex] (Float)");
            AttributeText.Add(aLang.ItemTriggerRadius_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ItemTriggerRadius  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemAngleX_Float_DisplayName, "Item Angle.X [Dec] (Float)");
            AttributeText.Add(aLang.ItemAngleX_Hex_DisplayName, "Item Angle.X [Hex] (Float)");
            AttributeText.Add(aLang.ItemAngleX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_ANGLE.X  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemAngleY_Float_DisplayName, "Item Angle.Y [Dec] (Float)");
            AttributeText.Add(aLang.ItemAngleY_Hex_DisplayName, "Item Angle.Y [Hex] (Float)");
            AttributeText.Add(aLang.ItemAngleY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_ANGLE.Y  \r\n\r\n###############");

            AttributeText.Add(aLang.ItemAngleZ_Float_DisplayName, "Item Angle.Z [Dec] (Float)");
            AttributeText.Add(aLang.ItemAngleZ_Hex_DisplayName, "Item Angle.Z [Hex] (Float)");
            AttributeText.Add(aLang.ItemAngleZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_ANGLE.Z  \r\n\r\nIn the data found by JADERLINK this is the open angle of the item, in degrees.");

            AttributeText.Add(aLang.ItemAngleW_ByteArray4_DisplayName, "Drop Sound + Hit Sound + Unknown IW (W) [Hex] (Byte[4])");
            AttributeText.Add(aLang.ItemAngleW_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ITEM_ANGLE.W  \r\n\r\nByte 1: Sound Effect Drop, \r\nByte 2: Sound Effect Hit, \r\nBytes 3 and 4: unknown.");


            // type 0x14 AshleyHiding

            AttributeText.Add(aLang.AshleyHidingPointX_Float_DisplayName, "Hiding Point.X [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingPointX_Hex_DisplayName, "Hiding Point.X [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingPointX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingPoint.X  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingPointY_Float_DisplayName, "Hiding Point.Y [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingPointY_Hex_DisplayName, "Hiding Point.Y [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingPointY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingPoint.Y  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingPointZ_Float_DisplayName, "Hiding Point.Z [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingPointZ_Hex_DisplayName, "Hiding Point.Z [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingPointZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingPoint.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner0_X_Float_DisplayName, "HidingZone Corner0.X [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner0_X_Hex_DisplayName, "HidingZone Corner0.X [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner0_X_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner0.X  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner0_Z_Float_DisplayName, "HidingZone Corner0.Z [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner0_Z_Hex_DisplayName, "HidingZone Corner0.Z [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner0_Z_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner0.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner1_X_Float_DisplayName, "HidingZone Corner1.X [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner1_X_Hex_DisplayName, "HidingZone Corner1.X [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner1_X_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner1.X  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner1_Z_Float_DisplayName, "HidingZone Corner1.Z [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner1_Z_Hex_DisplayName, "HidingZone Corner1.Z [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner1_Z_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner1.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner2_X_Float_DisplayName, "HidingZone Corner2.X [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner2_X_Hex_DisplayName, "HidingZone Corner2.X [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner2_X_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner2.X  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner2_Z_Float_DisplayName, "HidingZone Corner2.Z [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner2_Z_Hex_DisplayName, "HidingZone Corner2.Z [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner2_Z_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner2.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner3_X_Float_DisplayName, "HidingZone Corner3.X [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner3_X_Hex_DisplayName, "HidingZone Corner3.X [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner3_X_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner3.X  \r\n\r\n###############");

            AttributeText.Add(aLang.AshleyHidingZoneCorner3_Z_Float_DisplayName, "HidingZone Corner3.Z [Dec] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner3_Z_Hex_DisplayName, "HidingZone Corner3.Z [Hex] (Float)");
            AttributeText.Add(aLang.AshleyHidingZoneCorner3_Z_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: HidingZoneCorner3.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SM_ByteArray4_DisplayName, "Unknown SM [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_SM_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_SM  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SN_ByteArray4_DisplayName, "Padding (SN) [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_SN_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_SN  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SP_Byte_DisplayName, "Unknown SP [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_SP_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_SP  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SQ_Byte_DisplayName, "Unknown SQ [Hex] (Byte)");
            AttributeText.Add(aLang.Unknown_SQ_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: U_SQ  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SR_ByteArray2_DisplayName, "Unknown SR [Hex] (Byte[2])");
            AttributeText.Add(aLang.Unknown_SR_ByteArray2_Description, "Offset[<<Offset1>>][<<Offset2>>]  \r\nTAG: U_SR  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SS_ByteArray4_DisplayName, "Unknown SS [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_SS_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_SS  \r\n\r\n###############");


            // type 0x15 Ada Grapple Gun

            AttributeText.Add(aLang.GrappleGunEndPointX_Float_DisplayName, "End Point.X [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunEndPointX_Hex_DisplayName, "End Point.X [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunEndPointX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: EndPoint.X  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunEndPointY_Float_DisplayName, "End Point.Y [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunEndPointY_Hex_DisplayName, "End Point.Y [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunEndPointY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: EndPoint.Y  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunEndPointZ_Float_DisplayName, "End Point.Z [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunEndPointZ_Hex_DisplayName, "End Point.Z [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunEndPointZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: EndPoint.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunEndPointW_ByteArray4_DisplayName, "End Point.W [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.GrappleGunEndPointW_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: EndPoint.W  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunThirdPointX_Float_DisplayName, "Third Point.X [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunThirdPointX_Hex_DisplayName, "Third Point.X [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunThirdPointX_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ThirdPoint.X  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunThirdPointY_Float_DisplayName, "Third Point.Y [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunThirdPointY_Hex_DisplayName, "Third Point.Y [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunThirdPointY_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ThirdPoint.Y  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunThirdPointZ_Float_DisplayName, "Third Point.Z [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunThirdPointZ_Hex_DisplayName, "Third Point.Z [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunThirdPointZ_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ThirdPoint.Z  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunThirdPointW_ByteArray4_DisplayName, "Third Point.W [Hex] (Byte[4]) {Only Classic}");
            AttributeText.Add(aLang.GrappleGunThirdPointW_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: ThirdPoint.W  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunFacingAngle_Float_DisplayName, "GrappleGun Facing Angle [Dec] (Float)");
            AttributeText.Add(aLang.GrappleGunFacingAngle_Hex_DisplayName, "GrappleGun Facing Angle [Hex] (Float)");
            AttributeText.Add(aLang.GrappleGunFacingAngle_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: GrappleGunFacingAngle  \r\n\r\n###############");


            AttributeText.Add(aLang.GrappleGunParameter0_Byte_DisplayName, "GrappleGun Parameter 0 [Hex] (Byte)");
            AttributeText.Add(aLang.GrappleGunParameter0_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: GrappleGunParameter[0]  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunParameter1_Byte_DisplayName, "GrappleGun Parameter 1 [Hex] (Byte)");
            AttributeText.Add(aLang.GrappleGunParameter1_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: GrappleGunParameter[1]  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunParameter2_Byte_DisplayName, "GrappleGun Parameter 2 [Hex] (Byte)");
            AttributeText.Add(aLang.GrappleGunParameter2_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: GrappleGunParameter[2]  \r\n\r\n###############");

            AttributeText.Add(aLang.GrappleGunParameter3_Byte_DisplayName, "GrappleGun Parameter 3 [Hex] (Byte)");
            AttributeText.Add(aLang.GrappleGunParameter3_Byte_Description, "Offset[<<Offset1>>]  \r\nTAG: GrappleGunParameter[3]  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SK_ByteArray4_DisplayName, "Unknown SK [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_SK_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_SK  \r\n\r\n###############");

            AttributeText.Add(aLang.Unknown_SL_ByteArray4_DisplayName, "Unknown SL [Hex] (Byte[4])");
            AttributeText.Add(aLang.Unknown_SL_ByteArray4_Description, "Offset[<<Offset1>>][<<Offset2>>][<<Offset3>>][<<Offset4>>]  \r\nTAG: U_SL  \r\n\r\n###############");



            /*

    


            */





            AttributeText.Add(aLang.MultiSelectCategory, "MultiSelect");
            AttributeText.Add(aLang.MultiSelectInfoDisplayName, "Edit all");
            AttributeText.Add(aLang.MultiSelectInfoValueText, "{0} objects - press ...");
            AttributeText.Add(aLang.MultiSelectInfoDescription, "Press the 3 dots to change a property on all the selected objects at once. Ctrl+Z undoes it.");

            // CAM (cameras + trigger zones)
            AttributeText.Add(aLang.CAM_CamId_Description, "Number that events use to ask for this camera. \r\nOffset[+0x01] (Byte) \r\nThe game code takes the camera number of an event (AEV message, ladder...) minus 1 and plays the first camera with that ID, so two cameras must not have the same one.");
            AttributeText.Add(aLang.CAM_CamId_DisplayName, "Camera ID [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.CAM_Distance_Description, "Point above the player that Types 1 to 4 look at or follow. The game reads it only with the flag Own Look Offset. \r\nOffset[+0x08] (Float), usually 1000");
            AttributeText.Add(aLang.CAM_Distance_DisplayName, "Look Offset Y - Height (Float)");
            AttributeText.Add(aLang.CAM_FlagAhead_DisplayName, "Flag: Ahead (priority)");
            AttributeText.Add(aLang.CAM_FlagBattle_DisplayName, "Flag: Battle (in a fight)");
            AttributeText.Add(aLang.CAM_FlagBit_Description, "Part of the Trigger Type. \r\nNormal = works while no enemy fights the player. \r\nBattle = works while enemies fight. \r\nEvent Only = walking in does nothing, only events play it. Only Once and Keep Lights go with it. \r\nDoor = off for the rest of the visit after the player leaves it; the game adds Ahead by itself. \r\nOnce = works one time. \r\nAhead = checked before all other zones. \r\nDirect = the player must look towards the Direction below (up to 135 degrees to each side). \r\nKeep Lights = does not change the light group.");
            AttributeText.Add(aLang.CAM_FlagDirect_DisplayName, "Flag: Direct (needs direction)");
            AttributeText.Add(aLang.CAM_FlagDislgt_DisplayName, "Flag: Keep Lights (Dislgt)");
            AttributeText.Add(aLang.CAM_FlagOffset_DisplayName, "Flag: Own Look Offset");
            AttributeText.Add(aLang.CAM_FlagAimToo_DisplayName, "Flag: Also While Aiming (Type 8)");
            AttributeText.Add(aLang.CAM_FlagAimOnly_DisplayName, "Flag: Only While Aiming (Type 8)");
            AttributeText.Add(aLang.CAM_SlopeFollow_DisplayName, "Slope Follow (Float)");
            AttributeText.Add(aLang.CAM_SlopeFollow_Description, "Type 8: how much the camera leans with a sloped floor. 0 = stays level, 1 = leans fully, usual 0.3. \r\nOffset[+0x14] (Float)");
            AttributeText.Add(aLang.CAM_Check_DisplayName, "Check");
            AttributeText.Add(aLang.CAM_Check_Description, "What the game would not accept in this camera or its zone. The rules come from the game code 1.0.6.");
            AttributeText.Add(aLang.CAM_CheckOk, "OK");
            AttributeText.Add(aLang.ZN_Characters_DisplayName, "Characters [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.ZN_Characters_Description, "Who can walk into this zone, a sum of: \r\n0x01 = Leon alone (also Ada in rooms r5xx) \r\n0x02 = Leon while Ashley follows him \r\n0x04 = Ashley \r\n0x08 = Ada \r\n0x10 = Wesker \r\n0x20 = HUNK \r\n0x40 = Krauser \r\nWith 0x01 the camera and the lights of the zone stop as soon as Ashley follows; 0x07 works in both cases. \r\nOffset[+0x08] of Table2 (Byte)");
            AttributeText.Add(aLang.ZN_Direction_DisplayName, "Direction (Float)");
            AttributeText.Add(aLang.ZN_Direction_Description, "Only for the flag Direct: where the player must look, in radians. \r\nOffset[+0x04] of Table2 (Float)");
            AttributeText.Add(aLang.ZN_CornerOrder_DisplayName, "Corner Order Fits");
            AttributeText.Add(aLang.ZN_CornerOrder_Description, "A zone with 3 or 4 corners only works in the game when its corners go round in one direction. False = the player can stand inside and nothing happens. \r\nChoose True to turn the order around.");
            AttributeText.Add(aLang.ZN_Who_1, "Leon Alone");
            AttributeText.Add(aLang.ZN_Who_3, "Leon, Alone Or With Ashley");
            AttributeText.Add(aLang.ZN_Who_7, "Leon And Ashley, Always");
            AttributeText.Add(aLang.ZN_Who_4, "Ashley");
            AttributeText.Add(aLang.ZN_Who_8, "Ada");
            AttributeText.Add(aLang.ZN_Who_10, "Wesker");
            AttributeText.Add(aLang.ZN_Who_20, "HUNK");
            AttributeText.Add(aLang.ZN_Who_40, "Krauser");
            AttributeText.Add(aLang.ZN_Who_7F, "Everyone");
            AttributeText.Add(aLang.ZN_Who_0, "Nobody");
            AttributeText.Add(aLang.LITP_E_A_OutDelay_Name, "Fade Out: Delay");
            AttributeText.Add(aLang.LITP_E_A_OutDelay_Desc, "Fade Out: frames that the light stays before it dies (30 = 1 second). Then every frame leaves 30% of the Intensity, until the light is gone. \r\nOffset[+0x6C] (Byte)");
            AttributeText.Add(aLang.SMD_CatRaw, "Raw");
            AttributeText.Add(aLang.SMD_CatPosition, "Position");
            AttributeText.Add(aLang.SMD_CatAngle, "Angle");
            AttributeText.Add(aLang.SMD_CatScale, "Scale");
            AttributeText.Add(aLang.SMD_CatModel, "Model");
            AttributeText.Add(aLang.SMD_CatUnused, "Not Used By The Game");
            AttributeText.Add(aLang.SMD_Line_DisplayName, "Line (0x48 bytes)");
            AttributeText.Add(aLang.SMD_Line_Description, "All bytes of this line of the SMD.");
            AttributeText.Add(aLang.SMD_PositionX_DisplayName, "Position X (Float)");
            AttributeText.Add(aLang.SMD_PositionY_DisplayName, "Position Y (Float)");
            AttributeText.Add(aLang.SMD_PositionZ_DisplayName, "Position Z (Float)");
            AttributeText.Add(aLang.SMD_AngleX_DisplayName, "Angle X (Float)");
            AttributeText.Add(aLang.SMD_AngleY_DisplayName, "Angle Y (Float)");
            AttributeText.Add(aLang.SMD_AngleZ_DisplayName, "Angle Z (Float)");
            AttributeText.Add(aLang.SMD_ScaleX_DisplayName, "Scale X (Float)");
            AttributeText.Add(aLang.SMD_ScaleY_DisplayName, "Scale Y (Float)");
            AttributeText.Add(aLang.SMD_ScaleZ_DisplayName, "Scale Z (Float)");
            AttributeText.Add(aLang.SMD_Position_Description, "Place of the pivot of the model in the room, 1000 = 1 meter. \r\nOffset[+0x00..+0x0B] (3 floats) \r\nThe pivot itself is changed with Map > Set Pivot.");
            AttributeText.Add(aLang.SMD_Angle_Description, "Rotation around the pivot in radians (1.5708 = 90 degrees), first X, then Y, then Z. \r\nOffset[+0x0C..+0x17] (3 floats)");
            AttributeText.Add(aLang.SMD_Scale_Description, "Size of the object, 1 = as the model is. \r\nOffset[+0x18..+0x23] (3 floats)");
            AttributeText.Add(aLang.SMD_BinId_DisplayName, "BIN ID (Byte)");
            AttributeText.Add(aLang.SMD_BinId_Description, "Number of the model of this object. Several objects can use the same one, then a change of the model shows on all of them. \r\nOffset[+0x24] (Byte)");
            AttributeText.Add(aLang.SMD_TplId_DisplayName, "TPL ID (Byte)");
            AttributeText.Add(aLang.SMD_TplId_Description, "Number of the texture list. Nearly every room has only list 0. \r\nOffset[+0x25] (Byte)");
            AttributeText.Add(aLang.SMD_MotionId_DisplayName, "Motion ID (Byte)");
            AttributeText.Add(aLang.SMD_MotionId_Description, "Number of the animation of this object, 0xFF = none. \r\nOffset[+0x26] (Byte)");
            AttributeText.Add(aLang.SMD_SmxId_DisplayName, "SMX ID (Byte)");
            AttributeText.Add(aLang.SMD_SmxId_Description, "Entry of the SMX file with the light and transparency settings, and the number by which the game, LIT and ANM find this object. \r\n0 to 249 = entry of the SMX \r\n0xFE = no entry, the usual settings \r\n0xFF = the game does not make this object \r\nOffset[+0x27] (Byte)");
            AttributeText.Add(aLang.SMD_Type_DisplayName, "Type (Byte)");
            AttributeText.Add(aLang.SMD_Type_Description, "A sum of: \r\n0x01 = the program of the game moves it (door, chest...). The room crashes without such an object, do not delete it. \r\n0x04 = the next object belongs to this one \r\n0x08 = usual object \r\n0x10 = the model comes from the shared SMD and not from this file \r\n0x40 = the animation comes from the shared file \r\nOffset[+0x44] (Byte)");
            AttributeText.Add(aLang.SMD_Type_08, "Usual Object");
            AttributeText.Add(aLang.SMD_Type_09, "Moved By The Game");
            AttributeText.Add(aLang.SMD_Type_0C, "Usual, Next One Belongs To It");
            AttributeText.Add(aLang.SMD_Type_0D, "Moved By The Game, Next One Belongs To It");
            AttributeText.Add(aLang.SMD_Type_10, "Shared Model");
            AttributeText.Add(aLang.SMD_Info_DisplayName, "Model Info");
            AttributeText.Add(aLang.SMD_Info_Description, "Triangles, materials and how many objects use this model. Right click > Edit Model changes UV, textures and colors.");
            AttributeText.Add(aLang.SMD_Info_Text, "{0} triangles, {1} materials, used by {2}");
            AttributeText.Add(aLang.SMD_Info_None, "not in this file");
            AttributeText.Add(aLang.SMD_Unused1_DisplayName, "Byte 0x45");
            AttributeText.Add(aLang.SMD_Unused2_DisplayName, "Byte 0x46");
            AttributeText.Add(aLang.SMD_Unused3_DisplayName, "Byte 0x47");
            AttributeText.Add(aLang.SMD_Unused_Description, "The rest of the Type value; the code of the game does not look at it.");
            AttributeText.Add(aLang.ZN_Trigger_Walk, "Walk Into Zone");
            AttributeText.Add(aLang.ZN_Trigger_WalkAhead, "Walk Into Zone, Priority");
            AttributeText.Add(aLang.ZN_Trigger_Event, "Only Events (AEV, AVL, events.cfg)");
            AttributeText.Add(aLang.ZN_Trigger_Never, "Never");
            AttributeText.Add(aLang.ZN_Trigger_Calm, "Walk Into Zone, No Fight");
            AttributeText.Add(aLang.CAM_FlagDoor_DisplayName, "Flag: Door");
            AttributeText.Add(aLang.CAM_FlagEvent_DisplayName, "Flag: Event Only");
            AttributeText.Add(aLang.CAM_FlagNormal_DisplayName, "Flag: Normal (no fight)");
            AttributeText.Add(aLang.CAM_FlagOnce_DisplayName, "Flag: Once");
            AttributeText.Add(aLang.CAM_Flags_Description, "Offset[+0x03] (Byte) \r\n0x01 = uses the Look Offset below \r\n0x10 = Type 8: also changes the camera while aiming \r\n0x20 = Type 8: changes only the camera while aiming \r\nHow the camera starts is in the Trigger Type of its zone, not here.");
            AttributeText.Add(aLang.CAM_Flags_DisplayName, "Camera Flags [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.CAM_Fov_Description, "Field of view of the selected keyframe in degrees, usually 50. Smaller = closer (zoom). \r\nIt is the vertical angle of a 4:3 picture, Camera View shows what the game shows. \r\nBuffer4: 4 bytes for each keyframe (float) ");
            AttributeText.Add(aLang.CAM_Fov_DisplayName, "FOV (Float)");
            AttributeText.Add(aLang.CAM_KeyframeCount_Description, "Number of position/target/zoom/fov keyframes \r\nChanging it resizes all parallel buffers (new zoom = 0, new fov = 50) \r\nType 8 cameras normally use exactly 24 keyframes \r\nStored at offset[+0x20] on save ");
            AttributeText.Add(aLang.CAM_KeyframeCount_DisplayName, "Keyframe Count");
            AttributeText.Add(aLang.CAM_PosX_DisplayName, "Position X (Float)");
            AttributeText.Add(aLang.CAM_PosY_DisplayName, "Position Y - Height (Float)");
            AttributeText.Add(aLang.CAM_PosZ_DisplayName, "Position Z (Float)");
            AttributeText.Add(aLang.CAM_Pos_Description, "Camera position of the selected keyframe in game units \r\nBuffer1: count x 12 bytes (3 floats) ");
            AttributeText.Add(aLang.CAM_Raw12_Description, "Offset[+0x14..+0x1F] \r\nType 4: target offset X, Y, Z (3 floats). \r\nType 8: the first float is Slope Follow. \r\nOther types: not used by the original game.");
            AttributeText.Add(aLang.CAM_Raw12_DisplayName, "Values +0x14 [Hex] (12 bytes)");
            AttributeText.Add(aLang.CAM_SelectedKeyframe_Description, "Index of the keyframe being edited below (0-based) \r\nThe X/Y/Z fields read and write this keyframe ");
            AttributeText.Add(aLang.CAM_SelectedKeyframe_DisplayName, "Selected Keyframe");
            AttributeText.Add(aLang.CAM_TargetX_DisplayName, "Target X (Float)");
            AttributeText.Add(aLang.CAM_TargetY_DisplayName, "Target Y - Height (Float)");
            AttributeText.Add(aLang.CAM_TargetZ_DisplayName, "Target Z (Float)");
            AttributeText.Add(aLang.CAM_Target_Description, "Look-at target of the selected keyframe in game units \r\nBuffer2: count x 12 bytes (3 floats) ");
            AttributeText.Add(aLang.CAM_TimeFrame_Description, "Frame at which the camera reaches this keyframe, 30 frames = 1 second. Only Type 6. \r\nThe first one is 0 and every next one is higher. Example: 0, 30, 90 = 1 second to the second keyframe, then 2 seconds to the third. \r\nBuffer0: 2 bytes for each keyframe (ushort) ");
            AttributeText.Add(aLang.CAM_TimeFrame_DisplayName, "Speed");
            AttributeText.Add(aLang.CAM_Type_Description, "Camera behavior mode, valid values 0-8 \r\nOffset[+0x02] (Byte) \r\n0 = Locked Position & Rotation \r\n1 = Align Behind Player (FOV pull) \r\n2 = Overhead Locked \r\n3 = Overhead Locked (tracks player) \r\n4 = Position & Rotation + Pan \r\n5 = Locked Rotation + Player Position \r\n6 = Locked + Animated (Inspection) - AEV Type 09 \r\n7 = Locked on TriggerZone Entry \r\n8 = Over The Shoulder ");
            AttributeText.Add(aLang.CAM_Type_DisplayName, "Camera Type [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.CAM_Unk021_Description, "Unknown byte \r\nOffset[+0x00] (Byte), usually 0x01 ");
            AttributeText.Add(aLang.CAM_Unk021_DisplayName, "Unknown +0x00 [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.CAM_Unk025_Description, "Sideways part of the Look Offset, see Look Offset Y. \r\nOffset[+0x04] (Float)");
            AttributeText.Add(aLang.CAM_Unk025_DisplayName, "Look Offset X (Float)");
            AttributeText.Add(aLang.CAM_Unk027_Description, "Depth part of the Look Offset, see Look Offset Y. \r\nOffset[+0x0C] (Float)");
            AttributeText.Add(aLang.CAM_Unk027_DisplayName, "Look Offset Z (Float)");
            AttributeText.Add(aLang.CAM_Zoom_Description, "Tilts the camera to the side, in radians (0.1745 = 10 degrees). Other tools call it Zoom, but the game code uses it as the roll; for a zoom change the FOV. \r\nBuffer3: 4 bytes for each keyframe (float) ");
            AttributeText.Add(aLang.CAM_Zoom_DisplayName, "Roll - Tilt (Float)");
            AttributeText.Add(aLang.NewAge_CAMKeys_Category, "CAM Keyframes");
            AttributeText.Add(aLang.NewAge_CAMPoints_Category, "CAM Zone Points");
            AttributeText.Add(aLang.NewAge_CAMZoneLink_Category, "CAM Link");
            AttributeText.Add(aLang.NewAge_CAMZone_Category, "CAM Trigger Zone");
            AttributeText.Add(aLang.NewAge_CAM_Category, "CAM");
            AttributeText.Add(aLang.ZN_Bottom_Description, "Lower limit of the zone volume \r\nOffset[+0x24] of Table2 (Float) ");
            AttributeText.Add(aLang.ZN_Bottom_DisplayName, "Bottom (Float)");
            AttributeText.Add(aLang.ZN_CamTypeTz_Description, "Tells apart zones that have the same area number; the scripts of the game use both to turn a zone on or off. \r\nOffset[+0x02] of Table2 (Byte) ");
            AttributeText.Add(aLang.ZN_CamTypeTz_DisplayName, "Area Suffix [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.ZN_EntryNumber_Description, "Area number, and also the light group of the LIT file that turns on inside this zone (with its fog and colors). \r\n0 = the first group, the one the game uses outside of every zone and for a number that the LIT does not have. \r\nThe flag Keep Lights stops the change. \r\nOffset[+0x01] of Table2 (Byte) ");
            AttributeText.Add(aLang.ZN_EntryNumber_DisplayName, "LIT Group (Byte)");
            AttributeText.Add(aLang.ZN_Height_Description, "Upper limit of the zone volume relative to Bottom \r\nOffset[+0x20] of Table2 (Float) \r\nTop plane Y = Points Y + Height ");
            AttributeText.Add(aLang.ZN_Height_DisplayName, "Height (Float)");
            AttributeText.Add(aLang.ZN_LinkLine_Description, "Raw Table1 link record: trigger type byte, unknown byte, three ushorts, then the two runtime addresses (managed automatically on save) ");
            AttributeText.Add(aLang.ZN_LinkLine_DisplayName, "Link Line [Hex] (16 bytes)");
            AttributeText.Add(aLang.ZN_LinkUnk012_Description, "Unknown byte of the Table1 link \r\nOffset[+0x01] (Byte) ");
            AttributeText.Add(aLang.ZN_LinkUnk012_DisplayName, "Link Unknown +0x01 [Hex/Dec]");
            AttributeText.Add(aLang.ZN_LinkedCamera_Description, "Which camera from the CAM list fires when this zone triggers \r\nDropdown lists every loaded camera with its type and keyframe count ");
            AttributeText.Add(aLang.ZN_LinkedCamera_DisplayName, "Linked Camera");
            AttributeText.Add(aLang.ZN_PointCount_Description, "Number of polygon points of the zone footprint \r\nMinimum 3 points; changing it pads or removes points \r\nStored as coord_count at offset[+0x28] on save ");
            AttributeText.Add(aLang.ZN_PointCount_DisplayName, "Point Count");
            AttributeText.Add(aLang.ZN_PointX_DisplayName, "Point X (Float)");
            AttributeText.Add(aLang.ZN_PointY_DisplayName, "Point Y - Base Height (Float)");
            AttributeText.Add(aLang.ZN_PointZ_DisplayName, "Point Z (Float)");
            AttributeText.Add(aLang.ZN_Point_Description, "Polygon point coordinate of the selected point in game units \r\nEach point is 12 bytes (3 floats) in the data buffer ");
            AttributeText.Add(aLang.ZN_SelectedPoint_Description, "Index of the polygon point being edited below (0-based) ");
            AttributeText.Add(aLang.ZN_SelectedPoint_DisplayName, "Selected Point");
            AttributeText.Add(aLang.ZN_Subtype_Description, "The byte that the game really reads, the same value as Trigger Type. \r\nOffset[+0x03] of Table2 (Byte) ");
            AttributeText.Add(aLang.ZN_Subtype_DisplayName, "Trigger Type In Table2 [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.ZN_TriggerType_Description, "How this camera starts. It is a sum of the flags below. \r\n0x03 = walk into the zone (Normal + Battle) \r\n0x23 = the same, but it wins over the other zones (Ahead) \r\n0x04 = only events: AEV, events.cfg, AVL \r\nThe byte is in Table1 +0x00 and Table2 +0x03. The game reads the second one; the editor writes both.");
            AttributeText.Add(aLang.ZN_TriggerType_DisplayName, "Trigger Type [Hex/Dec] (Byte)");
            AttributeText.Add(aLang.ZN_Unk015_Description, "Unknown ushort of the Table1 link \r\nOffset[+0x02][+0x03] ");
            AttributeText.Add(aLang.ZN_Unk015_DisplayName, "Link Unknown +0x02 [Hex/Dec] (Ushort)");
            AttributeText.Add(aLang.ZN_Unk016_Description, "Unknown ushort of the Table1 link \r\nOffset[+0x04][+0x05] ");
            AttributeText.Add(aLang.ZN_Unk016_DisplayName, "Link Unknown +0x04 [Hex/Dec] (Ushort)");
            AttributeText.Add(aLang.ZN_Unk017_Description, "Unknown ushort of the Table1 link \r\nOffset[+0x06][+0x07] ");
            AttributeText.Add(aLang.ZN_Unk017_DisplayName, "Link Unknown +0x06 [Hex/Dec] (Ushort)");
            AttributeText.Add(aLang.ZN_Unk051_Description, "0x01 = the zone works, 0x00 = off until a script turns it on. \r\nOffset[+0x00] of Table2 (Byte) ");
            AttributeText.Add(aLang.ZN_Unk051_DisplayName, "Active [Hex/Dec] (Byte)");



            //AttributeText.Add(aLang.Null, "");


            /*
          
            
     



            */

            //AttributeText.Add(aLang.Null, "");
        }

        /// <summary>
        /// todos os outros texto usados pelo programa
        /// </summary>
        public static void StartTexts() 
        {
            // MessageBox texts
            Text.Add(eLang.MessageBoxErrorTitle, "Error:");
            Text.Add(eLang.MessageBoxWarningTitle, "Warning:");
            Text.Add(eLang.MessageBoxFile16MB, "Files bigger than 16Mb cannot be opened!");
            Text.Add(eLang.MessageBoxFile0MB, "Files without content cannot be opened!");
            Text.Add(eLang.MessageBoxFile16Bytes, "Files smaller than 16 bytes cannot be opened!");
            Text.Add(eLang.MessageBoxFileNotOpen, "Could not open file!");
            Text.Add(eLang.MessageBoxSmdNotFoundTitle, "SMD file not found");
            Text.Add(eLang.MessageBoxSmdNotFoundBody, "Could not find the SMD file for this room.\n\nExpected file name:\n{0}\n\nSearched in:\n{1}");

            Text.Add(eLang.MessageBoxFormClosingTitle, "Save before exit?");
            Text.Add(eLang.MessageBoxFormClosingDialog, "Would you like to save all files before exiting?");

            // nodes names
            Text.Add(eLang.NodeESL, "Enemies (ESL)");
            Text.Add(eLang.NodeETS, "EtcModels (ETS)");
            Text.Add(eLang.NodeITA, "Items (ITA)");
            Text.Add(eLang.NodeAEV, "Events (AEV)");
            Text.Add(eLang.NodeDSE, "Door Sound (DSE)");
            Text.Add(eLang.NodeFSE, "Floor Sound (FSE)");
            Text.Add(eLang.NodeEFF_Table0, "EFF - Table 0 (TPL Textures)");
            Text.Add(eLang.NodeEFF_Table1, "EFF - Table 1 (Ref Effect 0)");
            Text.Add(eLang.NodeEFF_Table2, "EFF - Table 2 (EAR Links)");
            Text.Add(eLang.NodeEFF_Table3, "EFF - Table 3 (Effect Path)");
            Text.Add(eLang.NodeEFF_Table4, "EFF - Table 4 (BIN Model)");
            Text.Add(eLang.NodeEFF_Table6, "EFF - Table 6 (Texture Metadata)");
            Text.Add(eLang.NodeEFF_Table7, "EFF - Table 7 (Effect Type 0 Groups)");
            Text.Add(eLang.NodeEFF_Table8, "EFF - Table 8 (Effect Type 1 Groups)");
            Text.Add(eLang.NodeEFF_EffectEntry, "EFF - Effect Entries");
            Text.Add(eLang.NodeEFF_Table9, "EFF - Table 9 (Paths)");
            Text.Add(eLang.NodeSAR, "Ctrl Light Group (SAR)");
            Text.Add(eLang.NodeEAR, "Ctrl Effect Group (EAR)");
            Text.Add(eLang.NodeEMI, "Interaction Point (EMI)");
            Text.Add(eLang.NodeAVL, "AEV Lock Key (AVL)");
            Text.Add(eLang.NodeSMX, "Room Material (SMX)");
            Text.Add(eLang.SmxLightSwitchTitle, "LightSwitch");
            Text.Add(eLang.SmxLightSwitchInfoNoLit, "Open a LIT file to see the lights (order number = bit).");
            Text.Add(eLang.SmxLightSwitchInfoLit, "LIT lights that reach the objects of this record (order number = bit). Group {0}.");
            Text.Add(eLang.SmxLightSwitchNoLitLoaded, "(no LIT loaded)");
            Text.Add(eLang.SmxLightSwitchNoLight, "(no light)");
            Text.Add(eLang.SmxLightSwitchLightOff, "(off)");
            Text.Add(eLang.SmxLightSwitchLight, "Type {0}  mask 0x{1}  col {2},{3},{4}");
            Text.Add(eLang.SmxLightSwitchAllOn, "All on");
            Text.Add(eLang.SmxLightSwitchAllOff, "All off");
            Text.Add(eLang.SmxNodeText, "SMX {0} | {1} | {2} | Cull: {3} | Light: 0x{4}");
            Text.Add(eLang.SmxNodeObjectCount, "{0} object(s)");
            Text.Add(eLang.AddNewObjSMX, "Add New Room Material SMX Object");
            Text.Add(eLang.NodeRTP, "Enemy Routes (RTP)");
            Text.Add(eLang.NodeESE, "Environment Sound (ESE)");
            Text.Add(eLang.NodeLIT_Groups, "Light (LIT) Groups");
            Text.Add(eLang.NodeLIT_Entrys, "Light (LIT) Entries");
            Text.Add(eLang.NodeEXTRAS, "Extras");

            Text.Add(eLang.AddNewETS, "Add new EtcModel object");
            Text.Add(eLang.AddNewITA, "Add new Item ITA object");
            Text.Add(eLang.AddNewAEV, "Add new Event AEV object");
            Text.Add(eLang.AddNewNull, "None");
            Text.Add(eLang.AddNewDSE, "Add new DSE object");
            Text.Add(eLang.AddNewFSE, "Add new FSE object");
            Text.Add(eLang.AddNewSAR, "Add new SAR object");
            Text.Add(eLang.AddNewEAR, "Add new EAR object");
            Text.Add(eLang.AddNewEMI, "Add new EMI object");
            Text.Add(eLang.AddNewESE, "Add new ESE object");
            Text.Add(eLang.AddNewLITGroup, "Add new LIT Group object");
            Text.Add(eLang.AddNewLITEntry, "Add new LIT Entry object");

            Text.Add(eLang.DeleteObjWarning, "Warning:");
            Text.Add(eLang.DeleteObjDialog, "Selected objects will be deleted, are you sure?\r\nThe action cannot be undone!");


            Text.Add(eLang.OptionsFormDiretoryMessageBoxTitle, "Error:");
            Text.Add(eLang.OptionsFormDiretoryMessageBoxDialog, "The directories of \"xfile\" and\\or \"xscr\" is(are) invalid!");

            Text.Add(eLang.OptionsFormWarningLoadModelsMessageBoxTitle, "Warning:");
            Text.Add(eLang.OptionsFormWarningLoadModelsMessageBoxDialog, "Warning: Files stored in HD (hard drive) can have much higher loading time, after hit OK, please wait until the options windows is closed.");
            Text.Add(eLang.OptionsFormLoadModelSourceWarningTitle, "Warning");
            Text.Add(eLang.OptionsFormLoadModelSourceWarningDialog, "This option loads the models from the game files instead of Xfile.\nIt can lower the frame rate (FPS).\nUse it only if you need it.");
            Text.Add(eLang.OptionsFormModeChangeRestartMessageBoxTitle, "Restart Required");
            Text.Add(eLang.OptionsFormModeChangeRestartMessageBoxDialog, "Changing the mode requires rebuilding the interface. Do you want to continue?");

            //OptionsFormSelectDiretory
            Text.Add(eLang.OptionsFormSelectDiretoryXFILE, "Select folder directory: \"xfile\":");
            Text.Add(eLang.OptionsFormSelectDiretoryXSCR, "Select folder directory: \"xscr\":");

            Text.Add(eLang.OptionsUseInternalLanguage, "Use Internal Language");

            //labels
            Text.Add(eLang.labelCamSpeedPercentage, "Cam speed:");
            Text.Add(eLang.labelObjSpeed, "Move speed:");

            // diretory Patch
            Text.Add(eLang.DiretoryESL, "ESL File Path:");
            Text.Add(eLang.DiretoryETS, "ETS File Path:");
            Text.Add(eLang.DiretoryITA, "ITA File Path:");
            Text.Add(eLang.DiretoryAEV, "AEV File Path:");
            Text.Add(eLang.DiretoryDSE, "DSE File Path:");
            Text.Add(eLang.DiretoryFSE, "FSE File Path:");
            Text.Add(eLang.DiretorySAR, "SAR File Path:");
            Text.Add(eLang.DiretoryEAR, "EAR File Path:");
            Text.Add(eLang.DiretoryEMI, "EMI File Path:");
            Text.Add(eLang.DiretoryESE, "ESE File Path:");
            Text.Add(eLang.DiretoryLIT, "LIT File Path:");
            Text.Add(eLang.DiretoryEFFBLOB, "EFF File Path:");

            //room
            Text.Add(eLang.SelectedRoom, "Selected Room");
            Text.Add(eLang.SelectRoom, "Select Room");
            Text.Add(eLang.NoneRoom, "None");

            // MoveMode
            Text.Add(eLang.MoveMode_Enemy_PositionAndRotationAll, "Enemy: Square and Vertical = Position; Horizontal [123] = Rotation XYZ;");
            Text.Add(eLang.MoveMode_EtcModel_PositionAndRotationAll, "EtcModel: Square and Vertical = Position; Horizontal [123] = Rotation XYZ;");
            Text.Add(eLang.MoveMode_EtcModel_Scale, "EtcModel: Vertical = Scale All; Horizontal [123] = Scale XYZ; Scale does not work in game;");
            Text.Add(eLang.MoveMode_Item_PositionAndRotationAll, "Item: Square and Vertical = Position; Horizontal [123] = Rotation XYZ;");
            Text.Add(eLang.MoveMode_TriggerZone_MoveAll, "TriggerZone: Square and Vertical = Position All; Horizontal[1] = Height; Horizontal[2] = Rotation; Horizontal[3] = Scale;");
            Text.Add(eLang.MoveMode_TriggerZone_Point0, "TriggerZone: Square and Vertical = Position Point 0; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Point1, "TriggerZone: Square and Vertical = Position Point 1; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Point2, "TriggerZone: Square and Vertical = Position Point 2; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Point3, "TriggerZone: Square and Vertical = Position Point 3; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Wall01, "TriggerZone: Square and Vertical = Position Wall Mode Point 0 and 1; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Wall12, "TriggerZone: Square and Vertical = Position Wall Mode Point 1 and 2; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Wall23, "TriggerZone: Square and Vertical = Position Wall Mode Point 2 and 3; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_TriggerZone_Wall30, "TriggerZone: Square and Vertical = Position Wall Mode Point 3 and 0; Horizontal[1] = Height;");
            Text.Add(eLang.MoveMode_SpecialObj_Position, "Special Object: Square and Vertical = Position All;");
            Text.Add(eLang.MoveMode_Obj_PositionAndRotationAll, "Object: Square and Vertical = Position; Horizontal 123 = Rotation XYZ;");
            Text.Add(eLang.MoveMode_Obj_PositionAndRotationY, "Object: Square and Vertical = Position; Horizontal[2] = Rotation Y;");
            Text.Add(eLang.MoveMode_LeonSpawn_PositionAndRotationY, "Leon Spawn: Square and Vertical = Position; Horizontal[2] = Rotation Y;");
            Text.Add(eLang.MoveMode_Obj_Position, "Object: Square and Vertical = Position;");
            Text.Add(eLang.MoveMode_Ashley_Position, "Ashley Point: Square and Vertical = Position;");
            Text.Add(eLang.MoveMode_AshleyZone_MoveAll, "AshleyZone: Square = Position All; Horizontal[2] = Rotation; Horizontal[3] = Scale;");
            Text.Add(eLang.MoveMode_AshleyZone_Point0, "AshleyZone: Square = Position Point 0;");
            Text.Add(eLang.MoveMode_AshleyZone_Point1, "AshleyZone: Square = Position Point 1;");
            Text.Add(eLang.MoveMode_AshleyZone_Point2, "AshleyZone: Square = Position Point 2;");
            Text.Add(eLang.MoveMode_AshleyZone_Point3, "AshleyZone: Square = Position Point 3;");
            Text.Add(eLang.MoveMode_RTP_PositionPoint, "RTP Node: Square and Vertical = Position;");



            // item rotation options
            Text.Add(eLang.RotationXYZ, "Rotation XYZ");
            Text.Add(eLang.RotationXZY, "Rotation XZY");
            Text.Add(eLang.RotationYXZ, "Rotation YXZ");
            Text.Add(eLang.RotationYZX, "Rotation YZX");
            Text.Add(eLang.RotationZYX, "Rotation ZYX");
            Text.Add(eLang.RotationZXY, "Rotation ZXY");
            Text.Add(eLang.RotationXY, "Rotation XY");
            Text.Add(eLang.RotationXZ, "Rotation XZ");
            Text.Add(eLang.RotationYX, "Rotation YX");
            Text.Add(eLang.RotationYZ, "Rotation YZ");
            Text.Add(eLang.RotationZX, "Rotation ZX");
            Text.Add(eLang.RotationZY, "Rotation ZY");
            Text.Add(eLang.RotationX, "Rotation X");
            Text.Add(eLang.RotationY, "Rotation Y");
            Text.Add(eLang.RotationZ, "Rotation Z");



            // menus
            //subsubmenu Save
            Text.Add(eLang.toolStripMenuItemSaveETS, "Save EtcModel ETS File");
            Text.Add(eLang.toolStripMenuItemSaveITA, "Save Items ITA File");
            Text.Add(eLang.toolStripMenuItemSaveAEV, "Save Events AEV File");

            Text.Add(eLang.toolStripMenuItemSaveETS_Classic, "Save EtcModel ETS File (Classic)");
            Text.Add(eLang.toolStripMenuItemSaveITA_Classic, "Save Items ITA File (Classic)");
            Text.Add(eLang.toolStripMenuItemSaveAEV_Classic, "Save Events AEV File (Classic)");

            Text.Add(eLang.toolStripMenuItemSaveETS_UHD, "Save EtcModel ETS File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveITA_UHD, "Save Items ITA File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveAEV_UHD, "Save Events AEV File (UHD)");

            // subsubmenu Save As...
            Text.Add(eLang.toolStripMenuItemSaveAsETS, "Save As EtcModel ETS File");
            Text.Add(eLang.toolStripMenuItemSaveAsITA, "Save As Items ITA File");
            Text.Add(eLang.toolStripMenuItemSaveAsAEV, "Save As Events AEV File");

            Text.Add(eLang.toolStripMenuItemSaveAsETS_Classic, "Save As EtcModel ETS File (Classic)");
            Text.Add(eLang.toolStripMenuItemSaveAsITA_Classic, "Save As Items ITA File (Classic)");
            Text.Add(eLang.toolStripMenuItemSaveAsAEV_Classic, "Save As Events AEV File (Classic)");

            Text.Add(eLang.toolStripMenuItemSaveAsETS_UHD, "Save As EtcModel ETS File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveAsITA_UHD, "Save As Items ITA File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveAsAEV_UHD, "Save As Events AEV File (UHD)");

            // subsubmenu Save As (Convert)
            Text.Add(eLang.toolStripMenuItemSaveConverterETS, "Save As EtcModel ETS File, Convert To ...");
            Text.Add(eLang.toolStripMenuItemSaveConverterITA, "Save As Items ITA File, Convert To ...");
            Text.Add(eLang.toolStripMenuItemSaveConverterAEV, "Save As Events AEV File, Convert To ...");

            Text.Add(eLang.toolStripMenuItemSaveConverterETS_Classic, "Save As EtcModel ETS File, Convert To Classic");
            Text.Add(eLang.toolStripMenuItemSaveConverterITA_Classic, "Save As Items ITA File, Convert To Classic");
            Text.Add(eLang.toolStripMenuItemSaveConverterAEV_Classic, "Save As Events AEV File, Convert To Classic");

            Text.Add(eLang.toolStripMenuItemSaveConverterETS_UHD, "Save As EtcModel ETS File, Convert To UHD");
            Text.Add(eLang.toolStripMenuItemSaveConverterITA_UHD, "Save As Items ITA File, Convert To UHD");
            Text.Add(eLang.toolStripMenuItemSaveConverterAEV_UHD, "Save As Events AEV File, Convert To UHD");


            // enemy groups
            Text.Add(eLang.EnemyExtraSegmentSegund, "{Second Segment}");
            Text.Add(eLang.EnemyExtraSegmentThird, "{Third Segment}");
            Text.Add(eLang.EnemyExtraSegmentNoSound, "[No Sound]");

            /*

            */

            //Text.Add(eLang.Null, "");
        }

        /// <summary>
        /// os texto que são usado quando é carregado uma tradução no programa
        /// </summary>
        public static void StartOthersTexts() 
        {
            Text.Clear();
            Text.Add(eLang.P7zF_ESL_Group_Mode__0000_legacy__4553_marked_, "ESL Group Mode (0000 legacy, 4553 marked)");
            Text.Add(eLang.P7zF_Item_ID, "Item ID");
            Text.Add(eLang.P7zF_SFD_Movie, "SFD Movie");
            Text.Add(eLang.P7zF_Layout_Signature__ASFD_, "Layout Signature (ASFD)");
            Text.Add(eLang.P7zF_Merchant_ID, "Merchant ID");
            Text.Add(eLang.P7zF_Layout_Signature__MER1_, "Layout Signature (MER1)");
            Text.Add(eLang.P7zF_Runtime_State__Keep_0_, "Runtime State (Keep 0)");
            Text.Add(eLang.P7zF_Locked_Message, "Locked Message");
            Text.Add(eLang.P7zF_Unlocked_Message, "Unlocked Message");
            Text.Add(eLang.P7zF_Locked_Sound_Cue, "Locked Sound Cue");
            Text.Add(eLang.P7zF_Unlocked_Sound_Cue, "Unlocked Sound Cue");
            Text.Add(eLang.P7zF_Locked_CAM_Entry, "Locked CAM Entry");
            Text.Add(eLang.P7zF_Unlocked_CAM_Entry, "Unlocked CAM Entry");
            Text.Add(eLang.P7zF_Unlock_Mode, "Unlock Mode");
            Text.Add(eLang.P7zF_Key_Policy, "Key Policy");
            Text.Add(eLang.P7zF_Sound_Repeat_Policy, "Sound Repeat Policy");
            Text.Add(eLang.P7zF_Reserved, "Reserved");
            Text.Add(eLang.P7zF_Sound_Source, "Sound Source");
            Text.Add(eLang.P7zF_Message, "Message");
            Text.Add(eLang.P7zF_Sound_Cue, "Sound Cue");
            Text.Add(eLang.P7zF_Camera_Entry, "Camera Entry");
            Text.Add(eLang.P7zF_Min_Camera_Hold, "Min Camera Hold");
            Text.Add(eLang.P7zF_ITA_Record_Index, "ITA Record Index");
            Text.Add(eLang.P7zF_Sound_Replay_Policy, "Sound Replay Policy");
            Text.Add(eLang.P7zF_One_time_or_Repeat, "One-time or Repeat");
            Text.Add(eLang.P7zF_First_ANM_ID, "First ANM ID");
            Text.Add(eLang.P7zF_Item_Reveal_Hide_Timing, "Item Reveal/Hide Timing");
            Text.Add(eLang.P7zF_Motion_Mode, "Motion Mode");
            Text.Add(eLang.P7zF_CLOSE_to_OPEN_AEV_Index, "CLOSE-to-OPEN AEV Index");
            Text.Add(eLang.P7zF_Closed_Box_Item_Policy, "Closed Box Item Policy");
            Text.Add(eLang.P7zF_Playback_Command, "Playback Command");
            Text.Add(eLang.P7zF_Playback_Target_AEV_Index, "Playback Target AEV Index");
            Text.Add(eLang.P7zF_Follower_Completion_Master, "Follower Completion Master");
            Text.Add(eLang.P7zF_Outgoing_Toggle_Chain, "Outgoing Toggle Chain");
            Text.Add(eLang.P7zF_Layout_Marker__ANM6_, "Layout Marker (ANM6)");
            Text.Add(eLang.P7zF_Runtime_State, "Runtime State");
            Text.Add(eLang.P7zF_Kind___Chain_Weapon_Mode, "Kind / Chain Weapon Mode");
            Text.Add(eLang.P7zF_Target_ETS_No, "Target ETS No");
            Text.Add(eLang.P7zF_Model_ID, "Model ID");
            Text.Add(eLang.P7zF_Lock_Face___Top_Chain_HP, "Lock Face / Top Chain HP");
            Text.Add(eLang.P7zF_Lock_Preset___Middle_Chain_HP, "Lock Preset / Middle Chain HP");
            Text.Add(eLang.P7zF_Creation_Timing, "Creation Timing");
            Text.Add(eLang.P7zF_Command, "Command");
            Text.Add(eLang.P7zF_Pitch___Rot_X, "Pitch / Rot X");
            Text.Add(eLang.P7zF_Yaw___Rot_Y, "Yaw / Rot Y");
            Text.Add(eLang.P7zF_Roll___Rot_Z, "Roll / Rot Z");
            Text.Add(eLang.P7zF_Uniform_Scale, "Uniform Scale");
            Text.Add(eLang.P7zF_Shared_Starting_HP, "Shared Starting HP");
            Text.Add(eLang.P7zF_Kick_Wear___Sound_Source, "Kick Wear / Sound Source");
            Text.Add(eLang.P7zF_Bottom_Chain_HP, "Bottom Chain HP");
            Text.Add(eLang.P7zF_Local_X_Offset, "Local X Offset");
            Text.Add(eLang.P7zF_Local_Y_Offset, "Local Y Offset");
            Text.Add(eLang.P7zF_Local_Z_Offset, "Local Z Offset");
            Text.Add(eLang.P7zF_Landing_Sound, "Landing Sound");
            Text.Add(eLang.P7zF_Camera_Chain_Timing, "Camera Chain Timing");
            Text.Add(eLang.P7zF_Layout_Marker__CAM1_, "Layout Marker (CAM1)");
            Text.Add(eLang.P7zF_Saved_or_Temporary, "Saved or Temporary");
            Text.Add(eLang.P7zF_Camera_Hold__No_Message_, "Camera Hold (No Message)");
            Text.Add(eLang.P7zF_Reserved__Keep_0_, "Reserved (Keep 0)");
            Text.Add(eLang.P7zF_Kick_Wear, "Kick Wear");
            Text.Add(eLang.P7zF_Guide_Enable_Link, "Guide Enable Link");
            Text.Add(eLang.P7zF_Layout_Signature, "Layout Signature");
            Text.Add(eLang.P7zF_Hit_Sound, "Hit Sound");
            Text.Add(eLang.P7zF_Break_Sound, "Break Sound");
            Text.Add(eLang.P7zF_Kick_Feedback_Sound, "Kick Feedback Sound");
            Text.Add(eLang.P7zF_Initial_State, "Initial State");
            Text.Add(eLang.P7zF_Creation_Mode, "Creation Mode");
            Text.Add(eLang.P7zF_Repeat_Policy, "Repeat Policy");
            Text.Add(eLang.P7zF_State_Lifetime, "State Lifetime");
            Text.Add(eLang.P7zF_Layout_Version, "Layout Version");
            Text.Add(eLang.P7zF_Expected_ETM_Type, "Expected ETM Type");
            Text.Add(eLang.P7zF_MDT_Entry__Check_, "MDT Entry (Check)");
            Text.Add(eLang.P7zF_MDT_Source__Check_, "MDT Source (Check)");
            Text.Add(eLang.P7zF_Layout_Signature__ETS1_, "Layout Signature (ETS1)");
            Text.Add(eLang.P7zF_Object_Kind, "Object Kind");
            Text.Add(eLang.P7zF_Target_Ets_Instance, "Target Ets Instance");
            Text.Add(eLang.P7zF_Model_Id, "Model Id");
            Text.Add(eLang.P7zF_Padlock_Face, "Padlock Face");
            Text.Add(eLang.P7zF_Padlock_Durability_Preset, "Padlock Durability Preset");
            Text.Add(eLang.P7zF_When_To_Create, "When To Create");
            Text.Add(eLang.P7zF_Rotation_X___Pitch, "Rotation X / Pitch");
            Text.Add(eLang.P7zF_Rotation_Y___Yaw, "Rotation Y / Yaw");
            Text.Add(eLang.P7zF_Rotation_Z___Roll, "Rotation Z / Roll");
            Text.Add(eLang.P7zF_Custom_Starting_Hp, "Custom Starting Hp");
            Text.Add(eLang.P7zF_Padlock_Kick_Wear, "Padlock Kick Wear");
            Text.Add(eLang.P7zF_Unused, "Unused");
            Text.Add(eLang.P7zF_Guide_Toggle_Chain, "Guide Toggle Chain");
            Text.Add(eLang.P7zF_Hit_Sound_Cue, "Hit Sound Cue");
            Text.Add(eLang.P7zF_Break_Sound_Cue, "Break Sound Cue");
            Text.Add(eLang.P7zF_Kick_Feedback_Sound_Cue, "Kick Feedback Sound Cue");
            // Player7z AEV-ESL
            Text.Add(eLang.P7z_EslMode_Name, "Player7z ESL Group Mode (HH 0x5C)");
            Text.Add(eLang.P7z_EslMode_Desc, "00 00 = legacy: group byte at ESL+0x1B (rows BE 00/40). 45 53 = marked \"ES\": group byte at ESL+0x0A (rows BE 20/60).");
            Text.Add(eLang.P7z_EslGroup_Name, "Player7z ESL Group (HK 0x5E)");
            Text.Add(eLang.P7z_EslGroup_Desc, "Group number in this AEV's own ESL bank. HK 33 00 = group 0x33. Bank comes from the file name: 0001.AEV uses r103_01.esl.");
            // menu principal
            Text.Add(eLang.toolStripMenuItemFile, "File");
            Text.Add(eLang.toolStripMenuItemEdit, "Edit");
            Text.Add(eLang.toolStripMenuItemView, "View");
            Text.Add(eLang.toolStripMenuItemMisc, "Misc");
            //submenu File
            Text.Add(eLang.toolStripMenuItemNewFile, "New");
            Text.Add(eLang.toolStripMenuItemOpen, "Open");
            Text.Add(eLang.toolStripMenuItemSave, "Save");
            Text.Add(eLang.toolStripMenuItemSaveAs, "Save As ...");
            Text.Add(eLang.toolStripMenuItemSaveConverter, "Save As (Covert)");
            Text.Add(eLang.toolStripMenuItemClear, "Clear");
            Text.Add(eLang.toolStripMenuItemClose, "Close");
            // subsubmenu New
            Text.Add(eLang.toolStripMenuItemNewESL, "New Enemy ESL File");
            Text.Add(eLang.toolStripMenuItemNewETS_Classic, "New EtcModel ETS File (Classic)");
            Text.Add(eLang.toolStripMenuItemNewITA_Classic, "New Items ITA File (Classic)");
            Text.Add(eLang.toolStripMenuItemNewAEV_Classic, "New Events AEV File (Classic)");
            Text.Add(eLang.toolStripMenuItemNewETS_UHD, "New EtcModel ETS File (UHD)");
            Text.Add(eLang.toolStripMenuItemNewITA_UHD, "New Items ITA File (UHD)");
            Text.Add(eLang.toolStripMenuItemNewAEV_UHD, "New Events AEV File (UHD)");
            // subsubmenu Open
            Text.Add(eLang.toolStripMenuItemOpenESL, "Open Enemy ESL File");
            Text.Add(eLang.toolStripMenuItemOpenETS_Classic, "Open EtcModel ETS File (Classic)");
            Text.Add(eLang.toolStripMenuItemOpenITA_Classic, "Open Items ITA File (Classic)");
            Text.Add(eLang.toolStripMenuItemOpenAEV_Classic, "Open Events AEV File (Classic)");
            Text.Add(eLang.toolStripMenuItemOpenETS_UHD, "Open EtcModel ETS File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenITA_UHD, "Open Items ITA File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenAEV_UHD, "Open Events AEV File (UHD)");
            // subsubmenu Save
            Text.Add(eLang.toolStripMenuItemSaveESL, "Save Enemy ESL File");
            Text.Add(eLang.toolStripMenuItemSaveDirectories, "Directories");
            // subsubmenu Save As...
            Text.Add(eLang.toolStripMenuItemSaveAsESL, "Save As Enemy ESL File");
            // subsubmenu Clear
            Text.Add(eLang.toolStripMenuItemClearESL, "Clear Enemy ESL List");
            Text.Add(eLang.toolStripMenuItemClearETS, "Clear EtcModel ETS List");
            Text.Add(eLang.toolStripMenuItemClearITA, "Clear Items ITA List");
            Text.Add(eLang.toolStripMenuItemClearAEV, "Clear Events AEV List");

            // sub menu edit
            Text.Add(eLang.toolStripMenuItemAddNewObj, "Add New Object(s)");
            Text.Add(eLang.toolStripMenuItemDeleteSelectedObj, "Delete Selected(s) object(s)");
            Text.Add(eLang.toolStripMenuItemMoveUp, "Move Object To Up");
            Text.Add(eLang.toolStripMenuItemMoveDown, "Move Object To Down");
            Text.Add(eLang.toolStripMenuItemSearch, "Search");

            // sub menu Misc
            Text.Add(eLang.toolStripMenuItemOptions, "Options");
            Text.Add(eLang.toolStripMenuItemCredits, "Credits");

            // sub menu View
            Text.Add(eLang.toolStripMenuItemHideRoomModel, "Hide Room Model");
            Text.Add(eLang.toolStripMenuItemHideEnemyESL, "Hide Enemy .ESL");
            Text.Add(eLang.toolStripMenuItemHideEtcmodelETS, "Hide Etcmodel .ETS");
            Text.Add(eLang.toolStripMenuItemHideItemsITA, "Hide Items .ITA");
            Text.Add(eLang.toolStripMenuItemHideEventsAEV, "Hide Events .AEV");
            Text.Add(eLang.toolStripMenuItemSubMenuEnemy, "Enemy Options");
            Text.Add(eLang.toolStripMenuItemSubMenuItem, "Item Options");
            Text.Add(eLang.toolStripMenuItemSubMenuSpecial, "Special Options");
            Text.Add(eLang.toolStripMenuItemSubMenuEtcModel, "EtcModel Options");
            Text.Add(eLang.toolStripMenuItemNodeDisplayNameInHex, "Display Obj Name In Hex");
            Text.Add(eLang.toolStripMenuItemResetCamera, "Reset Camera");
            Text.Add(eLang.toolStripMenuItemRefresh, "Refresh Display");

            // sub menus de view
            Text.Add(eLang.toolStripMenuItemHideDesabledEnemy, "Hide Disabled Enemy");
            Text.Add(eLang.toolStripMenuItemShowScaleEnemy, "Show Scale Enemy");
            Text.Add(eLang.toolStripMenuItemPlayEnemyAnimation, "Play Enemy Animation");
            Text.Add(eLang.toolStripMenuItemNextEnemyAnimation, "Next Animation");
            Text.Add(eLang.toolStripMenuItemPreviousEnemyAnimation, "Previous Animation");
            Text.Add(eLang.toolStripMenuItemShowEnemyWeapons, "Show Enemy Weapons");
            Text.Add(eLang.toolStripMenuItemShowEnemyEffects, "Show EFF Enemy");
            Text.Add(eLang.TreeMenuCopy, "Copy");
            Text.Add(eLang.TreeMenuPaste, "Paste");
            Text.Add(eLang.TreeMenuDuplicate, "Duplicate");
            Text.Add(eLang.SmxLimitReached, "An SMX file can have at most {0} records.");
            Text.Add(eLang.toolStripMenuItemShowOnlyDefinedRoom, "Show Only Defined Room:");
            Text.Add(eLang.toolStripMenuItemAutoDefineRoom, "Auto Define Room");
            Text.Add(eLang.toolStripMenuItemItemPositionAtAssociatedObjectLocation, "Item Position At Associated Object Location");
            Text.Add(eLang.toolStripMenuItemHideItemTriggerZone, "Hide Item Trigger Zone");
            Text.Add(eLang.toolStripMenuItemHideItemTriggerRadius, "Hide Item Trigger Radius");
            Text.Add(eLang.toolStripMenuItemShowAuraTypeInGame, "Show Aura Type How in Game");
            Text.Add(eLang.toolStripMenuItemChangeSnakeModel, "Change Snake Model");
            Text.Add(eLang.toolStripMenuItemSnakeOption, "Snake Option");
            Text.Add(eLang.toolStripMenuItemChangeNameInTree, "Change Name in the tree");
            Text.Add(eLang.toolStripMenuItemSubMenuAvl, "AVL Option");
            Text.Add(eLang.toolStripMenuItemAvlPlaceAtAevLocation, "Place at AEV Location");
            Text.Add(eLang.toolStripMenuItemAvlReplaceWithItemModel, "Replace AVL Model with Item Model");
            Text.Add(eLang.toolStripMenuItemHideSpecialTriggerZone, "Hide Special Trigger Zone");
            Text.Add(eLang.toolStripMenuItemHideExtraObjs, "Hide Extra Objects");
            Text.Add(eLang.toolStripMenuItemHideOnlyWarpDoor, "Hide Only Warp Door");
            Text.Add(eLang.toolStripMenuItemHideExtraExceptWarpDoor, "Hide Extra Except Warp Door");
            Text.Add(eLang.toolStripMenuItemUseMoreSpecialColors, "Use More Special Colors");
            Text.Add(eLang.toolStripMenuItemTriggerZoneCorners, "Show Trigger Zone Corners");
            Text.Add(eLang.toolStripMenuItemBadLocks, "Show PadLock Locks And Chains (Player7z)");
            Text.Add(eLang.toolStripMenuItemEtcModelUseScale, "EtcModel Use Scale");
            Text.Add(eLang.toolStripMenuItemEnableEnemySpeedScale, "Enable Enemy Speed/Scale");
            Text.Add(eLang.toolStripMenuItemEnableEtsModelScale, "Enable Ets Model Scale");
            Text.Add(eLang.NodeLeonSpawn, "Leon Spawn (bio4.exe)");
            Text.Add(eLang.toolStripMenuItemSubMenuPlayerOptions, "Player Options");
            Text.Add(eLang.toolStripMenuItemChangeLeonSpawn, "Change Spawn Leon in first map");
            Text.Add(eLang.toolStripMenuItemSaveLeonSpawn, "Save");
            Text.Add(eLang.LeonSpawnUnknownVersion, "This bio4.exe is not version 1.0.6 or 1.1.0 (or it was modified), so the Leon spawn data can not be edited safely.");
            Text.Add(eLang.toolStripMenuItemSubMenuLightOptions, "Light Options");
            Text.Add(eLang.toolStripMenuItemShowInGameLight, "Show In game");
            Text.Add(eLang.toolStripMenuItemAnimateLights, "Animate Lights");
            Text.Add(eLang.toolStripMenuItemSubMenuSmxOptions, "SMX Options");
            Text.Add(eLang.toolStripMenuItemEnableSmxMotion, "Enable Swing And rot And Tex movement");
            Text.Add(eLang.toolStripMenuItemSmxLightThisObject, "Light this Object");
            Text.Add(eLang.toolStripMenuItemSmxDontLightThisObject, "Don't light this object");
            Text.Add(eLang.SmxLightObjectNoSmx, "Select an SMX record (Room Material) in the tree first.");
            Text.Add(eLang.SmxLightObjectNoLight, "Select a LIT light (Light Entry) of the group that lights the room first. The last selected light is the one used.");


            //save and open windows
            Text.Add(eLang.openFileDialogAEV, "Open Events AEV File");
            Text.Add(eLang.openFileDialogESL, "Open Enemy ESL File");
            Text.Add(eLang.openFileDialogETS, "Open EtcModel ETS File");
            Text.Add(eLang.openFileDialogITA, "Open Items ITA File");
            Text.Add(eLang.saveFileDialogAEV, "Save Events AEV File");
            Text.Add(eLang.saveFileDialogConvertAEV, "Save Convert Events AEV File");
            Text.Add(eLang.saveFileDialogConvertETS, "Save Convert EtcModel ETS File");
            Text.Add(eLang.saveFileDialogConvertITA, "Save Convert Items ITA File");
            Text.Add(eLang.saveFileDialogESL, "Save Enemy ESL File");
            Text.Add(eLang.saveFileDialogETS, "Save EtcModel ETS File");
            Text.Add(eLang.saveFileDialogITA, "Save Items ITA File");

            //cameraMove
            Text.Add(eLang.buttonGrid, "Grid");
            Text.Add(eLang.labelCamModeText, "Camera Mode:");
            Text.Add(eLang.labelMoveCamText, "Move Camera");
            Text.Add(eLang.CameraMode_Fly, "Fly");
            Text.Add(eLang.CameraMode_Orbit, "Orbit");
            Text.Add(eLang.CameraMode_Top, "Top");
            Text.Add(eLang.CameraMode_Bottom, "Bottom");
            Text.Add(eLang.CameraMode_Left, "Left");
            Text.Add(eLang.CameraMode_Right, "Right");
            Text.Add(eLang.CameraMode_Front, "Front");
            Text.Add(eLang.CameraMode_Back, "Back");


            // objectMove
            Text.Add(eLang.buttonDropToGround, "Drop to ground");
            Text.Add(eLang.checkBoxKeepOnGround, "Keep on ground");
            Text.Add(eLang.checkBoxLockMoveSquareHorizontal, "Lock move square horizontal");
            Text.Add(eLang.checkBoxLockMoveSquareVertical, "Lock move square vertical");
            Text.Add(eLang.checkBoxMoveRelativeCam, "Move relative to camera");


            //AddNewObjForm
            Text.Add(eLang.AddNewObjForm, "Add New Object");
            Text.Add(eLang.buttonCancel, "CANCEL");
            Text.Add(eLang.buttonOK, "OK");
            Text.Add(eLang.labelAmountInfo, "<- Amount to be added");
            Text.Add(eLang.labelTypeInfo, "Select the type of object to be added:");


            //MultiSelectEditor
            Text.Add(eLang.MultiSelectEditor, "Multi Select Editor");
            Text.Add(eLang.MultiSelectSubtitle, "Changes one property on all the selected objects at once.");
            Text.Add(eLang.MultiSelectFile, "File");
            Text.Add(eLang.MultiSelectSearch, "Search for a property");
            Text.Add(eLang.MultiSelectNothing, "No property found");
            Text.Add(eLang.MultiSelectOnlySome, "{0} of the {1} selected objects have this property");
            Text.Add(eLang.MultiSelectModeSet, "Same value");
            Text.Add(eLang.MultiSelectModeAdd, "Add to current");
            Text.Add(eLang.MultiSelectModeSequence, "Sequence");
            Text.Add(eLang.MultiSelectValue, "New value");
            Text.Add(eLang.MultiSelectAmount, "Amount to add (use - to subtract)");
            Text.Add(eLang.MultiSelectFirstValue, "Value of the first object");
            Text.Add(eLang.MultiSelectStep, "Added for each next object");
            Text.Add(eLang.MultiSelectHex, "Hexadecimal");
            Text.Add(eLang.MultiSelectPickColor, "Pick a color...");
            Text.Add(eLang.MultiSelectPreview, "Preview: {0} of {1} objects will change");
            Text.Add(eLang.MultiSelectApply, "Apply to {0} objects");
            Text.Add(eLang.MultiSelectDone, "{0} objects changed. Ctrl+Z in the main window undoes it.");
            Text.Add(eLang.MultiSelectFailed, "{0} could not be changed: {1}");
            Text.Add(eLang.MultiSelectLimited, "{0} did not accept exactly this value (limited by the file).");
            Text.Add(eLang.MultiSelectChooseValue, "Choose a value from the list.");
            Text.Add(eLang.MultiSelectBadValue, "This value is not valid for this property.");
            Text.Add(eLang.MultiSelectBadBytes, "Write exactly {0} hexadecimal digits.");
            Text.Add(eLang.MultiSelectOutOfRange, "{0} objects would go out of range ({1}).");
            Text.Add(eLang.OptionsListBoxSectionDeveloper, "Developer");
            Text.Add(eLang.OptionsPageDeveloperSubtitle, "For modders and testers. Normal use does not need this page.");
            Text.Add(eLang.OptionsGroupBoxDeveloperName, "Modder name");
            Text.Add(eLang.OptionsLabelDeveloperName, "Each name unlocks its own extra features (the program restarts):");
            Text.Add(eLang.OptionsDeveloperNameNone, "None");
            Text.Add(eLang.NewAvlV8Question, "Create the file in the V8 format?\n\nYes: V8, needs the AVL V8 patch in the game.\nNo: the original format of the game.");
            Text.Add(eLang.OptionsGroupBoxDeveloperLogs, "Logs");
            Text.Add(eLang.OptionsToggleDeveloperLogs, "Write diagnostic logs");
            Text.Add(eLang.OptionsLabelDescDeveloperLogs, "Saves the EFF, LIT and EMXX logs in the LOG folder next to the program. Off: these logs are not written.");
            Text.Add(eLang.OptionsDeveloperNameChangedMessage, "The modder name was changed. Its features appear after a restart.\n\nRestart the program now?");
            Text.Add(eLang.labelValueSumText2, "Value to be added:");
            Text.Add(eLang.labelValueSumText, "Value to be added:");
            Text.Add(eLang.labelPropertyDescriptionText, "Property description:");
            Text.Add(eLang.labelChoiseText, "Choose the property to be edited:");
            Text.Add(eLang.checkBoxProgressiveSum, "Progressively add");
            Text.Add(eLang.checkBoxHexadecimal, "Hexadecimal editor mode:");
            Text.Add(eLang.checkBoxDecimal, "Decimal editor mode:");
            Text.Add(eLang.checkBoxCurrentValuePlusValueToAdd, "Current value plus Value To add");
            Text.Add(eLang.buttonSetValue, "Set value");
            Text.Add(eLang.buttonClose, "Close");


            //SelectRoomForm
            Text.Add(eLang.SelectRoomForm, "Select Room");
            Text.Add(eLang.labelInfo, "After click \"LOAD\", wait for the room to be loaded.");
            Text.Add(eLang.buttonLoad, "LOAD");
            Text.Add(eLang.buttonCancel2, "CANCEL");


            //OptionsForm
            Text.Add(eLang.OptionsForm, "Options");
            Text.Add(eLang.Options_buttonCancel, "CANCEL");
            Text.Add(eLang.Options_buttonOK, "OK");
            Text.Add(eLang.checkBoxDisableItemRotations, "Disable Item Rotations");
            Text.Add(eLang.checkBoxForceReloadModels, "Force Reload Models And Json Files");
            Text.Add(eLang.OptionsButtonRefreshModels, "Refresh");
            Text.Add(eLang.OptionsRefreshModelsTitle, "Refresh models");
            Text.Add(eLang.OptionsRefreshModelsNotFound, "The source file or folder was not found in the game directory.");
            Text.Add(eLang.OptionsRefreshModelsNoChange, "No changes found.");
            Text.Add(eLang.OptionsRefreshModelsReloaded, "Changes found, the models were reloaded.");
            Text.Add(eLang.checkBoxIgnoreRotationForZeroXYZ, "Ignore rotation if any of XYZ field is zero");
            Text.Add(eLang.checkBoxIgnoreRotationForZisNotGreaterThanZero, "Ignore rotation if Z field is not greater than zero");
            Text.Add(eLang.groupBoxColors, "Colors");
            Text.Add(eLang.groupBoxDiretory, "Directories");
            Text.Add(eLang.groupBoxFloatStyle, "Float Style");
            Text.Add(eLang.groupBoxFractionalPart, "Fractional Part Amount");
            Text.Add(eLang.groupBoxInputFractionalSymbol, "Input fractional symbol");
            Text.Add(eLang.groupBoxItemRotations, "Item Rotations");
            Text.Add(eLang.groupBoxLanguage, "Language");
            Text.Add(eLang.groupBoxOutputFractionalSymbol, "Output fractional symbol");
            Text.Add(eLang.labelDivider, "Divider:");
            Text.Add(eLang.labelItemExtraCalculation, "Extra Calculation: Radian = (Input * Multiplier) / Divider");
            Text.Add(eLang.labelitemRotationOrderText, "Rotation Order:");
            Text.Add(eLang.labelLanguageWarning, "The language changes when you press OK, without a restart.");
            Text.Add(eLang.labelMultiplier, "Multiplier:");
            Text.Add(eLang.labelSkyColor, "Sky Color");
            Text.Add(eLang.labelxfile, "XFILE Directory:");
            Text.Add(eLang.labelxscr, "XSCR Directory:");
            Text.Add(eLang.radioButtonAcceptsCommaAndPeriod, "Accepts comma and period");
            Text.Add(eLang.radioButtonOnlyAcceptComma, "Only accept comma");
            Text.Add(eLang.radioButtonOnlyAcceptPeriod, "Only accept period");
            Text.Add(eLang.radioButtonOutputComma, "Output Comma");
            Text.Add(eLang.radioButtonOutputPeriod, "Output Period");
            Text.Add(eLang.tabPageDiretory, "Directory");
            Text.Add(eLang.tabPageOthers, "Other");

            //SearchForm
            //checkBoxFilterMode
            Text.Add(eLang.SearchForm, "Search");
            Text.Add(eLang.checkBoxFilterMode, "Filter Mode");

            //SelectRoomForm
            Text.Add(eLang.buttonLoadFilesText, "Load Files ({0} selected)");
            Text.Add(eLang.SelectRoomLabelModelSource, "Load Model:");
            Text.Add(eLang.SelectRoomLabelSelectVersion, "Select Version:");
            Text.Add(eLang.SelectRoomFileTypeFormat, "{0} File");
            Text.Add(eLang.SelectRoomFileTypeOnlyVillageSuffix, "(ONLY VILLAGE)");

            //Utils (tree node texts)
            Text.Add(eLang.NodeCAM_Full, "Camera (CAM)");
            Text.Add(eLang.NodeCAM_ZONE_Full, "TriggerZone Camera (CAM)");

            //ShortcutsForm
            Text.Add(eLang.ShortcutsFormTitle, "Shortcuts");
            Text.Add(eLang.ShortcutsFormSubtitle, "Select a shortcut and press Change (or double click it) to set the key you want. Changed ones are shown in bold.");
            Text.Add(eLang.ShortcutsFormCardTitle, "Reference");
            Text.Add(eLang.ShortcutsColumnShortcut, "Shortcut");
            Text.Add(eLang.ShortcutsColumnAction, "Action");
            Text.Add(eLang.ShortcutsButtonClose, "CLOSE");
            Text.Add(eLang.ShortcutsButtonChange, "CHANGE");
            Text.Add(eLang.ShortcutsButtonReset, "RESET");
            Text.Add(eLang.ShortcutsButtonResetAll, "RESET ALL");
            Text.Add(eLang.ShortcutsSectionEditor, "Editor");
            Text.Add(eLang.ShortcutsSectionFixed, "Fixed keys");
            Text.Add(eLang.ShortcutsFixedMoveCamera, "Move camera (Fly mode)");
            Text.Add(eLang.ShortcutsFixedLookAround, "Look around (Fly mode)");
            Text.Add(eLang.ShortcutsFixedExitCameraView, "Exit Camera View");
            Text.Add(eLang.ShortcutsNone, "(none)");
            Text.Add(eLang.ShortcutsCaptureTitle, "Change Shortcut");
            Text.Add(eLang.ShortcutsCapturePrompt, "Press the new key combination for:\n{0}");
            Text.Add(eLang.ShortcutsCaptureRemove, "Remove shortcut");
            Text.Add(eLang.ShortcutsCaptureCancel, "Cancel");
            Text.Add(eLang.ShortcutsConflictMessage, "\"{0}\" is already used by: {1}.\nChange or remove that one first.");
            Text.Add(eLang.ShortcutsReservedMessage, "\"{0}\" is reserved (camera movement / system key) and can not be used.");
            Text.Add(eLang.ShortcutName_Undo, "Undo (position / rotation / scale)");
            Text.Add(eLang.ShortcutName_Redo, "Redo");
            Text.Add(eLang.ShortcutName_SaveAll, "Save All");
            Text.Add(eLang.ShortcutName_SaveProject, "Save Project");
            Text.Add(eLang.ShortcutName_CameraFly, "Camera mode: Fly");
            Text.Add(eLang.ShortcutName_CameraOrbit, "Camera mode: Orbit");
            Text.Add(eLang.ShortcutName_ToggleCamView, "Toggle Camera View (preview the selected CAM keyframe)");
            Text.Add(eLang.ShortcutName_HideSelected, "Hide/Show Selected (editor only)");
            Text.Add(eLang.ShortcutName_LiteralHide, "Literal Hide (ESL: Is Enable, AEV: Active Type - hides/disables the object in the game)");
            Text.Add(eLang.ShortcutName_ClearAll, "Clear All (clears every loaded file)");
            Text.Add(eLang.ShortcutName_GizmoMove, "Gizmo: Move");
            Text.Add(eLang.ShortcutName_GizmoRotate, "Gizmo: Rotation");
            Text.Add(eLang.ShortcutName_GizmoScale, "Gizmo: Scale");

            //UpdateProgressForm
            Text.Add(eLang.UpdateProgressFormTitle, "Updating...");
            Text.Add(eLang.UpdateProgressFormDownloading, "Downloading update...");

            //CameraMoveControl
            Text.Add(eLang.CameraMoveControlFovLabel, "FOV  {0}");

            //UpdateAvailableForm
            Text.Add(eLang.UpdateAvailableFormTitle, "Update Available");
            Text.Add(eLang.UpdateAvailableFormMessage,
                "A new version of RE4 Quad Extreme Editor [Remake] is available." + Environment.NewLine + Environment.NewLine +
                "Current version: {0}" + Environment.NewLine +
                "New version: {1}" + Environment.NewLine +
                "Download size: {2}");
            Text.Add(eLang.UpdateAvailableButtonUpdate, "Update");
            Text.Add(eLang.UpdateAvailableButtonCancel, "Cancel");
            Text.Add(eLang.UpdateAvailableSizeUnknown, "unknown");

            //OrientationControl (formerly Advertising1Control / Advertising2Control's shared label)
            Text.Add(eLang.AdvertisingLabelOrientationTitle, "Transform Orientation:");

            //SplashScreenForm
            //MainForm (additional - not covered by existing StartUpdateTranslation)
            Text.Add(eLang.menuStripMenu, "Menu");
            Text.Add(eLang.toolStripMenuItemProject, "Project");
            Text.Add(eLang.toolStripMenuItemOpenProject, "Open Re4 Quad Project");
            Text.Add(eLang.toolStripMenuItemSaveProject, "Save Re4 Quad Project");
            Text.Add(eLang.toolStripMenuItemNewAVL, "New AEV lock Key AVL File");
            Text.Add(eLang.toolStripMenuItemNewSMX, "New Room Material SMX File");
            Text.Add(eLang.toolStripMenuItemSaveAll, "Save All");
            Text.Add(eLang.toolStripMenuItemClearAll, "Clear All");
            Text.Add(eLang.toolStripMenuItemUdas, "Udas");
            Text.Add(eLang.toolStripMenuItemUdasExtract, "Extract");
            Text.Add(eLang.toolStripMenuItemUdasExtractMap, "Extract Map");
            Text.Add(eLang.toolStripMenuItemUdasExtractAllMaps, "Extract All Maps (ALL STX)");
            Text.Add(eLang.toolStripMenuItemUdasExtractVillage, "Extract Village Map (St1)");
            Text.Add(eLang.toolStripMenuItemUdasExtractCastle, "Extract Castle Map (ST2)");
            Text.Add(eLang.toolStripMenuItemUdasExtractIsland, "Extract Island Map (ST3)");
            Text.Add(eLang.toolStripMenuItemUdasExtractMercenaries, "Extract Mercenaries Map (ST4)");
            Text.Add(eLang.toolStripMenuItemUdasExtractSeparateWays, "Extract Separate Ways Map (ST5)");
            Text.Add(eLang.toolStripMenuItemUdasExtractFolder, "Extract folder");
            Text.Add(eLang.toolStripMenuItemUdasRepack, "Repack");
            Text.Add(eLang.toolStripMenuItemUdasRepackMap, "Repack Map");
            Text.Add(eLang.toolStripMenuItemUdasRepackAllMaps, "Repack All Maps (ALL STX)");
            Text.Add(eLang.toolStripMenuItemUdasRepackVillage, "Repack Village Map (St1)");
            Text.Add(eLang.toolStripMenuItemUdasRepackCastle, "Repack Castle Map (ST2)");
            Text.Add(eLang.toolStripMenuItemUdasRepackIsland, "Repack Island Map (ST3)");
            Text.Add(eLang.toolStripMenuItemUdasRepackMercenaries, "Repack Mercenaries Map (ST4)");
            Text.Add(eLang.toolStripMenuItemUdasRepackSeparateWays, "Repack Separate Ways Map (ST5)");
            Text.Add(eLang.toolStripMenuItemUdasRepackFolder, "Repack folder");
            Text.Add(eLang.toolStripMenuItemUdasCompressLfs, "Compress to LFS");
            Text.Add(eLang.toolStripMenuItemDuplicateObj, "Duplicate Object");
            Text.Add(eLang.toolStripMenuItemHideOptionsSubMenu, "Hide option");
            Text.Add(eLang.toolStripMenuItemProfileSubMenu, "Profile");
            Text.Add(eLang.toolStripMenuItemProfileNew, "New");
            Text.Add(eLang.toolStripMenuItemProfileChange, "Change");
            Text.Add(eLang.toolStripMenuItemHideDSE, "Hide Door Sound .DSE");
            Text.Add(eLang.toolStripMenuItemHideFSE, "Hide Floor Sound .FSE");
            Text.Add(eLang.toolStripMenuItemHideSAR, "Hide Ctrl Light Group .SAR");
            Text.Add(eLang.toolStripMenuItemHideEAR, "Hide Ctrl Effect Group .EAR");
            Text.Add(eLang.toolStripMenuItemHideEMI, "Hide Interaction Point .EMI");
            Text.Add(eLang.toolStripMenuItemHideAVL, "Hide AEV Lock Key .AVL");
            Text.Add(eLang.toolStripMenuItemHideSMX, "Hide Room Material .SMX");
            Text.Add(eLang.toolStripMenuItemHideCAM, "Hide Camera .CAM");
            Text.Add(eLang.toolStripMenuItemHideRTP, "Hide Enemy Routes .RTP");
            Text.Add(eLang.toolStripMenuItemHideESE, "Hide Environment Sound .ESE");
            Text.Add(eLang.toolStripMenuItemHideLITGroups, "Hide Light .LIT Groups");
            Text.Add(eLang.toolStripMenuItemHideLITEntrys, "Hide Light .LIT Entries");
            Text.Add(eLang.toolStripMenuItemHideEFFBLOB, "Hide Effects .EFF");
            Text.Add(eLang.toolStripMenuItemSubMenuEffOption, "EFF Option");
            Text.Add(eLang.toolStripMenuItemHideEffScreen, "Hide Effect Screen");
            Text.Add(eLang.toolStripMenuItemEffChangeModelLinkedWithTable4, "Change model EFF linked with Table 4");
            Text.Add(eLang.toolStripMenuItemShowInGameEff, "Show in Game");
            Text.Add(eLang.toolStripMenuItemAnimateEff, "Animate Effects");
            Text.Add(eLang.toolStripMenuItemMoveToCamera, "Move to the Camera");
            Text.Add(eLang.toolStripMenuItemWelcomePanel, "Welcome Panel");
            Text.Add(eLang.toolStripMenuItemShortcuts, "Shortcuts");
            Text.Add(eLang.toolStripLabelPerformance, "FPS: -- | CPU: --%");
            Text.Add(eLang.toolStripMenuItemOpenDSE, "Open Door Sound DSE File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenFSE, "Open Floor Sound FSE File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenSAR, "Open Ctrl Light Group SAR File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenEAR, "Open Ctrl Effect Group EAR File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenEMI, "Open Interaction Point EMI File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenAVL, "Open AEV lock Key AVL File (UHD) (Only dll Qingsheng)");
            Text.Add(eLang.toolStripMenuItemOpenSMX, "Open Room Material SMX File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenCAM, "Open Camera CAM File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenRTP, "Open Enemy Routes RTP File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenESE, "Open Environment Sound ESE File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenLIT, "Open Light LIT File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenEFFBLOB, "Open Effect EFF File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveDSE, "Save Door Sound DSE File");
            Text.Add(eLang.toolStripMenuItemSaveFSE, "Save Floor Sound FSE File");
            Text.Add(eLang.toolStripMenuItemSaveSAR, "Save Ctrl Light Group SAR File");
            Text.Add(eLang.toolStripMenuItemSaveEAR, "Save Ctrl Effect Group EAR File");
            Text.Add(eLang.toolStripMenuItemSaveEMI, "Save Interaction Point EMI File");
            Text.Add(eLang.toolStripMenuItemSaveAVL, "Save AEV lock Key AVL File");
            Text.Add(eLang.toolStripMenuItemSaveSMX, "Save Room Material SMX File");
            Text.Add(eLang.toolStripMenuItemSaveCAM, "Save Camera CAM File");
            Text.Add(eLang.toolStripMenuItemSaveRTP, "Save Enemy Routes RTP File");
            Text.Add(eLang.toolStripMenuItemSaveESE, "Save Environment Sound ESE File");
            Text.Add(eLang.toolStripMenuItemSaveLIT, "Save Light LIT File");
            Text.Add(eLang.toolStripMenuItemSaveEFFBLOB, "Save Effect EFF File");
            Text.Add(eLang.toolStripMenuItemSaveAsDSE, "Save As Door Sound DSE File");
            Text.Add(eLang.toolStripMenuItemSaveAsFSE, "Save As Floor Sound FSE File");
            Text.Add(eLang.toolStripMenuItemSaveAsSAR, "Save As Ctrl Light Group SAR File");
            Text.Add(eLang.toolStripMenuItemSaveAsEAR, "Save As Ctrl Effect Group EAR File");
            Text.Add(eLang.toolStripMenuItemSaveAsEMI, "Save As Interaction Point EMI File");
            Text.Add(eLang.toolStripMenuItemSaveAsESE, "Save As Environment Sound ESE File");
            Text.Add(eLang.toolStripMenuItemSaveAsLIT, "Save As Light LIT File");
            Text.Add(eLang.toolStripMenuItemSaveAsEFFBLOB, "Save As Effect EFF File");
            Text.Add(eLang.toolStripMenuItemClearDSE, "Clear Door Sound DSE List");
            Text.Add(eLang.toolStripMenuItemClearFSE, "Clear Floor Sound FSE List");
            Text.Add(eLang.toolStripMenuItemClearSAR, "Clear Ctrl Light Group SAR List");
            Text.Add(eLang.toolStripMenuItemClearEAR, "Clear Ctrl Effect Group EAR List");
            Text.Add(eLang.toolStripMenuItemClearEMI, "Clear Interaction Point EMI List");
            Text.Add(eLang.toolStripMenuItemClearAVL, "Clear AEV lock Key AVL List");
            Text.Add(eLang.toolStripMenuItemClearSMX, "Clear Room Material SMX List");
            Text.Add(eLang.toolStripMenuItemClearCAM, "Clear Camera CAM List");
            Text.Add(eLang.toolStripMenuItemClearRTP, "Clear Enemy Routes RTP List");
            Text.Add(eLang.toolStripMenuItemClearESE, "Clear Environment Sound ESE List");
            Text.Add(eLang.toolStripMenuItemClearLIT, "Clear Light LIT List");
            Text.Add(eLang.toolStripMenuItemClearEFFBLOB, "Clear Effect EFF List");

            //OptionsForm (additional)
            Text.Add(eLang.OptionsGroupBoxGamePath, "RE4UHD Game Path");
            Text.Add(eLang.OptionsLabelGamePath, "Game Directory (folder containing BIO4):");
            Text.Add(eLang.OptionsGroupBoxPanelSide, "Interface Side");
            Text.Add(eLang.OptionsRadioButtonPanelSideLeft, "Left (Default)");
            Text.Add(eLang.OptionsRadioButtonPanelSideRight, "Right");
            Text.Add(eLang.OptionsLabelDescPanelSide, "Chooses which side of the main window shows the object tree and properties. The other side always shows the 3D view. Applying this rebuilds the main window's layout instead of requiring a restart.");
            Text.Add(eLang.OptionsTabPageLoadModels, "Load models");
            Text.Add(eLang.OptionsGroupBoxLoadItaModels, "Load ITA Models");
            Text.Add(eLang.OptionsLabelLoadModelIta, "Load ITA models from");
            Text.Add(eLang.OptionsGroupBoxLoadEtsModels, "Load ETS Model");
            Text.Add(eLang.OptionsLabelLoadModelEts, "Load ETS models from");
            Text.Add(eLang.OptionsGroupBoxTextureResolution, "Image Resolution (ITM / ETM)");
            Text.Add(eLang.OptionsCheckBoxKeepOriginalImageResolution, "Keep Original Image Resolution");
            Text.Add(eLang.OptionsLabelDescKeepOriginalImageResolution, "By default the textures of ITM and ETM models are reduced to a maximum of 512 px to load faster. Enable this to keep their original resolution: same image quality as the game files, but slower to load and uses more memory.");
            Text.Add(eLang.OptionsGroupBoxLoadEnemyModels, "Load Enemy Models");
            Text.Add(eLang.OptionsLabelLoadModelEnemy, "Load enemy models from");
            Text.Add(eLang.OptionsGroupBoxGizmo, "Gizmo");
            Text.Add(eLang.OptionsLabelGizmoSize, "Gizmo size (%)");
            Text.Add(eLang.OptionsLabelDescGizmoSize, "Size of the move, rotate and scale handles, 25 to 400. 100 is the normal size.");
            Text.Add(eLang.OptionsLinkLabelMissingXfileXscar, "I don't have Xfile+Xscar");
            Text.Add(eLang.OptionsGroupBoxUIOptions, "UI Options");
            Text.Add(eLang.OptionsGroupBoxTreeOption, "Selection Options");
            Text.Add(eLang.OptionsCheckBoxAutoMoveToObjectOnTreeSelect, "Automatic move to the object when you press him");
            Text.Add(eLang.OptionsCheckBoxSelectWithLeftClick, "Swap Left/Right Click");
            Text.Add(eLang.OptionsCheckBoxDarkMode, "Dark Mode");
            Text.Add(eLang.OptionsCheckBoxPerformanceMonitor, "Performance Monitor");
            Text.Add(eLang.OptionsCheckBoxHideMoveCameraPage, "Hide Move Camera Page");
            Text.Add(eLang.OptionsCheckBoxSaveShowOptions, "Save Show options");
            Text.Add(eLang.OptionsLabelDescSaveShowOptions, "Remembers the options of the View menu (Show / Hide / Show In Game, etc.) and restores them the next time the editor starts.");
            Text.Add(eLang.OptionsLabelDescDarkMode, "Uses the dark theme in all editor windows. Applies as soon as you press OK.");
            Text.Add(eLang.OptionsLabelDescPerformanceMonitor, "Shows the live FPS and CPU usage as text in the top-right corner of the main window, at the right end of the menu bar.");
            Text.Add(eLang.OptionsLabelDescHideMoveCameraPage, "Hides the Move Camera drag pads (the label and the two picture boxes) from the camera controls panel.");
            Text.Add(eLang.OptionsLabelDescAutoMoveToObject, "When you select a single object in the tree, the free camera jumps to look at it. It is not used in Orbit camera mode, because Orbit already follows the selected object.");
            Text.Add(eLang.OptionsLabelDescSelectWithLeftClick, "Default: Left click moves the camera and Right click selects objects. When enabled: Left click selects objects and Right click moves the camera. Drag with the selection button to box-select objects. Hold Ctrl or Shift to add to the selection.");
            Text.Add(eLang.OptionsLabelSkyColorDesc, "Background color shown behind rooms in the 3D view.");

            // listBoxSections labels. Directory/Other/LoadModels existed as eLang keys before
            // this redesign but were never actually registered here, so Lang.GetText silently
            // returned "" for all three sidebar entries - fixed alongside adding the new
            // "Numbers" section introduced by the redesign.
            Text.Add(eLang.OptionsListBoxSectionDirectory, "Paths");
            Text.Add(eLang.OptionsListBoxSectionOther, "General");
            Text.Add(eLang.OptionsListBoxSectionNumbers, "Numbers");
            Text.Add(eLang.OptionsListBoxSectionLoadModels, "Models");
            Text.Add(eLang.OptionsPagePathsSubtitle, "Where the editor reads your RE4 UHD game files from.");
            Text.Add(eLang.OptionsPageGeneralSubtitle, "Language, interface behavior and colors.");
            Text.Add(eLang.OptionsPageNumbersSubtitle, "How item rotations and decimal numbers are handled.");
            Text.Add(eLang.OptionsPageModelsSubtitle, "How ITA/ETS object models and their textures are loaded.");

            Text.Add(eLang.SplashScreenLabelStatus, "Loading now");
            Text.Add(eLang.SplashScreenLabelBy, "By Yemeni");

            //ExitConfirmationForm
            Text.Add(eLang.ExitConfirmationFormTitle, "Exit");
            Text.Add(eLang.ExitConfirmationLabelMessage, "Do you want to save your changes before exiting?");
            Text.Add(eLang.ExitConfirmationButtonSaveProject, "Save Project");
            Text.Add(eLang.ExitConfirmationButtonSaveAll, "Save All");
            Text.Add(eLang.ExitConfirmationButtonQuitWithoutSaving, "Quit Without Saving");

            //AddNewObjForm
            Text.Add(eLang.buttonAddCustomMode, "ADD");
            Text.Add(eLang.buttonCustom, "CUSTOM");

            //WelcomeWizardForm
            Text.Add(eLang.WelcomeWizardFormTitle, "Welcome to Re4QuadRemake");
            Text.Add(eLang.WelcomeWizardButtonBack, "BACK");
            Text.Add(eLang.WelcomeWizardButtonNext, "NEXT");
            Text.Add(eLang.WelcomeWizardButtonCancel, "CANCEL");
            Text.Add(eLang.WelcomeWizardStep1Title, "Welcome to Re4QuadRemake");
            Text.Add(eLang.WelcomeWizardStep1Body, "This wizard sets up Re4QuadRemake for the first time.\n\nYou choose the language and the look, where the game and the 3D models are, what the 3D view shows and how the window behaves.\n\nEvery page is optional. Click a page in the list to go straight to it, and change anything later from Options or the View menu.");
            Text.Add(eLang.WelcomeWizardStep2Title, "Language & Theme");
            Text.Add(eLang.WelcomeWizardLabelLanguage, "Language:");
            Text.Add(eLang.WelcomeWizardCheckBoxDarkMode, "Enable Dark Mode");
            Text.Add(eLang.WelcomeWizardStep3Title, "3D Models Folder");
            Text.Add(eLang.WelcomeWizardStep3Hint, "Optional: the \"xfile\" and \"xscr\" folders.\n\nxfile: models of enemies, objects and items (ESL / ETS / ITA). Not needed for what is loaded from the game itself, see the Models page.\nxscr: the map of the room.");
            Text.Add(eLang.WelcomeWizardLabelXfile, "xfile folder:");
            Text.Add(eLang.WelcomeWizardLabelXscr, "xscr folder:");
            Text.Add(eLang.WelcomeWizardStep4Title, "RE4 UHD Folder");
            Text.Add(eLang.WelcomeWizardStep4Hint, "The install folder of Resident Evil 4 Ultimate HD Edition (2014). With it the editor opens rooms, models and textures straight from the game. You can leave it empty and set it later from Options.");
            Text.Add(eLang.WelcomeWizardLabelGameFolder, "Game folder:");
            Text.Add(eLang.WelcomeWizardStep5Title, "All set!");
            Text.Add(eLang.WelcomeWizardStep5Body,
                "Click Finish to save your settings and start using Re4QuadRemake.\n\n" +
                "You can reopen this wizard anytime from {0} -> {1} -> \"Welcome Panel\".");
            Text.Add(eLang.WelcomeWizardStepListItem1, "Welcome");
            Text.Add(eLang.WelcomeWizardStepListItem2, "Language & Theme");
            Text.Add(eLang.WelcomeWizardStepListItem3, "3D Models Folder");
            Text.Add(eLang.WelcomeWizardStepListItem4, "RE4 UHD Folder");
            Text.Add(eLang.WelcomeWizardStepListItem5, "Finish");
            Text.Add(eLang.WelcomeWizardStepModels, "Models");
            Text.Add(eLang.WelcomeWizardFindSteam, "Find the game in Steam");
            Text.Add(eLang.WelcomeWizardSteamNotFound, "Resident Evil 4 UHD was not found in Steam on this computer. Choose its folder with the ... button.");
            Text.Add(eLang.WelcomeWizardStepView, "3D View");
            Text.Add(eLang.WelcomeWizardStepInterface, "Interface");
            Text.Add(eLang.WelcomeWizardButtonFinish, "FINISH");
            Text.Add(eLang.WelcomeWizardPanelRight, "Tree and properties on the right");
            Text.Add(eLang.WelcomeWizardPanelRightDesc, "Off: they are on the left of the 3D view.");
            Text.Add(eLang.WelcomeWizardModelsHint, "The game itself has the models too: with the RE4 UHD folder set, choose a Master or Udas source and the Xfile folder is not needed for it. Those sources take longer to load.");
            Text.Add(eLang.WelcomeWizardViewHint, "What the room looks like when you start. All of these are in the View menu too.");
            Text.Add(eLang.WelcomeWizardDescEnemyAnimation, "The enemies move instead of standing still. Needs the enemy models of the game (Load From EmXX.udas).");
            Text.Add(eLang.WelcomeWizardDescEnemyWeapons, "The enemies hold the weapon their ESL line gives them.");
            Text.Add(eLang.WelcomeWizardDescEnemyEffects, "Shows the effects enemies carry, like fire.");
            Text.Add(eLang.WelcomeWizardDescItemPosition, "An item that an enemy or an object drops is shown with it, not at its own coordinates.");
            Text.Add(eLang.WelcomeWizardDescItemAura, "Draws the light around items the way the game does.");
            Text.Add(eLang.WelcomeWizardDescSpecialColors, "Every type of AEV and ITA zone gets its own color.");
            Text.Add(eLang.WelcomeWizardDescCorners, "Shows the corners of the selected zone, to drag them.");
            Text.Add(eLang.WelcomeWizardDescBadLocks, "Draws the padlocks and chains of Type 0D on their doors.");
            Text.Add(eLang.WelcomeWizardDescLight, "Lights the room with the open LIT file, like the game.");
            Text.Add(eLang.WelcomeWizardDescSmxMotion, "Moves fans, water and swinging objects the way the SMX file says.");
            Text.Add(eLang.WelcomeWizardShowFps, "Show FPS and CPU");
            Text.Add(eLang.WelcomeWizardRestart, "The new language or modder name is used after a restart. Restart now?");
            Text.Add(eLang.WelcomeWizardStepProgressFormat, "Step {0} of {1} - {2}");


            // CreditsForm / PerformanceMonitor (auto-linked)
            Text.Add(eLang.CreditsForm, "Credits");
            Text.Add(eLang.Credits_buttonCLOSE, "CLOSE");
            Text.Add(eLang.MapManyTextures, "This map now has {0} textures. The game has {1} places for them and for the ones of the shared SMD of the room together, and crashes when there are more. Put the shared SMD beside this file and the editor counts them too.");
            Text.Add(eLang.MapCheck_Textures, "Too many textures: {0} in this map + {1} in the shared SMD. The game has {2} places and crashes with more.");
            Text.Add(eLang.toolStripMenuItemRunGame, "Run Game");
            Text.Add(eLang.RunGameNoFolder, "The game folder is not set. Choose the RE4 UHD folder in Options first.");
            Text.Add(eLang.RunGameNoExe, "The game was not found:\n{0}\n\nCheck the RE4 UHD folder in Options.");
            Text.Add(eLang.RunGameRunning, "The game is already running.");
            Text.Add(eLang.RunGameFailed, "The game could not be started:\n{0}");
            Text.Add(eLang.toolStripMenuItemFirstEnemyAnimation, "Back to first Animation");
            Text.Add(eLang.toolStripMenuItemListEnemyAnimations, "List of Animations...");
            Text.Add(eLang.EnemyAnimationsTitle, "Enemy Animations");
            Text.Add(eLang.EnemyAnimationsSelect, "Select an enemy (ESL) to see its animations.");
            Text.Add(eLang.EnemyAnimationsOf, "{0}: {1} animations. Click one to play it.");
            Text.Add(eLang.EnemyAnimationsStanding, "(standing)");
            Text.Add(eLang.MapPlayMotion, "Play Type 09 / 0D Motions");
            Text.Add(eLang.MapNoMotion, "No object of this map has a known motion ({0}).\n\nMotions come from the code of the game for that room number, from a MotionID inside the SMD, and from the SMX file (Mode 1 / 2). Open the SMX to see the last ones.");
            Text.Add(eLang.Credits_PageAbout, "The Project");
            Text.Add(eLang.Credits_PageProjects, "Built On");
            Text.Add(eLang.Credits_PageThanks, "Special Thanks");
            Text.Add(eLang.Credits_PageLibraries, "Libraries And Tools");
            Text.Add(eLang.Credits_PageLicenses, "Licenses");
            Text.Add(eLang.Credits_By, "By YEMENI & Player7z");
            Text.Add(eLang.Credits_Tagline, "A 3D room editor for Resident Evil 4 Ultimate HD Edition");
            Text.Add(eLang.Credits_About, "A remake of Re4QuadExtremeEditor with many more file formats, map editing, effects and lighting like in the game, and a new interface in English and Arabic. Free and open source under the MIT License.");
            Text.Add(eLang.Credits_Accounts, "YEMENI On The Web");
            Text.Add(eLang.Credits_AccountsText, "For news, questions and bug reports.");
            Text.Add(eLang.Credits_AiTitle, "Made With AI");
            Text.Add(eLang.Credits_Ai, "Most of the code that this remake adds was written by Claude, the AI of Anthropic. YEMENI leads the project: the ideas, the design decisions, the direction and the testing. We say it openly, so everyone knows how the program was made.\r\n\r\nPlayer7z designed and developed parts of the program with the Codex model of OpenAI.\r\n\r\nThe base it stands on was written by people. They are on the next page.");
            Text.Add(eLang.Credits_AiModels, "Models: Claude Sonnet 5 to 5.6, and Claude Opus 5.6, and Codex");
            Text.Add(eLang.Credits_ProjectsIntro, "Re4QuadRemake exists because these people shared their work.");
            Text.Add(eLang.Credits_Extreme, "The original editor and the base of this program. The research behind most of the file formats started here.");
            Text.Add(eLang.Credits_Lordvinc, "English translation of the original editor.");
            Text.Add(eLang.Credits_Quad64, "The Super Mario 64 editor that the first Quad grew from: parts of the camera, the tree and the selection.");
            Text.Add(eLang.Credits_NewAge, "The next generation of the original editor. The newer file formats of this program follow it.");
            Text.Add(eLang.Credits_NewAgeModded, "Large parts were brought over from it, such as RTP, CAM and the loading of files, and it inspired a great many other ideas.");
            Text.Add(eLang.Credits_Ultimate, "The Gizmo, the lists of BIN and TPL files of all enemies, the corners of the trigger zones, the shape of the cameras, and the names of many ESL, AEV and ITA fields.");
            Text.Add(eLang.Credits_X, "Inspiration for the Gizmo and for several ideas of the interface.");
            Text.Add(eLang.Credits_Sqze, "Inspiration for several ideas. Not released yet.");
            Text.Add(eLang.Credits_Dark, "His Dark Mode inspired the one of this program.");
            Text.Add(eLang.Credits_Imguizmo, "The look and the feel of the Gizmo handles.");
            Text.Add(eLang.Credits_Player7z, "Our special thanks. He developed parts of the program: room tools, SideLoading banks, linked entries, the ANM6 timeline and more. He found more than 35 problems in the program, tested version after version, and his suggestions made many parts better. The Player7z tools for AEV and CAM are based on his patches.");
            Text.Add(eLang.Credits_Curious, "His tutorials explain formats such as FSE, ESE, EAR and many more. Much of what this program explains started with them.");
            Text.Add(eLang.Credits_Persia, "His RE4UHD Toolset was the start of a large part of the research.");
            Text.Add(eLang.Credits_Emoose, "His research on the game and the LFS format.");
            Text.Add(eLang.Credits_Testers, "Beta Testers");
            Text.Add(eLang.Credits_TestersText, "They used the unfinished versions and told us what broke.");
            Text.Add(eLang.Credits_Many, "And many more. If your name is missing, we are sorry: your help is not forgotten.");
            Text.Add(eLang.Credits_Ayman, "AWK (Ayman)");
            Text.Add(eLang.Credits_LibrariesIntro, "Everything that is inside the program or comes with it. The full texts are on the Licenses page.");
            Text.Add(eLang.Credits_GroupLibraries, "Libraries");
            Text.Add(eLang.Credits_GroupTools, "Game File Tools");
            Text.Add(eLang.Credits_GroupArticles, "Code From CodeProject Articles (CPOL 1.02)");
            Text.Add(eLang.Credits_GroupFonts, "Fonts");
            Text.Add(eLang.Credits_LibOpenTK, "3D view (OpenGL)");
            Text.Add(eLang.Credits_LibJson, "Settings, languages, presets and lists");
            Text.Add(eLang.Credits_LibControls, "Controls of the interface");
            Text.Add(eLang.Credits_LibTga, "Reads TGA textures");
            Text.Add(eLang.Credits_LibDds, "Reads DDS textures, based on DDSReader by Kenji Sasaki");
            Text.Add(eLang.Credits_LibEndian, "Reads and writes numbers of every platform");
            Text.Add(eLang.Credits_ToolBin, "Models and texture lists");
            Text.Add(eLang.Credits_ToolSmd, "Room models");
            Text.Add(eLang.Credits_ToolMdt, "MDT messages: file format, TXT form and codes");
            Text.Add(eLang.Credits_ToolUdas, "DAT and UDAS archives");
            Text.Add(eLang.Credits_ToolEff, "Effects");
            Text.Add(eLang.Credits_ToolItm, "Item models");
            Text.Add(eLang.Credits_ToolEtm, "Object models (ETS)");
            Text.Add(eLang.Credits_ToolPmd, "PMD models, based on PMD 2 SMD Converter by magnum29");
            Text.Add(eLang.Credits_ToolViewer, "Display of the models");
            Text.Add(eLang.Credits_ToolLfs, "Layout of the LFS files");
            Text.Add(eLang.Credits_NoLicenses, "The \"Licenses\" folder is not next to the program. Download the program again to get it back.");
            Text.Add(eLang.Credits_Donate, "Donate");
            Text.Add(eLang.Credits_Blog, "Blog");
            Text.Add(eLang.Credits_Link, "Page");
            Text.Add(eLang.Credits_ThisProject, "Project Page");
            Text.Add(eLang.PerformanceMonitorFpsLabel, "FPS: ");
            Text.Add(eLang.PerformanceMonitorCpuLabel, "CPU: ");
            Text.Add(eLang.PerformanceMonitorRamLabel, "RAM: ");
            Text.Add(eLang.PerformanceMonitorNotAvailable, "N/A");
            Text.Add(eLang.PerformanceMonitorNotMeasured, "--");

            Text.Add(eLang.Designer_CameraMoveControl_labelFovValue, "FOV");
            Text.Add(eLang.Designer_AddNewObjForm_buttonOK, "OK");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveETS, "Save EtcModel ETS File");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveITA, "Save Items ITA File");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveAEV, "Save Events AEV File");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveAs, "Save As...");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveAsETS, "Save As EtcModel ETS File");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveAsITA, "Save As Items ITA File");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveAsAEV, "Save As Events AEV File");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveConverterETS, "Save As EtcModel ETS File, Convert To ...");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveConverterITA, "Save As Items ITA File, Convert To...");
            Text.Add(eLang.Designer_MainForm_toolStripMenuItemSaveConverterAEV, "Save As Events AEV File, Convert To...");
            Text.Add(eLang.Designer_MainForm_FormTitle, "RE4 Quad Remake | V2.0.0 | by Yemeni & Player7z | https://github.com/YEMENI-modder");
            Text.Add(eLang.Designer_OptionsForm_radioButtonOnlyAcceptPeriod, "only accept period");
            Text.Add(eLang.Designer_OptionsForm_groupBoxFractionalPart, "Fractional part amount");
            Text.Add(eLang.Designer_SelectRoomForm_buttonLoadFiles, "Load Files (0 selected)");

            //OrientationControl (Gizmo bar) / Move With the Camera
            Text.Add(eLang.OrientationControlLabelGizmoMode, "Gizmo Mode:");
            Text.Add(eLang.toolStripMenuItemMoveWithCamera, "Move With the Camera");
            Text.Add(eLang.toolStripMenuItemMoveToZero, "Set the pos 0");
            Text.Add(eLang.toolStripMenuItemSetRotZero, "Set the rot 0");
            Text.Add(eLang.SaveAllExcludeCheckBox, "Not included with Save All");
            Text.Add(eLang.OrientationControlAutoSize, "Auto Size");
            Text.Add(eLang.toolStripMenuItemLitType6ToCamera, "Type 6 to Camera");
            Text.Add(eLang.LitType6CameraTitle, "Type 6 to Camera");
            Text.Add(eLang.LitType6CameraHint, "Checked spot lights (LIT type 6) are placed on the camera in Show In Game: they follow its position and direction, like seen from Leon. Uncheck to put a light back.");
            Text.Add(eLang.LitType6CameraEmpty, "There is no LIT light of type 6 in the open LIT file.");
            Text.Add(eLang.LitType6CameraItemFormat, "Group {0} - Light {1} (ID {2})");


            // New formats (SHD / BLK) property grid texts
            SetAttributeText(aLang.NF_Cat_Raw, "Raw data");
            SetAttributeText(aLang.NF_Cat_Position, "Position (X, Y, Z)");
            SetAttributeText(aLang.NF_Cat_Angle, "Angle (X, Y, Z) radians");
            SetAttributeText(aLang.NF_Cat_Scale, "Scale (X, Y, Z)");
            SetAttributeText(aLang.NF_Cat_Model, "Model");
            SetAttributeText(aLang.NF_Cat_BlockInfo, "Block");
            SetAttributeText(aLang.NF_Cat_AreaInfo, "Area");
            SetAttributeText(aLang.NF_Cat_Volume, "Area volume");
            SetAttributeText(aLang.NF_Cat_ShapeQuad, "Shape - XZ quad (Type 1)");
            SetAttributeText(aLang.NF_Cat_ShapeCyl, "Shape - cylinder (Type 2)");
            SetAttributeText(aLang.NF_SHD_Line_Name, "Line (Byte[72])");
            SetAttributeText(aLang.NF_SHD_Line_Desc, "The whole 0x48-byte entry as hex. Pos 0x00, Ang 0x0C, Scale 0x18, ModelIndex 0x24, TplFileId 0x25, FixedFF 0x26, SmxId 0x27, unused 0x28..0x43, ObjectStatus 0x44.");
            SetAttributeText(aLang.NF_SHD_PositionX_Name, "Position.X (Float)");
            SetAttributeText(aLang.NF_SHD_PositionX_Desc, "Offset 0x00. World position in game units.");
            SetAttributeText(aLang.NF_SHD_PositionY_Name, "Position.Y (Float)");
            SetAttributeText(aLang.NF_SHD_PositionY_Desc, "Offset 0x04. World position in game units.");
            SetAttributeText(aLang.NF_SHD_PositionZ_Name, "Position.Z (Float)");
            SetAttributeText(aLang.NF_SHD_PositionZ_Desc, "Offset 0x08. World position in game units.");
            SetAttributeText(aLang.NF_SHD_AngleX_Name, "Angle.X (Float)");
            SetAttributeText(aLang.NF_SHD_AngleX_Desc, "Offset 0x0C. Rotation in radians (inferred from the engine convention).");
            SetAttributeText(aLang.NF_SHD_AngleY_Name, "Angle.Y (Float)");
            SetAttributeText(aLang.NF_SHD_AngleY_Desc, "Offset 0x10. Rotation in radians (inferred from the engine convention).");
            SetAttributeText(aLang.NF_SHD_AngleZ_Name, "Angle.Z (Float)");
            SetAttributeText(aLang.NF_SHD_AngleZ_Desc, "Offset 0x14. Rotation in radians (inferred from the engine convention).");
            SetAttributeText(aLang.NF_SHD_ScaleX_Name, "Scale.X (Float)");
            SetAttributeText(aLang.NF_SHD_ScaleX_Desc, "Offset 0x18. Object scale.");
            SetAttributeText(aLang.NF_SHD_ScaleY_Name, "Scale.Y (Float)");
            SetAttributeText(aLang.NF_SHD_ScaleY_Desc, "Offset 0x1C. Object scale.");
            SetAttributeText(aLang.NF_SHD_ScaleZ_Name, "Scale.Z (Float)");
            SetAttributeText(aLang.NF_SHD_ScaleZ_Desc, "Offset 0x20. Object scale.");
            SetAttributeText(aLang.NF_SHD_ModelIndex_Name, "ModelIndex (Byte)");
            SetAttributeText(aLang.NF_SHD_ModelIndex_Desc, "Offset 0x24. Index into the SHD model offset table. A model that fails to initialise shifts every following entry in the game.");
            SetAttributeText(aLang.NF_SHD_TplFileId_Name, "TplFileId (Byte)");
            SetAttributeText(aLang.NF_SHD_TplFileId_Desc, "Offset 0x25. Not read by ShdInit (SHD takes its textures from the CORE file).");
            SetAttributeText(aLang.NF_SHD_FixedFF_Name, "FixedFF (Byte)");
            SetAttributeText(aLang.NF_SHD_FixedFF_Desc, "Offset 0x26. Always FF in real files (patched to FF by the game when the header version is below 0x20 and the value is 0).");
            SetAttributeText(aLang.NF_SHD_SmxId_Name, "SmxId (Byte)");
            SetAttributeText(aLang.NF_SHD_SmxId_Desc, "Offset 0x27. Not read by ShdInit (SMD: WorkNo, matches an SMX record).");
            SetAttributeText(aLang.NF_SHD_ObjectStatus_Name, "ObjectStatus (UInt32)");
            SetAttributeText(aLang.Col_Cat_Vertices, "Vertices (game units)");
            SetAttributeText(aLang.Col_Preset_Name, "Face Type (Preset)");
            SetAttributeText(aLang.Col_Preset_Desc, "Ready-made face types that set the Blue / Green / Red flags together (Jump Down, Jump Over, Jump Across, Climb Up for SAT; water / fence for EAT). Shows Custom when the flags do not match a preset. Works with several faces selected.");
            SetAttributeText(aLang.Col_Cat_Flags, "Flags");
            SetAttributeText(aLang.Col_A_X_Name, "Vertex A.X (Float)");
            SetAttributeText(aLang.Col_A_Y_Name, "Vertex A.Y (Float)");
            SetAttributeText(aLang.Col_A_Z_Name, "Vertex A.Z (Float)");
            SetAttributeText(aLang.Col_VertexA_Desc, "Position of vertex A of the triangle in game units. The face side (blue / red) follows the stored normal; editing a vertex keeps the side. Use the Flip command to swap sides.");
            SetAttributeText(aLang.Col_B_X_Name, "Vertex B.X (Float)");
            SetAttributeText(aLang.Col_B_Y_Name, "Vertex B.Y (Float)");
            SetAttributeText(aLang.Col_B_Z_Name, "Vertex B.Z (Float)");
            SetAttributeText(aLang.Col_VertexB_Desc, "Position of vertex B of the triangle in game units. The face side (blue / red) follows the stored normal; editing a vertex keeps the side. Use the Flip command to swap sides.");
            SetAttributeText(aLang.Col_C_X_Name, "Vertex C.X (Float)");
            SetAttributeText(aLang.Col_C_Y_Name, "Vertex C.Y (Float)");
            SetAttributeText(aLang.Col_C_Z_Name, "Vertex C.Z (Float)");
            SetAttributeText(aLang.Col_VertexC_Desc, "Position of vertex C of the triangle in game units. The face side (blue / red) follows the stored normal; editing a vertex keeps the side. Use the Flip command to swap sides.");
            SetAttributeText(aLang.Col_Blue_Name, "Blue flags (Byte)");
            SetAttributeText(aLang.Col_Blue_Desc, "Status byte Blue. SAT: SAT_ATTR_NO_EFF_SET / HIDE / DOWN2 / FANCE / ROUTE_NOHIT. EAT: EAT_ATTR_SPECIAL / B02..B20 / NO_EFF_SET / EFF_BIT2. The list shows the combinations used by the game; any other value can be typed in Flags (Hex).");
            SetAttributeText(aLang.Col_Green_Name, "Green flags (Byte)");
            SetAttributeText(aLang.Col_Green_Desc, "Status byte Green. SAT: SAT_ATTR_ONLY_SEE_HIT / CLIFF / UP2 / DOWN / EM_NOHIT / SMALL_NOHIT. EAT: EAT_ATTR_G01..G20 / MIDDLE_NOHIT / EFF_BIT1. The list shows the combinations used by the game; any other value can be typed in Flags (Hex).");
            SetAttributeText(aLang.Col_Red_Name, "Red flags (Byte)");
            SetAttributeText(aLang.Col_Red_Desc, "Status byte Red. SAT: SAT_ATTR_FALL_FANCE / JUMPOVER / FALL / UP / PL_NOHIT / SEE_NOHIT. EAT: EAT_ATTR_R01..R20 / SMALL_NOHIT / EFF_BIT0. The list shows the combinations used by the game; any other value can be typed in Flags (Hex).");
            SetAttributeText(aLang.Col_Flags_Name, "Flags (Hex) Blue-Green-Red");
            SetAttributeText(aLang.Col_Flags_Desc, "The three status bytes in order Blue, Green, Red (same order as the Collision#BB-GG-RR# group name). The yellow byte (shared edges) is rebuilt automatically on save.");
            SetAttributeText(aLang.Col_Block_Name, "Block (Byte)");
            SetAttributeText(aLang.Col_Block_Desc, "Collision block this face belongs to. Files with magic 0x80 hold several blocks; normal files only have block 0.");
            SetAttributeText(aLang.NF_SHD_ObjectStatus_Desc, "Offset 0x44. Not read by ShdInit (SMD: 0x10 = shared BIN table, 0x40 = motion from the common table).");
            SetAttributeText(aLang.NF_BLKC_Line_Name, "Line (Byte[12])");
            SetAttributeText(aLang.NF_BLKC_Line_Desc, "The whole 0x0C-byte Connect entry as hex.");
            SetAttributeText(aLang.NF_BLKC_Flags_Name, "Flags (Byte)");
            SetAttributeText(aLang.NF_BLKC_Flags_Desc, "Offset 0x00. bit0 = managed: the block file st%x/r%03x_NN.dat is opened and commanded. Other bits unknown.");
            SetAttributeText(aLang.NF_BLKC_Unknown01_Name, "Unknown_01 (Byte[3])");
            SetAttributeText(aLang.NF_BLKC_Unknown01_Desc, "Offset 0x01. Never read by the game; keep as is.");
            SetAttributeText(aLang.NF_BLKC_Neighbors_Name, "Neighbors (Byte[8])");
            SetAttributeText(aLang.NF_BLKC_Neighbors_Desc, "Offset 0x04. Neighbour block numbers, FF = none. The relation is used symmetrically. Keep block numbers below 32.");
            SetAttributeText(aLang.NF_BLKA_Line_Name, "Line (Byte[20])");
            SetAttributeText(aLang.NF_BLKA_Line_Desc, "The whole 0x14-byte Area-info entry as hex.");
            SetAttributeText(aLang.NF_BLKA_Flags_Name, "Flags (Byte)");
            SetAttributeText(aLang.NF_BLKA_Flags_Desc, "Offset 0x00. bit0 = valid area.");
            SetAttributeText(aLang.NF_BLKA_BlockIndex_Name, "BlockIndex (Byte)");
            SetAttributeText(aLang.NF_BLKA_BlockIndex_Desc, "Offset 0x01. The centre block of this area (its primary set = this block + its neighbours).");
            SetAttributeText(aLang.NF_BLKA_Unknown02_Name, "Unknown_02 (Byte[2])");
            SetAttributeText(aLang.NF_BLKA_Unknown02_Desc, "Offset 0x02. Never read by the game; keep as is.");
            SetAttributeText(aLang.NF_BLKA_AddBlocks_Name, "AddBlocks (Byte[8])");
            SetAttributeText(aLang.NF_BLKA_AddBlocks_Desc, "Offset 0x04. Blocks added to the secondary set, FF = none.");
            SetAttributeText(aLang.NF_BLKA_RemoveBlocks_Name, "RemoveBlocks (Byte[8])");
            SetAttributeText(aLang.NF_BLKA_RemoveBlocks_Desc, "Offset 0x0C. Blocks removed from the secondary set, FF = none.");
            SetAttributeText(aLang.NF_BLKV_Line_Name, "Line (Byte[56])");
            SetAttributeText(aLang.NF_BLKV_Line_Desc, "The whole 0x38-byte Area-volume entry as hex (Link at 0x00 is a runtime pointer).");
            SetAttributeText(aLang.NF_BLKV_Type_Name, "Type (Byte)");
            SetAttributeText(aLang.NF_BLKV_Type_Desc, "Offset 0x05 (AREA_HIT_DATA.Type). 1 = XZ quad, 2 = cylinder, other = never hits.");
            SetAttributeText(aLang.NF_BLKV_Flags_Name, "Flags (Byte)");
            SetAttributeText(aLang.NF_BLKV_Flags_Desc, "Offset 0x34. bit0 = volume enabled.");
            SetAttributeText(aLang.NF_BLKV_AreaNo_Name, "AreaNo (Byte)");
            SetAttributeText(aLang.NF_BLKV_AreaNo_Desc, "Offset 0x36. Index into the Area-info table returned when the player is inside (signed in the engine: 80 and above act as none).");
            SetAttributeText(aLang.NF_BLKV_Priority_Name, "Priority (Byte)");
            SetAttributeText(aLang.NF_BLKV_Priority_Desc, "Offset 0x37. Layer 0-7; layer 7 is searched first, inside a layer the file order is kept.");
            SetAttributeText(aLang.NF_BLKV_Floor_Name, "Floor (Float)");
            SetAttributeText(aLang.NF_BLKV_Floor_Desc, "Offset 0x08. The hit test needs Floor <= player Y + 100.");
            SetAttributeText(aLang.NF_BLKV_Height_Name, "Height (Float)");
            SetAttributeText(aLang.NF_BLKV_Height_Desc, "Offset 0x0C. The hit test needs Floor + Height > player Y.");
            SetAttributeText(aLang.NF_BLKV_QuadX0_Name, "Corner 0 X (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX0_Desc, "Offset 0x14. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadZ0_Name, "Corner 0 Z (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ0_Desc, "Offset 0x18. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadX1_Name, "Corner 1 X (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX1_Desc, "Offset 0x1C. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadZ1_Name, "Corner 1 Z (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ1_Desc, "Offset 0x20. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadX2_Name, "Corner 2 X (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX2_Desc, "Offset 0x24. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadZ2_Name, "Corner 2 Z (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ2_Desc, "Offset 0x28. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadX3_Name, "Corner 3 X (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX3_Desc, "Offset 0x2C. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_QuadZ3_Name, "Corner 3 Z (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ3_Desc, "Offset 0x30. Type 1 only.");
            SetAttributeText(aLang.NF_BLKV_Radius_Name, "Radius (Float)");
            SetAttributeText(aLang.NF_BLKV_Radius_Desc, "Offset 0x10. Type 2 only (same bytes as Unknown_08 of a quad).");
            SetAttributeText(aLang.NF_BLKV_CenterX_Name, "Center X (Float)");
            SetAttributeText(aLang.NF_BLKV_CenterX_Desc, "Offset 0x14. Type 2 only (same bytes as quad corner 0 X).");
            SetAttributeText(aLang.NF_BLKV_CenterZ_Name, "Center Z (Float)");
            SetAttributeText(aLang.NF_BLKV_CenterZ_Desc, "Offset 0x18. Type 2 only (same bytes as quad corner 0 Z).");


            // New formats hex float names
            SetAttributeText(aLang.NF_SHD_PositionX_HexName, "Position.X [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_PositionY_HexName, "Position.Y [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_PositionZ_HexName, "Position.Z [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_AngleX_HexName, "Angle.X [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_AngleY_HexName, "Angle.Y [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_AngleZ_HexName, "Angle.Z [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_ScaleX_HexName, "Scale.X [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_ScaleY_HexName, "Scale.Y [Hex] (Float)");
            SetAttributeText(aLang.NF_SHD_ScaleZ_HexName, "Scale.Z [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_Floor_HexName, "Floor [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_Height_HexName, "Height [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX0_HexName, "Corner 0 X [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ0_HexName, "Corner 0 Z [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX1_HexName, "Corner 1 X [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ1_HexName, "Corner 1 Z [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX2_HexName, "Corner 2 X [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ2_HexName, "Corner 2 Z [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadX3_HexName, "Corner 3 X [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_QuadZ3_HexName, "Corner 3 Z [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_Radius_HexName, "Radius [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_CenterX_HexName, "Center X [Hex] (Float)");
            SetAttributeText(aLang.NF_BLKV_CenterZ_HexName, "Center Z [Hex] (Float)");

            //EMI type meanings
            Text.Add(eLang.EMIMeaningEmpty, "Empty / disabled");
            Text.Add(eLang.EMIMeaningWander, "Wander route point");
            Text.Add(eLang.EMIMeaningHide, "Hide / retreat point");
            Text.Add(eLang.EMIMeaningGoto, "Go-to pair point");
            Text.Add(eLang.EMIMeaningUnknown, "Unknown type");

            //SHD / BLK
            Text.Add(eLang.NodeSHD, "Static Object [SHD]");
            Text.Add(eLang.NodeSMD, "Map Objects [SMD]");
            Text.Add(eLang.toolStripMenuItemEditMapMode, "Switch Edit Map Mode");
            Text.Add(eLang.EditMapModeSwitchTitle, "Edit Map Mode");
            Text.Add(eLang.EditMapModeSwitchToEdit, "Switch to Edit Map Mode?\nAll open files will be closed (Select Room is not used in this mode).\n\nYes = Save All, then switch\nNo = switch without saving\nCancel = stay");
            Text.Add(eLang.EditMapModeSwitchToNormal, "Switch back to the normal mode?\nAll open files will be closed.\n\nYes = Save All, then switch\nNo = switch without saving\nCancel = stay");
            Text.Add(eLang.toolStripMenuItemOpenSMD, "Open Map Objects SMD File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveSMD, "Save Map Objects SMD File");
            Text.Add(eLang.toolStripMenuItemSaveAsSMD, "Save As Map Objects SMD File");
            Text.Add(eLang.toolStripMenuItemClearSMD, "Clear Map Objects SMD List");
            Text.Add(eLang.toolStripMenuItemHideSMD, "Hide Map Objects .SMD");
            Text.Add(eLang.menuMap, "Map");
            Text.Add(eLang.MapNew, "New Map...");
            Text.Add(eLang.MapAddShape, "Add Shape...");
            Text.Add(eLang.MapImportObj, "Import OBJ Model...");
            Text.Add(eLang.MapImportSmd, "Import From Another SMD...");
            Text.Add(eLang.MapExportAll, "Export Whole Map As OBJ...");
            Text.Add(eLang.MapExportSelected, "Export Selected As OBJ...");
            Text.Add(eLang.ModelEditor, "Edit Model (UV, Materials)...");
            Text.Add(eLang.MapPivot, "Set Pivot...");
            Text.Add(eLang.MapApply, "Apply Rotation And Scale");
            Text.Add(eLang.MapUnique, "Make Model Unique");
            Text.Add(eLang.MapSeparateMaterial, "Separate By Material");
            Text.Add(eLang.MapSeparateLoose, "Separate Loose Parts");
            Text.Add(eLang.MapJoin, "Join Selected");
            Text.Add(eLang.MapCollision, "Make Collision...");
            Text.Add(eLang.MapTextures, "Textures (PACK)...");
            Text.Add(eLang.MapCheckMenu, "Check Map");
            Text.Add(eLang.MapCleanMenu, "Clean Map");
            Text.Add(eLang.MapCreate, "Create");
            Text.Add(eLang.MapAdd, "Add");
            Text.Add(eLang.MapImport, "Import");
            Text.Add(eLang.MapSet, "Set");
            Text.Add(eLang.MapRoom, "Room");
            Text.Add(eLang.MapKeepScripted, "Keep Objects The Game Moves");
            Text.Add(eLang.MapWithFloor, "Add A Floor");
            Text.Add(eLang.MapFloorSize, "Floor Size (Meters)");
            Text.Add(eLang.MapNewNote, "The new map is empty. If this room of the game has doors, chests or other objects that its program moves (Type 09 and 0D), it crashes without them: open its own SMD first and then choose New Map again.");
            Text.Add(eLang.MapNewKeepNote, "Keep: everything else is removed from the open map, one Ctrl+Z brings it back. Off: an empty map beside the open one.");
            Text.Add(eLang.MapErrorRoom, "The room is written like r303.");
            Text.Add(eLang.MapShapeKind, "Shape");
            Text.Add(eLang.MapShapeFloor, "Floor");
            Text.Add(eLang.MapShapeWall, "Wall");
            Text.Add(eLang.MapShapeWallDoor, "Wall With Door");
            Text.Add(eLang.MapShapeBox, "Box");
            Text.Add(eLang.MapShapeRoom, "Room (Seen From Inside)");
            Text.Add(eLang.MapShapeStairs, "Stairs");
            Text.Add(eLang.MapShapeRamp, "Ramp");
            Text.Add(eLang.MapShapeCylinder, "Cylinder");
            Text.Add(eLang.MapWidth, "Width (Meters)");
            Text.Add(eLang.MapHeight, "Height (Meters)");
            Text.Add(eLang.MapDepth, "Depth (Meters)");
            Text.Add(eLang.MapSteps, "Steps / Sides / Squares");
            Text.Add(eLang.MapTile, "Texture Repeats Every (Meters)");
            Text.Add(eLang.MapWithCollision, "Collision Too (SAT, EAT)");
            Text.Add(eLang.MapShapeNote, "It is placed in front of the camera, on the ground. Leon is about 1.8 meters high. A floor needs some squares, the game lights a surface only at its points.");
            Text.Add(eLang.MapImportScale, "Game Units For 1 In The File");
            Text.Add(eLang.MapImportUpdate, "Update Objects With The Same Name");
            Text.Add(eLang.MapImportPivot, "Pivot At Each Object");
            Text.Add(eLang.MapImportNote, "100 = files exported here or by the SMD tools. 1000 = 1 in Blender is 1 meter. Objects named ...SMD_000#SMX_000#TYPE_08#BIN_000# go back into their line, all others are new. Textures of the MTL go into the pack.");
            Text.Add(eLang.MapImportDone, "New objects: {0}\nUpdated: {1}\nUnchanged: {2}");
            Text.Add(eLang.MapImportNoImages, "These images were not found, choose the texture in Edit Model:");
            Text.Add(eLang.MapImportWhich, "Objects (Empty = All)");
            Text.Add(eLang.MapImportToPack, "Copy Textures Into My Pack");
            Text.Add(eLang.MapImportSmdNote, "This file has {0} objects. Write their SMD numbers like 0, 4, 10-15. They become usual objects (Type 08, no SMX entry).");
            Text.Add(eLang.MapExportDone, "The OBJ, its MTL and the textures were saved.");
            Text.Add(eLang.MapPivotX, "X (Left - Right)");
            Text.Add(eLang.MapPivotY, "Y (Bottom - Top)");
            Text.Add(eLang.MapPivotZ, "Z (Back - Front)");
            Text.Add(eLang.MapPivotLow, "Lowest Side");
            Text.Add(eLang.MapPivotMiddle, "Middle");
            Text.Add(eLang.MapPivotHigh, "Highest Side");
            Text.Add(eLang.MapPivotTyped, "Position Below");
            Text.Add(eLang.MapPivotRoomX, "Position X");
            Text.Add(eLang.MapPivotRoomY, "Position Y");
            Text.Add(eLang.MapPivotRoomZ, "Position Z");
            Text.Add(eLang.MapPivotNote, "The object turns around its pivot. A door needs it at the hinge: X = a side, Y = lowest, Z = middle. The object does not move in the room.");
            Text.Add(eLang.MapApplyAsk, "The game moves one of these objects itself (Type 09 or 0D) and starts from its rotation. Apply anyway?");
            Text.Add(eLang.MapDeleteScripted, "Warning: the game moves one of these objects itself (Type 09 or 0D). The room crashes without it.");
            Text.Add(eLang.MapCollisionShape, "Shape");
            Text.Add(eLang.MapCollisionExact, "Exact");
            Text.Add(eLang.MapCollisionBox, "Box Around Each");
            Text.Add(eLang.MapCollisionSat, "SAT (Player, Enemies, Camera)");
            Text.Add(eLang.MapCollisionEat, "EAT (Bullets)");
            Text.Add(eLang.MapCollisionNote, "Use Box for detailed models, a room should have few collision faces. The flags of the new faces are 00-00-00 (solid).");
            Text.Add(eLang.MapCollisionDone, "New collision faces: {0}");
            Text.Add(eLang.MapSelectFirst, "Select one or more SMD objects first.");
            Text.Add(eLang.MapErrorNoFile, "Open an SMD or make a new map first.");
            Text.Add(eLang.MapErrorShared, "Object {0}: its model is in the shared SMD, not in this file.");
            Text.Add(eLang.MapErrorNoModel, "Object {0}: BIN {1} is not in this file or cannot be read.");
            Text.Add(eLang.MapErrorMotions, "This SMD has animations of its own. They can only be kept while models and textures stay as they are.");
            Text.Add(eLang.MapErrorDamaged, "A part of this SMD cannot be read. Its models are not changed, or that part would be lost.");
            Text.Add(eLang.MapErrorFixedModel, "This model has shape animations: only its UV, colors and materials can be changed.");
            Text.Add(eLang.MapErrorTooManyModels, "An SMD can have {0} models. This one has {1} and {2} more are needed. Clean Map removes unused ones.");
            Text.Add(eLang.MapErrorTooManyTextures, "A map can use {0} textures. Clean Map removes unused ones.");
            Text.Add(eLang.MapErrorOnePiece, "Object {0} has only one piece.");
            Text.Add(eLang.MapErrorJoinTwo, "Select two objects or more. They go into the one that was clicked last.");
            Text.Add(eLang.MapErrorScripted, "Object {0} is moved by the game (Type 09 or 0D) and cannot go into another one. Click it last to join the others into it.");
            Text.Add(eLang.MapErrorTooMuchCollision, "The collision file would have {0} faces, {1} is the limit. Use the box shape.");
            Text.Add(eLang.MapErrorNothingToImport, "There is no model in this file.");
            Text.Add(eLang.MapErrorObjLine, "Line {0} of the OBJ cannot be read: {1}");
            Text.Add(eLang.MapErrorImage, "{0} cannot be read as an image: {1}");
            Text.Add(eLang.MapErrorNumbers, "Write the numbers like 0, 4, 10-15.");
            Text.Add(eLang.MapErrorOtherPack, "{0}.pack is open and has changes, but this map uses {1}.pack. Save the open one first (Map > Textures).");
            Text.Add(eLang.MapErrorPackRead, "{0} cannot be read: {1}");
            Text.Add(eLang.MapErrorPackMissing, "{0} was not found in BIO4\\ImagePackHD of the game folder. Open it in Map > Textures.");
            Text.Add(eLang.MapCheckOk, "No problems were found.");
            Text.Add(eLang.MapCheck_Damaged, "A part of the file cannot be read.");
            Text.Add(eLang.MapCheck_NoModel, "SMD {0}: BIN {1} does not exist.");
            Text.Add(eLang.MapCheck_SmxFF, "SMD {0}: SMX ID is FF, the game does not make this object.");
            Text.Add(eLang.MapCheck_SmxRange, "SMD {0}: SMX ID {1} is too high, the last is 249.");
            Text.Add(eLang.MapCheck_Number, "SMD {0}: position, angle or scale is not a number.");
            Text.Add(eLang.MapCheck_Scale, "SMD {0}: a scale is 0.");
            Text.Add(eLang.MapCheck_ModelRead, "BIN {0} cannot be read.");
            Text.Add(eLang.MapCheck_Empty, "BIN {0} has no triangles.");
            Text.Add(eLang.MapCheck_Many, "BIN {0} has {1} triangles, more than {2} often crashes. Separate it.");
            Text.Add(eLang.MapCheck_Vertex, "BIN {0} has a point that is not a number.");
            Text.Add(eLang.MapCheck_NoTexture, "BIN {0} uses texture {1}, but the map has only {2}.");
            Text.Add(eLang.MapCheck_NoImage, "BIN {0}: image {1} was not found in the pack.");
            Text.Add(eLang.MapCheck_More, "... and {0} more.");
            Text.Add(eLang.MapCleanDone, "Removed models: {0}\nRemoved textures: {1}\nNothing looks different. The images stay in the pack.");
            Text.Add(eLang.MapTextureChoose, "Choose A Texture");
            Text.Add(eLang.MapTextureUse, "Use");
            Text.Add(eLang.MapTextureAdd, "Add...");
            Text.Add(eLang.MapTextureReplace, "Replace...");
            Text.Add(eLang.MapTextureExport, "Export...");
            Text.Add(eLang.MapTextureSavePack, "Save Pack");
            Text.Add(eLang.MapTextureSavePackAs, "Save As...");
            Text.Add(eLang.MapTextureOpenPack, "Open Pack...");
            Text.Add(eLang.MapTextureNoPack, "No pack is open.");
            Text.Add(eLang.MapTextureNotSaved, "(not saved yet)");
            Text.Add(eLang.MapTextureMissing, "Image not found");
            Text.Add(eLang.MapTextureUsers, "Used by {0} models");
            Text.Add(eLang.MapTextureNone, "First of the map");
            Text.Add(eLang.MapPackChanged, "The textures in {0} were changed. Save this file too?");
            Text.Add(eLang.MapPackNotSaved, "{0} was not saved: {1}");
            Text.Add(eLang.ModelMaterial, "Material");
            Text.Add(eLang.ModelTexture, "Texture...");
            Text.Add(eLang.ModelTransparent, "Transparent...");
            Text.Add(eLang.ModelOpaque, "Opaque");
            Text.Add(eLang.ModelBump, "Bump...");
            Text.Add(eLang.ModelNoBump, "No Bump");
            Text.Add(eLang.ModelUv, "UV");
            Text.Add(eLang.UvMoveU, "Move U");
            Text.Add(eLang.UvMoveV, "Move V");
            Text.Add(eLang.UvTurn, "Rotate (Degrees)");
            Text.Add(eLang.UvScaleU, "Scale U");
            Text.Add(eLang.UvScaleV, "Scale V");
            Text.Add(eLang.UvApply, "Apply");
            Text.Add(eLang.UvFlipU, "Flip U");
            Text.Add(eLang.UvFlipV, "Flip V");
            Text.Add(eLang.UvTurn90, "90");
            Text.Add(eLang.UvNew, "New UV");
            Text.Add(eLang.UvBox, "Box (Best For Walls)");
            Text.Add(eLang.UvFlat, "Flat, Along The Faces");
            Text.Add(eLang.UvTop, "From Above");
            Text.Add(eLang.UvFront, "From The Front");
            Text.Add(eLang.UvSide, "From The Side");
            Text.Add(eLang.UvCylinder, "Cylinder");
            Text.Add(eLang.UvProject, "Make UV");
            Text.Add(eLang.UvTile, "Repeat (Meters)");
            Text.Add(eLang.ModelColors, "Vertex Colors");
            Text.Add(eLang.ModelAlpha, "Alpha");
            Text.Add(eLang.ModelSetColor, "Color...");
            Text.Add(eLang.ModelNoColors, "Remove");
            Text.Add(eLang.ModelNormals, "Normals (Light)");
            Text.Add(eLang.ModelSmooth, "Smooth (Degrees)");
            Text.Add(eLang.ModelNewNormals, "New Normals");
            Text.Add(eLang.ModelFlip, "Flip Faces");
            Text.Add(eLang.ModelSelection, "Selected Triangles");
            Text.Add(eLang.ModelToNewObject, "New Object");
            Text.Add(eLang.ModelDeleteFaces, "Delete");
            Text.Add(eLang.UvModeMove, "Move");
            Text.Add(eLang.UvModeTurn, "Rotate");
            Text.Add(eLang.UvModeScale, "Scale");
            Text.Add(eLang.UvModePan, "View");
            Text.Add(eLang.UvFit, "Fit");
            Text.Add(eLang.UvSelectAll, "All");
            Text.Add(eLang.UvSelectNone, "None");
            Text.Add(eLang.ModelInfo, "{0} triangles, {1} materials");
            Text.Add(eLang.ModelShared, "{0} objects use this model, a change shows on all of them (Map > Make Model Unique).");
            Text.Add(eLang.ModelSelected, "Selected: {0} of {1}");
            Text.Add(eLang.ModelTriangles, "{0} triangles");
            Text.Add(eLang.ModelUseOwnAlpha, "This texture has transparent pixels. Use them? (No = choose another image)");
            Text.Add(eLang.ModelSelectFirst, "Select triangles in the UV view first.");
            Text.Add(eLang.ModelNotAll, "The whole model is selected. Use the object itself for that.");
            Text.Add(eLang.NewFormatInvalidSMD, "This is not a valid SMD file.");
            Text.Add(eLang.DropExtractQuestion, "Extract {0} file(s) next to the original?");
            Text.Add(eLang.DropRepackQuestion, "Repack {0} file(s)?");
            Text.Add(eLang.DropNotSupported, "These files cannot be opened by dropping them here:\n{0}\n\nSupported: {1}");
            Text.Add(eLang.DropPresetAdded, "The preset \"{0}\" was added.");
            Text.Add(eLang.NodeBLKConnect, "Block Connect [BLK]");
            Text.Add(eLang.NodeBLKArea, "Block Area Info [BLK]");
            Text.Add(eLang.NodeBLKVolume, "Block Area Volume [BLK]");
            Text.Add(eLang.NewFormatNodeTextSHD, "SHD Object Internal Line ID {0} - Model {1}");
            Text.Add(eLang.NewFormatNodeTextBLKConnect, "BLK Block {0} ({1})");
            Text.Add(eLang.NewFormatNodeTextBLKArea, "BLK Area {0} - centre block {1}");
            Text.Add(eLang.NewFormatNodeTextBLKVolume, "BLK Volume {0} - Area {1}, Priority {2}, {3}");
            Text.Add(eLang.NewFormatManaged, "managed");
            Text.Add(eLang.NewFormatNotManaged, "not managed");
            Text.Add(eLang.NewFormatShapeQuad, "XZ quad");
            Text.Add(eLang.NewFormatShapeCylinder, "cylinder");
            Text.Add(eLang.NewFormatShapeOther, "unknown shape");
            Text.Add(eLang.NewFormatNoFileLoaded, "No {0} file is loaded.");
            Text.Add(eLang.toolStripMenuItemOpenSHD, "Open Static Objects SHD File (UHD)");
            Text.Add(eLang.toolStripMenuItemOpenBLK, "Open Block Areas BLK File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveSHD, "Save Static Objects SHD File");
            Text.Add(eLang.toolStripMenuItemSaveBLK, "Save Block Areas BLK File");
            Text.Add(eLang.toolStripMenuItemSaveAsSHD, "Save As Static Objects SHD File");
            Text.Add(eLang.toolStripMenuItemSaveAsBLK, "Save As Block Areas BLK File");
            Text.Add(eLang.toolStripMenuItemClearSHD, "Clear Static Objects SHD List");
            Text.Add(eLang.toolStripMenuItemClearBLK, "Clear Block Areas BLK List");
            Text.Add(eLang.toolStripMenuItemHideSHD, "Hide Static Objects .SHD");
            Text.Add(eLang.toolStripMenuItemHideBLK, "Hide Block Areas .BLK");
            Text.Add(eLang.AddNewSHD, "Add New Static Object SHD Object");
            Text.Add(eLang.NodeSAT, "Collision [SAT]");
            Text.Add(eLang.NodeEAT, "Projectile Collision [EAT]");
            Text.Add(eLang.CollisionNodeText, "{0} Face Internal Line ID {1} - Flags {2}");
            Text.Add(eLang.toolStripMenuItemOpenSAT, "Open Collision SAT File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveSAT, "Save Collision SAT File");
            Text.Add(eLang.toolStripMenuItemSaveAsSAT, "Save As Collision SAT File");
            Text.Add(eLang.toolStripMenuItemClearSAT, "Clear Collision SAT List");
            Text.Add(eLang.toolStripMenuItemHideSAT, "Hide Collision SAT .SAT");
            Text.Add(eLang.AddNewSAT, "Add New Collision SAT Wall (2 Faces)");
            Text.Add(eLang.toolStripMenuItemOpenEAT, "Open Projectile Collision EAT File (UHD)");
            Text.Add(eLang.toolStripMenuItemSaveEAT, "Save Projectile Collision EAT File");
            Text.Add(eLang.toolStripMenuItemSaveAsEAT, "Save As Projectile Collision EAT File");
            Text.Add(eLang.toolStripMenuItemClearEAT, "Clear Projectile Collision EAT List");
            Text.Add(eLang.toolStripMenuItemHideEAT, "Hide Projectile Collision EAT .EAT");
            Text.Add(eLang.AddNewEAT, "Add New Projectile Collision EAT Wall (2 Faces)");
            Text.Add(eLang.toolStripMenuItemCollisionOptions, "Collision Options");
            Text.Add(eLang.toolStripMenuItemCollisionShowOrientation, "Show Face Orientation (Blue / Red)");
            Text.Add(eLang.toolStripMenuItemCollisionFlip, "Flip Selected Collision Faces (Blue <-> Red)");
            Text.Add(eLang.toolStripMenuItemCollisionWeld, "Connect Selected Collision Faces (Close Gaps)");
            Text.Add(eLang.CollisionNoFaceSelected, "Select one or more SAT / EAT faces first.");
            Text.Add(eLang.CollisionWeldDone, "Connected {0} vertices across {1} selected faces.");
            Text.Add(eLang.MoveMode_Collision_PositionAndRotation, "Collision Face: Square and Vertical = Position; Horizontal 123 = Rotation XYZ around the face center;");
            Text.Add(eLang.MoveMode_Collision_Scale, "Collision Face: Vertical = Scale All; Horizontal [123] = Scale XYZ around the face center;");
            Text.Add(eLang.AddNewBLKConnect, "Add New Block Connect BLK Object");
            Text.Add(eLang.AddNewBLKArea, "Add New Block Area BLK Object");
            Text.Add(eLang.AddNewBLKVolume, "Add New Block Volume BLK Object");

            Text.Add(eLang.SaveNothing, "The list is empty, there is nothing to save.");
            Text.Add(eLang.SaveFailed, "Could not save {0}. The previous file was not changed.");
            Text.Add(eLang.SaveAllIncomplete, "{0} file(s) NOT saved");
            Text.Add(eLang.toolStripMenuItemSaveAsAVL, "Save As AEV Lock Key AVL File");
            Text.Add(eLang.toolStripMenuItemSaveAsSMX, "Save As Room Material SMX File");
            Text.Add(eLang.toolStripMenuItemSaveAsCAM, "Save As Camera CAM File");
            Text.Add(eLang.toolStripMenuItemSaveAsRTP, "Save As Enemy Routes RTP File");

            // Presets (PresetManagerForm, PresetEditForm, PresetService)
            Text.Add(eLang.toolStripMenuItemPresets, "Presets");
            Text.Add(eLang.toolStripMenuItemSavePreset, "Save Selected as Preset");
            Text.Add(eLang.PresetNothingSelected, "Select one or more objects first. Presets can hold: {0}.");
            Text.Add(eLang.PresetWindowTitle, "Presets");
            Text.Add(eLang.PresetWindowSubtitle, "Ready-made objects you can add to any room.");
            Text.Add(eLang.PresetSearch, "Search");
            Text.Add(eLang.PresetTypeAll, "All");
            Text.Add(eLang.PresetTypeESL, "Enemies");
            Text.Add(eLang.PresetTypeETS, "Etc Models");
            Text.Add(eLang.PresetTypeITA, "Items");
            Text.Add(eLang.PresetTypeAEV, "Events");
            Text.Add(eLang.PresetTypeAVL, "Event Locks");
            Text.Add(eLang.PresetTypeDSE, "Door Sounds");
            Text.Add(eLang.PresetTypeFSE, "Floor Sounds");
            Text.Add(eLang.PresetTypeESE, "Environment Sounds");
            Text.Add(eLang.PresetTypeSAR, "Light Triggers");
            Text.Add(eLang.PresetTypeEAR, "Effect Triggers");
            Text.Add(eLang.PresetTypeEMI, "Interaction Points");
            Text.Add(eLang.PresetTypeLIT, "Lights");
            Text.Add(eLang.PresetTypeOSD, "Discard Items");
            Text.Add(eLang.AnmCheck_Coordinate, "Every position, angle and swing value has to be between -100000 and 100000.");
            Text.Add(eLang.AnmCheck_NoId, "The Animation ID must not be 0.");
            Text.Add(eLang.AnmCheck_DuplicateId, "Animation ID {0} is used twice.");
            Text.Add(eLang.AnmCheck_Model, "The SMD model has to be 0 to 249, the target ROOT or FIRST_CHILD.");
            Text.Add(eLang.AnmCheck_Duration, "The duration has to be 1 to 36000 ticks.");
            Text.Add(eLang.AnmCheck_Internal, "The internal bytes of the record are not valid.");
            Text.Add(eLang.AnmCheck_Loop, "Loop: count 0 to 65535, delay 0 to 36000.");
            Text.Add(eLang.AnmCheck_Curve, "Curve strength has to be 0 to 16, ramp durations 0 to 36000.");
            Text.Add(eLang.AnmCheck_LoopStart, "Loop From has to be an animation of this Next chain and needs a loop mode.");
            Text.Add(eLang.AnmCheck_Ramp, "Ramps need one plain MOVE record: no Next, Parallel or Loop From, Smooth off, Speed Curve LEGACY.");
            Text.Add(eLang.AnmCheck_SwingPeriod, "An axis that swings needs a period of 1 to 36000 ticks.");
            Text.Add(eLang.AnmCheck_Links, "Next or Parallel names an animation that does not exist, or runs in a circle.");
            Text.Add(eLang.AnmCheck_LinkedModel, "Linked animations need the same SMD model and target.");
            Text.Add(eLang.AnmCheck_FirstOnly, "Start pose, loop, ramps, Remember and attachments belong only in the first record. ANM {0} has some.");
            Text.Add(eLang.AnmCheck_ParallelNext, "A parallel animation must not have a Next Animation.");
            Text.Add(eLang.AnmCheck_Total, "The whole sequence is longer than 36000 ticks.");
            Text.Add(eLang.AnmCheck_Attachment, "The list of attached AEV / ITA is not valid.");
            Text.Add(eLang.AnmCheck_AttachmentTwice, "Index {0} is attached twice, or to two animations in a different way.");
            Text.Add(eLang.AnmCheck_TooMany, "An ANM file holds at most {0} animations.");
            Text.Add(eLang.AnmSavedWithProblem, "The ANM file was saved, but the game will refuse all of it:\n\n{0}");
            Text.Add(eLang.AnmNotSupported, "This is not a current ANM6 file. The game does not read the older ones either: convert it with the ANM Tool of Player7z.");
            Text.Add(eLang.toolStripMenuItemNewANM, "New SMD Animations ANM File (Player7z)");
            Text.Add(eLang.toolStripMenuItemOpenANM, "Open SMD Animations ANM File (Player7z)");
            Text.Add(eLang.toolStripMenuItemSaveANM, "Save SMD Animations ANM File");
            Text.Add(eLang.toolStripMenuItemSaveAsANM, "Save As SMD Animations ANM File");
            Text.Add(eLang.toolStripMenuItemClearANM, "Clear SMD Animations ANM List");
            Text.Add(eLang.toolStripMenuItemHideANM, "Hide SMD Animations .ANM");
            Text.Add(eLang.toolStripMenuItemPlayAnm, "Play SMD Animation (ANM)");
            Text.Add(eLang.PartMode, "Edit Parts");
            Text.Add(eLang.PartPiece, "Piece");
            Text.Add(eLang.PartSurface, "Surface");
            Text.Add(eLang.PartTexture, "Same Texture");
            Text.Add(eLang.PartFace, "Face");
            Text.Add(eLang.PartBox, "Box");
            Text.Add(eLang.PartThrough, "Through");
            Text.Add(eLang.PartStretch, "Stretch");
            Text.Add(eLang.PartCopy, "Copy");
            Text.Add(eLang.PartSeparate, "Separate");
            Text.Add(eLang.PartDelete, "Delete");
            Text.Add(eLang.PartClear, "Clear");
            Text.Add(eLang.PartHint, "Click a part of a model, or draw a box around it. Ctrl adds.");
            Text.Add(eLang.PartCount, "{0} faces");
            Text.Add(eLang.PartNothing, "Choose a part first: click it in the 3D view, or draw a box around it.");
            Text.Add(eLang.ShortcutName_EditParts, "Edit Parts (SMD)");
            Text.Add(eLang.toolStripMenuItemEnemyEffectStage, "EFF Enemy Moment");
            Text.Add(eLang.EnemyEffectAlive, "Always");
            Text.Add(eLang.EnemyEffectAttack, "Attack");
            Text.Add(eLang.EnemyEffectDamage, "Damage");
            Text.Add(eLang.EnemyEffectDeath, "Death");
            Text.Add(eLang.toolStripMenuItemLitScreenFilter, "Show Blur, Focus And Contrast");
            Text.Add(eLang.WelcomeWizardDescLitScreen, "With Show In Game: the screen filters of the light group, like the game. Needs a good graphics card.");
            Text.Add(eLang.EnemyEffectsNeedModels, "The effects hang on the bones of the game models. Load the enemies from EmXX.udas now?");
            Text.Add(eLang.EnemyEffectsNeedFolder, "The effects are in BIO4\\Em of the game. Set the RE4 UHD folder in the Options first.");
            Text.Add(eLang.EnemyEffectsNeedCore, "BIO4\\Etc\\Core.udas was not found or cannot be read. The fire of the enemies uses textures of the core EFF, so it will not be seen.");
            Text.Add(eLang.CollisionShowCorners, "Show Corners Of Selected Faces");
            Text.Add(eLang.CollisionSnapCorners, "Snap Corners To Other Corners");
            Text.Add(eLang.CollisionMoveConnected, "Move Connected Corners Together");
            Text.Add(eLang.CollisionCornerNearest, "Move Chosen Corners To The Nearest");
            Text.Add(eLang.CollisionChooseCorner, "Select a SAT / EAT face and click one of its corners first (Ctrl adds more corners).");
            Text.Add(eLang.CollisionCornerNothingNear, "These corners are already on the nearest corner, or there is no other face.");
            Text.Add(eLang.MapOpenAnother, "Open Another Map...");
            Text.Add(eLang.MapCopyTo, "Copy To Another Map...");
            Text.Add(eLang.MapMoveTo, "Move To Another Map...");
            Text.Add(eLang.MapCopy, "Copy");
            Text.Add(eLang.MapMove, "Move");
            Text.Add(eLang.MapTarget, "Into Map");
            Text.Add(eLang.MapNameEmpty, "(empty)");
            Text.Add(eLang.MapSendNote, "Objects: {0}. Model and textures go with them and get the next free numbers of the other map. Their SMX ID becomes 254 (no SMX entry). Saving that map writes its SMD and PACK.");
            Text.Add(eLang.MapSendDone, "{0} objects are now in {1}, at the same position.\nNew images in the pack: {2}\nSMX ID: 254");
            Text.Add(eLang.MapSendNoOther, "Only one map is open. Choose the SMD of the map that gets the objects.");
            Text.Add(eLang.MapErrorMoveScripted, "Object {0} is moved by the game (Type 09 or 0D), its room crashes without it. Copy it instead.");
            Text.Add(eLang.MapOpenHow, "{0} is open. Open this map beside it?\n\nYes = beside it\nNo = replace it");
            Text.Add(eLang.MapCloseAsk, "Save {0} before it is closed?");
            Text.Add(eLang.toolStripMenuItemCamView, "Camera View Of The Selected CAM");
            Text.Add(eLang.toolStripMenuItemPlayCam, "Play The Selected Camera Animation");
            Text.Add(eLang.ShortcutName_SnapCam, "Snap selected CAM positions or directions");
            Text.Add(eLang.ShortcutName_PlayCam, "Play the animation of the selected CAM (Type 6)");
            Text.Add(eLang.TreeMenuCheckCam, "Check CAM File");
            Text.Add(eLang.TreeMenuCamPositions, "Move Camera Positions Only");
            Text.Add(eLang.TreeMenuCamTargets, "Move Camera Targets (Directions) Only");
            Text.Add(eLang.toolStripMenuItemEffPlayback, "Playback (Delay, Life Time And Movement)");
            Text.Add(eLang.CamBarView, "CAM View");
            Text.Add(eLang.CamBarPlay, "Play CAM");
            Text.Add(eLang.CamPlayNeeds, "Select a CAM of Type 6 with 2 keyframes or more. Only Type 6 is an animation.");
            Text.Add(eLang.CamViewNeeds, "Select a CAM first.");
            Text.Add(eLang.CamCheckOk, "No problems were found.");
            Text.Add(eLang.CamCheck_NoCamera, "the zone has no camera");
            Text.Add(eLang.CamCheck_NotActive, "Active is 0, the zone is off until a script turns it on");
            Text.Add(eLang.CamCheck_EventAlone, "Event Only is on, so the other walk-in flags do nothing");
            Text.Add(eLang.CamCheck_NoTrigger, "no flag starts it, use Normal, Battle or Event Only");
            Text.Add(eLang.CamCheck_NoCharacter, "Characters is 0, nobody can start it");
            Text.Add(eLang.CamCheck_Points, "the zone needs 3 corners or more");
            Text.Add(eLang.CamCheck_CornerOrder, "the corners go round the wrong way, set Corner Order Fits to True");
            Text.Add(eLang.CamCheck_Height, "Height must be above 0");
            Text.Add(eLang.CamCheck_SameId, "another camera also has ID {0}, events play the first one");
            Text.Add(eLang.CamCheck_Type, "the camera type must be 0 to 8");
            Text.Add(eLang.CamCheck_NoKeyframes, "the camera has no keyframes");
            Text.Add(eLang.CamCheck_ShoulderKeys, "Type 8 needs 24 keyframes, it has {0}");
            Text.Add(eLang.CamCheck_RailKeys, "this type can have {0} keyframes at most");
            Text.Add(eLang.CamCheck_Speed, "Speed must begin with 0 and go up");
            Text.Add(eLang.CamCheck_Fov, "keyframe {0}: FOV must be between 0 and 180");
            Text.Add(eLang.CamCheck_SameTarget, "keyframe {0}: Position and Target are the same point");
            Text.Add(eLang.NodeANM, "SMD Animations (ANM)");
            Text.Add(eLang.AddNewANM, "Add New ANM Object");
            Text.Add(eLang.PresetTypeANM, "SMD Animation (ANM)");
            Text.Add(eLang.PresetTypeSLD, "Sliding System");
            Text.Add(eLang.PresetTypeEFF, "Effects");
            Text.Add(eLang.PresetTypeCAM, "Cameras");
            Text.Add(eLang.PresetTypeRTP, "Enemy Routes");
            Text.Add(eLang.PresetTypeSMX, "Room Materials");
            Text.Add(eLang.PresetTypeSAT, "Collision");
            Text.Add(eLang.PresetTypeEAT, "Projectile Collision");
            Text.Add(eLang.PresetEmpty, "No presets yet.\n\nSelect objects in the editor, then press Save Selection as Preset.");
            Text.Add(eLang.PresetNothingFound, "No preset matches.");
            Text.Add(eLang.PresetNoDescription, "No description.");
            Text.Add(eLang.PresetPlace, "Place added objects");
            Text.Add(eLang.PresetPlaceCamera, "In front of the camera");
            Text.Add(eLang.PresetPlaceSaved, "At the saved position");
            Text.Add(eLang.PresetButtonAdd, "Add to Room");
            Text.Add(eLang.PresetButtonReplace, "Replace Selected Objects ({0})");
            Text.Add(eLang.PresetKeepPosition, "Keep their position when replacing");
            Text.Add(eLang.PresetButtonEdit, "Edit");
            Text.Add(eLang.PresetButtonExport, "Export");
            Text.Add(eLang.PresetButtonDelete, "Delete");
            Text.Add(eLang.PresetButtonSaveSelection, "Save Selection as Preset ({0})");
            Text.Add(eLang.PresetButtonImport, "Import");
            Text.Add(eLang.PresetButtonClose, "Close");
            Text.Add(eLang.PresetSaveTitle, "Save Preset");
            Text.Add(eLang.PresetEditTitle, "Edit Preset");
            Text.Add(eLang.PresetFieldName, "Name");
            Text.Add(eLang.PresetFieldDescription, "Description (optional)");
            Text.Add(eLang.PresetFieldAuthor, "Author (optional)");
            Text.Add(eLang.PresetButtonSave, "Save");
            Text.Add(eLang.PresetButtonCancel, "Cancel");
            Text.Add(eLang.PresetErrorNameRequired, "Enter a name.");
            Text.Add(eLang.PresetErrorNameTaken, "Another preset already has this name.");
            Text.Add(eLang.PresetDeleteQuestion, "Delete the preset \"{0}\"? This cannot be undone.");
            Text.Add(eLang.PresetFileFilter, "Preset Files");
            Text.Add(eLang.PresetImportFailed, "These files are not valid presets:");
            Text.Add(eLang.PresetPartlyDone, "Some objects of this preset were skipped:");
            Text.Add(eLang.PresetNotDone, "The preset could not be used:");
            Text.Add(eLang.PresetProblemUnsupported, "this file type is not supported by presets.");
            Text.Add(eLang.PresetProblemNotLoaded, "file is not open");
            Text.Add(eLang.PresetProblemVersion, "saved from a {0} file, but the open file is {1}.");
            Text.Add(eLang.PresetProblemLimit, "the file is full.");
            Text.Add(eLang.PresetProblemDamaged, "the saved data does not fit this file.");
            Text.Add(eLang.PresetProblemNoEnemySlot, "there is no unused enemy slot in the ESL file.");

            /*

 

            */

        }
    }
}
