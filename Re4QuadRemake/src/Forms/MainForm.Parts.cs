using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using PowerLib.WinForms.Controls;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Map;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor
{
    // Edit Map Mode > Edit Parts: the bar above the 3D view and the mouse. The work is done in SmdParts.
    public partial class MainForm
    {
        private FlowLayoutPanel panelParts;
        private readonly Dictionary<XButton, eLang> partButtons = new Dictionary<XButton, eLang>();
        private Label labelParts;
        private bool partBoxOnCameraButton;     // the button Box: the camera button draws the box too
        private Point partBoxStart, partBoxEnd;
        private MouseButtons partBoxButton = MouseButtons.None;

        #region bar

        private void InitPartsBar()
        {
            panelParts = new FlowLayoutPanel { Name = "panelParts", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(2), Font = AppFonts.Inter(8.25F) };
            AddPartButton(eLang.PartMode, () => SetPartMode(!SmdParts.On));
            AddPartButton(eLang.PartPiece, () => SmdParts.Kind = SmdPartKind.Piece);
            AddPartButton(eLang.PartSurface, () => SmdParts.Kind = SmdPartKind.Surface);
            AddPartButton(eLang.PartTexture, () => SmdParts.Kind = SmdPartKind.Texture);
            AddPartButton(eLang.PartFace, () => SmdParts.Kind = SmdPartKind.Face);
            AddPartButton(eLang.PartBox, () => partBoxOnCameraButton = !partBoxOnCameraButton);
            AddPartButton(eLang.PartThrough, () => SmdParts.Through = !SmdParts.Through);
            AddPartButton(eLang.PartStretch, () => SmdParts.Stretch = !SmdParts.Stretch);
            AddPartButton(eLang.PartCopy, () => { if (NeedParts()) RunMapChange(SmdParts.Copy); });
            AddPartButton(eLang.PartSeparate, SeparateParts);
            AddPartButton(eLang.PartDelete, DeleteParts);
            AddPartButton(eLang.PartClear, SmdParts.Clear);
            labelParts = new Label { AutoSize = false, Height = 18, AutoEllipsis = true, Margin = new Padding(6, 8, 3, 0) };
            panelParts.Controls.Add(labelParts);
            panelGL.Controls.Add(panelParts);
            panelParts.SendToBack(); // docked before the 3D view, which fills the rest
            UpdatePartsBar();
        }

        private void AddPartButton(eLang text, Action click)
        {
            XButton button = PresetUi.NewButton("", 60, (s, e) => { click(); UpdatePartsBar(); glControl.Invalidate(); });
            button.Height = 26;
            button.TabStop = false;
            button.Margin = new Padding(2);
            partButtons.Add(button, text);
            panelParts.Controls.Add(button);
        }

        private bool IsPartButtonOn(eLang text)
        {
            switch (text)
            {
                case eLang.PartMode: return SmdParts.On;
                case eLang.PartPiece: return SmdParts.Kind == SmdPartKind.Piece;
                case eLang.PartSurface: return SmdParts.Kind == SmdPartKind.Surface;
                case eLang.PartTexture: return SmdParts.Kind == SmdPartKind.Texture;
                case eLang.PartFace: return SmdParts.Kind == SmdPartKind.Face;
                case eLang.PartBox: return partBoxOnCameraButton;
                case eLang.PartThrough: return SmdParts.Through;
                case eLang.PartStretch: return SmdParts.Stretch;
                default: return false;
            }
        }

        private void UpdatePartsBar()
        {
            if (panelParts == null) return;
            panelParts.Visible = Globals.EditMapMode;
            panelParts.SuspendLayout();
            foreach (var x in partButtons)
            {
                x.Key.Text = Lang.GetText(x.Value);
                x.Key.Width = TextRenderer.MeasureText(x.Key.Text, x.Key.Font).Width + 18;
                x.Key.Visible = SmdParts.On || x.Value == eLang.PartMode;
                PresetUi.StyleButton(x.Key, IsPartButtonOn(x.Value));
            }
            labelParts.Visible = SmdParts.On;
            labelParts.ForeColor = PresetUi.Muted;
            int count = SmdParts.Count;
            // always as wide as the longer text: another row in the bar would resize the 3D view with every click
            labelParts.Width = TextRenderer.MeasureText(Lang.GetText(eLang.PartHint), labelParts.Font).Width + 8;
            labelParts.Text = count == 0 ? Lang.GetText(eLang.PartHint) : string.Format(Lang.GetText(eLang.PartCount), count);
            panelParts.ResumeLayout();
        }

        private void SetPartMode(bool on)
        {
            if (on && !NeedMap()) on = false;
            if (gizmoTool.IsDragging) EndGizmoDrag();
            SmdParts.On = on;
            partBoxButton = MouseButtons.None;
            if (!on) SmdParts.Clear();
            else if (currentBlenderTool == BlenderTool.View) SetBlenderTool(BlenderTool.Move); // or there would be nothing to pull at
            UpdatePartsBar();
            glControl.Invalidate();
        }

        private bool NeedParts()
        {
            if (SmdParts.Count > 0) return true;
            MapMessage(Lang.GetText(eLang.PartNothing), MessageBoxIcon.Information);
            return false;
        }

        private void DeleteParts()
        {
            if (!NeedParts()) return;
            RunMapChange(() =>
            {
                treeViewObjs.SelectedNodes = null; // an object without triangles leaves the tree
                SmdParts.Delete();
            });
            UpdatePartsBar();
        }

        private void SeparateParts()
        {
            if (!NeedParts()) return;
            List<Object3D> made = null;
            if (!RunMapChange(() => made = SmdParts.Separate())) return;
            SetPartMode(false); // they are whole objects now
            SelectMapObjects(made);
        }

        #endregion

        #region mouse

        private bool PartMouseDown(MouseEventArgs e)
        {
            if (!SmdParts.Active || partBoxButton != MouseButtons.None || TheRender.CameraViewState.ActiveThisFrame) return false;
            if (e.Button == CameraMouseButton)
            {
                if (!partBoxOnCameraButton) return false;
                if (TryStartGizmoDrag(e.X, e.Y)) { glControl.Invalidate(); return true; }
            }
            else if (e.Button != SelectMouseButton || gizmoTool.IsDragging) return false;
            partBoxButton = e.Button;
            partBoxStart = partBoxEnd = e.Location;
            return true;
        }

        private bool PartBoxMove(MouseEventArgs e)
        {
            if (partBoxButton == MouseButtons.None) return false;
            partBoxEnd = e.Location;
            glControl.Invalidate();
            return true;
        }

        private bool IsPartBox { get { return partBoxButton != MouseButtons.None && IsViewportDrag(partBoxStart, partBoxEnd); } }

        private bool PartBoxUp(MouseEventArgs e)
        {
            if (partBoxButton == MouseButtons.None || e.Button != partBoxButton) return false;
            partBoxEnd = e.Location;
            bool box = IsPartBox;
            partBoxButton = MouseButtons.None;
            if (!SmdParts.Active) return true;
            if (box)
            {
                Vector2 a = ViewportNdc(partBoxStart), b = ViewportNdc(partBoxEnd);
                SmdParts.Box(Vector2.ComponentMin(a, b), Vector2.ComponentMax(a, b), camMtx, ProjMatrix, SmdParts.Through ? null : PartsInFront(), isControlDown);
            }
            else
            {
                Vector3 origin, direction;
                cornerView.SetView(camMtx, ProjMatrix, glControl.Width, glControl.Height);
                if (cornerView.BuildRay(e.X, e.Y, out origin, out direction))
                {
                    ushort? line = SmdParts.Click(origin, direction, isControlDown);
                    if (line.HasValue) SelectLineOfPart(line.Value);
                }
            }
            UpdatePartsBar();
            glControl.Invalidate();
            return true;
        }

        /// <summary>The tree and the properties follow, the camera stays where it is.</summary>
        private void SelectLineOfPart(ushort line)
        {
            Object3D node = DataBase.NodeSMD.Nodes.Cast<Object3D>().FirstOrDefault(n => n.ObjLineRef == line);
            if (node == null || DataBase.SelectedNodes.ContainsKey(node.GetHashCode()) && (isControlDown || DataBase.SelectedNodes.Count == 1)) return;
            bool jump = Globals.AutoMoveToObjectOnTreeSelect;
            Globals.AutoMoveToObjectOnTreeSelect = false;
            try { if (isControlDown) treeViewObjs.ToSelectMultiNode(node); else treeViewObjs.ToSelectSingleNode(node); }
            finally { Globals.AutoMoveToObjectOnTreeSelect = jump; }
        }

        /// <summary>Answers from the depth of the picture whether a place is hidden.</summary>
        private Func<Vector2, float, bool> PartsInFront()
        {
            int w = glControl.Width, h = glControl.Height;
            TheRender.RenderToSelect(ref camMtx, ref ProjMatrix);
            var depth = new float[w * h];
            GL.ReadPixels(0, 0, w, h, PixelFormat.DepthComponent, PixelType.Float, depth);
            float a = ProjMatrix.M33, b = ProjMatrix.M43;
            return (at, distance) =>
            {
                int x = Math.Max(0, Math.Min(w - 1, (int)((at.X + 1f) * 0.5f * w))), y = Math.Max(0, Math.Min(h - 1, (int)((at.Y + 1f) * 0.5f * h)));
                float seen = b / (depth[y * w + x] * 2f - 1f + a); // distance of what is drawn there
                return distance <= seen * 1.01f + 0.05f || seen <= 0f;
            };
        }

        private void RenderPartBox()
        {
            if (IsPartBox) DrawViewportBox(partBoxStart, partBoxEnd);
        }

        #endregion
    }
}
