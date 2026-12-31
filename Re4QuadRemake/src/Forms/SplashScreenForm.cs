using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Forms
{
    public partial class SplashScreenForm : Form
    {
        private SplashScreenConteiner conteiner;

        private bool BlockClose = true;

        // Marquee bar colors - a muted red accent on a near-black track, matching the app's own
        // dark-mode accent (see DarkMode.AccentColor) rather than a generic default.
        private static Color BarTrackColor { get { return SplashScreen.Pink ? Color.FromArgb(104, 34, 68) : Color.FromArgb(32, 29, 28); } }
        private static Color BarAccentColor { get { return SplashScreen.Pink ? Color.FromArgb(236, 72, 150) : Color.FromArgb(168, 44, 38); } }

        // Self-contained marquee animation, same approach as the app's own loading indicator
        // used before this was swapped back to the verbatim Re4QuadNewAge splash pattern - a
        // Timer that lives entirely on this form's own thread, not driven by anything the main
        // thread does, so its motion never depends on the main thread calling back in.
        private readonly System.Windows.Forms.Timer marqueeTimer;
        private float barPosition = -0.35f;
        private const float BarWidthFraction = 0.35f;
        private const float BarSpeedPerTick = 0.02f;

        public SplashScreenForm(SplashScreenConteiner conteiner)
        {
            conteiner.Close = CloseForm;
            conteiner.ReleasedToClose = ReleasedToClose;
            conteiner.UpdateTranslation = UpdateTranslation;
            this.conteiner = conteiner;
            InitializeComponent();
            if (SplashScreen.Pink)
            {
                BackColor = Color.FromArgb(58, 12, 36);
                labelTitle.ForeColor = Color.FromArgb(255, 232, 243);
                labelStatus.ForeColor = labelBy.ForeColor = Color.FromArgb(226, 160, 194);
                foreach (Button button in new[] { buttonGitHub, buttonDiscord })
                {
                    button.ForeColor = Color.FromArgb(255, 232, 243);
                    button.FlatAppearance.BorderColor = Color.FromArgb(176, 84, 128);
                    button.FlatAppearance.MouseOverBackColor = BarAccentColor;
                }
            }

            // Icon is set by InitializeComponent from this form's own .resx (same icon the app
            // itself uses - see SplashScreenForm.Designer.cs's resources.GetObject("$this.Icon")
            // call). pictureBoxIcon just mirrors it into the splash body.
            if (Icon != null)
            {
                pictureBoxIcon.Image = Icon.ToBitmap();
            }

            marqueeTimer = new System.Windows.Forms.Timer { Interval = 16 };
            marqueeTimer.Tick += (s, e) =>
            {
                barPosition += BarSpeedPerTick;
                if (barPosition > 1f)
                {
                    barPosition = -BarWidthFraction;
                }
                Invalidate(marqueeBarBounds);
            };
            marqueeTimer.Start();

            FormClosed += (s, e) =>
            {
                marqueeTimer.Stop();
                marqueeTimer.Dispose();
            };
        }

        // Y synced with the 16px vertical rhythm in SplashScreenForm.Designer.cs
        // (labelStatus now ends at 176+24=200, so the bar sits 16px below that at 216 -
        // was a hardcoded 200, which predated the Designer's own spacing rework and left
        // the gap inconsistent with the rest of the form).
        private Rectangle marqueeBarBounds => new Rectangle(12, 216, ClientSize.Width - 24, 6);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawMarqueeBar(e.Graphics);
        }

        private void DrawMarqueeBar(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = marqueeBarBounds;

            using (var trackBrush = new SolidBrush(BarTrackColor))
            using (var trackPath = RoundedRect(bounds, bounds.Height / 2))
            {
                g.FillPath(trackBrush, trackPath);
            }

            float segStart = barPosition;
            float segEnd = barPosition + BarWidthFraction;
            int pxStart = bounds.X + (int)(Math.Max(0f, segStart) * bounds.Width);
            int pxEnd = bounds.X + (int)(Math.Min(1f, segEnd) * bounds.Width);
            if (pxEnd > pxStart)
            {
                var segRect = new Rectangle(pxStart, bounds.Y, pxEnd - pxStart, bounds.Height);
                using (var segBrush = new SolidBrush(BarAccentColor))
                using (var segPath = RoundedRect(segRect, bounds.Height / 2))
                {
                    g.FillPath(segBrush, segPath);
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            if (d <= 0 || bounds.Width < d || bounds.Height < d)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void ReleasedToClose() 
        {
            if (conteiner.FormIsClosed == false)
            {
                this.Invoke(new Action(InvokedReleasedToClose));
            }
        }

        private void InvokedReleasedToClose() 
        {
            BlockClose = false;
        }

        private void CloseForm() 
        {
            if (conteiner.FormIsClosed == false)
            {
                this.Invoke(new Action(InvokedCloseForm));
            }
        }

        private void InvokedCloseForm() 
        {
            BlockClose = false;
            Close();
        }

        // Called (via SplashScreenConteiner.UpdateTranslation) from MainForm's own thread right
        // after it finishes loading the external translation file. labelStatus/labelBy got
        // their text from Lang.GetText(...) back in InitializeComponent, at a point before any
        // translation file existed (this form is created in Program.cs before MainForm's
        // constructor even starts), so they were stuck on "" for anyone using an external
        // translation. This form runs on its own separate STA thread/message loop (see
        // SplashScreen.StartSplashScreen), so the refresh has to be marshalled over via Invoke,
        // same as CloseForm/ReleasedToClose already do - touching labelStatus/labelBy directly
        // from MainForm's thread would be a cross-thread control access.
        private void UpdateTranslation()
        {
            if (conteiner.FormIsClosed == false)
            {
                try
                {
                    this.Invoke(new Action(InvokedUpdateTranslation));
                }
                catch (ObjectDisposedException)
                {
                    // Splash form's handle/thread already torn down between the
                    // FormIsClosed check above and this call - safe to ignore.
                }
                catch (InvalidOperationException)
                {
                    // Handle not created yet, or being created concurrently - same race
                    // window CloseForm/ReleasedToClose already tolerate implicitly via
                    // FormIsClosed; nothing to update to if there's no handle.
                }
            }
        }

        private void InvokedUpdateTranslation()
        {
            labelStatus.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.SplashScreenLabelStatus);
            labelBy.Text = Re4QuadExtremeEditor.src.Lang.GetText(Re4QuadExtremeEditor.src.Class.Enums.eLang.SplashScreenLabelBy);
        }

        private void SplashScreenForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            conteiner.FormIsClosed = true;
        }

        private void SplashScreenForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (BlockClose)
            {
                e.Cancel = true;
            }
        }


        //----------------------
        private void To(string url)
        {
            try { System.Diagnostics.Process.Start("explorer.exe", url); } catch (Exception) { }
        }

        private void buttonGitHub_Click(object sender, EventArgs e)
        {
            To("https://github.com/YEMENI-modder");
        }

        private void buttonDiscord_Click(object sender, EventArgs e)
        {
            To("https://discord.com/users/877275851136319499");
        }
    }
}
