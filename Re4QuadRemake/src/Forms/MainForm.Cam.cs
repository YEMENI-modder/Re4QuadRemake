using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Forms;
using PowerLib.WinForms.Controls;
using SM = Re4QuadExtremeEditor.src.Class.ShortcutManager;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // CAM: camera view, playing an animation and the check of the file.
    public partial class MainForm
    {
        private ToolStripItem treeMenuCamSeparator, treeMenuCamView, treeMenuCamPlay, treeMenuCamPositions, treeMenuCamTargets, treeMenuCamCheck;

        private void InitCamMenus()
        {
            InsertMenuItemAfter(toolStripMenuItemBadLocks, "toolStripMenuItemPlayCam", eLang.toolStripMenuItemPlayCam, (s, e) => PlayCamAnimation());
            InsertMenuItemAfter(toolStripMenuItemBadLocks, "toolStripMenuItemCamView", eLang.toolStripMenuItemCamView, (s, e) => ToggleEnterCamView(true));
        }

        private XButton buttonCamView, buttonCamPlay, buttonCamSnap;
        private XButton buttonRtpSnap, buttonRtpLink, buttonRtpUnlink;
        private XButton buttonAnmStart, buttonAnmTimeline;
        private bool showingSnap;
        private enum BarTools { Cam, Rtp, Anm }
        private BarTools barTools = BarTools.Cam;
        private int anmButtonState = -1;
        private readonly ToolTip camTips = new ToolTip();
        private int camButtonsState = -1;
        private TreeNode camSnapAnchor;

        /// <summary>At the right end of the Gizmo bar, one set at a time: the tools of the selected RTP nodes or ANM records, else CAM View and Play CAM.</summary>
        private void InitCamButtons()
        {
            buttonCamSnap = AddCamButton(SnapSelectedCamParts);
            buttonCamSnap.Visible = false;
            buttonRtpSnap = AddCamButton(() => EditSelectedRtpNodes((file, ids) => file.SnapNode(ids[1], ids[0]), exactlyTwo: true));
            buttonRtpLink = AddCamButton(() => EditSelectedRtpNodes((file, ids) => file.LinkNodes(ids[0], ids.Skip(1))));
            buttonRtpUnlink = AddCamButton(() => EditSelectedRtpNodes((file, ids) => file.UnlinkNodes(ids[0], ids.Skip(1))));
            buttonAnmStart = AddCamButton(StartSelectedAnm);
            buttonAnmTimeline = orientationControl.AddRightButton((sender, args) => OpenAnmTimeline()); // the new window keeps the focus
            buttonAnmStart.Visible = buttonAnmTimeline.Visible = false;
            buttonRtpSnap.Visible = buttonRtpLink.Visible = buttonRtpUnlink.Visible = false;
            buttonCamView = AddCamButton(() => ToggleEnterCamView(true));
            buttonCamPlay = AddCamButton(PlayCamAnimation);
            panelControls.SizeChanged += (sender, args) => LayoutCamButtons();
            UpdateCamButtons(true);
            LayoutCamButtons();
        }

        private XButton AddCamButton(Action action)
        {
            return orientationControl.AddRightButton((sender, args) => { action(); glControl.Focus(); });
        }

        private void LayoutCamButtons()
        {
            objectMove.Width = Math.Max(0, panelControls.ClientSize.Width - cameraMove.Width);
            if (buttonCamView != null) FitCamButtons();
        }

        /// <summary>In a small window the shortcuts are left out, they are in the tooltips too.</summary>
        private void FitCamButtons()
        {
            XButton[] all = { buttonCamSnap, buttonRtpSnap, buttonRtpLink, buttonRtpUnlink, buttonAnmStart, buttonAnmTimeline, buttonCamView, buttonCamPlay };
            if (all.Any(b => b?.Tag == null)) return; // no texts yet
            Func<string, int> widthOf = text => TextRenderer.MeasureText(text, buttonCamView.Font).Width + 18;
            Func<XButton, string> full = b => ((string[])b.Tag)[0] + ((string[])b.Tag)[1];
            bool cam = barTools == BarTools.Cam, rtp = barTools == BarTools.Rtp, anm = barTools == BarTools.Anm;
            bool[] shown = { showingSnap, rtp, rtp, rtp, anm, anm, cam, cam };
            int need = all.Where((b, i) => shown[i]).Sum(b => widthOf(full(b)) + b.Margin.Horizontal);
            bool keys = need <= orientationControl.RoomForButtons;
            foreach (XButton b in all)
            {
                b.Text = keys ? full(b) : ((string[])b.Tag)[0];
                b.Width = widthOf(b.Text);
            }
        }

        private void UpdateCamButtons(bool texts = false)
        {
            if (buttonCamView == null) return;
            ShowBarTools();
            UpdateRtpButtons(texts);
            UpdateAnmButtons(texts);
            bool canSnap = CanSnapCamPoints();
            if (showingSnap != canSnap)
            {
                buttonCamSnap.Visible = showingSnap = canSnap;
                FitCamButtons();
            }
            int state = !TheRender.CameraViewState.Enabled ? 0 : CamPlayer.Playing ? 2 : 1;
            if (!texts && state == camButtonsState) return;
            camButtonsState = state;
            if (texts)
            {
                SetCamButton(buttonCamView, Lang.GetText(eLang.CamBarView), Lang.GetText(eLang.toolStripMenuItemCamView), "ToggleCamView");
                SetCamButton(buttonCamPlay, Lang.GetText(eLang.CamBarPlay), Lang.GetText(eLang.toolStripMenuItemPlayCam), "PlayCam");
                SetCamButton(buttonCamSnap, Lang.T("Snap"), Lang.T("Snap all selected CAM positions and directions to the first selected point."), "SnapCam");
                FitCamButtons();
            }
            PresetUi.StyleButton(buttonCamView, state == 1);
            PresetUi.StyleButton(buttonCamPlay, state == 2);
            PresetUi.StyleButton(buttonCamSnap, canSnap);
        }

        /// <summary>The set of buttons that fits the selection. While a camera is shown its buttons stay: they lead out of it.</summary>
        private void ShowBarTools()
        {
            var rows = treeViewObjs.SelectedNodes.Values;
            BarTools wanted = rows.Count == 0 || TheRender.CameraViewState.Enabled ? BarTools.Cam : rows.All(IsRtpNode) ? BarTools.Rtp
                : rows.All(row => row is Object3D node && node.Group == GroupType.ANM) ? BarTools.Anm : BarTools.Cam;
            if (wanted == barTools) return;
            barTools = wanted;
            buttonRtpSnap.Visible = buttonRtpLink.Visible = buttonRtpUnlink.Visible = wanted == BarTools.Rtp;
            buttonAnmStart.Visible = buttonAnmTimeline.Visible = wanted == BarTools.Anm;
            buttonCamView.Visible = buttonCamPlay.Visible = wanted == BarTools.Cam;
            FitCamButtons();
        }

        private void UpdateAnmButtons(bool texts)
        {
            int state = barTools == BarTools.Anm && AnmPlayer.IsShown(SelectedAnmRecord(out _, out _)) ? 1 : 0;
            if (!texts && state == anmButtonState) return;
            anmButtonState = state;
            SetCamButton(buttonAnmStart, Lang.T(state == 1 ? "Stop ANM" : "Start ANM"), Lang.T("Play the selected animation on its model. Again = stop and put the model back."), null);
            SetCamButton(buttonAnmTimeline, Lang.T("Timeline ANM"), Lang.T("Open the ANM6 timeline."), null);
            PresetUi.StyleButton(buttonAnmStart, state == 1);
            PresetUi.StyleButton(buttonAnmTimeline, false);
            FitCamButtons();
        }

        /// <summary>From the start. A second press puts the model back in its place. Another record = that one starts.</summary>
        private void StartSelectedAnm()
        {
            byte[] record = SelectedAnmRecord(out bool reverse, out _);
            bool stop = AnmPlayer.IsShown(record);
            // the menu's own playback would go on after Stop
            Globals.PlayAnm = false;
            if (playAnmMenu != null) playAnmMenu.Checked = false;
            if (stop) AnmPlayer.Restart();
            else if (record == null || !AnmPlayer.Start(record, reverse, false)) ShowEditStatus(Lang.T("The animation has an unresolved or circular link."));
            else if (DataBase.SelectedRoom?.HasAnmModel(record[File_ANM_Group.Model], record[File_ANM_Group.Target] == 1) != true)
                ShowEditStatus(Lang.T("The room on screen does not have this model. Load it from its SMD."));
            UpdateCamButtons();
            glControl.Invalidate();
        }

        private bool IsRtpNode(TreeNode row)
        {
            return DataBase.FileRTP != null && row is Object3D node && node.Group == GroupType.RTP &&
                node.Parent == DataBase.NodeRTP && node.ObjLineRef < DataBase.FileRTP.Nodes.Count;
        }

        private void UpdateRtpButtons(bool texts)
        {
            var selection = treeViewObjs.SelectedNodes;
            bool show = barTools == BarTools.Rtp;
            if (texts)
            {
                SetCamButton(buttonRtpSnap, Lang.T("Snap RTP"), Lang.T("Move the second selected RTP node to the first node."), null);
                SetCamButton(buttonRtpLink, Lang.T("Link RTP"), Lang.T("Create two-way links from the first selected RTP node to all other selected RTP nodes."), null);
                SetCamButton(buttonRtpUnlink, Lang.T("Unlink RTP"), Lang.T("Remove two-way links from the first selected RTP node to all other selected RTP nodes."), null);
            }
            bool canSnap = show && selection.Count == 2;
            bool canLink = show && selection.Count >= 2;
            if (texts || buttonRtpSnap.Enabled != canSnap)
            {
                buttonRtpSnap.Enabled = canSnap;
                PresetUi.StyleButton(buttonRtpSnap, false);
            }
            if (texts || buttonRtpLink.Enabled != canLink)
            {
                buttonRtpLink.Enabled = buttonRtpUnlink.Enabled = canLink;
                PresetUi.StyleButton(buttonRtpLink, false);
                PresetUi.StyleButton(buttonRtpUnlink, false);
            }
        }

        private void EditSelectedRtpNodes(Action<File_RTP_Group, int[]> edit, bool exactlyTwo = false)
        {
            var selection = treeViewObjs.SelectedNodes;
            if (selection.Count < 2 || (exactlyTwo && selection.Count != 2) || !selection.Values.All(IsRtpNode)) return;

            var ids = selection.Values.Cast<Object3D>().Select(node => (int)node.ObjLineRef).ToArray();
            using (UndoManager.TrackSelected())
                edit(DataBase.FileRTP, ids);

            UpdatePropertyGrid();
            treeViewObjs.Invalidate();
            glControl.Invalidate();
        }

        private void SetCamButton(XButton button, string name, string tip, string shortcut)
        {
            string keys = shortcut == null ? "" : SM.HintText(shortcut);
            keys = keys.Length == 0 ? "" : " (" + keys + ")";
            button.Tag = new[] { name, keys };
            camTips.SetToolTip(button, tip + keys);
        }

        private void InitCamTreeMenu()
        {
            treeMenu.Items.Add(treeMenuCamSeparator = new ToolStripSeparator());
            treeMenuCamView = treeMenu.Items.Add("", null, (s, e) => ToggleEnterCamView(true));
            treeMenuCamPlay = treeMenu.Items.Add("", null, (s, e) => PlayCamAnimation());
            treeMenuCamPositions = treeMenu.Items.Add("", null, (s, e) => ChooseCamParts(SubSelection.CamPart.Position));
            treeMenuCamTargets = treeMenu.Items.Add("", null, (s, e) => ChooseCamParts(SubSelection.CamPart.Target));
            treeMenuCamCheck = treeMenu.Items.Add("", null, (s, e) => CheckCamFile());
        }

        private void UpdateCamTreeMenu(Object3D node)
        {
            bool cam = node.Group == GroupType.CAM || node.Group == GroupType.CAM_ZONE;
            treeMenuCamSeparator.Visible = treeMenuCamView.Visible = treeMenuCamPlay.Visible = treeMenuCamCheck.Visible = cam;
            treeMenuCamPositions.Visible = treeMenuCamTargets.Visible = node.Group == GroupType.CAM;
            if (!cam) return;
            treeMenuCamView.Text = Lang.GetText(eLang.toolStripMenuItemCamView);
            treeMenuCamPlay.Text = Lang.GetText(eLang.toolStripMenuItemPlayCam);
            treeMenuCamPositions.Text = Lang.GetText(eLang.TreeMenuCamPositions);
            treeMenuCamTargets.Text = Lang.GetText(eLang.TreeMenuCamTargets);
            treeMenuCamCheck.Text = Lang.GetText(eLang.TreeMenuCheckCam);
            treeMenuCamPlay.Enabled = CamPlayer.Playing || CamPlayer.CanPlay(CameraOf(node));
        }

        /// <summary>Ctrl + click on a box of a camera: one more part to move, or one less. A camera without a chosen part is deselected.</summary>
        private void ToggleCamPart(Object3D node, SubSelection.CamPart box)
        {
            TreeNode row = CamTreeRow(node, box);
            if (treeViewObjs.SelectedNodes.ContainsKey(row.GetHashCode()))
            {
                var other = CamBoxesAt(node, box).Select(o => CamTreeRow(o, box))
                    .FirstOrDefault(n => !treeViewObjs.SelectedNodes.ContainsKey(n.GetHashCode()));
                if (other != null) row = other;
            }
            treeViewObjs.ToSelectMultiNode(row);
            row.EnsureVisible();
        }

        private static TreeNode CamTreeRow(Object3D node, SubSelection.CamPart part)
        {
            return part == SubSelection.CamPart.Target && node.Nodes.Count != 0 ? node.Nodes[0] : node;
        }

        /// <summary>The visible cameras that have this box at the same place.</summary>
        private static IEnumerable<Object3D> CamBoxesAt(Object3D node, SubSelection.CamPart box)
        {
            var methods = DataBase.NodeCAM.MethodsForGL;
            Func<Object3D, Vector3> place = o => box == SubSelection.CamPart.Target ? methods.GetCameraTarget(o.ObjLineRef) : methods.GetCameraPosition(o.ObjLineRef);
            Vector3 at = place(node);
            return DataBase.NodeCAM.Nodes.OfType<Object3D>().Where(o => !DataBase.HiddenNodes.ContainsKey(o.GetHashCode()) && methods.GetHasData(o.ObjLineRef) &&
                (box != SubSelection.CamPart.Target || DataBase.FileCAM.HasDirection(o.ObjLineRef)) && (place(o) - at).Length < 0.1f);
        }

        /// <summary>The same box of every selected camera.</summary>
        private void ChooseCamParts(SubSelection.CamPart part)
        {
            var rows = new Dictionary<int, TreeNode>();
            foreach (Object3D node in DataBase.SelectedNodes.Values.OfType<Object3D>().Where(o => o.Group == GroupType.CAM))
            {
                TreeNode row = CamTreeRow(node, part);
                rows[row.GetHashCode()] = row;
            }
            treeViewObjs.SelectedNodes = rows;
        }

        private void SelectCamKeyframe(ushort id, int keyframe)
        {
            var file = DataBase.FileCAM;
            int index = file?.FindKeyframeNode(id, keyframe) ?? -1;
            if (index < 0 || !IsHandleCreated) return;

            BeginInvoke(new Action(() =>
            {
                if (DataBase.FileCAM != file || index >= DataBase.NodeCAM.Nodes.Count) return;
                var position = DataBase.NodeCAM.Nodes[index] as Object3D;
                if (position == null) return;
                treeViewObjs.ToSelectSingleNode(position);
                position.EnsureVisible();
            }));
        }

        private TreeNode ApplyCamTreeSelection(TreeNode selected)
        {
            var treeSelection = treeViewObjs.SelectedNodes;
            if (!treeSelection.Values.Any(n => n is CamDirectionNode || n is LinkedEntryRow))
            {
                DataBase.SelectedNodes = treeSelection;
            }
            else
            {
                // A direction row is a tree handle for its parent keyframe's target vector.
                DataBase.SelectedNodes = new Dictionary<int, TreeNode>();
                foreach (TreeNode row in treeSelection.Values)
                {
                    TreeNode node = row is CamDirectionNode direction ? direction.Position :
                        row is LinkedEntryRow linked ? linked.Target : row;
                    if (node != null) DataBase.SelectedNodes[node.GetHashCode()] = node;
                }
            }

            foreach (TreeNode row in treeSelection.Values)
            {
                Object3D camera = row is CamDirectionNode direction ? direction.Position :
                    row is LinkedEntryRow linked ? linked.Target : row as Object3D;
                if (camera?.Group != GroupType.CAM) continue;
                var part = row is CamDirectionNode ? SubSelection.CamPart.Target : SubSelection.CamPart.Position;
                SubSelection.SetCamPart(camera, SubSelection.CamPartOf(camera) | part, true);
            }

            if (camSnapAnchor == null || !treeSelection.ContainsKey(camSnapAnchor.GetHashCode()))
                camSnapAnchor = treeSelection.Values.FirstOrDefault(row => row is CamDirectionNode || row is Object3D node && node.Group == GroupType.CAM);

            if (selected is LinkedEntryRow linkedSelection) selected = linkedSelection.Target;
            Object3D selectedCamera = selected is CamDirectionNode selectedDirection ? selectedDirection.Position : selected as Object3D;
            if (selectedCamera?.Group == GroupType.CAM) selectedCamera.Expand();
            UpdateCamButtons();
            return selectedCamera ?? selected;
        }

        private bool CanSnapCamPoints()
        {
            if (DataBase.FileCAM == null || treeViewObjs.SelectedNodes.Count < 2) return false;
            return treeViewObjs.SelectedNodes.Values.Count(IsCamPoint) >= 2;
        }

        private static bool IsCamPoint(TreeNode row)
        {
            var direction = row as CamDirectionNode;
            var position = direction != null ? direction.Position : row as Object3D;
            return position?.Group == GroupType.CAM && position.Parent == DataBase.NodeCAM &&
                (direction == null || DataBase.FileCAM.HasDirection(position.ObjLineRef));
        }

        private void SnapSelectedCamParts()
        {
            if (!CanSnapCamPoints()) return;
            var rows = treeViewObjs.SelectedNodes.Values.Where(IsCamPoint).ToArray();
            TreeNode anchor = rows.Contains(camSnapAnchor) ? camSnapAnchor : rows[0];
            using (UndoManager.TrackSelected()) SnapCamPoints(rows, anchor);
            UpdatePropertyGrid();
            glControl.Invalidate();
        }

        private static void SnapCamPoints(IEnumerable<TreeNode> rows, TreeNode anchor)
        {
            var methods = DataBase.NodeCAM.PropertyMethods;
            ushort id = anchor is CamDirectionNode direction ? direction.Position.ObjLineRef : ((Object3D)anchor).ObjLineRef;
            Vector3 point = anchor is CamDirectionNode
                ? new Vector3(methods.ReturnTargetX(id), methods.ReturnTargetY(id), methods.ReturnTargetZ(id))
                : new Vector3(methods.ReturnPosX(id), methods.ReturnPosY(id), methods.ReturnPosZ(id));

            foreach (var row in rows)
            {
                if (row == anchor) continue;
                if (row is CamDirectionNode target)
                {
                    ushort targetId = target.Position.ObjLineRef;
                    methods.SetTargetX(targetId, point.X);
                    methods.SetTargetY(targetId, point.Y);
                    methods.SetTargetZ(targetId, point.Z);
                }
                else
                {
                    ushort positionId = ((Object3D)row).ObjLineRef;
                    methods.SetPosX(positionId, point.X);
                    methods.SetPosY(positionId, point.Y);
                    methods.SetPosZ(positionId, point.Z);
                }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (HandleLineClipboard(keyData)) return true;
            if (keyData == (Keys.Control | Keys.F) && !EditorTextHasFocus())
            {
                ShowRoomTools(RoomToolMode.Search);
                return true;
            }
            if (keyData == Keys.Escape && CancelViewportBox())
            {
                glControl.Capture = false;
                return true;
            }

            if (CanSnapCamPoints() && SM.Is("SnapCam", new KeyEventArgs(keyData)) &&
                ((keyData & (Keys.Control | Keys.Alt)) != 0 || !propertyGridObjs.ContainsFocus && !(ActiveControl is TextBox)))
            {
                SnapSelectedCamParts();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static void AddCamKeyframeRows(Dictionary<int, TreeNode> selection, Object3D position)
        {
            selection[position.GetHashCode()] = position;
            if (position.Nodes.Count != 0)
            {
                TreeNode direction = position.Nodes[0];
                selection[direction.GetHashCode()] = direction;
                position.Expand();
            }
        }

        private void SelectWholeCamKeyframe(Object3D position, bool add)
        {
            var rows = add ? new Dictionary<int, TreeNode>(treeViewObjs.SelectedNodes) : new Dictionary<int, TreeNode>();
            TreeNode direction = position.Nodes.Count == 0 ? null : position.Nodes[0];
            if (add && rows.ContainsKey(position.GetHashCode()) && (direction == null || rows.ContainsKey(direction.GetHashCode())))
            {
                rows.Remove(position.GetHashCode());
                if (direction != null) rows.Remove(direction.GetHashCode());
            }
            else AddCamKeyframeRows(rows, position);
            treeViewObjs.SelectedNodes = rows;
            position.EnsureVisible();
        }

        private static void AddCamEntryRows(Dictionary<int, TreeNode> rows, IEnumerable<int> entries)
        {
            var entryIds = new HashSet<int>(entries);
            foreach (var position in DataBase.NodeCAM.Nodes.OfType<Object3D>())
                if (entryIds.Contains(DataBase.FileCAM.EntryOfCamNode(position.ObjLineRef)))
                    AddCamKeyframeRows(rows, position);
        }

        private static CamCameraRecord CameraOf(Object3D node)
        {
            File_CAM_Group file = DataBase.FileCAM;
            if (file == null || node == null) return null;
            int entry = node.Group == GroupType.CAM ? file.EntryOfCamNode(node.ObjLineRef) : node.ObjLineRef;
            CamZoneRecord zone;
            CamCameraRecord camera;
            if (entry < 0 || !file.Zones.TryGetValue((ushort)entry, out zone) || zone.CameraIndex < 0) return null;
            return file.Cameras.TryGetValue((ushort)zone.CameraIndex, out camera) ? camera : null;
        }

        /// <summary>The selected camera keyframe; a selected zone stands for the first keyframe of its camera.</summary>
        private static Object3D SelectedCamNode()
        {
            if (DataBase.FileCAM == null) return null;
            Object3D[] selected = DataBase.SelectedNodes.Values.OfType<Object3D>().ToArray();
            Object3D node = selected.FirstOrDefault(o => o.Group == GroupType.CAM);
            if (node != null) return node;
            Object3D zone = selected.FirstOrDefault(o => o.Group == GroupType.CAM_ZONE);
            return zone == null ? null : DataBase.NodeCAM.Nodes.OfType<Object3D>().FirstOrDefault(o => DataBase.FileCAM.EntryOfCamNode(o.ObjLineRef) == zone.ObjLineRef);
        }

        /// <summary>Plays the selected animated camera in the camera view, or stops the one that plays.</summary>
        private void PlayCamAnimation()
        {
            if (CamPlayer.Playing)
            {
                LeaveCamView();
                return;
            }
            Object3D node = SelectedCamNode();
            if (!CamPlayer.Start(CameraOf(node)))
            {
                MessageBox.Show(Lang.GetText(eLang.CamPlayNeeds), "CAM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            TheRender.CameraViewState.Enabled = true;
            TheRender.CameraViewState.NodeId = node.ObjLineRef;
            glControl.Invalidate();
        }

        private void LeaveCamView()
        {
            CamPlayer.Stop();
            TheRender.CameraViewState.Enabled = false;
            glControl.Invalidate();
        }

        private void CheckCamFile()
        {
            if (DataBase.FileCAM == null) return;
            string problems = DataBase.FileCAM.CheckAll();
            MessageBox.Show(problems ?? Lang.GetText(eLang.CamCheckOk), "CAM", MessageBoxButtons.OK, problems == null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}
