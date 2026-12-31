using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src.Controls
{
    internal enum UvMode { Move, Turn, Scale, Pan }

    /// <summary>
    /// Shows the triangles of one material on its texture. A click takes an island, a drag on an empty place takes everything in a box,
    /// a drag on the selection changes it (Mode). Wheel = zoom, right or middle button = move the view.
    /// </summary>
    internal sealed class UvCanvas : Control
    {
        private const float MinZoom = 4f, MaxZoom = 20000f;

        private enum Drag { None, Pan, Box, Change }

        private SmdPart part;
        private int[] islands = new int[0];
        private Bitmap picture, still; // still = everything that does not move during a drag
        private float zoom = 300f;     // pixels of one texture width
        private float aspect = 1f;     // height / width of the texture
        private PointF origin = new PointF(20, 20); // place of UV 0,0
        private Drag drag;
        private Point start, last;
        private Func<Vector2, Vector2> change;

        public UvMode Mode;
        public readonly HashSet<int> Selected = new HashSet<int>();
        public event EventHandler SelectionChanged;
        /// <summary>The user finished a drag: the function is the change of the selected coordinates.</summary>
        public event Action<Func<Vector2, Vector2>> Edited;

        public UvCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        }

        /// <param name="picture">Texture or null; it stays the property of the caller.</param>
        public void Show(SmdPart part, Bitmap picture, bool keepSelection)
        {
            this.part = part;
            this.picture = picture;
            aspect = picture == null ? 1f : (float)picture.Height / picture.Width;
            islands = part == null ? new int[0] : UvTools.Islands(part);
            if (!keepSelection) Selected.Clear();
            Selected.RemoveWhere(f => f >= islands.Length);
            Redraw();
        }

        public void SelectAll(bool all)
        {
            Selected.Clear();
            if (all) Selected.UnionWith(Enumerable.Range(0, islands.Length));
            Redraw();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        public void Zoom(float factor) { ZoomAt(factor, new Point(Width / 2, Height / 2)); }

        private void ZoomAt(float factor, Point p)
        {
            float now = Math.Max(MinZoom, Math.Min(MaxZoom, zoom * factor));
            factor = now / zoom;
            origin = new PointF(p.X - (p.X - origin.X) * factor, p.Y - (p.Y - origin.Y) * factor);
            zoom = now;
            Redraw();
        }

        /// <summary>Shows all triangles (or the selected ones).</summary>
        public void Fit()
        {
            if (part == null || islands.Length == 0) return;
            Vector2 low, high;
            UvTools.Bounds(part, Selected.Count > 0 ? (IEnumerable<int>)Selected : Enumerable.Range(0, islands.Length), out low, out high);
            float w = Math.Max(0.05f, high.X - low.X), h = Math.Max(0.05f, high.Y - low.Y) * aspect;
            zoom = Math.Max(MinZoom, Math.Min(MaxZoom, Math.Min((Width - 40) / w, (Height - 40) / h)));
            if (float.IsNaN(zoom)) zoom = 300f;
            origin = new PointF(Width / 2f - (low.X + high.X) / 2 * zoom, Height / 2f - (low.Y + high.Y) / 2 * zoom * aspect);
            Redraw();
        }

        private PointF ToScreen(Vector2 uv) { return new PointF(Limit(origin.X + uv.X * zoom), Limit(origin.Y + uv.Y * zoom * aspect)); }
        private static float Limit(float v) { return float.IsNaN(v) ? 0 : Math.Max(-1e6f, Math.Min(1e6f, v)); } // GDI+ stops at bigger numbers
        private Vector2 ToUv(PointF p) { return new Vector2((p.X - origin.X) / zoom, (p.Y - origin.Y) / (zoom * aspect)); }

        private void Redraw()
        {
            if (still != null) still.Dispose();
            still = null;
            Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Redraw(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing && still != null) still.Dispose();
            still = null;
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 1 || Height < 1) return;
            if (still == null)
            {
                still = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(still)) { DrawTexture(g); DrawFaces(g, Enumerable.Range(0, islands.Length).Where(f => !Selected.Contains(f)), Color.FromArgb(200, 235, 235, 235), null); }
            }
            e.Graphics.DrawImageUnscaled(still, 0, 0);
            DrawFaces(e.Graphics, Selected, Color.FromArgb(255, 170, 40), drag == Drag.Change ? change : null);
            if (drag == Drag.Box)
            {
                Rectangle box = Box();
                using (var fill = new SolidBrush(Color.FromArgb(40, 80, 160, 255))) e.Graphics.FillRectangle(fill, box);
                using (var pen = new Pen(Color.FromArgb(80, 160, 255))) e.Graphics.DrawRectangle(pen, box);
            }
        }

        private void DrawTexture(Graphics g)
        {
            g.Clear(Color.FromArgb(28, 28, 30));
            float w = zoom, h = zoom * aspect;
            int left = (int)Math.Floor(-origin.X / w), right = (int)Math.Floor((Width - origin.X) / w), top = (int)Math.Floor(-origin.Y / h), bottom = (int)Math.Floor((Height - origin.Y) / h);
            if (picture != null && ((long)right - left + 1) * ((long)bottom - top + 1) <= 400)
            {
                g.InterpolationMode = InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++)
                {
                    float px = origin.X + x * w, py = origin.Y + y * h;
                    // only the part that can be seen, a very big picture is slow or fails
                    float x0 = Math.Max(0, px), y0 = Math.Max(0, py), x1 = Math.Min(Width, px + w), y1 = Math.Min(Height, py + h);
                    if (x1 <= x0 || y1 <= y0) continue;
                    g.DrawImage(picture, new RectangleF(x0, y0, x1 - x0, y1 - y0), new RectangleF((x0 - px) / w * picture.Width, (y0 - py) / h * picture.Height, (x1 - x0) / w * picture.Width, (y1 - y0) / h * picture.Height), GraphicsUnit.Pixel);
                }
                using (var dim = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(dim, 0, 0, Width, Height);
            }
            using (var pen = new Pen(Color.FromArgb(110, 90, 170, 255))) g.DrawRectangle(pen, Limit(origin.X), Limit(origin.Y), w, h);
        }

        private void DrawFaces(Graphics g, IEnumerable<int> faces, Color color, Func<Vector2, Vector2> change)
        {
            if (part == null) return;
            using (var pen = new Pen(color))
            {
                foreach (int f in faces)
                {
                    PointF a, b, c;
                    if (change == null) { a = ToScreen(part.Vertices[f * 3].UV); b = ToScreen(part.Vertices[f * 3 + 1].UV); c = ToScreen(part.Vertices[f * 3 + 2].UV); }
                    else { a = ToScreen(change(part.Vertices[f * 3].UV)); b = ToScreen(change(part.Vertices[f * 3 + 1].UV)); c = ToScreen(change(part.Vertices[f * 3 + 2].UV)); }
                    if (Math.Max(a.X, Math.Max(b.X, c.X)) < 0 || Math.Min(a.X, Math.Min(b.X, c.X)) > Width || Math.Max(a.Y, Math.Max(b.Y, c.Y)) < 0 || Math.Min(a.Y, Math.Min(b.Y, c.Y)) > Height) continue;
                    g.DrawPolygon(pen, new[] { a, b, c });
                }
            }
        }

        private Rectangle Box() { return Rectangle.FromLTRB(Math.Min(start.X, last.X), Math.Min(start.Y, last.Y), Math.Max(start.X, last.X), Math.Max(start.Y, last.Y)); }

        private int FaceAt(Point p, Func<int, bool> wanted)
        {
            Vector2 at = ToUv(p);
            float near = 5f / zoom;
            int close = -1;
            for (int f = 0; f < islands.Length; f++)
            {
                if (!wanted(f)) continue;
                Vector2 a = part.Vertices[f * 3].UV, b = part.Vertices[f * 3 + 1].UV, c = part.Vertices[f * 3 + 2].UV;
                float x = Side(a, b, at), y = Side(b, c, at), z = Side(c, a, at);
                if ((x >= 0 && y >= 0 && z >= 0 || x <= 0 && y <= 0 && z <= 0) && (x != 0 || y != 0 || z != 0)) return f;
                if (close < 0 && (Distance(at, a, b) < near || Distance(at, b, c) < near || Distance(at, c, a) < near)) close = f; // thin ones
            }
            return close;
        }

        private static float Side(Vector2 a, Vector2 b, Vector2 p) { return (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X); }

        private static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = d.LengthSquared == 0 ? 0 : Math.Max(0, Math.Min(1, Vector2.Dot(p - a, d) / d.LengthSquared));
            return (p - a - d * t).Length;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (part == null || drag != Drag.None) return;
            start = last = e.Location;
            if (e.Button != MouseButtons.Left || Mode == UvMode.Pan) { drag = Drag.Pan; return; }
            // turning and scaling start anywhere, a small selection is hard to hit with a finger
            bool onSelection = Selected.Count > 0 && (Mode != UvMode.Move || FaceAt(e.Location, Selected.Contains) >= 0);
            drag = onSelection && ModifierKeys == Keys.None ? Drag.Change : Drag.Box;
            change = null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (drag == Drag.None) return;
            if (drag == Drag.Pan)
            {
                origin = new PointF(origin.X + e.X - last.X, origin.Y + e.Y - last.Y);
                last = e.Location;
                Redraw();
                return;
            }
            last = e.Location;
            if (drag == Drag.Change && Moved) change = ChangeOf(start, last);
            Invalidate();
        }

        private bool Moved { get { return Math.Abs(last.X - start.X) > 3 || Math.Abs(last.Y - start.Y) > 3; } }

        private Func<Vector2, Vector2> ChangeOf(Point from, Point to)
        {
            Vector2 low, high;
            UvTools.Bounds(part, Selected, out low, out high);
            Vector2 center = (low + high) / 2;
            if (Mode == UvMode.Move) return UvTools.Transform(center, ToUv(to) - ToUv(from), 0, Vector2.One);
            float moved = to.X - from.X;
            if (Mode == UvMode.Scale) return UvTools.Transform(center, Vector2.Zero, 0, new Vector2((float)Math.Pow(2, moved / 150.0)));
            float degrees = moved / 2;
            if (ModifierKeys == Keys.Shift) degrees = (float)Math.Round(degrees / 15) * 15;
            return UvTools.Transform(center, Vector2.Zero, degrees, Vector2.One);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Drag was = drag;
            drag = Drag.None;
            last = e.Location;
            if (part == null || was == Drag.None || was == Drag.Pan) return;
            if (was == Drag.Change && change != null)
            {
                Func<Vector2, Vector2> done = change;
                change = null;
                if (Edited != null) Edited(done);
                return;
            }
            bool add = (ModifierKeys & (Keys.Shift | Keys.Control)) != 0;
            var hit = new HashSet<int>();
            if (Moved)
            {
                Vector2 a = ToUv(Box().Location), b = ToUv(new Point(Box().Right, Box().Bottom));
                for (int f = 0; f < islands.Length; f++)
                {
                    if (Enumerable.Range(f * 3, 3).Select(i => part.Vertices[i].UV).All(p => p.X >= a.X && p.X <= b.X && p.Y >= a.Y && p.Y <= b.Y)) hit.Add(f);
                }
            }
            else
            {
                int face = FaceAt(e.Location, f => true);
                if (face >= 0) hit.UnionWith(Enumerable.Range(0, islands.Length).Where(f => islands[f] == islands[face]));
            }
            if (add && hit.Count > 0 && hit.IsSubsetOf(Selected)) Selected.ExceptWith(hit);
            else { if (!add) Selected.Clear(); Selected.UnionWith(hit); }
            Redraw();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ZoomAt(e.Delta > 0 ? 1.25f : 0.8f, e.Location);
            var handled = e as HandledMouseEventArgs;
            if (handled != null) handled.Handled = true;
        }
    }
}
