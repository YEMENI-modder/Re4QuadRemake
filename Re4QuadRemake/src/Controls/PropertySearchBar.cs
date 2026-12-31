using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    /// <summary>
    /// Search bar for the property grid, styled as its own clearly separated section (not a
    /// thin bar blending into the tree above or the grid below): a distinct background band
    /// with generous padding, a bold bottom divider line, and a bordered search field + drawn
    /// magnifying-glass button inside it.
    /// </summary>
    public class PropertySearchBar : Panel
    {
        public TextBox SearchField { get; }
        private readonly Button searchButton;
        private readonly Panel fieldBox;

        public event EventHandler SearchSubmitted; // Enter pressed, or button clicked

        public PropertySearchBar()
        {
            Height = 34;
            Padding = new Padding(6, 5, 6, 5);
            BackColor = Color.Gainsboro;

            fieldBox = new Panel
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Dock = DockStyle.Fill
            };

            SearchField = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Location = new Point(4, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            SearchField.TextChanged += (s, e) => Invalidate();
            SearchField.KeyDown += SearchField_KeyDown;

            searchButton = new Button
            {
                FlatStyle = FlatStyle.Flat,
                Size = new Size(22, 22),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            searchButton.FlatAppearance.BorderSize = 0;
            searchButton.FlatAppearance.MouseOverBackColor = Color.Transparent;
            searchButton.FlatAppearance.MouseDownBackColor = Color.Gainsboro;
            searchButton.Paint += SearchButton_Paint;
            searchButton.Click += (s, e) => SearchSubmitted?.Invoke(this, EventArgs.Empty);

            fieldBox.Controls.Add(SearchField);
            fieldBox.Controls.Add(searchButton);
            Controls.Add(fieldBox);

            Resize += (s, e) => LayoutChildren();
            fieldBox.Resize += (s, e) => LayoutChildren();
            LayoutChildren();
        }

        private void LayoutChildren()
        {
            searchButton.Location = new Point(fieldBox.Width - searchButton.Width - 4, (fieldBox.Height - searchButton.Height) / 2);
            SearchField.Size = new Size(Math.Max(10, searchButton.Left - SearchField.Left - 3), fieldBox.Height - 8);
        }

        private void SearchField_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SearchSubmitted?.Invoke(this, EventArgs.Empty);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                SearchField.Clear();
            }
        }

        private void SearchButton_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color iconColor = ForeColorForTheme;

            using (Pen pen = new Pen(iconColor, 1.6f))
            {
                Rectangle circle = new Rectangle(3, 3, 11, 11);
                e.Graphics.DrawEllipse(pen, circle);
                e.Graphics.DrawLine(pen, circle.Right - 1, circle.Bottom - 1, circle.Right + 5, circle.Bottom + 5);
            }
        }

        private Color ForeColorForTheme => Globals.DarkMode ? Color.FromArgb(220, 220, 220) : Color.DimGray;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            // Bold divider line along the bottom, separating this section from the PropertyGrid
            // below it — the same visual language a "3-panel" layout (Tree / Search / Property)
            // needs to read as three distinct sections rather than a bar glued to the grid.
            using (Pen dividerPen = new Pen(Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(20) : Color.DarkGray, 1f))
            {
                e.Graphics.DrawLine(dividerPen, 0, Height - 1, Width, Height - 1);
            }
        }

        public void ApplyTheme()
        {
            if (Globals.DarkMode)
            {
                BackColor = Re4QuadExtremeEditor.src.DarkMode.Shade(35);
                fieldBox.BackColor = Re4QuadExtremeEditor.src.DarkMode.Shade(45);
                SearchField.BackColor = Re4QuadExtremeEditor.src.DarkMode.Shade(45);
                SearchField.ForeColor = Color.FromArgb(220, 220, 220);
            }
            else
            {
                BackColor = Color.Gainsboro;
                fieldBox.BackColor = Color.White;
                SearchField.BackColor = Color.White;
                SearchField.ForeColor = Color.Black;
            }
            searchButton.Invalidate();
            Invalidate();
        }
    }
}
