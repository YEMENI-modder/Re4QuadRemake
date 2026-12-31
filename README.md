# Re4QuadRemake

**English** | [العربية](README.ar.md) | [Português (Brasil)](README.pt-BR.md)

[![Version](https://img.shields.io/badge/Version-2.0.0-red?style=flat-square)](https://github.com/YEMENI-modder/Re4QuadRemake/releases/latest)
![Status](https://img.shields.io/badge/Status-Active-success?style=flat-square)
[![Downloads](https://img.shields.io/github/downloads/YEMENI-modder/Re4QuadRemake/total.svg?cacheSeconds=0)](https://github.com/YEMENI-modder/Re4QuadRemake/releases)

**A 3D room editor for Resident Evil 4 Ultimate HD Edition, by YEMENI & Player7z.**

![Re4QuadRemake](screenshot.jpg)

# About

**Re4QuadRemake** is a fork of [Re4QuadExtremeEditor](https://github.com/JADERLINK/Re4QuadExtremeEditor) by **[@JADERLINK](https://github.com/JADERLINK)**, which is no longer actively maintained.

It places enemies, items, events, cameras, lights, effects and more in a room, with a 3D view that shows much of it the way the game does. The goal is **not to replace the original project**, but to extend and modernize it while keeping it familiar for existing users.

---

# Download

1. Get `Re4QuadRemake.zip` from the [latest release](https://github.com/YEMENI-modder/Re4QuadRemake/releases/latest).
2. **Extract the whole zip** to a normal folder (not `Program Files`).
3. Run `Re4QuadRemake.exe`. The Welcome Wizard sets up the language, the theme and the game folder.

### Supported platforms

- Windows 10 and 11 (.NET Framework 4.8)
- Winlator (with Wine-Mono)
- Linux / Wine (with Wine-Mono)

---

# Supported Files

| Type | Formats |
|---|---|
| Enemies, objects, items, events | ESL (also ESL.LFS), ETS, ITA, AEV |
| Locks, discarded items | AVL, OSD |
| Messages | MDT |
| Cameras, enemy routes | CAM, RTP |
| Lights, effects, SMD animations | LIT, SAR, EFF, EAR, ANM |
| Sounds | DSE, ESE, FSE |
| Collision, block areas | SAT, EAT, BLK |
| Room objects, interaction points | SMX, SHD, EMI |
| Archives | UDAS, LFS |
| Projects | `.re4qrp` |

Some of these need a mod or a patch in the game to work. AVL needs Qingsheng's DLL, and ANM belongs to Player7z's animation system.

---

# Main Shortcuts

| Keys | Action |
|---|---|
| `F3` | Select Room |
| `Ctrl + S` | Save All |
| `Ctrl + Z` / `Ctrl + Shift + Z` | Undo / Redo |
| `Ctrl + A` | Add a new object |
| `Ctrl + D` | Duplicate |
| `G` / `R` / `V` | Move / Rotate / Scale |
| `T` | Move the object to the camera |
| `Ctrl + E` | Look through the selected camera |
| `Ctrl + Shift + E` | Play the selected camera |
| `Ctrl + P` | Presets |
| `Ctrl + F` | Search in the room |
| `F4` | Options |
| `F11` | Run Game |

Most of them can be changed in the Shortcuts window.

---

# Supported Game

- **Resident Evil 4 Ultimate HD Edition (2014)**

Some formats (ITA, ETS and AEV) also open files of the 2007 version, but this project is made for the UHD release.

---

# Notes

- The project is under active development. **Keep a backup of your files.**
- The interface is in **English**, **Arabic** and **Brazilian Portuguese**. Names of enemies, items and objects stay in English.
- Found a bug? Please open an [Issue](https://github.com/YEMENI-modder/Re4QuadRemake/issues). The newest file in the `LOG\Crashes` folder next to the program helps a lot.

---

# Build

The version you download is ready to use. Build it yourself only if you want to change the code.

### On GitHub (nothing to install)

1. **Fork** the repository.
2. Open the **Actions** tab of your fork and enable the workflows.
3. Choose **Build EXE**, then **Run workflow**. It also runs by itself with every push to `main` or `master`.
4. When it is done, open the run and download **Re4QuadRemake** under **Artifacts**, at the bottom of the page. It is the ready `Re4QuadRemake.zip`.

### On Windows

1. Install [Build Tools for Visual Studio](https://visualstudio.microsoft.com/downloads/) (or Visual Studio) with **.NET desktop build tools** and the **.NET Framework 4.8 targeting pack**.
2. Download the source code and extract it.
3. Open the folder `Re4QuadRemake` and double click **`Build.bat`**. It does the same as the workflow, and downloads NuGet and the packages by itself.

### On Linux

```bash
sudo apt install mono-complete curl unzip zip
cd Re4QuadRemake
bash build.sh
```

The program that comes out runs on Windows, Wine and Winlator, not on Linux alone.

`Build.bat` and `build.sh` are in the folder `Re4QuadRemake`, next to the solution. They put the program in `bin/Release` there, and the zip for a release, `Re4QuadRemake.zip`, next to themselves.

[AGENTS.md](AGENTS.md) explains the code, for you or for your AI.

---

# Credits

### Made by

- **[YEMENI](https://github.com/YEMENI-modder)**: creator and maintainer of the fork.
- **[Player7z](https://github.com/Player7z)**: co-developer and tester, and the author of the AEV, ITA, CAM and ANM extensions the editor supports.

### Built on

- **[@JADERLINK](https://github.com/JADERLINK)**: [Re4QuadExtremeEditor](https://github.com/JADERLINK/Re4QuadExtremeEditor), the base of this program, [Re4QuadNewAge](https://github.com/JADERLINK/Re4QuadNewAge), and the BIN, TPL, SMD, UDAS, EFF, ITM and ETM tools. Part of the Brazilian Portuguese texts comes from his translation.
- **JADERLINK feat. Renzk**: [RE4QuadUltimateEditor](https://github.com/JADERLINK/RE4QuadUltimateEditor).
- **Rxuf**: [Re4QuadNewAge-Modded](https://github.com/Nawafxxxr/Re4QuadNewAge-Modded). Large parts, such as RTP and CAM, came from it.
- **David Benepe (DavidSM64)**: [Quad64](https://github.com/DavidSM64/Quad64), the editor the first Quad grew from.

### Special thanks

- **[@r3nzk](https://github.com/r3nzk)**: [Re4QuadX](https://github.com/r3nzk/Re4QuadX), which inspired the Gizmo and several ideas.
- **[@mualzahrani-wq](https://github.com/mualzahrani-wq)**: [the Dark Mode](https://github.com/mualzahrani-wq/Re4QuadExtremeEditor) that inspired this one.
- **Mr.Curious** and **Son of Persia**: tutorials, tools and research on the file formats.
- **[emoose](https://github.com/emoose/re4-research)**: research on the game, LFS and re4mdt. **Thief1987** and **Zatarita**: the MDT text format and codes.
- **[Lordvinc](https://github.com/Lordvinc)**: English translation of the original editor.
- **Cedric Guillemet**: [ImGuizmo](https://github.com/CedricGuillemet/ImGuizmo), the look and feel of the Gizmo.

### Beta testers

Player7z, rekoodai, Wizx, AWK (Ayman), L7N, Botato, Kaiyo, Omar, Willow, Samer, and many more.

The full list, with libraries, fonts and their licenses, is in the program (`F1`) and in the `Licenses` folder.

### AI-assisted development

Approximately **98%** of the code was written with AI: **Claude Sonnet 5 to 5.6** and **Claude Opus 5.6**, and **Codex** for Player7z's parts.

Ideas, decisions, testing in the game and integration are by **YEMENI** and **Player7z**.

---

# License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for more information.
