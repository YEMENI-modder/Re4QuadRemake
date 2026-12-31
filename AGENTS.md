# AGENTS.md

A guide to the code of **Re4QuadRemake** for AI agents (Claude, Codex, Copilot, ...) and for anyone who wants to understand, change or fork the project. Read sections 1 to 4 before you change anything, then the part of section 6 to 9 that belongs to your task. The code is the truth: if this file and the code disagree, trust the code and fix this file.

**Contents:** 1 Project · 2 Rules · 3 Build and test · 4 Where things are · 5 Core concepts · 6 Recipes · 7 File formats · 8 Subsystems · 9 Player7z patches · 10 Traps · 11 Releases and updates · 12 Not verified / open work

---

**Paths:** the source code is in the folder `Re4QuadRemake/` of the repository. Every path in this file starts there (`src/...` is `Re4QuadRemake/src/...`), except `.github/`, `README*.md`, `CHANGELOG.md`, `LICENSE` and this file, which are in the root. Run the commands of this file inside `Re4QuadRemake/`.

---

## 1. Project

Re4QuadRemake is a 3D room editor for **Resident Evil 4 Ultimate HD Edition (2014, "UHD")**. It opens the binary files of a room (enemies, items, events, cameras, lights, effects, collision, sounds, messages...), shows them in a tree, a property grid and an OpenGL view, and writes them back.

- **Maintainer:** YEMENI (`YEMENI-modder`). **Co-developer and tester:** Player7z. Repository: https://github.com/YEMENI-modder/Re4QuadRemake
- **Origin:** fork of Re4QuadExtremeEditor (JADERLINK). The root namespace is still `Re4QuadExtremeEditor`; the assembly is `Re4QuadRemake`.
- **Stack:** C# 7.3, .NET Framework 4.8, WinForms, OpenTK 3.3.3 + OpenTK.GLControl 3.3.3, Newtonsoft.Json 13.0.4, RealTaiizor 3.8.2.1, PowerLib.WinForms 1.0.10.
- **Runs on:** Windows 10/11, Winlator on Android (Wine-Mono), Linux with Wine-Mono. Many users run it on Winlator, so slow or fragile UI there is a real bug.
- **License:** MIT. Third party licenses are in `Licenses/`.

## 2. Rules

### Working on a task

- Reply to the person in their own language. Names of formats, enemies, items and code stay in English.
- Do what was asked. Offer extras, do not add them.
- Make **targeted edits**. Do not rewrite or reformat whole files: small diffs are easy to review and merge.
- List the new and the changed files, and say if `Re4QuadRemake.csproj` changed.
- Say plainly what was tested and what was not. "It compiles" is not "it works in the game". Someone has to try it on Windows, on Winlator, or in the game before you say so.
- Do not upgrade packages, change the version number or delete code as a side effect of another task. OpenTK stays on 3.x: 4.x breaks the API everywhere.
- Tell people to back up their game files before they test a change that saves files.

### Contributing to the main repository

- One topic for each pull request, with what changed, why, and how it was tested.
- Discuss a new format, a big change of the interface or a new dependency in an Issue first.
- Keep the credits and the license files. Code or data from another project needs its license in `Licenses/` and a line in the Credits window.
- Do not commit files of the game (models, textures, room files, `bio4.exe`).
- Forks are welcome under the MIT License: keep the copyright notices, and change the repository name in `UpdateChecker.cs`, or your version will offer the updates of this one.

### Code

- **C# 7.3 only.** No `using var`, switch expressions, `??=`, ranges, records, target-typed `new()`, nullable reference types, or `?:` between different types without a cast. No `unsafe`.
- **Every new `.cs` file needs its own line in `Re4QuadRemake.csproj`** (old style project, backslash paths): `<Compile Include="src\Class\NewFile.cs" />`. A file without it is silently not built. A new part of the main window needs:
  ```xml
  <Compile Include="src\Forms\MainForm.Name.cs">
    <SubType>Form</SubType>
    <DependentUpon>MainForm.cs</DependentUpon>
  </Compile>
  ```
  Files in `Add-ons\data`, `Add-ons\lang` and `Licenses` are included by wildcard.
- **Comments are in English**, short, and say why. Older Portuguese comments from the original may stay.
- Match the style around the code. Prefer a new `MainForm.*.cs` partial over growing `MainForm.cs`.

### Text in the interface

No text that the user sees may be hardcoded. Two ways:

1. **`Lang.T("English text")`** for new text. The key is the English text itself. With values: `Lang.T("Could not write {0}", name)`. Add it to the section `Strings` of **all three** files: `Add-ons/lang/English.json`, `Arabic.json`, `Portuguese.json`. Numbered texts are written once: `"Item {0} ID"` covers `Item 1 ID`, `Item 2 ID`...
2. **`Lang.GetText(eLang.Key)`** (interface) or `aLang` (property names and descriptions) for the older style: the key in `src/Class/Enums/eLang.cs` or `aLang.cs`, the English default in `src/Lang.cs`, and the text in all three JSON files.

- The three files must have the same keys and the same `{0}` placeholders. A missing key falls back to English (`Lang.MissingStrings` collects them).
- Names of enemies, items, objects, file formats, products and people are not translated.
- Text must never be stored translated in a `static readonly` field: the language changes without a restart. Use a property (`=>`) or compare `Lang.Version`.
- A text that goes through `string.Format` must not contain other braces, such as `{NewLine}`.
- In `*.Designer.cs` write the full name `Re4QuadExtremeEditor.src.Lang.GetText(...)`, and add the line to `StartUpdateTranslation()` of that form too.

### Look of the interface

- **No plain WinForms controls** for these: `Button` → `PowerLib.WinForms.Controls.XButton` (easiest: `PresetUi.AutoButton(text, action, primary)`), `CheckBox` → `ReaLTaiizor.Controls.HopeCheckBox` or `src/Controls/XToggle`, `TextBox` → `ReaLTaiizor.Controls.HopeTextBox`. Only the splash screen is an exception.
- `XButton` is sealed, cannot be an `AcceptButton` / `CancelButton` (use `PresetUi.SetKeys`), and does not fade its text when disabled (set `ForeColor`).
- **Fonts only through `AppFonts`** (`Inter`, `JetBrainsMono`, `TreeFont`, `WithStyle`). The embedded fonts exist only in one bold weight: `new Font(family, size)` throws.
- **Colors only through `DarkMode` / `PresetUi`.** A dark background is `DarkMode.Shade(n)`, never `Color.FromArgb(n, n, n)`, so the pink theme works. Call `DarkMode.Apply(form)` or `PresetUi.ApplyTheme(form)`.
- Use `src/MessageBox.cs`, not `System.Windows.Forms.MessageBox`: it picks the owner window and hides the loading window.
- Open dialogs inside `using`.

### Public texts

- Features behind `SldPreview.IsHiddenType` or `Globals.EditMapModeAvailable` are not released yet. Do not describe them in the README files or release notes.
- The program always says openly that it was made with AI (Credits, README).
- `CHANGELOG.md` is the log of Player7z's changes. `README.md`, `README.ar.md` and `README.pt-BR.md` are for users: change all three together.

## 3. Build and test

**Official build:** GitHub Actions, `.github/workflows/main.yml`, on `windows-latest`, in the folder `Re4QuadRemake`: `nuget restore Re4QuadRemake.sln`, then `msbuild Re4QuadRemake.sln /p:Configuration=Release /p:Platform="Any CPU"`. The result is the artifact `Re4QuadRemake` of the run, the same zip as a release. The `packages` folder is not in the repository, `nuget restore` creates it.

**On Windows:** `Build.bat` does the same as the workflow and makes the same zip (`Build.bat nopause` for scripts). Or open the `.sln` in Visual Studio with the .NET Framework 4.8 targeting pack.

**On Linux:** `bash build.sh`. It downloads the packages, builds with `xbuild` of Mono and the Roslyn compiler (Mono's own `mcs` cannot build this code), and makes the zip. If you change how the release is packed, change `main.yml`, `Build.bat` and `build.sh` together.

A fork can use the workflow as it is: it runs on a push to `main` or `master`, or by hand.

**AI agent in a Linux sandbox: `Quad-Test-Kit/`** (beside `Re4QuadRemake/`, no Visual Studio, no NuGet). It builds the real source, starts the program on a virtual screen, takes pictures of it and runs tests. Read `Quad-Test-Kit/GUIDE.md` first.

```bash
cd Quad-Test-Kit
bash setup.sh                          # once: Mono, a virtual screen, software OpenGL
python3 build.py ..                    # must say "0 errors"
python3 build.py .. --test             # the same + run/, the copy for the pictures and tests
bash shot.sh Arabic Dark               # pictures of the windows in shots/
bash run_test.sh tests/Example.cs file.AEV
```

After every change: build, start it, try the change itself. If the interface changed, open the pictures, look at them, and send them to YEMENI (he works on a phone and cannot see it otherwise). If a step fails, show him the error; do not say that the program cannot run here before you tried. The kit uses Mono and stand-ins for PowerLib and ReaLTaiizor: it is not Windows, not Winlator and not the game, so say what was tested where. `run/`, `work/` and `shots/` are not committed, and the kit never goes into the release zip.

**Without internet** (typical for an AI sandbox): compile the files listed in the csproj with Roslyn and `-langversion:7.3`, against Mono's 4.8 reference assemblies and the real NuGet DLLs. Never check with `-langversion:latest`: it accepts code that GitHub refuses. Mono can run many windows under Xvfb, but it is not Windows and not Wine-Mono.

Before you hand in a change:

1. It compiles with 0 errors, and every `.cs` in `src` is in the csproj:
   ```bash
   git ls-files 'src/*.cs' | tr '/' '\\' | while read -r f; do grep -qF "\"$f\"" Re4QuadRemake.csproj || echo "NOT IN CSPROJ: $f"; done
   ```
2. The three language files have the same keys:
   ```bash
   python3 - <<'PY'
   import json
   def keys(o, p=()):
       for k, v in o.items():
           if isinstance(v, dict): yield from keys(v, p + (k,))
           else: yield p + (k,)
   read = lambda n: set(keys(json.load(open(f'Add-ons/lang/{n}.json', encoding='utf-8-sig'))))
   en = read('English')
   for n in ('Arabic', 'Portuguese'): print(n, sorted(en ^ read(n)) or 'ok')
   PY
   ```
3. For a file format: open → save without a change must give **the same bytes**. Then edit, undo, save, reopen.
4. Test with two rooms open, with Undo, and with every language if you added text.

## 4. Where things are

```
In the root of the repository:
.github/workflows/main.yml    builds and uploads the program as an artifact of the run
README.md .ar .pt-BR, AGENTS.md, CHANGELOG.md, LICENSE, screenshot.jpg

In Re4QuadRemake/:
Re4QuadRemake.csproj / .sln   old style project; packages.config, App.config
Build.bat, build.sh           the build of the workflow on your own computer
../Quad-Test-Kit/             build, pictures and tests in a Linux sandbox (GUIDE.md), for AI agents
Add-ons/data/                 lists and models that ship with the program → <exe>\data
Add-ons/lang/                 LangList.json, English, Arabic, Portuguese → <exe>\lang
Licenses/                     every license; the Credits window shows all of them
Resources/                    shaders, images
third_party/                  vendored source and fonts (DATUDAS_TOOL, RE4LFS, EFF_FILE, ITM_ETM_Tool,
                              UHD_BIN_TPL, UhdScenarioSMD, PMD, DDS, TGA, SimpleEndianBinaryIO)
src/
  Program.cs                  Main → Run; applies a pending update before any DLL loads
  Globals.cs                  settings and state while running; colors; render switches
  Consts.cs                   paths, node names, limits
  DataBase.cs                 the open files (File*), tree nodes (Node*), SelectedNodes, HiddenNodes
  Utils.cs                    start-up, config <-> Globals, finding files of a room
  TheRender.cs                everything that is drawn, and the picking pass
  Lang.cs, Player7zHelp.cs    texts; help of the Player7z fields
  SldPreview.cs               SLD preview, and what the developer name unlocks
  SmdEditor.cs, CollisionRender.cs, CamZoneRender.cs
  DarkMode.cs, AppFonts.cs, ArabicFont.cs, MessageBox.cs, CrashLog.cs
  Forms/MainForm.cs           main window; split into partials:
    .Menus .DragDrop .Selection .Language .Session .Recovery .EditStatus .LineClipboard .RunGame
    .RoomTabs (several rooms) .RoomBanks (SideLoading) .RoomTools .EntryLinks (linked rows)
    .Cam .CamLink .Collision .Mdt .Anm .AnmTimeline
    .EditMap .Map .Maps .Parts (Edit Map Mode)
  Forms/                      Options, WelcomeWizard, SelectRoom, AddNewObj, PresetManager, MdtEditor,
                              MultiSelectEditor, Shortcuts, Credits, Update*, PresetUi (shared drawing)
  Forms/MultiselectTree/      the object tree
  Controls/                   ObjectMoveControl, CameraMoveControl, OrientationControl, XToggle, UvCanvas...
  JSON/                       Configs + ConfigsFile (settings), language, model and room lists, presets
  Class/
    FileManager.cs            LoadFile* / SaveFile* / New* / Clear* of every format
    Files/                    one group class per format: raw bytes + typed get / set
    MyProperty/               property grid classes, converters, drop-downs; PropertyFactory.cs
    ObjMethods/               delegates between tree, properties, drawing and moving
    TreeNodeObj/              Object3D (one row) and one NodeGroup per format
    Enums/                    GroupType, eLang, aLang...
    UndoManager.cs, StateMemento.cs, ProjectManager.cs, SafeFileWriter.cs, ShortcutManager.cs
    Preset/                   presets, copy / paste / move between rooms, EffTransfer
    Room*.cs, Model3D.cs, ItmModels.cs, EtmModels.cs, EmModels.cs, EmArchive.cs, GameFile.cs, PackFiles.cs
    Re4Lit/ Re4Eff/ SMX/ Anim/ Map/   game-like lighting, effects, materials, animation, map editing
    Gizmo.cs, GizmoTool.cs, GizmoRotation.cs, SubSelection.cs, MoveObj.cs, Camera.cs
    UpdateChecker.cs, UpdateFiles.cs
```

## 5. Core concepts

- **Group:** each open file is one object in `src/Class/Files` (for example `File_MDT_Group`). It keeps the **raw bytes** of every entry and changes only the edited bytes. Unknown bytes always survive.
- **Node:** a row of the tree is an `Object3D` with `Group` (`GroupType`) and `ObjLineRef` (internal id). Internal ids are stable while the file is open; they are **not** the position in the file nor the game index.
- **Property object:** `PropertyFactory.Create(node, updateMethods)` is the only place that turns a node into its property class. The main window and the multi-select editor both use it.
- **Units:** the view uses game units / 100. Coordinates in files are game units, where 1000 is one meter. Vertex transforms of room models run on the CPU on purpose.
- **Trigger zones** (AEV, SAR, EAR, FSE, most ITA) share `BaseTriggerZoneGroup`. In the `pos[]` array: `0` zero, `1-4` corners, `5` radius / true Y / height, `6` center.
- **Several rooms** (`Class/Map/OpenMaps.cs`): only one map is active in `DataBase` / `Globals`; the others wait with their files, nodes, hidden rows, camera and undo. Switching calls `LeaveMap` and `EnterMap`. Anything cached by object id must be cleared in `OpenMaps.Redraw`. The same file cannot be open in two maps, except the ESL of a chapter: rooms of one chapter share one `FileEnemyEslGroup`.
- **Undo** (`UndoManager`): wrap a change in `UndoManager.Track` or a transaction; one user action = one step. `StateMemento` compares the fields of the groups. Undo after Clear uses the project snapshot, so a format that is missing in `ProjectManager` is lost by it.
- **Picking:** `TheRender.RenderToSelect` draws every object in a color that is its number, in three layers (surfaces and zones, effects and lights, objects). `MainForm.PickedList` maps list numbers 1 to 29 to nodes; 90 and up are parts of an object (`SubSelection`). What `Render` draws must be drawn at the same place and size there: share the pose functions.
- **Hidden rows:** `H` puts a node in `DataBase.HiddenNodes`; every render loop skips them. If a loop counts a grid position with `i`, increase `i` before the skip.
- **Settings:** a property in `JSON/Configs.cs`, read and written in `JSON/ConfigsFile.cs`, copied to `Globals` in `Utils.cs`.
- **Logs:** `CrashLog` writes `LOG\Crashes\Quad-*.txt` next to the program. The EFF / LIT / EMXX logs go through `DevLog` and are off by default.

## 6. Recipes

### Add a file format

Follow a small, living one: **OSD**, or **MDT** for a format without 3D objects. `grep -rn "GroupType.OSD\|FileOSD" src` gives the full list of places:

1. `Enums/GroupType.cs`, `Consts.cs` (node name), `DataBase.cs` (file and node), `Globals.cs` (path, render switch, colors), `Utils.cs` (nodes, finding the file of a room).
2. `Files/File_X_Group.cs`, `TreeNodeObj/NewAge_X_NodeGroup.cs`, `MyProperty/NewAge_X_Property.cs`, `PropertyFactory.cs`.
3. `FileManager.cs`: load, save, new, clear.
4. `MainForm`: New / Open / Save / Save As / Clear / Hide, Save All, `DropLoaders` in `MainForm.DragDrop.cs`, session, and `SelectRoomForm` (Load Files).
5. `ProjectManager.cs`: a new `BlockId`. **Never reuse or renumber one**: old projects would break. Used: 0 to 27.
6. `UndoManager.cs`, `OpenMaps.cs`, `AddNewObjForm.cs`, `Preset/PresetService.cs`.
7. With 3D objects: `TheRender.cs` twice (`Render` and `ToSelect`), a free number in `PickedList`, `GizmoRotation.Of`, `ObjectMoveControl`.
8. Texts in three languages, all new files in the csproj, byte-identical save test.

### Save a file

Always through `SafeFileWriter.Save(path, stream => ...)`: it writes `name.saving` and replaces the original only when everything was written. Never `FileInfo.Create()` on a game file. In `MainForm`, a save dialog uses `SaveFromDialog`, Save As uses `ShowSaveAs`, Save uses `SaveNewAgeFile`. `unsavedFiles` stops the exit when something failed. Save All saves **only the active map**.

### Open a file

Everything goes through `OpenFile` in `MainForm.DragDrop.cs`. Do not call `FileInfo` or `GetFullPath` with an empty path.

### Add an option, a View item, a shortcut

- **Option:** settings as in section 5, the control in `OptionsForm`, and if it belongs there, a line with `AddToggle` / `AddCombo` and one in `SaveAndFinish` in `WelcomeWizardForm`.
- **View item:** it is saved and restored by itself ("Save Show options" clicks it at start). If the click asks something or does work, add it to `MainForm.IsShowOptionAction`.
- **Shortcut:** `ShortcutKeys` of a menu item is found by itself. A single letter or a key without a menu item needs `AddManual` in `ShortcutManager.Initialize` and an `Is(...)` check in `MainForm_KeyDown`. Shortcuts are saved in `data\Shortcuts.cfg`.

### Add a credit or a language

- Credit: an `Entry` or `Row` line in `CreditsForm.cs` with a `Credits_*` text. A license is only a file in `Licenses/`.
- Language: a complete JSON file in `Add-ons/lang` and a line in `LangList.json`. No code is needed for a Latin script. Arabic swaps the font for `LangID == "Arabic"` (`AppFonts`, `ArabicFont`).

## 7. File formats

All UHD, little endian. "Entry" is one row of the tree.

| Format | What it is | Notes |
|---|---|---|
| ESL | Enemies of a chapter | 256 fixed rows of 32 bytes; Delete clears a row. Also `.esl.lfs`. `EmleonRoomTable` in `MainForm.cs` says which file a room uses |
| ETS | Placed objects (doors, barrels, glass) | UHD 40 bytes, Classic (2007) 64 |
| ITA | Items, and "snakes" / enemies from items | UHD 156 bytes, Classic 176; same class as AEV (`FileSpecialGroup`) |
| AEV | Events and trigger zones | UHD 156 bytes, Classic 160. The fields after 0x5C change with the type (`TypeFields` in `SpecialProperty.cs`) |
| DSE / FSE / ESE | Door, floor and environment sounds | FSE 132 bytes, ESE 44 |
| SAR / EAR | Zones for lights / effects | One class, `File_ESAR_Group`; 216 / 152 bytes |
| EMI | Interaction points | Only partly understood |
| LIT | Light groups and lights | |
| EFF | Effects, tables 0 to 9 | `File_EFFBLOB_Group` |
| CAM | Cameras, keyframes, zones | Files of 2007 are detected (`WideVectors`) |
| RTP | Enemy routes: nodes and links | 16 bytes per node |
| AVL | Locks of AEV doors | Needs the DLL of Qingsheng. The original format has 128-byte blocks found by text |
| OSD | Discard Items | Read exactly like the original tool |
| MDT | Messages, up to 8 languages | AEV, ITA and AVL point to message numbers |
| ANM | SMD animations (Player7z) | `ANM6`: 16-byte header + 840 bytes each, 256 at most |
| SMX | Materials, light switches, swing / rotation | 144 bytes |
| SHD / BLK | Static objects / block areas | |
| SAT / EAT | Collision of bodies / of bullets | One class, `File_Collision_Group` (`IsEat`) |
| SMD, BIN, TPL, PACK | Room map, models, texture lists, images | See Edit Map Mode |
| PMD | Models of the 2007 version and of Xfile | |
| UDAS | Archive of a room | `UdasConverter`, `UdasBatchProcessor`, `third_party/DATUDAS_TOOL` |
| LFS | Compression around any file | `Re4LfsConverter`, `third_party/RE4LFS`; written in C#, no external tool |
| .re4qrp | Project | `ProjectManager` |

**Field offsets checked in `bio4.exe` 1.0.6**

- **ESE:** `00` bit0 enabled, `01` number, `02` bit0 no position, `04` position, `10` u16 bank, `14` u16 sound, `18` u16 interval in frames (max 1023), `1A` u16 delay in 1/64 frame, `1E` s16 play count, `20` / `22` random interval.
- **FSE:** `00` bit0 enabled, `01` type (0 floor, 1 mute, 2 music, 3 indoor), `02` number, `03` group, `14` zone. Type 0: `44` step set, `45` effect, `46` shells, `47` use bits. Type 2: `44` tracks, `45` action, `46` / `47` volume, `48` / `4C` fade, `50` bank, `52` song, `54` song fade.
- **SAR:** `02` light of the player, `03` of enemies, `39` of the partner (255 = none), `38` s8 power in %.
- **EAR and EFF:** `02` of an EAR zone is its number, 0 to 31. Line N of EFF Table 2 belongs to Effect Group N of Table 8, and its bytes `02` name the zone; `FFFF` = everywhere (`EarLinks.cs`).
- **CAM:** the trigger type that counts is Table2 `+03` (bits: Normal 1, Battle 2, Event 4, Door 8, Once 16, Ahead 32, Direct 64, Dislgt 128); both copies are written. Table2 `+01` is the area number and the LIT group, `+08` the characters. Buffer3 is the roll in radians, not zoom. Type 8 has 24 positions but 12 targets, rolls and FOVs. Events use the camera ID minus 1 and take the first match. The corners of a zone must go round in one direction.
- **ITA ↔ AEV link:** both hold `XX EA`, in ITA at 0x58 (QO), in AEV at 0x98 (TQ) (`SnakeAevConverter`). TG = `00 00 13 01` in an AEV means an enemy of room R113 (`FileSpecialGroup.LinkedRoom`).
- **Speed and scale:** ESL and ITA store a percentage, 0 means 100%. ITA speed is one byte.
- **SAT / EAT face:** 52 bytes: A `00`, B `0C`, C `18`, normal `24`, Blue `30`, Green `31`, Red `32`, block `33`. Yellow (shared edges), edges and the group tree are rebuilt on save by `CollisionPacker`.
- **LIT:** the raw offset is the offset in the game's `cLight` minus `0x0C`.
- **LFS:** LZX with a 128 KB window; every 64 KB chunk stands alone and ends with 5 zero bytes. The game opens `name.lfs` before `name`.

## 8. Subsystems

**Game models.** Nothing is cached on disk. `GameFile.Open` reads a file or its `.lfs`; ITM, ETM and `EmXX.udas` models load when they are first drawn, within `ModelLoadBudget` (12 ms per frame). Ask for one model with `TryGetValue`, never loop over all. Do not call `Shader.Use()` while loading. Textures come from `BIO4\ImagePackHD`, then the folders in `PackFiles.cs`. Delete textures with `GL.DeleteTexture`, vertex arrays with `GL.DeleteVertexArray`, only VBO / EBO with `GL.DeleteBuffer`.

**Enemy animation, weapons and effects** need the source EmXX.udas; turning them on with Xfile asks to switch (`UseGameEnemies`). `EmAnimator` and `FcvFile` play, `EmWeapons` equips by the ESL bytes, `EnemyEffects` follows the `EstSet_0` calls of the game. The texture numbers of effects are shared by all EFF files, and the core EFF registers first.

**LIT, Show In Game** (`Class/Re4Lit`). Lighting is baked on the CPU by `Room.UpdateInGameLighting` when the data changes, or 30 times per second with animated lights. Parent 02 = SMD line by SMX ID; 03 = position of the ETS; 04 cannot be known from files. Attributes: Flicker 1, Wave 2, Spot Rotate 3, Shadow 4 (nothing), Path 5 (curves in `Core.udas`), Fade 6, Shine 7, Aim At Enemy 8, Fade Out 0x10. `LitScreenFilter` does Focus, Blur and Contrast.

**EFF** (`Class/Re4Eff`): `EffInGame` simulates and draws, `EffPlayback` runs everything with its delays, models come from Table 4.

**CAM:** `CamPlayer` plays Type 6 at 30 fps with the curve of the game. Camera View locks the free camera and the CAM together in both directions. `File_CAM_Check` reports problems, it never blocks saving.

**Gizmo:** `Gizmo.cs` is only math and drawing. `GizmoTool` applies it, always from the start of the drag. A CAM moves its positions, targets or both through `SubSelection`.

**Collision corners:** `CollisionCorners.cs`; the normal is recomputed from the bytes at the start of the drag, so a face does not flip.

**Links in the tree** (`MainForm.EntryLinks.cs`, `RefreshLinkedEntries`): which event, item, enemy, camera or effect belongs to which. A new kind of link goes there.

**Presets and copy / paste** (`Class/Preset`): objects are stored as raw lines (`FormatVersion` 2) and get free indices; links inside one preset are repaired. Copy / Move To Another Map uses the same code, and `EffTransfer` brings textures, models and paths.

**MDT** (`File_MDT_Group`, `MdtText`, `MdtEditorForm`): opens by itself beside AEV, ITA or AVL. Text codes: `{NewLine}`, `{Color:1}`, or `{0x0300}`. Languages that were not edited are copied byte for byte. Removing a message shifts the later numbers, so the program asks. Japanese and Chinese are kept but not shown.

**SideLoading banks** (`RoomBank.cs`, `MainForm.RoomBanks.cs`): numbered files `0000`, `0001`... of the Player7z loader; one bank is active in the view.

**Room Tools:** Search Room, Room Check, Review Unsaved Changes, Recover Unsaved Files.

**Multi-select editor:** shows every writable property; exceptions in `MultiSelectGroup.Excluded`. A value out of range stops the change, it never wraps.

**Loading window:** runs on its own thread and must not take the focus (`WS_EX_NOACTIVATE`). No `TopMost = true`.

**Edit Map Mode** (`MainForm.EditMap / Map / Maps / Parts.cs`, `Class/Map`): edits SMD, BIN, TPL and PACK. It is finished code that is **switched off** by `Globals.EditMapModeAvailable = false` until its own update, so it is not dead code. Its rules:
- `SmdModel.Bin` is replaced as a whole array, never changed in place (`MapTools.SetMesh`).
- While `ModelsChanged` is false the file is saved with its original bytes.
- Each action goes through `RunMapChange` (one undo step; a failure rolls back); a refusal is a `MapException` with translated text.
- Limits: 255 models; 248 textures for the map **and** the shared SMD together; SMX ID up to 249 (`FE` = no entry, `FF` = not created). Type bit 0x01 objects are moved by the game code, and the room crashes without them.
- The PACK is not part of Undo nor of `.re4qrp`.

**Developer name** (Options > Developer, `SldPreview`): decides which modder features are offered. SLD (`File_SLD_Group`), the second AVL format (`AvlV8`) and two extra OSD operations are not released yet: keep them behind their checks. The Player7z set is the default.

## 9. Player7z patches

They need his patches in the game; the program only edits the files. Texts and value lists are in `Player7zHelp.cs`, translated in the section `Player7z` of the language files. Values there are **raw bytes** (`0100` = 1), and the drop-downs are built from the English lines with `XXXX =`.

The marker at offset `8C` of an AEV decides the layout; without it the original names are shown.

| AEV type | Marker | Meaning |
|---|---|---|
| 02 | `ASFD` | Movie from `BIO4\SideLoad\Room\rXXX\NNNN.sfd` |
| 04 | none | Enemy group trigger; HH mode, HK group in the ESL |
| 07 | none | Item-Key Lock |
| 09 | `CAM1` | Cinematic Continuity; `ANM6` here is the old layout |
| 0C | `MER1`, `WIM1` | Merchant. Only the names in the `.MER` file are read (`MerchantFile.cs`) |
| 0D | `LOK1`, `LOK2`, `LOK3`, `ETS1` | Padlocks and chains (`BadLock.cs`), or an ETS controller |
| 0F | `ANM6` | Plays a record of `0000.ANM` |

- Picking a kind in the list converts the entry (`ConvertToLok3`, `ConvertToCam1`, `ConvertToAnm6`) and clears its reserved fields.
- **ITA Weapon Presets:** bytes `98` to `9B` = firepower, firing speed, reload, capacity; all 0 = normal pickup. `7C` is then the starting ammo.
- **CAM visibility controls:** marker `DE DE` at `+14` in the 12 raw bytes of a Type 6 camera.
- **ANM:** `File_ANM_Group.Check` has the rules of the patch. One bad record and the game refuses the whole file.

## 10. Traps that already cost time

- **WinForms on Wine-Mono:** a long wrapping label plus nested layout panels froze a window on Winlator. Keep new windows simple: one `Panel`, fixed positions, lines painted with `PresetUi.DrawLine`. Update or rename a running exe or dll, never write over it.
- **Property grid lists:** `GetStandardValues` must return values of the property's own type (`byte`, `ushort`...). Strings crash on .NET and pass on Mono.
- **Windows asks the tree to draw rows at (0,0)** that are off screen; `OnDrawNode` ignores them.
- **`TheRender.ResetState`** sets every GL state at the start of a frame. A leaked `CullFace` made models disappear.
- **Start order:** `GlControl_Load` runs before `MainForm_Load`, so models are loaded before the wizard shows.
- **Fields of `UpdateMethods`** must be set in `MainForm.cs`. A null one crashed every edit of several formats.
- **The lists `allTreeGroups`** are taken at the end of the constructor, after every node exists.
- **Clear and Undo:** a format that is not in `ProjectManager` disappears with the first Ctrl+Z after a Clear.
- **Clear of shared textures:** `ItmModels.Clear` must reload the enemies too, or they turn black.
- **Comments of decompiled game code** are sometimes wrong. Check important values in the binary.

## 11. Releases and updates

- The version is in `Properties/AssemblyInfo.cs`, `src/Class/MyProperty/NoneProperty.cs`, and the window title in `src/Lang.cs` and the three language files. The maintainer sets it for the official releases.
- A release has a tag like `V2.0.0.0`, equal to `AssemblyVersion`, and the asset `Re4QuadRemake.zip` with one top folder `Re4QuadRemake/`.
- **All DLLs go into `DLLS New` inside the zip.** Version 1.0.1 copies the zip over itself while running and stops at a DLL in use. The new exe moves them into place at start (`UpdateFiles.ApplyPending`). The workflow builds the zip this way.
- `Program.Run` must stay a separate method: if its code goes back into `Main`, .NET loads the old OpenTK before the DLLs are replaced.
- From 2.0.0 on, `UpdateChecker` downloads and `UpdateFiles.Install` renames the running files to `.old`, copies the new ones and offers a restart.
- The workflow makes no release. A person downloads the artifact, tests it, and puts it in a release by hand.

## 12. Not verified, open work

- Not tested inside the game: SAT / EAT saving, Edit Map Mode, `Light this Object`, CAM corrections that come from reading the code.
- The Brazilian Portuguese texts are partly from JADERLINK's translation and partly from AI, without a native reviewer.
- Approximations: FIRST_CHILD animations move the whole model; the place of blood effects is fixed; lights with parent 04 stay where they are.
- Planned: the Edit Map Mode update. Useful to have: one source for the version number.

---

**Keep this file current.** When you add a format, a subsystem, a rule or hit a new trap, change the matching section together with the code. Describe how things are now, not the history. No secrets or private information here: this file is public.
