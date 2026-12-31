using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>A play button at the end of the selected property, when that property names a camera.</summary>
    internal sealed class PropertyGridCamButton
    {
        /// <summary>Looks like an XButton, but with a drawn sign: XButton is sealed and has no place for one.</summary>
        private sealed class SignButton : Control
        {
            internal Action<Graphics> DrawSign;
            private bool hover;

            public SignButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var back = new SolidBrush(Globals.DarkMode ? (hover ? DarkMode.Shade(60) : DarkMode.ButtonBack) : hover ? SystemColors.ControlLight : SystemColors.Control))
                    e.Graphics.FillRectangle(back, ClientRectangle);
                using (var border = new Pen(Globals.DarkMode ? DarkMode.BorderColor : SystemColors.ControlDark))
                    e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                DrawSign?.Invoke(e.Graphics);
            }
        }

        private readonly PropertyGrid grid;
        private readonly Func<string, bool> hasCamera;
        private readonly Func<bool> playing;
        private readonly SignButton button = new SignButton { TabStop = false, Visible = false };
        private string property;
        private bool shownPlaying;

        /// <summary>Width that the HEX / DEC boxes of the same row leave free.</summary>
        internal static int Reserved { get; private set; }

        public PropertyGridCamButton(PropertyGrid grid, Func<string, bool> hasCamera, Action<string> play, Func<bool> playing, string tip)
        {
            this.grid = grid;
            this.hasCamera = hasCamera;
            this.playing = playing;
            new ToolTip().SetToolTip(button, tip);
            button.Click += (s, e) => { if (property != null) play(property); Update(); };
            button.DrawSign = PaintSign;
            var timer = new Timer { Interval = 90, Enabled = true };
            timer.Tick += (s, e) => Update();
            grid.SelectedGridItemChanged += (s, e) => Update();
            grid.Disposed += (s, e) => timer.Dispose();
        }

        private void Update()
        {
            if (grid.IsDisposed) return;
            string name = grid.SelectedGridItem?.PropertyDescriptor?.Name;
            Control view = PropertyGridScroll.View(grid);
            // the text box of the selected row; Mono has its own kind
            Control native = view?.Controls.Cast<Control>().FirstOrDefault(c => c.Visible && (c is TextBox || c.GetType().Name == "PropertyGridTextBox"));
            if (name == null || native == null || !grid.Visible || native.Width < 50 || native.Top < 0 || native.Bottom > view.ClientSize.Height || !hasCamera(name))
            {
                property = null;
                Reserved = 0;
                button.Visible = false;
                return;
            }

            property = name;
            int width = Math.Max(20, native.Height + 6);
            Reserved = width;
            var place = new Rectangle(native.Right - width, native.Top, width, native.Height);
            if (button.Parent != view) view.Controls.Add(button);
            if (button.Bounds != place) button.Bounds = place;
            button.Visible = true;
            if (view.Controls.GetChildIndex(button) > view.Controls.GetChildIndex(native)) button.BringToFront();
            if (shownPlaying != playing()) { shownPlaying = !shownPlaying; button.Invalidate(); }
        }

        /// <summary>A triangle, or a square while a camera is shown.</summary>
        private void PaintSign(Graphics g)
        {
            int size = Math.Max(6, button.Height - 8), x = (button.Width - size) / 2, y = (button.Height - size) / 2;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(DarkMode.AccentText))
            {
                if (shownPlaying) g.FillRectangle(brush, x, y, size, size);
                else g.FillPolygon(brush, new[] { new Point(x + 1, y), new Point(x + 1, y + size), new Point(x + size, y + size / 2) });
            }
        }
    }
}
