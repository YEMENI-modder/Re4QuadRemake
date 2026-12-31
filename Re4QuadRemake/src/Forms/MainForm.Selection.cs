using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NewAgeTheRender;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private const int ViewportClickSlack = 5;
        private MouseButtons viewportBoxButton;
        private Point viewportBoxStart, viewportBoxEnd;
        private Point overlapPickPoint;
        private readonly List<Object3D> overlapPicks = new List<Object3D>();

        private byte[] ReadViewportPick(int x, int y, bool cycle)
        {
            var point = new Point(x, y);
            if (!cycle || IsViewportDrag(point, overlapPickPoint)) overlapPicks.Clear();
            if (cycle) overlapPickPoint = point;
            var hidden = new List<int>();
            var pixel = new byte[4];
            Object3D picked;
            try
            {
                foreach (var node in overlapPicks)
                {
                    if (node.TreeView != treeViewObjs || DataBase.HiddenNodes.ContainsKey(node.HashCodeID)) continue;
                    DataBase.HiddenNodes.Add(node.HashCodeID, node);
                    hidden.Add(node.HashCodeID);
                }
                picked = ReadPickedObject(x, y, pixel);
            }
            finally
            {
                foreach (int id in hidden) DataBase.HiddenNodes.Remove(id);
            }

            if (cycle && overlapPicks.Count != 0 && (picked == null || overlapPicks.Contains(picked)))
            {
                overlapPicks.Clear();
                picked = ReadPickedObject(x, y, pixel);
            }
            if (cycle && picked != null)
            {
                overlapPicks.Add(picked);
                ShowEditStatus(Lang.T("Overlap pick {0}: {1}", overlapPicks.Count, picked.AltText));
            }
            return pixel;
        }

        private Object3D ReadPickedObject(int x, int y, byte[] pixel)
        {
            TheRender.RenderToSelect(ref camMtx, ref ProjMatrix);
            GL.ReadPixels(x, glControl.Height - 1 - y, 1, 1, PixelFormat.Rgba, PixelType.UnsignedByte, pixel);
            var list = DecodePickList(pixel[2], out _, out _, out _);
            return list?.Nodes[BitConverter.ToUInt16(pixel, 0).ToString()] as Object3D;
        }

        private static bool IsViewportDrag(Point start, Point end)
        {
            return Math.Max(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y)) > ViewportClickSlack;
        }

        private bool CancelViewportBox()
        {
            if (viewportBoxButton == MouseButtons.None) return false;
            viewportBoxButton = MouseButtons.None;
            glControl.Invalidate();
            return true;
        }

        private bool FinishViewportBox(MouseEventArgs e)
        {
            if (viewportBoxButton == MouseButtons.None || e.Button != viewportBoxButton) return false;
            viewportBoxButton = MouseButtons.None;
            viewportBoxEnd = e.Location;

            if (glResourcesLoaded)
            {
                if (IsViewportDrag(viewportBoxStart, viewportBoxEnd))
                {
                    bool extend = (ModifierKeys & (Keys.Control | Keys.Shift)) != 0;
                    SelectViewportBox(ViewportBounds(viewportBoxStart, viewportBoxEnd, glControl.ClientRectangle), extend);
                }
                else if (glControl.ClientRectangle.Contains(e.Location))
                {
                    selectObject(e.X, e.Y);
                }
            }

            glControl.Invalidate();
            return true;
        }

        private static Rectangle ViewportBounds(Point start, Point end, Rectangle viewport)
        {
            return Rectangle.Intersect(viewport, Rectangle.FromLTRB(
                Math.Min(start.X, end.X), Math.Min(start.Y, end.Y),
                Math.Max(start.X, end.X) + 1, Math.Max(start.Y, end.Y) + 1));
        }

        private void SelectViewportBox(Rectangle box, bool extend)
        {
            if (box.Width == 0 || box.Height == 0) return;

            glControl.MakeCurrent();
            TheRender.RenderToSelect(ref camMtx, ref ProjMatrix);
            var pixels = new byte[box.Width * box.Height * 4];
            GL.ReadPixels(box.X, glControl.Height - box.Bottom, box.Width, box.Height,
                PixelFormat.Rgba, PixelType.UnsignedByte, pixels);

            TreeNode effectRow = null;
            var hits = new HashSet<int>();
            var rows = extend ? new Dictionary<int, TreeNode>(treeViewObjs.SelectedNodes) : new Dictionary<int, TreeNode>();
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte type = pixels[i + 2];
                if (type <= 0 || type == 255) continue;

                int id = pixels[i] | (pixels[i + 1] << 8);
                if (!hits.Add(id | (type << 16))) continue;

                TreeNode list = DecodePickList(type, out _, out _, out SubSelection.CamPart camPart);
                TreeNode row = list?.Nodes[id.ToString()];
                if (row is Object3D cameraNode && cameraNode.Group == GroupType.CAM)
                {
                    row = CamTreeRow(cameraNode, camPart); // only what is inside the box; the body is at the position
                    rows[row.GetHashCode()] = row;
                    cameraNode.Expand();
                }
                else if (row is Object3D node)
                {
                    if (IsEffectPick(node))
                    {
                        row = ViewportTreeRow(node);
                        RemoveEffectAliases(rows, node);
                        effectRow = row;
                    }
                    rows[row.GetHashCode()] = row;
                }
            }

            bool jump = Globals.AutoMoveToObjectOnTreeSelect;
            Globals.AutoMoveToObjectOnTreeSelect = false;
            try { treeViewObjs.SelectedNodes = rows; }
            finally { Globals.AutoMoveToObjectOnTreeSelect = jump; }
            if (effectRow != null && !effectRow.IsVisible) effectRow.EnsureVisible();
            treeViewObjs.Invalidate();
        }

        private static bool IsEffectPick(Object3D node)
        {
            return node.Group == GroupType.EFF_EffectEntry || node.Group == GroupType.EFF_Table7_Effect_0
                || node.Group == GroupType.EFF_Table8_Effect_1 || node.Group == GroupType.EFF_Table9;
        }

        private TreeNode ViewportTreeRow(Object3D node)
        {
            if (node.Group != GroupType.EFF_EffectEntry) return node;
            RefreshLinkedEntries();
            return EffectEntryTreeRow(node);
        }

        private static void RemoveEffectAliases(Dictionary<int, TreeNode> rows, Object3D target)
        {
            var aliases = new List<int>();
            foreach (var pair in rows)
                if (ReferenceEquals(pair.Value is LinkedEntryRow link ? link.Target : pair.Value, target))
                    aliases.Add(pair.Key);
            foreach (int alias in aliases) rows.Remove(alias);
        }

        private void SelectViewportEffect(Object3D target)
        {
            TreeNode row = ViewportTreeRow(target);
            Keys modifiers = ModifierKeys;
            if ((modifiers & (Keys.Control | Keys.Shift)) == Keys.None)
            {
                treeViewObjs.ToSelectSingleNode(row);
                return;
            }

            var rows = new Dictionary<int, TreeNode>(treeViewObjs.SelectedNodes);
            bool alreadySelected = DataBase.SelectedNodes.ContainsKey(target.HashCodeID);
            RemoveEffectAliases(rows, target);
            if (!alreadySelected || (modifiers & Keys.Shift) != 0) rows[row.GetHashCode()] = row;
            SubSelection.KeepCamParts(() => treeViewObjs.SelectedNodes = rows);
            if (rows.ContainsKey(row.GetHashCode()) && !row.IsVisible) row.EnsureVisible();
        }

        private static TreeNode DecodePickList(byte type, out int corner, out bool badLock, out SubSelection.CamPart camPart)
        {
            corner = -1;
            badLock = type == SubSelection.PickBadLock;
            camPart = SubSelection.CamPart.None;

            if (type == SubSelection.PickCamPosition || type == SubSelection.PickCamTarget)
            {
                camPart = type == SubSelection.PickCamTarget ? SubSelection.CamPart.Target : SubSelection.CamPart.Position;
                type = 21;
            }
            else if (badLock || type == SubSelection.PickEventItemZone)
            {
                type = 4;
            }
            else if (type == SubSelection.PickItemZone)
            {
                type = 3;
            }
            else if (type >= SubSelection.PickCorner && type < 255)
            {
                int packedCorner = type - SubSelection.PickCorner;
                corner = packedCorner % 4;
                type = (byte)(packedCorner / 4);
            }

            return PickedList(type);
        }

        private Vector2 ViewportNdc(Point p)
        {
            return new Vector2(p.X * 2f / Math.Max(1, glControl.Width) - 1f, 1f - p.Y * 2f / Math.Max(1, glControl.Height));
        }

        private void RenderViewportBox()
        {
            if (viewportBoxButton != MouseButtons.None && IsViewportDrag(viewportBoxStart, viewportBoxEnd))
                DrawViewportBox(viewportBoxStart, viewportBoxEnd);
        }

        private void DrawViewportBox(Point start, Point end)
        {
            Rectangle box = ViewportBounds(start, end, glControl.ClientRectangle);
            if (box.Width == 0 || box.Height == 0) return;

            if (Globals.UseOldGL)
            {
                int bottom = glControl.Height - box.Bottom;
                GL.Enable(EnableCap.ScissorTest);
                GL.ClearColor(Color.Orange);
                ClearBoxEdge(box.Left, bottom, box.Width, 1);
                ClearBoxEdge(box.Left, bottom + box.Height - 1, box.Width, 1);
                ClearBoxEdge(box.Left, bottom, 1, box.Height);
                ClearBoxEdge(box.Right - 1, bottom, 1, box.Height);
                GL.Disable(EnableCap.ScissorTest);
                return;
            }

            Vector2 a = ViewportNdc(box.Location);
            Vector2 b = ViewportNdc(new Point(box.Right, box.Bottom));
            CamZoneRender.SetupView(Matrix4.Identity, Matrix4.Identity);
            GL.Disable(EnableCap.DepthTest);
            CamZoneRender.DrawTrianglesTransparent(new[] { a.X, a.Y, 0, b.X, a.Y, 0, b.X, b.Y, 0, a.X, a.Y, 0, b.X, b.Y, 0, a.X, b.Y, 0 }, new Vector4(1f, 0.6f, 0.1f, 0.15f));
            CamZoneRender.DrawLines(new[] { a.X, a.Y, 0, b.X, a.Y, 0, b.X, a.Y, 0, b.X, b.Y, 0, b.X, b.Y, 0, a.X, b.Y, 0, a.X, b.Y, 0, a.X, a.Y, 0 }, new Vector4(1f, 0.72f, 0.2f, 1f));
            GL.Enable(EnableCap.DepthTest);
        }

        private static void ClearBoxEdge(int x, int y, int width, int height)
        {
            GL.Scissor(x, y, width, height);
            GL.Clear(ClearBufferMask.ColorBufferBit);
        }
    }
}
