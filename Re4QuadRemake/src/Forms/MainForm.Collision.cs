using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // SAT / EAT: single corners of the faces.
    public partial class MainForm
    {
        private readonly Dictionary<ToolStripItem, eLang> collisionCornerItems = new Dictionary<ToolStripItem, eLang>();
        private ToolStripItem treeMenuCornerSeparator, treeMenuCornerNearest;
        // the corners are found with the view, also while the gizmo is not on
        private readonly Gizmo cornerView = new Gizmo();

        private void InitCollisionCornerMenus()
        {
            toolStripMenuItemCollisionOptions.DropDownItems.Add(new ToolStripSeparator());
            AddCornerOption(eLang.CollisionShowCorners, Globals.CollisionShowCorners, on => Globals.CollisionShowCorners = on);
            AddCornerOption(eLang.CollisionSnapCorners, Globals.CollisionSnapCorners, on => Globals.CollisionSnapCorners = on);
            AddCornerOption(eLang.CollisionMoveConnected, Globals.CollisionMoveConnected, on => Globals.CollisionMoveConnected = on);
            var nearest = new ToolStripMenuItem { Name = "toolStripMenuItemCollisionNearest" };
            nearest.Click += (s, e) => CornersToNearest();
            collisionCornerItems.Add(nearest, eLang.CollisionCornerNearest);
            toolStripMenuItemCollisionOptions.DropDownItems.Add(nearest);
            UpdateCollisionCornerTexts();
        }

        private void AddCornerOption(eLang text, bool on, Action<bool> set)
        {
            var item = new ToolStripMenuItem { Name = "toolStripMenuItem" + text, CheckOnClick = true, Checked = on };
            item.Click += (s, e) => { set(item.Checked); glControl.Invalidate(); };
            collisionCornerItems.Add(item, text);
            toolStripMenuItemCollisionOptions.DropDownItems.Add(item);
        }

        private void UpdateCollisionCornerTexts()
        {
            foreach (var item in collisionCornerItems) item.Key.Text = Lang.GetText(item.Value);
        }

        private void InitCollisionTreeMenu()
        {
            treeMenu.Items.Add(treeMenuCornerSeparator = new ToolStripSeparator());
            treeMenuCornerNearest = treeMenu.Items.Add("", null, (s, e) => CornersToNearest());
        }

        private void UpdateCollisionTreeMenu(Object3D node)
        {
            treeMenuCornerSeparator.Visible = treeMenuCornerNearest.Visible = CollisionCorners.IsFace(node);
            treeMenuCornerNearest.Text = Lang.GetText(eLang.CollisionCornerNearest);
        }

        /// <summary>A click on a corner of a selected face takes that corner; with Ctrl also others of the same face.</summary>
        private bool SelectFaceCorner(int mx, int my)
        {
            if (CollisionCorners.Faces().Count == 0) return false;
            cornerView.SetView(camMtx, ProjMatrix, glControl.Width, glControl.Height);
            Object3D face;
            int corner;
            if (!CollisionCorners.Hit(cornerView, mx, my, out face, out corner)) return false;
            SubSelection.SetCorner(face, corner, isControlDown);
            return true;
        }

        private void CornersToNearest()
        {
            Object3D face = SubSelection.Node;
            if (!CollisionCorners.IsFace(face) || SubSelection.CornersOf(face) == 0)
            {
                MessageBox.Show(Lang.GetText(eLang.CollisionChooseCorner), "SAT / EAT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int moved;
            using (UndoManager.Track(new[] { GroupType.SAT, GroupType.EAT })) moved = CollisionCorners.ToNearest(face);
            if (moved == 0) MessageBox.Show(Lang.GetText(eLang.CollisionCornerNothingNear), "SAT / EAT", MessageBoxButtons.OK, MessageBoxIcon.Information);
            propertyGridObjs.Refresh();
            glControl.Invalidate();
        }
    }
}
