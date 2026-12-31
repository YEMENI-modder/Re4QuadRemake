using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Controls;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor.src.Forms
{
    /// <summary>
    /// Materials, UV, colors and normals of one model of the SMD. It stays open beside the main window: every change goes into the file at once
    /// (one Ctrl+Z step), and what is undone there shows here.
    /// </summary>
    internal sealed class ModelEditorForm : Form
    {
        private readonly File_SMD_Group file;
        private readonly ushort line;
        private readonly Action refresh;
        private readonly Func<Action, bool> run;

        private byte[] shown; // the model that is on the screen
        private uint shownTextures;
        private SmdMesh mesh;

        private readonly PresetListBox listParts;
        private readonly UvCanvas canvas;
        private readonly Label labelInfo, labelSelection;
        private readonly Panel tools;
        private readonly Timer watch;
        private readonly List<PowerLib.WinForms.Controls.XButton> modeButtons = new List<PowerLib.WinForms.Controls.XButton>();
        private int toolTop = 8;
        private bool filling;

        /// <param name="run">Runs a change as one step of Ctrl+Z and shows the text of a MapException. False = it failed.</param>
        /// <param name="refresh">Draws the 3D view again.</param>
        public ModelEditorForm(File_SMD_Group file, ushort line, Func<Action, bool> run, Action refresh)
        {
            this.file = file;
            this.line = line;
            this.run = run;
            this.refresh = refresh;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = AppFonts.Inter(8.25F);
            ClientSize = new Size(980, 600);
            MinimumSize = new Size(700, 400);
            KeyPreview = true;

            labelInfo = new Label { Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0), AutoEllipsis = true };
            listParts = new PresetListBox(60, true, PaintPart) { Dock = DockStyle.Left, Width = 210 };
            listParts.SelectedIndexChanged += (s, e) => { if (!filling) ShowPart(false); };

            canvas = new UvCanvas { Dock = DockStyle.Fill };
            canvas.SelectionChanged += (s, e) => UpdateSelection();
            canvas.Edited += change => ChangeUv(change);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4), MinimumSize = new Size(0, 42) };
            Action<eLang, UvMode> mode = (text, m) =>
            {
                var b = PresetUi.NewButton(Lang.GetText(text), 78, null);
                b.Click += (s, e) => { canvas.Mode = m; foreach (var x in modeButtons) PresetUi.StyleButton(x, x == b); };
                modeButtons.Add(b);
                bar.Controls.Add(b);
            };
            mode(eLang.UvModeMove, UvMode.Move); mode(eLang.UvModeTurn, UvMode.Turn); mode(eLang.UvModeScale, UvMode.Scale); mode(eLang.UvModePan, UvMode.Pan);
            bar.Controls.Add(PresetUi.NewButton("-", 34, (s, e) => canvas.Zoom(0.8f)));
            bar.Controls.Add(PresetUi.NewButton("+", 34, (s, e) => canvas.Zoom(1.25f)));
            bar.Controls.Add(PresetUi.NewButton(Lang.GetText(eLang.UvFit), 60, (s, e) => canvas.Fit()));
            bar.Controls.Add(PresetUi.NewButton(Lang.GetText(eLang.UvSelectAll), 60, (s, e) => canvas.SelectAll(true)));
            bar.Controls.Add(PresetUi.NewButton(Lang.GetText(eLang.UvSelectNone), 60, (s, e) => canvas.SelectAll(false)));
            labelSelection = new Label { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0) };

            tools = new Panel { Dock = DockStyle.Right, Width = 250, AutoScroll = true };
            BuildTools();

            var middle = new Panel { Dock = DockStyle.Fill };
            middle.Controls.Add(canvas);
            middle.Controls.Add(labelSelection);
            middle.Controls.Add(bar);
            Controls.Add(middle);
            Controls.Add(listParts);
            Controls.Add(tools);
            Controls.Add(labelInfo);
            PresetUi.ApplyTheme(this);
            PresetUi.StyleButton(modeButtons[0], true);
            KeyDown += OnKey;

            watch = new Timer { Interval = 250 };
            watch.Tick += (s, e) => Reload(false);
            FormClosed += (s, e) => watch.Dispose();
            Shown += (s, e) => { Reload(true); canvas.Fit(); watch.Start(); };
        }

        /// <summary>The main window has the undo steps.</summary>
        public event Action<bool> UndoAsked;

        private void OnKey(object sender, KeyEventArgs e)
        {
            if (ActiveControl is NumericUpDown || ActiveControl is TextBox) return;
            if (e.KeyCode == Keys.Z && e.Control) { if (UndoAsked != null) UndoAsked(!e.Shift); Reload(false); }
            else if (e.KeyCode == Keys.A && e.Control) canvas.SelectAll(true);
            else if (e.KeyCode == Keys.Escape) Close();
            else return;
            e.Handled = e.SuppressKeyPress = true;
        }

        #region tools

        private Label Title(eLang text)
        {
            toolTop += 8;
            var label = new Label { Text = Lang.GetText(text), Font = AppFonts.Inter(8.25F, FontStyle.Bold), Bounds = new Rectangle(10, toolTop, 210, 20) };
            tools.Controls.Add(label);
            toolTop += 22;
            return label;
        }

        private NumericUpDown Number(eLang text, decimal value, decimal low, decimal high, int decimals, decimal step)
        {
            tools.Controls.Add(new Label { Text = Lang.GetText(text), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Bounds = new Rectangle(10, toolTop, 122, 24) });
            var box = new NumericUpDown { Minimum = low, Maximum = high, DecimalPlaces = decimals, Increment = step, Value = value, Bounds = new Rectangle(134, toolTop + 1, 86, 22) };
            tools.Controls.Add(box);
            toolTop += 28;
            return box;
        }

        /// <summary>One row of buttons.</summary>
        private void Buttons(params KeyValuePair<eLang, Action>[] items)
        {
            int width = (210 - 6 * (items.Length - 1)) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                Action click = items[i].Value;
                var b = PresetUi.NewButton(Lang.GetText(items[i].Key), width, (s, e) => click());
                b.Location = new Point(10 + i * (width + 6), toolTop);
                tools.Controls.Add(b);
            }
            toolTop += 36;
        }

        private static KeyValuePair<eLang, Action> Do(eLang text, Action action) { return new KeyValuePair<eLang, Action>(text, action); }

        private void BuildTools()
        {
            Title(eLang.ModelMaterial);
            Buttons(Do(eLang.ModelTexture, () => ChooseTexture(SmdPart.Diffuse, 0, SmdTexture.FormatDiffuse)));
            Buttons(Do(eLang.ModelTransparent, MakeTransparent), Do(eLang.ModelOpaque, () => RemoveTexture(SmdPart.Opacity, SmdPart.FlagOpacity)));
            Buttons(Do(eLang.ModelBump, () => ChooseTexture(SmdPart.Bump, SmdPart.FlagBump, SmdTexture.FormatBump)), Do(eLang.ModelNoBump, () => RemoveTexture(SmdPart.Bump, SmdPart.FlagBump)));

            Title(eLang.ModelUv);
            NumericUpDown u = Number(eLang.UvMoveU, 0, -1000, 1000, 3, 0.1m), v = Number(eLang.UvMoveV, 0, -1000, 1000, 3, 0.1m);
            NumericUpDown turn = Number(eLang.UvTurn, 0, -360, 360, 1, 15), scaleU = Number(eLang.UvScaleU, 1, -100, 100, 3, 0.1m), scaleV = Number(eLang.UvScaleV, 1, -100, 100, 3, 0.1m);
            Buttons(Do(eLang.UvApply, () =>
            {
                if (ChangeUv(center => UvTools.Transform(center, new Vector2((float)u.Value, (float)v.Value), (float)turn.Value, new Vector2((float)scaleU.Value, (float)scaleV.Value))))
                {
                    u.Value = v.Value = turn.Value = 0;
                    scaleU.Value = scaleV.Value = 1;
                }
            }));
            Buttons(Do(eLang.UvFlipU, () => ChangeUv(c => UvTools.Transform(c, Vector2.Zero, 0, new Vector2(-1, 1)))), Do(eLang.UvFlipV, () => ChangeUv(c => UvTools.Transform(c, Vector2.Zero, 0, new Vector2(1, -1)))), Do(eLang.UvTurn90, () => ChangeUv(c => UvTools.Transform(c, Vector2.Zero, 90, Vector2.One))));

            Title(eLang.UvNew);
            var kind = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(10, toolTop, 210, 24) };
            kind.Items.AddRange(new[] { eLang.UvBox, eLang.UvFlat, eLang.UvTop, eLang.UvFront, eLang.UvSide, eLang.UvCylinder }.Select(t => (object)Lang.GetText(t)).ToArray());
            kind.SelectedIndex = 0;
            tools.Controls.Add(kind);
            toolTop += 30;
            NumericUpDown tile = Number(eLang.UvTile, 2, 0.01m, 1000, 2, 0.5m);
            Buttons(Do(eLang.UvProject, () => Change(part => UvTools.Project(part, canvas.Selected, (UvProjection)kind.SelectedIndex, (float)tile.Value * MapTools.Meter, file.GetScale(line)))));

            Title(eLang.ModelColors);
            NumericUpDown alpha = Number(eLang.ModelAlpha, 255, 0, 255, 0, 5);
            Buttons(Do(eLang.ModelSetColor, () => SetColor((byte)alpha.Value)), Do(eLang.ModelNoColors, RemoveColors));

            Title(eLang.ModelNormals);
            NumericUpDown smooth = Number(eLang.ModelSmooth, 30, 0, 180, 0, 5);
            Buttons(Do(eLang.ModelNewNormals, () => ChangeMesh(m => m.MakeNormals((float)smooth.Value))));
            Buttons(Do(eLang.ModelFlip, () => Change(FlipFaces)));

            Title(eLang.ModelSelection);
            Buttons(Do(eLang.ModelToNewObject, ToNewObject), Do(eLang.ModelDeleteFaces, DeleteFaces));
            tools.Controls.Add(new Label { Bounds = new Rectangle(0, toolTop, 1, 8) });
        }

        #endregion

        #region view

        private SmdPart Part { get { return mesh != null && listParts.SelectedIndex >= 0 && listParts.SelectedIndex < mesh.Parts.Count ? mesh.Parts[listParts.SelectedIndex] : null; } }
        private List<SmdTexture> Textures { get { return file.TextureLists.Count == 0 ? new List<SmdTexture>() : file.TextureLists[0]; } }
        private SmdTexture TextureOf(SmdPart part, int slot) { return part.Material[slot] < Textures.Count ? Textures[part.Material[slot]] : null; }

        /// <summary>Reads the model again when it changed (also by Ctrl+Z or by another tool). Closes the window with the file.</summary>
        private void Reload(bool first)
        {
            if (IsDisposed || Disposing) return;
            if (DataBase.FileSMD != file || file.GetModel(line) == null) { if (!first) { watch.Stop(); Close(); } return; }
            byte[] bin = file.GetModel(line).Bin;
            uint textures = (uint)(file.TextureRevision + MapTextures.Revision);
            if (ReferenceEquals(bin, shown) && textures == shownTextures) return;
            int part = listParts.SelectedIndex, parts = mesh == null ? -1 : mesh.Parts.Count, triangles = Part == null ? -1 : Part.TriangleCount;
            shown = bin;
            shownTextures = textures;
            mesh = SmdEditor.MeshOf(file.GetModel(line));
            if (mesh == null) { if (!first) Close(); return; }
            filling = true;
            listParts.BeginUpdate();
            listParts.Items.Clear();
            foreach (SmdPart p in mesh.Parts) listParts.Items.Add(p);
            listParts.EndUpdate();
            if (mesh.Parts.Count > 0) listParts.SelectedIndex = Math.Max(0, Math.Min(part, mesh.Parts.Count - 1));
            filling = false;
            int number = file.GetModelNumber(line), users = MapTools.UsersOf(file, number).Count();
            Text = Lang.GetText(eLang.ModelEditor) + " - SMD " + line.ToString("D3") + " / BIN " + number.ToString("D3");
            labelInfo.Text = string.Format(Lang.GetText(eLang.ModelInfo), mesh.TriangleCount, mesh.Parts.Count) + (users > 1 ? "   " + string.Format(Lang.GetText(eLang.ModelShared), users) : "");
            labelInfo.ForeColor = users > 1 ? PresetUi.Warning : PresetUi.Text;
            ShowPart(parts == mesh.Parts.Count && Part != null && triangles == Part.TriangleCount);
        }

        private void ShowPart(bool keepSelection)
        {
            SmdPart part = Part;
            SmdTexture texture = part == null ? null : TextureOf(part, SmdPart.Diffuse);
            canvas.Show(part, texture == null ? null : MapTextures.Picture(texture, 1024), keepSelection);
            if (!keepSelection) canvas.Fit();
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            labelSelection.Text = string.Format(Lang.GetText(eLang.ModelSelected), canvas.Selected.Count, Part == null ? 0 : Part.TriangleCount);
        }

        private void PaintPart(Graphics g, Rectangle bounds, object item, bool selected)
        {
            var part = (SmdPart)item;
            SmdTexture texture = TextureOf(part, SmdPart.Diffuse);
            Bitmap picture = texture == null ? null : MapTextures.Picture(texture, 128);
            var box = new Rectangle(6, 6, 48, 48);
            using (var back = new SolidBrush(Color.FromArgb(60, 60, 66))) g.FillRectangle(back, box);
            if (picture != null) g.DrawImage(picture, box);
            string kinds = string.Join(" ", new[] { (part.Material[SmdPart.Flag] & SmdPart.FlagOpacity) != 0 ? "ALPHA" : null, (part.Material[SmdPart.Flag] & SmdPart.FlagBump) != 0 ? "BUMP" : null, (part.Material[SmdPart.Flag] & SmdPart.FlagSpecular) != 0 ? "SPEC" : null }.Where(k => k != null));
            int width = bounds.Width - 66;
            PresetUi.DrawLine(g, texture == null ? Lang.GetText(eLang.MapTextureMissing) : texture.ToString(), Font, new Rectangle(60, 6, width, 16), picture == null ? PresetUi.Warning : PresetUi.Text);
            PresetUi.DrawLine(g, string.Format(Lang.GetText(eLang.ModelTriangles), part.TriangleCount), Font, new Rectangle(60, 23, width, 16), PresetUi.Muted);
            PresetUi.DrawLine(g, kinds, Font, new Rectangle(60, 40, width, 16), PresetUi.Muted);
        }

        #endregion

        #region changes

        private bool ChangeMesh(Action<SmdMesh> change)
        {
            if (mesh == null) return false;
            SmdMesh copy = mesh.Clone();
            bool done = run(() => { change(copy); MapTools.SetMesh(file, file.GetModelNumber(line), copy); });
            Reload(false);
            refresh();
            return done;
        }

        /// <summary>Changes the shown material; without a selection all its triangles are taken.</summary>
        private bool Change(Action<SmdPart> change)
        {
            int index = listParts.SelectedIndex;
            if (Part == null) return false;
            if (canvas.Selected.Count == 0) canvas.SelectAll(true);
            return ChangeMesh(m => change(m.Parts[index]));
        }

        private bool ChangeUv(Func<Vector2, Vector2> change) { return Change(part => UvTools.Change(part, canvas.Selected, change)); }

        private bool ChangeUv(Func<Vector2, Func<Vector2, Vector2>> changeAround)
        {
            return Change(part =>
            {
                Vector2 low, high;
                UvTools.Bounds(part, canvas.Selected, out low, out high);
                UvTools.Change(part, canvas.Selected, changeAround((low + high) / 2));
            });
        }

        private void FlipFaces(SmdPart part)
        {
            foreach (int f in canvas.Selected)
            {
                SmdVertex a = part.Vertices[f * 3], b = part.Vertices[f * 3 + 1], c = part.Vertices[f * 3 + 2];
                a.Normal = -a.Normal; b.Normal = -b.Normal; c.Normal = -c.Normal;
                part.Vertices[f * 3] = c; part.Vertices[f * 3 + 1] = b; part.Vertices[f * 3 + 2] = a;
            }
        }

        private void ChooseTexture(int slot, byte flag, uint format)
        {
            int index = listParts.SelectedIndex;
            if (Part == null) return;
            using (var window = new MapTextureForm(file, true, TextureOf(Part, slot)))
            {
                if (window.ShowDialog(this) != DialogResult.OK) return;
                SmdTexture texture = window.Chosen.Clone();
                if (texture.Format != format && slot != SmdPart.Diffuse) texture.Format = format;
                Set(index, slot, flag, () => MapTools.TextureNumber(file, texture));
            }
        }

        private void Set(int index, int slot, byte flag, Func<byte> number)
        {
            ChangeMesh(m =>
            {
                byte[] material = m.Parts[index].Material;
                material[slot] = number();
                material[SmdPart.Flag] |= flag;
            });
        }

        private void RemoveTexture(int slot, byte flag)
        {
            int index = listParts.SelectedIndex;
            if (Part == null) return;
            ChangeMesh(m => { m.Parts[index].Material[slot] = SmdPart.NoTexture; m.Parts[index].Material[SmdPart.Flag] &= (byte)~flag; });
        }

        /// <summary>Uses the transparent pixels of the texture itself; when it has none another image is chosen for it.</summary>
        private void MakeTransparent()
        {
            int index = listParts.SelectedIndex;
            SmdTexture texture = Part == null ? null : TextureOf(Part, SmdPart.Diffuse);
            if (texture == null) return;
            byte[] image = MapTextures.Bytes(texture), mask = image == null ? null : TexturePack.OpacityOf(image);
            if (mask != null)
            {
                DialogResult answer = MessageBox.Show(Lang.GetText(eLang.ModelUseOwnAlpha), Lang.GetText(eLang.ModelTransparent), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (answer == DialogResult.Cancel) return;
                if (answer == DialogResult.Yes) { Set(index, SmdPart.Opacity, SmdPart.FlagOpacity, () => MapTools.AddImage(file, mask, SmdTexture.FormatOpacity)); return; }
            }
            ChooseTexture(SmdPart.Opacity, SmdPart.FlagOpacity, SmdTexture.FormatOpacity);
        }

        private void SetColor(byte alpha)
        {
            int index = listParts.SelectedIndex;
            if (Part == null) return;
            using (var dialog = new ColorDialog { FullOpen = true, Color = Color.White })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (canvas.Selected.Count == 0) canvas.SelectAll(true);
                Color color = dialog.Color;
                ChangeMesh(m =>
                {
                    m.HasColors = true;
                    foreach (int f in canvas.Selected) for (int i = f * 3; i < f * 3 + 3; i++)
                    {
                        SmdVertex v = m.Parts[index].Vertices[i];
                        v.R = color.R; v.G = color.G; v.B = color.B; v.A = alpha;
                        m.Parts[index].Vertices[i] = v;
                    }
                });
            }
        }

        private void RemoveColors()
        {
            ChangeMesh(m => { m.HasColors = false; m.Each(v => { v.R = v.G = v.B = v.A = 255; return v; }); });
        }

        private static void Take(SmdPart part, ICollection<int> faces, bool keep)
        {
            part.Vertices = Enumerable.Range(0, part.TriangleCount).Where(f => faces.Contains(f) == keep).SelectMany(f => part.Vertices.GetRange(f * 3, 3)).ToList();
        }

        private bool SelectionIsWholeModel()
        {
            if (canvas.Selected.Count == 0) { MessageBox.Show(Lang.GetText(eLang.ModelSelectFirst), Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return true; }
            if (canvas.Selected.Count < mesh.TriangleCount) return false;
            MessageBox.Show(Lang.GetText(eLang.ModelNotAll), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private void DeleteFaces()
        {
            int index = listParts.SelectedIndex;
            if (Part == null || SelectionIsWholeModel()) return;
            var faces = new HashSet<int>(canvas.Selected);
            ChangeMesh(m => Take(m.Parts[index], faces, false));
        }

        private void ToNewObject()
        {
            int index = listParts.SelectedIndex;
            if (Part == null || SelectionIsWholeModel()) return;
            var faces = new HashSet<int>(canvas.Selected);
            ChangeMesh(m =>
            {
                SmdMesh piece = m.Clone();
                Take(piece.Parts[index], faces, true);
                piece.Parts = new List<SmdPart> { piece.Parts[index] };
                Take(m.Parts[index], faces, false);
                MapTools.AddLine(file, MapTools.AddModel(file, piece), null, file.Lines[line]);
            });
        }

        #endregion
    }
}
