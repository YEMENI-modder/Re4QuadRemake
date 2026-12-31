using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Preset;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>Colors and small drawing helpers shared by the Preset windows.</summary>
    internal static class PresetUi
    {
        public static Color Back { get { return Globals.DarkMode ? DarkMode.BackColor : SystemColors.Control; } }
        public static Color ListBack { get { return Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(22) : Color.FromArgb(252, 252, 252); } }
        public static Color SelectedBack { get { return Globals.DarkMode ? (Globals.PinkTheme ? DarkMode.Shade(60) : Color.FromArgb(26, 48, 78)) : Color.FromArgb(212, 230, 255); } }
        public static Color Text { get { return Globals.DarkMode ? DarkMode.ForeColor : SystemColors.ControlText; } }
        public static Color Muted { get { return Globals.DarkMode ? (Globals.PinkTheme ? Color.FromArgb(226, 176, 202) : Color.FromArgb(145, 145, 145)) : Color.FromArgb(95, 95, 95); } }
        public static Color Line { get { return Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(38) : Color.FromArgb(222, 222, 222); } }
        public static Color Warning { get { return Globals.DarkMode ? Color.FromArgb(232, 168, 76) : Color.FromArgb(160, 92, 0); } }

        public static Color TypeColor(GroupType type)
        {
            switch (PresetService.FileTypeOf(type))
            {
                case GroupType.ESL: return Color.FromArgb(178, 58, 58);
                case GroupType.ETS: return Color.FromArgb(143, 98, 52);
                case GroupType.ITA: return Color.FromArgb(44, 128, 78);
                case GroupType.AEV: return Color.FromArgb(40, 104, 190);
                case GroupType.AVL: return Color.FromArgb(142, 116, 26);
                case GroupType.DSE:
                case GroupType.FSE:
                case GroupType.ESE: return Color.FromArgb(116, 76, 172);
                case GroupType.SAR:
                case GroupType.LIT_ENTRYS: return Color.FromArgb(186, 98, 22);
                case GroupType.OSD: return Color.FromArgb(142, 116, 26);
                case GroupType.ANM: return Color.FromArgb(24, 128, 96);
                case GroupType.SLD: return Color.FromArgb(143, 98, 52);
                case GroupType.CAM: return Color.FromArgb(62, 88, 200);
                case GroupType.RTP: return Color.FromArgb(76, 128, 36);
                case GroupType.SMX: return Color.FromArgb(28, 124, 136);
                case GroupType.SAT:
                case GroupType.EAT: return Color.FromArgb(92, 104, 122);
                case GroupType.EFF:
                case GroupType.EAR: return Color.FromArgb(170, 60, 122);
                case GroupType.EMI: return Color.FromArgb(28, 124, 136);
                default: return Color.FromArgb(96, 96, 96);
            }
        }

        public static void DrawBadge(Graphics g, Rectangle bounds, string text, Color color, Font font)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = 8;
            using (GraphicsPath path = new GraphicsPath())
            using (SolidBrush brush = new SolidBrush(color))
            {
                path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
                path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
                path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
                path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
            g.SmoothingMode = old;
            TextRenderer.DrawText(g, text, font, bounds, Color.White, TextFormatFlags.HorizontalCenter
                | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        public static void DrawLine(Graphics g, string text, Font font, Rectangle bounds, Color color)
        {
            TextRenderer.DrawText(g, text ?? "", font, bounds, color, TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        public static PowerLib.WinForms.Controls.XButton NewButton(string text, int width, EventHandler onClick)
        {
            var button = new PowerLib.WinForms.Controls.XButton
            {
                Text = text,
                Size = new Size(width, 30),
                RoundedRectangleCornerRadius = 6
            };
            button.Click += onClick;
            return button;
        }

        /// <summary>A button as wide as its text, for rows of buttons. It dims itself when it is disabled.</summary>
        public static PowerLib.WinForms.Controls.XButton AutoButton(string text, Action click, bool primary = false)
        {
            var button = NewButton(text, 40, (s, e) => click());
            button.Font = AppFonts.Inter(8.25F);
            button.Size = new Size(Math.Max(76, TextRenderer.MeasureText(text, button.Font).Width + 26), 28);
            button.HandleCreated += (s, e) => StyleButton(button, primary); // after the theme of the window
            button.EnabledChanged += (s, e) => StyleButton(button, primary);
            return button;
        }

        /// <summary>Windows paints the header of a ListView white in the dark theme too.</summary>
        public static void StyleHeader(ListView list)
        {
            list.OwnerDraw = true;
            // the last column takes the rest of the width, nothing paints the header behind it
            EventHandler fill = (s, e) => { if (list.IsHandleCreated && list.Columns.Count > 0) list.Columns[list.Columns.Count - 1].Width = -2; };
            list.HandleCreated += fill;
            list.SizeChanged += fill;
            list.DrawItem += (s, e) => e.DrawDefault = true;
            list.DrawSubItem += (s, e) => e.DrawDefault = true;
            list.DrawColumnHeader += (s, e) =>
            {
                using (var back = new SolidBrush(Back)) e.Graphics.FillRectangle(back, e.Bounds);
                using (var line = new Pen(Line))
                {
                    e.Graphics.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top, e.Bounds.Right - 1, e.Bounds.Bottom);
                    e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                }
                TextRenderer.DrawText(e.Graphics, e.Header.Text, list.Font, new Rectangle(e.Bounds.X + 5, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height), Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
        }

        /// <summary>Enter and Escape of a window. An XButton is no IButtonControl, so it cannot be the AcceptButton / CancelButton itself.</summary>
        public static void SetKeys(Form form, Action accept, Action cancel)
        {
            if (accept != null) form.AcceptButton = new KeyAction(accept);
            if (cancel != null) form.CancelButton = new KeyAction(cancel);
        }

        private sealed class KeyAction : IButtonControl
        {
            private readonly Action action;
            public KeyAction(Action action) { this.action = action; }
            public DialogResult DialogResult { get; set; }
            public void NotifyDefault(bool value) { }
            public void PerformClick() { action(); }
        }

        /// <summary>Paints a button as the main action of the window, or dimmed when it cannot be used.</summary>
        public static void StyleButton(PowerLib.WinForms.Controls.XButton button, bool primary)
        {
            Color back = Globals.DarkMode ? DarkMode.ButtonBack : SystemColors.Control;
            Color fore = Text;
            if (primary && button.Enabled) { back = Globals.PinkTheme && Globals.DarkMode ? DarkMode.AccentColor : Color.FromArgb(28, 104, 206); fore = Color.White; }
            if (!button.Enabled) fore = Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(92) : SystemColors.GrayText;
            button.StartColor = back;
            button.EndColor = back;
            button.ForeColor = fore;
            button.Invalidate();
        }

        public static void ApplyTheme(Form form)
        {
            if (Globals.DarkMode) DarkMode.Apply(form);
            else DarkMode.ApplyLight(form);
        }
    }

    /// <summary>
    /// ListBox whose rows are painted by a callback. A real ListBox (instead of one Panel per card) keeps keyboard
    /// navigation and scrolling working the same way under Windows and Wine / Winlator.
    /// </summary>
    internal class PresetListBox : ListBox
    {
        public delegate void PaintRow(Graphics g, Rectangle bounds, object item, bool selected);

        private readonly PaintRow paintRow;
        private readonly bool showSelection;

        public PresetListBox(int rowHeight, bool showSelection, PaintRow paintRow)
        {
            this.paintRow = paintRow;
            this.showSelection = showSelection;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = rowHeight;
            IntegralHeight = false;
            BorderStyle = BorderStyle.FixedSingle;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count || e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
            bool selected = showSelection && (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            // painted into a bitmap first, a row drawn in several steps flickers while scrolling
            using (Bitmap buffer = new Bitmap(e.Bounds.Width, e.Bounds.Height))
            {
                using (Graphics g = Graphics.FromImage(buffer))
                {
                    g.Clear(selected ? PresetUi.SelectedBack : PresetUi.ListBack);
                    paintRow(g, new Rectangle(Point.Empty, buffer.Size), Items[e.Index], selected);
                }
                e.Graphics.DrawImageUnscaled(buffer, e.Bounds.Location);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate(); // rows depend on the width
        }
    }
}
