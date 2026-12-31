using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src
{
    public static class SplashScreen
    {
        public static SplashScreenConteiner Conteiner { get; set; }

        /// <summary>The pink theme; set before StartSplashScreen.</summary>
        public static bool Pink;
        private static void SplashScreenShow()
        {
            Application.Run(new SplashScreenForm(Conteiner));
        }

        public static void StartSplashScreen()
        {
            Conteiner = new SplashScreenConteiner();
            System.Threading.Thread threadSplashScreen = new System.Threading.Thread(SplashScreenShow);
            threadSplashScreen.SetApartmentState(System.Threading.ApartmentState.STA);
            threadSplashScreen.Start();
        }
    }

    public class SplashScreenConteiner
    {
        public Action Close { get; set; }
        public Action ReleasedToClose { get; set; }

        // Set by SplashScreenForm's constructor to a method that marshals onto the splash
        // form's own STA thread (via Invoke, same pattern as Close/ReleasedToClose above)
        // and refreshes labelStatus/labelBy from Lang.GetText. MainForm calls this right
        // after Utils.StartSetTextTranslationLists() finishes loading the external
        // translation file - at the moment the splash form is actually created (inside
        // Program.cs's StartSplashScreen, which runs before MainForm's own constructor and
        // its language-loading calls), Lang.Text is still empty, so labelStatus/labelBy's
        // own InitializeComponent-time GetText calls come back "" (see the same root cause
        // MainForm.StartUpdateTranslation exists for). The splash form has no such refresh
        // method of its own since it isn't reopened/rebuilt the way MainForm's menu is, so
        // this single callback is the bridge instead.
        public Action UpdateTranslation { get; set; }

        public bool FormIsClosed { get; set; }

        public SplashScreenConteiner() 
        {
            FormIsClosed = false;
        }
    }
}
