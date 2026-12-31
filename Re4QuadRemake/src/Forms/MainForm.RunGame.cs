using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class.Enums;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    /// <summary>Misc > Run Game: starts Bin32\bio4.exe of the game folder from Options.</summary>
    public partial class MainForm
    {
        private ToolStripMenuItem toolStripMenuItemRunGame;

        private void InitRunGameMenu()
        {
            toolStripMenuItemRunGame = new ToolStripMenuItem { Name = "toolStripMenuItemRunGame", Text = Lang.GetText(eLang.toolStripMenuItemRunGame), ShortcutKeys = Keys.F11 };
            toolStripMenuItemRunGame.Click += (s, e) => RunGame();
            toolStripMenuItemMisc.DropDownItems.Insert(0, toolStripMenuItemRunGame);
        }

        /// <summary>How to start the game, or null with the message that says why not.</summary>
        internal static ProcessStartInfo GameStart(string gameFolder, out string problem)
        {
            problem = null;
            if (string.IsNullOrWhiteSpace(gameFolder)) { problem = Lang.GetText(eLang.RunGameNoFolder); return null; }
            string bin32 = Path.Combine(gameFolder.Trim(), "Bin32");
            string exe = Path.Combine(bin32, "bio4.exe");
            if (!File.Exists(exe)) { problem = string.Format(Lang.GetText(eLang.RunGameNoExe), exe); return null; }
            // the game looks for its files from Bin32; the shell asks for administrator rights when the exe needs them
            return new ProcessStartInfo(exe) { WorkingDirectory = bin32, UseShellExecute = true };
        }

        private void RunGame()
        {
            string problem;
            ProcessStartInfo start = GameStart(Globals.DirectoryUHDRE4, out problem);
            if (start != null)
            {
                Process[] running = Process.GetProcessesByName("bio4");
                foreach (Process p in running) p.Dispose();
                if (running.Length > 0) problem = Lang.GetText(eLang.RunGameRunning);
                else
                {
                    try { using (Process.Start(start)) { } }
                    catch (Win32Exception ex)
                    {
                        if (ex.NativeErrorCode != 1223) problem = string.Format(Lang.GetText(eLang.RunGameFailed), ex.Message); // 1223: the user said no to Windows
                    }
                }
            }
            if (problem != null) MessageBox.Show(this, problem, Lang.GetText(eLang.toolStripMenuItemRunGame), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
