using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern void DisableProcessWindowsGhosting();

        /// <summary>Set by MainForm when the user accepted "rebuild interface" after changing the language.</summary>
        public static bool RestartAfterExit = false;

        // Raises the Windows/Wine timer resolution so Thread.Sleep(1) (used by the render loop's
        // pacing - see MainForm.RenderLoop_Idle) really sleeps ~1ms instead of the default's up
        // to ~15.6ms. Without this the FPS Limit's software pacing is coarse and irregular, which
        // shows up as visible jitter/flicker. Plain uint-in/uint-out P/Invoke, no structs to
        // marshal - unlike the PeekMessage(out Message) signature this project's render loop used
        // to depend on (removed after it caused a silent native crash under Winlator's Wine/Mono),
        // this shape is one of the most common and well-tested P/Invoke calls in .NET and safe
        // even there.
        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);

        /// <summary>
        /// Ponto de entrada principal para o aplicativo.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            try { timeBeginPeriod(1); } catch { }

            // The update zip carries the DLLs in "DLLS New" (version 1.0.1 can not replace the ones it is using). They go to their
            // place here, while this process has loaded none of them.
            string problem = src.Class.UpdateFiles.ApplyPending();
            if (problem != null)
                System.Windows.Forms.MessageBox.Show("The new DLL files could not be put next to the program:\n\n" + problem +
                    "\n\nClose every window of the program and start it again, or move the files of the folder \"DLLS New\" next to the .exe yourself.",
                    "Re4QuadRemake", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            // the .exe alone, taken out of the zip or opened inside it
            if (problem == null && src.Class.UpdateFiles.MissingFiles())
            {
                System.Windows.Forms.MessageBox.Show("OpenTK.dll is missing next to the program.\n\nExtract the whole Re4QuadRemake.zip to a folder and start Re4QuadRemake.exe from there.",
                    "Re4QuadRemake", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Run(args);
        }

        /// <summary>
        /// Everything after the update. It has to stay a method of its own: .NET loads OpenTK when it compiles a method that
        /// makes a MainForm, so with this code inside Main the program would stop before its first line while the old DLLs are there.
        /// </summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void Run(string[] args)
        {
            // Garante que o diretório de trabalho seja sempre a pasta do próprio .exe,
            // independente de como o programa foi iniciado (duplo clique direto,
            // associação de arquivo .re4qrp, atalho, etc). Sem isso, caminhos relativos
            // como "data\Configs.json" quebram quando o Windows define o diretório de
            // trabalho como a pasta do arquivo .re4qrp em vez da pasta do programa.
            string exeDirectory = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            if (!string.IsNullOrEmpty(exeDirectory))
            {
                System.IO.Directory.SetCurrentDirectory(exeDirectory);
            }

            // .NET compiles every method the first time it runs. From the second start on, the methods the last start needed
            // are compiled ahead on another core, while this thread goes on.
            try
            {
                string profileFolder = System.IO.Path.GetFullPath("data");
                if (System.IO.Directory.Exists(profileFolder))
                {
                    System.Runtime.ProfileOptimization.SetProfileRoot(profileFolder);
                    System.Runtime.ProfileOptimization.StartProfile("Startup.profile");
                }
            }
            catch (Exception) { }

            src.CrashLog.Start();
            // Configurar manipuladores globais de exceção
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            try
            {
                RegisterProjectFileAssociation();

                // While a map or the models load the window does not answer. Windows then swaps it for a "Not responding" copy,
                // which loses the focus and the maximized state.
                try { DisableProcessWindowsGhosting(); } catch (Exception) { }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Loading screen: verbatim copy of Re4QuadNewAge's own SplashScreen/
                // SplashScreenForm/SplashScreenConteiner (see src/SplashScreen.cs and
                // src/Forms/SplashScreenForm.cs) - same namespace already, so nothing needed
                // renaming. Runs on its own dedicated STA thread with its own message loop, so
                // it keeps painting/responding no matter how long the main thread stays busy in
                // MainForm's constructor (config/language loading) and then GlControl_Load
                // (shader/model loading).
                src.Lang.StartOthersTexts();
                // the main window reads the settings later; the loading screen is already in the color of the theme
                try
                {
                    var saved = src.JSON.ConfigsFile.parseConfigs(src.Consts.ConfigsFileDiretory);
                    src.SplashScreen.Pink = saved != null && saved.DarkMode && saved.PinkTheme;
                }
                catch (Exception) { } // no settings yet: the first start
                Re4QuadExtremeEditor.src.SplashScreen.StartSplashScreen();

                MainForm mainForm = new MainForm(Re4QuadExtremeEditor.src.SplashScreen.Conteiner);

                string projectPath = args != null && args.Length > 0 ? args[0] : null;
                if (!string.IsNullOrEmpty(projectPath) && System.IO.File.Exists(projectPath) &&
                    projectPath.EndsWith(Re4QuadExtremeEditor.src.Class.ProjectManager.ProjectExtension, StringComparison.OrdinalIgnoreCase))
                {
                    mainForm.Shown += (s, e) => mainForm.OpenProjectFileWhenReady(projectPath);
                }

                // Application.Run shows mainForm normally right away, same as the reference -
                // it's never hidden. The splash screen just sits on top of it (a separate window,
                // created first so it's above in z-order) until GlControl_Load finishes real
                // shader/model loading and closes it (see GlControl_Load's TopMost toggle at the
                // end, same trick the reference MainForm uses to bring itself to front).
                Application.Run(mainForm);
                src.CrashLog.Write("Exited normally");

                // Language changed in Options and the user chose to rebuild: the form closed normally
                // (not cancelled by an unsaved-changes prompt), so start a fresh instance that loads the new language.
                if (RestartAfterExit && mainForm.IsDisposed)
                {
                    RestartAfterExit = false;
                    System.Diagnostics.Process.Start(Application.ExecutablePath);
                }
            }
            catch (Exception crashEx)
            {
                LogError(crashEx, "Startup or main message loop");
            }
            // Não tem como capturar a System.ObjectDisposedException
            // Essa Exception é gerada quando o openGL é de uma versão não suportada pelo programa
            // O try catch impede do windows gerar um "CrashDumps"
        }

        /// <summary>
        /// Registra a associação do arquivo .re4qrp no Windows para que um duplo clique
        /// abra o programa automaticamente com o projeto (similar ao .blend do Blender).
        /// Silenciosamente ignora falhas (ex: falta de permissão de administrador).
        /// </summary>
        private static void RegisterProjectFileAssociation()
        {
            try
            {
                const string ext = ".re4qrp";
                const string progId = "Re4QuadExtremeEditor.Project";
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;

                using (RegistryKey extKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ext))
                {
                    extKey.SetValue("", progId);
                }

                using (RegistryKey progIdKey = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + progId))
                {
                    progIdKey.SetValue("", "RE4 Quad Remake Project");
                    using (RegistryKey iconKey = progIdKey.CreateSubKey("DefaultIcon"))
                    {
                        iconKey.SetValue("", exePath + ",0");
                    }
                    using (RegistryKey commandKey = progIdKey.CreateSubKey(@"shell\open\command"))
                    {
                        commandKey.SetValue("", "\"" + exePath + "\" \"%1\"");
                    }
                }
            }
            catch
            {
                // sem permissão ou outro erro: simplesmente não registra a associação
            }
        }

        /// <summary>For errors that are shown to the user: the message alone does not say where it came from.</summary>
        internal static void LogError(Exception ex, string context) => src.CrashLog.Write(context, ex);

        // Manipulador para exceções de thread UI
        private static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            HandleException(e.Exception, src.Lang.T("Error in graphical interface"));
        }

        // Manipulador para exceções não tratadas de threads não-UI
        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                src.CrashLog.Write("Unhandled exception (terminating=" + e.IsTerminating + ")", ex);
                if (!e.IsTerminating) HandleException(ex, src.Lang.T("General error"));
            }
        }

        // Método para lidar com exceções
        private static void HandleException(Exception ex, string context)
        {
            string fullMessage = $"{context}: {ex.Message}\n\n{ex.StackTrace}\n" + src.Lang.T("An unexpected error occurred, the program may not work correctly from now on.");

            LogError(ex, context);
            fullMessage += "\r\n\r\n" + src.CrashLog.DirectoryPath;

            MessageBox.Show(fullMessage, "Error:", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
