using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Small standalone "please wait" window shown while a slow in-app operation runs
    /// on the caller's own thread (Options > OK when the mode/directory changed and
    /// models need reloading; SelectRoom > OK while a room's models load - both touch
    /// OpenGL state, which must stay on the GLControl's own thread).
    ///
    /// This form itself runs on a *separate* dedicated STA thread with its own
    /// Application.Run message loop (same approach as SplashScreenForm/SplashScreen.cs
    /// elsewhere in this project), so its own repaint/animation Timer keeps ticking on
    /// its own thread's message loop and is never affected by how busy the caller's
    /// thread is - no Application.DoEvents() anywhere, on either thread, which is what
    /// let the caller's real work run at full, un-pumped speed. See
    /// LoadingForm.RunWithLoading below for the thread setup/teardown.
    /// </summary>
    public class LoadingForm : Form
    {
        private string _title;
        private string _step;
        private int _dotPhase;
        private readonly Timer _timer;

        // Colors are pulled directly from DarkMode's shared palette instead of being
        // redefined here, so this form always matches whatever the rest of the app is
        // using - no separate palette to keep in sync by hand.
        private static Color FormBack => Globals.DarkMode ? DarkMode.BackColor : SystemColors.Control;
        private static Color PanelBack => Globals.DarkMode ? DarkMode.PanelColor : SystemColors.ControlLightLight;
        private static Color TitleColor => Globals.DarkMode ? DarkMode.ForeColor : SystemColors.ControlText;
        private static Color StepColor => Globals.DarkMode ? Color.FromArgb(150, 150, 150) : SystemColors.GrayText;
        private static Color AccentColor => Globals.DarkMode ? DarkMode.AccentColor : SystemColors.Highlight;
        private static Color TrackColor => Globals.DarkMode ? DarkMode.BorderColor : SystemColors.ControlDark;
        // Dedicated panel-border color: TrackColor (meant for the dim, barely-visible unlit
        // dots) only reaches 1.41:1 against PanelBack in dark mode and 2.61:1 in light mode -
        // both under the 3:1 minimum for a visible UI boundary. These values clear 3:1 in
        // both themes (3.55:1 dark, 3.36:1 light) without changing how the dots themselves look.
        private static Color PanelBorderColor => Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(110) : Color.FromArgb(140, 140, 140);

        private const int DotCount = 5;

        public LoadingForm(string title)
        {
            _title = title ?? "Loading";
            _step = string.Empty;

            Text = _title;
            Size = new Size(340, 130);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ControlBox = false;
            // always on top comes from CreateParams: the TopMost property also takes the focus when the form is shown
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = FormBack;

            HandleCreated += (s, e) =>
            {
                if (Globals.DarkMode) DarkMode.EnableDarkTitleBar(this);
                else DarkMode.DisableDarkTitleBar(this);
            };

            // Chases a lit dot back and forth across a row of dots, instead of a
            // single spinning arc, so this reads at a glance as a different widget
            // than the donor project's centered rotating-arc design.
            _timer = new Timer { Interval = 120 };
            _timer.Tick += (s, e) =>
            {
                _dotPhase = (_dotPhase + 1) % (DotCount * 2 - 2);
                Invalidate();
            };

            Shown += (s, e) => _timer.Start();
            FormClosing += (s, e) => _timer.Stop();
        }

        // This window lives on its own thread. If it ever becomes the active window, the editor stops being it: a message box
        // opened meanwhile gets no owner, and when this window closes Windows activates another program.
        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOPMOST = 0x8, WS_EX_NOACTIVATE = 0x08000000;
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        private static volatile LoadingForm current;

        /// <summary>Hides the loading window, if there is one, until the result is disposed (it would cover a message box).</summary>
        public static IDisposable HideTemporarily()
        {
            LoadingForm form = current;
            if (form == null || !SetVisible(form, false)) return null;
            return new Restore { Form = form };
        }

        private sealed class Restore : IDisposable
        {
            public LoadingForm Form;
            public void Dispose() { SetVisible(Form, true); }
        }

        private static bool SetVisible(LoadingForm form, bool visible)
        {
            try
            {
                if (form.IsDisposed || !form.IsHandleCreated) return false;
                form.BeginInvoke(new Action(() => { if (!form.IsDisposed) form.Visible = visible; }));
                return true;
            }
            catch (InvalidOperationException) { return false; }
        }

        /// <summary>
        /// Updates the step line shown under the title (e.g. "Reloading models...").
        /// Only ever called from RunWithLoading's setStatus wrapper, which marshals
        /// onto this form's own thread first - see that wrapper's remarks.
        /// </summary>
        public void UpdateText(string text)
        {
            _step = text ?? string.Empty;
            Invalidate();
        }

        private static int BounceIndex(int phase)
        {
            // Maps a linearly increasing phase counter onto a back-and-forth index
            // across DotCount dots (0,1,2,3,4,3,2,1,0,1,2,...) without ever needing
            // a direction flag.
            int period = DotCount * 2 - 2;
            int p = phase % period;
            return p < DotCount ? p : period - p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var panelRect = new Rectangle(12, 12, ClientSize.Width - 24, ClientSize.Height - 24);
            using (var panelBrush = new SolidBrush(PanelBack))
                g.FillRectangle(panelBrush, panelRect);
            // PanelBack (22,22,22) measured ~1.05:1 against FormBack (16,16,16) in dark
            // mode - essentially the same color, so the panel had no visible separation
            // from the window behind it. A thin border gives a reliable edge regardless
            // of how close the two fills happen to be.
            using (var borderPen = new Pen(PanelBorderColor))
            {
                var borderRect = panelRect;
                borderRect.Width -= 1;
                borderRect.Height -= 1;
                g.DrawRectangle(borderPen, borderRect);
            }

            int padX = panelRect.Left + 18;
            int y = panelRect.Top + 16;

            // Font sizes match the 9F Bold title / 8.25F body scale used across the
            // redesigned OptionsForm/WelcomeWizardForm/ShortcutsForm cards, instead of this
            // form's previous one-off 11f/8.5f sizes, so every window in the app now reads
            // from the same typographic scale.
            using (var titleFont = Re4QuadExtremeEditor.src.AppFonts.Inter(9F, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(TitleColor))
            {
                g.DrawString(_title, titleFont, titleBrush, padX, y);
                y += (int)titleFont.GetHeight(g) + 6;
            }

            using (var stepFont = Re4QuadExtremeEditor.src.AppFonts.Inter(8.25F))
            using (var stepBrush = new SolidBrush(StepColor))
            {
                string stepText = string.IsNullOrEmpty(_step) ? Lang.T("Please wait...") : _step;
                g.DrawString(stepText, stepFont, stepBrush, padX, y);
                y += (int)stepFont.GetHeight(g) + 14;
            }

            // Dot row: chasing lit dot bounces left-to-right-to-left.
            int dotRadius = 5;
            int spacing = 20;
            int lit = BounceIndex(_dotPhase);
            int startX = padX;

            for (int i = 0; i < DotCount; i++)
            {
                int cx = startX + i * spacing;
                int cy = y;
                bool isLit = i == lit;
                using (var brush = new SolidBrush(isLit ? AccentColor : TrackColor))
                {
                    int r = isLit ? dotRadius + 1 : dotRadius;
                    g.FillEllipse(brush, cx - r, cy - r, r * 2, r * 2);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer?.Stop();
                _timer?.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// Runs <paramref name="work"/> on the calling (UI/GL) thread while a
        /// LoadingForm animates on its own separate STA thread: a ManualResetEvent
        /// hands control back to the caller only once the loading thread's message
        /// loop is actually pumping (so Show()/paint calls made before that would
        /// otherwise be lost), work runs un-pumped at full speed on the caller's
        /// thread, and the loading thread is torn down in `finally` regardless of
        /// whether work throws. work receives a setStatus callback (already
        /// marshalled onto the loading form's own thread via BeginInvoke) instead of
        /// the LoadingForm itself, since calling any Form member directly from the
        /// wrong thread is unsafe.
        /// </summary>
        public static void RunWithLoading(string title, Action<Action<string>> work)
        {
            LoadingForm loadingForm = new LoadingForm(title);
            var ready = new System.Threading.ManualResetEvent(false);

            var uiThread = new System.Threading.Thread(() =>
            {
                try
                {
                    loadingForm.FormClosed += (s, e) =>
                    {
                        try { Application.ExitThread(); } catch { }
                    };
                    ready.Set();
                    Application.Run(loadingForm);
                }
                catch { }
            });
            uiThread.SetApartmentState(System.Threading.ApartmentState.STA);
            uiThread.IsBackground = true;
            uiThread.Start();
            ready.WaitOne();

            System.Threading.Thread.Sleep(100);
            LoadingForm outer = current;
            current = loadingForm;

            Action<string> setStatus = text =>
            {
                try
                {
                    if (!loadingForm.IsDisposed && loadingForm.IsHandleCreated)
                        loadingForm.BeginInvoke(new Action(() => loadingForm.UpdateText(text)));
                }
                catch { }
            };

            try
            {
                work(setStatus);
            }
            finally
            {
                current = outer;
                try
                {
                    if (!loadingForm.IsDisposed && loadingForm.IsHandleCreated)
                        loadingForm.BeginInvoke(new Action(() => { try { loadingForm.Close(); } catch { } }));
                }
                catch { }
                uiThread.Join(3000);
            }
        }
    }
}
