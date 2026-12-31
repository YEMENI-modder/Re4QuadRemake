using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>
    /// A small, self-contained on/off switch control, written to replace ReaLTaiizor's
    /// HopeToggle everywhere in the project.
    ///
    /// Why this exists: HopeToggle's OnResize hardcodes its own Size to 48x20 on every
    /// resize/layout pass, silently overriding anything a form sets (see the Location-only
    /// workarounds throughout OptionsForm.Designer.cs/WelcomeWizardForm.cs before this
    /// control existed), and it exposes no CheckedChanged event at all - only a bare
    /// Checked property callers have to poll at save time. XToggle fixes both: it respects
    /// whatever Size it's given (DefaultSize is just a starting point, never re-imposed),
    /// and it raises CheckedChanged like every other standard WinForms check-style control.
    ///
    /// Theming matches the rest of the app's custom controls (XGroupBox/XButton/XRadioButton
    /// from PowerLib.WinForms): plain public Color properties the DarkMode.cs
    /// ApplyToControl/ApplyLightToControl branches set directly, no BackColor/ForeColor
    /// involvement, because this paints its own filled track - inheriting a transparent
    /// BackColor would show the parent's color through the gaps at the track's rounded ends.
    ///
    /// Animation: a short Timer-driven slide (SlideDurationMs, default 120ms) eases the thumb
    /// and track-color crossfade between states with a cubic ease-out curve, redrawn through
    /// normal Invalidate()/OnPaint - no extra threads, no GDI+ resources held between paints.
    /// </summary>
    public class XToggle : Control
    {
        private bool _checked;
        private bool _hovering;
        private bool _pressed;

        // Animation progress: 0 = fully Off, 1 = fully On. Mid-values only exist while
        // _animTimer is running, right after a state change.
        private double _animProgress;
        private readonly Timer _animTimer;
        private const int AnimIntervalMs = 15;

        public XToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor
                | ControlStyles.Selectable, true);

            Cursor = Cursors.Hand;
            Size = DefaultSize;
            TabStop = true;

            TrackColorOff = Color.FromArgb(70, 70, 70);
            TrackColorOn = Color.FromArgb(0x2E, 0x8B, 0xFF);
            ThumbColor = Color.White;
            TrackBorderColor = Color.Empty; // Color.Empty = no border drawn

            _animProgress = 0d;

            _animTimer = new Timer { Interval = AnimIntervalMs };
            _animTimer.Tick += AnimTimer_Tick;
        }

        protected override Size DefaultSize => new Size(44, 22);

        /// <summary>
        /// On/off state. Setting this animates the thumb if SlideDurationMs > 0 and the
        /// control is already visible/handled; otherwise it jumps straight to the end state
        /// (e.g. the very first value assigned when a form loads saved settings - there's
        /// nothing to animate from yet).
        /// </summary>
        public bool Checked
        {
            get => _checked;
            set => SetChecked(value, animate: IsHandleCreated);
        }

        /// <summary>How long the slide/color crossfade takes, in milliseconds. 0 disables animation (jumps instantly).</summary>
        public int SlideDurationMs { get; set; } = 120;

        public Color TrackColorOff { get; set; }
        public Color TrackColorOn { get; set; }
        public Color ThumbColor { get; set; }

        /// <summary>Optional 1px border color around the track. Color.Empty draws no border (the default).</summary>
        public Color TrackBorderColor { get; set; }

        public event EventHandler CheckedChanged;

        private void SetChecked(bool value, bool animate)
        {
            if (_checked == value)
                return;

            _checked = value;

            if (animate && SlideDurationMs > 0)
            {
                _animTimer.Stop();
                _animTimer.Start();
            }
            else
            {
                _animProgress = _checked ? 1d : 0d;
                Invalidate();
            }

            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            double target = _checked ? 1d : 0d;
            double step = (double)AnimIntervalMs / Math.Max(1, SlideDurationMs);

            if (_animProgress < target)
            {
                _animProgress = Math.Min(target, _animProgress + step);
            }
            else if (_animProgress > target)
            {
                _animProgress = Math.Max(target, _animProgress - step);
            }

            Invalidate();

            if (_animProgress == target)
            {
                _animTimer.Stop();
            }
        }

        /// <summary>Cubic ease-out, applied to the raw [0,1] timer progress before it drives thumb position/color blend.</summary>
        private static double EaseOutCubic(double t)
        {
            double inv = 1d - t;
            return 1d - inv * inv * inv;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled)
            {
                SetChecked(!_checked, animate: true);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                SetChecked(!_checked, animate: true);
                e.Handled = true;
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovering = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            int trackHeight = Math.Min(Height, 22);
            int trackWidth = Math.Max(trackHeight * 2, Width);
            int trackTop = (Height - trackHeight) / 2;
            Rectangle trackRect = new Rectangle(0, trackTop, trackWidth - 1, trackHeight - 1);

            double eased = EaseOutCubic(_animProgress);
            Color trackColor = BlendColors(TrackColorOff, TrackColorOn, eased);

            if (!Enabled)
            {
                // Desaturate toward gray when disabled, same visual language as a disabled
                // XButton/XRadioButton elsewhere in the app (reads as "unavailable" rather
                // than just a slightly-off color).
                trackColor = BlendColors(trackColor, Color.Gray, 0.55);
            }
            else if (_pressed)
            {
                trackColor = GetShade(trackColor, -18);
            }
            else if (_hovering)
            {
                trackColor = GetShade(trackColor, 12);
            }

            using (GraphicsPath trackPath = RoundedRect(trackRect, trackHeight))
            using (SolidBrush trackBrush = new SolidBrush(trackColor))
            {
                g.FillPath(trackBrush, trackPath);

                if (TrackBorderColor != Color.Empty)
                {
                    using (Pen borderPen = new Pen(TrackBorderColor))
                    {
                        g.DrawPath(borderPen, trackPath);
                    }
                }
            }

            // Thumb: a circle inset by 2px from the track on every side, sliding from the
            // track's left inner edge to its right inner edge as eased goes 0 -> 1.
            int thumbDiameter = trackHeight - 4;
            int thumbTravel = trackRect.Width - thumbDiameter - 4;
            int thumbX = trackRect.Left + 2 + (int)Math.Round(thumbTravel * eased);
            int thumbY = trackRect.Top + 2;
            Rectangle thumbRect = new Rectangle(thumbX, thumbY, thumbDiameter, thumbDiameter);

            Color thumbColor = Enabled ? ThumbColor : BlendColors(ThumbColor, Color.Gray, 0.4);
            using (SolidBrush thumbBrush = new SolidBrush(thumbColor))
            {
                // Faint drop shadow first so the thumb reads as raised above the track,
                // matching the subtle elevation HopeToggle's own head gradient implied.
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
                {
                    g.FillEllipse(shadowBrush, thumbRect.X, thumbRect.Y + 1, thumbRect.Width, thumbRect.Height);
                }
                g.FillEllipse(thumbBrush, thumbRect);
            }

            if (Focused && ShowFocusCues)
            {
                using (Pen focusPen = new Pen(Color.FromArgb(160, trackColor)) { DashStyle = DashStyle.Dot })
                {
                    Rectangle focusRect = trackRect;
                    focusRect.Inflate(2, 2);
                    using (GraphicsPath focusPath = RoundedRect(focusRect, trackHeight + 2))
                    {
                        g.DrawPath(focusPen, focusPath);
                    }
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle rect, int diameter)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(diameter, Math.Min(rect.Width, rect.Height));
            if (d <= 1)
            {
                path.AddRectangle(rect);
                return path;
            }

            Rectangle arc = new Rectangle(rect.X, rect.Y, d, d);
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - d;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - d;
            path.AddArc(arc, 0, 90);
            arc.X = rect.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Color BlendColors(Color from, Color to, double t)
        {
            t = Math.Max(0d, Math.Min(1d, t));
            int r = (int)Math.Round(from.R + (to.R - from.R) * t);
            int g = (int)Math.Round(from.G + (to.G - from.G) * t);
            int b = (int)Math.Round(from.B + (to.B - from.B) * t);
            return Color.FromArgb(r, g, b);
        }

        private static Color GetShade(Color c, int delta)
        {
            int r = Math.Max(0, Math.Min(255, c.R + delta));
            int g = Math.Max(0, Math.Min(255, c.G + delta));
            int b = Math.Max(0, Math.Min(255, c.B + delta));
            return Color.FromArgb(r, g, b);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Tick -= AnimTimer_Tick;
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
