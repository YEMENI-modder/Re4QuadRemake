using System;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The "Force Reload Models And Json Files" work, shared by Options and the Welcome wizard. Must run on the UI/GL thread.
    /// It drops the selected room, so the caller refreshes its views afterwards.
    /// </summary>
    public static class ModelReloader
    {
        /// <summary>Shows the "this takes a while" warning, then reloads behind the loading window.</summary>
        public static void Run(bool force)
        {
            string title = Lang.GetText(eLang.OptionsFormWarningLoadModelsMessageBoxTitle);
            MessageBox.Show(Lang.GetText(eLang.OptionsFormWarningLoadModelsMessageBoxDialog), title);

            // cached rooms come from the old folder / old files
            RoomCache.ClearAll();

            LoadingForm.RunWithLoading(title, setStatus =>
            {
                if (force)
                {
                    setStatus(Lang.T("Reloading JSON files..."));
                    Utils.ReloadJsonFiles();
                }

                setStatus(Lang.T("Reloading models..."));
                // the ITM / ETM / Em models are loaded again when they are on the screen
                GameFile.Forget();
                ItmModels.ForgetResolvedPaths();
                ItmModels.Clear();
                Utils.ReloadModels();
            });
        }
    }
}
