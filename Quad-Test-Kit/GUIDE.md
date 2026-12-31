# Quad Test Kit

Build, run and photograph **Re4QuadRemake** inside a Linux sandbox (Ubuntu), without Visual Studio and without NuGet. Written for an AI agent; YEMENI is on a phone and cannot run any of this himself, so do it for him.

## Start

```bash
bash setup.sh                                   # once: installs Mono, a virtual screen, OpenGL in software
python3 build.py <project>                      # compile check of the real source: must say "0 errors"
python3 build.py <project> --test               # the same + makes run/, the program for the tests
bash shot.sh English Dark                       # pictures of the windows in shots/   (Arabic, Portuguese / Light, Pink)
bash shot.sh Arabic Pink room/0000.AEV          # the same with game files open
bash run_test.sh tests/Example.cs room/0000.AEV # open, save, compare the bytes
```

`<project>` is the folder with `Re4QuadRemake.csproj`, or the one above it. In this repository: `..` from inside this folder. If `apt` cannot reach the internet, say so to the user instead of skipping the tests.

## How to work with it

1. After **every** change: `build.py` must say `0 errors`, `in csproj but missing: []` and `in src but NOT in csproj: []`.
2. Changed something that can be seen? Run `build.py --test`, then `shot.sh`, **open the pictures with your image tool and look at them**, and send the useful ones to the user.
3. Changed how something works? Write a test in `tests/`. Copy `Example.cs`, rename the file and its class, and run `build.py --test` again (it opens the internal classes for the names in `tests/`).
4. Changed a file format: open and save without a change must give the same bytes. Then edit, undo, save, reopen.
5. After each edit of the source the tests need a new `build.py --test`. `run/` is a copy.

A new window for the pictures: one `Window("name", () => new TheForm());` line in `Shot.cs`.

In a test, the private members of the main window are reached by name: `Call("toolStripMenuItemSaveAll_Click", null, null)`, `Field("propertyGridObjs")`, `Open(path)`. Use `Wait(ms)` after an action, so that the window can work. Windows that open by themselves are printed and closed with Cancel; to answer one, call `watcher.Stop()` first and handle it yourself.

## What it is, and what it is not

- `stubs.cs` replaces **PowerLib.WinForms** and **ReaLTaiizor** (they come from NuGet). The buttons, check boxes and text boxes look plainer than the real ones, and a few texts can be cut that are fine in the real program. A property that the source uses and the stub does not have is a compile error: check that it exists in the real library, then add it to `stubs.cs`.
- `build.py --test` works on a copy: it removes a few property grid colors that Mono does not have. The real source is never changed.
- Mono's property grid raises `SelectedObjectsChanged` without end, so the tests remove that handler. Update the grid yourself with `Call(...)` when a test needs it.
- The version shows as 0.0.0, because `Properties/AssemblyInfo.cs` is not compiled here.
- The menus and the property grid have other colors than on Windows. Do not "fix" those from a picture.
- Paths with `\` are single file names on Linux; `build.py` makes links for them in `run/`. If the program does not find a file, look there first.
- No enemies, items or textures of the game are in the kit. They only show with the game folder set (`Globals.DirectoryUHDRE4`) and files from the user.
- This is Linux Mono. It is **not** Windows, not Winlator, not the game. Always tell the user what was tested here and what was not.

## Files

`compiler/` Roslyn C# compiler (MIT, .NET Foundation) · `libs/` Newtonsoft.Json, OpenTK, OpenTK.GLControl (MIT) · `stubs.cs` stand-ins · `Shot.cs` pictures · `tests/` tests · `work/`, `run/`, `shots/` are made by the scripts. `.gitignore` keeps those three out of the repository. **The kit is for development: never put it in `Re4QuadRemake.zip` (the release).**
