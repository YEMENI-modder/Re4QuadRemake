using System.Collections.Generic;

namespace Re4QuadExtremeEditor.src
{
    // Field help generated from Player7z's documents
    public static class Player7zHelp
    {
        public static readonly Dictionary<string, string> Fields = new Dictionary<string, string>
        {
            { "0DLock3.HH", "HH - KIND / CHAIN WEAPON MODE - offset 5C\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nTwo bytes in LOK3. The first chooses LOCK or CHAIN. The second chooses the\r\nchain weapon policy.\r\n\r\nValues:\r\n0000 = LOCK; 0100 = CHAIN with native weapon breaks; 0101 = CHAIN using HP for\r\naccepted weapon events. LOCK requires second byte 00.\r\n\r\nPractical example:\r\nHH=0101: kicks and accepted weapon events share section HP. RN alone does not\r\nenable weapon HP." },
            { "0DLock3.HK", "HK - TARGET ETS No - offset 5E\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nSelect the placed native door or gate. This is its ETS No/instance, not the\r\nmodel ID and not the row ordinal.\r\n\r\nValues:\r\nWORD 0..63:0000 through 3F00. FFFF = area selection for LOCK only.\r\n\r\nPractical example:\r\nHK=1600 targets r103 ETS No 16. HK=0E00 targets r11e gate No 0E, whose model\r\nis 09. Area selection requires exactly one native door origin inside the AEV." },
            { "0DLock3.HL", "HL - MODEL ID - offset 60\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nSelect the BIN/TPL pair. Model choice and strength are independent.\r\n\r\nValues:\r\nWORD 0..63:0000 through 3F00.\r\n\r\nPractical example:\r\nHL=0100 on LOCK reads Models/lock01.bin and lock01.tpl. HH=CHAIN uses\r\nChains/chainXX instead. Chain models require a root plus three section parts,\r\nat least four native parts." },
            { "0DLock3.HM", "HM - LOCK FACE / TOP CHAIN HP - offset 62\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nLOCK chooses a door-local face. LOK3 CHAIN uses this WORD for the top section\r\nHP.\r\n\r\nValues:\r\nLOCK: 0000 = RIGHT; 0100 = LEFT.\r\nCHAIN: 0000 = inherit RN; 1..1000 custom HP.\r\n\r\nPractical example:\r\nHM=0200 on CHAIN gives top 2 HP. HM=0100 on LOCK selects LEFT. These meanings\r\ndepend on HH." },
            { "0DLock3.HN", "HN - LOCK PRESET / MIDDLE CHAIN HP - offset 64\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nLOCK chooses its native strength preset when RN is zero. LOK3 CHAIN uses this\r\nWORD for middle-section HP.\r\n\r\nValues:\r\nLOCK: 0000 = WEAK; 0100 = ROBUST.\r\nCHAIN: 0000 = inherit RN; 1..1000 custom HP.\r\n\r\nPractical example:\r\nHN=0400 on CHAIN gives middle 4 HP. Positive LOCK RN overrides preset HP and\r\nuses robust native weapon rules." },
            { "0DLock3.HR", "HR - CREATION TIMING - offset 66\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nChoose room-entry creation or creation through this AEV activation.\r\n\r\nValues:\r\n0000 = AUTO; 0100 = TRIGGER.\r\n\r\nPractical example:\r\nUse AUTO with Activation 00. Use TRIGGER with repeatable CHECK08 or one-use\r\nTOUCH81/CHECK89. Successful triggered creation is remembered." },
            { "0DLock3.RH", "RH - COMMAND - offset 68\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nCreate/attach the configured restraint.\r\n\r\nValues:\r\n0100 = ATTACH. Other values are unsupported.\r\n\r\nPractical example:\r\nRH=0100 is required for both LOCK and CHAIN. Repeating it does not refill HP.\r\nType 0D and a supported TM signature are also required." },
            { "0DLock3.RJ", "RJ - PITCH / ROTATION X - offset 6A\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nAdd a rotation around the local X axis at the attachment pivot.\r\n\r\nValues:\r\nSigned WORD milliradians. Numeric 1000 is 1 radian. Zero keeps the native\r\norientation.\r\n\r\nPractical example:\r\nRJ=5E01 stores+350 =+0.35 radians. RJ=F401 stores+0.5 radians." },
            { "0DLock3.RK", "RK - YAW / ROTATION Y - offset 6C\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nAdd a rotation around the local Y axis. Bullet cubes follow the same relative\r\ntransform.\r\n\r\nValues:\r\nSigned WORD milliradians, zero for no adjustment.\r\n\r\nPractical example:\r\nRK=F401 means+0.5 radians. RK=7805 means+1.4; 88FA means-1.4. Position offsets\r\nindependently follow door axes." },
            { "0DLock3.RL", "RL - ROLL / ROTATION Z - offset 6E\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nAdd a rotation around the local Z axis.\r\n\r\nValues:\r\nSigned WORD milliradians, zero for no adjustment.\r\n\r\nPractical example:\r\nRL=A2FE stores-350 =-0.35 radians. Native knife/contact regions enclose the\r\ntransformed object; bullets use its rotated cube." },
            { "0DLock3.RM", "RM - UNIFORM SCALE - offset 70\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nScale the intact model and hit regions. LOK3 chain metal-fragment emitters\r\nalso follow this setting.\r\n\r\nValues:\r\nWORD 0000 = native 1.0; otherwise numeric 1..10000 in thousandths.\r\n\r\nPractical example:\r\nF401=0.5x; E803=1.0x; E204=1.25x; DC05=1.5x; 1027=10x. Thousandths fit\r\nfractional scale in a two-byte field; numeric 1001 means 1.001x. Supporting\r\nwood/dust/sparks stay native." },
            { "0DLock3.RN", "RN - SHARED STARTING HP - offset 72\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nChoose padlock HP or the default HP for each chain section.\r\n\r\nValues:\r\nWORD 0000 = native default; 1..1000 custom HP. Chains default to 2 per section\r\nwhen no override exists.\r\n\r\nPractical example:\r\nRN=0600 means 6 HP. LOK3 HM/HN/RQ override top/middle/bottom. HH=0101 enables\r\nweapon HP. Partial HP is not saved; unbroken sections restore configured HP." },
            { "0DLock3.RP", "RP - KICK WEAR / RESERVED - offset 74\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nThe low byte controls padlock kick wear. The high byte is reserved.\r\n\r\nValues:\r\n0000 = cosmetic kick. 0100 = wear capped at 1 HP.\r\n\r\nPractical example:\r\nRP=0100 lets kicks weaken a padlock; a final weapon hit still breaks it.\r\nChains always keep their native kick behavior." },
            { "0DLock3.RQ", "RQ - BOTTOM CHAIN HP - offset 76\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nLOK3 uses this WORD for bottom-section HP.\r\n\r\nValues:\r\nLOCK requires 0000. CHAIN:0000 inherit RN; 1..1000 override.\r\n\r\nPractical example:\r\nRQ=0600 gives bottom 6 HP. In split WORD boxes, RP=0100 and RQ=0600\r\nare entered as separate words." },
            { "0DLock3.TG", "TG - LOCAL X OFFSET - offset 78\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nShift the attachment along door-local X.\r\n\r\nValues:\r\n32-bit finite FLOAT; zero is no adjustment.\r\n\r\nPractical example:\r\nTG=0000C843 stores+400. These are FLOAT bytes, not a WORD/DWORD integer value." },
            { "0DLock3.TH", "TH - LOCAL Y OFFSET - offset 7C\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nShift the attachment height along door-local Y.\r\n\r\nValues:\r\n32-bit finite FLOAT; zero is no adjustment.\r\n\r\nPractical example:\r\nTH=00001643 stores+150. This is placement data, not a continuity byte. Type 0D\r\nhandles its own saved completion." },
            { "0DLock3.TJ", "TJ - LOCAL Z OFFSET - offset 80\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nShift along door-local Z. The lock follows the moving door.\r\n\r\nValues:\r\n32-bit finite FLOAT; zero is no adjustment. Offsets beyond+/-1000000 or\r\nnonfinite values are rejected.\r\n\r\nPractical example:\r\nTJ=0000C8C2 stores-100. Native pivots are LOCK(-1160, 1050, -80/+80) and\r\nCHAIN(-650, 1550, 30); adjustments are relative to them." },
            { "0DLock3.TK", "TK - RESERVED - offset 84\r\n------------------------------------------------------------------------\r\n\r\nValues:\r\n00000000. Sound cue assignments are fixed. See 04_Sounds_And_Effects.txt." },
            { "0DLock3.TL", "TL - OPTIONAL GUIDE ENABLE LINK - offset 88\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nUse the existing separate Guide patch to pass enable toggles to adjacent AEV\r\nrecords. This is different from physical metal chains.\r\n\r\nValues:\r\n00000000 normally. FB000000 leader; FF000000 continue; 00000000 end for the\r\nsupported existing Guide layout.\r\n\r\nPractical example:\r\nA CHECK leader with TL=FB000000 enables the adjacent disabled AUTO followers.\r\nTheir TL values are FF000000 and 00000000. Requires the existing Guide patch;\r\nType 0D does not install it." },
            { "0DLock3.TM", "TM - LAYOUT SIGNATURE - offset 8C\r\n------------------------------------------------------------------------\r\n\r\nWhat it does:\r\nSelects the managed Type 0D LOK3 handler.\r\n\r\nValues:\r\n4C4F4B33 is the raw ASCII signature for LOK3.\r\n\r\nPractical example:\r\nUse the four bytes 4C 4F 4B 33, with RH=0100." },
            { "0DLock3.TN", "TN - RESERVED - offset 90\r\n------------------------------------------------------------------------\r\n\r\nValues:\r\n00000000. Sound cue assignments are fixed. See 04_Sounds_And_Effects.txt." },
            { "0DLock3.TP", "TP - RESERVED - offset 94\r\n------------------------------------------------------------------------\r\n\r\nValues:\r\n00000000. Sound cue assignments are fixed. See 04_Sounds_And_Effects.txt." },
            { "0DLock3.TQ", "TQ - RESERVED - offset 98\r\n------------------------------------------------------------------------\r\n\r\nValues:\r\n00000000. Sound cue assignments are fixed. See 04_Sounds_And_Effects.txt." },
            { "0DLock1.HH", "HH - OBJECT KIND - offset 5C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the restraint kind.\r\n\r\nValues: 0000 = LOCK. 0100 = CHAIN.\r\n\r\nExample: HH=0100 creates one set of three chain sections.\r\n\r\nLOCK uses the older padlock padlock system. CHAIN uses native sequential chain\r\nwear and section saves. New files should use 0000/0100; old HH=8100 remains\r\naccepted as a legacy LOCK only." },
            { "0DLock1.HK", "HK - TARGET ETS INSTANCE - offset 5E\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the placed door or gate.\r\n\r\nValues: 0000..3F00 = instance 0..63. FFFF = overlap selection for LOCK only.\r\n\r\nExample: HK=0E00 targets gate instance 0E in r11e.\r\n\r\nThis is the placed ETS instance Index, not its model ID. r11e gates have model\r\n09 but instance indices 0E and 0F. CHAIN requires an explicit instance; it\r\ndoes not use FFFF." },
            { "0DLock1.HL", "HL - MODEL ID - offset 60\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose its model file pair.\r\n\r\nValues: 0000..3F00 = model 00..3F.\r\n\r\nExample: HL=0000 selects lock00 for LOCK or chain00 for CHAIN.\r\n\r\nLOCK reads Models/lockXX.bin and .tpl. CHAIN reads Chains/chainXX.bin and\r\n.tpl. The supplied chain00 uses your corrected geometry and TPL bindings.\r\nChain models need at least four native parts: root plus three sections." },
            { "0DLock1.HM", "HM - PADLOCK FACE - offset 62\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the padlock face; chains use the whole gate.\r\n\r\nValues: LOCK: 0000 RIGHT, 0100 LEFT. CHAIN: 0000 required.\r\n\r\nExample: LOCK HM=0100 attaches to the LEFT face.\r\n\r\nThe directions are relative to the ETS door orientation. The native chain set\r\nspans the gate and reacts to kicks from both faces; it does not occupy a\r\npadlock LEFT/RIGHT slot. A second chain set on the same ETS is not supported\r\nin the legacy layout." },
            { "0DLock1.HN", "HN - PADLOCK DURABILITY PRESET - offset 64\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose native padlock durability when custom HP is zero.\r\n\r\nValues: LOCK: 0000 WEAK, 0100 ROBUST. CHAIN: keep 0000.\r\n\r\nExample: LOCK HN=0100 gives native ROBUST behavior when RN=0000.\r\n\r\nA positive RN overrides LOCK HP and uses ROBUST weapon rules. CHAIN ignores\r\nHN; its default is 2 HP for each section, with RN overriding kick strength." },
            { "0DLock1.HR", "HR - WHEN TO CREATE - offset 66\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose automatic creation or activation through this AEV.\r\n\r\nValues: 0000 AUTO. 0100 TRIGGER.\r\n\r\nExample: HR=0000 creates the enabled object on room entry.\r\n\r\nAUTO uses Activation=00. TRIGGER waits for its own TOUCH/CHECK. Successful\r\ncreation is remembered. An uncreated trigger adds no restraint; disabling an\r\nalready created controller does not remove its object." },
            { "0DLock1.RH", "RH - COMMAND - offset 68\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Attach the selected restraint.\r\n\r\nValues: 0100 = ATTACH.\r\n\r\nExample: RH=0100 is required on every LOK1 object definition.\r\n\r\nRepeating ATTACH does not reset HP or create duplicates. Other values do not\r\ndefine a managed object in this layout." },
            { "0DLock1.RJ", "RJ - ROTATION X / PITCH - offset 6A\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Tilt around the local X axis.\r\n\r\nValues: Signed 16-bit milliradians. 0000 = no adjustment.\r\n\r\nExample: RJ=F401 means +0.5 radians.\r\n\r\n1000 units = 1 radian. These are signed little-endian values: -0.35 radians is\r\nA2FE. Rotation is relative to the native attachment; it does not rotate the\r\nposition offset." },
            { "0DLock1.RK", "RK - ROTATION Y / YAW - offset 6C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Turn around the local Y axis.\r\n\r\nValues: Signed 16-bit milliradians. 0000 = no adjustment.\r\n\r\nExample: RK=7805 means +1.4 radians.\r\n\r\nRK=88FA means -1.4 radians. The supported numeric range is -32.768..+32.767\r\nradians. Use practical angles; the object can intersect nearby room geometry." },
            { "0DLock1.RL", "RL - ROTATION Z / ROLL - offset 6E\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Roll around the local Z axis.\r\n\r\nValues: Signed 16-bit milliradians. 0000 = no adjustment.\r\n\r\nExample: RL=A2FE means -0.35 radians.\r\n\r\nThe visible object and bullet cubes use the same relative rotation.\r\nKnife/contact uses an enclosing native region and can be more forgiving around\r\nsharply rotated shapes." },
            { "0DLock1.RM", "RM - UNIFORM SCALE - offset 70\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Resize the intact object and its hit regions uniformly.\r\n\r\nValues: 0000 = default 1.0. Otherwise 1..10000 thousandths.\r\n\r\nExample: RM=DC05 means 1.5 times normal size.\r\n\r\nE803=1.0; F401=0.5; E204=1.25; 1027=10.0. A value of 1001 (E903) means 1.001,\r\nnot a thousand-fold size increase. CHAIN scales its intact model and three hit\r\nregions; native break debris retains recipe-defined size for LOK1." },
            { "0DLock1.RN", "RN - CUSTOM STARTING HP - offset 72\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Override starting HP. Chains apply it to each of their three\r\nsections.\r\n\r\nValues: 0000 = native default. 0100..E803 = 1..1000.\r\n\r\nExample: RN=0300 gives a chain 3 HP per section: nine kicks for the stock\r\nfinal-gate sequence.\r\n\r\nLOCK: custom HP uses ROBUST damage rules; weapons can remove different HP or\r\nforce a break. CHAIN: RN applies equally to all three sections and controls\r\nkick wear. Native firearm branches can break a section directly, so it is not\r\nN bullets per section. Partial damage is not saved." },
            { "0DLock1.RP", "RP - SOUND SOURCE - offset 74\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the loaded sound bank used for restraint feedback.\r\n\r\nValues: 0000 native, 0100 room/map, 0200 core, 0300 core action.\r\n\r\nExample: RP=0300 uses native sound block 1 for configured feedback.\r\n\r\nRoom/map is block 6, Core is block 0, CoreAction is block 1. This chooses a\r\nloaded sound bank; it does not create cues or load new XWB/XSB files. The cue\r\nmust exist in the selected source." },
            { "0DLock1.RQ", "RQ - PADLOCK KICK WEAR - offset 76\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose whether padlock kicks weaken it. Chains always use native\r\nwear.\r\n\r\nValues: LOCK: 0000 cosmetic, 0100 native wear capped at 1 HP. CHAIN: keep\r\n0000.\r\n\r\nExample: A LOCK with RQ=0100 can be weakened by kicking, then finished with\r\nshooting/knife.\r\n\r\nCHAIN always uses native sequential wear, including the final gate kick. RQ\r\ndoes not change that chain behavior in the legacy layout. The second native\r\nshock phase adds no wear. Broken objects are skipped." },
            { "0DLock1.TG", "TG - LOCAL X OFFSET - offset 78\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Shift along the door local X axis.\r\n\r\nValues: 32-bit finite FLOAT; zero = no adjustment.\r\n\r\nExample: TG=0000C843 means +400 local X.\r\n\r\nThis adds to the native attachment position in door-local axes. It is not a\r\nworld-coordinate replacement. Both kinds use the same door axes; offsets\r\nfollow the moving door." },
            { "0DLock1.TH", "TH - LOCAL Y OFFSET - offset 7C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Shift along the door local Y axis.\r\n\r\nValues: 32-bit finite FLOAT; zero = no adjustment.\r\n\r\nExample: TH=00001643 means +150 upward.\r\n\r\nTH is placement Y, not a continuity byte. The known legacy restorer is\r\nisolated so it does not interpret this value as an event link. The object\r\nalready remembers successful creation." },
            { "0DLock1.TJ", "TJ - LOCAL Z OFFSET - offset 80\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Shift along the door local Z axis.\r\n\r\nValues: 32-bit finite FLOAT; zero = no adjustment.\r\n\r\nExample: TJ=0000C8C2 means -100 local Z.\r\n\r\nX/Z directions depend on the ETS orientation. Native pivots: LOCK RIGHT\r\n(-1160, 1050, -80), LEFT (-1160, 1050, +80); CHAIN (-650, 1550, +30). Offsets\r\nbeyond +/-1000000 and nonfinite values are rejected." },
            { "0DLock1.TK", "TK - UNUSED - offset 84\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Keep this unused field clear.\r\n\r\nValues: 00000000.\r\n\r\nExample: Keep TK=00000000.\r\n\r\nNo behavior is assigned to this field in the legacy layout." },
            { "0DLock1.TL", "TL - GUIDE TOGGLE CHAIN - offset 88\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Pass enable toggles along an existing Guide AEV chain.\r\n\r\nValues: 00000000 normally. Existing Guide values may be used.\r\n\r\nExample: TL=FB000000 on a leader toggles adjacent followers forward.\r\n\r\nThis requires your existing Guide CHAIN patch; the legacy layout does not\r\ninstall it. FF000000 continues a follower chain; 00000000 ends it. Guide\r\nchanges enable flags. Enabled AUTO followers attach on the next door update;\r\nTRIGGER followers still await activation. This toggle-chain feature is\r\ndifferent from physical gate chains." },
            { "0DLock1.TM", "TM - LAYOUT SIGNATURE - offset 8C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Identify the LOK1 parameter layout.\r\n\r\nValues: 4C4F4B31 = ASCII LOK1.\r\n\r\nExample: Use TM=4C4F4B31 for both HH kinds.\r\n\r\nThis selects our Type 0D handler. Ordinary Type 0D AEVs without LOK1/LOK2\r\nsignatures retain the original game handler. Do not replace it with the Type\r\n0F ANM marker." },
            { "0DLock1.TN", "TN - HIT SOUND CUE - offset 90\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the restraint hit cue.\r\n\r\nValues: 00000000 native; literal 1..65535; 00000100 cue 0; FFFFFFFF mute.\r\n\r\nExample: TN=1B000000 with RP=0300 selects CoreAction cue 001B.\r\n\r\nLOCK default is room cue 0052. CHAIN firearm impact default is room cue 0015.\r\nValues are DWORDs: write all eight hex digits. Zero preserves the native cue;\r\nsource RP still applies." },
            { "0DLock1.TP", "TP - BREAK SOUND CUE - offset 94\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the restraint break cue.\r\n\r\nValues: 00000000 native; literal 1..65535; 00000100 cue 0; FFFFFFFF mute.\r\n\r\nExample: TP=20000000 with RP=0300 selects CoreAction cue 0020.\r\n\r\nLOCK default is room cue 0053. CHAIN default is room cue 0016 for each broken\r\nsection. This overrides the feedback cue, not the wooden gate sound or the\r\npadlock landing cue." },
            { "0DLock1.TQ", "TQ - KICK FEEDBACK SOUND CUE - offset 98\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the restraint kick cue.\r\n\r\nValues: 00000000 native; literal 1..65535; 00000100 cue 0; FFFFFFFF mute.\r\n\r\nExample: TQ=FFFFFFFF mutes restraint kick feedback while retaining the door\r\nsound and effects.\r\n\r\nLOCK default is room rattle cue 005D; identical lock bank/cue pairs play once\r\nper shock. CHAIN default is room cue 0015. Both native kick phases and se_off\r\nsound suppression are retained.\r\n\r\n\r\n\r\n\r\nCURRENT RELEASE NOTES\r\n------------------------------------------------------------------------\r\nBoth1.0.6 and 1.1.0 preserve these legacy field meanings. LOK1 does not gain\r\n" },
            { "07.HH", "HH - ItemID                          Offset[92..93]\nThe required item. Example: Camp Key 008C -> raw 8C 00." },
            { "07.HK", "HK - LockedMessage                   Offset[94..95]" },
            { "07.HL", "HL - UnlockedMessage                 Offset[96..97]\nMDT entries. FFFF disables each independently." },
            { "07.HM", "HM - LockedSoundCue                  Offset[98..99]" },
            { "07.HN", "HN - UnlockedSoundCue                Offset[100..101]\nSound lookup IDs. FFFF disables each independently." },
            { "07.HR", "HR - LockedCAMEntry                  Offset[102..103]" },
            { "07.RH", "RH - UnlockedCAMEntry                Offset[104..105]\nCAM/CDAT entry numbers. FFFF disables each independently." },
            { "07.RJ", "RJ - UnlockMode                      Offset[106..107]\n0000 = Manual inventory. Check gives locked feedback only.\n0100 = Automatic inventory if the required item exists.\n0200 = Direct item check and unlock without opening inventory.\n0300 = Keyless unlock when checked.\nManual key use in the live zone also works before checking the lock." },
            { "07.RK", "RK - KeyPolicy                       Offset[108..109]\n0000 = Consume one required item.\n0100 = Keep the required item after unlocking.\nIgnored for keyless mode." },
            { "07.RL", "RL - SoundRepeatPolicy               Offset[110..111]\n0000 = suppress\n0100 = restart\n0200 = overlap" },
            { "07.RM", "RM - Reserved                        Offset[112..113] = 0000" },
            { "07.RN", "RN - Reserved                        Offset[114..115] = 0000" },
            { "07.RP", "RP - SoundSource                     Offset[116..117]\n0000 = room/map\n0100 = core\n0200 = native BGM stream" },
            { "07.TH", "TH - ContinuityMasterIndex - offset 7C (124..127)\nZero for a Type07 master; followers link to the Index of this Type07.\nA Type07 may also be a follower. Its own saved unlock always keeps it off." },
            { "07.TL", "TL - Chain marker - offset 88 (136..139)\n00000000 = stop\nFB000000 = forward\nFA000000 = backward\nFF000000 = continue\nSuccessful key use can start a chain, including inventory use." },
            { "07.TQ", "TQ - Runtime state - offset 98 (152..155)\nKeep 00000000 in the file." },
            { "07.RQ", "RQ - Reserved                        Offset[118..119] = 0000" },
            { "09Cam1.HH", "HH - MESSAGE - offset 5C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Show a loaded room MDT message when this event runs.\r\n\r\nValues: FFFF = no message. 0000 selects MDT entry 0.\r\n\r\nExample: HH=0100 displays loaded room message 01.\r\n\r\nThe message must exist in MDT. This field contains an ID, not message text." },
            { "09Cam1.HK", "HK - SOUND CUE - offset 5E\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Request a sound from RP's selected source.\r\n\r\nValues: FFFF = silent. Otherwise a verified cue from the loaded source.\r\n\r\nExample: HK=1800 selects cue 18 hex.\r\n\r\nRoom/core values are native SND/SIT lookup IDs; BGM uses native stream-entry\r\nIDs. HK is not a universal raw XSB cue number and does not load a new bank." },
            { "09Cam1.HL", "HL - CAMERA - offset 60\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Play a loaded room CAM/CDAT entry with the event.\r\n\r\nValues: FFFF = no camera. Loaded entries 00..FE.\r\n\r\nExample: HL=0300 selects camera 03.\r\n\r\nThis is the entry number, not a file offset. Missing entries are skipped.\r\nUse FFFF on a silent continuity master." },
            { "09Cam1.HM", "HM - CAMERA HOLD - offset 62\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Set the minimum camera hold, with or without a message.\r\n\r\nValues: 0000 = default 90 native ticks. FFFF = follow the timeline of a\r\nmoving camera (CAM types 06 and 07); other cameras use 90 ticks.\r\nAny other value is the hold in ticks, low byte first.\r\n\r\nExample: HM=5A00 holds for 90 native ticks; HM=3C00 selects 60 ticks.\r\n\r\nIgnored without a camera. The message shows while the shot plays. Closing it\r\nearly leaves the camera up for the hold; if it is still open when the hold\r\nends, the shot waits for it. Native ticks are not milliseconds. This field\r\ndoes not set animation speed or delay the initial toggle chain.\r\n\r\nNeeds the Player7z Type 09 v3.1-R patch: older ones ignore the hold when\r\nthere is a message, and do not know FFFF." },
            { "09Cam1.HN", "HN - SOUND REPLAY POLICY - offset 64\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose how another request handles this event's tracked sound.\r\n\r\nValues: 0000 = suppress a duplicate while its tracked sound is playing.\r\n0100 = stop and restart. 0200 = allow overlapping voices.\r\n\r\nExample: HN=0100 restarts a still-playing sound.\r\n\r\nThis controls sound playback. It does not change saved completion or make\r\na one-use 81/89 trigger repeatable." },
            { "09Cam1.HR", "HR - COMPLETION / TEMPORARY - offset 66\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose saved event completion or temporary room-session use.\r\n\r\nValues: 0000 = One Time (saved completion). 0100 = Repeated Prompt; ignore saved\r\ncompletion and reset when the room reloads.\r\nHR=0000 also sets LI to 89, HR=0100 sets it to 09.\r\n\r\nExample: HR=0000 on master 4C lets its TH-linked followers restore their\r\ncompleted toggle after saving and loading. HR=0100 with activation 01 or 09\r\nallows repeated use within the room.\r\n\r\nSave after completion, then load that checkpoint: the persistent master\r\nstays disabled. Load an earlier checkpoint from before completion: it\r\nreturns. Ordinary room return retains current persistent progress.\r\nBank00 uses its existing room/Index save bits, shared with Type07. Extra\r\nbanks use private room/bank/Index/definition identities in the matching\r\nSideLoading companion snapshot. Keep master Indices stable in saved rooms." },
            { "09Cam1.RH", "RH - RESERVED - offset 68\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.RJ", "RJ - RESERVED - offset 6A\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.RK", "RK - RESERVED - offset 6C\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.RL", "RL - RESERVED - offset 6E\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.RM", "RM - RESERVED - offset 70\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.RN", "RN - RESERVED - offset 72\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.RP", "RP - SOUND SOURCE - offset 74\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Choose the loaded lookup source for HK.\r\n\r\nValues: 0000 = room/map. 0100 = core. 0200 = native BGM stream.\r\n0300 and 0400 are reserved (custom sound bank / BGM) and silent.\r\n\r\nExample: RP=0000 with HK=1800 requests the verified room cue 18 hex.\r\n\r\nThis does not load new audio. Availability depends on the loaded resources." },
            { "09Cam1.RQ", "RQ - RESERVED - offset 76\r\n----------------------------------------------------------------------------\r\n\r\nValues: 0000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.TG", "TG - RESERVED - offset 78\r\n----------------------------------------------------------------------------\r\n\r\nValues: 00000000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.TH", "TH - FOLLOWER COMPLETION MASTER - offset 7C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Restore a follower's enabled toggle when its master has saved\r\ncompletion. This is decimal Offset[124..127].\r\n\r\nValues: 00000000 = no master. Master Indices 01..FF, in the SAME bank.\r\n\r\nExample: TH=4C000000 belongs on a follower of persistent master Index 4C.\r\nKeep TH=00000000 on the master itself.\r\n\r\nLinked ordinary AEVs, including Type04 spawners, may use this field. After\r\nmaster completion, the follower reloads with the opposite enabled bit to\r\nits AEV file setting. TH does not perform the first live toggle; TL and\r\nthe actual trigger order must do that. TH is an Index link, not file order.\r\n\r\nIn 0000, a released Type07 or persistent Type09 may supply completion.\r\nExtra banks use their own signed persistent Type09 masters. A 0001 master\r\ncannot control a 002B or 0000 follower. Use a separate master in each bank;\r\nreusing Index 4C in different banks gives independent masters." },
            { "09Cam1.TJ", "TJ - RESERVED - offset 80\r\n----------------------------------------------------------------------------\r\n\r\nValues: 00000000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.TK", "TK - RESERVED - offset 84\r\n----------------------------------------------------------------------------\r\n\r\nValues: 00000000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.TL", "TL - OUTGOING TOGGLE CHAIN - offset 88\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Toggle adjacent entries when this event starts its chain.\r\n\r\nValues: 00000000 = no outgoing chain / stop after this member is toggled.\r\nFB000000 = forward. FA000000 = backward. FF000000 = continue through this\r\nfollower to the following chain member.\r\n\r\nExample: TL=FB000000 on a master toggles the next entry in AEV FILE ORDER.\r\n\r\nDirection follows file order, not numeric Index order. The follower needs\r\nits own TH for saved restoration. TL changes the live enabled state; TH\r\nrestores that state on reload. Neither field selects another bank.\r\nKeep the existing Guide chain ordering and a deliberate stopping member." },
            { "09Cam1.TM", "TM - LAYOUT MARKER - offset 8C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Identify a custom cinematic/continuity Type09 entry.\r\n\r\nValues: 43414D31 = CAM1, raw bytes 43 41 4D 31.\r\n\r\nExample: Set TM=43414D31 on EVERY custom Type09, including silent masters.\r\n\r\nThe numeric little-endian value is 314D4143. Enter the RAW bytes shown\r\nabove. The marker belongs at 8C (decimal 140), not at runtime field 98.\r\nUnsigned native Type09 is a different event and is rejected in extra banks." },
            { "09Cam1.TN", "TN - CAMERA CHAIN TIMING - offset 90\r\n----------------------------------------------------------------------------\r\n\r\n00000000 = run the chain at camera start. This is the default.\r\n01000000 = wait until the camera finishes, then run the chain.\r\nThese are raw bytes. TL still supplies direction. At camera start, an\r\neligible chained Type 04 touch spawner can fire if the player is already\r\ninside its area. With no valid camera, the existing behavior applies." },
            { "09Cam1.TP", "TP - RESERVED - offset 94\r\n----------------------------------------------------------------------------\r\n\r\nValues: 00000000. This field has no user-selectable Type 09 behavior." },
            { "09Cam1.TQ", "TQ - NATIVE RUNTIME STATE - offset 98\r\n----------------------------------------------------------------------------\r\n\r\nLeave TQ=00000000 in the saved AEV file. It belongs to native runtime state,\r\nnot a user configuration or save-slot field." },
            { "09Cam1.LI", "LI - ACTIVATION / TRIGGER TYPE - offset 38 (Type 09, Player7z)\r\n----------------------------------------------------------------------------\r\n\r\n81 = one-use touch\r\n89 = one-use check prompt\r\n01 = touch, repeatable\r\n09 = check prompt, repeatable\r\n\r\nFor repeated use in one room combine 01 or 09 with HR=0100 (temporary)." },
            { "09.HH", "HH    5C      Message                         FFFF off\nHH - MESSAGE - offset 5C" },
            { "09.HK", "HK    5E      Sound cue                       1800 or FFFF\nHK - SOUND CUE - offset 5E" },
            { "09.HL", "HL    60      Camera entry                    0300 or FFFF\nHL - CAMERA - offset 60" },
            { "09.HM", "HM    62      Minimum camera hold             0000\nHM - CAMERA HOLD - offset 62" },
            { "09.HN", "HN    64      ITA record Index                0500 or FFFF\nHN - ITEM / ITA INDEX - offset 64" },
            { "09.HR", "HR    66      Sound replay policy             0000\nHR - SOUND REPLAY POLICY - offset 66" },
            { "09.RH", "RH    68      One-time or repeat              0000 / 0100\nRH - COMPLETION / REPEAT - offset 68" },
            { "09.RJ", "RJ    6A      First ANM animation ID          0100\nRJ - FIRST ANIMATION ID - offset 6A" },
            { "09.RK", "RK    6C      Item reveal/hide timing         0000 / tick / FFFF\nRK - ITEM TIMING - offset 6C" },
            { "09.RL", "RL    6E      Motion mode                     0000 / 0100 / 0200 / 0300\nRL - MOTION MODE - offset 6E" },
            { "09.RM", "RM    70      CLOSE-to-OPEN AEV Index          FFFF on OPEN\nRM - CLOSE TO OPEN LINK - offset 70" },
            { "09.RN", "RN    72      Closed-box item policy          0100 on OPEN, or 0000\nRN - ITEM WHEN CLOSED - offset 72" },
            { "09.RP", "RP    74      Sound source                    0000 / 0100 / 0200\nRP - SOUND SOURCE - offset 74" },
            { "09.RQ", "RQ    76      Playback command                0000 through 0400\nRQ - PLAYBACK COMMAND - offset 76" },
            { "09.TG", "TG    78      Playback target AEV Index       0D000000\nTG - PLAYBACK TARGET - offset 78" },
            { "09.TH", "TH    7C      Follower's completion master    00000000 off\nTH - FOLLOWER COMPLETION MASTER - offset 7C" },
            { "09.TJ", "TJ    80      Reserved                        00000000\nTJ / TK / TN / TP - RESERVED" },
            { "09.TK", "TK    84      Reserved                        00000000" },
            { "09.TL", "TL    88      Outgoing toggle chain           00000000 off\nTL - OUTGOING TOGGLE CHAIN - offset 88" },
            { "09.TM", "TM    8C      Required layout marker          414E4D36\nTM - LAYOUT MARKER - offset 8C" },
            { "09.TN", "TN    90      Reserved                        00000000" },
            { "09.TP", "TP    94      Reserved                        00000000" },
            { "09.TQ", "TQ    98      Native runtime state            00000000 in file\nTQ - NATIVE RUNTIME STATE - offset 98" },
            { "0DLock.HH", "HH  5C  KIND / CHAIN WEAPON MODE\nHH - KIND / CHAIN WEAPON MODE - offset 5C" },
            { "0DLock.HK", "HK  5E  TARGET ETS No\nHK - TARGET ETS No - offset 5E" },
            { "0DLock.HL", "HL  60  MODEL ID\nHL - MODEL ID - offset 60" },
            { "0DLock.HM", "HM  62  LOCK FACE / TOP CHAIN HP\nHM - LOCK FACE / TOP CHAIN HP - offset 62" },
            { "0DLock.HN", "HN  64  LOCK PRESET / MIDDLE CHAIN HP\nHN - LOCK PRESET / MIDDLE CHAIN HP - offset 64" },
            { "0DLock.HR", "HR  66  CREATION TIMING\nHR - CREATION TIMING - offset 66" },
            { "0DLock.RH", "RH  68  COMMAND\nRH - COMMAND - offset 68" },
            { "0DLock.RJ", "RJ  6A  PITCH / ROTATION X\nRJ - PITCH / ROTATION X - offset 6A" },
            { "0DLock.RK", "RK  6C  YAW / ROTATION Y\nRK - YAW / ROTATION Y - offset 6C" },
            { "0DLock.RL", "RL  6E  ROLL / ROTATION Z\nRL - ROLL / ROTATION Z - offset 6E" },
            { "0DLock.RM", "RM  70  UNIFORM SCALE\nRM - UNIFORM SCALE - offset 70" },
            { "0DLock.RN", "RN  72  SHARED STARTING HP\nRN - SHARED STARTING HP - offset 72" },
            { "0DLock.RP", "RP  74  KICK WEAR / DEFAULT SOUND SOURCE\nRP - KICK WEAR / DEFAULT SOUND SOURCE - offset 74" },
            { "0DLock.RQ", "RQ  76  BOTTOM CHAIN HP\nRQ - BOTTOM CHAIN HP - offset 76" },
            { "0DLock.TG", "TG  78  LOCAL X OFFSET\nTG - LOCAL X OFFSET - offset 78" },
            { "0DLock.TH", "TH  7C  LOCAL Y OFFSET\nTH - LOCAL Y OFFSET - offset 7C" },
            { "0DLock.TJ", "TJ  80  LOCAL Z OFFSET\nTJ - LOCAL Z OFFSET - offset 80" },
            { "0DLock.TK", "TK  84  PADLOCK LANDING SOUND\nTK - PADLOCK LANDING SOUND - offset 84" },
            { "0DLock.TL", "TL  88  OPTIONAL GUIDE ENABLE LINK\nTL - OPTIONAL GUIDE ENABLE LINK - offset 88" },
            { "0DLock.TM", "TM  8C  LAYOUT SIGNATURE\nTM - LAYOUT SIGNATURE - offset 8C" },
            { "0DLock.TN", "TN  90  HIT SOUND\nTN - HIT SOUND - offset 90" },
            { "0DLock.TP", "TP  94  BREAK SOUND\nTP - BREAK SOUND - offset 94" },
            { "0DLock.TQ", "TQ  98  KICK FEEDBACK SOUND\nTQ - KICK FEEDBACK SOUND - offset 98" },
            { "0DEts.HH", "HH (0x5C). Show, Hide, Toggle, Spawn, or display an MDT entry. Check needs a normal action-button trigger." },
            { "0DEts.HK", "HK (0x5E). ETS No from 0 to 63. Choose the stored ETS instance number from the loaded room. Model ID and row order are separate." },
            { "0DEts.HL", "HL (0x60). Leave the startup state unchanged, hide it, show it, or defer construction until a Spawn event succeeds." },
            { "0DEts.HM", "HM (0x62). Ordinary mode handles Show, Hide, Toggle and Check. Deferred creation belongs to Spawn." },
            { "0DEts.HN", "HN (0x64). Once per room setup consumes the event after success. Repeatable Toggle needs action activation 08." },
            { "0DEts.HR", "HR (0x66). Use zero for state that lasts until the room is set up again." },
            { "0DEts.RH", "RH (0x68). Version 1 requires raw 0100." },
            { "0DEts.RJ", "RJ (0x6A). Require ETM type 03, 0D or 11, or use FFFF to accept the actual native type." },
            { "0DEts.RK", "RK (0x6C). Check command only. Select an existing MDT entry from 0 to 32767." },
            { "0DEts.RL", "RL (0x6E). Check command only. Use room MDT or core MDT." },
            { "0DEts.TM", "TM (0x8C). ETS1, raw 45545331. Keep the remaining reserved fields zero." },
            { "0C.HH", "HH (0x5C). Base merchant ID from 0000.MER. Use the same nonzero base ID for the opener and related WIM rules." },
            { "0C.HK", "HK (0x5E). Use zero for Open. For Set or Clear, enter the event ID from the 0000.WIM rule." },
            { "0C.HL", "HL (0x60). Open the shop, set the mapped save flag, or clear it in the flag room." },
            { "0C.TM", "TM (0x8C). WIM1 selects the Flexible W-I-M v1.1 layout." },
            { "0C.LI", "LI (0x38). Use 08 for a repeatable Open prompt. A death-linked Set can use 81 and the matching enemy reference." },
            { "0CMer1.HH", "HH (0x5C). Merchant profile ID for the legacy MER1 Open event." },
            { "0CMer1.TM", "TM (0x8C). Legacy MER1 marker." },
            { "02Sfd.HH", "HH - SFD MOVIE - offset 5C\r\n----------------------------------------------------------------------------\r\n\r\nWhat it does: Selects a movie in the SideLoad folder of the current room.\r\n\r\nValues: The four-digit HEX name of the file, low byte first.\r\n\r\nExample: HH=0200 plays BIO4\\SideLoad\\Room\\r103\\0002.sfd in r103. HH=1A00 is 001A.sfd.\r\n\r\nUse a Sofdec clip up to 512x336 with a stock-style video header." },
            { "02Sfd.HK", "HK - COMPLETION / REPEAT - offset 5E\r\n----------------------------------------------------------------------------\r\n\r\n0000 = one time, the completion is saved\r\n0100 = repeatable, needs Trigger Type (LI) 08\r\n\r\nOne time: completed when the movie ends or is skipped; a launch that fails does not count. The save uses the room and the AEV Index, so give each event its own Index: reusing one can inherit its progress." },
            { "02Sfd.TM", "TM - LAYOUT MARKER - offset 8C\r\n----------------------------------------------------------------------------\r\n\r\nMarks this Type 02 as an SFD movie. Value: 41534644 (the text ASFD)." },
            { "02Sfd.TQ", "TQ - RUNTIME STATE - offset 98\r\n----------------------------------------------------------------------------\r\n\r\nUsed by the game while it runs. Keep 00000000 in the file." },
            { "02Sfd.LI", "LI - TRIGGER TYPE - offset 38 (SFD movie, Player7z)\r\n----------------------------------------------------------------------------\r\n\r\n08 = Check button (works with one time and repeatable)\r\n81 = one time, by touch (use HK 0000)\r\n89 = one time, with Check (use HK 0000)\r\n\r\nOther fields: Target 01 = Leon, Prompt 01 = Check, Flags 03 = enabled, 02 = disabled at the start." },
            { "0F.HH", "HH - MESSAGE - offset 5C\r\n----------------------------------------------------------------------------\r\nWhat it does: Show an MDT message after motion and camera return.\r\n\r\nValues: FFFF = no message. IDs 0..32767.\r\n\r\nExample: HH=0100 displays loaded room message 01.\r\n\r\nThe message must exist in MDT. This field contains an ID, not message text." },
            { "0F.HK", "HK - SOUND CUE - offset 5E\r\n----------------------------------------------------------------------------\r\nWhat it does: Request a cue when the action starts.\r\n\r\nValues: FFFF = silent. Otherwise a verified cue from RP's source.\r\n\r\nExample: HK=1800 selects cue 18 hex.\r\n\r\nCue numbering is source-dependent. HK is not a raw XSB entry number." },
            { "0F.HL", "HL - CAMERA - offset 60\r\n----------------------------------------------------------------------------\r\nWhat it does: Play a loaded room CAM/CDAT entry with the action.\r\n\r\nValues: FFFF = no camera. Loaded entries 00..FE.\r\n\r\nExample: HL=0300 selects camera 03.\r\n\r\nMissing camera entries are skipped. Loop/swing playback controls must use\r\nFFFF." },
            { "0F.HM", "HM - CAMERA HOLD - offset 62\r\n----------------------------------------------------------------------------\r\nWhat it does: Set the minimum TOTAL camera time, rather than an extra delay.\r\n\r\nValues: 0000 = complete motion duration. Positive native ticks up to 36000.\r\n\r\nExample: HM=3C00 = minimum 60 ticks. A 30-tick motion holds 60; a 90-tick\r\nmotion holds 90.\r\n\r\nIgnored without a camera. Native ticks are not milliseconds." },
            { "0F.HN", "HN - ITEM / ITA INDEX - offset 64\r\n----------------------------------------------------------------------------\r\nWhat it does: Select the room ITA entry to reveal/hide.\r\n\r\nValues: FFFF = no item. ITA Indices 00..7F.\r\n\r\nExample: HN=0500 selects ITA Index 05.\r\n\r\nThis is not inventory ItemID or ModelWorkID. Start the ITA disabled when the\r\nmechanism reveals it. CLOSE uses OPEN's link and keeps HN=FFFF. Collected\r\nitems remain collected. ANM attachment lists independently select followed\r\nITA items; HN does not select followers." },
            { "0F.HR", "HR - SOUND REPLAY POLICY - offset 66\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose what this controller does with its tracked sound on\r\nanother request.\r\n\r\nValues: 0000 = keep the same active cue/source. 0100 = stop and restart.\r\n0200 = allow overlap.\r\n\r\nExample: HR=0100 restarts a still-playing cue.\r\n\r\nA different tracked cue/source replaces the old one. Policies affect this\r\ncontroller, not every room sound. FREEZE stops its tracked handle; RESUME\r\nrequests the cue from the beginning, without audio seeking." },
            { "0F.RH", "RH - COMPLETION / REPEAT - offset 68\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose one-time saved completion or repeatable interaction.\r\n\r\nValues: 0000 = one-time saved action. 0100 = repeatable action.\r\n\r\nExample: Use RH=0100 on both OPEN/CLOSE entries and on controlled playback.\r\n\r\nOrdinary repeated RELATIVE motions add from their current pose. Fixed\r\nmotions replay from the fixed origin. OPEN/CLOSE saves the completed pair\r\nstate even though both entries use repeat. Transient playback progress is\r\nnot saved." },
            { "0F.RJ", "RJ - FIRST ANIMATION ID - offset 6A\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose the first ANM record or graph.\r\n\r\nValues: A valid ANM ID 1..65535; 0000 only on a separate command-only entry.\r\n\r\nExample: RJ=0100 selects [AnimationID 1].\r\n\r\nANM IDs are identifiers, not section positions. A self-targeted start/resume\r\nentry carries RJ; its separate stop/pause command carries RJ=0000." },
            { "0F.RK", "RK - ITEM TIMING - offset 6C\r\n----------------------------------------------------------------------------\r\nWhat it does: Set when the item appears, or disappears during CLOSE.\r\n\r\nValues: 0000 = immediate reveal on opening; FFFF = sequence endpoint.\r\nPositive ticks 1..32767 fitting the whole sequence.\r\n\r\nExample: RK=0A00 reveals after 10 opening ticks.\r\n\r\nCLOSE with OPEN RN=0100: 0000 or FFFF hides at the endpoint; a positive RK\r\nhides after that many closing ticks. OPEN and CLOSE have independent RK.\r\nItem timing follows motion, even if a camera continues holding." },
            { "0F.RL", "RL - MOTION MODE - offset 6E\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose how the action uses the motion and origin.\r\n\r\nValues: 0000 = fixed-start single-record replay. 0100 = relative/one-way\r\ngraph. 0200 = OPEN. 0300 = CLOSE.\r\n\r\nExample: A lid uses OPEN RL=0200 and CLOSE RL=0300, both pointing to the\r\nsame RJ.\r\n\r\nOrdinary RL=0100 repeats accumulate from the current pose. The v1.9-R PLAYBACK\r\ncommands deliberately remember a fixed restart origin instead. RL=0000 has\r\nno Next/Parallel graph; use 0100 for graphs. OPEN/CLOSE uses the stored\r\nshared origin and reverses the same graph." },
            { "0F.RM", "RM - CLOSE TO OPEN LINK - offset 70\r\n----------------------------------------------------------------------------\r\nWhat it does: Tell CLOSE which OPEN AEV belongs to it.\r\n\r\nValues: OPEN: FFFF. CLOSE: valid OPEN Index 00..FF encoded as two bytes.\r\n\r\nExample: CLOSE RM=0D00 links to OPEN Index 0D.\r\n\r\nBoth entries need matching RJ, model and target; exactly one OPEN and one\r\nCLOSE per model/target. Index 00 is valid here, unlike TH's disabled zero." },
            { "0F.RN", "RN - ITEM WHEN CLOSED - offset 72\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose whether closing hides uncollected loot.\r\n\r\nValues: On OPEN: 0100 = hide when closed; 0000 = leave revealed loot\r\naccessible. On CLOSE: 0000.\r\n\r\nExample: OPEN RN=0100 makes a closed chest hide its uncollected item.\r\n\r\nThe saved closed state also restores the hidden item. Opening reveals it at\r\nOPEN's RK. Use 0000 for a mechanism depositing an item outside its cover." },
            { "0F.RP", "RP - SOUND SOURCE - offset 74\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose the loaded lookup source for HK.\r\n\r\nValues: 0000 = room/map. 0100 = core. 0200 = native BGM stream.\r\n\r\nExample: RP=0000 with HK=1800 uses the demonstrated room cue.\r\n\r\nThis does not load a new bank. Core/BGM cue availability depends on the\r\nloaded resources. Their examples are resource templates." },
            { "0F.RQ", "RQ - PLAYBACK COMMAND - offset 76\r\n----------------------------------------------------------------------------\r\nWhat it does: Choose ordinary interaction, restart, freeze or continue.\r\n\r\nValues: 0000 = ordinary motion. 0100 = START/RESTART. 0200 = STOP/freeze.\r\n0300 = START/RESUME. 0400 = PAUSE/freeze.\r\n\r\nExample: Use 0100 + 0200 for restart buttons, or 0300 + 0400 for resume\r\nbuttons.\r\n\r\nSTOP and PAUSE preserve the current timeline in ANM6. With v1.9-R\r\nPauseDurationTicks > 0, they decelerate before freezing; otherwise freeze\r\nis immediate. ResumeDurationTicks optionally adds acceleration.\r\nSTART always\r\nreturns to the remembered origin; RESUME continues or starts if idle. See\r\n04 Playback.txt. " },
            { "0F.TG", "TG - PLAYBACK TARGET - offset 78\r\n----------------------------------------------------------------------------\r\nWhat it does: Select the AEV whose motion the command controls.\r\n\r\nValues: A valid AEV Index 00..FF, stored in four bytes.\r\n\r\nExample: TG=0D000000 targets AEV Index 0D (13).\r\n\r\nThis is not an ANM ID or SMD WorkID. START/RESUME can self-target if that\r\nentry contains the motion. STOP/PAUSE cannot self-target. Separate commands\r\nuse RJ=0000 and RL=0000. Keep command and target on the same layout version." },
            { "0F.TH", "TH - FOLLOWER COMPLETION MASTER - offset 7C\r\n----------------------------------------------------------------------------\r\nWhat it does: Restore a follower's enabled toggle when its master has saved\r\ncompletion.\r\n\r\nValues: 00000000 = no master. Master Indices 01..FF.\r\n\r\nExample: TH=0D000000 belongs on a follower of saved master 0D.\r\n\r\nTH does not perform the first live toggle. The master's TL does that. Do not\r\nuse TH as an animation playback link or as an OPEN/CLOSE pair link." },
            { "0F.TJ", "TJ - RESERVED - offset 80\r\n----------------------------------------------------------------------------\r\n\r\nKeep 00000000. The attachments live in the ANM file." },
            { "0F.TK", "TK - RESERVED - offset 84\r\n----------------------------------------------------------------------------\r\n\r\nKeep 00000000. The attachments live in the ANM file." },
            { "0F.TL", "TL - OUTGOING TOGGLE CHAIN - offset 88\r\n----------------------------------------------------------------------------\r\nWhat it does: Toggle adjacent entries after a completed action, camera and\r\nmessage.\r\n\r\nValues: 00000000 = no chain. FB000000 = forward. FA000000 = backward.\r\nFF000000 = continue through this follower.\r\n\r\nExample: TL=FB000000 on a master toggles the next entry in AEV FILE ORDER.\r\n\r\nThe direction follows file order, not numeric Index order. The follower\r\nneeds its own TH for saved restoration. Enabling a prompt does not\r\nautomatically play its animation. FREEZE commands do not fire completion\r\nchains." },
            { "0F.TM", "TM - LAYOUT MARKER - offset 8C\r\n----------------------------------------------------------------------------\r\nWhat it does: Identify the sole current Type0F controller layout.\r\n\r\nValues: 414E4D36 = ANM6.\r\n\r\nExample: TM=414E4D36 on all start/stop/pause/resume controls.\r\n\r\nOther markers are not accepted. TN/TP remain zero; attachments live in ANM." },
            { "0F.TN", "TN - RESERVED - offset 90\r\n----------------------------------------------------------------------------\r\n\r\nKeep 00000000. The attachments live in the ANM file." },
            { "0F.TP", "TP - RESERVED - offset 94\r\n----------------------------------------------------------------------------\r\n\r\nKeep 00000000. The attachments live in the ANM file." },
            { "0F.TQ", "TQ - NATIVE RUNTIME STATE - offset 98\r\n----------------------------------------------------------------------------\r\nLeave TQ=00000000 in the saved AEV file. It belongs to native runtime state,\r\nnot a user configuration or save-slot field." },
            { "0F.LI", "LI - TRIGGER TYPE - offset 38 (SMD Animation, Player7z)\r\n----------------------------------------------------------------------------\r\n\r\n08 = Check button. Needed for OPEN / CLOSE pairs and repeatable buttons\r\n81 = automatic, once, by touch\r\n\r\nOther fields: Flags 03 = enabled, 02 = disabled at the start." },
        };
        // Returns the Player7z name only for the unlocked name; otherwise the normal label
        // Type 0D is shared by several layouts; the 4 bytes at TM say which one a line uses.
        private static readonly string[] kinds0D = { "AEV-ETS Spawn (ETS1)", "Padlock and Chains (LOK3)", "Original game (no signature)" };
        public static string[] Kinds0D { get { return System.Array.ConvertAll(kinds0D, Lang.T); } }
        private static readonly string[] Signatures0D = { "ETS1", "LOK3" };

        /// <summary>
        /// Makes a Type 0D line valid for LOK3 (v1.1 TEST2): the fields that were sounds before are reserved now and have to
        /// be 0, and the kick wear of LOK1 moved from RQ to RP. Everything else means the same in all versions.
        /// </summary>
        public static void ConvertToLok3(byte[] line)
        {
            string old = System.Text.Encoding.ASCII.GetString(line, 0x8C, 4);
            if (old == "LOK1")
            {
                line[0x74] = line[0x76];
                if (line[0x5C] == 0x81) { line[0x5C] = 0; }
                line[0x76] = line[0x77] = 0;
                if (line[0x5C] == 1) { line[0x62] = line[0x63] = line[0x64] = line[0x65] = 0; } // unused for chains, HP now
            }
            line[0x75] = 0;
            if (line[0x5C] == 0) { line[0x5D] = line[0x76] = line[0x77] = 0; }
            foreach (int offset in new[] { 0x84, 0x90, 0x94, 0x98 }) { System.Array.Clear(line, offset, 4); }
            line[0x68] = 1; // ATTACH, the only command
            line[0x69] = 0;
            System.Text.Encoding.ASCII.GetBytes("LOK3").CopyTo(line, 0x8C);
        }

        public static string Kind0D(byte[] tm)
        {
            string marker = System.Text.Encoding.ASCII.GetString(tm);
            if (marker == "LOK1" || marker == "LOK2") return Lang.T("Legacy Padlock and Chains") + " (" + marker + ")";
            int i = System.Array.IndexOf(Signatures0D, marker);
            return Kinds0D[i < 0 ? Kinds0D.Length - 1 : i];
        }

        /// <summary>TM bytes of a kind (zeros for the original game handler), null for an unknown text.</summary>
        public static byte[] Signature0D(string kind)
        {
            int i = System.Array.IndexOf(Kinds0D, kind);
            if (i < 0) { return null; }
            return i < Signatures0D.Length ? System.Text.Encoding.ASCII.GetBytes(Signatures0D[i]) : new byte[4];
        }

        /// <summary>Tree text of a Type 0D line: the kind when the Player7z names are unlocked.</summary>
        public static string TreeName0D(byte[] tm, string normalLabel)
        {
            return SldPreview.SaveAllExclusionUnlocked ? "0D: " + Kind0D(tm) : normalLabel;
        }

        // Type 09: v3.1-R (CAM1) and the ANM controller (ANM6) use the same type with different fields
        private static readonly string[] kinds09 = { "Cinematic Continuity (CAM1)", "Original game (no signature)" };
        public static string[] Kinds09 { get { return System.Array.ConvertAll(kinds09, Lang.T); } }
        private static readonly string[] Signatures09 = { "CAM1" };

        public static string Kind09(byte[] tm)
        {
            string marker = System.Text.Encoding.ASCII.GetString(tm);
            if (marker == "ANM6") return Lang.T("Legacy Type 09 (ANM6)");
            int i = System.Array.IndexOf(Signatures09, marker);
            return Kinds09[i < 0 ? Kinds09.Length - 1 : i];
        }

        /// <summary>TM bytes of a kind (zeros for the original game handler), null for an unknown text.</summary>
        public static byte[] Signature09(string kind)
        {
            int i = System.Array.IndexOf(Kinds09, kind);
            if (i < 0) { return null; }
            return i < Signatures09.Length ? System.Text.Encoding.ASCII.GetBytes(Signatures09[i]) : new byte[4];
        }

        /// <summary>Tree text of a Type 09 line: the kind when the Player7z names are unlocked.</summary>
        public static string TreeName09(byte[] tm, string normalLabel) { return SldPreview.SaveAllExclusionUnlocked ? Kind09(tm) : normalLabel; }

        /// <summary>Makes a Type 09 line valid for CAM1: clears the reserved fields and moves the two that ANM6 keeps elsewhere.</summary>
        public static void ConvertToCam1(byte[] line)
        {
            bool empty = true;
            for (int i = 0x5C; i < 0x9C; i++) { if (line[i] != 0) { empty = false; } }
            if (System.Text.Encoding.ASCII.GetString(line, 0x8C, 4) == "ANM6")
            {
                // sound replay HR -> HN, one time / repeat RH -> HR
                System.Array.Copy(line, 0x66, line, 0x64, 2);
                System.Array.Copy(line, 0x68, line, 0x66, 2);
            }
            // 0000 is a real message, cue and camera
            if (empty) { for (int i = 0x5C; i < 0x62; i++) { line[i] = 0xFF; } }
            System.Array.Clear(line, 0x68, 12);     // RH..RN
            System.Array.Clear(line, 0x76, 6);      // RQ, TG
            System.Array.Clear(line, 0x80, 8);      // TJ, TK
            System.Array.Clear(line, 0x90, 12);     // TN (chain at camera start), TP, TQ
            System.Text.Encoding.ASCII.GetBytes("CAM1").CopyTo(line, 0x8C);
        }

        // Type 0F: SMD animations. The records they play are in the ANM file of the room.
        private const string SignatureAnm = "ANM6";
        private static readonly string[] kinds0F = { "SMD Animation (ANM6)", "Original game (no signature)" };
        public static string[] Kinds0F { get { return System.Array.ConvertAll(kinds0F, Lang.T); } }

        public static bool IsAnm(byte[] tm) { return System.Text.Encoding.ASCII.GetString(tm) == SignatureAnm; }

        public static string Kind0F(byte[] tm) { return Kinds0F[IsAnm(tm) ? 0 : 1]; }

        /// <summary>Tree text of a Type 0F line: the command and the animation when the Player7z names are unlocked.</summary>
        public static string TreeName0F(byte[] line, string normalLabel)
        {
            if (!SldPreview.SaveAllExclusionUnlocked || System.Text.Encoding.ASCII.GetString(line, 0x8C, 4) != SignatureAnm) { return normalLabel; }
            int id = System.BitConverter.ToUInt16(line, 0x6A), mode = System.BitConverter.ToUInt16(line, 0x6E), command = System.BitConverter.ToUInt16(line, 0x76);
            string[] commands = { "", "START/RESTART", "STOP", "START/RESUME", "PAUSE" };
            string what = command > 0 && command < commands.Length ? commands[command] : mode == 2 ? "OPEN" : mode == 3 ? "CLOSE" : "";
            string target = id != 0 ? "ANM " + id : "AEV " + line[0x78].ToString("X2");
            return Lang.T("SMD Animation") + " " + (what.Length == 0 ? "" : what + " ") + target;
        }

        /// <summary>Makes a Type 0F line a plain, repeatable animation button: the fields of the original game mean something else.</summary>
        public static void ConvertToAnm6(byte[] line)
        {
            System.Array.Clear(line, 0x5C, line.Length - 0x5C);
            foreach (int off in new[] { 0x5C, 0x5E, 0x60, 0x64, 0x70 }) { line[off] = line[off + 1] = 0xFF; } // message, sound, camera, item, OPEN link
            line[0x68] = 1; // repeatable
            line[0x6A] = 1; // first ANM ID
            line[0x6E] = 1; // relative
            System.Text.Encoding.ASCII.GetBytes(SignatureAnm).CopyTo(line, 0x8C);
        }

        // Type 0C: opens a merchant of 0000.MER (Flexible W-I-M System v1.0)
        private const string SignatureMerchant = "WIM1";
        private static readonly string[] kinds0C = { "Flexible W-I-M (WIM1)", "Original game (no signature)" };
        public static string[] Kinds0C { get { return System.Array.ConvertAll(kinds0C, Lang.T); } }

        public static bool IsWim1(byte[] tm) => System.Text.Encoding.ASCII.GetString(tm) == SignatureMerchant;
        public static bool IsMerchant(byte[] tm) => IsWim1(tm) || System.Text.Encoding.ASCII.GetString(tm) == "MER1";

        public static string Kind0C(byte[] tm) { return IsWim1(tm) ? Kinds0C[0] : IsMerchant(tm) ? Lang.T("Legacy Merchant (MER1)") : Kinds0C[1]; }

        /// <summary>Tree text of a Type 0C line: the merchant when the Player7z names are unlocked.</summary>
        public static string TreeName0C(byte[] line, string normalLabel)
        {
            if (!SldPreview.SaveAllExclusionUnlocked) return normalLabel;
            string marker = System.Text.Encoding.ASCII.GetString(line, 0x8C, 4);
            if (marker != SignatureMerchant && marker != "MER1") return normalLabel;
            int id = System.BitConverter.ToUInt16(line, 0x5C);
            int operation = marker == SignatureMerchant ? System.BitConverter.ToUInt16(line, 0x60) : 0;
            int eventId = System.BitConverter.ToUInt16(line, 0x5E);
            if (operation == 1 || operation == 2)
                return Lang.T(operation == 1 ? "Set merchant event" : "Clear merchant event") + " " + eventId + " (" + id + ")";
            return Lang.T("Merchant") + " " + id;
        }

        /// <summary>Makes a Type 0C line open this merchant: everything else after offset 5C is not used and has to be zero.</summary>
        public static void ConvertToMerchant(byte[] line, ushort id)
        {
            System.Array.Clear(line, 0x5C, line.Length - 0x5C);
            System.BitConverter.GetBytes(id).CopyTo(line, 0x5C);
            System.Text.Encoding.ASCII.GetBytes(SignatureMerchant).CopyTo(line, 0x8C);
        }

        // Type 02 is also used by the original game (events), so the SFD layout only exists when TM says ASFD
        private const string SignatureSfd = "ASFD";
        private static readonly string[] kinds02 = { "SFD Movie (ASFD)", "Original game (event)" };
        public static string[] Kinds02 { get { return System.Array.ConvertAll(kinds02, Lang.T); } }

        public static bool IsSfd(byte[] tm) { return System.Text.Encoding.ASCII.GetString(tm) == SignatureSfd; }

        internal static void SetSfdTrigger(byte[] line, byte trigger)
        {
            line[0x38] = trigger;
            if (trigger == 0x08 || trigger == 0x81 || trigger == 0x89)
            {
                line[0x5E] = trigger == 0x08 ? (byte)1 : (byte)0;
                line[0x5F] = 0;
            }
        }

        internal static void SetSfdRepeat(byte[] line)
        {
            if (line[0x5F] != 0) return;
            if (line[0x5E] == 1) SetSfdTrigger(line, 0x08);
            else if (line[0x5E] == 0 && line[0x38] != 0x81)
                SetSfdTrigger(line, 0x89);
        }

        internal static void SetNewAevDefaults(byte[] line, byte type)
        {
            switch (type)
            {
                case 0x02:
                    System.Array.Clear(line, 0x5C, 0x40);
                    System.Text.Encoding.ASCII.GetBytes(SignatureSfd).CopyTo(line, 0x8C);
                    line[0x4A] = 1; // Check
                    SetSfdTrigger(line, 0x89);
                    break;
                case 0x09:
                    System.Array.Clear(line, 0x5C, 0x40);
                    ConvertToCam1(line);
                    line[0x4A] = 1; // Check
                    line[0x38] = 0x89;
                    break;
                case 0x0F:
                    ConvertToAnm6(line);
                    line[0x4A] = 1;
                    line[0x38] = 0x08;
                    break;
                case 0x04:
                    line[0x38] = 0x89;
                    break;
                case 0x07:
                    line[0x38] = 0x08;
                    break;
            }
        }

        public static string Kind02(byte[] tm) { return Kinds02[IsSfd(tm) ? 0 : 1]; }

        /// <summary>TM bytes of a kind (zeros for the original game handler), null for an unknown text.</summary>
        public static byte[] Signature02(string kind)
        {
            int i = System.Array.IndexOf(Kinds02, kind);
            return i < 0 ? null : i == 0 ? System.Text.Encoding.ASCII.GetBytes(SignatureSfd) : new byte[4];
        }

        /// <summary>Tree text of a Type 02 line: the movie file when it is an SFD event and the Player7z names are unlocked.</summary>
        public static string TreeName02(byte[] tm, byte[] hh, byte[] hk, string normalLabel)
        {
            if (!SldPreview.SaveAllExclusionUnlocked || !IsSfd(tm)) { return normalLabel; }
            return "02: " + Lang.T("SFD Movie") + " " + hh[1].ToString("X2") + hh[0].ToString("X2") + ".sfd" + (hk[0] == 1 && hk[1] == 0 ? " " + Lang.T("(repeat)") : " " + Lang.T("(one time)"));
        }

        /// <summary>The help of a field in the language of the program. The lists of values are always made from the English (Fields).</summary>
        public static string Text(string key)
        {
            string text;
            return Lang.Player7z.TryGetValue(key, out text) && text.Length != 0 ? text : Fields[key];
        }

        // ----- ITA Weapon Presets v1.0

        /// <summary>
        /// Highest normal level of firepower / firing speed / reload speed / capacity of every weapon that can be tuned up
        /// (wep_level_info in bio4.exe 1.0.6). One more is the Exclusive, if the weapon has it.
        /// </summary>
        public static readonly Dictionary<ushort, byte[]> WeaponLevels = new Dictionary<ushort, byte[]>
        {
            { 0x23, new byte[] { 6, 3, 3, 6 } },
            { 0x24, new byte[] { 6, 3, 3, 6 } },
            { 0x25, new byte[] { 6, 3, 3, 6 } },
            { 0x26, new byte[] { 6, 3, 3, 6 } },
            { 0x03, new byte[] { 6, 1, 3, 6 } },
            { 0x21, new byte[] { 6, 3, 3, 6 } },
            { 0x40, new byte[] { 6, 3, 3, 6 } },
            { 0x27, new byte[] { 6, 3, 3, 6 } },
            { 0x29, new byte[] { 6, 1, 3, 4 } },
            { 0x2C, new byte[] { 6, 1, 3, 6 } },
            { 0x2D, new byte[] { 6, 1, 3, 6 } },
            { 0x94, new byte[] { 6, 1, 3, 6 } },
            { 0x2E, new byte[] { 6, 1, 3, 6 } },
            { 0x6B, new byte[] { 6, 1, 3, 6 } },
            { 0x99, new byte[] { 6, 1, 3, 6 } },
            { 0x2F, new byte[] { 6, 1, 3, 6 } },
            { 0x6C, new byte[] { 6, 1, 3, 6 } },
            { 0x51, new byte[] { 6, 1, 3, 6 } },
            { 0x30, new byte[] { 6, 1, 3, 6 } },
            { 0x32, new byte[] { 6, 1, 3, 6 } },
            { 0x3E, new byte[] { 6, 1, 3, 6 } },
            { 0x36, new byte[] { 3, 1, 2, 3 } },
            { 0xAB, new byte[] { 3, 1, 2, 3 } },
            { 0x34, new byte[] { 6, 1, 1, 6 } },
            { 0x2A, new byte[] { 3, 1, 3, 3 } },
            { 0x37, new byte[] { 6, 1, 3, 6 } },
            { 0x47, new byte[] { 6, 1, 1, 6 } },
            { 0x53, new byte[] { 6, 1, 1, 6 } },
            { 0x41, new byte[] { 1, 1, 1, 1 } },
            { 0x28, new byte[] { 1, 1, 1, 1 } },
        };

        public const int EmptyWeaponAmount = 8192;

        public static string TypeName(byte type, string normalLabel)
        {
            if (!SldPreview.SaveAllExclusionUnlocked) { return normalLabel; }
            switch (type)
            {
                case 0x07: return Lang.T("Item-Key Lock");
                case 0x09: return Lang.T("Cinematic Continuity (Player7z)");
                case 0x0C: return Lang.T("Merchant (Player7z)");
                case 0x0D: return Lang.T("Padlock and Chains / AEV-ETS (Player7z)");
                case 0x0F: return Lang.T("SMD Animation (Player7z)");
            }
            return normalLabel;
        }
    }
}
